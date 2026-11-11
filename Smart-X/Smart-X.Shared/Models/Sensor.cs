using System;
using System.Text.Json.Serialization;

namespace SmartX.Shared.Models
{
    public class Sensor
    {
        [JsonPropertyName("deviceId")]
        public string DeviceId { get; set; } = string.Empty;

        [JsonPropertyName("macAddress")]
        public string MacAddress { get; set; } = string.Empty;

        [JsonPropertyName("location")]
        public string Location { get; set; } = string.Empty;

        [JsonPropertyName("category")]
        public SensorCategory Category { get; set; }

        [JsonPropertyName("isActive")]
        public bool IsActive { get; set; } = true;

        [JsonPropertyName("registeredAt")]
        public DateTime RegisteredAt { get; set; }

        [JsonPropertyName("lastReading")]
        public DateTime? LastReading { get; set; }

        [JsonPropertyName("lastValue")]
        public string? LastValue { get; set; }

        [JsonPropertyName("attachmentPath")]
        public string? AttachmentPath { get; set; }
    }
}
