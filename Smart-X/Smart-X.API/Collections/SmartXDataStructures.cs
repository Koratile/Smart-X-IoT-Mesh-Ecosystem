using SmartX.API.Services;
using SmartX.Shared.Models;
using System;
using System.Collections.Generic;

namespace SmartX.API.Collections
{
    /// <summary>
    /// Central registry of every named data structure used in the Smart-X
    /// Real-Time Processing engine. Declared once here so every brief
    /// requirement is easy to locate.
    /// </summary>
    public class SmartXDataStructures
    {
        // ═══ STACKS, QUEUES, PRIORITY QUEUES ═══

        // FIFO queue for incoming telemetry packets.
        public Queue<StreamPacket> TelemetryQueue { get; } = new();

        // Priority queue for critical alerts (custom binary min-heap).
        public PriorityAlertQueue<AlertRecord> CriticalAlertQueue { get; }

        // LIFO stack of issued manual override commands (powers Undo).
        public Stack<DeviceCommand> CommandUndoStack { get; } = new();

        // ═══ DICTIONARIES ═══

        // Primary device registry keyed on MAC address (O(1) lookup).
        public Dictionary<string, Sensor> DeviceRegistry { get; } = new(StringComparer.OrdinalIgnoreCase);

        // Historical sensor logs keyed on timestamp (chronologically sorted).
        public SortedDictionary<DateTime, List<AlertRecord>> SensorTimeline { get; } = new();

        // ═══ SETS ═══

        // Unique disconnected node MACs (no duplicate alerts).
        public HashSet<string> DisconnectedNodes { get; } = new(StringComparer.OrdinalIgnoreCase);

        // Unique device IDs currently alerting.
        public HashSet<string> ActiveAlertDevices { get; } = new(StringComparer.OrdinalIgnoreCase);

        // ═══ SECONDARY STRUCTURES ═══

        // Flat ordered log of every command issued this session.
        public List<DeviceCommand> CommandLog { get; } = new();

        // Unique command types issued this session (feeds pattern detection).
        public HashSet<string> UniqueCommandTypes { get; } = new(StringComparer.OrdinalIgnoreCase);

        // Per-device ring buffer, bounded to 100 entries to prevent growth.
        public Dictionary<string, TelemetryRingBuffer<AlertRecord>> RecentTelemetry { get; } = new(StringComparer.OrdinalIgnoreCase);

        public SmartXDataStructures()
        {
            CriticalAlertQueue = new PriorityAlertQueue<AlertRecord>(record =>
                record.Severity switch
                {
                    AnomalySeverity.Critical => 0,
                    AnomalySeverity.Medium => 1,
                    AnomalySeverity.Low => 2,
                    _ => 3
                });
        }

        // Snapshot of every structure's size for /api/v1/data-structures.
        public Dictionary<string, int> GetSnapshot()
        {
            return new Dictionary<string, int>
            {
                ["TelemetryQueue"] = TelemetryQueue.Count,
                ["CriticalAlertQueue"] = CriticalAlertQueue.Count,
                ["CommandUndoStack"] = CommandUndoStack.Count,
                ["DeviceRegistry"] = DeviceRegistry.Count,
                ["SensorTimeline"] = SensorTimeline.Count,
                ["DisconnectedNodes"] = DisconnectedNodes.Count,
                ["ActiveAlertDevices"] = ActiveAlertDevices.Count,
                ["CommandLog"] = CommandLog.Count,
                ["UniqueCommandTypes"] = UniqueCommandTypes.Count,
                ["RecentTelemetry"] = RecentTelemetry.Count
            };
        }
    }
}