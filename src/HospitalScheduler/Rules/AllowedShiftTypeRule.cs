// Autor: David Vepřek

using HospitalScheduler.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HospitalScheduler.Rules
{
    public class AllowedShiftTypeRule : IRule
    {
        private readonly int _doctorId;
        private readonly ShiftType _allowedType;
        private readonly int? _fromDay;
        private readonly int? _toDay;

        public string Name => "AllowedShiftType";

        public AllowedShiftTypeRule(int doctorId, ShiftType allowedType, int? fromDay = null, int? toDay = null)
        {
            _doctorId = doctorId;
            _allowedType = allowedType;
            _fromDay = fromDay;
            _toDay = toDay;
        }

        public bool IsValidPartial(Schedule schedule, int shiftIndex, int doctorId)
        {
            if (doctorId != _doctorId)
                return true;

            Shift shift = schedule.Shifts[shiftIndex];

            if (_fromDay.HasValue && shift.Day < _fromDay.Value)
                return true;

            if (_toDay.HasValue && shift.Day > _toDay.Value)
                return true;

            return shift.Type == _allowedType;
        }

        public bool IsValidComplete(Schedule schedule) => true;
    }
}
