using System;
using System.Collections.Generic;
using System.Text;

namespace SmartX.Shared.DTOs
{
    public class SensorStats
    {
        public int TotalSensors { get; set; }
        public int ActiveSensors { get; set; }
        public int ActiveAlerts { get; set; }
        public int TotalPackets { get; set; }
        public int AnomalyCount { get; set; }
        public double AnomalyPercentage => TotalPackets > 0 ? (AnomalyCount / (double)TotalPackets) * 100 : 0;
    }
}
