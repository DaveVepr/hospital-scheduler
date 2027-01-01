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
            int day = schedule.Shifts[shiftIndex].Day;
            int countToday = 0;

            if (schedule.Shifts[day * 2].DoctorIds.Contains(doctorId)) countToday++;
            if (schedule.Shifts[day * 2 + 1].DoctorIds.Contains(doctorId)) countToday++;

            return countToday <= 1;
        }

        public bool IsValidComplete(Schedule schedule) => true;
    }
}
