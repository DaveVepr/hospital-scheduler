using HospitalScheduler.Models;
using HospitalScheduler.Services;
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
                Console.WriteLine($"Načteno: {config.HospitalName} | Dnů: {config.DaysCount} | Lékařů: {config.Doctors.Count} | Pravidel: {config.Rules.Count}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Chyba: {ex.Message}");
            }
        }
    }
}
