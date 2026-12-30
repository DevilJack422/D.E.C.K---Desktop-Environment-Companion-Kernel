using DECK.Models;

namespace DECK.Services
{
    public interface ISystemMonitorService : IDisposable
    {
        public SystemMetricsSnapshot LatestSnapshot { get; }
        public event EventHandler<SystemMetricsSnapshot>? MetricsUpdated;

        public void Start();
        public void SetFastMode(bool enable);
    }
}