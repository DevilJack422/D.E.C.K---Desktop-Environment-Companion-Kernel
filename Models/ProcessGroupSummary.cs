using DECK.Services;

namespace DECK.Models
{
    public sealed class ProcessGroupSummary
    {
        public string AppName { get; set; } = string.Empty;
        public string DisplayTitle => InstanceCount > 1 ? $"{AppName} ({InstanceCount})" : AppName;
        public string CpuDisplay => $"{CpuPercent:F1}%";
        public string MemoryDisplay => DataFormatHelper.FormatBytes(MemoryBytes);
        public string StatusDisplay => !IsResponding ? "NOT RESPONDING" : (IsExempt ? "EXEMPT // OK" : "RUNNING");
        public int InstanceCount { get; set; } = 1;
        public double CpuPercent { get; set; } = 0.0;
        public long MemoryBytes { get; set; } = 0;
        public bool IsResponding { get; set; } = true;
        public bool IsExempt { get; set; } = false;
    }
}