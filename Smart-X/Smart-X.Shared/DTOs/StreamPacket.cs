using SmartX.Shared.Models;
using System;

namespace SmartX.Shared.DTOs
{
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