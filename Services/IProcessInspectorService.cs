using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DECK.Models;

namespace DECK.Services
{
    public interface IProcessInspectorService : IDisposable
    {
        public IReadOnlyList<ProcessGroupSummary> LatestTopProcesses { get; }
        public event EventHandler<IReadOnlyList<ProcessGroupSummary>>? TopProcessesUpdated;
        public event EventHandler<OverloadAlertInfo>? SustainedOverloadDetected;

        public void Start();
        public Task RefreshNowAsync();
    }
}