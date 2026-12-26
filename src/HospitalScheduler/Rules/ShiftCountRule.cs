// Autor: David Vepřek

using HospitalScheduler.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HospitalScheduler.Rules
{
    public class ShiftCountRule : IRule
    {
        private readonly int _doctorId;
        private readonly int? _minShifts;
        private readonly int? _maxShifts;

        public string Name => "ShiftCount";

        public ShiftCountRule(int doctorId, int? minShifts, int? maxShifts)
        {
            _doctorId = doctorId;
            _minShifts = minShifts;
            _maxShifts = maxShifts;
        }

        public bool IsValidPartial(Schedule schedule, int shiftIndex, int doctorId)
        {
            if (doctorId != _doctorId || !_maxShifts.HasValue)
                return true;

            return CountDoctorShifts(schedule) <= _maxShifts.Value;
        }

        public bool IsValidComplete(Schedule schedule)
        {
            int count = CountDoctorShifts(schedule);

            if (_minShifts.HasValue && count < _minShifts.Value)
                return false;

            if (_maxShifts.HasValue && count > _maxShifts.Value)
                return false;

            return true;
        }

        private int CountDoctorShifts(Schedule schedule)
        {
            int count = 0;
            foreach (var shift in schedule.Shifts)
            {
                if (shift.DoctorIds.Contains(_doctorId))
                    count++;
            }
            return count;
        }
    }
}
