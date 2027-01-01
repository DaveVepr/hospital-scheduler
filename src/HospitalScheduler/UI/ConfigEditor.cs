// Autor: David Vepřek
using HospitalScheduler.Models;
using HospitalScheduler.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace HospitalScheduler.UI
{
    public static class ConfigEditor
    {
        private static readonly JsonSerializerOptions SaveOptions = new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        // Zkratky dnů v týdnu pro rychlejší zadávání nedostupných dnů
        private static readonly Dictionary<string, int[]> DayShortcuts = new(StringComparer.OrdinalIgnoreCase)
        {
            ["po"] = new[] { 0 },
            ["ut"] = new[] { 1 },
            ["út"] = new[] { 1 },
            ["st"] = new[] { 2 },
            ["ct"] = new[] { 3 },
            ["čt"] = new[] { 3 },
            ["pa"] = new[] { 4 },
            ["pá"] = new[] { 4 },
            ["so"] = new[] { 5 },
            ["ne"] = new[] { 6 },
            ["vikend"] = new[] { 5, 6 },
            ["víkend"] = new[] { 5, 6 }
        };

        public static string? CreateNew()
        {
            var config = new HospitalConfig
            {
                HospitalName = "Nová nemocnice",
                DaysCount = 7,
                DefaultDayDoctors = 1,
                DefaultNightDoctors = 1,
                Rules = new List<RuleConfig> { new() { Type = "MaxOneShiftPerDay" } }
            };

            Console.WriteLine("\n=== VYTVOŘENÍ NOVÉ KONFIGURACE ===");
            EditBasicInfo(config);
            return RunMenu(config, "custom.json");
        }

        public static string? Edit(HospitalConfig currentConfig, string currentFileName)
        {
            // Hluboká kopie přes JSON, aby volba "Zrušit" nezměnila aktivní konfiguraci
            string json = JsonSerializer.Serialize(currentConfig);
            HospitalConfig copy = JsonSerializer.Deserialize<HospitalConfig>(json) ?? new HospitalConfig();

            return RunMenu(copy, Path.GetFileName(currentFileName));
        }

        // Hlavní menu editoru konfigurace
        private static string? RunMenu(HospitalConfig config, string defaultFileName)
        {
            while (true)
            {
                PrintSummary(config);
                Console.WriteLine("1 - Upravit základní údaje (název, dny, počty na směně)");
                Console.WriteLine("2 - Globální pravidla [ANO/NE] (1/den, po noční ne denní, atestace)");
                Console.WriteLine("3 - Přidat lékaře + jeho omezení (Enter = konec)");
                Console.WriteLine("4 - Odebrat lékaře");
                Console.WriteLine("5 - Přidat pravidlo / upravit kvalifikace lékaře");
                Console.WriteLine("6 - Vypsat nebo smazat pravidlo");
                Console.WriteLine("7 - Uložit do JSON a načíst");
                Console.WriteLine("0 - Zrušit bez uložení");
                Console.Write("Volba: ");

                switch (Console.ReadLine()?.Trim())
                {
                    case "1": EditBasicInfo(config); break;
                    case "2": EditGlobalRules(config); break;
                    case "3": AddDoctorsQuick(config); break;
                    case "4": RemoveDoctor(config); break;
                    case "5": AddExtraRule(config); break;
                    case "6": ManageRules(config); break;
                    case "7": return SaveConfig(config, defaultFileName);
                    case "0": return null;
                    default: Console.WriteLine("Neplatná volba."); break;
                }
            }
        }

        private static void PrintSummary(HospitalConfig c)
        {
            bool maxOne = c.Rules.Any(r => r.Type == "MaxOneShiftPerDay");
            bool noAfter = c.Rules.Any(r => r.Type == "NoDayAfterNight");
            string doctors = c.Doctors.Count == 0
                ? "(žádní)"
                : string.Join(", ", c.Doctors.Select(d => d.Qualifications.Count > 0
                    ? $"{d.Name} [{string.Join("/", d.Qualifications)}]"
                    : d.Name));

            Console.WriteLine($"\n--- EDITOR: {c.HospitalName} ({c.DaysCount} dní) ---");
            Console.WriteLine($"Směny: Den={c.DefaultDayDoctors}, Noc={c.DefaultNightDoctors}" +
                (c.WeekendDayDoctors.HasValue || c.WeekendNightDoctors.HasValue
                    ? $" | Víkend: Den={c.WeekendDayDoctors ?? c.DefaultDayDoctors}, Noc={c.WeekendNightDoctors ?? c.DefaultNightDoctors}"
                    : ""));
            Console.WriteLine($"Lékaři ({c.Doctors.Count}): {doctors}");
            Console.WriteLine($"Globální: Max1/den=[{(maxOne ? "ANO" : "NE")}] | PoNočníNeDenní=[{(noAfter ? "ANO" : "NE")}] | Celkem pravidel: {c.Rules.Count}\n");
        }

        private static void EditBasicInfo(HospitalConfig c)
        {
            Console.Write($"Název nemocnice [{c.HospitalName}]: ");
            string? name = Console.ReadLine()?.Trim();
            if (!string.IsNullOrEmpty(name)) c.HospitalName = name;

            c.DaysCount = ReadInt($"Počet dnů [{c.DaysCount}]: ", c.DaysCount, 1, 366);
            c.DefaultDayDoctors = ReadInt($"Lékařů na denní směně [{c.DefaultDayDoctors}]: ", c.DefaultDayDoctors, 1, 100);
            c.DefaultNightDoctors = ReadInt($"Lékařů na noční směně [{c.DefaultNightDoctors}]: ", c.DefaultNightDoctors, 1, 100);

            bool hasWeekend = c.WeekendDayDoctors.HasValue || c.WeekendNightDoctors.HasValue;
            Console.Write($"Jiný počet o víkendu? (a/n) [{(hasWeekend ? "a" : "n")}]: ");
            string? wk = Console.ReadLine()?.Trim().ToLower();

            if (wk == "a" || (string.IsNullOrEmpty(wk) && hasWeekend))
            {
                c.WeekendDayDoctors = ReadInt($"  Víkend denní [{c.WeekendDayDoctors ?? c.DefaultDayDoctors}]: ", c.WeekendDayDoctors ?? c.DefaultDayDoctors, 1);
                c.WeekendNightDoctors = ReadInt($"  Víkend noční [{c.WeekendNightDoctors ?? c.DefaultNightDoctors}]: ", c.WeekendNightDoctors ?? c.DefaultNightDoctors, 1);
            }
            else if (wk == "n")
            {
                c.WeekendDayDoctors = null;
                c.WeekendNightDoctors = null;
            }
        }

        private static void EditGlobalRules(HospitalConfig c)
        {
            while (true)
            {
                bool maxOne = c.Rules.Any(r => r.Type == "MaxOneShiftPerDay");
                bool noAfter = c.Rules.Any(r => r.Type == "NoDayAfterNight");
                bool noConsNights = c.Rules.Any(r => r.Type == "NoConsecutiveNights" && r.Doctor == null);
                var globalStreak = c.Rules.FirstOrDefault(r => r.Type == "MaxConsecutiveDays" && r.Doctor == null);

                Console.WriteLine("\n--- GLOBÁLNÍ PRAVIDLA ---");
                Console.WriteLine($"1 - Max 1 směna denně              [{(maxOne ? "ANO" : "NE")}]");
                Console.WriteLine($"2 - Po noční nesmí denní           [{(noAfter ? "ANO" : "NE")}]");
                Console.WriteLine($"3 - Žádné 2 noční po sobě (všichni)[{(noConsNights ? "ANO" : "NE")}]");
                Console.WriteLine($"4 - Max dnů v řadě (všichni)       [{(globalStreak?.Max?.ToString() ?? "NE")}]");
                Console.WriteLine("5 - Přidat povinnou kvalifikaci na každé směně");
                Console.WriteLine("0 - Zpět");
                Console.Write("Volba: ");

                switch (Console.ReadLine()?.Trim())
                {
                    case "1": ToggleGlobalRule(c, "MaxOneShiftPerDay"); break;
                    case "2": ToggleGlobalRule(c, "NoDayAfterNight"); break;
                    case "3": ToggleGlobalRule(c, "NoConsecutiveNights"); break;
                    case "4":
                        int? maxDays = ReadOptionalInt("Max dnů v řadě pro všechny (Enter nebo 0 = vypnout): ");
                        c.Rules.RemoveAll(r => r.Type == "MaxConsecutiveDays" && r.Doctor == null);
                        if (maxDays.HasValue && maxDays.Value > 0)
                            c.Rules.Add(new RuleConfig { Type = "MaxConsecutiveDays", Max = maxDays.Value });
                        break;
                    case "5":
                        Console.Write("Název kvalifikace (např. Chirurgie): ");
                        string? qual = Console.ReadLine()?.Trim();
                        if (!string.IsNullOrEmpty(qual))
                        {
                            int min = ReadInt("Minimálně lékařů s touto kvalifikací na směně [1]: ", 1, 1);
                            c.Rules.Add(new RuleConfig { Type = "RequiredQualification", Qualification = qual, Min = min });
                        }
                        break;
                    case "0": return;
                }
            }
        }

        private static void ToggleGlobalRule(HospitalConfig c, string type)
        {
            int removed = c.Rules.RemoveAll(r => r.Type == type && r.Doctor == null);
            if (removed == 0)
                c.Rules.Add(new RuleConfig { Type = type });
        }

        // Přidává lékaře ve smyčce včetně základních omezení, dokud uživatel nezadá prázdný Enter
        private static void AddDoctorsQuick(HospitalConfig c)
        {
            while (true)
            {
                Console.Write("\nJméno lékaře (Enter = konec přidávání): ");
                string? name = Console.ReadLine()?.Trim();
                if (string.IsNullOrEmpty(name)) return;

                if (c.Doctors.Any(d => d.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
                {
                    Console.WriteLine("Lékař s tímto jménem už existuje.");
                    continue;
                }

                Console.Write("Kvalifikace (oddělené čárkou, Enter = žádné): ");
                var quals = ParseCommaList(Console.ReadLine());
                c.Doctors.Add(new DoctorConfig { Name = name, Qualifications = quals });

                Console.Write("Pouze konkrétní typ směn? (d = jen den, n = jen noc, Enter = obě): ");
                string? shiftChoice = Console.ReadLine()?.Trim().ToLower();
                if (shiftChoice == "d" || shiftChoice == "n")
                {
                    c.Rules.Add(new RuleConfig
                    {
                        Type = "AllowedShiftType",
                        Doctor = name,
                        ShiftType = shiftChoice == "d" ? "Day" : "Night"
                    });
                }

                List<int> offDays = ReadDays($"Nedostupné dny 1..{c.DaysCount} (např. 1,3 / 8-14 / vikend / po, Enter = žádné): ", c.DaysCount);
                if (offDays.Count > 0)
                    c.Rules.Add(new RuleConfig { Type = "UnavailableDays", Doctor = name, Days = offDays });

                int? minShifts = ReadOptionalInt("Minimálně směn celkem (Enter = bez limitu): ");
                int? maxShifts = ReadOptionalInt("Maximálně směn celkem (Enter = bez limitu): ");
                if (minShifts.HasValue || maxShifts.HasValue)
                    c.Rules.Add(new RuleConfig { Type = "ShiftCount", Doctor = name, Min = minShifts, Max = maxShifts });

                Console.Write("Zakázat 2 noční po sobě? (a/n) [n]: ");
                if (Console.ReadLine()?.Trim().Equals("a", StringComparison.OrdinalIgnoreCase) == true)
                    c.Rules.Add(new RuleConfig { Type = "NoConsecutiveNights", Doctor = name });

                int? maxStreak = ReadOptionalInt("Max dnů v řadě bez pauzy (Enter = bez limitu): ");
                if (maxStreak.HasValue && maxStreak.Value > 0)
                    c.Rules.Add(new RuleConfig { Type = "MaxConsecutiveDays", Doctor = name, Max = maxStreak.Value });

                Console.WriteLine($"Lékař '{name}' přidán.");
            }
        }

        private static void RemoveDoctor(HospitalConfig c)
        {
            string? doc = PickDoctor(c, "Vyber číslo lékaře k odebrání");
            if (doc == null) return;

            c.Doctors.RemoveAll(d => d.Name == doc);
            c.Rules.RemoveAll(r => r.Doctor == doc || r.Doctor2 == doc);
            foreach (var r in c.Rules)
                r.Doctors?.Remove(doc);

            Console.WriteLine($"Lékař '{doc}' a jeho pravidla byli odebráni.");
        }

        private static void AddExtraRule(HospitalConfig c)
        {
            if (c.Doctors.Count == 0)
            {
                Console.WriteLine("Nejdřív přidej alespoň jednoho lékaře.");
                return;
            }

            Console.WriteLine("\n--- DALŠÍ PRAVIDLO / ÚPRAVA LÉKAŘE ---");
            Console.WriteLine("1 - Zakázaná dvojice (nesmí sloužit spolu)");
            Console.WriteLine("2 - Vyžaduje kolegu (smí sloužit jen s vybranými)");
            Console.WriteLine("3 - Typ směny s omezením na období (od dne - do dne)");
            Console.WriteLine("4 - Počet směn v období / typu (např. min 1 denní v 1. týdnu)");
            Console.WriteLine("5 - Nedostupné dny pro lékaře (podporuje i vikend, po..ne)");
            Console.WriteLine("6 - Zákaz 2 nočních po sobě / max dnů v řadě pro lékaře");
            Console.WriteLine("7 - Upravit kvalifikace existujícího lékaře");
            Console.Write("Volba: ");

            switch (Console.ReadLine()?.Trim())
            {
                case "1":
                    string? d1 = PickDoctor(c, "První lékař");
                    string? d2 = PickDoctor(c, "Druhý lékař");
                    if (d1 == null || d2 == null || d1 == d2) return;
                    Console.Write("Povolit společnou směnu o víkendu? (a/n) [n]: ");
                    bool exceptWeekend = Console.ReadLine()?.Trim().Equals("a", StringComparison.OrdinalIgnoreCase) == true;
                    c.Rules.Add(new RuleConfig { Type = "ForbiddenPair", Doctor = d1, Doctor2 = d2, ExceptWeekends = exceptWeekend });
                    break;

                case "2":
                    string? mainDoc = PickDoctor(c, "Který lékař potřebuje dohled/kolegu");
                    if (mainDoc == null) return;
                    var colleagues = new List<string>();
                    while (true)
                    {
                        string? col = PickDoctor(c, "Přidej povoleného kolegu (Enter = konec)");
                        if (col == null) break;
                        if (col != mainDoc && !colleagues.Contains(col)) colleagues.Add(col);
                    }
                    if (colleagues.Count > 0)
                        c.Rules.Add(new RuleConfig { Type = "RequiresColleague", Doctor = mainDoc, Doctors = colleagues });
                    break;

                case "3":
                    string? doc3 = PickDoctor(c, "Vyber lékaře");
                    if (doc3 == null) return;
                    Console.Write("Povolený typ (d = Day, n = Night): ");
                    string st3 = Console.ReadLine()?.Trim().ToLower() == "n" ? "Night" : "Day";
                    int? from3 = ReadOptionalInt($"Od dne 1..{c.DaysCount} (Enter = od začátku): ");
                    int? to3 = ReadOptionalInt($"Do dne 1..{c.DaysCount} (Enter = do konce): ");
                    c.Rules.Add(new RuleConfig
                    {
                        Type = "AllowedShiftType",
                        Doctor = doc3,
                        ShiftType = st3,
                        FromDay = from3.HasValue ? from3.Value - 1 : null,
                        ToDay = to3.HasValue ? to3.Value - 1 : null
                    });
                    break;

                case "4":
                    string? doc4 = PickDoctor(c, "Vyber lékaře");
                    if (doc4 == null) return;
                    Console.Write("Typ směny (d = Day, n = Night, Enter = libovolná): ");
                    string? rawSt = Console.ReadLine()?.Trim().ToLower();
                    string? st4 = rawSt == "d" ? "Day" : rawSt == "n" ? "Night" : null;
                    int? min4 = ReadOptionalInt("Minimum směn (Enter = bez): ");
                    int? max4 = ReadOptionalInt("Maximum směn (Enter = bez): ");
                    int? from4 = ReadOptionalInt($"Od dne 1..{c.DaysCount} (Enter = od začátku): ");
                    int? to4 = ReadOptionalInt($"Do dne 1..{c.DaysCount} (Enter = do konce): ");
                    c.Rules.Add(new RuleConfig
                    {
                        Type = "ShiftCount",
                        Doctor = doc4,
                        ShiftType = st4,
                        Min = min4,
                        Max = max4,
                        FromDay = from4.HasValue ? from4.Value - 1 : null,
                        ToDay = to4.HasValue ? to4.Value - 1 : null
                    });
                    break;

                case "5":
                    string? doc5 = PickDoctor(c, "Vyber lékaře");
                    if (doc5 == null) return;
                    List<int> days = ReadDays($"Nedostupné dny 1..{c.DaysCount} (např. 1,3 / 8-14 / vikend / po): ", c.DaysCount);
                    if (days.Count > 0)
                        c.Rules.Add(new RuleConfig { Type = "UnavailableDays", Doctor = doc5, Days = days });
                    break;

                case "6":
                    string? doc6 = PickDoctor(c, "Vyber lékaře");
                    if (doc6 == null) return;
                    Console.Write("Zakázat 2 noční po sobě? (a/n) [n]: ");
                    if (Console.ReadLine()?.Trim().Equals("a", StringComparison.OrdinalIgnoreCase) == true)
                        c.Rules.Add(new RuleConfig { Type = "NoConsecutiveNights", Doctor = doc6 });
                    int? max6 = ReadOptionalInt("Max dnů v řadě bez pauzy (Enter = přeskočit): ");
                    if (max6.HasValue && max6.Value > 0)
                        c.Rules.Add(new RuleConfig { Type = "MaxConsecutiveDays", Doctor = doc6, Max = max6.Value });
                    break;

                case "7":
                    string? doc7 = PickDoctor(c, "Vyber lékaře");
                    if (doc7 == null) return;
                    var doctorObj = c.Doctors.First(d => d.Name == doc7);
                    Console.WriteLine($"Aktuální kvalifikace: {(doctorObj.Qualifications.Count == 0 ? "(žádné)" : string.Join(", ", doctorObj.Qualifications))}");
                    Console.Write("Nové kvalifikace (oddělené čárkou, '-' = smazat vše, Enter = ponechat): ");
                    string? qRaw = Console.ReadLine()?.Trim();
                    if (qRaw == "-") doctorObj.Qualifications.Clear();
                    else if (!string.IsNullOrEmpty(qRaw)) doctorObj.Qualifications = ParseCommaList(qRaw);
                    break;
            }
        }

        private static void ManageRules(HospitalConfig c)
        {
            if (c.Rules.Count == 0)
            {
                Console.WriteLine("Zatím nejsou nastavená žádná pravidla.");
                return;
            }

            Console.WriteLine("\n--- SEZNAM PRAVIDEL ---");
            for (int i = 0; i < c.Rules.Count; i++)
            {
                var r = c.Rules[i];
                string? range = (r.FromDay.HasValue || r.ToDay.HasValue)
                    ? $"období {(r.FromDay.HasValue ? r.FromDay.Value + 1 : 1)}..{(r.ToDay.HasValue ? r.ToDay.Value + 1 : c.DaysCount)}"
                    : null;

                string detail = string.Join(", ", new[]
                {
                    r.Doctor,
                    r.Doctor2 != null ? $"& {r.Doctor2}" : null,
                    r.Doctors != null ? $"kolegové: {string.Join("/", r.Doctors)}" : null,
                    r.Qualification != null ? $"kval.: {r.Qualification}" : null,
                    r.ShiftType != null ? $"směna: {r.ShiftType}" : null,
                    r.Days != null ? $"dny: {string.Join(",", r.Days.Select(d => d + 1))}" : null,
                    range,
                    r.Min.HasValue ? $"min={r.Min}" : null,
                    r.Max.HasValue ? $"max={r.Max}" : null,
                    r.ExceptWeekends ? "kromě víkendů" : null
                }.Where(s => !string.IsNullOrEmpty(s)));

                Console.WriteLine($"  {i + 1}. {r.Type}" + (detail.Length > 0 ? $" ({detail})" : ""));
            }

            int? toDelete = ReadOptionalInt("Číslo pravidla ke smazání (Enter = zpět): ");
            if (toDelete.HasValue && toDelete.Value >= 1 && toDelete.Value <= c.Rules.Count)
            {
                c.Rules.RemoveAt(toDelete.Value - 1);
                Console.WriteLine("Pravidlo smazáno.");
            }
        }

        // Uloží konfiguraci jako JSON do složky configs
        private static string SaveConfig(HospitalConfig config, string defaultFileName)
        {
            List<string> warnings = QuickValidator.Validate(config);
            if (warnings.Count > 0)
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine("Pozor - QuickValidator našel možné potíže:");
                foreach (string w in warnings) Console.WriteLine($"  - {w}");
                Console.ResetColor();
            }

            Console.Write($"Název souboru [{defaultFileName}]: ");
            string? input = Console.ReadLine()?.Trim();
            string fileName = string.IsNullOrEmpty(input) ? defaultFileName : input;
            if (!fileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                fileName += ".json";

            if (fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                Console.WriteLine("Neplatný název souboru (obsahuje zakázané znaky).");
                return null;
            }

            try
            {
                string configsDir = FindConfigsDirectory();
                Directory.CreateDirectory(configsDir);
                string fullPath = Path.Combine(configsDir, fileName);

                File.WriteAllText(fullPath, JsonSerializer.Serialize(config, SaveOptions));
                Console.WriteLine($"Uloženo do: {fullPath}");
                return fileName;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Nepodařilo se uložit soubor: {ex.Message}");
                return null;
            }
        }

        private static string FindConfigsDirectory()
        {
            DirectoryInfo? dir = new(AppContext.BaseDirectory);
            while (dir != null)
            {
                string candidate = Path.Combine(dir.FullName, "configs");
                if (Directory.Exists(candidate))
                    return candidate;
                dir = dir.Parent;
            }
            return Path.Combine(Directory.GetCurrentDirectory(), "configs");
        }

        private static List<string> ParseCommaList(string? input)
        {
            return string.IsNullOrWhiteSpace(input)
                ? new List<string>()
                : input.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        }

        private static string? PickDoctor(HospitalConfig c, string prompt)
        {
            for (int i = 0; i < c.Doctors.Count; i++)
                Console.WriteLine($"  {i + 1}. {c.Doctors[i].Name}");
            Console.Write($"{prompt} (číslo, Enter = zrušit): ");
            string? raw = Console.ReadLine()?.Trim();
            if (int.TryParse(raw, out int idx) && idx >= 1 && idx <= c.Doctors.Count)
                return c.Doctors[idx - 1].Name;
            return null;
        }

        private static int ReadInt(string prompt, int fallback, int min, int max = int.MaxValue)
        {
            Console.Write(prompt);
            string? raw = Console.ReadLine()?.Trim();
            return int.TryParse(raw, out int val) && val >= min && val <= max ? val : fallback;
        }

        private static int? ReadOptionalInt(string prompt)
        {
            Console.Write(prompt);
            string? raw = Console.ReadLine()?.Trim();
            return int.TryParse(raw, out int val) ? val : null;
        }

        // Převede zadání dnů (čísla 1..N, rozsahy 8-14 i zkratky po..ne, vikend) na indexy od 0
        private static List<int> ReadDays(string prompt, int maxDays)
        {
            Console.Write(prompt);
            string? raw = Console.ReadLine()?.Trim();
            var result = new List<int>();
            if (string.IsNullOrEmpty(raw)) return result;

            foreach (string part in raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (DayShortcuts.TryGetValue(part, out int[]? weekdays))
                {
                    for (int d = 0; d < maxDays; d++)
                        if (weekdays.Contains(d % 7))
                            result.Add(d);
                }
                else if (part.Contains('-'))
                {
                    string[] bounds = part.Split('-');
                    if (bounds.Length == 2 && int.TryParse(bounds[0], out int from) && int.TryParse(bounds[1], out int to))
                    {
                        for (int d = Math.Max(1, from); d <= Math.Min(maxDays, to); d++)
                            result.Add(d - 1);
                    }
                }
                else if (int.TryParse(part, out int day) && day >= 1 && day <= maxDays)
                {
                    result.Add(day - 1);
                }
            }

            return result.Distinct().OrderBy(d => d).ToList();
        }
    }
}
