using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace SmartX.API.Collections
{
    /// <summary>
    /// Stores user search and command history in a rolling window.
    /// Feeds pattern-analysis engine that detects recurring relationships between searches
    /// (e.g. "Pump A" searched after "Moisture Sensor B").
    /// Uses bounded circular buffer (custon collection) to keep last N events.
    /// Maintains per-term counts in Dictionary for frequency analysis.
    /// </summary>
    public class SearchHistoryStore
    {
        private const int MaxEvents = 500;

        // Ring biffer of the last N events
        private readonly UserActionEvent[] _events;
        private int _head;
        private int _count;

        //Term -> count map
        private readonly Dictionary<string, int> _termFrequency = new(StringComparer.OrdinalIgnoreCase);

        public SearchHistoryStore()
        {
            _events = new UserActionEvent[MaxEvents];
            _head = 0;
            _count = 0;
        }

        public int EventCount => _count;

        public void Record(string term, UserActionType type, string? context = null)
        {
            if (string.IsNullOrWhiteSpace(term)) return;

            var evt = new UserActionEvent
            {
                Term = term.Trim(),
                Type = type,
                Context = context,
                Timestamp = DateTime.UtcNow
            };

            _events[_head] = evt;
            _head =(_head + 1) % MaxEvents;
            if (_count < MaxEvents) _count++;

            // Update frequency map
            var key = term.Trim();
            _termFrequency[key] = _termFrequency.TryGetValue(key, out var c) ? c + 1 : 1;
        }

        // Returns the most recent N events (newest first).
        public List<UserActionEvent> Recent(int take = 50)
        {
            var result = new List<UserActionEvent>();

            for (int i = 0; i < _count && i < take; i++)
            {
                int idx = (_head - 1 - i + MaxEvents * 2) % MaxEvents;
                if (_events[idx] != null) result.Add(_events[idx]!);
            }

            return result;
        }

        /// <summary>
        /// Returns events of a particular type, most recent first.
        /// </summary>
        public List<UserActionEvent> RecentOfType(UserActionType type, int take = 50)
        {
            return Recent(MaxEvents)
                .Where(e => e.Type == type)
                .Take(take)
                .ToList();
        }

        /// <summary>
        /// Frequency of a given term across all recorded events.
        /// </summary>
        public int GetFrequency(string term)
        {
            return _termFrequency.TryGetValue(term, out var c) ? c : 0;
        }

        /// <summary>
        /// Returns the top N most frequent terms.
        /// </summary>
        public List<(string Term, int Count)> GetTopTerms(int take = 10)
        {
            return _termFrequency
                .OrderByDescending(kv => kv.Value)
                .Take(take)
                .Select(kv => (kv.Key, kv.Value))
                .ToList();
        }

        public void Clear()
        {
            Array.Clear(_events, 0, _events.Length);
            _head = 0;
            _count = 0;
            _termFrequency.Clear();
        }
    }

    public class UserActionEvent
    {
        public string Term { get; set; } = string.Empty;
        public UserActionType Type { get; set; }
        public string? Context { get; set; }
        public DateTime Timestamp { get; set; }
    }

    public enum UserActionType
    {
        Search,
        CommandIssued,
        FilterApplied,
        SensorSelected
    }
}
