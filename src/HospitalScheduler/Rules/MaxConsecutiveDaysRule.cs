// Autor: David Vepřek
using HospitalScheduler.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HospitalScheduler.Rules
{
    public class MaxConsecutiveDaysRule : IRule
    {
        private readonly int? _doctorId;
        private readonly int _maxDays;

        public string Name => "MaxConsecutiveDays";

        public MaxConsecutiveDaysRule(int maxDays, int? doctorId = null)
        {
            _maxDays = maxDays;
            _doctorId = doctorId;
        }

        public bool IsValidPartial(Schedule schedule, int shiftIndex, int doctorId)
        {
            if (_doctorId.HasValue && doctorId != _doctorId.Value)
                return true;

            int currentDay = schedule.Shifts[shiftIndex].Day;
            int streak = 0;

            for (int day = currentDay; day >= 0; day--)
            {
                bool worked = schedule.Shifts[day * 2].DoctorIds.Contains(doctorId)
                           || schedule.Shifts[day * 2 + 1].DoctorIds.Contains(doctorId);
                if (worked)
                    streak++;
                else
                    break;
            }

            return streak <= _maxDays;
        }

        public bool IsValidComplete(Schedule schedule) => true;
    }
}
