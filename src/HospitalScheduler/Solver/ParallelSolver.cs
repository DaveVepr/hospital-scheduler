// Autor: David Vepřek
using HospitalScheduler.Models;
using HospitalScheduler.Rules;
using HospitalScheduler.Services;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HospitalScheduler.Solver
{
    public class ParallelSolver
    {
        private readonly HospitalConfig _config;
        private readonly List<IRule> _rules;
        private readonly RunLogger _logger;

        private ConcurrentQueue<Schedule> _workQueue = new();
        private readonly ManualResetEventSlim _pauseEvent = new(true);
        private CancellationTokenSource? _cts;
        private readonly object _samplesLock = new();

        private readonly Stopwatch _stopwatch = new();
        private readonly List<Schedule> _sampleSolutions = new();
        private Task? _coordinatorTask;

        private long _totalFoundCount;
        private long? _limit;
        private int _maxStoredSamples;
        private int _splitDepth;
        private bool _stoppedByUser;
        private bool _limitReached;

        public long TotalFoundCount => Interlocked.Read(ref _totalFoundCount);
        public int PendingBranches => _workQueue.Count;
        public int TotalBranches { get; private set; }
        public int ThreadCount { get; private set; }
        public bool IsRunning { get; private set; }
        public bool IsPaused => IsRunning && !_pauseEvent.IsSet;
        public string StatusText { get; private set; } = "Připraveno";
        public TimeSpan Elapsed => _stopwatch.Elapsed;

        public ParallelSolver(HospitalConfig config, List<IRule> rules, RunLogger logger)
        {
            _config = config;
            _rules = rules;
            _logger = logger;
        }

        public void Start(int threadCount, long? limit = null, int? timeoutSeconds = null, int maxStoredSamples = 5)
        {
            if (IsRunning)
                Stop();

            ThreadCount = Math.Max(1, threadCount);
            _limit = limit;
            _maxStoredSamples = maxStoredSamples;
            _totalFoundCount = 0;
            _stoppedByUser = false;
            _limitReached = false;
            _sampleSolutions.Clear();
            _workQueue = new ConcurrentQueue<Schedule>();
            _pauseEvent.Set();

            _cts = new CancellationTokenSource();
            if (timeoutSeconds.HasValue && timeoutSeconds.Value > 0)
            {
                _cts.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds.Value));
            }

            Schedule emptySchedule = new(_config);
            _splitDepth = (emptySchedule.Shifts.Count > 2 && emptySchedule.Shifts[0].RequiredDoctors == 1) ? 2 : 1;
            GenerateInitialBranches(emptySchedule, 0, 0);
            TotalBranches = _workQueue.Count;

            IsRunning = true;
            StatusText = "Běží...";
            _stopwatch.Restart();

            _logger.Log($"START | Nemocnice: {_config.HospitalName} | Vlákna: {ThreadCount} | Větví ve frontě: {TotalBranches} | Limit: {(limit?.ToString() ?? "bez limitu")} | Timeout: {(timeoutSeconds?.ToString() ?? "bez limitu")} s");

            CancellationToken token = _cts.Token;
            Task[] workers = new Task[ThreadCount];
            for (int i = 0; i < ThreadCount; i++)
            {
                workers[i] = Task.Run(() => WorkerLoop(token));
            }

            _coordinatorTask = Task.Run(() =>
            {
                Task.WaitAll(workers);
                FinishRun(token);
            });
        }

        public void Pause()
        {
            if (!IsRunning || !_pauseEvent.IsSet)
                return;

            _pauseEvent.Reset();
            _stopwatch.Stop();
            StatusText = "Pozastaveno";
            _logger.Log($"PAUSE | Nalezeno zatím: {TotalFoundCount} | Zbývá větví: {PendingBranches}");
        }

        public void Resume()
        {
            if (!IsRunning || _pauseEvent.IsSet)
                return;

            _stopwatch.Start();
            _pauseEvent.Set();
            StatusText = "Běží...";
            _logger.Log("RESUME | Výpočet obnoven.");
        }

        public void Stop()
        {
            if (!IsRunning)
                return;

            _stoppedByUser = true;
            _cts?.Cancel();
            _pauseEvent.Set();
            _coordinatorTask?.Wait();
        }

        public void WaitUntilFinished()
        {
            _coordinatorTask?.Wait();
        }

        public List<Schedule> GetSampleSolutions()
        {
            lock (_samplesLock)
            {
                return new List<Schedule>(_sampleSolutions);
            }
        }

        private void FinishRun(CancellationToken token)
        {
            _stopwatch.Stop();

            if (_limitReached)
                StatusText = $"Dosažen limit ({_limit})";
            else if (_stoppedByUser)
                StatusText = "Zastaveno uživatelem";
            else if (token.IsCancellationRequested)
                StatusText = "Vypršel čas (TIMEOUT)";
            else
                StatusText = "Dokončeno (všechny možnosti)";

            IsRunning = false;
            _logger.Log($"KONEC | Stav: {StatusText} | Nalezeno: {TotalFoundCount} | Čas: {_stopwatch.Elapsed.TotalSeconds:F2} s");
        }

        private void GenerateInitialBranches(Schedule schedule, int shiftIndex, int startDoctorId)
        {
            if (shiftIndex == _splitDepth)
            {
                _workQueue.Enqueue(schedule.Clone());
                return;
            }

            Shift currentShift = schedule.Shifts[shiftIndex];
            if (currentShift.DoctorIds.Count == currentShift.RequiredDoctors)
            {
                GenerateInitialBranches(schedule, shiftIndex + 1, 0);
                return;
            }

            for (int docId = startDoctorId; docId < _config.Doctors.Count; docId++)
            {
                currentShift.DoctorIds.Add(docId);

                if (ArePartialRulesValid(schedule, shiftIndex, docId))
                {
                    GenerateInitialBranches(schedule, shiftIndex, docId + 1);
                }

                currentShift.DoctorIds.RemoveAt(currentShift.DoctorIds.Count - 1);
            }
        }

        private void WorkerLoop(CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested && _workQueue.TryDequeue(out Schedule? branch))
                {
                    Backtrack(branch, _splitDepth, 0, token);
                }
            }
            catch (OperationCanceledException)
            {
            }
        }

        private void Backtrack(Schedule schedule, int shiftIndex, int startDoctorId, CancellationToken token)
        {
            if (!_pauseEvent.IsSet)
                _pauseEvent.Wait(token);

            if (token.IsCancellationRequested)
                return;

            if (shiftIndex == schedule.Shifts.Count)
            {
                if (AreCompleteRulesValid(schedule))
                {
                    long currentCount = Interlocked.Increment(ref _totalFoundCount);

                    if (_limit.HasValue && currentCount > _limit.Value)
                    {
                        Interlocked.Decrement(ref _totalFoundCount);
                        _limitReached = true;
                        _cts?.Cancel();
                        return;
                    }

                    lock (_samplesLock)
                    {
                        if (_sampleSolutions.Count < _maxStoredSamples)
                        {
                            _sampleSolutions.Add(schedule.Clone());
                        }
                    }

                    if (_limit.HasValue && currentCount >= _limit.Value)
                    {
                        _limitReached = true;
                        _cts?.Cancel();
                    }
                }
                return;
            }

            Shift currentShift = schedule.Shifts[shiftIndex];

            if (currentShift.DoctorIds.Count == currentShift.RequiredDoctors)
            {
                Backtrack(schedule, shiftIndex + 1, 0, token);
                return;
            }

            for (int docId = startDoctorId; docId < _config.Doctors.Count; docId++)
            {
                if (token.IsCancellationRequested)
                    return;

                currentShift.DoctorIds.Add(docId);

                if (ArePartialRulesValid(schedule, shiftIndex, docId))
                {
                    Backtrack(schedule, shiftIndex, docId + 1, token);
                }

                currentShift.DoctorIds.RemoveAt(currentShift.DoctorIds.Count - 1);
            }
        }

        private bool ArePartialRulesValid(Schedule schedule, int shiftIndex, int doctorId)
        {
            foreach (var rule in _rules)
            {
                if (!rule.IsValidPartial(schedule, shiftIndex, doctorId))
                    return false;
            }
            return true;
        }

        private bool AreCompleteRulesValid(Schedule schedule)
        {
            foreach (var rule in _rules)
            {
                if (!rule.IsValidComplete(schedule))
                    return false;
            }
            return true;
        }
    }
}
