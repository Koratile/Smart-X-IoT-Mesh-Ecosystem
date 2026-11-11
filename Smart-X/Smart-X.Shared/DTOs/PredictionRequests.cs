using System.Text.Json.Serialization;

namespace SmartX.Shared.DTOs
{
    public class SearchRecord
    {
        [JsonPropertyName("term")]
        public string Term { get; set; } = string.Empty;

        [JsonPropertyName("context")]
        public string? Context { get; set; }
    }

    public class CommandRecord
    {
        [JsonPropertyName("deviceId")]
        public string DeviceId { get; set; } = string.Empty;

        [JsonPropertyName("commandType")]
        public string CommandType { get; set; } = string.Empty;
    }

    public class FilterRecord
    {
        [JsonPropertyName("value")]
        public string Value { get; set; } = string.Empty;
    }
}
