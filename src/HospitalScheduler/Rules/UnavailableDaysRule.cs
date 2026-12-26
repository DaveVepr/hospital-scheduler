// Autor: David Vepřek

using HospitalScheduler.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HospitalScheduler.Rules
{
    public class UnavailableDaysRule : IRule
    {
        private readonly int _doctorId;
        private readonly HashSet<int> _blockedDays;

        public string Name => "UnavailableDays";

        public UnavailableDaysRule(int doctorId, IEnumerable<int> blockedDays)
        {
            _doctorId = doctorId;
            _blockedDays = new HashSet<int>(blockedDays);
        }

        public bool IsValidPartial(Schedule schedule, int shiftIndex, int doctorId)
        {
            if (doctorId != _doctorId)
                return true;

            int currentDay = schedule.Shifts[shiftIndex].Day;
            return !_blockedDays.Contains(currentDay);
        }

        public bool IsValidComplete(Schedule schedule) => true;
    }
}
