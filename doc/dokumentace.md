# Technická a uživatelská dokumentace – HospitalScheduler

* **Název projektu:** HospitalScheduler – Paralelní generátor rozpisů služeb lékařů
* **Autor:** David Vepřek
* **Kontaktní údaje:** `veprek@spsejecna.cz`
* **Škola:** Střední průmyslová škola elektrotechnická, Praha 2, Ječná 30 (SPŠE Ječná)
* **Datum vypracování:** prosinec 2026
* **Typ projektu:** Školní projekt

---

## 1. Specifikace požadavků zadavatele

Cílem školního projektu je vytvořit univerzální, samostatně spustitelnou aplikaci pro automatické plánování 12hodinových denních a nočních služeb lékařů v nemocnici s využitím skutečného fyzicky paralelního zpracování.

### 1.1 Funkční požadavky
* **FR1 – Konfigurovatelnost:** Možnost definovat různé nemocnice (počet dnů, počty lékařů na denní/noční i víkendové směny, seznam lékařů s kvalifikacemi a omezující pravidla) bez zásahu do zdrojového kódu.
* **FR2 – Interaktivní správa konfigurací:** Možnost načítat externí JSON konfigurace i vytvářet/upravovat zadání přímo v aplikaci bez nutnosti otevírat IDE.
* **FR3 – Tři režimy výpočtu:**
  * `BEZ OMEZENÍ (ALL)` – vyhledání všech přípustných rozpisů.
  * `LIMIT N` – zastavení výpočtu po nalezení přesně *N* různých platných rozpisů.
  * `TIMEOUT X` – časově omezené hledání po dobu *X* sekund.
* **FR4 – Interaktivní řízení za běhu:** Spuštění až na pokyn uživatele (`start`), zobrazení stavu výpočtu a jednotlivých vláken (`status`), pozastavení (`pause`), obnovení (`resume`), restart od začátku (`restart`) a okamžité bezpečné ukončení (`stop`, `exit`).
* **FR5 – Paralelní zpracování:** Konfigurovatelný počet pracovních vláken (`threads N`) s rovnoměrným rozdělením práce bez duplicitního prohledávání a bez zasekávání (deadlocků).
* **FR6 – Průběžné logování:** Zápis činnosti vláken a průběhu běhu na disk v reálném čase pro zpětnou analýzu i při neočekávaném pádu systému.
* **FR7 – Přidaná hodnota (něco navíc):**
  * `QuickValidator` – okamžitá předběžná analýza nesplnitelných zadání před startem výpočtu.
  * `HtmlExporter` – export nalezených rozpisů do přehledných HTML tabulek srozumitelných i lékařům, včetně souhrnu počtu směn.
  * `ConfigEditor` – interaktivní konzolový editor konfigurací přímo v programu.

### 1.2 Nefunkční požadavky
* **NFR1 – Samostatná spustitelnost:** Spuštění na školním PC bez otevřeného IDE (self-contained `.exe` v `/bin`).
* **NFR2 – Prevence kolizí:** Ochrana proti současnému spuštění více instancí aplikace na jednom počítači (`Mutex`).
* **NFR3 – Přenositelnost a čitelnost:** Čistý C# (.NET) bez externích knihoven třetích stran.

---

## 2. Architektura aplikace a návrhové vzory

Aplikace je rozdělena do logických vrstev (složek v `/src`), které oddělují datový model, pravidla, paralelní výpočet, pomocné služby a uživatelské rozhraní:

* **`Program.cs`** – vstupní bod, nastavení UTF-8 a systémový `Mutex`.
* **`Models/`** – `HospitalConfig.cs` (konfigurace JSON), `Schedule.cs` (rozpis směn, celočíselné indexy lékařů pro maximální rychlost a metoda `Clone()`).
* **`Rules/`** – rozhraní `IRule.cs`, továrna `RuleFactory.cs` a 10 samostatných tříd pravidel.
* **`Solver/`** – `ParallelSolver.cs` (rozdělení stavového prostoru, správa vláken, synchronizace, `WorkerInfo`).
* **`Services/`** – `ConfigLoader.cs`, `QuickValidator.cs`, `RunLogger.cs`, `HtmlExporter.cs`.
* **`UI/`** – `ConsoleUI.cs` (příkazové rozhraní), `ConfigEditor.cs` (interaktivní editor).

### Použité návrhové vzory
1. **Strategy (`IRule`)** – každé pravidlo je samostatná třída implementující `IsValidPartial` (průběžné prořezávání) a `IsValidComplete` (kontrola hotového rozpisu). Řešič pracuje pouze s rozhraním `IRule`.
2. **Factory (`RuleFactory`)** – centralizuje vytváření instancí pravidel z JSON konfigurace a převádí jména lékařů na číselné indexy.

### 2.1 UML Diagram tříd (Class Diagram)

```mermaid
classDiagram
    class Program {
        +Main(string[] args)
    }

    class ConsoleUI {
        -HospitalConfig _config
        -ParallelSolver _solver
        -RunLogger _logger
        +Run(string initialConfig)
        -LoadConfig(string fileName) bool
        -StartSolver()
        -PrintStatus()
    }

    class ConfigEditor {
        +CreateNew() string
        +Edit(HospitalConfig current, string fileName) string
        -RunMenu(HospitalConfig config, string defaultFile) string
        -SaveConfig(HospitalConfig config, string defaultFile) string
    }

    class ConfigLoader {
        +Load(string fileName) HospitalConfig
        -FindConfigPath(string fileName) string
    }

    class QuickValidator {
        +Validate(HospitalConfig config) List~string~
    }

    class RunLogger {
        +string FilePath
        +Log(string message)
    }

    class HtmlExporter {
        +Export(HospitalConfig config, List~Schedule~ samples, long totalFound, string outputFolder) string
        +OpenInBrowser(string filePath)
    }

    class HospitalConfig {
        +string HospitalName
        +int DaysCount
        +int DefaultDayDoctors
        +int DefaultNightDoctors
        +int? WeekendDayDoctors
        +int? WeekendNightDoctors
        +List~DoctorConfig~ Doctors
        +List~RuleConfig~ Rules
    }

    class Schedule {
        +HospitalConfig Config
        +List~Shift~ Shifts
        +Clone() Schedule
    }

    class IRule {
        <<interface>>
        +IsValidPartial(Schedule schedule, int shiftIndex, int doctorId) bool
        +IsValidComplete(Schedule schedule) bool
    }

    class RuleFactory {
        +CreateRules(HospitalConfig config) List~IRule~
    }

    class ParallelSolver {
        -ConcurrentQueue~Schedule~ _workQueue
        -ManualResetEventSlim _pauseEvent
        -CancellationTokenSource _cts
        -WorkerInfo[] _workers
        +Start(int threadCount, long? limit, int? timeoutSeconds, int maxSamples)
        +Pause()
        +Resume()
        +Stop()
        +GetWorkers() WorkerInfo[]
        +GetSampleSolutions() List~Schedule~
    }

    class WorkerInfo {
        +int Id
        +string State
        +int ProcessedBranches
        +long FoundSolutions
    }

    Program --> ConsoleUI
    ConsoleUI --> ConfigLoader
    ConsoleUI --> ConfigEditor
    ConsoleUI --> QuickValidator
    ConsoleUI --> ParallelSolver
    ConsoleUI --> HtmlExporter
    ConsoleUI --> RunLogger
    ParallelSolver --> HospitalConfig
    ParallelSolver --> Schedule
    ParallelSolver --> IRule
    ParallelSolver --> WorkerInfo
    ParallelSolver --> RunLogger
    RuleFactory ..> IRule : creates
    ConsoleUI ..> RuleFactory : uses
```

---

## 3. Popis běhu aplikace (Behaviorální UML diagramy)

### 3.1 UML Activity Diagram – Průběh paralelního výpočtu

```mermaid
flowchart TD
    Start([Start: příkaz start]) --> Validate["QuickValidator.Validate()"]
    Validate -->|Nalezeny chyby| ShowErr["Výpis chyb uživateli (výpočet se nespustí)"]
    ShowErr --> End([Konec])
    Validate -->|Konfigurace OK| Split["GenerateInitialBranches(): naplnění ConcurrentQueue"]
    Split --> Spawn["Spuštění N pracovních vláken (Task.Run)"]
    Spawn --> Dequeue{"WorkerLoop: TryDequeue(out branch)"}
    Dequeue -->|Fronta prázdná nebo Cancel| FinishWorker["Ukončení vlákna + zápis do RunLogger"]
    Dequeue -->|Získána větev| Backtrack["Rekurzivní Backtrack()"]
    Backtrack --> PauseCheck{"Je aktivní pauza?"}
    PauseCheck -->|Ano| WaitGate["ManualResetEventSlim.Wait(token)"]
    WaitGate --> Backtrack
    PauseCheck -->|Ne| Partial{"IsValidPartial() OK?"}
    Partial -->|Ne| Prune["Oříznutí větve: RemoveAt()"]
    Partial -->|Ano| Complete{"Jsou obsazeny všechny směny?"}
    Complete -->|Ne| Backtrack
    Complete -->|Ano| FinalCheck{"IsValidComplete() OK?"}
    FinalCheck -->|Ne| Prune
    FinalCheck -->|Ano| Save["Interlocked.Increment + uložení ukázky pod lock"]
    Save --> LimitCheck{"Dosažen LIMIT N?"}
    LimitCheck -->|Ano| CancelAll["CancellationTokenSource.Cancel()"]
    LimitCheck -->|Ne| Prune
    CancelAll --> FinishWorker
    FinishWorker --> Join["Task.WaitAll() -> FinishRun()"]
    Join --> End
```

### 3.2 UML State Diagram – Stavy výpočtu

```mermaid
stateDiagram-v2
    [*] --> Pripraveno : Načtení konfigurace (load / new / edit)
    Pripraveno --> Bezi : start
    Bezi --> Pozastaveno : pause (ManualResetEventSlim.Reset)
    Pozastaveno --> Bezi : resume (ManualResetEventSlim.Set)
    Bezi --> Zastaveno : stop / timeout / limit
    Pozastaveno --> Zastaveno : stop
    Bezi --> Dokonceno : Vyčerpání všech větví
    Zastaveno --> Bezi : restart / start
    Dokonceno --> Bezi : restart / start
    Pozastaveno --> [*] : exit
    Zastaveno --> [*] : exit
    Dokonceno --> [*] : exit
    Pripraveno --> [*] : exit
```

### 3.3 Synchronizační primitiva v `ParallelSolver`
* **`ConcurrentQueue<Schedule>`** – vláknově bezpečná fronta počátečních větví (každé vlákno si odebírá vlastní nezávislou větev, nevzniká duplicitní práce).
* **`ManualResetEventSlim`** – šetrné uspání vláken při příkazu `pause` bez vytěžování CPU a okamžité probuzení při `resume`.
* **`CancellationTokenSource`** – jednotný mechanismus pro ukončení výpočtu při `stop`, vypršení `TIMEOUT` i dosažení `LIMIT`.
* **`Interlocked`** – atomické zvyšování a snižování celkového počítadla řešení bez nutnosti zamykání při každém nalezeném řešení.
* **`lock`** – ochrana sdíleného seznamu ukázkových rozpisů (`_sampleSolutions`) a zápisu do log souboru (`RunLogger`).

---

## 4. Rozhraní, závislosti a licenční informace

### 4.1 Použité technologie a knihovny třetích stran
* **Platforma:** .NET 8.0 (C#), cílový runtime `win-x64`.
* **Knihovny třetích stran:** **Žádné.** Aplikace nepoužívá žádné externí NuGet balíčky ani externí služby (databáze, síťové servery). Využívá výhradně standardní knihovnu .NET (`System.Text.Json`, `System.Collections.Concurrent`, `System.Threading`, `System.Diagnostics`).

### 4.2 Právní a licenční aspekty
Projekt byl vytvořen jako školní práce na SPŠE Ječná. Zdrojový kód je poskytován pod licencí **MIT** (volné použití, úpravy a šíření pro studijní a nekomerční účely při zachování uvedení autora). Modelová pravidla plánování směn slouží výhradně pro účely demonstrace algoritmu a nenahrazují právní předpisy zákoníku práce.

---

## 5. Konfigurace, import a export dat

### 5.1 Import – Konfigurační soubor JSON (`/configs/*.json`)
Aplikace načítá vstupy z formátu JSON v kódování UTF-8 (názvy klíčů nerozlišují velikost písmen). Dny jsou uvnitř souboru indexovány od `0` (`0` = Den 1 / Pondělí; víkend = `day % 7 >= 5`).

**Povinné položky kořenového objektu:**
* `hospitalName` *(string)* – název nemocnice/oddělení.
* `daysCount` *(int, >= 1)* – počet plánovaných dnů.
* `defaultDayDoctors` *(int, >= 1)* – počet lékařů na denní směně.
* `defaultNightDoctors` *(int, >= 1)* – počet lékařů na noční směně.
* `doctors` *(pole objektů)* – seznam lékařů (`name` povinné, `qualifications` nepovinné pole řetězců).
* `rules` *(pole objektů)* – seznam omezujících pravidel (každé má povinný klíč `type`).

**Nepovinné položky kořenového objektu:**
* `weekendDayDoctors`, `weekendNightDoctors` *(int nebo `null`)* – odlišný počet lékařů o víkendech.

**Přípustné typy pravidel (`rules[].type`):**

| Typ (`type`) | Význam | Parametry |
| :--- | :--- | :--- |
| `MaxOneShiftPerDay` | Max 1 směna lékaře za den | *(globální)* |
| `NoDayAfterNight` | Po noční směně nesmí následující den na denní | *(globální)* |
| `UnavailableDays` | Lékař nemůže v zadaných dnech | `doctor`, `days` (pole indexů od 0) |
| `AllowedShiftType` | Pouze denní (`Day`) nebo noční (`Night`) směny | `doctor`, `shiftType`, volitelně `fromDay`, `toDay` |
| `ShiftCount` | Minimální a/nebo maximální počet směn | `doctor`, `min`, `max`, volitelně `shiftType`, `fromDay`, `toDay` |
| `RequiredQualification` | Povinný počet lékařů s danou atestací na směně | `qualification`, `min` |
| `ForbiddenPair` | Dva lékaři nesmí sloužit na stejné směně | `doctor`, `doctor2`, volitelně `exceptWeekends` |
| `RequiresColleague` | Lékař smí sloužit jen s některým z vybraných kolegů | `doctor`, `doctors` |
| `NoConsecutiveNights` | Zákaz 2 nočních směn po sobě | volitelně `doctor` (prázdné = pro všechny) |
| `MaxConsecutiveDays` | Maximální počet pracovních dnů v řadě | `max`, volitelně `doctor` |

### 5.2 Export dat
1. **HTML výstup (`HtmlExporter`):** Příkaz `html` vygeneruje samostatný HTML soubor s vloženým CSS v kódování UTF-8 obsahující tabulky ukázkových rozpisů (Den, Denní směna, Noční směna) a souhrnný řádek s celkovým počtem směn každého lékaře.
2. **Provozní logy (`RunLogger`):** Každý běh zapisuje časově označené záznamy (start, dokončené větve jednotlivých vláken, pauza, konec) do textového souboru ve složce `logs/`.

---

## 6. Instalace, spuštění a návod k použití

Podrobný rychlý přehled je uveden také v souboru [`README.md`](../README.md).

### 6.1 Spuštění bez IDE (doporučený způsob)
Aplikace nevyžaduje instalaci ani vývojové prostředí. Stačí spustit připravený soubor **`/bin/HospitalScheduler.exe`** (případně s volitelným parametrem konfiguračního souboru: `HospitalScheduler.exe vu3.json`; bez parametru se načte výchozí `vo1.json`). Výchozí počet vláken odpovídá počtu logických jader CPU (`Environment.ProcessorCount`) a výchozí režim je `ALL`.

### 6.2 Základní příkazy v konzoli
* `load <soubor>` – načte JSON ze složky `configs/` (např. `load vu3.json`).
* `new` / `edit` – vytvoří novou konfiguraci nebo upraví aktuální v interaktivním editoru (při zadávání nedostupných dnů podporuje i zkratky `vikend`, `po`, `ut`, `st`, `ct`, `pa`, `so`, `ne`).
* `mode all` | `mode limit <N>` | `mode timeout <sek>` – volba režimu běhu (v režimu `LIMIT N` se ukládá až `N` ukázek, max. 50).
* `threads <N>` – nastavení počtu paralelních vláken.
* `start` | `pause` | `resume` | `stop` | `restart` – ovládání výpočtu za běhu.
* `status` – průběžný stav, počet řešení, čas a statistiky jednotlivých vláken.
* `show` – vypíše uložené ukázky rozpisů přímo v konzoli.
* `html` – vygeneruje a otevře HTML přehled nalezených rozpisů.
* `help` | `exit` – nápověda / bezpečné ukončení programu.

---

## 7. Chybové stavy a jejich řešení

| Chybový stav | Detekce v aplikaci | Doporučené řešení |
| :--- | :--- | :--- |
| Soubor konfigurace nenalezen | `FileNotFoundException` v `ConfigLoader` | Zkontrolovat název souboru ve složce `/configs` (včetně přípony `.json`). |
| Syntaktická chyba v JSON | `JsonException` zachycená v `ConsoleUI` | Opravit formát JSON nebo konfiguraci upravit přes příkaz `edit`. |
| Neznámý typ pravidla / lékaře | `ArgumentException` v `RuleFactory` | Zkontrolovat shodu jména lékaře v poli `doctors` a správný název v `type`. |
| Zjevně nesplnitelné zadání | `QuickValidator.Validate()` při načtení i před startem | Upravit počty lékařů, volné dny nebo atestace přes `edit` (aplikace vypíše konkrétní den a důvod). |
| Pokus o spuštění 2. instance | Systémový `Mutex` v `Program.cs` | Použít již běžící okno aplikace; duplicitní instance se sama bezpečně ukončí. |

---

## 8. Testování, validace a výsledky

### 8.1 Automatické testy (`/test/HospitalScheduler.Tests`)
Sada 8 automatických testů bez externích frameworků (spuštění přes `dotnet run --project test/HospitalScheduler.Tests`):

| # | Test | Očekávaný výsledek | Výsledek |
| :-: | :--- | :--- | :-: |
| 1 | `vo1.json` (`ALL`, 2 vlákna) | Přesně 4 platné rozpisy | **PROŠEL** |
| 2 | `r5x.json` (`QuickValidator`) | Okamžitá detekce nedostatku lékařů v pátek | **PROŠEL** |
| 3 | `vu3.json` (`LIMIT 10`, 4 vlákna) | Zastavení přesně na 10 řešeních a uložení 10 ukázek | **PROŠEL** |
| 4 | `vt2.json` (`LIMIT 5`, 4 vlákna) | Nalezení 5 platných týdenních rozpisů | **PROŠEL** |
| 5 | `o4v.json` (`LIMIT 1`, 4 vlákna) | Nalezení platného 28denního rozpisu pro 10 lékařů | **PROŠEL** |
| 6 | `Schedule.Clone()` | Změna originálu neovlivní kopii | **PROŠEL** |
| 7 | `MaxOneShiftPerDayRule` | Druhá směna stejného lékaře tentýž den zamítnuta | **PROŠEL** |
| 8 | `RuleFactory` s neznámým pravidlem | Vyvolána výjimka `ArgumentException` | **PROŠEL** |

### 8.2 Manuální ověření a výkonnostní měření
* **VO1 (`vo1.json`):** Režim `ALL` nalezl přesně **4 platné rozpisy** za zlomek sekundy.
* **VT2 (`vt2.json`):** Režim `ALL` (Release) nalezl přesně **4 066 278 platných rozpisů** za **1,63 s** při rovnoměrném vytížení vláken.
* **VU3 (`vu3.json`):**
  * V režimu `LIMIT 10` okamžitě nalezeno a zobrazeno 10 platných rozpisů; správnost všech 8 pravidel byla ručně ověřena v HTML výstupu.
  * V zátěžovém testu (`ALL`, 12 vláken) bylo za **71,25 s** nalezeno **100 747 527 platných rozpisů** (~1,41 mil. řešení/s) s rovnoměrným vytížením všech 12 vláken (~8,2–8,7 mil. řešení na vlákno).
* **O4V (`o4v.json`):** V režimu `LIMIT 1` nalezen kompletní 28denní rozpis pro 10 lékařů (včetně snížených víkendových směn, dovolené, max 3 dnů v řadě a týdenních minim) za **0,02 s**.
* **R5X (`r5x.json`):** `QuickValidator` okamžitě odhalil nesplnitelnost (`Den 5: je potřeba 4 lékařů, ale dostupných je jen 2`) a umožnil konfiguraci rovnou upravit v editoru.

Všechny funkční i nefunkční požadavky zadání byly splněny.

---

## 9. Přehled verzí a známá omezení

### 9.1 Přehled verzí (Changelog)
* **v1.0 (prosinec 2026):** První kompletní verze – `ParallelSolver`, 10 pravidel (`IRule`), `QuickValidator`, `RunLogger`, `HtmlExporter`, `ConsoleUI`, interaktivní `ConfigEditor`, automatické testy a samostatný release build `.exe`.

### 9.2 Známá omezení (Issues)
* Aplikace modeluje pouze tvrdá omezení (*hard constraints*); nezávazné preference lékařů (např. Ivan a Jana v ukázce O4V) neovlivňují řazení výsledků.
* Pro velmi rozsáhlé prostory bez omezení počtu směn (např. 28 dní bez limitu) vrací hloubkový backtracking nejprve kombinace preferující lékaře s nižšími indexy v seznamu.