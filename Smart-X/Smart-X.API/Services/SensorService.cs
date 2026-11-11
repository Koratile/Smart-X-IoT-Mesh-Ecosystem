using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using SmartX.API.Collections;
using SmartX.Shared.DTOs;
using SmartX.Shared.Models;

namespace SmartX.API.Services
{
    public class SensorService
    {
        // ── Shared registry of every named data structure the brief requires ──
        private readonly SmartXDataStructures _data;

        // ── Typed ring buffers per sensor (no boxing) ──
        private readonly Dictionary<string, TelemetryRingBuffer<TelemetryPacket<double>>> _doubleBuffers = new();
        private readonly Dictionary<string, TelemetryRingBuffer<TelemetryPacket<int>>> _intBuffers = new();
        private readonly Dictionary<string, TelemetryRingBuffer<TelemetryPacket<bool>>> _boolBuffers = new();

        // ── All packets in insertion order, per type ──
        private readonly List<TelemetryPacket<double>> _allDoublePackets = new();
        private readonly List<TelemetryPacket<int>> _allIntPackets = new();
        private readonly List<TelemetryPacket<bool>> _allBoolPackets = new();

        // ── Dependencies ──
        private readonly TelemetryProcessor _processor;
        private readonly RecursiveValidator _validator;
        private readonly FileEncryptionService _encryption;

        // ── Chronological timeline of alert events for replay / history views ──
        private readonly TelemetryTimelineService _timeline;

        // ── Balanced BST of anomaly records for historical range queries ──
        private readonly TelemetryBST _telemetryTree = new();

        // ── Pushes every ingested telemetry packet onto the live command stream ──
        private readonly CommandStreamService _commandStream;

        private readonly Random _random = new();

        private const int BufferCapacity = 100;

        public SensorService(
            SmartXDataStructures data,
            TelemetryProcessor processor,
            RecursiveValidator validator,
            FileEncryptionService encryption,
            CommandStreamService commandStream,
            TelemetryTimelineService timeline)
        {
            _data = data;
            _processor = processor;
            _validator = validator;
            _encryption = encryption;
            _commandStream = commandStream;
            _timeline = timeline;

            SeedMockData();
        }

        // ═══════════════════════════════════════════════════════════════
        // Registration
        // ═══════════════════════════════════════════════════════════════

        public Sensor RegisterSensor(Sensor sensor)
        {
            if (string.IsNullOrEmpty(sensor.MacAddress))
                throw new ArgumentException("MAC Address is required");

            if (_data.DeviceRegistry.ContainsKey(sensor.MacAddress))
                throw new InvalidOperationException($"Sensor with MAC {sensor.MacAddress} already exists");

            sensor.RegisteredAt = DateTime.UtcNow;
            sensor.IsActive = true;

            _data.DeviceRegistry[sensor.MacAddress] = sensor;
            _doubleBuffers[sensor.MacAddress] = new TelemetryRingBuffer<TelemetryPacket<double>>(BufferCapacity);
            _intBuffers[sensor.MacAddress] = new TelemetryRingBuffer<TelemetryPacket<int>>(BufferCapacity);
            _boolBuffers[sensor.MacAddress] = new TelemetryRingBuffer<TelemetryPacket<bool>>(BufferCapacity);

            return sensor;
        }

        // ═══════════════════════════════════════════════════════════════
        // File attachments
        // ═══════════════════════════════════════════════════════════════

        public async Task<string> AttachFileToSensor(string macAddress, IFormFile file)
        {
            if (!_data.DeviceRegistry.ContainsKey(macAddress))
                throw new KeyNotFoundException($"Sensor with MAC {macAddress} not found");

            var safeMac = macAddress.Replace(":", "_").Replace("-", "_").Replace(" ", "");
            var uploadsDir = Path.Combine(Directory.GetCurrentDirectory(), "uploads", safeMac);
            Directory.CreateDirectory(uploadsDir);

            var fileName = Path.GetFileName(file.FileName);
            var filePath = Path.Combine(uploadsDir, fileName + ".enc");

            using (var input = file.OpenReadStream())
            {
                await _encryption.EncryptToFileAsync(input, filePath);
            }

            _data.DeviceRegistry[macAddress].AttachmentPath = filePath;
            return filePath;
        }

        public List<string> GetAttachmentsForSensor(string macAddress)
        {
            var safeMac = macAddress.Replace(":", "_").Replace("-", "_").Replace(" ", "");
            var uploadsDir = Path.Combine(Directory.GetCurrentDirectory(), "uploads", safeMac);

            if (!Directory.Exists(uploadsDir))
                return new List<string>();

            return Directory.GetFiles(uploadsDir)
                .Select(Path.GetFileName)
                .Where(n => n != null)
                .Select(n => n!)
                .ToList();
        }

        // ═══════════════════════════════════════════════════════════════
        // Ingestion — typed, no boxing
        // ═══════════════════════════════════════════════════════════════

        public void IngestTelemetry(TelemetryPacket<double> packet)
        {
            IngestTyped(packet, _doubleBuffers, _allDoublePackets);
        }

        public void IngestTelemetry(TelemetryPacket<int> packet)
        {
            IngestTyped(packet, _intBuffers, _allIntPackets);
        }

        public void IngestTelemetry(TelemetryPacket<bool> packet)
        {
            IngestTyped(packet, _boolBuffers, _allBoolPackets);
        }

        private void IngestTyped<T>(
            TelemetryPacket<T> packet,
            Dictionary<string, TelemetryRingBuffer<TelemetryPacket<T>>> buffers,
            List<TelemetryPacket<T>> globalList)
            where T : struct

        {
            if (!_data.DeviceRegistry.ContainsKey(packet.MacAddress))
                throw new KeyNotFoundException($"Sensor with MAC {packet.MacAddress} not registered");

            EvaluateAnomaly(packet, packet.SensorType);

            // ── Push every ingested packet onto the live command stream ──
            _commandStream.EnqueuePacket(new StreamPacket
            {
                DeviceId = packet.DeviceId,
                MacAddress = packet.MacAddress,
                SensorType = packet.SensorType.ToString(),
                NumericValue = packet.Value is bool ? 0 : Convert.ToDouble(packet.Value),
                BoolValue = packet.Value is bool && Convert.ToBoolean(packet.Value),
                IsBoolean = packet.Value is bool,
                IsAnomaly = packet.IsAnomaly,
                Severity = packet.Severity,
                Location = packet.Location,
                Timestamp = packet.Timestamp
            });

            // ── If this is an anomaly, push it onto the priority queue ──
            if (packet.IsAnomaly)
            {
                var record = new AlertRecord
                {
                    DeviceId = packet.DeviceId,
                    MacAddress = packet.MacAddress,
                    Timestamp = packet.Timestamp,
                    SensorType = packet.SensorType,
                    Location = packet.Location,
                    NumericValue = packet.Value is bool ? 0 : Convert.ToDouble(packet.Value),
                    BoolValue = packet.Value is bool && Convert.ToBoolean(packet.Value),
                    IsBoolean = packet.Value is bool,
                    IsAnomaly = true,
                    Severity = packet.Severity
                };

                _telemetryTree.Insert(record.Timestamp, record);

                _data.CriticalAlertQueue.Enqueue(record);
                _timeline.AddToTimeline(record);
            }

            buffers[packet.MacAddress].Add(packet);
            globalList.Add(packet);

            // ── Also maintain a non-generic ring buffer for quick display ──
            if (!_data.RecentTelemetry.ContainsKey(packet.MacAddress))
                _data.RecentTelemetry[packet.MacAddress] = new TelemetryRingBuffer<AlertRecord>(BufferCapacity);

            _data.RecentTelemetry[packet.MacAddress].Add(new AlertRecord
            {
                DeviceId = packet.DeviceId,
                MacAddress = packet.MacAddress,
                Timestamp = packet.Timestamp,
                SensorType = packet.SensorType,
                Location = packet.Location,
                NumericValue = packet.Value is bool ? 0 : Convert.ToDouble(packet.Value),
                BoolValue = packet.Value is bool && Convert.ToBoolean(packet.Value),
                IsBoolean = packet.Value is bool,
                IsAnomaly = packet.IsAnomaly,
                Severity = packet.Severity
            });

            _data.DeviceRegistry[packet.MacAddress].LastReading = packet.Timestamp;
            _data.DeviceRegistry[packet.MacAddress].LastValue = packet.Value.ToString();
            _data.DeviceRegistry[packet.MacAddress].IsActive = true;

            if (packet.IsAnomaly)
                _data.ActiveAlertDevices.Add(packet.DeviceId);
            else
                _data.ActiveAlertDevices.Remove(packet.DeviceId);
        }

        private void EvaluateAnomaly<T>(TelemetryPacket<T> packet, SensorCategory category)
            where T : struct
        {
            double value;

            if (packet.Value is double d) value = d;
            else if (packet.Value is int i) value = i;
            else if (packet.Value is bool b) value = b ? 1 : 0;
            else { packet.IsAnomaly = false; packet.Severity = AnomalySeverity.Normal; return; }

            double min, max;
            switch (category)
            {
                case SensorCategory.Environmental: min = 15; max = 45; break;
                case SensorCategory.PowerConsumption: min = 20; max = 300; break;
                case SensorCategory.Actuator: min = 0; max = 1; break;
                default: min = 0; max = 100; break;
            }

            if (value < min || value > max)
            {
                packet.IsAnomaly = true;
                packet.Severity = value < min ? AnomalySeverity.Low : AnomalySeverity.Critical;
            }
            else
            {
                packet.IsAnomaly = false;
                packet.Severity = AnomalySeverity.Normal;
            }
        }

        // ═══════════════════════════════════════════════════════════════
        // Queries
        // ═══════════════════════════════════════════════════════════════

        public IEnumerable<Sensor> GetAllSensors() => _data.DeviceRegistry.Values;

        public Sensor? GetSensor(string macAddress)
        {
            _data.DeviceRegistry.TryGetValue(macAddress, out var sensor);
            return sensor;
        }

        // Returns alerts as a non-generic, non-boxing record list.
        public List<AlertRecord> GetRecentAlerts(int take = 20)
        {
            var result = new List<AlertRecord>();

            foreach (var p in _allDoublePackets.Where(p => p.IsAnomaly).OrderByDescending(p => p.Timestamp).Take(take))
            {
                result.Add(new AlertRecord
                {
                    DeviceId = p.DeviceId,
                    MacAddress = p.MacAddress,
                    Timestamp = p.Timestamp,
                    SensorType = p.SensorType,
                    Location = p.Location,
                    NumericValue = p.Value,
                    IsBoolean = false,
                    IsAnomaly = true,
                    Severity = p.Severity
                });
            }

            foreach (var p in _allIntPackets.Where(p => p.IsAnomaly).OrderByDescending(p => p.Timestamp).Take(take))
            {
                result.Add(new AlertRecord
                {
                    DeviceId = p.DeviceId,
                    MacAddress = p.MacAddress,
                    Timestamp = p.Timestamp,
                    SensorType = p.SensorType,
                    Location = p.Location,
                    NumericValue = p.Value,
                    IsBoolean = false,
                    IsAnomaly = true,
                    Severity = p.Severity
                });
            }

            foreach (var p in _allBoolPackets.Where(p => p.IsAnomaly).OrderByDescending(p => p.Timestamp).Take(take))
            {
                result.Add(new AlertRecord
                {
                    DeviceId = p.DeviceId,
                    MacAddress = p.MacAddress,
                    Timestamp = p.Timestamp,
                    SensorType = p.SensorType,
                    Location = p.Location,
                    BoolValue = p.Value,
                    IsBoolean = true,
                    IsAnomaly = true,
                    Severity = p.Severity
                });
            }

            return result
                .OrderByDescending(a => a.Timestamp)
                .Take(take)
                .ToList();
        }

        // Returns the most recent telemetry from a sensor's typed ring buffer.
        public List<AlertRecord> GetSensorTelemetry(string deviceId, int take = 50)
        {
            var sensor = _data.DeviceRegistry.Values.FirstOrDefault(s => s.DeviceId == deviceId);
            if (sensor == null) return new List<AlertRecord>();

            var result = new List<AlertRecord>();

            foreach (var p in _doubleBuffers[sensor.MacAddress].ToList().Take(take))
                result.Add(ToRecord(p));

            foreach (var p in _intBuffers[sensor.MacAddress].ToList().Take(take))
                result.Add(ToRecord(p));

            foreach (var p in _boolBuffers[sensor.MacAddress].ToList().Take(take))
                result.Add(ToRecord(p));

            return result.OrderByDescending(a => a.Timestamp).Take(take).ToList();
        }

        private AlertRecord ToRecord<T>(TelemetryPacket<T> p) where T : struct
        {
            bool isBool = p.Value is bool;

            return new AlertRecord
            {
                DeviceId = p.DeviceId,
                MacAddress = p.MacAddress,
                Timestamp = p.Timestamp,
                SensorType = p.SensorType,
                Location = p.Location,
                NumericValue = isBool ? 0 : Convert.ToDouble(p.Value),
                BoolValue = isBool && Convert.ToBoolean(p.Value),
                IsBoolean = isBool,
                IsAnomaly = p.IsAnomaly,
                Severity = p.Severity
            };
        }

        public HashSet<string> GetActiveAlerts() => _data.ActiveAlertDevices;

        public int GetTotalPacketCount() =>
            _allDoublePackets.Count + _allIntPackets.Count + _allBoolPackets.Count;

        public int GetAnomalyCount() =>
            _allDoublePackets.Count(p => p.IsAnomaly)
            + _allIntPackets.Count(p => p.IsAnomaly)
            + _allBoolPackets.Count(p => p.IsAnomaly);

        public SensorStats GetSensorStats()
        {
            return new SensorStats
            {
                TotalSensors = _data.DeviceRegistry.Count,
                ActiveSensors = _data.DeviceRegistry.Count(s => s.Value.IsActive),
                ActiveAlerts = _data.ActiveAlertDevices.Count,
                TotalPackets = GetTotalPacketCount(),
                AnomalyCount = GetAnomalyCount()
            };
        }

        // ═══════════════════════════════════════════════════════════════
        // Priority alerts & timeline
        // ═══════════════════════════════════════════════════════════════

        public List<AlertRecord> GetPriorityAlerts(int take = 20)
        {
            return _data.CriticalAlertQueue.ToOrderedList().Take(take).ToList();
        }

        public List<AlertRecord> GetTimeline(DateTime? from = null, DateTime? to = null, int take = 100)
        {
            if (from.HasValue && to.HasValue)
                return _timeline.GetRange(from.Value, to.Value);

            return _timeline.GetLatest(take);
        }

        public IReadOnlyCollection<string> GetDisconnectedDevices() => _timeline.GetDisconnectedDevices();
        public int DisconnectedCount => _timeline.DisconnectedCount;

        public void MarkDeviceDisconnected(string macAddress) => _timeline.MarkDisconnected(macAddress);
        public void MarkDeviceReconnected(string macAddress) => _timeline.MarkReconnected(macAddress);

        // ═══════════════════════════════════════════════════════════════
        // Seed data
        // ═══════════════════════════════════════════════════════════════

        private void SeedMockData()
        {
            var sensors = new[]
            {
                new Sensor { DeviceId = "ESP32-001", MacAddress = "AA:BB:CC:DD:EE:01", Location = "Hydroponic Zone A - SubZone 1", Category = SensorCategory.Environmental },
                new Sensor { DeviceId = "ESP32-002", MacAddress = "AA:BB:CC:DD:EE:02", Location = "Hydroponic Zone A - SubZone 2", Category = SensorCategory.PowerConsumption },
                new Sensor { DeviceId = "ESP32-003", MacAddress = "AA:BB:CC:DD:EE:03", Location = "Smart Grid Node 4 - Distribution", Category = SensorCategory.PowerConsumption },
                new Sensor { DeviceId = "ESP32-004", MacAddress = "AA:BB:CC:DD:EE:04", Location = "Utility Tracker B - Main", Category = SensorCategory.Environmental },
                new Sensor { DeviceId = "ESP32-005", MacAddress = "AA:BB:CC:DD:EE:05", Location = "Hydroponic Zone B - SubZone 3", Category = SensorCategory.Actuator },
                new Sensor { DeviceId = "ESP32-006", MacAddress = "AA:BB:CC:DD:EE:06", Location = "Greenhouse - Zone 2", Category = SensorCategory.Environmental },
                new Sensor { DeviceId = "ESP32-007", MacAddress = "AA:BB:CC:DD:EE:07", Location = "Solar Array - Inverter 3", Category = SensorCategory.PowerConsumption },
                new Sensor { DeviceId = "ESP32-008", MacAddress = "AA:BB:CC:DD:EE:08", Location = "Irrigation - Valve Controller", Category = SensorCategory.Actuator },
            };

            foreach (var sensor in sensors)
            {
                try
                {
                    RegisterSensor(sensor);

                    for (int i = 0; i < 100; i++)
                    {
                        var timestamp = DateTime.UtcNow.AddMinutes(-i * 1.5);

                        switch (sensor.Category)
                        {
                            case SensorCategory.Environmental:
                                var envValue = 18 + _random.NextDouble() * 25;
                                IngestSeed(new TelemetryPacket<double>
                                {
                                    DeviceId = sensor.DeviceId,
                                    MacAddress = sensor.MacAddress,
                                    SensorType = sensor.Category,
                                    Value = envValue,
                                    Location = sensor.Location,
                                    Timestamp = timestamp
                                });
                                break;

                            case SensorCategory.PowerConsumption:
                                var powerValue = 30 + _random.Next(0, 280);
                                IngestSeed(new TelemetryPacket<int>
                                {
                                    DeviceId = sensor.DeviceId,
                                    MacAddress = sensor.MacAddress,
                                    SensorType = sensor.Category,
                                    Value = powerValue,
                                    Location = sensor.Location,
                                    Timestamp = timestamp
                                });
                                break;

                            case SensorCategory.Actuator:
                                var valveValue = _random.Next(0, 2) == 1;
                                IngestSeed(new TelemetryPacket<bool>
                                {
                                    DeviceId = sensor.DeviceId,
                                    MacAddress = sensor.MacAddress,
                                    SensorType = sensor.Category,
                                    Value = valveValue,
                                    Location = sensor.Location,
                                    Timestamp = timestamp
                                });
                                break;
                        }
                    }
                }
                catch { }
            }
        }

        private void IngestSeed<T>(TelemetryPacket<T> packet) where T : struct
        {
            EvaluateAnomaly(packet, packet.SensorType);

            if (packet.Value is double) _doubleBuffers[packet.MacAddress].Add(packet as TelemetryPacket<double> ?? new());
            else if (packet.Value is int) _intBuffers[packet.MacAddress].Add(packet as TelemetryPacket<int> ?? new());
            else if (packet.Value is bool) _boolBuffers[packet.MacAddress].Add(packet as TelemetryPacket<bool> ?? new());

            if (packet.Value is double d) _allDoublePackets.Add(new TelemetryPacket<double> { DeviceId = packet.DeviceId, MacAddress = packet.MacAddress, SensorType = packet.SensorType, Value = d, Location = packet.Location, Timestamp = packet.Timestamp, IsAnomaly = packet.IsAnomaly, Severity = packet.Severity });
            else if (packet.Value is int i) _allIntPackets.Add(new TelemetryPacket<int> { DeviceId = packet.DeviceId, MacAddress = packet.MacAddress, SensorType = packet.SensorType, Value = i, Location = packet.Location, Timestamp = packet.Timestamp, IsAnomaly = packet.IsAnomaly, Severity = packet.Severity });
            else if (packet.Value is bool b) _allBoolPackets.Add(new TelemetryPacket<bool> { DeviceId = packet.DeviceId, MacAddress = packet.MacAddress, SensorType = packet.SensorType, Value = b, Location = packet.Location, Timestamp = packet.Timestamp, IsAnomaly = packet.IsAnomaly, Severity = packet.Severity });

            if (packet.IsAnomaly)
                _data.ActiveAlertDevices.Add(packet.DeviceId);
        }

        // ═══════════════════════════════════════════════════════════════
        // Historical queries & mesh topology
        // ═══════════════════════════════════════════════════════════════

        public List<AlertRecord> GetHistoricalRange(DateTime start, DateTime end) => _telemetryTree.GetRange(start, end);

        public MeshGraph GetMeshNetwork()
        {
            var graph = new MeshGraph();
            // Seed the graph with our mock devices
            var macs = new[] { "AA:BB:CC:DD:EE:01", "AA:BB:CC:DD:EE:02", "AA:BB:CC:DD:EE:03", "AA:BB:CC:DD:EE:04", "AA:BB:CC:DD:EE:05" };
            foreach (var mac in macs) graph.AddNode(mac);

            // Create simulated mesh edges (distances represent power/signal cost)
            graph.AddEdge("AA:BB:CC:DD:EE:01", "AA:BB:CC:DD:EE:02", 10);
            graph.AddEdge("AA:BB:CC:DD:EE:02", "AA:BB:CC:DD:EE:03", 15);
            graph.AddEdge("AA:BB:CC:DD:EE:01", "AA:BB:CC:DD:EE:04", 20);
            graph.AddEdge("AA:BB:CC:DD:EE:03", "AA:BB:CC:DD:EE:05", 25);
            graph.AddEdge("AA:BB:CC:DD:EE:04", "AA:BB:CC:DD:EE:05", 30);
            return graph;
        }
    }
}