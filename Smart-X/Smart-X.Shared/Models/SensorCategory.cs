using System;
using System.Collections.Generic;
using System.Text;

namespace SmartX.Shared.Models
{
    // Categories of IoT sensors supported by the Smart-X ecosystem.
    public enum SensorCategory
    {
        Environmental = 1,
        PowerConsumption = 2,
        Actuator = 3
    }

    // Severity levels for anomaly detection.
    public enum AnomalySeverity
    {
        Normal = 0,
        Low = 1,
        Medium = 2,
        Critical = 3
    }
}
