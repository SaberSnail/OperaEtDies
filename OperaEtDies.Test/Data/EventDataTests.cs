using System.Text.Json;
using GoldenAnvil.Utility;
using OperaEtDies.Data;
using OperaEtDies.Test.GameState;
using static OperaEtDies.Test.TestData;

namespace OperaEtDies.Test.Data;

/// <summary>
/// The events section: events' own settings, the steps they can have, and the conditions about people in the world.
/// </summary>
[TestFixture]
public sealed class EventDataTests
{
	[Test]
	public void EventsAreReadWithTheirDefaults()
	{
		var gameEvent = Read<GameEvent>("""
			{
				"id": "wake",
				"trigger": { "when": { "self": { "flags": { "asleep": false } } }, "on": { "reached": "goTo", "need": "water" } },
				"people": { "teacher": { "who": { "other": { "flags": { "household": true } } } } },
				"steps": [
					{ "step": "narrate", "text": { "text": "You wake.", "ai": true }, "thought": true, "minutes": 10 },
					{ "step": "gate", "until": { "self": { "needs": { "hunger": { "value": { "minimum": 50 } } } } }, "timeout": { "minimum": 30, "maximum": 60 } },
					{ "step": "set", "set": { "world": { "flags": { "knightArrived": true } }, "people": { "teacher": { "numbers": { "tribute": 1 } } } } },
					{ "step": "reveal", "ui": "map" },
					{ "step": "direct", "role": "teacher", "waits": true, "steps": [ { "step": "wait", "until": { "world": { "time": { "start": "8:00", "end": "12:30" } } } } ] }
				]
			}
			""");

		Assert.That((gameEvent.Kind, gameEvent.Subject, gameEvent.Repeat, gameEvent.Priority), Is.EqualTo((EventKind.Story, EventSubject.Player, EventRepeat.Once, 0)));
		Assert.That((gameEvent.Trigger!.On!.Reached, gameEvent.Trigger.On.Need), Is.EqualTo(((StepKind?) StepKind.GoTo, "water")));
		Assert.That(gameEvent.RoleNames, Is.EquivalentTo(new[] { "teacher" }));
		Assert.That(gameEvent.Steps!.Select(x => x!.Kind), Is.EqualTo(new[] { StepKind.Narrate, StepKind.Gate, StepKind.Set, StepKind.Reveal, StepKind.Direct }));
		Assert.That(gameEvent.Steps![3]!.Ui, Is.EqualTo(new[] { "map" }));
		Assert.That(gameEvent.Steps![1]!.Until!.Self!.Needs!["hunger"].Value!.Minimum, Is.EqualTo(50));
		Assert.That(gameEvent.Steps![4]!.Steps![0]!.Until!.World!.Time!.End!.Value.Minutes, Is.EqualTo((12 * 60) + 30));

		var repeated = Read<GameEvent>("""{ "id": "remind", "kind": "tutorial", "for": "trigger", "repeat": "again", "after": "1:00:00", "trigger": { "on": { "usedUi": "map" } }, "steps": [ { "step": "hint", "text": { "text": "The map.", "ai": true }, "ui": "map" } ] }""");
		Assert.That((repeated.Kind, repeated.Subject, repeated.Repeat, repeated.After!.Value.Minutes), Is.EqualTo((EventKind.Tutorial, EventSubject.Trigger, EventRepeat.Again, 24 * 60)));
	}

	[Test]
	public void ValidEventsHaveNoErrors()
	{
		var settings = With(new GameEvent
		{
			Id = "wake",
			Trigger = new EventTrigger { When = new Condition { Self = new CharacterCheck { Flags = new Dictionary<string, bool> { [Condition.AsleepFlag] = false } } } },
			People = new Dictionary<string, EventRole?> { ["teacher"] = new EventRole() },
			Steps =
			[
				new Step { Kind = StepKind.Narrate, Text = Text("You wake."), Minutes = Amount(10) },
				new Step { Kind = StepKind.Gate, On = new EventHappening { Finished = "water" }, Timeout = Minutes(30) },
				new Step { Kind = StepKind.Direct, Role = "teacher", Steps = [new Step { Kind = StepKind.Wait, Until = new Condition { World = new WorldCheck { Flags = new Dictionary<string, bool> { ["knightArrived"] = true } } } }] },
				new Step { Kind = StepKind.Call, List = "shared" },
			],
		});
		settings.StepLists = [new StepList { Id = "shared", Steps = [new Step { Kind = StepKind.Reveal, Ui = ["map"] }] }];

		Assert.That(settings.Validate(), Is.Empty);
		Assert.That(settings.GetWarnings(), Is.Empty, "a step list only an event calls is called");
	}

	[Test]
	public void TheInterfaceIdsEventsNameMustBePartsOfTheInterface()
	{
		var settings = With(new GameEvent
		{
			Id = "teach",
			Trigger = new EventTrigger { On = new EventHappening { UsedUi = "toolbar" } },
			Steps =
			[
				new Step { Kind = StepKind.Hint, Text = Text("Look."), Ui = ["need.hunger", "chore.water", "need.water"] },
				new Step { Kind = StepKind.Gate, On = new EventHappening { UsedUi = "map" } },
				new Step { Kind = StepKind.Reveal, Ui = ["log", "sidebar"] },
			],
		});

		Assert.That(settings.Validate(), Is.EquivalentTo(new[]
		{
			OurResources.UiIdUnknown.FormatCurrentCulture("events[teach].trigger.on.usedUi", "toolbar"),
			OurResources.UiIdUnknown.FormatCurrentCulture("events[teach].steps[0].ui", "need.water"),
			OurResources.UiIdUnknown.FormatCurrentCulture("events[teach].steps[2].ui", "sidebar"),
		}));
	}

	[Test]
	public void ThePlayerBeingAskedIsAHappening()
	{
		var happening = Read<EventHappening>("""{ "asked": "question" }""");
		Assert.That(happening.Asked, Is.EqualTo(PlayerAskKind.Question));
		Assert.That(Read<EventHappening>("""{ "asked": "any" }""").Asked, Is.EqualTo(PlayerAskKind.Any));

		var settings = With(
			new GameEvent { Id = "lesson", Trigger = new EventTrigger { On = new EventHappening { Asked = PlayerAskKind.Chat } }, Steps = [Reveal()] },
			new GameEvent
			{
				Id = "both",
				Trigger = new EventTrigger { On = new EventHappening { Asked = PlayerAskKind.Appointment, UsedUi = "map" } },
				Steps = [new Step { Kind = StepKind.Gate, On = new EventHappening { Asked = PlayerAskKind.Any } }, Reveal()],
			});

		Assert.That(settings.Validate(), Is.EqualTo(new[] { OurResources.EventHappeningInvalid.FormatCurrentCulture("events[both].trigger.on") }));
	}

	[Test]
	public void EventsOwnSettingsAreChecked()
	{
		var settings = With(
			new GameEvent { Id = "empty" },
			new GameEvent
			{
				Id = "wrong",
				Repeat = EventRepeat.PerPerson,
				Trigger = new EventTrigger(),
				People = new Dictionary<string, EventRole?> { ["other"] = new EventRole(), ["self"] = null },
				Steps = [],
				OnSkip = [Reveal()],
			},
			new GameEvent
			{
				Id = "again",
				Kind = EventKind.Tutorial,
				Repeat = EventRepeat.Again,
				Trigger = new EventTrigger { On = new EventHappening { Started = "flying", Need = "water", EventFinished = "missing" } },
				Steps = [Reveal()],
			},
			new GameEvent
			{
				Id = "once",
				Trigger = new EventTrigger { On = new EventHappening { Reached = StepKind.Narrate }, When = new Condition { Steps = new StepsCheck { Carrying = "bucket", HasJob = true } } },
				After = new Duration(60),
				Steps = [Reveal()],
			});

		Assert.That(settings.Validate(), Is.EquivalentTo(new[]
		{
			OurResources.DataValueMissing.FormatCurrentCulture("events[empty].trigger"),
			OurResources.DataValueMissing.FormatCurrentCulture("events[empty].steps"),
			OurResources.EventPerPersonNotTrigger.FormatCurrentCulture("events[wrong].repeat"),
			OurResources.EventTriggerEmpty.FormatCurrentCulture("events[wrong].trigger"),
			OurResources.EventRoleNameReserved.FormatCurrentCulture("events[wrong].people", "other"),
			OurResources.EventRoleNameReserved.FormatCurrentCulture("events[wrong].people", "self"),
			OurResources.DataValueMissing.FormatCurrentCulture("events[wrong].people.self"),
			OurResources.DataListEmpty.FormatCurrentCulture("events[wrong].steps"),
			OurResources.EventSettingNotAllowed.FormatCurrentCulture("events[wrong].onSkip"),
			OurResources.DataValueMissing.FormatCurrentCulture("events[again].after"),
			OurResources.EventHappeningInvalid.FormatCurrentCulture("events[again].trigger.on"),
			OurResources.EventHappeningNeedWithoutReached.FormatCurrentCulture("events[again].trigger.on.need"),
			OurResources.DataIdUnknown.FormatCurrentCulture("events[again].trigger.on.started", "flying", "needs"),
			OurResources.DataIdUnknown.FormatCurrentCulture("events[again].trigger.on.eventFinished", "missing", "events"),
			OurResources.EventSettingNotAllowed.FormatCurrentCulture("events[once].after"),
			OurResources.EventHappeningReachedInvalid.FormatCurrentCulture("events[once].trigger.on.reached", "narrate"),
			OurResources.EventTriggerStepsCheckInvalid.FormatCurrentCulture("events[once].trigger.when.steps.carrying"),
			OurResources.EventStepsCheckInvalid.FormatCurrentCulture("events[once].trigger.when.steps.hasJob"),
		}));
	}

	[Test]
	public void EventsOnlyHaveTheStepsTheyCanCarryOut()
	{
		var settings = With(
			new GameEvent
			{
				Id = "player",
				Kind = EventKind.Tutorial,
				Trigger = Trigger(),
				Steps =
				[
					new Step { Kind = StepKind.CountRun },
					new Step { Kind = StepKind.Do },
					new Step { Kind = StepKind.Do, Minutes = Amount(5), MeetsQuota = true },
					new Step { Kind = StepKind.GoTo, Place = new SchedulePlace { Kind = NeedPlace.JobSite } },
					new Step { Kind = StepKind.Stop, When = new Condition { Steps = new StepsCheck { DoneForToday = true } } },
					new Step { Kind = StepKind.Direct, Role = "nobody", Steps = [new Step { Kind = StepKind.Hint, Text = Text("Look."), Ui = ["map"] }] },
					new Step { Kind = StepKind.Set, Set = new StepSet { People = new Dictionary<string, PropertyChanges?> { ["nobody"] = Flag("takenToKeep") } } },
				],
				OnSkip = [Reveal(), new Step { Kind = StepKind.Stop }],
			},
			new GameEvent
			{
				Id = "world",
				Subject = EventSubject.World,
				Trigger = new EventTrigger { When = new Condition { Self = new CharacterCheck { Flags = new Dictionary<string, bool> { ["takenToKeep"] = true } } } },
				People = new Dictionary<string, EventRole?> { ["knight"] = new EventRole { Who = new Condition { Location = new LocationCheck { Flags = new Dictionary<string, bool> { ["x"] = true } } } } },
				Steps =
				[
					new Step { Kind = StepKind.Narrate, Text = Text("Hoofbeats.") },
					new Step { Kind = StepKind.GoTo, Place = Home },
					new Step { Kind = StepKind.Gate, Until = new Condition { Self = new CharacterCheck { Flags = new Dictionary<string, bool> { ["takenToKeep"] = true } } } },
					new Step { Kind = StepKind.Set, Set = new StepSet { Self = Flag("takenToKeep"), World = Flag("knightArrived") } },
					new Step { Kind = StepKind.Direct, Role = "knight", Steps = [new Step { Kind = StepKind.GoTo, Place = Home }, new Step { Kind = StepKind.Set, Set = new StepSet { Self = Flag("takenToKeep") } }] },
				],
			});

		Assert.That(settings.Validate(), Is.EquivalentTo(new[]
		{
			OurResources.StepKindNotInEvents.FormatCurrentCulture("events[player].steps[0]", "countRun"),
			OurResources.StepSettingMissing.FormatCurrentCulture("events[player].steps[1].minutes", "do"),
			OurResources.StepMeetsQuotaNotAllowed.FormatCurrentCulture("events[player].steps[2].meetsQuota"),
			OurResources.EventPlaceInvalid.FormatCurrentCulture("events[player].steps[3].place"),
			OurResources.EventStepsCheckInvalid.FormatCurrentCulture("events[player].steps[4].when.steps.doneForToday"),
			OurResources.EventRoleUnknown.FormatCurrentCulture("events[player].steps[5].role", "nobody"),
			OurResources.StepKindNeedsPlayer.FormatCurrentCulture("events[player].steps[5].steps[0]", "hint"),
			OurResources.EventRoleUnknown.FormatCurrentCulture("events[player].steps[6].set.people", "nobody"),
			OurResources.StepKindNotInSkip.FormatCurrentCulture("events[player].onSkip[1]", "stop"),
			OurResources.ConditionSubjectNotAllowed.FormatCurrentCulture("events[world].trigger.when", "self"),
			OurResources.ConditionSubjectNotAllowed.FormatCurrentCulture("events[world].people.knight.who", "location"),
			OurResources.StepKindNeedsPlayer.FormatCurrentCulture("events[world].steps[0]", "narrate"),
			OurResources.StepKindNeedsPerson.FormatCurrentCulture("events[world].steps[1]", "goTo"),
			OurResources.ConditionSubjectNotAllowed.FormatCurrentCulture("events[world].steps[2].until", "self"),
			OurResources.EventSetWithoutPerson.FormatCurrentCulture("events[world].steps[3].set.self"),
		}));
	}

	[Test]
	public void OnlyEventsHaveTheirKindsOfStep()
	{
		var settings = CreateScheduleSettings();
		settings.StepLists = [new StepList { Id = "unused", Steps = [Reveal()] }];

		Assert.That(settings.Validate(), Is.EquivalentTo(new[] { OurResources.StepKindEventOnly.FormatCurrentCulture("stepLists[unused].steps[0]", "reveal") }));
	}

	[Test]
	public void GatesAndWaitsAreChecked()
	{
		var until = new Condition { World = new WorldCheck { Flags = new Dictionary<string, bool> { ["knightArrived"] = true } } };
		var settings = With(new GameEvent
		{
			Id = "gates",
			Trigger = Trigger(),
			Steps =
			[
				new Step { Kind = StepKind.Gate },
				new Step { Kind = StepKind.Gate, Until = until, Delay = Minutes(5) },
				new Step { Kind = StepKind.Gate, Delay = new DurationRange { Minimum = new Duration(0), Maximum = new Duration(5) }, Timeout = Minutes(5) },
				new Step { Kind = StepKind.Wait, Until = until, Minutes = Amount(5) },
				new Step { Kind = StepKind.Wait, Until = until },
				new Step { Kind = StepKind.Hint, Text = Text(" "), Ui = ["map", "map"] },
			],
		});

		Assert.That(settings.Validate(), Is.EquivalentTo(new[]
		{
			OurResources.StepGateEmpty.FormatCurrentCulture("events[gates].steps[0]"),
			OurResources.StepGateDelayWithCondition.FormatCurrentCulture("events[gates].steps[1].delay"),
			OurResources.StepGateTimeoutWithoutCondition.FormatCurrentCulture("events[gates].steps[2].timeout"),
			OurResources.DataNumberTooSmall.FormatCurrentCulture("events[gates].steps[2].delay.minimum", 0, 1),
			OurResources.StepWaitInvalid.FormatCurrentCulture("events[gates].steps[3]"),
			OurResources.DataValueMissing.FormatCurrentCulture("events[gates].steps[5].text.text"),
			OurResources.DataListValueDuplicate.FormatCurrentCulture("map", "events[gates].steps[5].ui"),
		}));
	}

	[Test]
	public void NeedsAndSleepAreOnlyCheckedForPeopleInTheWorld()
	{
		var ids = ConditionIds.Create(CreateCharacterData().Properties, CreateCalendarSettings(), CreateScheduleSettings().Needs);
		var condition = new Condition
		{
			Self = new CharacterCheck
			{
				Flags = new Dictionary<string, bool> { [Condition.AsleepFlag] = true },
				Needs = new Dictionary<string, NeedCheck>
				{
					["hunger"] = new() { Value = new() { Minimum = 50 } },
					["flying"] = new() { Value = new() { Minimum = 5, Maximum = 1 } },
					["fatigue"] = new() { Levels = ["tired", "dozing"], Met = true },
					["water"] = new() { Levels = ["tired"], Done = new() { Minimum = 2 } },
				},
			},
		};

		Assert.That(condition.Validate("x", ConditionScope.Step, ids), Is.EquivalentTo(new[]
		{
			OurResources.DataIdUnknown.FormatCurrentCulture("x.self.needs", "flying", "needs"),
			OurResources.IntegerRangeInvalid.FormatCurrentCulture("x.self.needs.flying.value", 1, 5),
			OurResources.ConditionNeedNotQuota.FormatCurrentCulture("x.self.needs.fatigue"),
			OurResources.DataIdUnknown.FormatCurrentCulture("x.self.needs.fatigue.levels", "dozing", "levels"),
			OurResources.ConditionNeedNotLevel.FormatCurrentCulture("x.self.needs.water"),
		}));
		Assert.That(condition.Validate("x", ConditionScope.Character, ids), Is.SupersetOf(new[]
		{
			OurResources.ConditionValueIdUnknown.FormatCurrentCulture("x.self.flags", Condition.AsleepFlag),
			OurResources.ConditionNeedsNotAllowed.FormatCurrentCulture("x.self"),
		}));
	}

	[Test]
	public void NeedsAreCheckedAgainstTheirLevels()
	{
		bool IsMet(NeedCheck check, NeedStatus? status) => Condition.IsMet(new Condition { Self = new CharacterCheck { Needs = new Dictionary<string, NeedCheck> { ["hunger"] = check } } }, new NeedSubject(status));
		var value = new NeedCheck { Value = new() { Minimum = 50 } };
		Assert.That((IsMet(value, new(Level: 60)), IsMet(value, new(Level: 50.5)), IsMet(value, new(Level: 49.9)), IsMet(value, null)), Is.EqualTo((true, true, false, false)));

		var levels = new NeedCheck { Levels = ["hungry", "famished"] };
		Assert.That((IsMet(levels, new(Level: 60, LevelId: "hungry")), IsMet(levels, new(Level: 10, LevelId: "fed")), IsMet(levels, new(Level: 10))), Is.EqualTo((true, false, false)));

		var done = new NeedCheck { Done = new() { Minimum = 30, Maximum = 60 } };
		Assert.That((IsMet(done, new(Done: 45)), IsMet(done, new(Done: 61)), IsMet(done, new(Level: 45))), Is.EqualTo((true, false, false)));

		var met = new NeedCheck { Met = false };
		Assert.That((IsMet(met, new(Done: 1, Met: false)), IsMet(met, new(Done: 2, Met: true)), IsMet(met, new(Level: 1))), Is.EqualTo((true, false, false)));
	}

	[Test]
	public void PeopleInTheWorldHaveTheirNeedsAndSleep()
	{
		var (_, world) = GameWorldTests.CreateWorld(withSchedules: true);
		var person = world.People.First(x => !x.IsPlayer);
		var hunger = world.GameData.Schedules.Needs.Single(x => x.Id == "hunger");
		person.SetLevel(hunger, 62.7);
		var water = world.GameData.Schedules.Needs.Single(x => x.Id == "water");
		foreach (var member in person.Family.Members)
			member.SetProgress(water, 0);
		person.SetProgress(water, 1);
		var quota = water.GetQuotaRuns(person.Family.Members.Count);

		var subject = (IConditionSubject) person;
		Assert.That((subject.GetNeed("hunger")!.Level, subject.GetNeed("hunger")!.LevelId), Is.EqualTo((62.7, (string?) null)).Using<(double?, string?)>((x, y) => Math.Abs(x.Item1!.Value - y.Item1!.Value) < 0.01 && x.Item2 == y.Item2));
		Assert.That(subject.GetNeed("water"), Is.EqualTo(new NeedStatus(Done: 1, Met: quota <= 1)));
		Assert.That(subject.GetNeed("flying"), Is.Null);
		Assert.That(subject.GetFlag(Condition.AsleepFlag), Is.EqualTo(person.IsAsleep));
	}

	[Test]
	public void SetStepsSetPropertiesOfTheRightKind()
	{
		var properties = CreateCharacterData().Properties.Concat(CreateCharacterData().OtherProperties).ToDictionary(x => x.Id, StringComparer.Ordinal);
		var changes = new PropertyChanges
		{
			Values = new Dictionary<string, string> { ["mood"] = "angry", ["gender"] = "female" },
			Flags = new Dictionary<string, bool> { ["takenToKeep"] = true, ["tribute"] = true },
			Numbers = new Dictionary<string, int> { ["flying"] = 1 },
		};

		Assert.That(changes.ValidateProperties("x", PropertyOwner.Location, properties), Is.EquivalentTo(new[]
		{
			OurResources.ConditionValueUnknown.FormatCurrentCulture("x.values", "angry", "mood"),
			OurResources.SetPropertyUnknown.FormatCurrentCulture("x.values", "gender", "location"),
			OurResources.SetPropertyUnknown.FormatCurrentCulture("x.flags", "takenToKeep", "location"),
			OurResources.SetPropertyUnknown.FormatCurrentCulture("x.flags", "tribute", "location"),
			OurResources.SetPropertyUnknown.FormatCurrentCulture("x.numbers", "flying", "location"),
		}));
		Assert.That(new PropertyChanges { Flags = new Dictionary<string, bool> { ["tribute"] = true } }.ValidateProperties("y", PropertyOwner.World, properties),
			Is.EqualTo(new[] { OurResources.SetPropertyWrongType.FormatCurrentCulture("y.flags", "tribute", "flag") }));
	}

	[Test]
	public void SetStepsChangeNeedsInWaysThatSuitThem()
	{
		var needs = ConditionIds.Create([], null, CreateScheduleSettings().Needs).Needs!;
		var changes = new PropertyChanges
		{
			Needs = new Dictionary<string, NeedChange?>
			{
				["hunger"] = new() { Value = 120 },
				["fatigue"] = new() { Level = "dozing" },
				["water"] = new() { Value = 1 },
				["upkeep"] = new() { Done = 10, Value = 5 },
				["flying"] = new() { Done = 1 },
			},
		};

		Assert.That(changes.Validate("x"), Is.EquivalentTo(new[]
		{
			OurResources.NeedLevelOutOfRange.FormatCurrentCulture("x.needs.hunger.value", Need.MaximumLevel),
			OurResources.NeedChangeInvalid.FormatCurrentCulture("x.needs.upkeep"),
		}));
		Assert.That(changes.ValidateNeeds("x", PropertyOwner.Character, needs), Is.EquivalentTo(new[]
		{
			OurResources.DataIdUnknown.FormatCurrentCulture("x.needs.fatigue.level", "dozing", "levels"),
			OurResources.ConditionNeedNotLevel.FormatCurrentCulture("x.needs.water"),
			OurResources.ConditionNeedNotLevel.FormatCurrentCulture("x.needs.upkeep"),
			OurResources.DataIdUnknown.FormatCurrentCulture("x.needs", "flying", "needs"),
		}));
		Assert.That(new PropertyChanges { Needs = new Dictionary<string, NeedChange?> { ["water"] = new() { Done = 1 } } }.ValidateNeeds("y", PropertyOwner.World, needs),
			Is.EqualTo(new[] { OurResources.NeedChangeNotCharacter.FormatCurrentCulture("y.needs") }));
	}

	[Test]
	public void TimesOfDayAreChecked()
	{
		IEnumerable<string> Validate(TimeRange range) => new Condition { World = new WorldCheck { Time = range } }.Validate("x", ConditionScope.World, null);

		Assert.That(Validate(new TimeRange { Start = 22 * 60, End = 2 * 60 }), Is.Empty);
		Assert.That(Validate(new TimeRange()), Is.EqualTo(new[] { OurResources.DataValueMissing.FormatCurrentCulture("x.world.time") }));
		Assert.That(Validate(new TimeRange { Start = 24 * 60, End = 0 }), Is.EquivalentTo(new[]
		{
			OurResources.DataNumberTooLarge.FormatCurrentCulture("x.world.time.start", 24 * 60, (24 * 60) - 1),
			OurResources.DataNumberTooSmall.FormatCurrentCulture("x.world.time.end", 0, 1),
		}));
		Assert.That(Validate(new TimeRange { Start = 60, End = 60 }), Is.EqualTo(new[] { OurResources.TimeRangeEmpty.FormatCurrentCulture("x.world.time") }));

		var night = new TimeRange { Start = 22 * 60, End = 2 * 60 };
		Assert.That((night.Contains(23 * 60), night.Contains(60), night.Contains(2 * 60), night.Contains(12 * 60)), Is.EqualTo((true, true, false, false)));
		var morning = new TimeRange { End = 12 * 60 };
		Assert.That((morning.Contains(0), morning.Contains((12 * 60) - 1), morning.Contains(12 * 60)), Is.EqualTo((true, true, false)));
	}

	[Test]
	public void NeedsLevelsHaveUniqueIds()
	{
		var settings = CreateScheduleSettings();
		var fatigue = settings.Needs.Single(x => x.Id == "fatigue");
		var levels = new LevelNeedSettings { PerHour = 6, SatisfyPerHour = 12, Levels = [new NeedLevel { Id = "low", Minimum = 0, Title = "Low" }, new NeedLevel { Id = "low", Minimum = 50, Title = "High" }] };
		var need = new Need { Id = "fatigue", Title = "Fatigue", Icon = "icon", Category = NeedCategory.Personal, Role = fatigue.Role, Hours = fatigue.Hours, StepSettings = fatigue.StepSettings, Level = levels };
		settings.Needs = [.. settings.Needs.Where(x => x != fatigue), need];

		Assert.That(settings.Validate(), Has.Member(OurResources.DataListItemIdDuplicate.FormatCurrentCulture("low", "needs[fatigue].level.levels")));
	}

	[Test]
	public void EventsCanMakeAppointmentsAndGiveOutTheCast()
	{
		Step Ask(StepAppointment? appointment = null, StepJob? job = null) => new()
		{
			Kind = StepKind.Ask, With = StepTarget.Partner, Name = "agreed", Minutes = Amount(5), Chance = new StepChance { Base = 0 }, Player = new StepPlayer { Title = "Ask" },
			Forced = true, Appointment = appointment, Job = job,
		};
		var appointment = new StepAppointment { Place = Home, Gap = 0, Patience = 0, Steps = [new Step { Kind = StepKind.Meet, Minutes = Amount(30) }, new Step { Kind = StepKind.Do, Minutes = Amount(15) }] };
		var settings = With(new GameEvent
		{
			Id = "visit",
			Subject = EventSubject.World,
			Trigger = Trigger(),
			People = new Dictionary<string, EventRole?> { ["teacher"] = new EventRole() },
			Steps =
			[
				new Step { Kind = StepKind.Direct, Role = "visitor", Waits = true, Steps = [Ask(appointment), Ask(job: new StepJob { Place = Home, Minutes = new Duration(60) })] },
				new Step { Kind = StepKind.Set, Set = new StepSet { Cast = new Dictionary<string, string> { ["visitor"] = "teacher", ["friend"] = "nobody", ["stranger"] = "teacher" } } },
				new Step { Kind = StepKind.Set, Set = new StepSet { Cast = new Dictionary<string, string> { ["visitor"] = StepSet.SelfName } } },
			],
		});
		settings.StepLists = [new StepList { Id = "unused", Steps = [Ask()] }];
		settings.Cast = [new CastPart { Id = "visitor", From = CastSource.Village }, new CastPart { Id = "friend", From = CastSource.Village }];

		Assert.That(settings.Validate(), Is.EquivalentTo(new[]
		{
			OurResources.StepJobNotInEvents.FormatCurrentCulture("events[visit].steps[0].steps[1].job"),
			OurResources.EventRoleUnknown.FormatCurrentCulture("events[visit].steps[1].set.cast.friend", "nobody"),
			OurResources.DataIdUnknown.FormatCurrentCulture("events[visit].steps[1].set.cast", "stranger", CastPart.SectionName),
			OurResources.EventSetWithoutPerson.FormatCurrentCulture("events[visit].steps[2].set.cast.visitor"),
			OurResources.StepSettingEventOnly.FormatCurrentCulture("stepLists[unused].steps[0].forced"),
		}));
		Assert.That(settings.Events.Single().GetNamedCast(), Is.EquivalentTo(new[] { "visitor" }), "giving out a part doesn't need it filled");
	}

	[Test]
	public void GroupRolesCantBeNamedInTextOrGivenAPart()
	{
		var settings = With(new GameEvent
		{
			Id = "gather",
			Subject = EventSubject.Player,
			Trigger = Trigger(),
			People = new Dictionary<string, EventRole?> { ["villagers"] = new() { All = true }, ["visitor"] = new() { All = true }, ["teacher"] = new() },
			Steps =
			[
				new Step { Kind = StepKind.Direct, Role = "villagers", Waits = true, Steps = [new Step { Kind = StepKind.Wait, Minutes = Amount(30) }] },
				new Step { Kind = StepKind.Set, Set = new StepSet { People = new Dictionary<string, PropertyChanges?> { ["villagers"] = Flag("gathered") }, Cast = new Dictionary<string, string> { ["friend"] = "villagers" } } },
				new Step { Kind = StepKind.Narrate, Text = Text("{teacher} watches {villagers} gather.") },
			],
		});
		settings.Cast = [new CastPart { Id = "visitor", From = CastSource.Village }, new CastPart { Id = "friend", From = CastSource.Village }];

		Assert.That(settings.Validate(), Is.EquivalentTo(new[]
		{
			OurResources.EventGroupRoleIsCast.FormatCurrentCulture("events[gather].people.visitor", "visitor"),
			OurResources.EventGroupRoleCast.FormatCurrentCulture("events[gather].steps[1].set.cast.friend", "villagers"),
		}));
		var properties = new Dictionary<string, CharacterProperty>();
		var templateIds = new HashSet<string>();
		Assert.That(settings.GetEventTexts().SelectMany(x => OtherText.Validate(x.Path, x.Text, properties, templateIds, x.Roles, x.Groups)),
			Is.EqualTo(new[] { OurResources.EventTextGroupRole.FormatCurrentCulture("events[gather].steps[2].text.text", "villagers") }));
		Assert.That(settings.Events.Single().GroupNames, Is.EquivalentTo(new[] { "villagers", "visitor" }));
	}

	[Test]
	public void HintsAndWaitingToUseAPartCanBeAboutOneRole()
	{
		var settings = With(new GameEvent
		{
			Id = "teach",
			Subject = EventSubject.Player,
			Trigger = new EventTrigger { On = new EventHappening { UsedUi = "map", Role = "teacher" } },
			People = new Dictionary<string, EventRole?> { ["villagers"] = new() { All = true }, ["teacher"] = new() },
			Steps =
			[
				new Step { Kind = StepKind.Hint, Text = Text("Talk."), Ui = ["talk"], Role = "teacher", Close = true },
				new Step { Kind = StepKind.Gate, On = new EventHappening { UsedUi = "talk", Role = "teacher" } },
				new Step { Kind = StepKind.Hint, Text = Text("Talk."), Ui = ["talk"], Role = "nobody" },
				new Step { Kind = StepKind.Hint, Text = Text("Talk."), Ui = ["talk"], Role = "villagers" },
				new Step { Kind = StepKind.Gate, On = new EventHappening { UsedUi = "talk", Role = "nobody" } },
				new Step { Kind = StepKind.Gate, On = new EventHappening { Started = "water", Role = "teacher" } },
				new Step { Kind = StepKind.Wait, Minutes = Amount(5), Close = true },
			],
		});

		Assert.That(settings.Validate(), Is.EquivalentTo(new[]
		{
			OurResources.EventHappeningRoleNotInGate.FormatCurrentCulture("events[teach].trigger.on.role"),
			OurResources.EventRoleUnknown.FormatCurrentCulture("events[teach].steps[2].role", "nobody"),
			OurResources.EventHintRoleGroup.FormatCurrentCulture("events[teach].steps[3].role", "villagers"),
			OurResources.EventRoleUnknown.FormatCurrentCulture("events[teach].steps[4].on.role", "nobody"),
			OurResources.EventHappeningRoleWithoutUsedUi.FormatCurrentCulture("events[teach].steps[5].on.role"),
			OurResources.StepSettingNotAllowed.FormatCurrentCulture("events[teach].steps[6].close", "wait"),
		}));
	}

	private sealed class NeedSubject(NeedStatus? status) : IConditionSubject

	{
		public string? GetValueId(string id) => null;

		public int? GetNumber(string id) => null;

		public bool GetFlag(string id) => false;

		public bool HasVisibleValue(string id) => false;

		public NeedStatus? GetNeed(string id) => id == "hunger" ? status : null;
	}

	private static EventTrigger Trigger() => new() { When = new Condition { World = new WorldCheck { Numbers = new Dictionary<string, NumberRange> { [Condition.GameDayNumber] = new() { Minimum = 1 } } } } };

	private static Step Reveal() => new() { Kind = StepKind.Reveal, Ui = ["map"] };

	private static LongText Text(string text) => new() { Text = text, Ai = true };

	private static DurationRange Minutes(int minutes) => new() { Minimum = new Duration(minutes), Maximum = new Duration(minutes) };

	private static PropertyChanges Flag(string id) => new() { Flags = new Dictionary<string, bool> { [id] = true } };

	private static ScheduleSettings With(params GameEvent[] events)
	{
		var settings = CreateScheduleSettings();
		settings.Events = events;
		return settings;
	}

	private static T Read<T>(string json) => JsonSerializer.Deserialize<T>(json, JsonDataLoader.Options)!;
}
