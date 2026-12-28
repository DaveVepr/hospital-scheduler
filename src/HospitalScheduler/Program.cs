// Autor: David Vepřek
using HospitalScheduler.Models;
using HospitalScheduler.Rules;
using HospitalScheduler.Services;
using HospitalScheduler.Solver;
using HospitalScheduler.UI;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace HospitalScheduler
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            using var singleInstance = new Mutex(true, "HospitalScheduler_SingleInstance_Mutex", out bool isNewInstance);
            if (!isNewInstance)
            {
                Console.WriteLine("Aplikace HospitalScheduler už běží v jiném okně.");
                return;
            }

            string? initialConfig = args.Length > 0 ? args[0] : "vo1.json";
            var app = new ConsoleUI();
            app.Run(initialConfig);
        }

    }
}
