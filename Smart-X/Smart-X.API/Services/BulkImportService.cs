using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using SmartX.Shared.DTOs;
using SmartX.Shared.Models;

namespace SmartX.API.Services
{
    /// <summary>
    /// Parses uploaded device lists (.txt or .csv) and registers each row.
    ///
    /// Expected format — one device per line:
    ///   DEVICE_ID,MAC_ADDRESS,LOCATION,CATEGORY
    ///   ESP32-101,AA:BB:CC:DD:EE:10,Hydroponic Zone C - SubZone 1,Environmental
    ///
    /// Category must be one of: Environmental, PowerConsumption, Actuator
    /// Lines starting with # and blank lines are ignored.
    /// </summary>
    public class BulkImportService
    {
        private readonly SensorService _sensors;

        public BulkImportService(SensorService sensors)
        {
            _sensors = sensors;
        }

        public async Task<BulkImportResult> ImportAsync(IFormFile file)
        {
            var result = new BulkImportResult();

            if (file == null || file.Length == 0)
            {
                result.Errors.Add("No file provided or file is empty.");
                return result;
            }

            using var reader = new StreamReader(file.OpenReadStream(), Encoding.UTF8);
            string? line;
            int lineNumber = 0;

            while ((line = await reader.ReadLineAsync()) != null)
            {
                lineNumber++;

                var trimmed = line.Trim();
                if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith("#"))
                    continue;

                result.TotalParsed++;

                var parts = trimmed.Split(',', StringSplitOptions.TrimEntries);
                if (parts.Length < 4)
                {
                    result.Errors.Add($"Line {lineNumber}: expected 4 comma-separated fields, got {parts.Length}");
                    result.Skipped++;
                    continue;
                }

                var deviceId = parts[0];
                var mac = parts[1];
                var location = parts[2];
                var categoryText = parts[3];

                if (!Enum.TryParse<SensorCategory>(categoryText, ignoreCase: true, out var category))
                {
                    result.Errors.Add($"Line {lineNumber}: unknown category '{categoryText}'");
                    result.Skipped++;
                    continue;
                }

                var record = new BulkDeviceRecord
                {
                    DeviceId = deviceId,
                    MacAddress = mac,
                    Location = location,
                    Category = category.ToString()
                };

                try
                {
                    var sensor = new Sensor
                    {
                        DeviceId = deviceId,
                        MacAddress = mac,
                        Location = location,
                        Category = category
                    };

                    _sensors.RegisterSensor(sensor);

                    result.Imported++;
                    result.Devices.Add(record);
                }
                catch (Exception ex)
                {
                    result.Errors.Add($"Line {lineNumber}: {ex.Message}");
                    result.Skipped++;
                }
            }

            return result;
        }
    }
}