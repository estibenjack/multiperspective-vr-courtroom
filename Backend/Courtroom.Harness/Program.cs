using Courtroom.Core;

// define scripted 6-turn trial sequence
var miniTrialTurns = new Turn[]
{
    new(Stage.Opening, Role.Judge),
    new(Stage.Examination, Role.Advocate),
    new(Stage.Examination, Role.Witness),
    new(Stage.Examination, Role.Advocate),
    new(Stage.Examination, Role.Witness),
    new(Stage.Closing, Role.Judge),
};

var session = new Session(miniTrialTurns);

var occupants = new Dictionary<Role, IOccupant>
{
    [Role.Judge] = new ScriptedFake(new[] { "Court is now in session.", "Court is adjourned." }),
    [Role.Advocate] = new ScriptedFake(new[] { "Where were you that night?", "Did you see the defendant?" }),
    [Role.Witness] = new ScriptedFake(new[] { "I was at home.", "No, I did not." }),
};

while (!session.IsFinished)
{
    // capture turn state before apply advances session
    var role = session.CurrentSpeaker;
    var stage = session.CurrentStage;
    var action = occupants[role].NextAction(role, session.Transcript);
    var dialogue = action.Text;
    
    // validate + record action
    session.Apply(action);
    
    Console.WriteLine($"Turn {session.Transcript.Count}:");
    Console.WriteLine($"  Role:          {role}");
    Console.WriteLine($"  Current Stage: {stage}");
    Console.WriteLine($"  Text:          {dialogue}");
    Console.WriteLine();
}

// print completion summary
Console.WriteLine(new string('-', 40));
Console.WriteLine("Trial completed successfully.");
Console.WriteLine($"Total actions recorded: {session.Transcript.Count}");