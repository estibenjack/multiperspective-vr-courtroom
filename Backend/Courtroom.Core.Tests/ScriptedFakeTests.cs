namespace Courtroom.Core.Tests;

public class ScriptedFakeTests
{
    [Fact]
    public void NextAction_ReturnsNextScriptedLine()
    {
        // ARRANGE
        var fake = new ScriptedFake(new[] { "Hello, your honour." });

        // ACT
        var action = fake.NextAction(Role.Witness, Array.Empty<TrialAction>());

        // ASSERT
        Assert.Equal(Role.Witness, action.Actor);
        Assert.Equal("Hello, your honour.", action.Text);
    }

    [Fact]
    public void NextAction_ReturnsLinesInOrder()
    {
        // ARRANGE
        var fake = new ScriptedFake(new[]
        {
            "I was at home.",
            "I went to bed at ten."
        });

        // ACT
        var first = fake.NextAction(Role.Witness, Array.Empty<TrialAction>());
        var second = fake.NextAction(Role.Witness, Array.Empty<TrialAction>());

        // ASSERT
        Assert.Equal("I was at home.", first.Text);
        Assert.Equal("I went to bed at ten.", second.Text);
    }

    [Fact]
    public void NextAction_WhenQueueIsEmpty_ThrowsException()
    {
        // ARRANGE
        var fake = new ScriptedFake(Array.Empty<string>());

        // ACT & ASSERT
        Assert.Throws<InvalidOperationException>(() =>
            fake.NextAction(Role.Witness, Array.Empty<TrialAction>()));
    }

    [Fact]
    public void NextAction_UsesSuppliedRole()
    {
        // ARRANGE
        var fake = new ScriptedFake(new[] { "I object!" });

        // ACT
        var action = fake.NextAction(Role.Advocate, Array.Empty<TrialAction>());

        // ASSERT
        Assert.Equal(Role.Advocate, action.Actor);
    }
}
