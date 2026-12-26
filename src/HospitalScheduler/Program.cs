// Autor: David Vepřek

using HospitalScheduler.Models;
using HospitalScheduler.Rules;
using HospitalScheduler.Services;
using HospitalScheduler.Solver;
using System.Diagnostics;
using System.Text.Json;

namespace HospitalScheduler
{
    internal class Program
    {
        static void Main(string[] args)
        {
            string fileName = args.Length > 0 ? args[0] : "vt2.json";
            var loader = new ConfigLoader();

            try
            {
                HospitalConfig config = loader.Load(fileName);
                List<IRule> rules = RuleFactory.CreateRules(config);

                Console.WriteLine($"Načteno: {config.HospitalName} | Dnů: {config.DaysCount} | Lékařů: {config.Doctors.Count} | Pravidel: {rules.Count}");
                Console.WriteLine("Počítám...");

                var sw = Stopwatch.StartNew();
                var solver = new SimpleSolver(config, rules);
                List<Schedule> samples = solver.Solve(limit: null, maxStoredSamples: 3);
                sw.Stop();

                Console.WriteLine($"Hotovo za {sw.Elapsed.TotalSeconds:F2} s.");
                Console.WriteLine($"Celkem nalezeno přípustných rozpisů: {solver.TotalFoundCount}\n");

                for (int i = 0; i < samples.Count; i++)
                {
                    Console.WriteLine($"--- Ukázka řešení #{i + 1} ---");
                    Console.WriteLine(samples[i].ToReadableString());
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Chyba: {ex.Message}");
            }
        }
    }
}
