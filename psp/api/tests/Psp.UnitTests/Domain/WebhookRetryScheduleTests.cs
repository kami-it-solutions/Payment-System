using Psp.Domain.Webhooks;

namespace Psp.UnitTests.Domain;

public sealed class WebhookRetryScheduleTests
{
    private static readonly DateTimeOffset _createdAt = new(2026, 12, 9, 9, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(1, 30)]
    [InlineData(2, 120)]
    [InlineData(3, 600)]
    [InlineData(4, 3600)]
    [InlineData(10, 3600)]
    public void RetriesComeAfterTheScheduledDelay(int attemptsMade, int delaySeconds)
    {
        var failedAt = _createdAt.AddMinutes(1);

        Assert.Equal(
            failedAt.AddSeconds(delaySeconds),
            WebhookRetrySchedule.NextAttemptAt(_createdAt, attemptsMade, failedAt));
    }

    [Fact]
    public void NoRetryRunsPastOneDay() =>
        Assert.Null(WebhookRetrySchedule.NextAttemptAt(_createdAt, 26, _createdAt.AddHours(23).AddMinutes(30)));

    [Fact]
    public void ARowFailingRightAwayGetsAtMostTwentySevenAttempts()
    {
        var attempts = 1;
        var now = _createdAt;

        while (WebhookRetrySchedule.NextAttemptAt(_createdAt, attempts, now) is { } next)
        {
            attempts++;
            now = next;
        }

        Assert.Equal(27, attempts);
    }
}
