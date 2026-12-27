// Autor: David Vepřek
using HospitalScheduler.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HospitalScheduler.Rules
{
    public class NoConsecutiveNightsRule : IRule
    {
        private readonly int? _doctorId;

        public string Name => "NoConsecutiveNights";

        public NoConsecutiveNightsRule(int? doctorId = null)
        {
            _doctorId = doctorId;
        }

        public bool IsValidPartial(Schedule schedule, int shiftIndex, int doctorId)
        {
            if (_doctorId.HasValue && doctorId != _doctorId.Value)
                return true;

            Shift shift = schedule.Shifts[shiftIndex];
            if (shift.Type != ShiftType.Night || shiftIndex < 2)
                return true;

            Shift previousNight = schedule.Shifts[shiftIndex - 2];
            return !previousNight.DoctorIds.Contains(doctorId);
        }

        public bool IsValidComplete(Schedule schedule) => true;
    }
}
