// Autor: David Vepřek

using HospitalScheduler.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HospitalScheduler.Rules
{
    public class MaxOneShiftPerDayRule : IRule
    {
        public string Name => "MaxOneShiftPerDay";

        public bool IsValidPartial(Schedule schedule, int shiftIndex, int doctorId)
        {
            int currentDay = schedule.Shifts[shiftIndex].Day;
            int countToday = 0;

            foreach (var shift in schedule.Shifts)
            {
                if (shift.Day == currentDay && shift.DoctorIds.Contains(doctorId))
                {
                    countToday++;
                }
            }

            return countToday <= 1;
        }

        public bool IsValidComplete(Schedule schedule) => true;
    }
}
