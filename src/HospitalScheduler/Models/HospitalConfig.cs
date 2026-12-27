// Autor: David Vepřek

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HospitalScheduler.Models
{
    public class HospitalConfig
    {
        public string HospitalName { get; set; } = "";
        public int DaysCount { get; set; }
        public int DefaultDayDoctors { get; set; }
        public int DefaultNightDoctors { get; set; }
        public int? WeekendDayDoctors { get; set; }
        public int? WeekendNightDoctors { get; set; }
        public List<DoctorConfig> Doctors { get; set; } = new();
        public List<RuleConfig> Rules { get; set; } = new();
    }

    public class DoctorConfig
    {
        public string Name { get; set; } = "";
        public List<string> Qualifications { get; set; } = new();
    }

    public class RuleConfig
    {
        public string Type { get; set; } = "";
        public string? Doctor { get; set; }
        public string? Doctor2 { get; set; }
        public List<string>? Doctors { get; set; }
        public List<int>? Days { get; set; }
        public string? ShiftType { get; set; }
        public string? Qualification { get; set; }
        public int? Min { get; set; }
        public int? Max { get; set; }
        public int? FromDay { get; set; }
        public int? ToDay { get; set; }
        public bool ExceptWeekends { get; set; }
    }
}
