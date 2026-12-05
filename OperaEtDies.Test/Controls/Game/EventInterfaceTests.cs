using GoldenAnvil.Utility;
using OperaEtDies.Controls.Game;
using OperaEtDies.Data;
using OperaEtDies.GameState;

namespace OperaEtDies.Test.Controls.Game;

internal sealed class EventInterfaceTests
{
	[Test]
	public void TheStoryIsToldInTheLocationWithTheParagraphBefore()
	{
		var thought = new Step { Kind = StepKind.Narrate, Text = Text("Time to get up."), Thought = true };
		var choose = new Step { Kind = StepKind.Choose, Options = [Option("Get up"), Option("Sleep in")] };
		var narrate = new Step { Kind = StepKind.Narrate, Text = Text("The house is cold.") };
		using var viewModel = CreateViewModel(Event("wake", OnUi(UiParts.Start), [thought, choose, narrate]));
		viewModel.ReportUiUsed(UiParts.Start);

		var location = viewModel.CurrentLocation;
		var story = location.Story!;
		Assert.That((story.Previous, story.Current?.Text, story.Current?.IsThought), Is.EqualTo(((object?) null, "Time to get up.", true)));
		Assert.That(story.Choices.Select(x => (x.Text, x.Badge)), Is.EqualTo(new[] { (OurResources.StoryContinue, (string?) "1") }));
		Assert.That((location.IsBlocked, location.Steps, location.CanWait), Is.EqualTo((true, (object?) null, false)));

		// Going on shows the choice under the thought, numbered from 1.
		Assert.That(viewModel.ChooseNumber(1), Is.True);
		story = viewModel.CurrentLocation.Story!;
		Assert.That((story.Previous?.Text, story.Current), Is.EqualTo(("Time to get up.", (object?) null)));
		Assert.That(story.Choices.Select(x => (x.Text, x.Badge)), Is.EqualTo(new[] { ("Get up", (string?) "1"), ("Sleep in", "2") }));

		// The choice is the paragraph before the narration after it, muted, and logged.
		Assert.That(viewModel.ChooseNumber(2), Is.True);
		story = viewModel.CurrentLocation.Story!;
		Assert.That((story.Previous?.Text, story.Previous?.IsChoice, story.Current?.Text), Is.EqualTo(("Sleep in", true, "The house is cold.")));
		var told = viewModel.EventLog.Entries.Where(x => x.IsThought || x.IsChoice).Select(x => x.Text).ToList();
		Assert.That(told, Is.EqualTo(new[] { "Time to get up.", OurResources.LogChose.FormatCurrentCulture("Sleep in") }));

		Assert.That(viewModel.ChooseNumber(1), Is.True);
		Assert.That(viewModel.CurrentLocation.Story, Is.Null);
	}

	[Test]
	public void StepsAnEventForcesOnThePlayerGoOnButCantBeStopped()
	{
		var wait = new Step { Kind = StepKind.Wait, Minutes = TestData.Amount(30) };
		using var viewModel = CreateViewModel(Event("hold", OnUi(UiParts.Start), [wait, SetWorldFlag()]));
		viewModel.ReportUiUsed(UiParts.Start);

		var location = viewModel.CurrentLocation;
		var steps = location.Steps!;
		Assert.That((steps.IsForced, steps.IsListShown, steps.Primary.Alternatives.Count, location.CanWait), Is.EqualTo((true, false, 0, false)));

		var start = viewModel.World.Time;
		Assert.That(viewModel.ChooseNumber(location.Connections.Count + 1), Is.True);
		Assert.That(viewModel.World.State.Properties.GetFlag(KnightArrived), Is.True);
		Assert.That(viewModel.World.Time, Is.GreaterThanOrEqualTo(start + viewModel.World.GameData.Calendar.CreateTimeOffset(0, 0, 30)));
	}

	[Test]
	public void PartsOfTheInterfaceDoNothingUntilTheyreRevealed()
	{
		using var viewModel = CreateViewModel(Event("teach", OnUi(UiParts.Start), [SetWorldFlag()], kind: EventKind.Tutorial));
		Assert.That(viewModel.World.IsRevealed(UiParts.Map), Is.False);

		viewModel.ToggleMap();
		viewModel.HandleHotkey(new Hotkey(HotkeyCommand.Villagers));
		Assert.That(viewModel.HasSheets, Is.False);

		viewModel.World.SkipTutorial();
		viewModel.ToggleMap();
		Assert.That(viewModel.IsMapOpen, Is.True);
	}

	[Test]
	public void UsingAPartOfTheInterfaceIsToldToEvents()
	{
		using var viewModel = CreateViewModel(Event("used", OnUi(UiParts.Map), [SetWorldFlag()], EventSubject.World));
		viewModel.ToggleMap();
		Assert.That(viewModel.World.State.Properties.GetFlag(KnightArrived), Is.True);
	}

	[Test]
	public void HintsLastUntilTheirGatePassesOrThePlayerClosesThem()
	{
		var hint = new Step { Kind = StepKind.Hint, Text = Text("Open the map."), Ui = [UiParts.Map] };
		var gate = new Step { Kind = StepKind.Gate, On = new EventHappening { UsedUi = UiParts.Map } };
		var again = new Step { Kind = StepKind.Hint, Text = Text("This is the log."), Ui = [UiParts.Log], Close = true };
		using var viewModel = CreateViewModel(Event("teach", OnUi(UiParts.Start), [hint, gate, again, SetWorldFlag()]));
		viewModel.ReportUiUsed(UiParts.Start);
		Assert.That(viewModel.UiParts.Hints.Select(x => (x.Text, x.Ui.Single(), x.CanClose)), Is.EqualTo(new[] { ("Open the map.", UiParts.Map, false) }));

		// A hint asking the player to do something can't be closed.
		viewModel.UiParts.Hints[0].Dismiss();
		Assert.That(viewModel.UiParts.Hints, Has.Count.EqualTo(1));

		viewModel.ToggleMap();
		Assert.That(viewModel.UiParts.Hints.Select(x => (x.Text, x.CanClose)), Is.EqualTo(new[] { ("This is the log.", true) }));

		// The event waits for the player to close a hint they can close.
		viewModel.World.AdvanceTime(viewModel.World.GameData.Calendar.CreateTimeOffset(0, 1, 0));
		viewModel.UiParts.Refresh();
		Assert.That((viewModel.UiParts.Hints.Count, viewModel.World.State.Properties.GetFlag(KnightArrived)), Is.EqualTo((1, false)));

		viewModel.UiParts.Hints[0].Dismiss();
		Assert.That((viewModel.UiParts.Hints.Count, viewModel.World.State.Properties.GetFlag(KnightArrived)), Is.EqualTo((0, true)));
	}

	[Test]
	public void UntilDoItForMeIsRevealedAStepThePlayerDoesThemselvesIsOnlyNamed()
	{
		using var viewModel = CreateViewModel(Event("teach", OnUi(UiParts.Start), [SetWorldFlag()], kind: EventKind.Tutorial));
		var water = viewModel.World.GameData.Schedules.Needs.Single(x => x.Id == "water");
		viewModel.World.Player.SetProgress(water, 0);
		viewModel.StartNeed(water);

		var primary = viewModel.CurrentLocation.Steps!.Primary;
		Assert.That((primary.CanDo(), primary.Alternatives.Count), Is.EqualTo((false, 0)));
		Assert.That(primary.Text, Is.Not.EqualTo(OurResources.PlayerStepsAutomatic));

		viewModel.World.SkipTutorial();
		viewModel.CurrentLocation.Refresh();
		primary = viewModel.CurrentLocation.Steps!.Primary;
		Assert.That((primary.Text, primary.CanDo(), primary.Alternatives.Count), Is.EqualTo((OurResources.PlayerStepsAutomatic, true, 1)));
	}

	[Test]
	public void AStepThatOnlyPassesTimeHasItsOwnButton()
	{
		using var viewModel = CreateViewModel();
		var world = viewModel.World;
		world.AdvanceTime(world.GameData.Calendar.CreateTimeOffset(0, 7, 0));
		viewModel.CurrentLocation.Refresh();
		var hunger = world.GameData.Schedules.Needs.Single(x => x.Id == "hunger");
		viewModel.StartNeed(hunger);

		var steps = viewModel.CurrentLocation.Steps!;
		Assume.That(world.Player.Current?.CurrentStep?.Kind, Is.EqualTo(StepKind.Do));
		Assert.That((steps.Action?.IsDoneForPlayer, steps.Primary.Text == OurResources.PlayerStepsAutomatic), Is.EqualTo(((bool?) true, false)));
		Assert.That(steps.Primary.Alternatives.Select(x => x.Text), Is.EqualTo(new[] { OurResources.PlayerStepsDoAll }));
	}

	[Test]
	public void AWalkAnEventTakesThePlayerOnStopsAtEachQuarter()
	{
		var walk = TestData.GoTo(TestData.Quarters(true, "square", "landmark"));
		using var viewModel = CreateViewModel(Event("walk", OnUi(UiParts.Start), [walk, SetWorldFlag()]));
		var world = viewModel.World;
		var home = world.Player.Location;
		viewModel.ReportUiUsed(UiParts.Start);
		Assume.That(viewModel.CurrentLocation.Steps?.IsForced, Is.True);

		Assert.That(viewModel.ChooseNumber(viewModel.CurrentLocation.Connections.Count + 1), Is.True);
		Assert.That(home.Exits.Select(x => x.Location), Does.Contain(world.Player.Location));
		for (var count = 0; count < 20 && !world.State.Properties.GetFlag(KnightArrived); count++)
			viewModel.ChooseNumber(viewModel.CurrentLocation.Connections.Count + 1);
		Assert.That(world.State.Properties.GetFlag(KnightArrived), Is.True);
	}

	private const string KnightArrived = "knightArrived";

	private static GameScreenViewModel CreateViewModel(params GameEvent[] events)
	{
		var gameData = TestData.CreateGameData(withSchedules: true);
		gameData.Schedules.Events = events;
		var world = GameWorld.CreateNewGame(gameData, TestData.CreatePlayerTraits(gameData), new Random(0));
		return new GameScreenViewModel(world);
	}

	private static GameEvent Event(string id, EventTrigger trigger, IReadOnlyList<Step> steps, EventSubject subject = EventSubject.Player, EventKind kind = EventKind.Story) =>
		new() { Id = id, Trigger = trigger, Steps = steps, Subject = subject, Kind = kind };

	private static EventTrigger OnUi(string id) => new() { On = new EventHappening { UsedUi = id } };

	private static StepOption Option(string title) => new() { Player = new StepOptionPlayer { Title = title } };

	private static LongText Text(string text) => new() { Text = text, Ai = true };

	private static Step SetWorldFlag() => new() { Kind = StepKind.Set, Set = new StepSet { World = new PropertyChanges { Flags = new Dictionary<string, bool> { [KnightArrived] = true } } } };
}
