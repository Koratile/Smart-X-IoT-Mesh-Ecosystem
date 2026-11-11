using System.Text.Json;
using System.Text.Json.Serialization;
using SmartX.Shared.Models;

namespace SmartX.Shared.DTOs
{
    /// <summary>
    /// DTO for ingesting telemetry via POST /api/v1/telemetry/{dataType}.
    /// The Value is a JsonElement so it can carry double, int, or bool payloads.
    /// </summary>
    public class TelemetryIngestRequest
    {
        [JsonPropertyName("deviceId")]
        public string DeviceId { get; set; } = string.Empty;

        [JsonPropertyName("macAddress")]
        public string MacAddress { get; set; } = string.Empty;

        [JsonPropertyName("location")]
        public string Location { get; set; } = string.Empty;

        [JsonPropertyName("sensorType")]
        public SensorCategory SensorType { get; set; }

        [JsonPropertyName("value")]
        public JsonElement Value { get; set; }

        /// <summary>
        /// Reads the value as a double (float payloads).
        /// </summary>
        public double AsDouble()
        {
            if (Value.ValueKind == JsonValueKind.Number)
                return Value.GetDouble();

            if (Value.ValueKind == JsonValueKind.String &&
                double.TryParse(Value.GetString(), out var parsed))
                return parsed;

            return 0;
        }

        /// <summary>
        /// Reads the value as an int (power / wattage payloads).
        /// </summary>
        public int AsInt()
        {
            if (Value.ValueKind == JsonValueKind.Number)
            {
                // Try GetInt32 first; fall back to rounding if the JSON number is a decimal
                if (Value.TryGetInt32(out var i))
                    return i;

                return (int)Math.Round(Value.GetDouble());
            }

            if (Value.ValueKind == JsonValueKind.String &&
                int.TryParse(Value.GetString(), out var parsed))
                return parsed;

            return 0;
        }

        /// <summary>
        /// Reads the value as a bool (valve / relay state payloads).
        /// </summary>
        public bool AsBool()
        {
            return Value.ValueKind switch
            {
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                JsonValueKind.Number => Value.GetDouble() != 0,
                JsonValueKind.String => bool.TryParse(Value.GetString(), out var b) && b,
                _ => false
            };
        }
    }
}