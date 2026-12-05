using System.IO;
using GoldenAnvil.Utility;
using OperaEtDies.Characters;
using OperaEtDies.Data;
using OperaEtDies.GameState;
using OperaEtDies.Town;

namespace OperaEtDies.Test.GameState;

/// <summary>
/// Households from the data, with the shipped data's knight and his men: generated away, with a hidden home, and
/// brought in by an event.
/// </summary>
[TestFixture]
public sealed class HouseholdTests
{
	[SetUp]
	public void SetUp()
	{
		m_directory = Path.Combine(Path.GetTempPath(), $"OperaEtDiesTest_{Guid.NewGuid():N}");
		Directory.CreateDirectory(m_directory);
		foreach (var path in Directory.GetFiles(JsonDataLoader.DefaultDataDirectory, "*.json"))
			File.Copy(path, Path.Combine(m_directory, Path.GetFileName(path)));
	}

	[TearDown]
	public void TearDown()
	{
		Directory.Delete(m_directory, recursive: true);
	}

	[Test]
	public void TheKnightsHouseholdStartsAwayWithAHiddenHome()
	{
		for (var seed = 0; seed < 10; seed++)
		{
			var world = CreateWorld(s_gameData, seed);
			var family = GetKnightsFamily(world);
			Assert.That(family.Members.Select(x => x.Traits.GetValueId("profession")), Is.EqualTo(new[] { "profession_knight", "profession_sergeant", "profession_manAtArms_guard", "profession_manAtArms_watch", "profession_manAtArms_patrol", "profession_manAtArms_patrol" }));
			Assert.That(family.Members.Select(x => x.Role), Is.EqualTo(new[] { FamilyRole.Head, FamilyRole.Member, FamilyRole.Member, FamilyRole.Member, FamilyRole.Member, FamilyRole.Member }));
			Assert.That(family.Members, Has.All.Property(nameof(Person.IsAway)).True);
			Assert.That(family.Members.Select(x => x.Business), Has.All.Null);
			Assert.That(family.Members[0].FullName, Does.StartWith("Sir "));
			Assert.That(family.Members.Select(x => ((IConditionSubject) x).GetFlag("noChores")), Is.EqualTo(new[] { true, false, false, false, false, false }));
			Assert.That(family.Members.Skip(1).Select(x => x.Traits.GetValueId("headRelation")), Has.All.EqualTo("headRelation_lord"));

			// Their home is hidden in the knight's quarter, so no way leads there.
			var home = family.Home;
			Assert.That(home.IsHidden, Is.True);
			Assert.That(home.Quarter!.QuarterKind, Is.EqualTo("knightsQuarter"));
			Assert.That(home.Quarter.Connections, Does.Not.Contain(home));
			Assert.That(world.Locations.Where(x => x.Connections.Contains(home)), Is.Empty);

			// They're strangers to everyone else, and no one else has their professions.
			var strangers = world.People.Except(family.Members).ToList();
			Assert.That(family.Members.SelectMany(x => strangers.Select(other => x.Relationships[other].Score)), Has.All.LessThanOrEqualTo(60));
			Assert.That(strangers.Select(x => x.Traits.GetValueId("profession")), Has.None.StartWith("profession_manAtArms").And.None.EqualTo("profession_knight").And.None.EqualTo("profession_sergeant"));

			// The road beyond the village is off the map, joined to its edge.
			var road = world.Locations.Single(x => x.IsBeyond);
			Assert.That(road.Bounds, Is.Null);
			Assert.That(road.Connections, Has.Count.EqualTo(1));
			Assert.That(family.Members.Select(x => x.Location), Has.All.EqualTo(road));
		}
	}

	[Test]
	public void PeopleAwayDontActAndTheirNeedsDontChange()
	{
		var world = CreateWorld(s_gameData, 3);
		var knight = GetKnightsFamily(world).Head;
		var needs = world.GameData.Schedules.Needs.Where(x => x.Kind == NeedKind.Level).ToList();
		var levels = needs.Select(knight.GetLevel).ToList();

		world.AdvanceTime(world.GameData.Calendar.CreateTimeOffset(0, 10, 0));

		Assert.That(knight.IsAway, Is.True);
		Assert.That(knight.Current, Is.Null);
		Assert.That(knight.TaskEnd, Is.Null);
		Assert.That(needs.Select(knight.GetLevel), Is.EqualTo(levels));
		Assert.That(((IConditionSubject) knight).GetFlag(Condition.AwayFlag), Is.True);
	}

	[Test]
	public void TheirMenAreGivenTheCrownsLivery()
	{
		var world = CreateWorld(s_gameData, 1);
		var family = GetKnightsFamily(world);
		var livery = family.Members.Skip(1).SelectMany(x => x.Outfits).SelectMany(x => x.Pieces).Where(x => x.Clothing.Id == "liveryTabard").ToList();
		Assert.That(livery, Has.Count.EqualTo(5));
		Assert.That(livery.Select(x => (x.Colors["main"].Id, x.Colors["trim"].Id)), Has.All.EqualTo(("crownCrimson", "crownBlack")));

		// No one else is given the crown's colors.
		var others = world.People.Except(family.Members).SelectMany(x => x.Outfits).SelectMany(x => x.Pieces).SelectMany(x => x.Colors.Values).Select(x => x.Id);
		Assert.That(others, Has.None.EqualTo("crownCrimson").And.None.EqualTo("crownBlack"));

		// They're away in their work clothes.
		Assert.That(family.Members.Skip(1).SelectMany(x => x.Clothing.Pieces).Select(x => x.Clothing.Id), Has.Some.EqualTo("mailHauberk"));
	}

	[Test]
	public void AnEventBringsThemInAndRevealsTheirHome()
	{
		File.WriteAllText(Path.Combine(m_directory, "Arrival.json"), ArrivalJson);
		var gameData = GameData.Load(m_directory).Value!;
		var world = CreateWorld(gameData, 2);
		var family = GetKnightsFamily(world);
		var knight = family.Head;

		world.AdvanceTime(world.GameData.Calendar.CreateTimeOffset(0, 12, 0) - (world.Time - world.GameData.Calendar.GetStartOfDay(world.Time)));

		Assert.That(family.Home.IsHidden, Is.False);
		Assert.That(family.Home.Quarter!.Connections, Does.Contain(family.Home));
		Assert.That(knight.IsAway, Is.False);
		Assert.That(family.Members.Skip(1), Has.All.Property(nameof(Person.IsAway)).True);

		// The revealed home is saved.
		var json = SaveFile.Create(world, new SaveSettings("Title", "hash", "", [], ""), DateTimeOffset.UnixEpoch).Serialize();
		var loaded = SaveFile.Deserialize(json).Load(world.GameData, "Title", new Random(0));
		var loadedHome = loaded.Families.Single(x => x.Head.Traits.GetValueId("profession") == "profession_knight").Home;
		Assert.That(loadedHome.IsHidden, Is.False);
		Assert.That(loadedHome.Quarter!.Connections, Does.Contain(loadedHome));
		Assert.That(SaveFile.Create(loaded, new SaveSettings("Title", "hash", "", [], ""), DateTimeOffset.UnixEpoch).Serialize(), Is.EqualTo(json));
	}

	[Test]
	public void TheGuardBarsTheDoorToEveryoneButTheKnightsMen()
	{
		var world = CreateWorld(s_gameData, 4);
		var family = GetKnightsFamily(world);
		var home = family.Home;
		var guard = family.Members.Single(x => x.Traits.GetValueId("profession") == "profession_manAtArms_guard");
		Assert.That(world.CanEnter(world.Player, home, world.Time), Is.True);
		Assert.That(world.GetPlayerEntryRefusal(home), Is.Null);

		world.MovePerson(guard, home.Quarter!, world.Time);
		guard.IsAtWork = true;

		Assert.That(world.CanEnter(world.Player, home, world.Time), Is.False);
		Assert.That(world.GetPlayerEntryRefusal(home), Is.Not.Empty);
		Assert.That(family.Members.Select(x => world.CanEnter(x, home, world.Time)), Has.All.True);

		// Off duty, the guard lets anyone by.
		guard.IsAtWork = false;
		Assert.That(world.CanEnter(world.Player, home, world.Time), Is.True);
	}

	[Test]
	public void HiddenHousesMustBeAHouseholdsHome()
	{
		var path = Path.Combine(m_directory, "Households.json");
		File.WriteAllText(path, File.ReadAllText(path).Replace("\"home\": \"knightsHouse\"", "\"home\": \"wattleCottage\"", StringComparison.Ordinal));

		var result = GameData.Load(m_directory);

		Assert.That(result.Errors.Select(x => x.Message), Does.Contain(OurResources.HouseholdHouseHiddenUnused.FormatCurrentCulture("knightsHouse")));
	}

	[Test]
	public void OnlyHouseholdsHomesCanBeHiddenOrRevealed()
	{
		var path = Path.Combine(m_directory, "Story.json");
		File.WriteAllText(path, File.ReadAllText(path).Replace("{ \"step\": \"hide\", \"places\": [ \"peddlersCamp\" ] }", "{ \"step\": \"hide\", \"places\": [ \"wattleCottage\" ] }", StringComparison.Ordinal));

		var result = GameData.Load(m_directory);

		Assert.That(result.Errors.Select(x => x.Message), Does.Contain(OurResources.StepHidePlaceNotHome.FormatCurrentCulture("events[event_peddlerLeaves].steps[2].places", "wattleCottage")));
		Assert.That(result.Errors.Select(x => x.Message), Does.Contain(OurResources.StepRevealPlaceNotHidden.FormatCurrentCulture("events[event_peddlerReturns].steps[1].places", "peddlersCamp")));
	}

	[Test]
	public void MembersAfterTheHeadMustSayHowTheyreRelatedToTheHead()

	{
		var path = Path.Combine(m_directory, "Households.json");
		File.WriteAllText(path, File.ReadAllText(path).Replace(", \"headRelation\": \"headRelation_lord\" }", " }", StringComparison.Ordinal));

		var result = GameData.Load(m_directory);

		Assert.That(result.Errors.Select(x => x.Message), Does.Contain(OurResources.HouseholdHeadRelationMissing.FormatCurrentCulture("households[household_knight].members[sergeant].values", "headRelation")));
	}

	private static GameWorld CreateWorld(GameData gameData, int seed)
	{
		var random = new Random(seed);
		var world = GameWorld.CreateNewGame(gameData, CharacterRandomizer.CreateRandomPlayer(gameData, random), random);
		world.IsHeadless = true;
		return world;
	}

	private static Family GetKnightsFamily(GameWorld world) => world.Families.Single(x => x.Head.Traits.GetValueId("profession") == "profession_knight");

	private const string ArrivalJson = """
		{
			"events": [
				{
					"id": "test_arrival",
					"for": "world",
					"trigger": { "when": { "world": { "time": { "start": "8:00", "end": "9:00" } } } },
					"people": { "knight": { "who": { "other": { "values": { "profession": [ "profession_knight" ] } } } } },
					"steps": [
						{ "step": "reveal", "places": [ "knightsHouse" ] },
						{ "step": "direct", "role": "knight", "waits": true, "steps": [ { "step": "goTo", "place": "home" } ] }
					]
				}
			]
		}
		""";

	private static readonly GameData s_gameData = GameData.Load(JsonDataLoader.DefaultDataDirectory).Value!;

	private string m_directory = "";
}
