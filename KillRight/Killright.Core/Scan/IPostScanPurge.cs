namespace Killright.Core.Scan;

public interface IPostScanPurge
{
    void ScanStarted();

    void ScanFinished();

    Task<bool> RunPostScanPassAsync();
}
