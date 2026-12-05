using GoldenAnvil.Utility;
using OperaEtDies.Data;
using OperaEtDies.GameState;
using OperaEtDies.Test.GameState;

namespace OperaEtDies.Test.Data;

[TestFixture]
public sealed class ConditionTests
{
	[Test]
	public void EveryPartMustBeMet()
	{
		var condition = new Condition
		{
			Self = new CharacterCheck
			{
				Values = new Dictionary<string, IReadOnlyList<string>> { ["hair"] = ["red", "brown"] },
				NotValues = new Dictionary<string, IReadOnlyList<string>> { ["eyes"] = ["blue"] },
				Flags = new Dictionary<string, bool> { ["taken"] = true, ["fined"] = false },
				Numbers = new Dictionary<string, NumberRange> { ["age"] = new() { Minimum = 16, Maximum = 60 } },
			},
		};
		bool IsMet(string? hair, string? eyes, bool taken, bool fined, int? age) => Condition.IsMet(condition, new ConditionContext
		{
			Self = new ConditionSubject(id => id switch { "hair" => hair, "eyes" => eyes, _ => null }, id => id switch
			{
				"taken" => taken ? true : null,
				"fined" => fined ? true : null,
				"age" => age,
				_ => null,
			}),
		});

		Assert.That(IsMet("red", "green", true, false, 30), Is.True);
		Assert.That(IsMet("blond", "green", true, false, 30), Is.False);
		Assert.That(IsMet("red", "blue", true, false, 30), Is.False);
		Assert.That(IsMet("red", null, true, false, 30), Is.False, "a value with nothing in it doesn't meet notValues");
		Assert.That(IsMet("red", "green", false, false, 30), Is.False);
		Assert.That(IsMet("red", "green", true, true, 30), Is.False);
		Assert.That(IsMet("red", "green", true, false, 61), Is.False);
		Assert.That(IsMet("red", "green", true, false, null), Is.False);
	}

	[Test]
	public void AnyAndNotCombineConditions()
	{
		static Condition Flag(string id) => new() { Self = new CharacterCheck { Flags = new Dictionary<string, bool> { [id] = true } } };
		var condition = new Condition { Any = [Flag("married"), Flag("old")], Not = Flag("barmaid") };
		bool IsMet(params string[] flags) => Condition.IsMet(condition, new ConditionContext { Self = new ConditionSubject(_ => null, id => flags.Contains(id) ? true : null) });

		Assert.That((IsMet("married"), IsMet("old"), IsMet("married", "old")), Is.EqualTo((true, true, true)));
		Assert.That((IsMet(), IsMet("married", "barmaid")), Is.EqualTo((false, false)));
	}

	[Test]
	public void PartsOnMissingSubjectsArentMet()
	{
		var onOther = new Condition { Other = new CharacterCheck { Flags = new Dictionary<string, bool> { ["taken"] = false } } };
		var onSteps = new Condition { Steps = new StepsCheck { HasJob = false } };

		Assert.That(Condition.IsMet(onOther, new ConditionContext()), Is.False);
		Assert.That(Condition.IsMet(onSteps, new ConditionContext()), Is.False);
		Assert.That(Condition.IsMet(new Condition { Not = onOther }, new ConditionContext()), Is.True);
		Assert.That(Condition.IsMet(null, new ConditionContext()), Is.True);
	}

	[Test]
	public void CharactersAreSeenWithTheirNumbersAndFlags()
	{
		var gameData = TestData.CreateGameData();
		var condition = new Condition
		{
			Self = new CharacterCheck
			{
				Numbers = new Dictionary<string, NumberRange> { ["age"] = new() { Minimum = 18 } },
				Flags = new Dictionary<string, bool> { ["takenToKeep"] = true },
			},
		};
		bool IsMet(int age, bool isTaken) => Condition.IsMet(condition, new PropertySubject(gameData.CharacterProperties,
			isTaken ? new Dictionary<string, object> { ["age"] = age, ["takenToKeep"] = true } : new Dictionary<string, object> { ["age"] = age }));

		Assert.That((IsMet(30, true), IsMet(12, true), IsMet(30, false)), Is.EqualTo((true, false, false)));

		// Generation sees them too: a value whose condition checks a number is only chosen for characters it fits.
		var age = gameData.CharacterProperties.Get("age");
		var randomizer = new OperaEtDies.Characters.CharacterRandomizer(gameData, new Random(0), CharacterKind.Npc);
		randomizer[age.Id].Lock(12);
		Assert.That(Condition.IsMet(new Condition { Self = new CharacterCheck { Numbers = new Dictionary<string, NumberRange> { ["age"] = new() { Maximum = 12 } } } }, randomizer), Is.True);
	}

	[Test]
	public void TheWorldHasTheCalendarsValues()
	{
		var (_, world) = GameWorldTests.CreateWorld();
		var calendar = world.GameData.Calendar;
		var start = world.State.StartTime;
		var time = calendar.AddMinutes(start, ((calendar.DaysInWeek + 2) * 24 * 60) + (14 * 60));
		var subject = world.GetConditionSubject(time);

		Assert.That(subject.GetMinuteOfDay(), Is.EqualTo(14 * 60));
		Assert.That(subject.GetNumber(Condition.GameDayNumber), Is.EqualTo(calendar.DaysInWeek + 3));
		Assert.That(subject.GetNumber(Condition.GameWeekNumber), Is.EqualTo(2));
		Assert.That(subject.GetValueId(Condition.DayValue), Is.EqualTo(calendar.GetDayOfWeek(time).Id));
		Assert.That(subject.GetValueId(Condition.SeasonValue), Is.EqualTo(calendar.GetSeason(time).Id));
		Assert.That(subject.GetValueId(Condition.DayPartValue), Is.EqualTo(calendar.GetDayPart(time).Id));
		Assert.That(world.GetConditionSubject(start).GetNumber(Condition.GameDayNumber), Is.EqualTo(1));
	}

	[Test]
	public void TheWorldAndLocationsHaveTheirProperties()
	{
		var (_, world) = GameWorldTests.CreateWorld();
		var condition = new Condition
		{
			World = new WorldCheck { Flags = new Dictionary<string, bool> { ["knightArrived"] = true }, Numbers = new Dictionary<string, NumberRange> { ["tribute"] = new() { Maximum = 0 } } },
			Location = new LocationCheck { Values = new Dictionary<string, IReadOnlyList<string>> { ["mood"] = ["tense"] } },
		};
		var location = world.Locations[0];
		bool IsMet() => Condition.IsMet(condition, new ConditionContext { World = world.GetConditionSubject(world.Time), Location = location.Properties });

		Assert.That(IsMet(), Is.False);
		world.State.Properties.Set("knightArrived", true);
		location.Properties.Set("mood", world.GameData.LocationProperties.Get("mood").Values![1]);
		Assert.That(IsMet(), Is.True);
		world.State.Properties.Set("tribute", 1);
		Assert.That(IsMet(), Is.False);
	}

	[Test]
	public void DescriptionsShowTheTextWhoseConditionsAreMet()
	{
		var (_, world) = GameWorldTests.CreateWorld();
		var arrived = new Condition { World = new WorldCheck { Flags = new Dictionary<string, bool> { ["knightArrived"] = true } } };
		var notArrived = new Condition { Not = arrived };
		var template = new HouseTemplate
		{
			Id = "house",
			Wealth = WealthLevel.Low,
			Description = new LocationDescription
			{
				Short = TestData.Text("A house."),
				Medium = [TestData.DescriptionText("A small house."), TestData.DescriptionText("The door is barred.", arrived)],
				Long = [TestData.DescriptionText("It's old."), TestData.DescriptionText("It's quiet.", notArrived), TestData.DescriptionText("It's watched.", arrived)],
			},
		};
		var context = world.GetDescriptionContext(world.Locations[0]);

		Assert.That((template.GetMediumDescription(context), template.GetLongDescription(context)), Is.EqualTo(("A small house.", new[] { "It's old.", "It's quiet." })));
		world.State.Properties.Set("knightArrived", true);
		context = world.GetDescriptionContext(world.Locations[0]);
		Assert.That((template.GetMediumDescription(context), template.GetLongDescription(context)), Is.EqualTo(("A small house. The door is barred.", new[] { "It's old.", "It's watched." })));
	}

	[Test]
	public void ValidationChecksTheSubjectsAndIds()
	{
		var ids = ConditionIds.Create(TestData.CreateCharacterData().Properties.Concat(TestData.CreateCharacterData().OtherProperties), TestData.CreateCalendarSettings());
		var condition = new Condition
		{
			Self = new CharacterCheck { Flags = new Dictionary<string, bool> { ["takenToKeep"] = true, ["gender"] = true }, Numbers = new Dictionary<string, NumberRange> { ["age"] = new() { Minimum = 5, Maximum = 1 } } },
			Location = new LocationCheck { Values = new Dictionary<string, IReadOnlyList<string>> { ["mood"] = ["angry"] } },
			World = new WorldCheck { Values = new Dictionary<string, IReadOnlyList<string>> { [Condition.DayValue] = ["noday"] }, Flags = new Dictionary<string, bool> { ["tribute"] = true } },
			Steps = new StepsCheck { HasJob = true },
			Any = [],
		};

		Assert.That(condition.Validate("x", ConditionScope.Description, ids), Is.EquivalentTo(new[]
		{
			OurResources.ConditionFlagIdNotFlag.FormatCurrentCulture("x.self.flags", "gender"),
			OurResources.IntegerRangeInvalid.FormatCurrentCulture("x.self.numbers.age", 1, 5),
			OurResources.ConditionValueUnknown.FormatCurrentCulture("x.location.values.mood", "angry", "mood"),
			OurResources.ConditionValueUnknown.FormatCurrentCulture("x.world.values.day", "noday", Condition.DayValue),
			OurResources.ConditionFlagIdNotFlag.FormatCurrentCulture("x.world.flags", "tribute"),
			OurResources.ConditionSubjectNotAllowed.FormatCurrentCulture("x", "steps"),
			OurResources.DataListEmpty.FormatCurrentCulture("x.any"),
		}));
		Assert.That(new Condition { Other = new CharacterCheck { Flags = new Dictionary<string, bool> { [Condition.FriendFlag] = true } } }.Validate("y", ConditionScope.Character, ids),
			Is.EqualTo(new[] { OurResources.ConditionSubjectNotAllowed.FormatCurrentCulture("y", "other") }));
		Assert.That(new Condition().Validate("z", ConditionScope.Step, ids), Is.EqualTo(new[] { OurResources.ConditionEmpty.FormatCurrentCulture("z") }));
	}

	[Test]
	public void LocationAndWorldPropertiesOnlyHaveWhatTheGameSets()
	{
		var characters = TestData.CreateCharacterData();
		var data = new CharacterData
		{
			Templates = characters.Templates,
			Properties = characters.Properties,
			OtherProperties =
			[
				new CharacterProperty { Id = "fame", Title = "Fame", Type = CharacterPropertyType.Integer, On = PropertyOwner.World, SetByGame = true, Range = new IntegerRange { Minimum = 0, Maximum = 5 } },
				new CharacterProperty { Id = "height", Title = "Height", Type = CharacterPropertyType.Flag, On = PropertyOwner.Location },
			],
		};

		Assert.That(data.Validate(), Is.SupersetOf(new[]
		{
			OurResources.OtherPropertySettingNotAllowed.FormatCurrentCulture("fame", "setByGame"),
			OurResources.OtherPropertySettingNotAllowed.FormatCurrentCulture("fame", "range"),
			OurResources.DataListItemIdDuplicate.FormatCurrentCulture("height", "properties"),
		}));
	}

	[Test]
	public void PropertiesCantUseTheIdsOfTheWorldsAndOtherCharactersOwnValues()
	{
		var characters = TestData.CreateCharacterData();
		var data = new CharacterData
		{
			Templates = characters.Templates,
			Properties = [.. characters.Properties, new CharacterProperty { Id = Condition.FriendFlag, Title = "Friend", Type = CharacterPropertyType.Flag, SetByGame = true }],
			OtherProperties = [new CharacterProperty { Id = Condition.SeasonValue, Title = "Season", Type = CharacterPropertyType.Flag, On = PropertyOwner.World }],
		};

		Assert.That(data.Validate(), Is.SupersetOf(new[]
		{
			OurResources.PropertyIdReserved.FormatCurrentCulture(Condition.FriendFlag),
			OurResources.PropertyIdReserved.FormatCurrentCulture(Condition.SeasonValue),
		}));
	}

	[Test]
	public void CharacterFlagsMustBeSetByTheGame()
	{
		var characters = TestData.CreateCharacterData();
		var data = new CharacterData
		{
			Templates = characters.Templates,
			Properties = [.. characters.Properties, new CharacterProperty { Id = "brave", Title = "Brave", Type = CharacterPropertyType.Flag }],
		};

		Assert.That(data.Validate(), Is.SupersetOf(new[] { OurResources.FlagPropertyNotSetByGame.FormatCurrentCulture("brave") }));
	}
}
