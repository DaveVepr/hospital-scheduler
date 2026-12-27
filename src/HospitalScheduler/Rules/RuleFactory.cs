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
                        rules.Add(new UnavailableDaysRule(
                            FindDoctorId(config, rc.Doctor),
                            rc.Days ?? new List<int>()));
                        break;

                    case "AllowedShiftType":
                        ShiftType allowed = Enum.Parse<ShiftType>(rc.ShiftType ?? "", ignoreCase: true);
                        rules.Add(new AllowedShiftTypeRule(
                            FindDoctorId(config, rc.Doctor), allowed, rc.FromDay, rc.ToDay));
                        break;

                    case "ShiftCount":
                        ShiftType? countType = string.IsNullOrWhiteSpace(rc.ShiftType)
                            ? null
                            : Enum.Parse<ShiftType>(rc.ShiftType, ignoreCase: true);
                        rules.Add(new ShiftCountRule(
                            FindDoctorId(config, rc.Doctor), rc.Min, rc.Max, rc.FromDay, rc.ToDay, countType));
                        break;

                    case "RequiredQualification":
                        rules.Add(new RequiredQualificationRule(rc.Qualification ?? "", rc.Min ?? 1));
                        break;

                    case "ForbiddenPair":
                        rules.Add(new ForbiddenPairRule(
                            FindDoctorId(config, rc.Doctor),
                            FindDoctorId(config, rc.Doctor2),
                            rc.ExceptWeekends));
                        break;

                    case "RequiresColleague":
                        var colleagues = (rc.Doctors ?? new List<string>()).Select(name => FindDoctorId(config, name));
                        rules.Add(new RequiresColleagueRule(FindDoctorId(config, rc.Doctor), colleagues));
                        break;

                    case "NoConsecutiveNights":
                        int? nightDoc = string.IsNullOrWhiteSpace(rc.Doctor) ? null : FindDoctorId(config, rc.Doctor);
                        rules.Add(new NoConsecutiveNightsRule(nightDoc));
                        break;

                    case "MaxConsecutiveDays":
                        int? streakDoc = string.IsNullOrWhiteSpace(rc.Doctor) ? null : FindDoctorId(config, rc.Doctor);
                        rules.Add(new MaxConsecutiveDaysRule(rc.Max ?? 1, streakDoc));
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
                throw new ArgumentException($"Lékař '{doctorName}' použitý v pravidle nebyl nalezen.");

            return index;
        }
    }
}
