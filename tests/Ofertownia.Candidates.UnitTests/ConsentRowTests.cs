using Ofertownia.Candidates.Consents;

namespace Ofertownia.Candidates.UnitTests;

public sealed class ConsentRowTests
{
    [Test]
    public void Types_never_set_are_not_granted()
    {
        var states = ConsentRow.ForAllTypes([]);

        Assert.That(states, Is.EqualTo(new[]
        {
            new ConsentRow { Type = "current_recruitment", Granted = false, ChangedAt = null },
            new ConsentRow { Type = "future_recruitment", Granted = false, ChangedAt = null },
        }));
    }

    [Test]
    public void Saved_consents_are_returned_in_fixed_order()
    {
        var changedAt = new DateTimeOffset(2026, 11, 18, 9, 30, 0, TimeSpan.Zero);

        var states = ConsentRow.ForAllTypes(
        [
            new ConsentRow { Type = "future_recruitment", Granted = true, ChangedAt = changedAt },
            new ConsentRow { Type = "current_recruitment", Granted = false, ChangedAt = changedAt.AddDays(-3) },
        ]);

        Assert.That(states.Select(state => state.Type), Is.EqualTo(new[] { "current_recruitment", "future_recruitment" }));
        Assert.That(states[0].Granted, Is.False);
        Assert.That(states[1], Is.EqualTo(new ConsentRow { Type = "future_recruitment", Granted = true, ChangedAt = changedAt }));
    }
}
