// Autor: David Vepřek

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HospitalScheduler.Models
{
    public enum ShiftType
    {
        Day,
        Night
    }

    public class Shift
    {
        public int Day { get; }
        public ShiftType Type { get; }
        public int RequiredDoctors { get; }
        public List<int> DoctorIds { get; } = new();

        public Shift(int day, ShiftType type, int requiredDoctors)
        {
            Day = day;
            Type = type;
            RequiredDoctors = requiredDoctors;
        }
    }

    public class Schedule
    {
        public HospitalConfig Config { get; }
        public List<Shift> Shifts { get; } = new();

        public Schedule(HospitalConfig config)
        {
            Config = config;
            for (int day = 0; day < config.DaysCount; day++)
            {
                Shifts.Add(new Shift(day, ShiftType.Day, config.DefaultDayDoctors));
                Shifts.Add(new Shift(day, ShiftType.Night, config.DefaultNightDoctors));
            }
        }

        public Schedule Clone()
        {
            var copy = new Schedule(Config);
            for (int i = 0; i < Shifts.Count; i++)
            {
                copy.Shifts[i].DoctorIds.AddRange(Shifts[i].DoctorIds);
            }
            return copy;
        }

        public string ToReadableString()
        {
            var lines = new List<string>();
            for (int day = 0; day < Config.DaysCount; day++)
            {
                var dayShift = Shifts[day * 2];
                var nightShift = Shifts[day * 2 + 1];

                string dayNames = string.Join(", ", dayShift.DoctorIds.Select(id => Config.Doctors[id].Name));
                string nightNames = string.Join(", ", nightShift.DoctorIds.Select(id => Config.Doctors[id].Name));

                lines.Add($"  Den {day + 1}: Denní [{dayNames}] | Noční [{nightNames}]");
            }
            return string.Join(Environment.NewLine, lines);
        }
    }
}
