// Autor: David Vepřek
using HospitalScheduler.Models;
using HospitalScheduler.Rules;
using System;

namespace HospitalScheduler.Solver
{
    public class SimpleSolver
    {
        private readonly HospitalConfig _config;
        private readonly List<IRule> _rules;
        private readonly List<Schedule> _sampleSolutions = new();
        private int _maxStoredSamples;
        private long? _limit;

        public long TotalFoundCount { get; private set; }

        public SimpleSolver(HospitalConfig config, List<IRule> rules)
        {
            _config = config;
            _rules = rules;
        }

        public List<Schedule> Solve(long? limit = null, int maxStoredSamples = 5)
        {
            _sampleSolutions.Clear();
            TotalFoundCount = 0;
            _limit = limit;
            _maxStoredSamples = maxStoredSamples;

            var schedule = new Schedule(_config);
            Backtrack(schedule, shiftIndex: 0, startDoctorId: 0);
            return _sampleSolutions;
        }

        private void Backtrack(Schedule schedule, int shiftIndex, int startDoctorId)
        {
            if (_limit.HasValue && TotalFoundCount >= _limit.Value)
                return;

            if (shiftIndex == schedule.Shifts.Count)
            {
                if (AreCompleteRulesValid(schedule))
                {
                    TotalFoundCount++;
                    if (_sampleSolutions.Count < _maxStoredSamples)
                    {
                        _sampleSolutions.Add(schedule.Clone());
                    }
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
                if (_limit.HasValue && TotalFoundCount >= _limit.Value)
                    return;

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
