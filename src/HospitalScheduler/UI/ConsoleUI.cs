// Autor: David Vepřek
using HospitalScheduler.Models;
using HospitalScheduler.Rules;
using HospitalScheduler.Services;
using HospitalScheduler.Solver;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HospitalScheduler.UI
{
    public class ConsoleUI
    {
        private readonly RunLogger _logger = new();
        private HospitalConfig? _config;
        private ParallelSolver? _solver;
        private string? _currentFile;

        private int _threadCount = Environment.ProcessorCount;
        private long? _limit = null;
        private int? _timeoutSeconds = null;

        // Hlavní smyčka aplikace – čte příkazy uživatele z konzole
        public void Run(string? initialConfig)
        {
            PrintHeader();
            PrintHelp();

            if (!string.IsNullOrWhiteSpace(initialConfig))
                LoadConfig(initialConfig);

            while (true)
            {
                Console.Write("\n> ");
                string? input = Console.ReadLine();
                if (input == null)
                    break;

                string[] parts = input.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0)
                    continue;

                string cmd = parts[0].ToLower();

                switch (cmd)
                {
                    case "load":
                        if (parts.Length < 2)
                            WriteColor("Použití: load <soubor.json> (např. load vt2.json)", ConsoleColor.Yellow);
                        else
                            LoadConfig(parts[1]);
                        break;

                    case "threads":
                        HandleThreads(parts);
                        break;

                    case "mode":
                        HandleMode(parts);
                        break;

                    case "start":
                        StartSolver();
                        break;

                    case "pause":
                        if (_solver == null || !_solver.IsRunning)
                            WriteColor("Žádný výpočet právě neběží.", ConsoleColor.Yellow);
                        else
                        {
                            _solver.Pause();
                            WriteColor("Výpočet pozastaven.", ConsoleColor.Yellow);
                        }
                        break;

                    case "resume":
                        if (_solver == null || !_solver.IsPaused)
                            WriteColor("Výpočet není pozastavený.", ConsoleColor.Yellow);
                        else
                        {
                            _solver.Resume();
                            WriteColor("Výpočet obnoven.", ConsoleColor.Green);
                        }
                        break;

                    case "stop":
                        if (_solver == null || !_solver.IsRunning)
                            WriteColor("Žádný výpočet právě neběží.", ConsoleColor.Yellow);
                        else
                        {
                            _solver.Stop();
                            WriteColor("Výpočet zastaven.", ConsoleColor.Yellow);
                        }
                        break;

                    case "restart":
                        _solver?.Stop();
                        if (_currentFile != null && LoadConfig(_currentFile))
                            StartSolver();
                        break;

                    case "status":
                        PrintStatus();
                        break;

                    case "show":
                        PrintSamples();
                        break;

                    case "html":
                        ExportHtml();
                        break;

                    case "help":
                        PrintHelp();
                        break;

                    case "new":
                        _solver?.Stop();
                        string? createdFile = ConfigEditor.CreateNew();
                        if (createdFile != null)
                            LoadConfig(createdFile);
                        break;

                    case "edit":
                        if (_config == null)
                        {
                            WriteColor("Nejdřív načti nějakou konfiguraci (load) nebo vytvoř novou (new).", ConsoleColor.Yellow);
                        }
                        else
                        {
                            _solver?.Stop();
                            string? editedFile = ConfigEditor.Edit(_config, _currentFile ?? "custom.json");
                            if (editedFile != null)
                                LoadConfig(editedFile);
                        }
                        break;

                    case "quit":
                    case "exit":
                        _solver?.Stop();
                        WriteColor("Ukončuji aplikaci...", ConsoleColor.Cyan);
                        return;

                    default:
                        WriteColor($"Neznámý příkaz '{cmd}'. Napiš 'help' pro seznam příkazů.", ConsoleColor.Red);
                        break;
                }
            }
        }

        // Načte JSON konfiguraci, sestaví pravidla a případně vypíše varování z QuickValidatoru
        private bool LoadConfig(string fileName)
        {
            _solver?.Stop();
            _currentFile = fileName;

            try
            {
                HospitalConfig config = new ConfigLoader().Load(fileName);
                List<IRule> rules = RuleFactory.CreateRules(config);

                _config = config;
                _solver = new ParallelSolver(_config, rules, _logger);

                WriteColor($"Načteno: {_config.HospitalName} ({_config.DaysCount} dnů, {_config.Doctors.Count} lékařů, {rules.Count} pravidel)", ConsoleColor.Green);

                List<string> errors = QuickValidator.Validate(config);
                if (errors.Count > 0)
                {
                    WriteColor("Pozor – QuickValidator zjistil, že konfigurace je nesplnitelná (můžeš ji upravit příkazem 'edit'):", ConsoleColor.Red);
                    foreach (string err in errors)
                        WriteColor($"  - {err}", ConsoleColor.Red);
                }

                return true;
            }
            catch (Exception ex)
            {
                WriteColor($"Chyba při načítání '{fileName}': {ex.Message}", ConsoleColor.Red);
                _config = null;
                _solver = null;
                return false;
            }
        }

        // Před startem zkontroluje konfiguraci QuickValidatorem a spustí paralelní řešič
        private void StartSolver()
        {
            if (_solver == null || _config == null)
            {
                WriteColor("Nejdříve načti platnou konfiguraci příkazem 'load <soubor.json>'.", ConsoleColor.Yellow);
                return;
            }

            List<string> errors = QuickValidator.Validate(_config);
            if (errors.Count > 0)
            {
                WriteColor("Výpočet nebyl spuštěn – konfigurace je nesplnitelná:", ConsoleColor.Red);
                foreach (string err in errors)
                    WriteColor($"  - {err}", ConsoleColor.Red);
                return;
            }

            // V režimu LIMIT ukládáme až N ukázek (omezeno na 5 až 50 kvůli paměti)
            int maxSamples = _limit.HasValue ? (int)Math.Clamp(_limit.Value, 5, 50) : 5;
            _solver.Start(_threadCount, _limit, _timeoutSeconds, maxSamples);
            WriteColor($"Výpočet spuštěn | Vlákna: {_threadCount} | Režim: {GetModeText()}", ConsoleColor.Green);
        }

        private void HandleThreads(string[] parts)
        {
            if (parts.Length < 2 || !int.TryParse(parts[1], out int count) || count < 1 || count > 64)
            {
                WriteColor("Použití: threads <počet> (1 až 64, např. threads 4)", ConsoleColor.Yellow);
                return;
            }

            _threadCount = count;
            WriteColor($"Počet výpočetních vláken nastaven na: {_threadCount}", ConsoleColor.Cyan);
        }

        private void HandleMode(string[] parts)
        {
            if (parts.Length < 2)
            {
                WriteColor("Použití: mode all | mode limit <počet> | mode timeout <sekundy>", ConsoleColor.Yellow);
                return;
            }

            string mode = parts[1].ToLower();
            if (mode == "all")
            {
                _limit = null;
                _timeoutSeconds = null;
                WriteColor("Režim nastaven na: ALL (hledá všechny platné rozpisy).", ConsoleColor.Cyan);
            }
            else if (mode == "limit" && parts.Length >= 3 && long.TryParse(parts[2], out long lim) && lim > 0)
            {
                _limit = lim;
                _timeoutSeconds = null;
                WriteColor($"Režim nastaven na: LIMIT ({_limit} rozpisů).", ConsoleColor.Cyan);
            }
            else if (mode == "timeout" && parts.Length >= 3 && int.TryParse(parts[2], out int sec) && sec > 0 && sec <= 86400)
            {
                _limit = null;
                _timeoutSeconds = sec;
                WriteColor($"Režim nastaven na: TIMEOUT ({_timeoutSeconds} s).", ConsoleColor.Cyan);
            }
            else
            {
                WriteColor("Neplatný režim. Použij: mode all | mode limit <N> | mode timeout <sekundy>", ConsoleColor.Red);
            }
        }

        // Vypíše aktuální stav výpočtu a statistiky všech pracovních vláken
        private void PrintStatus()
        {
            if (_solver == null || _config == null)
            {
                WriteColor("Není načtena žádná konfigurace.", ConsoleColor.Yellow);
                return;
            }

            ConsoleColor color = _solver.IsPaused ? ConsoleColor.Yellow
                : _solver.IsRunning ? ConsoleColor.Green
                : ConsoleColor.Cyan;

            int shownThreads = _solver.ThreadCount > 0 ? _solver.ThreadCount : _threadCount;

            WriteColor($"--- STAV: {_solver.StatusText} ---", color);
            Console.WriteLine($"Nemocnice:    {_config.HospitalName} ({_currentFile})");
            Console.WriteLine($"Režim:        {GetModeText()} | Vlákna: {shownThreads}");
            Console.WriteLine($"Nalezeno:     {_solver.TotalFoundCount} platných rozpisů");
            Console.WriteLine($"Větví zbývá:  {_solver.PendingBranches} / {_solver.TotalBranches}");
            Console.WriteLine($"Čas výpočtu:  {_solver.Elapsed.TotalSeconds:F2} s");
            Console.WriteLine($"Log soubor:   {_logger.FilePath}");

            WorkerInfo[] workers = _solver.GetWorkers();
            if (workers.Length > 0)
            {
                Console.WriteLine("Pracovní vlákna:");
                foreach (var w in workers)
                    Console.WriteLine($"  Vlákno #{w.Id}: {w.State,-11} | Větví: {w.ProcessedBranches,3} | Nalezeno: {w.FoundSolutions}");
            }
        }

        private void PrintSamples()
        {
            if (_solver == null)
            {
                WriteColor("Nejdříve načti konfiguraci a spusť výpočet.", ConsoleColor.Yellow);
                return;
            }

            List<Schedule> samples = _solver.GetSampleSolutions();
            if (samples.Count == 0)
            {
                WriteColor("Zatím nejsou k dispozici žádné uložené rozpisy.", ConsoleColor.Yellow);
                return;
            }

            for (int i = 0; i < samples.Count; i++)
            {
                WriteColor($"\n--- Ukázka #{i + 1} ---", ConsoleColor.Cyan);
                Console.WriteLine(samples[i].ToReadableString());
            }
        }

        private void ExportHtml()
        {
            if (_solver == null || _config == null)
            {
                WriteColor("Nejdříve načti konfiguraci a spusť výpočet.", ConsoleColor.Yellow);
                return;
            }

            List<Schedule> samples = _solver.GetSampleSolutions();
            string path = HtmlExporter.Export(_config, samples, _solver.TotalFoundCount);
            WriteColor($"HTML report uložen: {path}", ConsoleColor.Green);

            try
            {
                HtmlExporter.OpenInBrowser(path);
            }
            catch (Exception ex)
            {
                WriteColor($"Nepodařilo se automaticky otevřít prohlížeč: {ex.Message}", ConsoleColor.Yellow);
            }
        }

        private string GetModeText()
        {
            if (_limit.HasValue) return $"LIMIT ({_limit})";
            if (_timeoutSeconds.HasValue) return $"TIMEOUT ({_timeoutSeconds} s)";
            return "ALL";
        }

        private void PrintHeader()
        {
            WriteColor("==========================================", ConsoleColor.Cyan);
            WriteColor("  HospitalScheduler - Plánovač služeb", ConsoleColor.Cyan);
            WriteColor("==========================================", ConsoleColor.Cyan);
            Console.WriteLine($"Dostupná jádra CPU: {Environment.ProcessorCount} | Log: {_logger.FilePath}");
        }

        private void PrintHelp()
        {
            Console.WriteLine("\nPříkazy:");
            Console.WriteLine("  load <soubor>        - načte JSON konfiguraci (např. load vu3.json)");
            Console.WriteLine("  new / edit           - vytvoří novou nebo upraví aktuální konfiguraci");
            Console.WriteLine("  threads <počet>      - nastaví počet vláken");
            Console.WriteLine("  mode all             - hledá všechny platné rozpisy");
            Console.WriteLine("  mode limit <N>       - zastaví po nalezení N rozpisů");
            Console.WriteLine("  mode timeout <sek>   - zastaví po uplynutí času v sekundách");
            Console.WriteLine("  start                - spustí výpočet na pozadí");
            Console.WriteLine("  pause / resume       - pozastaví nebo obnoví výpočet");
            Console.WriteLine("  stop                 - okamžitě zastaví běžící výpočet");
            Console.WriteLine("  restart              - znovu načte JSON z disku a spustí výpočet od nuly");
            Console.WriteLine("  status               - vypíše průběžný stav, čas a počet řešení");
            Console.WriteLine("  show                 - vypíše ukázky rozpisů do konzole");
            Console.WriteLine("  html                 - vygeneruje přehlednou HTML tabulku a otevře ji");
            Console.WriteLine("  help / exit          - nápověda / bezpečné ukončení programu");
        }

        private static void WriteColor(string text, ConsoleColor color)
        {
            Console.ForegroundColor = color;
            Console.WriteLine(text);
            Console.ResetColor();
        }
    }
}
