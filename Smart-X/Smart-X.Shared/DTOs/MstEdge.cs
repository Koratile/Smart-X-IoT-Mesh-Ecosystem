using System.Text.Json.Serialization;

namespace SmartX.Shared.DTOs
{
    public class MstEdge
    {
        [JsonPropertyName("from")]
        public string From { get; set; } = string.Empty;

        [JsonPropertyName("to")]
        public string To { get; set; } = string.Empty;

        [JsonPropertyName("distance")]
        public int Distance { get; set; }
    }
}