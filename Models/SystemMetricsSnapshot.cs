namespace DECK.Models
{
    public sealed record SystemMetricsSnapshot(
        double CpuPercent,
        double RamPercent,
        double GpuPercent,
        double NetUpBytesPerSec,
        double NetDownBytesPerSec,
        double StorageUsedPercent,
        long RamUsedBytes,
        long RamTotalBytes,
        long StorageUsedBytes,
        long StorageTotalBytes,
        string StorageDriveName
    );
}