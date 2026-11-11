using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using SmartX.API.Collections;
using SmartX.Shared.Models;

namespace SmartX.API.Services
{
    /// <summary>
    /// Analyses user search and command history to predict helpful actions.
    /// Uses IServiceProvider to lazily resolve SensorService — breaks the
    /// circular dependency SensorService → CommandStreamService → PredictiveActionEngine → SensorService.
    /// </summary>
    public class PredictiveActionEngine
    {
        private readonly SearchHistoryStore _history;
        private readonly IServiceProvider _serviceProvider;

        // Rolling window of "association" evidence:
        // observed (trigger term → action term) transitions with counts.
        private readonly Dictionary<string, Dictionary<string, int>> _associationCounts = new(StringComparer.OrdinalIgnoreCase);

        private const int AssociationThreshold = 3;
        private const int AssociationWindowSeconds = 60;

        public PredictiveActionEngine(SearchHistoryStore history, IServiceProvider serviceProvider)
        {
            _history = history;
            _serviceProvider = serviceProvider;
        }

        // ═══════════════════════════════════════════════════════
        // Ingest new user actions
        // ═══════════════════════════════════════════════════════

        public void RecordSearch(string term, string? context = null)
        {
            _history.Record(term, UserActionType.Search, context);
            RebuildAssociations();
        }

        public void RecordCommand(string deviceId, string commandType)
        {
            _history.Record($"{deviceId}::{commandType}", UserActionType.CommandIssued, deviceId);
            RebuildAssociations();
        }

        public void RecordFilter(string filterValue)
        {
            _history.Record(filterValue, UserActionType.FilterApplied);
        }

        public void RecordSensorSelected(string deviceId)
        {
            _history.Record(deviceId, UserActionType.SensorSelected);
        }

        // ═══════════════════════════════════════════════════════
        // Pattern analysis
        // ═══════════════════════════════════════════════════════

        private void RebuildAssociations()
        {
            _associationCounts.Clear();

            var events = _history.Recent(200).OrderBy(e => e.Timestamp).ToList();

            for (int i = 0; i < events.Count - 1; i++)
            {
                var current = events[i];

                for (int j = i + 1; j < events.Count; j++)
                {
                    var next = events[j];

                    if ((next.Timestamp - current.Timestamp).TotalSeconds > AssociationWindowSeconds)
                        break;

                    if (string.Equals(current.Term, next.Term, StringComparison.OrdinalIgnoreCase))
                        continue;

                    if (!_associationCounts.ContainsKey(current.Term))
                        _associationCounts[current.Term] = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

                    var bucket = _associationCounts[current.Term];
                    bucket[next.Term] = bucket.TryGetValue(next.Term, out var c) ? c + 1 : 1;
                }
            }
        }

        // ═══════════════════════════════════════════════════════
        // Suggestions
        // ═══════════════════════════════════════════════════════

        public List<PredictiveSuggestion> GetSuggestions(int take = 5)
        {
            var suggestions = new List<PredictiveSuggestion>();

            // ── Rule 1: High-frequency commands ──
            foreach (var (term, count) in _history.GetTopTerms(10))
            {
                if (count >= AssociationThreshold && term.Contains("::", StringComparison.Ordinal))
                {
                    var parts = term.Split("::");
                    if (parts.Length == 2)
                    {
                        suggestions.Add(new PredictiveSuggestion
                        {
                            Kind = "Frequency",
                            DeviceId = parts[0],
                            SuggestedCommand = parts[1],
                            Reason = $"You've issued this {count} times this session.",
                            Confidence = Math.Min(count / 10.0, 1.0)
                        });
                    }
                }
            }

            // ── Rule 2: Pair associations ──
            var recent = _history.Recent(5);
            foreach (var evt in recent)
            {
                if (!_associationCounts.TryGetValue(evt.Term, out var follows)) continue;

                foreach (var kv in follows.OrderByDescending(k => k.Value).Take(2))
                {
                    if (kv.Value < AssociationThreshold) continue;
                    var followTerm = kv.Key;
                    if (followTerm.Contains("::", StringComparison.Ordinal))
                    {
                        var parts = followTerm.Split("::");
                        suggestions.Add(new PredictiveSuggestion
                        {
                            Kind = "Pattern",
                            DeviceId = parts[0],
                            SuggestedCommand = parts[1],
                            // NEW TEXT: Explicitly links the search to the command and shows the count
                            Reason = $"Seen {kv.Value} time(s): You searched '{evt.Term}' and then issued '{parts[1]}' on {parts[0]}.",
                            Confidence = Math.Min(kv.Value / 10.0, 1.0)
                        });
                    }
                }
            }

            // ── Rule 3 & 4: Live condition-based suggestions ──
            // Resolve SensorService lazily here — no circular dependency at construction
            try
            {
                var sensors = _serviceProvider.GetService<SensorService>();
                if (sensors != null)
                {
                    var recentAlerts = sensors.GetRecentAlerts(20);

                    foreach (var a in recentAlerts.Where(a => a.SensorType == SensorCategory.Environmental && a.Severity == AnomalySeverity.Critical))
                    {
                        suggestions.Add(new PredictiveSuggestion
                        {
                            Kind = "Condition",
                            DeviceId = a.DeviceId,
                            SuggestedCommand = "TriggerPump",
                            Reason = $"Critical environmental reading ({a.NumericValue:F1}) — consider triggering pump.",
                            Confidence = 0.9
                        });
                    }

                    foreach (var a in recentAlerts.Where(a => a.SensorType == SensorCategory.PowerConsumption && a.Severity == AnomalySeverity.Critical))
                    {
                        suggestions.Add(new PredictiveSuggestion
                        {
                            Kind = "Condition",
                            DeviceId = a.DeviceId,
                            SuggestedCommand = "ToggleRelay",
                            Reason = $"Power spike detected ({a.NumericValue:F1} W) — consider toggling relay.",
                            Confidence = 0.85
                        });
                    }
                }
            }
            catch
            {
                // SensorService not available — skip condition-based rules
            }

            // ── Rule 5: Valve command history → suggest complementary command ──
            foreach (var (term, count) in _history.GetTopTerms(20))
            {
                if (term.EndsWith("::OpenValve", StringComparison.OrdinalIgnoreCase) && count >= 2)
                {
                    var device = term.Split("::")[0];
                    suggestions.Add(new PredictiveSuggestion
                    {
                        Kind = "Complementary",
                        DeviceId = device,
                        SuggestedCommand = "CloseValve",
                        Reason = $"You've opened this valve {count} times — remember to close it when done.",
                        Confidence = 0.7
                    });
                }
            }

            return suggestions
                .GroupBy(s => $"{s.DeviceId}::{s.SuggestedCommand}")
                .Select(g => g.OrderByDescending(s => s.Confidence).First())
                .OrderByDescending(s => s.Confidence)
                .Take(take)
                .ToList();
        }

        public List<(string Term, int Count)> GetTopSearchTerms(int take = 10)
            => _history.GetTopTerms(take);

        public int HistoryEventCount => _history.EventCount;
    }

    public class PredictiveSuggestion
    {
        public string Kind { get; set; } = string.Empty;
        public string DeviceId { get; set; } = string.Empty;
        public string SuggestedCommand { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
        public double Confidence { get; set; }
    }
}