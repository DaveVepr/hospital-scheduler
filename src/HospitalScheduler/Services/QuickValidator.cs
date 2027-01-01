// Autor: David Vepřek
using HospitalScheduler.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HospitalScheduler.Services
{
    public static class QuickValidator
    {
        public static List<string> Validate(HospitalConfig config)
        {
            var errors = new List<string>();

            if (config.DaysCount <= 0)
                errors.Add("Počet dnů (daysCount) musí být alespoň 1.");

            if (config.DefaultDayDoctors <= 0 || config.DefaultNightDoctors <= 0)
                errors.Add("Počet lékařů na denní i noční směně musí být alespoň 1.");

            if ((config.WeekendDayDoctors.HasValue && config.WeekendDayDoctors.Value <= 0)
                || (config.WeekendNightDoctors.HasValue && config.WeekendNightDoctors.Value <= 0))
                errors.Add("Počet lékařů na víkendové směně musí být alespoň 1.");

            if (config.Doctors.Count == 0)
            {
                errors.Add("V konfiguraci není žádný lékař.");
                return errors;
            }

            bool hasMaxOnePerDay = config.Rules.Any(r => r.Type == "MaxOneShiftPerDay");
            var tempSchedule = new Schedule(config);

            // Kontrola počtu dostupných lékařů pro každý den
            for (int day = 0; day < config.DaysCount; day++)
            {
                int dayReq = tempSchedule.Shifts[day * 2].RequiredDoctors;
                int nightReq = tempSchedule.Shifts[day * 2 + 1].RequiredDoctors;
                int needed = hasMaxOnePerDay ? (dayReq + nightReq) : Math.Max(dayReq, nightReq);

                var unavailable = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var rule in config.Rules)
                {
                    if (rule.Type == "UnavailableDays" && rule.Doctor != null && rule.Days != null && rule.Days.Contains(day))
                        unavailable.Add(rule.Doctor);
                }

                int available = config.Doctors.Count - unavailable.Count;
                if (available < needed)
                    errors.Add($"Den {day + 1}: je potřeba {needed} lékařů, ale dostupných je jen {available}.");
            }

            // Kontrola rozporů v pravidlech (Min > Max, nedostatek kvalifikovaných lékařů)
            foreach (var rule in config.Rules)
            {
                if (rule.Type == "ShiftCount" && rule.Min.HasValue && rule.Max.HasValue && rule.Min.Value > rule.Max.Value)
                    errors.Add($"Pravidlo ShiftCount pro '{rule.Doctor}' má Min ({rule.Min}) větší než Max ({rule.Max}).");

                if (rule.Type == "RequiredQualification" && !string.IsNullOrWhiteSpace(rule.Qualification))
                {
                    int minNeeded = rule.Min ?? 1;
                    int qualifiedCount = config.Doctors.Count(doc =>
                        doc.Qualifications.Contains(rule.Qualification, StringComparer.OrdinalIgnoreCase));

                    if (qualifiedCount < minNeeded)
                        errors.Add($"Kvalifikaci '{rule.Qualification}' má jen {qualifiedCount} lékařů, ale směna vyžaduje {minNeeded}.");
                    else if (hasMaxOnePerDay && qualifiedCount < minNeeded * 2)
                        errors.Add($"S pravidlem MaxOneShiftPerDay nestačí {qualifiedCount} lékařů s kvalifikací '{rule.Qualification}' na pokrytí denní i noční směny.");
                }
            }

            return errors;
        }
    }
}
