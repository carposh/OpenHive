namespace Sparedesk;

public class Planner(Settings settings)
{
    public static readonly TimeSpan AwayTime = TimeSpan.FromMinutes(5);

    bool wasActive;

    public bool IsWaiting { get; private set; }

    public bool IsDue(TimeSpan unused) => IsWaiting && (!settings.OnlyWhenAway || unused >= AwayTime);

    public bool Tick(DateTime now)
    {
        var isActive = settings.IsActive(now);
        var hasEnded = wasActive && !isActive;
        if (isActive && !wasActive) IsWaiting = true;
        if (!isActive) IsWaiting = false;
        wasActive = isActive;
        return hasEnded;
    }

    public void Refresh(DateTime now)
    {
        var isActive = settings.IsActive(now);
        if (isActive && !wasActive) IsWaiting = settings.OnlyWhenAway;
        if (!isActive) IsWaiting = false;
        wasActive = isActive;
    }

    public void Done() => IsWaiting = false;
}
