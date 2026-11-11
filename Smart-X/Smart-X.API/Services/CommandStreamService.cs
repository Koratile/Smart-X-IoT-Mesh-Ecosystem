using System;
using System.Collections.Generic;
using System.Linq;
using SmartX.API.Collections;
using SmartX.Shared.Models;
using SmartX.Shared.DTOs;

namespace SmartX.API.Services
{
    /// <summary>
    /// Manages the queue of incoming telemetry packets and the stack of
    /// manual override commands. Demonstrates:
    ///   • Queue&lt;T&gt;       — First-In-First-Out stream buffer
    ///   • Stack&lt;T&gt;       — Last-In-First-Out undo history
    ///   • HashSet&lt;T&gt;     — Unique active command types
    /// </summary>
    public class CommandStreamService
    {
        // ── Shared registry of every named data structure the brief requires ──
        private readonly SmartXDataStructures _data;

        // ── Feeds command patterns into the Predictive Action Engine ──
        private readonly PredictiveActionEngine _predictor;

        private const int MaxQueueDisplay = 50;
        private const int MaxCommandDisplay = 30;

        public CommandStreamService(SmartXDataStructures data, PredictiveActionEngine predictor)
        {
            _data = data;
            _predictor = predictor;
        }

        // ═══════════════════════════════════════════════
        // Queue operations
        // ═══════════════════════════════════════════════

        public void EnqueuePacket(StreamPacket packet)
        {
            _data.TelemetryQueue.Enqueue(packet);

            // Cap the queue so we don't grow unbounded
            while (_data.TelemetryQueue.Count > MaxQueueDisplay)
                _data.TelemetryQueue.Dequeue();
        }

        public StreamPacket? DequeuePacket()
        {
            return _data.TelemetryQueue.Count > 0 ? _data.TelemetryQueue.Dequeue() : null;
        }

        public IReadOnlyCollection<StreamPacket> PeekQueue()
        {
            return _data.TelemetryQueue.ToList().AsReadOnly();
        }

        public int QueueDepth => _data.TelemetryQueue.Count;

        // ═══════════════════════════════════════════════
        // Command stack operations
        // ═══════════════════════════════════════════════

        public DeviceCommand IssueCommand(DeviceCommand command)
        {
            _data.CommandUndoStack.Push(command);
            _data.CommandLog.Add(command);
            _data.UniqueCommandTypes.Add(command.CommandType);

            // Cap display list
            while (_data.CommandLog.Count > MaxCommandDisplay)
                _data.CommandLog.RemoveAt(0);

            return command;
        }

        public DeviceCommand? UndoLastCommand()
        {
            if (_data.CommandUndoStack.Count == 0) return null;

            var last = _data.CommandUndoStack.Pop();
            last.Undone = true;
            last.UndoneAt = DateTime.UtcNow;

            return last;
        }

        public IReadOnlyCollection<DeviceCommand> PeekCommandStack()
        {
            return _data.CommandUndoStack.ToList().AsReadOnly();
        }

        public IReadOnlyCollection<DeviceCommand> GetAllCommands()
        {
            return _data.CommandLog.AsReadOnly();
        }

        public int StackDepth => _data.CommandUndoStack.Count;

        public int UniqueCommandTypeCount => _data.UniqueCommandTypes.Count;

        public IEnumerable<string> GetIssuedCommandTypes() => _data.UniqueCommandTypes;
    }

    /// <summary>
    /// Lightweight DTO used by the stream view (avoids boxing).
    /// </summary>
    public class StreamPacket
    {
        public string DeviceId { get; set; } = string.Empty;
        public string MacAddress { get; set; } = string.Empty;
        public string SensorType { get; set; } = string.Empty;
        public double NumericValue { get; set; }
        public bool BoolValue { get; set; }
        public bool IsBoolean { get; set; }
        public bool IsAnomaly { get; set; }
        public AnomalySeverity Severity { get; set; }
        public string Location { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
}