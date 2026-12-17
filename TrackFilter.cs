using System;
using System.Globalization;

namespace MusicStore
{
    public class TrackFilter
    {
        private readonly string _name;
        private readonly (double Min, double Max) _cost;
        private readonly (double Min, double Max) _seconds;
        private readonly (double Min, double Max) _megabytes;

        public TrackFilter(string name, string costMin, string costMax,
            string durationMin, string durationMax, string sizeMin, string sizeMax)
        {
            _name = name.Trim();
            _cost = ParseRange("Цена", costMin, costMax);
            _seconds = ParseRange("Длительность", durationMin, durationMax);
            _megabytes = ParseRange("Размер", sizeMin, sizeMax);
        }

        public bool Matches(Track track)
        {
            return track.Name.Contains(_name, StringComparison.OrdinalIgnoreCase)
                && track.Cost >= _cost.Min && track.Cost <= _cost.Max
                && track.DurationSeconds >= _seconds.Min && track.DurationSeconds <= _seconds.Max
                && track.SizeMB >= _megabytes.Min && track.SizeMB <= _megabytes.Max;
        }

        private static (double Min, double Max) ParseRange(string label, string from, string to)
        {
            double min = ParseBound($"{label} от", from, 0);
            double max = ParseBound($"{label} до", to, double.MaxValue);
            if (min > max)
                throw new FormatException($"{label}: значение «от» не должно превышать «до».");

            return (min, max);
        }

        private static double ParseBound(string label, string text, double defaultValue)
        {
            if (string.IsNullOrWhiteSpace(text))
                return defaultValue;

            const NumberStyles style = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;
            if (!double.TryParse(text.Trim().Replace(',', '.'), style, CultureInfo.InvariantCulture, out double value)
                || !double.IsFinite(value) || value < 0)
                throw new FormatException($"«{label}»: введите неотрицательное число или оставьте поле пустым.");

            return value;
        }
    }
}
