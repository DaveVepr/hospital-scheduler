using HospitalScheduler.Models;
using HospitalScheduler.Rules;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HospitalScheduler.Solver
{
    public class SimpleSolver
    {
        private readonly HospitalConfig _config;
        private readonly List<IRule> _rules;
        private readonly List<Schedule> _solutions = new();

        public SimpleSolver(HospitalConfig config, List<IRule> rules)
        {
            _config = config;
            _rules = rules;
        }

        public List<Schedule> Solve()
        {
            _solutions.Clear();
            var schedule = new Schedule(_config);
            Backtrack(schedule, shiftIndex: 0, startDoctorId: 0);
            return _solutions;
        }

        private void Backtrack(Schedule schedule, int shiftIndex, int startDoctorId)
        {
            if (shiftIndex == schedule.Shifts.Count)
            {
                if (AreCompleteRulesValid(schedule))
                {
                    _solutions.Add(schedule.Clone());
                }
                return;
            }

            Shift currentShift = schedule.Shifts[shiftIndex];

            if (currentShift.DoctorIds.Count == currentShift.RequiredDoctors)
            {
                Backtrack(schedule, shiftIndex + 1, 0);
                return;
            }

            for (int docId = startDoctorId; docId < _config.Doctors.Count; docId++)
            {
                currentShift.DoctorIds.Add(docId);

                if (ArePartialRulesValid(schedule, shiftIndex, docId))
                {
                    Backtrack(schedule, shiftIndex, docId + 1);
                }

                currentShift.DoctorIds.RemoveAt(currentShift.DoctorIds.Count - 1);
            }
        }

        private bool ArePartialRulesValid(Schedule schedule, int shiftIndex, int doctorId)
        {
            foreach (var rule in _rules)
            {
                if (!rule.IsValidPartial(schedule, shiftIndex, doctorId))
                    return false;
            }
            return true;
        }

        private bool AreCompleteRulesValid(Schedule schedule)
        {
            foreach (var rule in _rules)
            {
                if (!rule.IsValidComplete(schedule))
                    return false;
            }
            return true;
        }
    }
}
