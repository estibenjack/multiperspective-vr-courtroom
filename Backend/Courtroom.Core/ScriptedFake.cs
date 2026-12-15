namespace Courtroom.Core;

public class ScriptedFake : IOccupant
{
    private readonly Queue<string> lines;

    public ScriptedFake(IEnumerable<string> lines)
    {
        this.lines = new Queue<string>(lines);
    }

    public TrialAction NextAction(Role role, IReadOnlyList<TrialAction> transcript)
    {
        if (lines.Count == 0)
        {
            throw new InvalidOperationException("No scripted responses remaining");
        }

        return new TrialAction(role, lines.Dequeue());
    }
}