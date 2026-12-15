namespace Courtroom.Core;

public class Session
{
    private readonly IReadOnlyList<Turn> turns;
    private readonly List<TrialAction> transcript = new();
    private int currentTurnIndex;
    
    public Session(IReadOnlyList<Turn> turns)
    {
        ArgumentNullException.ThrowIfNull(turns);
        this.turns = turns.ToArray();
    }
    
    public Role CurrentSpeaker => !IsFinished
        ? turns[currentTurnIndex].Role
        : throw new InvalidOperationException("Session has finished");
    public Stage CurrentStage => !IsFinished
        ? turns[currentTurnIndex].Stage
        : throw new InvalidOperationException("Session has finished");
    public bool IsFinished => currentTurnIndex >= turns.Count;
    public IReadOnlyList<TrialAction> Transcript => transcript.AsReadOnly();

    public void Apply(TrialAction action)
    {
        ArgumentNullException.ThrowIfNull(action);
        if (string.IsNullOrWhiteSpace(action.Text))
        {
            throw new ArgumentException("Action text cannot be empty or whitespace", nameof(action));
        }
        if (IsFinished)
        {
            throw new InvalidOperationException("Session has finished");
        }
        if (action.Actor != CurrentSpeaker)
        {
            throw new InvalidOperationException("It's not this occupant's turn");
        }

        transcript.Add(action);
        currentTurnIndex++;
    }
}