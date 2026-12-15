namespace Courtroom.Core.Tests;

public class SessionTests
{
    // shared trial sequence: opening, two examination rounds, and closing
    private static readonly Turn[] MiniTrialTurns =
    {
        new(Stage.Opening, Role.Judge),
        new(Stage.Examination, Role.Advocate),
        new(Stage.Examination, Role.Witness),
        new(Stage.Examination, Role.Advocate),
        new(Stage.Examination, Role.Witness),
        new(Stage.Closing, Role.Judge),
    };

    [Fact]
    public void FullMiniTrial_RunsToCompletion_WithFakes()
    {
        var occupants = new Dictionary<Role, IOccupant>
        {
            [Role.Judge] = new ScriptedFake(new[] { "Court is now in session.", "Court is adjourned." }),
            [Role.Advocate] = new ScriptedFake(new[] { "Where were you that night?", "Did you see the defendant?" }),
            [Role.Witness] = new ScriptedFake(new[] { "I was at home.", "No, I did not." }),
        };
        var session = new Session(MiniTrialTurns);

        // the driver orchestrates occupants independently of the session engine
        var stages = new List<Stage>();

        while (!session.IsFinished)
        {
            stages.Add(session.CurrentStage);

            var role = session.CurrentSpeaker;
            var action = occupants[role].NextAction(role, session.Transcript);
            session.Apply(action);
        }

        // ASSERT
        Assert.True(session.IsFinished);
        Assert.Equal(6, session.Transcript.Count);
        Assert.Equal(
            MiniTrialTurns.Select(t => t.Role),
            session.Transcript.Select(a => a.Actor));
        Assert.Equal("Court is now in session.", session.Transcript[0].Text);
        Assert.Equal("Court is adjourned.", session.Transcript[5].Text);
        Assert.Equal(MiniTrialTurns.Select(t => t.Stage), stages);
    }

    [Fact]
    public void OutOfTurnAction_IsRejected()
    {
        var session = new Session(MiniTrialTurns);
        var outOfTurn = new TrialAction(Role.Witness, "Let me speak first.");

        Assert.Throws<InvalidOperationException>(() => session.Apply(outOfTurn));
        // verify that a rejected action doesn't modify session state
        Assert.Empty(session.Transcript);
        Assert.Equal(Stage.Opening, session.CurrentStage);
        Assert.Equal(Role.Judge, session.CurrentSpeaker);
    }

    [Fact]
    public void ActionAfterCompletion_IsRejected()
    {
        var session = new Session(new[]
        {
            new Turn(Stage.Opening, Role.Judge)
        });

        session.Apply(new TrialAction(Role.Judge, "Court is open."));

        Assert.Throws<InvalidOperationException>(() =>
            session.Apply(new TrialAction(Role.Judge, "Another statement.")));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    [InlineData("\t")]
    [InlineData("\n")]
    public void EmptyOrWhitespaceAction_IsRejected(string text)
    {
        var session = new Session(MiniTrialTurns);
        var action = new TrialAction(Role.Judge, text);

        Assert.Throws<ArgumentException>(() => session.Apply(action));

        Assert.Empty(session.Transcript);
        Assert.Equal(Stage.Opening, session.CurrentStage);
        Assert.Equal(Role.Judge, session.CurrentSpeaker);
    }
}