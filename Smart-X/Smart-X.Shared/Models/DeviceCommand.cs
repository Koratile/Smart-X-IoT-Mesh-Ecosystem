using System;
using System.Text.Json.Serialization;

namespace SmartX.Shared.Models
{
    /// <summary>
    /// A manual override command issued to a device (e.g. open valve, toggle relay).
    /// Stored on a Stack so it can be undone.
    /// </summary>
    public class DeviceCommand
    {
        [JsonPropertyName("commandId")]
        public string CommandId { get; set; } = Guid.NewGuid().ToString("N")[..8];

        [JsonPropertyName("deviceId")]
        public string DeviceId { get; set; } = string.Empty;

        [JsonPropertyName("macAddress")]
        public string MacAddress { get; set; } = string.Empty;

        [JsonPropertyName("commandType")]
        public string CommandType { get; set; } = string.Empty;

        [JsonPropertyName("undone")]
        public bool Undone { get; set; }

        [JsonPropertyName("undoneAt")]
        public DateTime? UndoneAt { get; set; }

        [JsonPropertyName("payload")]
        public string Payload { get; set; } = string.Empty;

        [JsonPropertyName("issuedAt")]
        public DateTime IssuedAt { get; set; } = DateTime.UtcNow;
    }

    public enum CommandTypeEnum
    {
        TriggerPump,
        ToggleRelay,
        OpenValve,
        CloseValve,
        Reboot,
        ResetThresholds
    }
}