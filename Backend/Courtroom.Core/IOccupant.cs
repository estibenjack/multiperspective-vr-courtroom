namespace Courtroom.Core;

public enum Role {Judge, Advocate, Witness}
public enum Stage {Opening, Examination, Closing}
public record Turn(Stage Stage, Role Role);
public record TrialAction(Role Actor, string Text);

public interface IOccupant
{
    TrialAction NextAction(Role role, IReadOnlyList<TrialAction> transcript);

    // TODO: introduce asynchronous responses for AI-powered occupants.
    //Task<TrialAction> NextActionAsync(Role role, IReadOnlyList<TrialAction> transcript);
}