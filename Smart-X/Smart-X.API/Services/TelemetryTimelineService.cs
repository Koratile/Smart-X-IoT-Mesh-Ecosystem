using System;
using System.Collections.Generic;
using System.Linq;
using SmartX.API.Collections;
using SmartX.Shared.Models;

namespace SmartX.API.Services
{
    /// <summary>
    /// Maintains telemetry logs in timestamp order and tracks unique
    /// disconnected devices. Demonstrates:
    ///   • SortedDictionary<DateTime, ...> — timeline ordered by time
    ///   • HashSet<string>                — unique disconnected device tracking
    /// </summary>
    public class TelemetryTimelineService
    {
        // ── Shared registry of every named data structure the brief requires ──
        private readonly SmartXDataStructures _data;

        // ── Per-device disconnect/reconnect history ──
        private readonly Dictionary<string, List<ConnectionEvent>> _connectionHistory = new();

        private const int MaxTimelineEntries = 500;

        public TelemetryTimelineService(SmartXDataStructures data)
        {
            _data = data;
        }

        // ═══════════════════════════════════════════════════════
        // Timeline — SortedDictionary
        // ═══════════════════════════════════════════════════════

        public void AddToTimeline(AlertRecord record)
        {
            var key = TruncateToSecond(record.Timestamp);

            if (!_data.SensorTimeline.TryGetValue(key, out var bucket))
            {
                bucket = new List<AlertRecord>();
                _data.SensorTimeline[key] = bucket;
            }

            bucket.Add(record);

            // Trim oldest if we exceed capacity
            while (_data.SensorTimeline.Count > MaxTimelineEntries)
            {
                var oldestKey = _data.SensorTimeline.Keys.First();
                _data.SensorTimeline.Remove(oldestKey);
            }
        }

        // Returns timeline entries between two timestamps, ordered ascending.
        // O(log n) range lookup thanks to SortedDictionary.
        public List<AlertRecord> GetRange(DateTime from, DateTime to)
        {
            var result = new List<AlertRecord>();

            foreach (var kvp in _data.SensorTimeline)
            {
                if (kvp.Key < from) continue;
                if (kvp.Key > to) break;
                result.AddRange(kvp.Value);
            }

            return result.OrderBy(r => r.Timestamp).ToList();
        }

        // Returns the most recent N timeline entries, newest first.
        public List<AlertRecord> GetLatest(int take = 50)
        {
            return _data.SensorTimeline.Values
                .SelectMany(v => v)
                .OrderByDescending(r => r.Timestamp)
                .Take(take)
                .ToList();
        }

        public int TimelineEntryCount => _data.SensorTimeline.Values.Sum(v => v.Count);
        public int TimelineBucketCount => _data.SensorTimeline.Count;

        // ═══════════════════════════════════════════════════════
        // Disconnect tracking — HashSet
        // ═══════════════════════════════════════════════════════

        public void MarkDisconnected(string macAddress, string reason = "Heartbeat lost")
        {
            // HashSet.Add returns false if already present — no duplicates possible
            bool added = _data.DisconnectedNodes.Add(macAddress);

            if (!_connectionHistory.ContainsKey(macAddress))
                _connectionHistory[macAddress] = new List<ConnectionEvent>();

            if (added)
            {
                _connectionHistory[macAddress].Add(new ConnectionEvent
                {
                    MacAddress = macAddress,
                    EventType = "Disconnected",
                    Reason = reason,
                    Timestamp = DateTime.UtcNow
                });
            }
        }

        public void MarkReconnected(string macAddress)
        {
            bool removed = _data.DisconnectedNodes.Remove(macAddress);

            if (removed)
            {
                if (!_connectionHistory.ContainsKey(macAddress))
                    _connectionHistory[macAddress] = new List<ConnectionEvent>();

                _connectionHistory[macAddress].Add(new ConnectionEvent
                {
                    MacAddress = macAddress,
                    EventType = "Reconnected",
                    Reason = "Heartbeat restored",
                    Timestamp = DateTime.UtcNow
                });
            }
        }

        public IReadOnlyCollection<string> GetDisconnectedDevices() => _data.DisconnectedNodes.ToList().AsReadOnly();
        public int DisconnectedCount => _data.DisconnectedNodes.Count;

        public List<ConnectionEvent> GetConnectionHistory(string macAddress)
        {
            return _connectionHistory.TryGetValue(macAddress, out var history)
                ? history.OrderByDescending(h => h.Timestamp).ToList()
                : new List<ConnectionEvent>();
        }

        private static DateTime TruncateToSecond(DateTime dt) =>
            new(dt.Year, dt.Month, dt.Day, dt.Hour, dt.Minute, dt.Second, dt.Kind);
    }

    public class ConnectionEvent
    {
        public string MacAddress { get; set; } = string.Empty;
        public string EventType { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
    }
}