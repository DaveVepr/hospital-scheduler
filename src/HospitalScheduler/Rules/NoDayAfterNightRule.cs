// Autor: David Vepřek

using HospitalScheduler.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HospitalScheduler.Rules
{
    public class NoDayAfterNightRule : IRule
    {
        public string Name => "NoDayAfterNight";

        public bool IsValidPartial(Schedule schedule, int shiftIndex, int doctorId)
        {
            Shift currentShift = schedule.Shifts[shiftIndex];

            if (currentShift.Type != ShiftType.Day || shiftIndex == 0)
                return true;

            Shift previousNightShift = schedule.Shifts[shiftIndex - 1];
            return !previousNightShift.DoctorIds.Contains(doctorId);
        }

        public bool IsValidComplete(Schedule schedule) => true;
    }
}
