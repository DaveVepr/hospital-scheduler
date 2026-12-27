// Autor: David Vepřek
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using HospitalScheduler.Models;

namespace HospitalScheduler.Rules
{
    public class ForbiddenPairRule : IRule
    {
        private readonly int _doctor1Id;
        private readonly int _doctor2Id;
        private readonly bool _exceptWeekends;

        public string Name => "ForbiddenPair";

        public ForbiddenPairRule(int doctor1Id, int doctor2Id, bool exceptWeekends = false)
        {
            _doctor1Id = doctor1Id;
            _doctor2Id = doctor2Id;
            _exceptWeekends = exceptWeekends;
        }

        public bool IsValidPartial(Schedule schedule, int shiftIndex, int doctorId)
        {
            if (doctorId != _doctor1Id && doctorId != _doctor2Id)
                return true;

            Shift shift = schedule.Shifts[shiftIndex];
            bool isWeekend = (shift.Day % 7 == 5) || (shift.Day % 7 == 6);
            if (_exceptWeekends && isWeekend)
                return true;

            return !(shift.DoctorIds.Contains(_doctor1Id) && shift.DoctorIds.Contains(_doctor2Id));
        }

        public bool IsValidComplete(Schedule schedule) => true;
    }
}
