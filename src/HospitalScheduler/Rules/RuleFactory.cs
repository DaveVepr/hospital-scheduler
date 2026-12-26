// Autor: David Vepřek

using HospitalScheduler.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HospitalScheduler.Rules
{
    public static class RuleFactory
    {
        public static List<IRule> CreateRules(HospitalConfig config)
        {
            var rules = new List<IRule>();

            foreach (var rc in config.Rules)
            {
                switch (rc.Type)
                {
                    case "MaxOneShiftPerDay":
                        rules.Add(new MaxOneShiftPerDayRule());
                        break;

                    case "NoDayAfterNight":
                        rules.Add(new NoDayAfterNightRule());
                        break;

                    case "UnavailableDays":
                        int unavailDocId = FindDoctorId(config, rc.Doctor);
                        rules.Add(new UnavailableDaysRule(unavailDocId, rc.Days ?? new List<int>()));
                        break;

                    case "AllowedShiftType":
                        int shiftDocId = FindDoctorId(config, rc.Doctor);
                        ShiftType shiftType = Enum.Parse<ShiftType>(rc.ShiftType ?? "", ignoreCase: true);
                        rules.Add(new AllowedShiftTypeRule(shiftDocId, shiftType, rc.FromDay, rc.ToDay));
                        break;

                    case "ShiftCount":
                        int countDocId = FindDoctorId(config, rc.Doctor);
                        rules.Add(new ShiftCountRule(countDocId, rc.Min, rc.Max));
                        break;

                    default:
                        throw new ArgumentException($"Neznámý typ pravidla v konfiguraci: '{rc.Type}'.");
                }
            }

            return rules;
        }

        private static int FindDoctorId(HospitalConfig config, string? doctorName)
        {
            int index = config.Doctors.FindIndex(d =>
                d.Name.Equals(doctorName, StringComparison.OrdinalIgnoreCase));

            if (index == -1)
            {
                throw new ArgumentException($"Lékař '{doctorName}' použitý v pravidle nebyl nalezen.");
            }

            return index;
        }
    }
}
