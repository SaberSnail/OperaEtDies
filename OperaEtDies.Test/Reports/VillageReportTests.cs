using System.IO;
using OperaEtDies.Data;
using OperaEtDies.GameState;
using OperaEtDies.Reports;

namespace OperaEtDies.Test.Reports;

[TestFixture]
public sealed class VillageReportTests
{
	[Test]
	public void SimulatedVillagesSaveAndLoadForTheReport()
	{
		var gameData = GameData.Load(JsonDataLoader.DefaultDataDirectory).Value!;

		var report = WriteReport(gameData, isThroughSave: false, simulateDays: 1, count: 5);

		Assert.That(report.Split('\n').Count(x => x.StartsWith("activity\t", StringComparison.Ordinal)), Is.GreaterThan(100));
		Assert.That(WriteReport(gameData, isThroughSave: true, simulateDays: 1, count: 5), Is.EqualTo(report));
	}

	[Test]
	public void TestDataSavesAndLoadsForTheReport()
	{
		var gameData = TestData.CreateGameData(withFeatures: true);

		Assert.That(WriteReport(gameData, isThroughSave: true), Is.EqualTo(WriteReport(gameData, isThroughSave: false)));
	}

	[Test]
	public void TheTutorialCanBePlayedWithStartOptionsAndEventsAreWatched()
	{
		var gameData = TestData.CreateGameData(withSchedules: true);
		var hint = new Step { Kind = StepKind.Hint, Text = new LongText { Text = "Open the map.", Ai = true }, Ui = [UiParts.Map] };
		var gate = new Step { Kind = StepKind.Gate, On = new EventHappening { UsedUi = UiParts.Map } };
		var arrive = new Step { Kind = StepKind.Set, Set = new StepSet { World = new PropertyChanges { Flags = new Dictionary<string, bool> { ["knightArrived"] = true } } } };
		var wake = new EventTrigger { When = new Condition { Self = new CharacterCheck { Flags = new Dictionary<string, bool> { [Condition.AsleepFlag] = false } } } };
		gameData.Schedules.Events =
		[
			new GameEvent { Id = "map", Trigger = wake, Steps = [hint, gate, arrive], Kind = EventKind.Tutorial },
			new GameEvent { Id = "tribute", Trigger = new EventTrigger { On = new EventHappening { UsedUi = UiParts.Status } }, Steps = [], Subject = EventSubject.World },
		];
		var options = new GameStartOptions { Set = [new StartSet("world", "tribute", "2")], Advance = new StartTime("2", 12 * 60), Fire = ["tribute"] };

		var report = WriteReport(gameData, isThroughSave: false, simulateDays: 1, count: 3, options, isTutorialPlayed: true);
		var records = report.Split('\n').Select(x => x.TrimEnd('\r').Split('\t')).ToList();
		int CountSteps(string kind, string id) => records.Count(x => x[0] == "eventStep" && x[3] == kind && x[4] == id);
		Assert.That((CountSteps("fired", "map"), CountSteps("ended", "map"), CountSteps("fired", "tribute")), Is.EqualTo((3, 3, 3)));
		Assert.That(records.Count(x => x[0] == "property" && x[4] == "knightArrived"), Is.EqualTo(3));
		Assert.That(records.Count(x => x[0] == "property" && x[4] == "tribute" && x[5] == "2"), Is.EqualTo(3));
		Assert.That(records.Any(x => x[0] == "log"), Is.False);
		Assert.That(WriteReport(gameData, isThroughSave: true, simulateDays: 1, count: 3, options, isTutorialPlayed: true), Is.EqualTo(report));
	}

	private static string WriteReport(GameData gameData, bool isThroughSave, int simulateDays = 0, int count = 20, GameStartOptions? startOptions = null, bool isTutorialPlayed = false)
	{
		using var output = new StringWriter();
		VillageReport.Write(gameData, count, firstSeed: 0, isThroughSave, output, simulateDays, startOptions, isTutorialPlayed);
		return output.ToString();
	}
}
