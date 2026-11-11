namespace SmartX.Shared.Models
{
    /// Sensor reading with operator overloading for aggregation and comparison
    public class SensorReading
    {
        public string DeviceId { get; set; } = string.Empty;
        public double Value { get; set; }
        public string Unit { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
        public SensorCategory Category { get; set; }

        public SensorReading() { }

        public SensorReading(string deviceId, double value, string unit, SensorCategory category)
        {
            DeviceId = deviceId;
            Value = value;
            Unit = unit;
            Category = category;
            Timestamp = DateTime.UtcNow;
        }

        // Operator overloading: Adding two sensor readings (aggregation)
        // Example: Meter3 = Meter1 + Meter2 (aggregate load)
        public static SensorReading operator +(SensorReading a, SensorReading b)
        {
            if (a.Unit != b.Unit)
            {
                throw new InvalidOperationException($"Cannot add sensors with different units: {a.Unit} vs {b.Unit}");
            }

            return new SensorReading
            {
                DeviceId = $"Aggregated_{a.DeviceId}_{b.DeviceId}",
                Value = a.Value + b.Value,
                Unit = a.Unit,
                Category = a.Category,
                Timestamp = DateTime.UtcNow
            };
        }

        // Operator overloading: Delta comparison
        public static double operator -(SensorReading a, SensorReading b)
        {
            if (a.Unit != b.Unit)
            {
                throw new InvalidOperationException($"Cannot subtract sensors with different units: {a.Unit} vs {b.Unit}");
            }
            return a.Value - b.Value;
        }

        // Logical comparison: Greater than
        public static bool operator >(SensorReading a, SensorReading b)
        {
            if (a.Unit != b.Unit)
            {
                throw new InvalidOperationException($"Cannot compare sensors with different units: {a.Unit} vs {b.Unit}");
            }
            return a.Value > b.Value;
        }

        public static bool operator <(SensorReading a, SensorReading b)
        {
            if (a.Unit != b.Unit)
            {
                throw new InvalidOperationException($"Cannot compare sensors with different units: {a.Unit} vs {b.Unit}");
            }
            return a.Value < b.Value;
        }

        public static bool operator >=(SensorReading a, SensorReading b)
        {
            if (a.Unit != b.Unit)
            {
                throw new InvalidOperationException($"Cannot compare sensors with different units: {a.Unit} vs {b.Unit}");
            }
            return a.Value >= b.Value;
        }

        public static bool operator <=(SensorReading a, SensorReading b)
        {
            if (a.Unit != b.Unit)
            {
                throw new InvalidOperationException($"Cannot compare sensors with different units: {a.Unit} vs {b.Unit}");
            }
            return a.Value <= b.Value;
        }

        // IoT-specific: Calculate power efficiency (Watts per unit)
        public static double operator /(SensorReading a, SensorReading b)
        {
            if (a.Unit != b.Unit)
            {
                throw new InvalidOperationException($"Cannot divide sensors with different units: {a.Unit} vs {b.Unit}");
            }
            if (Math.Abs(b.Value) < 0.0001)
            {
                throw new DivideByZeroException("Cannot divide by zero sensor reading");
            }
            return a.Value / b.Value;
        }

        public override bool Equals(object? obj)
        {
            if (obj is SensorReading other)
            {
                return DeviceId == other.DeviceId &&
                       Math.Abs(Value - other.Value) < 0.0001 &&
                       Unit == other.Unit;
            }
            return false;
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(DeviceId, Value, Unit);
        }

        public override string ToString()
        {
            return $"[{Timestamp:HH:mm:ss}] {DeviceId}: {Value:F2} {Unit}";
        }
    }
}
