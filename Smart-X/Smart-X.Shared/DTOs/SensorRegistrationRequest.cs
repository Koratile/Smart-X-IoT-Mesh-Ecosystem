using System.Text.Json.Serialization;
using SmartX.Shared.Models;

namespace SmartX.Shared.DTOs
{
    /// DTO for registering a new sensor via POST /api/v1/sensors.
    /// MUST be public so the API project can access it.
    public class SensorRegistrationRequest  
    {
        [JsonPropertyName("deviceId")]
        public string DeviceId { get; set; } = string.Empty;

        [JsonPropertyName("macAddress")]
        public string MacAddress { get; set; } = string.Empty;

        [JsonPropertyName("location")]
        public string Location { get; set; } = string.Empty;

        [JsonPropertyName("category")]
        public SensorCategory Category { get; set; }
    }
}