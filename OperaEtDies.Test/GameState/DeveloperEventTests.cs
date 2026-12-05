using OperaEtDies.Data;
using OperaEtDies.GameState;
using OperaEtDies.Town;
using static OperaEtDies.Test.TestData;

namespace OperaEtDies.Test.GameState;

/// <summary>
/// The ways developers and the start options change events: passing, firing, arming again, ending, passing a gate,
/// working out why an event isn't firing, a stand-in player answering hints, and watching events run.
/// </summary>
internal sealed class DeveloperEventTests
{
	[Test]
	public void PassingAnEventCarriesOutItsOnSkipStepsAndKeepsItFromFiring()
	{
		var reveal = new Step { Kind = StepKind.Reveal, Ui = [UiParts.Map] };
		var world = CreateWorld(true, Event("teach", OnUi(UiParts.Start), [SetNumber(3)], kind: EventKind.Tutorial, onSkip: [SetWorldFlag(), reveal]));

		world.PassEvent(world.GameData.Schedules.Events[0]);
		Assert.That((world.State.Properties.GetFlag(KnightArrived), world.IsRevealed(UiParts.Map), world.State.IsTutorialSkipped), Is.EqualTo((true, true, false)));
		Assert.That((world.State.Events["teach"].HasFired, world.State.Events["teach"].HasFinished), Is.EqualTo((true, true)));

		world.ReportUiUsed(UiParts.Start);
		Assert.That(world.State.Properties.GetNumber(Tribute), Is.Zero);
	}

	[Test]
	public void PassingARunningEventEndsItWithoutItsSteps()
	{
		var gate = new Step { Kind = StepKind.Gate, On = new EventHappening { UsedUi = UiParts.Map } };
		var world = CreateWorld(true, Event("wait", OnUi(UiParts.Start), [gate, SetNumber(3)], EventSubject.World, onSkip: [SetWorldFlag()]));
		world.ReportUiUsed(UiParts.Start);
		Assume.That(world.EventRuns, Has.Count.EqualTo(1));

		world.PassEvent(world.GameData.Schedules.Events[0]);
		Assert.That((world.EventRuns.Count, world.State.Properties.GetFlag(KnightArrived), world.State.Properties.GetNumber(Tribute)), Is.EqualTo((0, true, 0)));
	}

	[Test]
	public void FiringAnEventIgnoresItsTriggerAndArmingItAgainLetsItFireAgain()
	{
		var world = CreateWorld(true, Event("arrive", OnUi(UiParts.Map), [SetWorldFlag()], EventSubject.World));
		var gameEvent = world.GameData.Schedules.Events[0];

		Assert.That(world.FireEvent(gameEvent), Is.True);
		Assert.That((world.State.Properties.GetFlag(KnightArrived), world.State.Events["arrive"].HasFinished), Is.EqualTo((true, true)));

		world.State.Properties.Set(KnightArrived, false);
		world.ReportUiUsed(UiParts.Map);
		Assert.That(world.State.Properties.GetFlag(KnightArrived), Is.False);

		world.RearmEvent(gameEvent);
		Assert.That(world.State.Events.ContainsKey("arrive"), Is.False);
		world.ReportUiUsed(UiParts.Map);
		Assert.That(world.State.Properties.GetFlag(KnightArrived), Is.True);
	}

	[Test]
	public void AnEventWhoseRolesCantBeFilledDoesntFire()
	{
		var nobody = new Dictionary<string, EventRole?> { ["teacher"] = new() { Who = new Condition { Other = new CharacterCheck { Flags = new Dictionary<string, bool> { [TakenToKeep] = true } } } } };
		var world = CreateWorld(true, Event("teach", OnUi(UiParts.Map), [SetWorldFlag()], people: nobody));

		var gameEvent = world.GameData.Schedules.Events[0];
		Assert.That(world.FireEvent(gameEvent), Is.False);
		Assert.That(world.DiagnoseEvent(gameEvent), Is.EqualTo(new EventDiagnosis(IsRunning: false, IsArmed: true, IsTriggerMet: true, CanFillRoles: false, WaitsForHappening: true)));
	}

	[Test]
	public void DiagnosingAnEventSaysWhetherItsArmedAndItsTriggerIsMet()
	{
		var trigger = new EventTrigger { When = WorldFlag() };
		var world = CreateWorld(true, Event("after", trigger, [SetNumber(3)], EventSubject.World));
		var gameEvent = world.GameData.Schedules.Events[0];

		Assert.That(world.DiagnoseEvent(gameEvent), Is.EqualTo(new EventDiagnosis(false, true, false, true, false)));
		world.SetPropertyValue(world.State.Properties, KnightArrived, true);
		Assert.That(world.State.Properties.GetNumber(Tribute), Is.EqualTo(3), "Setting a value checks events, so the trigger fires.");
		Assert.That(world.DiagnoseEvent(gameEvent), Is.EqualTo(new EventDiagnosis(false, false, true, true, false)));
	}

	[Test]
	public void SettingAPersonsFlagChecksEvents()
	{
		var trigger = new EventTrigger { When = new Condition { Self = new CharacterCheck { Flags = new Dictionary<string, bool> { [TakenToKeep] = true } } } };
		var world = CreateWorld(true, Event("taken", trigger, [SetWorldFlag()]));

		world.SetPropertyValue(world.Player, TakenToKeep, true);
		Assert.That((((IConditionSubject) world.Player).GetFlag(TakenToKeep), world.State.Properties.GetFlag(KnightArrived)), Is.EqualTo((true, true)));
		world.SetPropertyValue(world.Player, TakenToKeep, false);
		Assert.That(((IConditionSubject) world.Player).GetFlag(TakenToKeep), Is.False);
	}

	[Test]
	public void EndingARunAndPassingItsGate()
	{
		var gate = new Step { Kind = StepKind.Gate, Until = WorldFlag() };
		var world = CreateWorld(true, Event("wait", OnUi(UiParts.Start), [gate, SetNumber(3), gate], EventSubject.World));
		world.ReportUiUsed(UiParts.Start);
		var run = world.EventRuns.Single();

		Assert.That(world.PassEventGate(run), Is.True);
		Assert.That((world.State.Properties.GetNumber(Tribute), run.Sequence.Step), Is.EqualTo((3, 2)));

		world.EndEventRun(run);
		Assert.That((world.EventRuns.Count, world.State.Events["wait"].HasFinished), Is.EqualTo((0, true)));
		Assert.That(world.PassEventGate(run), Is.False);
	}

	[Test]
	public void AStandInPlayerAnswersHintsWhenTheTutorialPlaysHeadless()
	{
		var hint = new Step { Kind = StepKind.Hint, Text = Text("Open the map."), Ui = [UiParts.Map] };
		var gate = new Step { Kind = StepKind.Gate, On = new EventHappening { UsedUi = UiParts.Map } };
		var narrate = new Step { Kind = StepKind.Narrate, Text = Text("That's the village."), Minutes = Amount(5) };
		var world = CreateWorld(true, Event("map", OnUi(UiParts.Start), [hint, gate, narrate, SetWorldFlag()], kind: EventKind.Tutorial));

		world.ReportUiUsed(UiParts.Start);
		Assert.That((world.EventRuns.Count, world.State.Properties.GetFlag(KnightArrived)), Is.EqualTo((1, false)), "Without a stand-in player, the gate waits.");

		world.AnswersHints = true;
		world.RearmEvent(world.GameData.Schedules.Events[0]);
		world.EndEventRun(world.EventRuns.Single());
		world.ReportUiUsed(UiParts.Start);
		world.AdvanceTime(world.GameData.Calendar.CreateTimeOffset(0, 0, 10));
		Assert.That((world.EventRuns.Count, world.State.Properties.GetFlag(KnightArrived)), Is.EqualTo((0, true)));
	}

	[Test]
	public void WatchersSeeEventsFireReachStepsAndEnd()
	{
		var wait = new Step { Kind = StepKind.Wait, Minutes = Amount(10) };
		var world = CreateWorld(true, Event("hold", OnUi(UiParts.Start), [SetNumber(1), wait, SetWorldFlag()]), Event("passed", OnUi(UiParts.Map), [], onSkip: [SetNumber(5)]));
		var seen = new List<(EventStepKind Kind, string Event, int? Step, bool ByPerson)>();
		world.EventStepped += (_, e) => seen.Add((e.Kind, e.Event.Id, e.Step, e.Person is not null));

		world.ReportUiUsed(UiParts.Start);
		world.AdvanceTime(world.GameData.Calendar.CreateTimeOffset(0, 0, 15));
		world.PassEvent(world.GameData.Schedules.Events[1]);

		Assert.That(seen, Is.EqualTo(new[]
		{
			(EventStepKind.Fired, "hold", (int?) null, false),
			(EventStepKind.Step, "hold", 0, false),
			(EventStepKind.Step, "hold", 1, false),
			(EventStepKind.Step, "hold", 2, true),
			(EventStepKind.Ended, "hold", null, false),
			(EventStepKind.Passed, "passed", null, false),
		}));
	}

	private const string KnightArrived = "knightArrived";
	private const string Tribute = "tribute";
	private const string TakenToKeep = "takenToKeep";

	private static GameWorld CreateWorld(bool isHeadless, params GameEvent[] events)
	{
		var gameData = CreateGameData(withSchedules: true);
		gameData.Schedules.Events = events;
		var random = new Random(0);
		var world = GameWorld.CreateFromTown(gameData, TownGenerator.Generate(gameData, CreatePlayerTraits(gameData), random), random);
		world.IsHeadless = isHeadless;
		return world;
	}

	private static GameEvent Event(string id, EventTrigger trigger, IReadOnlyList<Step> steps, EventSubject subject = EventSubject.Player, IReadOnlyDictionary<string, EventRole?>? people = null,
		EventKind kind = EventKind.Story, IReadOnlyList<Step>? onSkip = null) =>
		new() { Id = id, Trigger = trigger, Steps = steps, Subject = subject, People = people, Kind = kind, OnSkip = onSkip };

	private static EventTrigger OnUi(string id) => new() { On = new EventHappening { UsedUi = id } };

	private static Condition WorldFlag() => new() { World = new WorldCheck { Flags = new Dictionary<string, bool> { [KnightArrived] = true } } };

	private static Step SetWorldFlag() => new() { Kind = StepKind.Set, Set = new StepSet { World = new PropertyChanges { Flags = new Dictionary<string, bool> { [KnightArrived] = true } } } };

	private static Step SetNumber(int value) => new() { Kind = StepKind.Set, Set = new StepSet { World = new PropertyChanges { Numbers = new Dictionary<string, int> { [Tribute] = value } } } };
}
