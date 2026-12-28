// Autor: David Vepřek
using HospitalScheduler.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HospitalScheduler.Services
{
    public static class HtmlExporter
    {
        private static readonly string[] DayNames = { "Po", "Út", "St", "Čt", "Pá", "So", "Ne" };

        public static string Export(HospitalConfig config, List<Schedule> samples, long totalFound, string outputFolder = "output")
        {
            Directory.CreateDirectory(outputFolder);
            string timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
            string filePath = Path.Combine(outputFolder, $"rozpis_{timestamp}.html");

            var sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE html>");
            sb.AppendLine("<html lang=\"cs\"><head><meta charset=\"UTF-8\">");
            sb.AppendLine($"<title>Rozpis služeb – {config.HospitalName}</title>");
            sb.AppendLine("<style>");
            sb.AppendLine("body { font-family: Segoe UI, Arial, sans-serif; margin: 30px; background: #f5f7fa; color: #222; }");
            sb.AppendLine("h1, h2 { color: #1b4965; }");
            sb.AppendLine(".info { background: #fff; padding: 14px 18px; border-radius: 8px; margin-bottom: 24px; border-left: 4px solid #1b4965; }");
            sb.AppendLine("table { border-collapse: collapse; width: 100%; max-width: 850px; background: #fff; margin-bottom: 28px; box-shadow: 0 1px 4px rgba(0,0,0,0.08); }");
            sb.AppendLine("th, td { border: 1px solid #d9e2ec; padding: 10px 14px; text-align: left; }");
            sb.AppendLine("th { background: #1b4965; color: #fff; }");
            sb.AppendLine("tr.weekend { background: #eef6fb; }");
            sb.AppendLine(".summary { font-size: 0.9em; color: #444; margin: -18px 0 30px 0; }");
            sb.AppendLine("</style></head><body>");

            sb.AppendLine($"<h1>Rozpis služeb: {config.HospitalName}</h1>");
            sb.AppendLine("<div class=\"info\">");
            sb.AppendLine($"<strong>Vygenerováno:</strong> {DateTime.Now:dd.MM.yyyy HH:mm:ss}<br>");
            sb.AppendLine($"<strong>Celkem nalezených platných rozpisů:</strong> {totalFound}<br>");
            sb.AppendLine($"<strong>Zobrazeno ukázek:</strong> {samples.Count}");
            sb.AppendLine("</div>");

            if (samples.Count == 0)
            {
                sb.AppendLine("<p>Pro zadané podmínky nebyl nalezen žádný platný rozpis.</p>");
            }

            for (int i = 0; i < samples.Count; i++)
            {
                Schedule schedule = samples[i];
                sb.AppendLine($"<h2>Ukázka rozpisu #{i + 1}</h2>");
                sb.AppendLine("<table><tr><th>Den</th><th>Denní směna</th><th>Noční směna</th></tr>");

                int[] shiftsPerDoctor = new int[config.Doctors.Count];

                for (int day = 0; day < config.DaysCount; day++)
                {
                    Shift dayShift = schedule.Shifts[day * 2];
                    Shift nightShift = schedule.Shifts[day * 2 + 1];

                    foreach (int id in dayShift.DoctorIds) shiftsPerDoctor[id]++;
                    foreach (int id in nightShift.DoctorIds) shiftsPerDoctor[id]++;

                    bool isWeekend = (day % 7 == 5) || (day % 7 == 6);
                    string rowClass = isWeekend ? " class=\"weekend\"" : "";
                    string dayDocs = string.Join(", ", dayShift.DoctorIds.Select(id => config.Doctors[id].Name));
                    string nightDocs = string.Join(", ", nightShift.DoctorIds.Select(id => config.Doctors[id].Name));

                    sb.AppendLine($"<tr{rowClass}><td>Den {day + 1} ({DayNames[day % 7]})</td><td>{dayDocs}</td><td>{nightDocs}</td></tr>");
                }

                sb.AppendLine("</table>");

                // Krátký přehled počtu směn pro jednotlivé lékaře
                var counts = new List<string>();
                for (int d = 0; d < config.Doctors.Count; d++)
                {
                    counts.Add($"{config.Doctors[d].Name}: {shiftsPerDoctor[d]}");
                }
                sb.AppendLine($"<p class=\"summary\"><strong>Počet směn lékařů:</strong> {string.Join(" | ", counts)}</p>");
            }

            sb.AppendLine("</body></html>");
            File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);

            return Path.GetFullPath(filePath);
        }

        public static void OpenInBrowser(string filePath)
        {
            Process.Start(new ProcessStartInfo(filePath) { UseShellExecute = true });
        }
    }
}
