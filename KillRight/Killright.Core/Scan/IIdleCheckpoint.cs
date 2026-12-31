namespace Killright.Core.Scan;

public interface IIdleCheckpoint
{
    void ActivityStarted();

    Task<bool> ActivityFinished();
}
