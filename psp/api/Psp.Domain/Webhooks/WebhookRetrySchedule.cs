namespace Psp.Domain.Webhooks;

// The first attempt is immediate, then 30 s, 2 min and 10 min, then every hour until 24 h after the row was created.
public static class WebhookRetrySchedule
{
    public static readonly TimeSpan GiveUpAfter = TimeSpan.FromHours(24);

    private static readonly TimeSpan[] _firstDelays =
        [TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(2), TimeSpan.FromMinutes(10)];

    private static readonly TimeSpan _laterDelay = TimeSpan.FromHours(1);

    public static DateTimeOffset? NextAttemptAt(DateTimeOffset createdAt, int attemptsMade, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(attemptsMade);

        var delay = attemptsMade <= _firstDelays.Length ? _firstDelays[attemptsMade - 1] : _laterDelay;
        var next = now + delay;

        return next <= createdAt + GiveUpAfter ? next : null;
    }
}
