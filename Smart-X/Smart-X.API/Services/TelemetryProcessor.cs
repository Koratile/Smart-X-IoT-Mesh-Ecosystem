using System;
using System.Collections.Generic;
using System.Linq;
using SmartX.Shared.Models;   // ← FIXED: was SmartX.API.Models

namespace SmartX.API.Services
{
    // Handles telemetry batch processing with multi-dimensional and jagged arrays.
    public class TelemetryProcessor
    {
        private readonly List<TelemetryPacket<double>> _processedPackets = new();
        private readonly List<SensorReading> _sensorReadings = new();

        // Multi-dimensional array for historical batch processing
        private double[,]? _historicalBatch;

        // Jagged array for variable-length historical data
        private double[][]? _historicalData;

        // Processes incoming telemetry using jagged array for historical data.
        public void ProcessBatch(IEnumerable<TelemetryPacket<double>> packets)
        {
            var packetList = packets.ToList();
            int count = packetList.Count;

            if (count == 0) return;

            // Use multi-dimensional array for efficient batch storage
            _historicalBatch = new double[count, 4];

            for (int i = 0; i < count; i++)
            {
                var packet = packetList[i];
                _historicalBatch[i, 0] = packet.Timestamp.Ticks;
                _historicalBatch[i, 1] = packet.Value;
                _historicalBatch[i, 2] = (int)packet.SensorType;
                _historicalBatch[i, 3] = (int)packet.Severity;

                _processedPackets.Add(packet);

                var reading = new SensorReading(
                    packet.DeviceId,
                    packet.Value,
                    packet.SensorType == SensorCategory.Environmental ? "°C" :
                    packet.SensorType == SensorCategory.PowerConsumption ? "W" : "State",
                    packet.SensorType
                );
                _sensorReadings.Add(reading);
            }

            _historicalData = new double[count][];
            for (int i = 0; i < count; i++)
            {
                _historicalData[i] = new double[]
                {
                    packetList[i].Timestamp.Ticks,
                    packetList[i].Value,
                    (int)packetList[i].SensorType,
                    (int)packetList[i].Severity
                };
            }

            ProcessHistoricalData(_historicalData);
        }

        private void ProcessHistoricalData(double[][] data)
        {
            var sensorTypeGroups = data
                .GroupBy(row => (SensorCategory)(int)row[2])
                .Select(g => new
                {
                    SensorType = g.Key,
                    Count = g.Count(),
                    AverageValue = g.Average(row => row[1]),
                    MaxValue = g.Max(row => row[1]),
                    MinValue = g.Min(row => row[1])
                });

            foreach (var group in sensorTypeGroups)
            {
                Console.WriteLine($"{group.SensorType}: Avg={group.AverageValue:F2}, Count={group.Count}");
            }
        }

        public IReadOnlyList<TelemetryPacket<double>> GetProcessedPackets()
        {
            return _processedPackets.AsReadOnly();
        }

        public IReadOnlyList<SensorReading> GetSensorReadings()
        {
            return _sensorReadings.AsReadOnly();
        }

        /// Get batch statistics using multi-dimensional array.
        public (double min, double max, double average, int count) GetBatchStatistics()
        {
            if (_historicalBatch == null || _historicalBatch.Length == 0)
            {
                return (0, 0, 0, 0);
            }

            int totalValues = _historicalBatch.GetLength(0);
            double sum = 0;
            double min = double.MaxValue;
            double max = double.MinValue;

            for (int i = 0; i < totalValues; i++)
            {
                double value = _historicalBatch[i, 1];
                sum += value;
                if (value < min) min = value;
                if (value > max) max = value;
            }

            return (min, max, sum / totalValues, totalValues);
        }

        // Demonstrates operator overloading: Meter3 = Meter1 + Meter2
        public SensorReading AggregateSensorReadings(string deviceId1, string deviceId2)
        {
            var reading1 = _sensorReadings.FirstOrDefault(r => r.DeviceId == deviceId1);
            var reading2 = _sensorReadings.FirstOrDefault(r => r.DeviceId == deviceId2);

            if (reading1 == null || reading2 == null)
                throw new InvalidOperationException("One or both sensor readings not found");

            return reading1 + reading2;
        }

        // Demonstrates operator overloading: delta = Meter1 - Meter2
        public double CompareSensorReadings(string deviceId1, string deviceId2)
        {
            var reading1 = _sensorReadings.FirstOrDefault(r => r.DeviceId == deviceId1);
            var reading2 = _sensorReadings.FirstOrDefault(r => r.DeviceId == deviceId2);

            if (reading1 == null || reading2 == null)
                throw new InvalidOperationException("One or both sensor readings not found");

            return reading1 - reading2;
        }
    }
}