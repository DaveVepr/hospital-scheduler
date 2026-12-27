// Autor: David Vepřek
using HospitalScheduler.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HospitalScheduler.Rules
{
    public class RequiresColleagueRule : IRule
    {
        private readonly int _doctorId;
        private readonly HashSet<int> _allowedColleagues;

        public string Name => "RequiresColleague";

        public RequiresColleagueRule(int doctorId, IEnumerable<int> allowedColleagues)
        {
            _doctorId = doctorId;
            _allowedColleagues = new HashSet<int>(allowedColleagues);
        }

        public bool IsValidPartial(Schedule schedule, int shiftIndex, int doctorId)
        {
            Shift shift = schedule.Shifts[shiftIndex];
            if (shift.DoctorIds.Count < shift.RequiredDoctors)
                return true;

            if (!shift.DoctorIds.Contains(_doctorId))
                return true;

            foreach (int id in shift.DoctorIds)
            {
                if (_allowedColleagues.Contains(id))
                    return true;
            }

            return false;
        }

        public bool IsValidComplete(Schedule schedule) => true;
    }
}
