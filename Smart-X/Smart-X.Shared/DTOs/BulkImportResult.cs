using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace SmartX.Shared.DTOs
{
    public class BulkImportResult
    {
        [JsonPropertyName("totalParsed")]
        public int TotalParsed { get; set; }

        [JsonPropertyName("imported")]
        public int Imported { get; set; }

        [JsonPropertyName("skipped")]
        public int Skipped { get; set; }

        [JsonPropertyName("errors")]
        public List<string> Errors { get; set; } = new();

        [JsonPropertyName("devices")]
        public List<BulkDeviceRecord> Devices { get; set; } = new();
    }

    public class BulkDeviceRecord
    {
        [JsonPropertyName("deviceId")]
        public string DeviceId { get; set; } = string.Empty;

        [JsonPropertyName("macAddress")]
        public string MacAddress { get; set; } = string.Empty;

        [JsonPropertyName("location")]
        public string Location { get; set; } = string.Empty;

        [JsonPropertyName("category")]
        public string Category { get; set; } = string.Empty;
    }
}