using OperaEtDies.Characters;
using OperaEtDies.Data;
using OperaEtDies.GameState;

namespace OperaEtDies.Test.GameState;

/// <summary>
/// The cast, with the shipped data's parts: the player's spouse and child, a best friend nearby, and the peddler, who
/// comes and goes through recurring events.
/// </summary>
[TestFixture]
public sealed class CastTests
{
	[Test]
	public void EveryNewWorldFillsTheCast()
	{
		for (var seed = 0; seed < 10; seed++)
		{
			var world = CreateWorld(seed);
			var player = world.Player;
			var cast = new[] { "spouse", "child", "bestFriend", "visitor", "reeve" }.ToDictionary(x => x, world.GetCast);

			// The spouse and child are from the player's household: the spouse, and the eldest child.
			var children = player.Family.Members.Where(x => x.Traits.GetValueId("headRelation") is "headRelation_father" or "headRelation_mother").ToList();
			Assert.That(cast["spouse"], Is.SameAs(player.Family.Members.FirstOrDefault(x => x.Traits.GetValueId("headRelation") == "headRelation_spouse")));
			Assert.That(cast["child"]?.Traits.GetInteger("age"), Is.EqualTo(children.Count == 0 ? null : children.Max(x => x.Traits.GetInteger("age"))));

			// The best friend is someone of the player's gender from another household of the village, a close friend.
			var friend = cast["bestFriend"]!;
			Assert.That(friend.Family, Is.Not.SameAs(player.Family));
			Assert.That(friend.Family.Template, Is.Null);
			Assert.That(friend.Traits.GetValueId("gender"), Is.EqualTo(player.Traits.GetValueId("gender")));
			Assert.That(player.GetRelationship(friend).Score, Is.InRange(85, 95));

			// The visitor is the peddler, camped by the village, and friendly with the player.
			var visitor = cast["visitor"]!;
			Assert.That(visitor.Family.Template?.Id, Is.EqualTo("household_peddler"));
			Assert.That((visitor.IsAway, visitor.Home.IsHidden), Is.EqualTo((false, false)));
			Assert.That(player.GetRelationship(visitor).Score, Is.InRange(70, 85));

			// The reeve is the oldest head of a household in the village, other than the other parts.
			var reeve = cast["reeve"]!;
			var heads = world.People
				.Where(x => x.Family != player.Family && x.Family.Template is null && x.Traits.GetValueId("householdRole") == "householdRole_head")
				.Where(x => x.Cast.All(part => part == "reeve"))
				.ToList();
			Assert.That(reeve.Traits.GetValueId("householdRole"), Is.EqualTo("householdRole_head"));
			Assert.That(reeve.Family.Template, Is.Null);
			Assert.That(reeve.Traits.GetInteger("age"), Is.EqualTo(heads.Max(x => x.Traits.GetInteger("age"))));

			// No one fills two parts, and each part has one person in it.
			foreach (var (id, person) in cast.Where(x => x.Value is not null))
				Assert.That(person!.Cast, Is.EqualTo(new[] { id }));
			Assert.That(world.People.Sum(x => x.Cast.Count), Is.EqualTo(cast.Values.Count(x => x is not null)));
		}
	}

	[Test]
	public void ConditionsCheckTheCast()
	{
		var world = CreateWorld(0);
		var friend = world.GetCast("bestFriend")!;
		var isFriend = new Condition { Other = new CharacterCheck { Cast = new Dictionary<string, bool> { ["bestFriend"] = true } } };
		var isNotVisitor = new Condition { Other = new CharacterCheck { Cast = new Dictionary<string, bool> { ["visitor"] = false } } };

		Assert.That(world.People.Where(x => Condition.IsMet(isFriend, new ConditionContext { Self = world.Player, Other = x })), Is.EqualTo(new[] { friend }));
		Assert.That(world.People.Count(x => !Condition.IsMet(isNotVisitor, new ConditionContext { Self = world.Player, Other = x })), Is.EqualTo(1));
	}

	[Test]
	public void TheCastAndHouseholdTemplatesAreSaved()
	{
		var world = CreateWorld(0);
		var loaded = SaveAndLoad(world);

		Assert.That(loaded.People.Select(x => (x.Id, string.Join(",", x.Cast))), Is.EqualTo(world.People.Select(x => (x.Id, string.Join(",", x.Cast)))));
		Assert.That(loaded.Families.Select(x => (x.Id, x.Template)), Is.EqualTo(world.Families.Select(x => (x.Id, x.Template))));
	}

	[Test]
	public void ThePeddlerLeavesBeforeCrowndayAndComesBack()
	{
		var world = CreateWorld(0);
		var calendar = world.GameData.Calendar;
		var peddler = world.GetCast("visitor")!;
		var camp = peddler.Home;

		// Moonday evening, they go off down the road, and their camp is hidden.
		AdvanceTo(world, "day_sixday", 20);
		Assert.That((((IConditionSubject) world.State.Properties).GetFlag("peddlerAway"), peddler.IsAway, camp.IsHidden), Is.EqualTo((true, true, true)));

		// Crownday, they're still away, and Foreday morning, they're back at their camp.
		AdvanceTo(world, "day_sevenday", 12);
		Assert.That(peddler.IsAway, Is.True);
		AdvanceTo(world, "day_twoday", 10);
		Assert.That((((IConditionSubject) world.State.Properties).GetFlag("peddlerAway"), peddler.IsAway, camp.IsHidden), Is.EqualTo((false, false, false)));
		Assert.That(world.Locations.Where(x => x.Connections.Contains(camp)), Is.Not.Empty);

		void AdvanceTo(GameWorld world, string day, int hour)
		{
			for (var count = 0; count < 8 * 24 && !(calendar.GetDayOfWeek(world.Time).Id == day && calendar.GetParts(world.Time).Hour == hour); count++)
				world.AdvanceTime(calendar.CreateTimeOffset(0, 1, 0));
		}
	}

	private static GameWorld CreateWorld(int seed)
	{
		var random = new Random(seed);
		var world = GameWorld.CreateNewGame(s_gameData, CharacterRandomizer.CreateRandomPlayer(s_gameData, random), random);
		world.IsHeadless = true;
		return world;
	}

	private static GameWorld SaveAndLoad(GameWorld world)
	{
		var settings = new SaveSettings("Title", "", "", [], "");
		var json = SaveFile.Create(world, settings, DateTimeOffset.UnixEpoch).Serialize();
		var loaded = SaveFile.Deserialize(json).Load(world.GameData, settings.GameTitle, new Random(0));
		Assert.That(SaveFile.Create(loaded, settings, DateTimeOffset.UnixEpoch).Serialize(), Is.EqualTo(json));
		return loaded;
	}

	private static readonly GameData s_gameData = GameData.Load(JsonDataLoader.DefaultDataDirectory).Value!;
}
