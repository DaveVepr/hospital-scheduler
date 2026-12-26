using HospitalScheduler.Models;
using HospitalScheduler.Rules;
using HospitalScheduler.Services;
using HospitalScheduler.Solver;
using System.Text.Json;

namespace HospitalScheduler
{
    internal class Program
    {
        static void Main(string[] args)
        {
            string fileName = args.Length > 0 ? args[0] : "vo1.json";
            var loader = new ConfigLoader();

            try
            {
                HospitalConfig config = loader.Load(fileName);
                Console.WriteLine($"Načteno: {config.HospitalName} | Dnů: {config.DaysCount} | Lékařů: {config.Doctors.Count}");

                var rules = new List<IRule> { new MaxOneShiftPerDayRule() };

                var solver = new SimpleSolver(config, rules);
                List<Schedule> solutions = solver.Solve();

                Console.WriteLine($"Nalezeno přípustných rozpisů: {solutions.Count}\n");
                for (int i = 0; i < solutions.Count; i++)
                {
                    Console.WriteLine($"--- Řešení #{i + 1} ---");
                    Console.WriteLine(solutions[i].ToReadableString());
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Chyba: {ex.Message}");
            }
        }
    }
}
