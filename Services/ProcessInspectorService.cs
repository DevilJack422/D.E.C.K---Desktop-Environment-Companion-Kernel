using System.Diagnostics;
using DECK.Constants;
using DECK.Models;

namespace DECK.Services
{
    public sealed class ProcessInspectorService : DisposableServiceBase, IProcessInspectorService
    {
        private readonly record struct ProcessSample(
            string Name,
            double CpuPercent,
            long MemoryBytes,
            bool IsResponding
        );

        private readonly ISettingsService _settingService;
        private readonly ISystemMonitorService _systemMonitor;
        private readonly Dictionary<int, (TimeSpan CpuTime, DateTime SampleUtc)> _cpuHistory = new();
        private readonly SemaphoreSlim _scanLock = new(1, 1);

        private const double MaxPercent = 100.0;
        private const double MinPercent = 0.0;
        private const double MinCpuSampleElapsedMs = 50.0;
        private const int MaxSystemPid = 4;
        private const int TimeoutMs = 200;

        private CancellationTokenSource? _cts;
        private DateTime? _overloadStartedUtc;
        private DateTime _lastestAlertFiredUtc = DateTime.MinValue;

        public IReadOnlyList<ProcessGroupSummary> LatestTopProcesses { get; private set; } = Array.Empty<ProcessGroupSummary>();

        public event EventHandler<IReadOnlyList<ProcessGroupSummary>>? TopProcessesUpdated;
        public event EventHandler<OverloadAlertInfo>? SustainedOverloadDetected;

        public ProcessInspectorService(ISettingsService settingsService, ISystemMonitorService systemMonitor)
        {
            _settingService = settingsService;
            _systemMonitor = systemMonitor;
        }

        public void Start()
        {
            if (_cts is not null) return;

            _cts = new CancellationTokenSource();
            _ = Task.Run(() => InspectorLoopAsync(_cts.Token));
        }

        public async Task RefreshNowAsync()
        {
            if (IsDisposed) return;

            await Task.Run(async () =>
            {
                bool lockTaken = false;
                try
                {
                    lockTaken = await _scanLock.WaitAsync(0);
                    if (!lockTaken || IsDisposed) return;

                    ScanProcessesCore();
                }
                catch (ObjectDisposedException)
                {
                    // App is closing, smoothly ignore
                }
                finally
                {
                    if (lockTaken)
                    {
                        try { _scanLock.Release(); }
                        catch (ObjectDisposedException) { }
                    }
                }
            });
        }


        protected override void OnDisposeManaged()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
            
            if (_scanLock.Wait(TimeoutMs))
                _scanLock.Dispose();

            _cpuHistory.Clear();

            base.OnDisposeManaged();
        }

        private async Task InspectorLoopAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                await RefreshNowAsync();

                try
                {
                    await Task.Delay(AppConstants.SystemMonitor.ProcessScanIntervalMs, token);
                }
                catch (Exception e) when (e is OperationCanceledException or ObjectDisposedException)
                {
                    break;
                }
            }
        }

        private void ScanProcessesCore()
        {
            DateTime nowUtc = DateTime.UtcNow;

            HashSet<string> exemptSet = new(
                _settingService.CurrentSettings.System.AlertExemptApps,
                StringComparer.OrdinalIgnoreCase);

            var activePids = new HashSet<int>();
            var grouped = new Dictionary<string, ProcessGroupSummary>(StringComparer.OrdinalIgnoreCase);

            Process[] processes = Process.GetProcesses();

            foreach (var proc in processes)
            {
                using (proc)
                {
                    if (!TrySampleProcess(proc, nowUtc, activePids, out ProcessSample sample))
                        continue;

                    AddOrUpdateGroup(grouped, exemptSet, sample);
                }
            }

            List<int> deadPids = _cpuHistory.Keys.Where(pid => !activePids.Contains(pid)).ToList();

            foreach (int deadPid in deadPids)
            {
                _cpuHistory.Remove(deadPid);
            }

            long totalSysRam = Math.Max(1L, _systemMonitor.LatestSnapshot.RamTotalBytes);

            List<ProcessGroupSummary> top5 = grouped.Values
                .OrderByDescending(x => Math.Max(x.CpuPercent, (double)x.MemoryBytes / totalSysRam * MaxPercent))
                .Take(AppConstants.SystemMonitor.TopProcessCount)
                .ToList();

            LatestTopProcesses = top5;
            TopProcessesUpdated?.Invoke(this, top5);
            EvaluateOverloadAlert(top5, nowUtc);
        }

        private void EvaluateOverloadAlert(IReadOnlyList<ProcessGroupSummary> top5, DateTime nowUtc)
        {
            SystemMetricsSnapshot snap = _systemMonitor.LatestSnapshot;
            SystemSettings sys = _settingService.CurrentSettings.System;

            bool cpuOver = snap.CpuPercent >= sys.CpuAlertThresholdPercent;
            bool ramOver = snap.RamPercent >= sys.RamAlertThresholdPercent;

            if (!cpuOver && !ramOver)
            {
                _overloadStartedUtc = null;
                return;
            }

            ProcessGroupSummary? culprit = top5
                .Where(x => !x.IsExempt)
                .OrderByDescending(x => cpuOver ? x.CpuPercent : x.MemoryBytes)
                .FirstOrDefault();

            if (culprit is null)
            {
                _overloadStartedUtc = null;
                return;
            }

            if (_overloadStartedUtc is null)
            {
                _overloadStartedUtc = nowUtc;
                return;
            }

            double sustainedSec = (nowUtc - _overloadStartedUtc.Value).TotalSeconds;
            if (sustainedSec >= sys.SustainedAlertSeconds
                && (nowUtc - _lastestAlertFiredUtc).TotalSeconds >= AppConstants.SystemMonitor.AlertCooldownSeconds)
            {
                _lastestAlertFiredUtc = nowUtc;
                
                var alert = new OverloadAlertInfo(
                    MetricName: cpuOver ? "CPU" : "RAM",
                    CurrentPercent: cpuOver ? snap.CpuPercent : snap.RamPercent,
                    ThresholdPercent: cpuOver ? sys.CpuAlertThresholdPercent : sys.RamAlertThresholdPercent,
                    SustainedSeconds: (int)sustainedSec,
                    TopCulpritApp: culprit.DisplayTitle,
                    CulpritDetail: $"{culprit.CpuDisplay} CPU // {culprit.MemoryDisplay} RAM"
                );

                SustainedOverloadDetected?.Invoke(this, alert);
            }
        }

        private bool TrySampleProcess(Process proc, DateTime nowUtc, HashSet<int> activePids, out ProcessSample sample)
        {
            sample = default;

            try
            {
                int pid = proc.Id;
                if (pid <= MaxSystemPid) return false;

                string name = proc.ProcessName;
                activePids.Add(pid);

                sample = new ProcessSample(
                    Name: name,
                    CpuPercent: SampleCpuPercent(proc, pid, nowUtc),
                    MemoryBytes: GetMemoryBytes(proc),
                    IsResponding: CheckIsResponding(proc)
                );

                return true;
            }
            catch
            {
                return false;
            }
        }

        private static void AddOrUpdateGroup(Dictionary<string, ProcessGroupSummary> grouped, HashSet<string> exemptSet, in ProcessSample sample)
        {
            if (!grouped.TryGetValue(sample.Name, out ProcessGroupSummary? group))
            {
                group = new ProcessGroupSummary
                {
                    AppName = sample.Name,
                    InstanceCount = 0,
                    IsResponding = true,
                    IsExempt = exemptSet.Contains(sample.Name)
                };
                grouped[sample.Name] = group;
            }

            group.InstanceCount++;
            group.CpuPercent = Math.Min(MaxPercent, group.CpuPercent + sample.CpuPercent);
            group.MemoryBytes += sample.MemoryBytes;
            group.IsResponding &= sample.IsResponding;
        }

        private double SampleCpuPercent(Process proc, int pid, DateTime nowUtc)
        {
            try
            {
                TimeSpan totalCpu = proc.TotalProcessorTime;

                if (!_cpuHistory.TryGetValue(pid, out var prev))
                {
                    _cpuHistory[pid] = (totalCpu, nowUtc);
                    return 0.0;
                }

                double elapsedMs = (nowUtc - prev.SampleUtc).TotalMilliseconds;
                if (elapsedMs <= MinCpuSampleElapsedMs)
                    return 0.0;

                double cpuDeltaMs = (totalCpu - prev.CpuTime).TotalMilliseconds;
                double rawPercent = (cpuDeltaMs / (elapsedMs * Environment.ProcessorCount)) * MaxPercent;
                double cpuPercent = Math.Clamp(rawPercent, MinPercent, MaxPercent);

                _cpuHistory[pid] = (totalCpu, nowUtc);
                return cpuPercent;
            }
            catch
            {
                return 0.0;
            }
        }

        private static long GetMemoryBytes(Process proc)
        {
            try { return proc.WorkingSet64; }
            catch { return 0L; }
        }

        private static bool CheckIsResponding(Process proc)
        {
            try { return proc.MainWindowHandle == IntPtr.Zero || proc.Responding; }
            catch { return true; }
        }
    }
}