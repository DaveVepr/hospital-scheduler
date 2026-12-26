// Autor: David Vepřek

using HospitalScheduler.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HospitalScheduler.Rules
{
    public interface IRule
    {
        string Name { get; }

        bool IsValidPartial(Schedule schedule, int shiftIndex, int doctorId);

        bool IsValidComplete(Schedule schedule);
    }
}
