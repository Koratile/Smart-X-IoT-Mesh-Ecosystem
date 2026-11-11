using System;
using System.Text.Json.Serialization;

namespace SmartX.Shared.Models
{
    /// <summary>
    /// Generic wrapper for telemetry data. The <c>where T : struct</c> constraint
    /// forces value types only (double, int, bool), which prevents boxing when the
    /// packet is stored or processed.
    /// </summary>
    /// <typeparam name="T">Value type — double, int, or bool.</typeparam>
    public class TelemetryPacket<T> where T : struct
    {
        [JsonPropertyName("deviceId")]
        public string DeviceId { get; set; } = string.Empty;

        [JsonPropertyName("macAddress")]
        public string MacAddress { get; set; } = string.Empty;

        [JsonPropertyName("timestamp")]
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;

        [JsonPropertyName("sensorType")]
        public SensorCategory SensorType { get; set; }

        [JsonPropertyName("value")]
        public T Value { get; set; }

        [JsonPropertyName("location")]
        public string Location { get; set; } = string.Empty;

        [JsonPropertyName("isAnomaly")]
        public bool IsAnomaly { get; set; }

        [JsonPropertyName("anomalySeverity")]
        public AnomalySeverity Severity { get; set; } = AnomalySeverity.Normal;

        public TelemetryPacket() { }

        public TelemetryPacket(string deviceId, string macAddress, SensorCategory sensorType, T value, string location)
        {
            DeviceId = deviceId;
            MacAddress = macAddress;
            SensorType = sensorType;
            Value = value;
            Location = location;
            Timestamp = DateTime.UtcNow;
        }

        public override string ToString() =>
            $"[{Timestamp:HH:mm:ss}] {DeviceId} ({SensorType}): {Value} at {Location}";
    }

    /// <summary>
    /// Non-generic alert record used for client-facing endpoints.
    /// Avoids boxing by using <see cref="double"/> for all numeric values
    /// and a small flag for booleans.
    /// </summary>
    public class AlertRecord
    {
        [JsonPropertyName("deviceId")]
        public string DeviceId { get; set; } = string.Empty;

        [JsonPropertyName("macAddress")]
        public string MacAddress { get; set; } = string.Empty;

        [JsonPropertyName("timestamp")]
        public DateTime Timestamp { get; set; }

        [JsonPropertyName("sensorType")]
        public SensorCategory SensorType { get; set; }

        [JsonPropertyName("location")]
        public string Location { get; set; } = string.Empty;

        [JsonPropertyName("numericValue")]
        public double NumericValue { get; set; }

        [JsonPropertyName("boolValue")]
        public bool BoolValue { get; set; }

        [JsonPropertyName("isBoolean")]
        public bool IsBoolean { get; set; }

        [JsonPropertyName("isAnomaly")]
        public bool IsAnomaly { get; set; }

        [JsonPropertyName("anomalySeverity")]
        public AnomalySeverity Severity { get; set; }
    }
}