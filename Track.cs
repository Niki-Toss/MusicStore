using System;
using System.ComponentModel;

namespace MusicStore
{
    public class Track : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        private int _number;

        public Track(int id, string name, double duration, double size, double cost)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(id);
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(duration, TimeSpan.MaxValue.TotalMilliseconds);

            Id = id;
            Name = name;
            Duration = ValidateNumber(duration, nameof(duration));
            Size = ValidateNumber(size, nameof(size));
            Cost = ValidateNumber(cost, nameof(cost));
        }

        public int Id { get; }
        public string Name { get; }
        public double Cost { get; }

        // В таблице длительность указана в миллисекундах, размер в байтах.
        public double Duration { get; }
        public double Size { get; }
        public long DurationSeconds => (long)(Duration / 1000);
        public string DurationFormatted => $"{DurationSeconds / 60}:{DurationSeconds % 60:D2}";
        public double SizeMB => Math.Round(Size / (1024 * 1024), 2);

        public bool IsSelected { get; set; }

        public int Number
        {
            get => _number;
            set
            {
                if (_number == value)
                    return;

                _number = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Number)));
            }
        }

        private static double ValidateNumber(double value, string parameter)
        {
            if (!double.IsFinite(value) || value < 0)
                throw new ArgumentOutOfRangeException(parameter, "Значение должно быть конечным и неотрицательным.");

            return value;
        }

        public override string ToString()
        {
            return $"{Id}. {Name} [{DurationFormatted}] — {SizeMB:F2} МБ — {Cost} руб.";
        }
    }
}
