namespace LostLink.Data;

public sealed class ApplicationState
{
    private long _homeVisits;
    public long RecordHomeVisit() => Interlocked.Increment(ref _homeVisits);
}
