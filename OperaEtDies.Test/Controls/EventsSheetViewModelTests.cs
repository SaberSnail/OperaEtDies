using GoldenAnvil.Utility;
using OperaEtDies.Controls.Developer;
using OperaEtDies.Data;
using OperaEtDies.GameState;
using OperaEtDies.Town;
using static OperaEtDies.Test.TestData;

namespace OperaEtDies.Test.Controls;

internal sealed class EventsSheetViewModelTests
{
	[Test]
	public void TheSheetShowsEventsAndChangesThemThroughTheWorld()
	{
		var tribute = new Step { Kind = StepKind.Set, Set = new StepSet { World = new PropertyChanges { Numbers = new Dictionary<string, int> { ["tribute"] = 3 } } } };
		var gate = new Step { Kind = StepKind.Gate, On = new EventHappening { UsedUi = UiParts.Map } };
		var world = CreateWorld(new GameEvent { Id = "wait", Trigger = new EventTrigger { On = new EventHappening { UsedUi = UiParts.Start } }, Steps = [gate, tribute], Subject = EventSubject.World });
		var sheet = new EventsSheetViewModel(world);

		var item = sheet.Events.Single();
		Assert.That(item.Title, Is.EqualTo(OurResources.DeveloperEventSummary.FormatCurrentCulture("wait", "story", "world", "once")));
		Assert.That((sheet.HasNoRuns, sheet.CanSkipTutorial), Is.EqualTo((true, false)));

		item.Fire();
		var run = sheet.Runs.Single();
		Assert.That((run.IsAtGate, run.Title), Is.EqualTo((true, OurResources.DeveloperRunSummary.FormatCurrentCulture("wait", OurResources.DeveloperEventWorld, 0, "gate"))));
		Assert.That(item.DiagnosisText, Does.StartWith(OurResources.DeveloperEventRunning));

		run.PassGate();
		Assert.That((sheet.HasNoRuns, world.State.Properties.GetNumber("tribute")), Is.EqualTo((true, 3)));
	}

	[Test]
	public void PropertiesAreChangedThroughTheWorld()
	{
		var world = CreateWorld();
		var sheet = new EventsSheetViewModel(world);
		var arrived = sheet.WorldProperties.Single(x => x.Title.EndsWith("(knightArrived)", StringComparison.Ordinal));
		var tribute = sheet.WorldProperties.Single(x => x.Title.EndsWith("(tribute)", StringComparison.Ordinal));

		Assert.That((arrived.IsFlag, tribute.IsText), Is.EqualTo((true, true)));
		arrived.IsSet = true;
		tribute.Text = "12";
		tribute.Text = "lots";
		Assert.That((world.State.Properties.GetFlag("knightArrived"), world.State.Properties.GetNumber("tribute"), tribute.Text), Is.EqualTo((true, (int?) 12, "12")));
	}

	private static GameWorld CreateWorld(params GameEvent[] events)
	{
		var gameData = CreateGameData(withSchedules: true);
		gameData.Schedules.Events = events;
		var random = new Random(0);
		return GameWorld.CreateFromTown(gameData, TownGenerator.Generate(gameData, CreatePlayerTraits(gameData), random), random);
	}
}
