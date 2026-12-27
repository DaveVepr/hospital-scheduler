// Autor: David Vepřek
using HospitalScheduler.Models;

namespace HospitalScheduler.Rules
{
    public class RequiredQualificationRule : IRule
    {
        private readonly string _qualification;
        private readonly int _minCount;

        public string Name => "RequiredQualification";

        public RequiredQualificationRule(string qualification, int minCount = 1)
        {
            _qualification = qualification;
            _minCount = minCount;
        }

        public bool IsValidPartial(Schedule schedule, int shiftIndex, int doctorId)
        {
            Shift shift = schedule.Shifts[shiftIndex];
            if (shift.DoctorIds.Count < shift.RequiredDoctors)
                return true;

            int count = 0;
            foreach (int id in shift.DoctorIds)
            {
                if (schedule.Config.Doctors[id].Qualifications.Contains(_qualification, StringComparer.OrdinalIgnoreCase))
                    count++;
            }

            return count >= _minCount;
        }

        public bool IsValidComplete(Schedule schedule) => true;
    }
}