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
        private readonly int? _fromDay;
        private readonly int? _toDay;
        private readonly ShiftType? _shiftType;

        public string Name => "ShiftCount";

        public ShiftCountRule(int doctorId, int? minShifts, int? maxShifts,
            int? fromDay = null, int? toDay = null, ShiftType? shiftType = null)
        {
            _doctorId = doctorId;
            _minShifts = minShifts;
            _maxShifts = maxShifts;
            _fromDay = fromDay;
            _toDay = toDay;
            _shiftType = shiftType;
        }

        public bool IsValidPartial(Schedule schedule, int shiftIndex, int doctorId)
        {
            int currentDay = schedule.Shifts[shiftIndex].Day;

            if (_minShifts.HasValue && _toDay.HasValue && currentDay > _toDay.Value)
            {
                if (CountDoctorShifts(schedule) < _minShifts.Value)
                    return false;
            }

            if (doctorId == _doctorId && _maxShifts.HasValue)
            {
                if (CountDoctorShifts(schedule) > _maxShifts.Value)
                    return false;
            }

            return true;
        }

        public bool IsValidComplete(Schedule schedule)
        {
            int count = CountDoctorShifts(schedule);
            if (_minShifts.HasValue && count < _minShifts.Value) return false;
            if (_maxShifts.HasValue && count > _maxShifts.Value) return false;
            return true;
        }

        private int CountDoctorShifts(Schedule schedule)
        {
            int count = 0;
            foreach (var shift in schedule.Shifts)
            {
                if (_fromDay.HasValue && shift.Day < _fromDay.Value) continue;
                if (_toDay.HasValue && shift.Day > _toDay.Value) continue;
                if (_shiftType.HasValue && shift.Type != _shiftType.Value) continue;

                if (shift.DoctorIds.Contains(_doctorId))
                    count++;
            }
            return count;
        }
    }
}
