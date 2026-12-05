using OperaEtDies.Data;
using OperaEtDies.GameState;
using OperaEtDies.Town;
using static OperaEtDies.Test.TestData;

namespace OperaEtDies.Test;

[TestFixture]
public sealed class GameStartOptionsTests
{
	[Test]
	public void OptionsAreReadInOrder()
	{
		var options = GameStartOptions.Parse(["--NEW-GAME", "--seed", "12", "--skip-tutorial", "--pass", "a", "--set", "world.knightArrived", "--pass", "b", "--set", "player.age=30",
			"--advance", "day3@7:30", "--fire", "c", "--developer"], out var error)!;

		Assert.That(error, Is.Null);
		Assert.That((options.IsNewGame, options.Seed, options.IsTutorialSkipped), Is.EqualTo((true, (int?) 12, true)));
		Assert.That(options.Pass, Is.EqualTo(new[] { "a", "b" }));
		Assert.That(options.Set, Is.EqualTo(new[] { new StartSet("world", "knightArrived", null), new StartSet("player", "age", "30") }));
		Assert.That(options.Advance, Is.EqualTo(new StartTime("day3", (7 * 60) + 30)));
		Assert.That(options.Fire, Is.EqualTo(new[] { "c" }));
		Assert.That(options.ChangesWorld, Is.True);
	}

	[TestCase("--pass")]
	[TestCase("--set", "knightArrived")]
	[TestCase("--set", ".flag")]
	[TestCase("--advance", "3")]
	[TestCase("--advance", "0@7:00")]
	[TestCase("--advance", "3@25:00")]
	[TestCase("--seed", "x")]
	public void InvalidOptionsAreReported(params string[] args)
	{
		Assert.That(GameStartOptions.Parse(args, out var error), Is.Null);
		Assert.That(error, Is.Not.Null.And.Contains(args[0]));
	}

	[Test]
	public void TheCommandLineKeepsTheStartOptions()
	{
		var options = CommandLineOptions.Parse(["--new-game", "--fire", "x"]);
		Assert.That((options.StartOptions?.IsNewGame, options.StartOptions?.Fire.Single(), options.StartOptionsError), Is.EqualTo(((bool?) true, "x", (string?) null)));

		options = CommandLineOptions.Parse(["--fire"]);
		Assert.That((options.StartOptions, options.StartOptionsError), Is.EqualTo(((GameStartOptions?) null, "--fire must be followed by an event's id.")));
	}

	[Test]
	public void OptionsAreAppliedInOrder()
	{
		var tribute = new Step { Kind = StepKind.Set, Set = new StepSet { World = new PropertyChanges { Numbers = new Dictionary<string, int> { ["tribute"] = 7 } } } };
		var afterArrival = new GameEvent { Id = "after", Trigger = new EventTrigger { When = KnightArrived() }, Steps = [tribute], Subject = EventSubject.World };
		var fired = new GameEvent { Id = "fired", Trigger = new EventTrigger { On = new EventHappening { UsedUi = UiParts.Map } }, Steps = [], Subject = EventSubject.World };
		var passed = new GameEvent { Id = "passed", Trigger = new EventTrigger { On = new EventHappening { UsedUi = UiParts.Map } }, Steps = [], Kind = EventKind.Tutorial, OnSkip = [new Step { Kind = StepKind.Reveal, Ui = [UiParts.Map] }] };
		var world = CreateWorld(afterArrival, fired, passed);
		var options = new GameStartOptions
		{
			Pass = ["passed"], Set = [new StartSet("world", "knightArrived", null), new StartSet("player", "takenToKeep", "true")], Advance = new StartTime("2", 9 * 60), Fire = ["fired"],
		};

		Assert.That(options.Apply(world), Is.Empty);
		Assert.That((world.IsRevealed(UiParts.Map), world.State.IsTutorialSkipped), Is.EqualTo((true, false)));
		Assert.That((world.State.Properties.GetNumber("tribute"), ((IConditionSubject) world.Player).GetFlag("takenToKeep")), Is.EqualTo(((int?) 7, true)));
		Assert.That(world.Time, Is.EqualTo(world.GameData.Calendar.AddMinutes(world.State.StartTime, (24 + 9) * 60)));
		Assert.That((world.IsHeadless, world.AnswersHints), Is.EqualTo((false, false)));
		Assert.That(world.State.Events["fired"].HasFinished, Is.True);
	}

	[Test]
	public void AdvancingToADayOfTheWeekGoesToTheFirstOne()
	{
		var world = CreateWorld();
		var calendar = world.GameData.Calendar;
		var thirdDay = calendar.GetDayOfWeek(calendar.AddMinutes(world.State.StartTime, 2 * 24 * 60)).Id;

		Assert.That(new GameStartOptions { Advance = new StartTime(thirdDay, 12 * 60) }.Apply(world), Is.Empty);
		Assert.That(world.Time, Is.EqualTo(calendar.AddMinutes(world.State.StartTime, (48 + 12) * 60)));
	}

	[Test]
	public void ProblemsApplyingOptionsAreReportedAndTheRestStillApply()
	{
		var world = CreateWorld();
		var options = new GameStartOptions
		{
			Pass = ["missing"],
			Set = [new StartSet("world", "nothing", null), new StartSet("nobody", "takenToKeep", null), new StartSet("world", "tribute", "lots"), new StartSet("world", "knightArrived", "maybe"), new StartSet("world", "tribute", "4")],
			Advance = new StartTime("1", 0),
			Fire = ["missing"],
		};

		var errors = options.Apply(world);
		Assert.That(errors, Has.Count.EqualTo(7));
		Assert.That(world.State.Properties.GetNumber("tribute"), Is.EqualTo(4));
	}

	private static Condition KnightArrived() => new() { World = new WorldCheck { Flags = new Dictionary<string, bool> { ["knightArrived"] = true } } };

	private static GameWorld CreateWorld(params GameEvent[] events)
	{
		var gameData = CreateGameData(withSchedules: true);
		gameData.Schedules.Events = events;
		var random = new Random(0);
		return GameWorld.CreateFromTown(gameData, TownGenerator.Generate(gameData, CreatePlayerTraits(gameData), random), random);
	}
}
