// Autor: David Vepřek
using System.Text;
using HospitalScheduler.Models;
using HospitalScheduler.Rules;
using HospitalScheduler.Services;
using HospitalScheduler.Solver;

Console.OutputEncoding = Encoding.UTF8;

int passed = 0;
int failed = 0;

RunTest("1. VO1 najde přesně 4 platné rozpisy", () =>
{
    var config = new ConfigLoader().Load("vo1.json");
    var rules = RuleFactory.CreateRules(config);
    var solver = new ParallelSolver(config, rules, new RunLogger());

    solver.Start(threadCount: 2);
    solver.WaitUntilFinished();

    Assert(solver.TotalFoundCount == 4, $"Očekáváno 4 řešení, nalezeno {solver.TotalFoundCount}.");
});

RunTest("2. R5X okamžitě zachytí QuickValidator (nedostatek v pátek)", () =>
{
    var config = new ConfigLoader().Load("r5x.json");
    var errors = QuickValidator.Validate(config);

    Assert(errors.Count > 0, "QuickValidator měl nahlásit nedostatek lékařů v pátek.");
});

RunTest("3. VU3 s režimem LIMIT 10 zastaví přesně na 10 řešeních a uloží 10 ukázek", () =>
{
    var config = new ConfigLoader().Load("vu3.json");
    var rules = RuleFactory.CreateRules(config);
    var solver = new ParallelSolver(config, rules, new RunLogger());

    solver.Start(threadCount: 4, limit: 10, maxStoredSamples: 10);
    solver.WaitUntilFinished();

    Assert(solver.TotalFoundCount == 10, $"Očekáváno 10 řešení, nalezeno {solver.TotalFoundCount}.");
    Assert(solver.GetSampleSolutions().Count == 10, $"Očekáváno 10 uložených ukázek, uloženo {solver.GetSampleSolutions().Count}.");
});

RunTest("4. VT2 s režimem LIMIT 5 najde 5 platných týdenních rozpisů", () =>
{
    var config = new ConfigLoader().Load("vt2.json");
    var rules = RuleFactory.CreateRules(config);
    var solver = new ParallelSolver(config, rules, new RunLogger());

    solver.Start(threadCount: 4, limit: 5, maxStoredSamples: 5);
    solver.WaitUntilFinished();

    Assert(solver.TotalFoundCount == 5, $"Očekáváno 5 řešení, nalezeno {solver.TotalFoundCount}.");
});

RunTest("5. O4V (28 dní, 10 lékařů) najde platný rozpis v režimu LIMIT 1", () =>
{
    var config = new ConfigLoader().Load("o4v.json");
    var rules = RuleFactory.CreateRules(config);
    var solver = new ParallelSolver(config, rules, new RunLogger());

    solver.Start(threadCount: 4, limit: 1, maxStoredSamples: 1);
    solver.WaitUntilFinished();

    Assert(solver.TotalFoundCount == 1, $"Očekáváno 1 řešení, nalezeno {solver.TotalFoundCount}.");
});

RunTest("6. Schedule.Clone vytvoří nezávislou hlubokou kopii", () =>
{
    var config = new HospitalConfig
    {
        HospitalName = "Test",
        DaysCount = 1,
        DefaultDayDoctors = 1,
        DefaultNightDoctors = 1,
        Doctors = new List<DoctorConfig> { new() { Name = "Adam" } }
    };

    var original = new Schedule(config);
    original.Shifts[0].DoctorIds.Add(0);

    var copy = original.Clone();
    original.Shifts[0].DoctorIds.Clear();

    Assert(copy.Shifts[0].DoctorIds.Count == 1 && copy.Shifts[0].DoctorIds[0] == 0,
        "Klon byl ovlivněn změnou originálu.");
});

RunTest("7. MaxOneShiftPerDayRule zakáže stejného lékaře ve stejný den", () =>
{
    var config = new HospitalConfig
    {
        DaysCount = 1,
        DefaultDayDoctors = 1,
        DefaultNightDoctors = 1,
        Doctors = new List<DoctorConfig> { new() { Name = "Adam" } }
    };

    var schedule = new Schedule(config);
    var rule = new MaxOneShiftPerDayRule();

    schedule.Shifts[0].DoctorIds.Add(0);
    Assert(rule.IsValidPartial(schedule, 0, 0), "První směna v daný den měla projít.");

    schedule.Shifts[1].DoctorIds.Add(0);
    Assert(!rule.IsValidPartial(schedule, 1, 0), "Druhá směna stejného lékaře ve stejný den měla selhat.");
});

RunTest("8. RuleFactory vyhodí chybu pro neznámé pravidlo", () =>
{
    var config = new HospitalConfig
    {
        Rules = new List<RuleConfig> { new() { Type = "NeexistujiciPravidlo" } }
    };

    bool threw = false;
    try
    {
        RuleFactory.CreateRules(config);
    }
    catch (ArgumentException)
    {
        threw = true;
    }

    Assert(threw, "Očekávána výjimka ArgumentException.");
});

Console.WriteLine($"\nVýsledek testů: {passed} prošlo, {failed} selhalo.");
return failed == 0 ? 0 : 1;

void RunTest(string name, Action testAction)
{
    try
    {
        testAction();
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"[OK]   {name}");
        passed++;
    }
    catch (Exception ex)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"[FAIL] {name} -> {ex.Message}");
        failed++;
    }
    finally
    {
        Console.ResetColor();
    }
}

void Assert(bool condition, string message)
{
    if (!condition)
        throw new Exception(message);
}