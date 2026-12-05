using OperaEtDies.Characters;
using OperaEtDies.Data;
using OperaEtDies.Town;

namespace OperaEtDies.Test.Town;

[TestFixture]
public sealed class TownGeneratorTests
{
	[Test]
	public void PlayerHeadsTheirHousehold()
	{
		var gameData = TestData.CreateGameData();
		var player = TestData.CreatePlayerTraits(gameData);

		for (var seed = 0; seed < 50; seed++)
		{
			var town = TownGenerator.Generate(gameData, player, new Random(seed));
			var household = town.PlayerHousehold;

			// The player keeps their chosen traits, and the game sets their roles.
			Assert.That(town.Player.Traits.Values.Where(x => !IsGameSet(x.Key)), Is.EquivalentTo(player.Values.Where(x => !IsGameSet(x.Key))));
			Assert.That(town.Player.Traits.GetValueId("householdRole"), Is.EqualTo("head"));
			Assert.That(town.Player.Traits.GetValueId("headRelation"), Is.EqualTo("self"));
			Assert.That(town.Player.Traits.GetString("headName"), Is.EqualTo(player.GetFullName(gameData.CharacterTemplates)));
			Assert.That(town.Player.Traits.GetValueId("married"), Is.EqualTo("married"));
			Assert.That(town.Player.IsPlayer, Is.True);
			Assert.That(town.Player.Role, Is.EqualTo(FamilyRole.Head));
			Assert.That(household.LastName, Is.EqualTo("Smith"));
			Assert.That(town.Player.IsBusinessOwner, Is.True);
			Assert.That(town.Player.Business!.Profession.Id, Is.EqualTo("smith"));

			// The player always has a spouse of the other gender and at least one child.
			Assert.That(household.Members.Where(x => x.Role == FamilyRole.Spouse).Select(IsFemale), Is.EqualTo(new[] { !IsFemale(town.Player) }));
			Assert.That(household.Members.Count(x => x.Role == FamilyRole.Child), Is.GreaterThanOrEqualTo(1));
			Assert.That(town.Households.SelectMany(x => x.Members).Count(x => x.IsPlayer), Is.EqualTo(1));
		}
	}

	[Test]
	public void AWomanPlayerHeadsHerHouseholdWithAHusband()
	{
		var gameData = TestData.CreateGameData();
		var player = TestData.CreateTraits(gameData, "female", "Alice", "Brewer", "smith", "tall", "slim", 40);

		for (var seed = 0; seed < 50; seed++)
		{
			var town = TownGenerator.Generate(gameData, player, new Random(seed));
			var household = town.PlayerHousehold;
			var husband = household.Members.Single(x => x.Role == FamilyRole.Spouse);

			// Her husband takes her name, and she is his wife.
			Assert.That(town.Player.Traits.GetValueId("married"), Is.EqualTo("married"));
			Assert.That(IsFemale(husband), Is.False);
			Assert.That(husband.Traits.GetValueId("married"), Is.EqualTo("married"));
			Assert.That(husband.Traits.GetValueId("headRelation"), Is.EqualTo("spouse"));
			Assert.That(husband.Traits.GetString("lastName"), Is.EqualTo(household.LastName));
			Assert.That(gameData.Relationships.GetPlayerRelation(new ConditionSubject(husband.Traits.GetValueId)), Is.EqualTo("husband"));

			// Her children are hers and her husband's, and are her sons or daughters.
			var children = household.Members.Where(x => x.Role == FamilyRole.Child).ToList();
			Assert.That(children, Is.Not.Empty);
			foreach (var child in children)
			{
				Assert.That(child.Traits.GetValueId("headRelation"), Is.EqualTo("mother"));
				Assert.That(GetAge(town.Player) - GetAge(child), Is.InRange(gameData.Families.ParentAge.Minimum, gameData.Families.ParentAge.MaxMother));
				Assert.That(GetAge(husband) - GetAge(child), Is.InRange(gameData.Families.ParentAge.Minimum, gameData.Families.ParentAge.MaxFather));
			}
		}
	}

	[Test]
	public void HouseholdsFollowFamilyRules()
	{
		var gameData = TestData.CreateGameData();
		var settings = gameData.Families;
		var sawWidow = false;
		var sawMarriedWomanHead = false;
		var sawElder = false;
		var sawInfirm = false;
		var sawHomemaker = false;
		var sawElderTrade = false;
		var sawHelper = false;

		for (var seed = 0; seed < 200; seed++)
		{
			var town = TownGenerator.Generate(gameData, TestData.CreatePlayerTraits(gameData), new Random(seed));
			Assert.That(town.Households.Count(x => x.Template is null) - 1, Is.InRange(gameData.Village.FamilyCount.Minimum, gameData.Village.FamilyCount.Maximum));
			Assert.That(town.Households.Where(x => x.Template is not null).Select(x => x.Template!.Id), Is.EqualTo(gameData.Households.Select(x => x.Id)));

			foreach (var household in town.Households)
			{
				var head = household.Head;
				var spouse = household.Members.SingleOrDefault(x => x.Role == FamilyRole.Spouse);
				var elders = household.Members.Where(x => x.Role == FamilyRole.HouseholdElder).ToList();
				var children = household.Members.Where(x => x.Role == FamilyRole.Child).ToList();

				Assert.That(head.Role, Is.EqualTo(FamilyRole.Head));
				if (!head.IsPlayer)
					Assert.That(GetAge(head), Is.InRange(settings.Head.Age.Minimum, settings.Head.Age.Maximum));
				Assert.That(household.Members.Skip(1).Select(x => x.Role), Is.Not.Contains(FamilyRole.Head));
				Assert.That(elders, Has.Count.LessThanOrEqualTo(1));
				Assert.That(children, Has.Count.LessThanOrEqualTo(settings.Children.Count.Maximum));

				if (IsFemale(head) && spouse is null)
				{
					sawWidow = true;
					Assert.That(household.Members.Where(x => !x.IsPlayer).All(IsFemale), Is.True, "A widow's household has no men.");
					if (!head.IsPlayer && head.Business is { } business)
						Assert.That(business.Profession.GetWealthAmount(), Is.GreaterThanOrEqualTo(settings.Head.FemaleMinWealth.GetAmount()), "A widow at the head of a household has a trade that pays enough.");
				}

				if (spouse is not null)
				{
					// The spouse is of the other gender, and takes the head's name.
					Assert.That(IsFemale(spouse), Is.Not.EqualTo(IsFemale(head)));
					var (wife, husband) = IsFemale(head) ? (head, spouse) : (spouse, head);
					Assert.That(GetAge(wife) - GetAge(husband), Is.InRange(settings.Spouse.AgeDifference.Minimum, settings.Spouse.AgeDifference.Maximum));
					Assert.That(spouse.Traits.GetString("lastName"), Is.EqualTo(household.LastName));
					sawMarriedWomanHead |= IsFemale(head) && !head.IsPlayer;
				}

				foreach (var elder in elders)
				{
					sawElder = true;
					var olderThanHead = GetAge(elder) - GetAge(head) >= settings.ParentAge.Minimum;
					var olderThanSpouse = spouse is not null && GetAge(elder) - GetAge(spouse) >= settings.ParentAge.Minimum;
					Assert.That(olderThanHead || olderThanSpouse, Is.True);
					Assert.That(GetAge(elder), Is.GreaterThanOrEqualTo(settings.GetHouseholdElderMinAge(IsFemale(elder))));

					// Household elders help in a household business, keep house, take up a trade for elders, or are infirm. Men are
					// always infirm.
					var profession = elder.Traits.GetValueId("profession");
					if (!IsFemale(elder))
						Assert.That(profession, Is.EqualTo("infirm"));
					else if (elder.IsBusinessOwner)
						Assert.That(elder.Business!.Profession.ForHouseholdElders, Is.True);
					else if (elder.Business is not null)
						Assert.That(elder.Business.Owner.Role, Is.AnyOf(FamilyRole.Head, FamilyRole.Spouse));
					else
						Assert.That(profession, Is.AnyOf("homemaker", "infirm"));
					sawInfirm |= profession == "infirm";
					sawHomemaker |= profession == "homemaker";
					sawElderTrade |= elder.IsBusinessOwner;
				}

				Assert.That(household.Fortune, Is.InRange(settings.Wealth.Fortune.Minimum, settings.Wealth.Fortune.Maximum));
				Assert.That(household.Wealth, Is.EqualTo(GetExpectedWealth(household, settings)).Within(0.0001));
				Assert.That(household.WealthLevel, Is.EqualTo(settings.GetHouseholdWealthLevel(household.Wealth)));

				// Children are listed from oldest to youngest, and are young enough to be children of both parents.
				Assert.That(children.Select(GetAge), Is.Ordered.Descending);
				Assert.That(children.Select(GetAge), Is.Unique);
				foreach (var child in children)
				{
					Assert.That(child.Traits.GetString("lastName"), Is.EqualTo(household.LastName));
					Assert.That(GetAge(head) - GetAge(child), Is.InRange(settings.ParentAge.Minimum, settings.GetMaxParentAge(IsFemale(head))));
					if (spouse is not null)
						Assert.That(GetAge(spouse) - GetAge(child), Is.InRange(settings.ParentAge.Minimum, settings.GetMaxParentAge(IsFemale(spouse))));
				}

				foreach (var person in household.Members.Where(x => !x.IsPlayer))
					Assert.That(GetAge(person), Is.InRange(16, 80));

				sawHelper |= household.Members.Any(x => x.Business is not null && !x.IsBusinessOwner);
			}
		}

		Assert.That(sawWidow, Is.True);
		Assert.That(sawMarriedWomanHead, Is.True);
		Assert.That(sawElder, Is.True);
		Assert.That(sawInfirm, Is.True);
		Assert.That(sawHomemaker, Is.True);
		Assert.That(sawElderTrade, Is.True);
		Assert.That(sawHelper, Is.True);
	}

	[Test]
	public void BusinessesFollowProfessionRules()
	{
		var gameData = TestData.CreateGameData();
		var sawSpouseHelped = false;
		var sawDaughterKeepingHouse = false;

		for (var seed = 0; seed < 100; seed++)
		{
			var town = TownGenerator.Generate(gameData, TestData.CreatePlayerTraits(gameData), new Random(seed));
			var people = town.Households.SelectMany(x => x.Members).ToList();

			// The player is a smith, and the town only allows one smithy.
			Assert.That(town.Businesses.Count(x => x.Profession.Id == "smith"), Is.EqualTo(1));

			foreach (var person in people)
			{
				// Only helpers have the helper work role, and only heads have the head household role.
				var isHelper = person.Business is not null && !person.IsBusinessOwner;
				Assert.That(person.Traits.GetValueId("workRole"), Is.EqualTo(isHelper ? "helper" : "independent"));
				Assert.That(person.Traits.GetValueId("householdRole"), Is.EqualTo(person.Role == FamilyRole.Head ? "head" : "member"));

				// Everyone knows the head's name, and how the head is related to them.
				var head = person.Household.Head;
				Assert.That(person.Traits.GetString("headName"), Is.EqualTo(head.Traits.GetFullName(gameData.CharacterTemplates)));
				var hasSpouse = person.Household.Members.Any(x => x.Role == FamilyRole.Spouse);
				var expectedRelation = person.Role switch
				{
					FamilyRole.Head => new[] { "self" },
					FamilyRole.Spouse => ["spouse"],
					FamilyRole.Child => [IsFemale(head) ? "mother" : "father"],
					_ => IsFemale(head) ? ["daughter", "daughterInLaw"] : hasSpouse ? ["son", "sonInLaw"] : ["son"],
				};
				Assert.That(person.Traits.GetValueId("headRelation"), Is.AnyOf(expectedRelation));

				// Only the spouse and a head with a spouse are married.
				var isMarried = person.Role == FamilyRole.Spouse || (person.Role == FamilyRole.Head && hasSpouse);
				Assert.That(person.Traits.GetValueId("married"), Is.EqualTo(isMarried ? "married" : "unmarried"));

				// Everyone works in a business, except household elders and daughters who keep house, and the infirm.
				var profession = person.Traits.GetValueId("profession");
				if (person.Business is null)
					Assert.That((person.Role == FamilyRole.HouseholdElder && profession is "homemaker" or "infirm") || (person.Role == FamilyRole.Child && profession == "homemaker" && IsFemale(person)), Is.True);
				else
					Assert.That(profession, Is.EqualTo(person.Business.Profession.Id));
			}

			foreach (var business in town.Businesses)
			{
				Assert.That(business.Owner.Business, Is.SameAs(business));
				if (business.Profession.Helpers is { } maxHelpers)
					Assert.That(business.Helpers, Has.Count.LessThanOrEqualTo(maxHelpers));
				foreach (var helper in business.Helpers)
				{
					// Helpers only help the head or the spouse of their own household.
					Assert.That(helper.Household, Is.SameAs(business.Owner.Household));
					Assert.That(business.Owner.Role, Is.AnyOf(FamilyRole.Head, FamilyRole.Spouse));
					Assert.That(helper.Business, Is.SameAs(business));
				}

				if (business.Profession.WorksFromHome)
					Assert.That(business.Location, Is.Null);
				else
					Assert.That(((BusinessTemplate) business.Location!.Template).Profession, Is.EqualTo(business.Profession.Id));

				// Only the head or a husband has a business with a place of its own. Anyone else who wanted one would have
				// moved out.
				if (business.Owner.Role != FamilyRole.Head && !(business.Owner.Role == FamilyRole.Spouse && !IsFemale(business.Owner)))
					Assert.That(business.Profession.WorksFromHome, Is.True);
				sawSpouseHelped |= business.Owner.Role == FamilyRole.Spouse && business.Helpers.Count != 0;
			}

			sawDaughterKeepingHouse |= people.Any(x => x.Role == FamilyRole.Child && x.Traits.GetValueId("profession") == "homemaker");
		}

		Assert.That(sawSpouseHelped, Is.True);
		Assert.That(sawDaughterKeepingHouse, Is.True);
	}

	[Test]
	public void LastNamesAreNotRepeated()
	{
		var gameData = TestData.CreateGameData();

		for (var seed = 0; seed < 50; seed++)
		{
			var town = TownGenerator.Generate(gameData, TestData.CreatePlayerTraits(gameData), new Random(seed));

			Assert.That(town.Households.Select(x => x.LastName), Is.Unique);
		}
	}

	[TestCase(false, LayoutShape.Radial)]
	[TestCase(false, LayoutShape.Linear)]
	[TestCase(false, LayoutShape.Crossroads)]
	[TestCase(false, LayoutShape.Warren)]
	[TestCase(true, null)]
	public void QuartersAreLaidOutOnTheMap(bool useShippedData, LayoutShape? shape)
	{
		// The shipped data chooses among its own layouts.
		var gameData = useShippedData ? GameData.Load(JsonDataLoader.DefaultDataDirectory).Value! : TestData.CreateGameData(shape!.Value);

		var optionalCounts = new HashSet<int>();
		for (var seed = 0; seed < 100; seed++)
		{
			var player = useShippedData ? new CharacterRandomizer(gameData, new Random(seed), CharacterKind.Player).GetTraits() : TestData.CreatePlayerTraits(gameData);
			var town = TownGenerator.Generate(gameData, player, new Random(seed));
			// Quarters beyond the village are off the map, joined to it by a single path.
			var allQuarters = town.Locations.Where(x => x.Template is QuarterTemplate).ToList();
			var beyond = allQuarters.Where(x => gameData.QuarterKinds.Get(((QuarterTemplate) x.Template).Kind).Area == MapArea.Beyond).ToList();
			foreach (var quarter in beyond)
			{
				Assert.That(quarter.Bounds, Is.Null);
				Assert.That(quarter.Exits, Has.Count.EqualTo(1));
				Assert.That(quarter.Exits[0].Direction, Is.Not.Null);
			}

			var quarters = allQuarters.Except(beyond).ToList();
			if (shape is not null)
				Assert.That(town.Shape, Is.EqualTo(shape));

			// Every kind has as many quarters as its count allows, but an optional kind (in a town with the feature that makes
			// it optional) can have none. It can only go without them if a quarter borders the feature. There are as many
			// landmarks as allowed.
			foreach (var kind in gameData.QuarterKinds.Where(x => x.Count is not null))
			{
				var isOptional = kind.OptionalWith is { } feature && town.Features.Any(x => x.Feature.Id == feature);
				var count = allQuarters.Count(x => ((QuarterTemplate) x.Template).Kind == kind.Id);
				Assert.That(count == 0 && isOptional || count >= kind.MinCount, Is.True, $"{kind.Id} has {count} quarters");
				Assert.That(count, Is.LessThanOrEqualTo(kind.MaxCount ?? int.MaxValue), kind.Id);
				if (isOptional && count == 0)
					Assert.That(quarters.Any(x => gameData.GetBorderedFeatures((QuarterTemplate) x.Template).Contains(kind.OptionalWith!)), Is.True, $"{kind.Id} is missing, but no quarter borders {kind.OptionalWith}");
				if (isOptional)
					optionalCounts.Add(count);
			}
			Assert.That(quarters.Count(x => ((QuarterTemplate) x.Template).IsLandmark), Is.InRange(gameData.LandmarkCount.Minimum, gameData.LandmarkCount.Maximum));

			// Quarters are rectangles of their size that don't overlap. Houses and businesses aren't on the map.
			Assert.That(town.Locations.Where(x => x.Template is not QuarterTemplate).Select(x => x.Bounds), Has.All.Null);
			foreach (var quarter in quarters)
			{
				var size = ((QuarterTemplate) quarter.Template).Size;
				var bounds = quarter.Bounds!.Value;
				Assert.That(new[] { bounds.Width, bounds.Height }, Is.EquivalentTo(new[] { size.Length, size.Width }));
				Assert.That(quarters.Where(x => x != quarter).Select(x => x.Bounds!.Value.Overlaps(bounds)), Has.None.True);
			}

			foreach (var quarter in quarters)
			{
				var paths = quarter.Exits.Where(x => x.Location.Template is QuarterTemplate && !beyond.Contains(x.Location)).ToList();

				// Quarters only connect to quarters they touch, by a named path that leaves by the side it points to, give
				// or take one step. Each path leads back the opposite way, and no quarter has two exits the same way.
				Assert.That(paths.Select(x => x.Direction), Is.Unique);
				foreach (var exit in paths)
				{
					var edge = quarter.Bounds!.Value.GetSharedEdge(exit.Location.Bounds!.Value, gap: exit.IsCrossing ? 1 : 0);
					Assert.That(edge, Is.Not.Null);
					Assert.That(exit.Direction, Is.AnyOf(edge!.Value.Side, edge.Value.Side.Turn(-1), edge.Value.Side.Turn(1)));
					Assert.That(exit.Path, Is.Not.Empty);
					var back = exit.Location.Exits.Single(x => x.Location == quarter);
					Assert.That(back.Direction, Is.EqualTo(exit.Direction!.Value.Opposite()));
					Assert.That(back.Path, Is.EqualTo(exit.Path));
				}

				// Houses and businesses are reached from their quarter without a direction.
				Assert.That(quarter.Exits.Where(x => x.Location.Template is not QuarterTemplate).Select(x => x.Direction), Has.All.Null);
			}
		}

		// A kind made optional by a feature is sometimes left out and sometimes not.
		if (gameData.QuarterKinds.Any(x => x.OptionalWith is not null))
			Assert.That(optionalCounts, Is.EquivalentTo(new[] { 0, 1 }));
	}

	[Test]
	public void FeaturesAreOnTheMapAndDescribed()
	{
		var gameData = TestData.CreateGameData(withFeatures: true);
		var sawCrossing = false;
		var riverbanks = 0;
		var riverbanksByRiver = 0;

		for (var seed = 0; seed < 100; seed++)
		{
			var town = TownGenerator.Generate(gameData, TestData.CreatePlayerTraits(gameData), new Random(seed));
			var quarters = town.Locations.Where(x => x.Template is QuarterTemplate).ToList();
			var river = town.Features.Single(x => x.Feature.Id == "river").Bounds;

			// No quarter sits on the river or an area.
			foreach (var feature in town.Features)
				Assert.That(quarters.Select(x => x.Bounds!.Value.Overlaps(feature.Bounds)), Has.None.True, feature.Feature.Id);

			foreach (var quarter in quarters)
			{
				var bounds = quarter.Bounds!.Value;

				// A path across the river is a bridge between quarters facing each other across it. Any other path is
				// between quarters that touch.
				foreach (var exit in quarter.Exits.Where(x => x.Direction is not null))
				{
					var other = exit.Location.Bounds!.Value;
					if (exit.IsCrossing)
					{
						Assert.That(bounds.GetSharedEdge(other), Is.Null);
						Assert.That(bounds.GetSharedEdge(other, gap: 1), Is.Not.Null);
						Assert.That(exit.Path, Is.EqualTo("bridge"));
						sawCrossing = true;
					}
					else
					{
						Assert.That(bounds.GetSharedEdge(other), Is.Not.Null);
					}
				}

				// A quarter mentions each feature it borders, in the direction of the side it borders.
				foreach (var surrounding in quarter.Surroundings)
				{
					var featureBounds = town.Features.Single(x => x.Feature == surrounding.Feature).Bounds;
					var side = surrounding.Feature.Type == MapFeatureType.River
						? (bounds.GetSharedEdge(featureBounds) ?? bounds.GetSharedEdge(new MapRect(int.MinValue / 2, river.Y, int.MaxValue, river.Height)) ?? bounds.GetSharedEdge(new MapRect(river.X, int.MinValue / 2, river.Width, int.MaxValue)))!.Value.Side
						: bounds.GetSharedEdge(featureBounds)!.Value.Side;
					Assert.That(surrounding.Direction, Is.AnyOf(side, side.Turn(-1), side.Turn(1)));
				}

				var template = (QuarterTemplate) quarter.Template;
				if (template.Id == "clearing")
					Assert.That(quarter.Surroundings.Single(x => x.Feature.Id == "woods").Text, Is.EqualTo($"The trees stand {quarter.Surroundings.Single(x => x.Feature.Id == "woods").Direction.GetTitle().ToLowerInvariant()}."));
				if (template.Kind == "riverbank")
				{
					riverbanks++;
					if (quarter.Surroundings.Any(x => x.Feature.Id == "river"))
						riverbanksByRiver++;
				}
			}
		}

		// A quarter that must border the river does, unless nothing could reach it, which is rare.
		Assert.That(sawCrossing, Is.True);
		Assert.That(riverbanksByRiver, Is.GreaterThanOrEqualTo(riverbanks * 0.9));
	}

	[Test]
	public void QuartersThatNeedAMissingFeatureAreLeftOut()
	{
		var gameData = TestData.CreateGameData();

		for (var seed = 0; seed < 50; seed++)
		{
			var town = TownGenerator.Generate(gameData, TestData.CreatePlayerTraits(gameData), new Random(seed));

			Assert.That(town.Features, Is.Empty);
			Assert.That(town.Locations.Select(x => x.Template.Id), Does.Not.Contain("bank").And.Not.Contain("clearing"));
			Assert.That(town.Locations.SelectMany(x => x.Exits).Select(x => x.IsCrossing), Has.None.True);
		}
	}

	[Test]
	public void ProfessionsNeedAPlaceTheTownCanHave()
	{
		var gameData = GameData.Load(JsonDataLoader.DefaultDataDirectory).Value!;
		var fisher = gameData.Professions.Get("profession_fisher");
		var smith = gameData.Professions.Get("profession_smith");
		var spinster = gameData.Professions.Get("profession_spinster");

		Assert.That(TownGenerator.IsProfessionAvailable(gameData, fisher, new HashSet<string>()), Is.False);
		Assert.That(TownGenerator.IsProfessionAvailable(gameData, fisher, new HashSet<string> { "river" }), Is.True);
		Assert.That(TownGenerator.IsProfessionAvailable(gameData, smith, new HashSet<string>()), Is.True);
		Assert.That(TownGenerator.IsProfessionAvailable(gameData, spinster, new HashSet<string>()), Is.True);

		// Without a river, nobody fishes, unless the player does, in which case the town gets a river.
		for (var seed = 0; seed < 200; seed++)
		{
			var player = new CharacterRandomizer(gameData, new Random(seed), CharacterKind.Player).GetTraits();
			var town = TownGenerator.Generate(gameData, player, new Random(seed));
			if (!town.Features.Any(x => x.Feature.Id == "river"))
				Assert.That(town.Businesses.Select(x => x.Profession.Id), Has.None.EqualTo("profession_fisher"));
		}
	}

	[Test]
	public void TownIsLaidOutAroundHouseholds()
	{
		var gameData = TestData.CreateGameData();

		for (var seed = 0; seed < 100; seed++)
		{
			var town = TownGenerator.Generate(gameData, TestData.CreatePlayerTraits(gameData), new Random(seed));
			var quarters = town.Locations.Where(x => x.Template is QuarterTemplate).ToList();

			Assert.That(town.Locations.Select(x => x.Id), Is.Unique);
			Assert.That(town.Households.Select(x => x.House), Is.Unique);

			foreach (var household in town.Households)
			{
				var house = (HouseTemplate) household.House!.Template;
				var quarter = household.House.Connections.Single();
				Assert.That(house.Wealth, Is.EqualTo(household.WealthLevel));
				Assert.That(((QuarterTemplate) quarter.Template).Wealth, Is.EqualTo(household.WealthLevel));
			}

			foreach (var quarter in quarters)
			{
				var template = (QuarterTemplate) quarter.Template;
				Assert.That(quarter.Connections.Count(x => x.Template is HouseTemplate), Is.LessThanOrEqualTo(template.MaxHouses));
				Assert.That(quarter.Connections.Count(x => x.Template is BusinessTemplate), Is.LessThanOrEqualTo(template.Businesses));
			}

			foreach (var location in town.Locations)
			{
				foreach (var other in location.Connections)
					Assert.That(other.Connections, Does.Contain(location));
			}

			// Every place can be reached from the player's house.
			var reached = new HashSet<TownLocation> { town.PlayerHousehold.House! };
			var pending = new Queue<TownLocation>(reached);
			while (pending.TryDequeue(out var location))
			{
				foreach (var other in location.Connections.Where(reached.Add))
					pending.Enqueue(other);
			}

			Assert.That(reached, Is.EquivalentTo(town.Locations));
		}
	}

	[Test]
	public void ShippedDataCreatesTown()
	{
		var gameData = GameData.Load(JsonDataLoader.DefaultDataDirectory).Value!;
		var settings = gameData.Families;

		for (var seed = 0; seed < 100; seed++)
		{
			var player = new CharacterRandomizer(gameData, new Random(seed), CharacterKind.Player).GetTraits();
			var town = TownGenerator.Generate(gameData, player, new Random(seed));

			Assert.That(town.Households.Count(x => x.Template is null) - 1, Is.InRange(gameData.Village.FamilyCount.Minimum, gameData.Village.FamilyCount.Maximum));
			Assert.That(town.Households.Select(x => x.House), Has.All.Not.Null);
			Assert.That(town.Businesses.Where(x => !x.Profession.WorksFromHome).Select(x => x.Location), Has.All.Not.Null);
			Assert.That(town.Households.Select(x => x.LastName), Is.Unique);
			Assert.That(town.Households.SelectMany(x => x.Members).Select(x => x.Traits.GetFullName(gameData.CharacterTemplates)), Is.Unique);
			foreach (var business in town.Businesses.Where(x => x.Profession.Helpers is not null))
				Assert.That(business.Helpers, Has.Count.LessThanOrEqualTo(business.Profession.Helpers!.Value));

			// Heads are described as heading their household, and everyone else is described with the head's name.
			foreach (var person in town.Households.SelectMany(x => x.Members))
			{
				var description = person.Traits.GetDescription(gameData.CharacterTemplates);
				Assert.That(description.Contains($" is the head of the {person.Household.LastName} household.", StringComparison.Ordinal), Is.EqualTo(person.Role == FamilyRole.Head));
				Assert.That(description.Contains($" is {person.Household.Head.Traits.GetFullName(gameData.CharacterTemplates)}.", StringComparison.Ordinal), Is.EqualTo(person.Role != FamilyRole.Head));
			}

			// Helpers are described as helping, not as running the trade themselves.
			foreach (var helper in town.Businesses.SelectMany(x => x.Helpers))
				Assert.That(helper.Traits.GetDescription(gameData.CharacterTemplates), Does.Contain(" helps ").Or.Contain(" assists "));

			// Only the head or a husband has a business with a place of its own. Everyone else who runs a business works from home.
			foreach (var business in town.Businesses.Where(x => x.Owner.Role != FamilyRole.Head && !(x.Owner.Role == FamilyRole.Spouse && x.Owner.Traits.GetValueId(gameData.Families.Roles.Properties.Gender) == gameData.Families.Roles.Male)))
				Assert.That(business.Profession.WorksFromHome, Is.True, business.Profession.Id);
		}
	}

	/// <summary>
	/// Works out a household's wealth the way Families.json describes it: business owners add their trade's wealth, each
	/// helper adds less than the one before, homemakers and the infirm add their own amounts, and the total is adjusted
	/// for the head's age and the household's fortune.
	/// </summary>
	private static double GetExpectedWealth(Household household, FamilySettings settings)
	{
		var total = household.Members.Sum(x => x.Business is { } business
			? business.Profession.GetWealthAmount() * (x.IsBusinessOwner ? 1 : settings.Wealth.Helper * Math.Pow(settings.Wealth.HelperFalloff, business.Helpers.ToList().IndexOf(x)))
			: x.Traits.GetValueId("profession") == settings.Roles.Homemaker ? settings.Wealth.Homemaker : settings.Wealth.Infirm);
		var headAge = GetAge(household.Head);
		var ageGroup = headAge < 30 ? "young" : headAge < 50 ? "adult" : headAge < 70 ? "old" : "veryOld";
		return total * settings.Wealth.HeadAge.GetValueOrDefault(ageGroup, 100) / 100 * household.Fortune / 100;
	}

	private static bool IsFemale(TownPerson person) => person.Traits.GetValueId("gender") == "female";

	private static bool IsGameSet(string propertyId) => propertyId is "workRole" or "householdRole" or "headRelation" or "headName" or "married";

	private static int GetAge(TownPerson person) => person.Traits.GetInteger("age");
}
