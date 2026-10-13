using Ofertownia.Candidates.Retention;

namespace Ofertownia.Candidates.UnitTests;

public sealed class RetentionOptionsTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 20, 10, 0, 0, TimeSpan.Zero);

    [Test]
    public void Default_period_is_24_months()
    {
        Assert.That(new RetentionOptions().InactiveBefore(Now), Is.EqualTo(new DateTimeOffset(2024, 11, 20, 10, 0, 0, TimeSpan.Zero)));
    }

    [Test]
    public void Configured_period_is_counted_in_calendar_months()
    {
        var options = new RetentionOptions { InactiveMonths = 9 };

        Assert.That(options.InactiveBefore(new DateTimeOffset(2026, 11, 30, 8, 0, 0, TimeSpan.Zero)),
            Is.EqualTo(new DateTimeOffset(2026, 2, 28, 8, 0, 0, TimeSpan.Zero)));
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void Period_shorter_than_one_month_is_a_configuration_error(int months)
    {
        var options = new RetentionOptions { InactiveMonths = months };

        Assert.That(() => options.InactiveBefore(Now),
            Throws.InstanceOf<InvalidOperationException>().With.Message.Contains("Retention:InactiveMonths"));
    }
}
