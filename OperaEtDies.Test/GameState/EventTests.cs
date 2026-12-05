using OperaEtDies.Data;
using OperaEtDies.GameState;
using OperaEtDies.Town;
using static OperaEtDies.Test.TestData;

namespace OperaEtDies.Test.GameState;

internal sealed class EventTests
{
	[Test]
	public void AnEventFiresOnceWhenItsConditionIsMet()
	{
		var world = CreateWorld(true, Event("arrive", OnDay(1), [SetWorldFlag()], EventSubject.World));

		Assert.That(world.State.Properties.GetFlag(KnightArrived), Is.True);
		Assert.That(world.EventRuns, Is.Empty);
		Assert.That((world.State.Events["arrive"].HasFired, world.State.Events["arrive"].HasFinished), Is.EqualTo((true, true)));

		world.State.Properties.Set(KnightArrived, false);
		world.AdvanceTime(world.GameData.Calendar.CreateTimeOffset(0, 2, 0));
		Assert.That(world.State.Properties.GetFlag(KnightArrived), Is.False);
	}

	[Test]
	public void AnEventThatFiresAgainWaitsUntilItsTimeHasPassed()
	{
		var world = CreateWorld(true, Event("remind", OnUi("map"), [SetWorldFlag()], EventSubject.World, repeat: EventRepeat.Again, after: 60));

		world.ReportUiUsed("map");
		Assert.That(world.State.Properties.GetFlag(KnightArrived), Is.True);

		world.State.Properties.Set(KnightArrived, false);
		world.ReportUiUsed("map");
		Assert.That(world.State.Properties.GetFlag(KnightArrived), Is.False);

		world.AdvanceTime(world.GameData.Calendar.CreateTimeOffset(0, 1, 1));
		world.ReportUiUsed("map");
		Assert.That(world.State.Properties.GetFlag(KnightArrived), Is.True);
	}

	[Test]
	public void AGateWaitsForItsDelay()
	{
		var world = CreateWorld(true, Event("wait", OnUi("start"), [new Step { Kind = StepKind.Gate, Delay = new DurationRange { Minimum = 30, Maximum = 30 } }, SetWorldFlag()], EventSubject.World));

		world.ReportUiUsed("start");
		Assert.That(world.EventRuns, Has.Count.EqualTo(1));
		world.AdvanceTime(world.GameData.Calendar.CreateTimeOffset(0, 0, 20));
		Assert.That(world.State.Properties.GetFlag(KnightArrived), Is.False);
		world.AdvanceTime(world.GameData.Calendar.CreateTimeOffset(0, 0, 10));
		Assert.That(world.State.Properties.GetFlag(KnightArrived), Is.True);
		Assert.That(world.EventRuns, Is.Empty);
	}

	[Test]
	public void AGateWaitsForSomethingToHappen()
	{
		var world = CreateWorld(true, Event("wait", OnUi("start"), [new Step { Kind = StepKind.Gate, On = new EventHappening { UsedUi = "map" } }, SetWorldFlag()], EventSubject.World));

		world.ReportUiUsed("start");
		world.ReportUiUsed("inventory");
		Assert.That(world.State.Properties.GetFlag(KnightArrived), Is.False);
		world.ReportUiUsed("map");
		Assert.That(world.State.Properties.GetFlag(KnightArrived), Is.True);
	}

	[Test]
	public void AGateThatTimesOutFailsAsTimeout()
	{
		var gate = new Step
		{
			Kind = StepKind.Gate, Until = WorldFlag(), Timeout = new DurationRange { Minimum = 10, Maximum = 10 },
			OnFail = new StepFailure { ByCause = new Dictionary<FailCause, StepFailureResult> { [FailCause.Timeout] = new(StepFailureKind.Next) } },
		};
		var tribute = new Step { Kind = StepKind.Set, Set = new StepSet { World = new PropertyChanges { Numbers = new Dictionary<string, int> { ["tribute"] = 5 } } } };
		var world = CreateWorld(true, Event("wait", OnUi("start"), [gate, tribute], EventSubject.World));

		world.ReportUiUsed("start");
		world.AdvanceTime(world.GameData.Calendar.CreateTimeOffset(0, 0, 5));
		Assert.That(world.State.Properties.GetNumber("tribute"), Is.Zero);
		world.AdvanceTime(world.GameData.Calendar.CreateTimeOffset(0, 0, 10));
		Assert.That(world.State.Properties.GetNumber("tribute"), Is.EqualTo(5));
	}

	[Test]
	public void AGateThatTimesOutEndsTheHintsBeforeItSoAReminderStandsAlone()
	{
		// The pattern each lesson of the introduction follows: a hint, a gate on using the part with a timeout, and on the
		// timeout, the hint again (as a step of its own) with a gate that waits as long as it takes.
		var hint = new Step { Kind = StepKind.Hint, Text = Text("Open the map."), Ui = ["map"] };
		var gate = new Step
		{
			Kind = StepKind.Gate, On = new EventHappening { UsedUi = "map" }, Timeout = new DurationRange { Minimum = 30, Maximum = 30 },
			OnFail = new StepFailure { ByCause = new Dictionary<FailCause, StepFailureResult> { [FailCause.Timeout] = new(StepFailureKind.SkipTo, "remind") } },
		};
		var stop = new Step { Kind = StepKind.Stop };
		var remind = new Step { Kind = StepKind.Hint, Id = "remind", Text = Text("The map is still there."), Ui = ["map"] };
		var wait = new Step { Kind = StepKind.Gate, On = new EventHappening { UsedUi = "map" } };
		var world = CreateWorld(false, Event("teach", OnUi("start"), [hint, gate, SetWorldFlag(), stop, remind, wait, SetWorldFlag()]));
		world.ReportUiUsed("start");
		Assert.That(world.GetHints().Select(x => x.Text), Is.EqualTo(new[] { "Open the map." }));

		world.AdvanceTime(world.GameData.Calendar.CreateTimeOffset(0, 0, 40));
		Assert.That(world.GetHints().Select(x => x.Text), Is.EqualTo(new[] { "The map is still there." }));
		Assert.That(world.State.Properties.GetFlag(KnightArrived), Is.False);

		world.ReportUiUsed("map");
		Assert.That((world.GetHints().Count, world.EventRuns.Count, world.State.Properties.GetFlag(KnightArrived)), Is.EqualTo((0, 0, true)));
	}

	[Test]
	public async Task ThePlayerCanChooseToSkipTheTutorialAtItsStartAsync()
	{
		var world = CreateWorld(false, SkipOffer());
		world.ReportUiUsed("start");
		await world.ContinueNarrationAsync();

		var story = world.GetEventStory()!;
		await world.ChoosePlayerOptionAsync(story.Sequence, story.Options[0]);
		Assert.That((world.State.IsTutorialSkipped, world.State.Properties.GetFlag(KnightArrived), world.EventRuns.Count), Is.EqualTo((true, true, 0)));
	}

	[Test]
	public void WithNoOnePlayingTheStoryIsReadAndTheTutorialIsPlayedNotSkipped()
	{
		for (var seed = 0; seed < 10; seed++)
		{
			var world = CreateWorld(true, seed, SkipOffer());
			world.ReportUiUsed("start");
			world.AdvanceTime(world.GameData.Calendar.CreateTimeOffset(0, 0, 30));
			Assert.That((world.State.IsTutorialSkipped, world.State.Events["offer"].HasFinished, world.State.Properties.GetFlag(KnightArrived)), Is.EqualTo((false, true, false)), $"Seed {seed}");
		}
	}

	[Test]
	public async Task ThePlayerReadsNarrationBeforeItsTimePassesAsync()
	{
		var narrate = new Step { Kind = StepKind.Narrate, Text = Text("You wake, and {teacher} is already up."), Thought = true, Minutes = Amount(10) };
		var wake = Event("wake", new EventTrigger { When = new Condition { Self = new CharacterCheck { Flags = new Dictionary<string, bool> { [Condition.AsleepFlag] = false } } } }, [narrate, SetWorldFlag()], people: Teacher());
		var world = CreateWorld(false, wake);

		var narration = world.GetNarration();
		var teacher = world.EventRuns.Single().Roles["teacher"];
		Assert.That(narration, Is.EqualTo(new EventNarration($"You wake, and {teacher.FullName} is already up.", IsThought: true)));
		Assert.That(world.IsPlayerAsked, Is.True);
		var start = world.Time;
		await world.AdvanceTimeAsync(world.GameData.Calendar.CreateTimeOffset(0, 1, 0));
		Assert.That(world.Time, Is.EqualTo(start));

		await world.ContinueNarrationAsync();
		Assert.That(world.Time, Is.EqualTo(world.GameData.Calendar.AddMinutes(start, 10)));
		Assert.That((world.GetNarration(), world.State.Properties.GetFlag(KnightArrived)), Is.EqualTo(((EventNarration?) null, true)));
	}

	[Test]
	public void ARoleCarriesOutTheStepsItsGivenWithoutBeingInterrupted()
	{
		var direct = new Step { Kind = StepKind.Direct, Role = "teacher", Waits = true, Steps = [new Step { Kind = StepKind.Wait, Minutes = Amount(30) }] };
		var world = CreateWorld(true, Event("teach", OnUi("start"), [direct, SetWorldFlag()], people: Teacher()));

		world.ReportUiUsed("start");
		var teacher = world.EventRuns.Single().Roles["teacher"];
		Assert.That(teacher.Current?.Source, Is.InstanceOf<DirectedSteps>());
		Assert.That(teacher.Current!.Partner, Is.EqualTo(world.Player));
		// Waiting with the player, they'll talk with them, but they're still forced: they don't go off on their own.
		Assert.That(world.IsTooBusyToTalk(teacher), Is.EqualTo(teacher.Location != world.Player.Location));

		world.AdvanceTime(world.GameData.Calendar.CreateTimeOffset(0, 0, 20));
		Assert.That(world.State.Properties.GetFlag(KnightArrived), Is.False);
		world.AdvanceTime(world.GameData.Calendar.CreateTimeOffset(0, 0, 15));
		Assert.That(world.State.Properties.GetFlag(KnightArrived), Is.True);
		Assert.That(teacher.Sequences.Any(x => x.Run is not null), Is.False);
	}

	[Test]
	public void StepsGivenToSomeoneAsleepWakeThem()
	{
		var direct = new Step { Kind = StepKind.Direct, Role = "teacher", Steps = [new Step { Kind = StepKind.Wait, Minutes = Amount(30) }] };
		var asleep = new Condition { Other = new CharacterCheck { Flags = new Dictionary<string, bool> { [Condition.AsleepFlag] = true } } };
		var world = CreateWorld(true, Event("wake", OnUi("start"), [direct, new Step { Kind = StepKind.Gate, Delay = new DurationRange { Minimum = 60, Maximum = 60 } }], people: new Dictionary<string, EventRole?> { ["teacher"] = new() { Who = asleep } }));
		var calendar = world.GameData.Calendar;
		world.AdvanceTime(calendar.AddMinutes(calendar.GetStartOfDay(world.Time), (24 + 1) * 60) - world.Time);
		Assume.That(world.Npcs.Any(x => x.IsAsleep), Is.True);

		world.ReportUiUsed("start");
		var teacher = world.EventRuns.Single().Roles["teacher"];
		Assert.That((teacher.IsAsleep, teacher.Current?.Source is DirectedSteps), Is.EqualTo((false, true)));
	}

	[Test]
	public async Task AnEventCanHaveSomeoneMakeAnAppointmentThePlayerCantTurnDownAsync()
	{
		var ask = new Step
		{
			Kind = StepKind.Ask, With = StepTarget.Partner, Name = "agreed", Minutes = Amount(5), Chance = new StepChance { Base = 0 }, Player = new StepPlayer { Title = "Ask" }, Forced = true,
			Appointment = new StepAppointment
			{
				Place = new SchedulePlace { Kind = NeedPlace.PartnerHome }, Gap = 0, Patience = 60,
				Steps = [new Step { Kind = StepKind.Meet, Minutes = Amount(60) }, new Step { Kind = StepKind.Do, Minutes = Amount(15) }],
			},
		};
		var direct = new Step { Kind = StepKind.Direct, Role = "teacher", Waits = true, Steps = [ask] };
		var world = CreateWorld(false, Event("visit", OnUi("start"), [direct, SetWorldFlag()], people: Teacher()));
		var player = world.Player;

		// The teacher asks at once, though the player turned them down lately.
		foreach (var member in player.Family.Members.Where(x => x != player))
			member.GetRelationship(player).LastDeclined = world.Time;
		world.ReportUiUsed("start");
		var run = world.EventRuns.Single();
		var teacher = run.Roles["teacher"];
		Assert.That(player.AskRequest, Is.SameAs(teacher));

		// Saying no is still a yes.
		var appointment = await world.AnswerAskAsync(isYes: false);
		Assert.That(appointment, Is.Not.Null);
		Assert.That((appointment!.Worker, appointment.Client, appointment.Need, appointment.Source), Is.EqualTo((teacher, player, (Need?) null, (StepSource) run.Event.GetDirected(0))));
		Assert.That(new[] { teacher, player }.Select(x => appointment.GetSequence(x)?.Run), Has.All.SameAs(run));

		// It's saved with the event's steps, and the event waits for it to be kept.
		var loaded = SaveAndLoad(world);
		Assert.That(loaded.Appointments.Single().Source, Is.SameAs(appointment.Source));
		Assert.That((world.EventRuns.Contains(run), world.State.Properties.GetFlag(KnightArrived)), Is.EqualTo((true, false)));
	}

	[TestCase(StepKind.Ask, false)]
	[TestCase(StepKind.Ask, true)]
	[TestCase(StepKind.Talk, false)]
	[TestCase(StepKind.Talk, true)]
	public void ThePlayerBeingAskedIsSomethingEventsWaitFor(StepKind kind, bool isHeadless)
	{
		var asking = kind == StepKind.Ask
			? new Step { Kind = StepKind.Ask, With = StepTarget.Partner, Name = "agreed", Minutes = Amount(5), Chance = new StepChance { Base = 0 }, Player = new StepPlayer { Title = "Ask" }, Forced = true }
			: new Step { Kind = StepKind.Talk, With = StepTarget.Partner, Minutes = Amount(5), Player = new StepPlayer { Title = "Talk" }, Forced = true };
		var direct = new Step { Kind = StepKind.Direct, Role = "teacher", Waits = true, Steps = [asking] };
		var world = CreateWorld(isHeadless,
			Event("visit", OnUi("start"), [direct], people: Teacher()),
			Event("chat", OnAsked(PlayerAskKind.Chat), [SetWorldFlag()]),
			Event("question", OnAsked(PlayerAskKind.Question), [SetWorldFlag()]),
			Event("appointment", OnAsked(PlayerAskKind.Appointment), [SetWorldFlag()]),
			Event("any", OnAsked(PlayerAskKind.Any), [SetWorldFlag()]));
		var player = world.Player;

		// It's seen as soon as it's put to the player, before they answer, or as the game answers for them while headless.
		world.ReportUiUsed("start");
		if (!isHeadless)
			Assert.That(kind == StepKind.Ask ? player.AskRequest : player.TalkRequest, Is.SameAs(world.EventRuns.Single().Roles["teacher"]));
		var fired = new[] { "chat", "question", "appointment", "any" }.Where(x => world.State.Events.TryGetValue(x, out var status) && status.HasFired);
		Assert.That(fired, Is.EqualTo(new[] { kind == StepKind.Ask ? "question" : "chat", "any" }));
	}

	[TestCase(false)]
	[TestCase(true)]
	public void AFriendAskingThePlayerToChatIsSomethingEventsWaitFor(bool isHeadless)
	{
		var gate = new Step { Kind = StepKind.Gate, On = new EventHappening { Asked = PlayerAskKind.Chat } };
		var world = CreateWorld(true, Event("lesson", OnUi("start"), [gate, SetWorldFlag()], EventSubject.World));
		var calendar = world.GameData.Calendar;
		world.AdvanceTime(calendar.GetStartOfDay(world.Time) + calendar.CreateTimeOffset(1, 19, 0) - world.Time);
		world.IsHeadless = isHeadless;
		var player = world.Player;
		var friend = world.Npcs.First(x => x.Family != player.Family);
		friend.Location = player.Location;
		friend.GetRelationship(player).Score = RelationshipSettings.MaximumScore;
		friend.SetLevel(world.GameData.Schedules.Needs.Single(x => x.Id == world.GameData.Schedules.SocializeNeed), 90);
		player.SetPlan(null, isHeadless ? [new BusyTask(60)] : []);
		if (isHeadless)
			player.StartTask(calendar.AddMinutes(world.Time, 60));
		world.ReportUiUsed("start");
		Assume.That(world.State.Properties.GetFlag(KnightArrived), Is.False);

		// The friend asks once they're idle. The player hasn't answered yet, and while headless, they're chatting at once.
		friend.SetPlan(null, [new BusyTask(30)]);
		friend.StartTask(calendar.AddMinutes(world.Time, 30));
		world.OnTaskStarted(friend, friend.CurrentTask!, world.Time);
		Assert.That(isHeadless ? friend.CurrentTask is TalkTask : player.TalkRequest == friend, Is.True);
		world.ReportUiUsed("map");
		Assert.That(world.State.Properties.GetFlag(KnightArrived), Is.True);
	}

	[Test]
	public void StepsGivenToARoleEndWithTheEvent()

	{
		var direct = new Step { Kind = StepKind.Direct, Role = "teacher", Steps = [new Step { Kind = StepKind.Wait, Until = WorldFlag() }] };
		var gate = new Step { Kind = StepKind.Gate, Delay = new DurationRange { Minimum = 10, Maximum = 10 } };
		var world = CreateWorld(true, Event("keep", OnUi("start"), [direct, gate], people: Teacher()));

		world.ReportUiUsed("start");
		var teacher = world.EventRuns.Single().Roles["teacher"];
		world.AdvanceTime(world.GameData.Calendar.CreateTimeOffset(0, 0, 5));
		Assert.That(teacher.Current?.Run, Is.Not.Null);
		world.AdvanceTime(world.GameData.Calendar.CreateTimeOffset(0, 0, 10));
		Assert.That(world.EventRuns, Is.Empty);
		Assert.That(teacher.Sequences.Any(x => x.Source is DirectedSteps), Is.False);
	}

	[Test]
	public void AGroupRoleGathersEveryoneItsDirectedAndLetsThemGo()
	{
		// Everyone but the player's household (standing in for the knight's), anyone away, and anyone asleep goes to the
		// square at 11:30 and waits there until the knight arrives.
		var who = new Condition { Other = new CharacterCheck { Flags = new Dictionary<string, bool> { [KnightsHousehold] = false, [Condition.AwayFlag] = false, [Condition.AsleepFlag] = false } } };
		var direct = new Step { Kind = StepKind.Direct, Role = "villagers", Steps = [GoTo(Quarters(true, "square")), new Step { Kind = StepKind.Wait, Until = WorldFlag() }] };
		var trigger = new EventTrigger { When = new Condition { World = new WorldCheck { Time = new TimeRange { Start = (11 * 60) + 30, End = 12 * 60 } } } };
		var tribute = Event("tribute", trigger, [direct, new Step { Kind = StepKind.Gate, Until = WorldFlag() }], EventSubject.World,
			people: new Dictionary<string, EventRole?> { ["villagers"] = new() { Who = who, All = true } });

		// The biggest of a few villages, for as many people as the test data makes.
		var world = Enumerable.Range(0, 10).Select(seed => CreateWorld(true, seed, tribute)).MaxBy(x => x.People.Count)!;
		var calendar = world.GameData.Calendar;
		foreach (var member in world.Player.Family.Members)
			member.SetFlag(KnightsHousehold, true);
		var target = calendar.AddMinutes(calendar.GetStartOfDay(world.Time), (11 * 60) + 30);
		world.AdvanceTime((target > world.Time ? target : calendar.AddMinutes(target, 24 * 60)) - world.Time);

		var run = world.EventRuns.Single();
		var villagers = run.Groups["villagers"];
		Assert.That(villagers, Has.Count.GreaterThanOrEqualTo(12));
		Assert.That(villagers, Is.EquivalentTo(world.People.Where(x => !world.Player.Family.Members.Contains(x) && !x.IsAway && !x.IsAsleep)));

		// They all walk there without stopping to chat.
		var isGathered = false;
		for (var minute = 0; minute < 120 && !isGathered; minute++)
		{
			world.AdvanceTime(calendar.CreateTimeOffset(0, 0, 1));
			Assert.That(villagers.Where(x => x.Current is not { Source: DirectedSteps } current || current.Run != run || !world.IsTooBusyToTalk(x)), Is.Empty);
			Assert.That(world.People.Where(x => x.Current?.Partner is { } partner && villagers.Contains(partner)), Is.Empty);
			isGathered = villagers.All(x => x.Location.Template is QuarterTemplate && x.Location.QuarterKind == "square");
		}

		Assert.That(isGathered, Is.True);

		// They're still there, waiting, after a save.
		world = SaveAndLoad(world);
		run = world.EventRuns.Single();
		villagers = run.Groups["villagers"];
		world.AdvanceTime(calendar.CreateTimeOffset(0, 0, 30));
		Assert.That(villagers.All(x => x.Location.QuarterKind == "square" && x.Current?.Run == run), Is.True);

		// Once the knight arrives, the event ends and lets them go back to their own lives.
		world.SetPropertyValue(world.State.Properties, KnightArrived, true);
		Assert.That(world.EventRuns, Is.Empty);
		world.AdvanceTime(calendar.CreateTimeOffset(0, 0, 10));
		Assert.That(villagers.Where(x => x.Sequences.Any(y => y.Run is not null || y.Source is DirectedSteps)), Is.Empty);
		world.AdvanceTime(calendar.CreateTimeOffset(0, 1, 0));
		Assert.That(villagers.Count(x => x.Current?.Need is not null), Is.GreaterThan(villagers.Count / 2));
		Assert.That(villagers.Count(x => x.Location.QuarterKind != "square"), Is.GreaterThan(villagers.Count / 2));
	}

	[Test]
	public void AnEventWaitsForEveryoneInAGroupRoleAndSetsThemAll()
	{
		var released = new Condition { Self = new CharacterCheck { Flags = new Dictionary<string, bool> { ["released"] = true } } };
		var direct = new Step { Kind = StepKind.Direct, Role = "family", Waits = true, Steps = [new Step { Kind = StepKind.Wait, Until = released }] };
		var set = new Step { Kind = StepKind.Set, Set = new StepSet { People = new Dictionary<string, PropertyChanges?> { ["family"] = new() { Flags = new Dictionary<string, bool> { ["takenToKeep"] = true } } } } };
		var nobody = new Condition { Other = new CharacterCheck { Flags = new Dictionary<string, bool> { [KnightsHousehold] = true } } };
		var world = CreateWorld(true, Event("keep", OnUi("start"), [direct, set, SetWorldFlag()],
			people: new Dictionary<string, EventRole?> { ["family"] = new() { Who = InHousehold(true), All = true }, ["nobody"] = new() { Who = nobody, All = true } }));

		world.ReportUiUsed("start");
		var run = world.EventRuns.Single();
		var family = run.Groups["family"];
		Assert.That(family, Is.EquivalentTo(world.Player.Family.Members.Where(x => x != world.Player)).And.Count.GreaterThan(1));
		Assert.That(run.Groups["nobody"], Is.Empty, "an empty group role doesn't stop the event firing");
		Assert.That(family.Select(x => x.Current?.Run), Has.All.SameAs(run));

		foreach (var member in family.Skip(1))
			member.SetFlag("released", true);
		world.AdvanceTime(world.GameData.Calendar.CreateTimeOffset(0, 0, 1));
		Assert.That(world.State.Properties.GetFlag(KnightArrived), Is.False);
		Assert.That(family.Select(x => x.Traits.Values.GetValueOrDefault("takenToKeep")), Is.All.Null);

		family[0].SetFlag("released", true);
		world.AdvanceTime(world.GameData.Calendar.CreateTimeOffset(0, 0, 1));
		Assert.That(world.State.Properties.GetFlag(KnightArrived), Is.True);
		Assert.That(family.Select(x => x.Traits.Values.GetValueOrDefault("takenToKeep")), Is.All.True);
	}

	[Test]
	public void SomeoneWaitingForAConditionCarriesOnOnceItsMet()
	{
		var direct = new Step { Kind = StepKind.Direct, Role = "teacher", Waits = true, Steps = [new Step { Kind = StepKind.Wait, Until = WorldFlag() }] };
		var tribute = new Step { Kind = StepKind.Set, Set = new StepSet { World = new PropertyChanges { Numbers = new Dictionary<string, int> { ["tribute"] = 3 } } } };
		var world = CreateWorld(true, Event("keep", OnUi("start"), [direct, tribute], people: Teacher()), Event("arrive", OnUi("arrive"), [SetWorldFlag()], EventSubject.World));

		world.ReportUiUsed("start");
		world.AdvanceTime(world.GameData.Calendar.CreateTimeOffset(0, 3, 0));
		Assert.That(world.State.Properties.GetNumber("tribute"), Is.Zero);
		world.ReportUiUsed("arrive");
		Assert.That(world.State.Properties.GetNumber("tribute"), Is.EqualTo(3));
	}

	[Test]
	public void AnEventForEachPersonFiresOnceForEach()
	{
		var taken = new Condition { Self = new CharacterCheck { Flags = new Dictionary<string, bool> { ["takenToKeep"] = true } } };
		var release = new Step { Kind = StepKind.Set, Set = new StepSet { Self = new PropertyChanges { Flags = new Dictionary<string, bool> { ["takenToKeep"] = false } } } };
		var world = CreateWorld(true, Event("release", new EventTrigger { When = taken }, [release], EventSubject.Trigger, repeat: EventRepeat.PerPerson));
		var person = world.Npcs[0];

		person.SetFlag("takenToKeep", true);
		world.AdvanceTime(world.GameData.Calendar.CreateTimeOffset(0, 0, 1));
		Assert.That(person.Traits.Values.GetValueOrDefault("takenToKeep"), Is.Null);
		person.SetFlag("takenToKeep", true);
		world.AdvanceTime(world.GameData.Calendar.CreateTimeOffset(0, 0, 1));
		Assert.That(person.Traits.Values.GetValueOrDefault("takenToKeep"), Is.True);
		Assert.That(world.State.Events["release"].FiredFor, Is.EquivalentTo(new[] { person }));
	}

	[Test]
	public void SetStepsChangeTheHouseholdAndNeeds()
	{
		var set = new Step
		{
			Kind = StepKind.Set,
			Set = new StepSet
			{
				Self = new PropertyChanges { Needs = new Dictionary<string, NeedChange?> { ["hunger"] = new() { Value = 80 }, ["water"] = new() { Done = 1 }, ["fatigue"] = new() { Level = "tired" } } },
				Household = new PropertyChanges { Flags = new Dictionary<string, bool> { ["takenToKeep"] = true } },
			},
		};
		var world = CreateWorld(true, Event("set", OnUi("start"), [set]));
		var player = world.Player;
		var needs = world.GameData.Schedules.Needs;

		world.ReportUiUsed("start");
		Assert.That(player.GetLevel(needs.Single(x => x.Id == "hunger")), Is.EqualTo(80).Within(0.01));
		Assert.That(player.GetLevel(needs.Single(x => x.Id == "fatigue")), Is.EqualTo(50).Within(0.01));
		Assert.That(player.Family.Members.Select(x => x.GetProgress(needs.Single(need => need.Id == "water"))), Is.EqualTo(player.Family.Members.Select(x => x == player ? 1L : 0L)));
		Assert.That(player.Family.Members.Where(x => x != player).Select(x => x.Traits.Values.GetValueOrDefault("takenToKeep")), Is.All.True);
		Assert.That(player.Traits.Values.GetValueOrDefault("takenToKeep"), Is.Null);
	}

	[Test]
	public void SkippingTheTutorialPassesItsEvents()
	{
		var onSkip = new Step[] { SetWorldFlag(), new() { Kind = StepKind.Reveal, Ui = ["map"] } };
		var lesson = Event("lesson", OnUi("start"), [new Step { Kind = StepKind.Gate, Delay = new DurationRange { Minimum = 60, Maximum = 60 } }], EventSubject.World, kind: EventKind.Tutorial, onSkip: onSkip);
		var later = Event("later", OnUi("later"), [new Step { Kind = StepKind.Reveal, Ui = ["map"] }], EventSubject.World, kind: EventKind.Tutorial);
		var world = CreateWorld(true, lesson, later);

		world.ReportUiUsed("start");
		Assert.That(world.EventRuns, Has.Count.EqualTo(1));
		world.SkipTutorial();
		Assert.That(world.EventRuns, Is.Empty);
		Assert.That((world.State.Properties.GetFlag(KnightArrived), world.State.IsTutorialSkipped, world.IsRevealed("anything")), Is.EqualTo((true, true, true)));

		world.ReportUiUsed("later");
		Assert.That(world.State.Events["later"].HasFired, Is.False);
	}

	[Test]
	public void ANewGameCanStartWithTheTutorialSkipped()
	{
		var gameData = CreateGameData(withSchedules: true);
		gameData.Schedules.Events = [Event("lesson", OnDay(1), [SetWorldFlag()], EventSubject.World, kind: EventKind.Tutorial)];
		var world = GameWorld.CreateNewGame(gameData, CreatePlayerTraits(gameData), new Random(0), isTutorialSkipped: true);

		Assert.That((world.State.IsTutorialSkipped, world.State.Properties.GetFlag(KnightArrived)), Is.EqualTo((true, false)));
	}

	[Test]
	public void ATimeOfDayTriggersAtThatMinute()
	{
		var trigger = new EventTrigger { When = new Condition { World = new WorldCheck { Time = new TimeRange { Start = (13 * 60) + 37, End = (13 * 60) + 38 } } } };
		var world = CreateWorld(true, Event("noon", trigger, [new Step { Kind = StepKind.Gate, Delay = new DurationRange { Minimum = 600, Maximum = 600 } }], EventSubject.World));

		var calendar = world.GameData.Calendar;
		var target = calendar.AddMinutes(calendar.GetStartOfDay(world.Time), 14 * 60);
		world.AdvanceTime((target > world.Time ? target : calendar.AddMinutes(target, 24 * 60)) - world.Time);
		var parts = calendar.GetParts(world.EventRuns.Single().Started);
		Assert.That((parts.Hour, parts.Minute), Is.EqualTo((13, 37)));
	}

	[Test]
	public void FinishingANeedsStepsIsSomethingEventsWaitFor()
	{
		var taken = new Step { Kind = StepKind.Set, Set = new StepSet { Self = new PropertyChanges { Flags = new Dictionary<string, bool> { ["takenToKeep"] = true } } } };
		var world = CreateWorld(true, Event("fed", new EventTrigger { On = new EventHappening { Finished = "hunger" } }, [taken], EventSubject.Trigger, repeat: EventRepeat.PerPerson));

		world.AdvanceTime(world.GameData.Calendar.CreateTimeOffset(1, 0, 0));
		Assert.That(world.People.Count(x => x.Traits.Values.GetValueOrDefault("takenToKeep") is true), Is.EqualTo(world.State.Events["fed"].FiredFor.Count).And.GreaterThan(0));
	}

	[Test]
	public void RunningEventsAreSaved()
	{
		var direct = new Step { Kind = StepKind.Direct, Role = "teacher", Waits = true, Steps = [new Step { Kind = StepKind.Wait, Minutes = Amount(30) }] };
		var hint = new Step { Kind = StepKind.Hint, Text = Text("Open the map."), Ui = ["map"] };
		var gate = new Step { Kind = StepKind.Gate, On = new EventHappening { UsedUi = "map" } };
		var world = CreateWorld(false,
			Event("teach", OnUi("start"), [hint, direct, gate, SetWorldFlag()], people: Teacher()),
			Event("remind", OnUi("start"), [new Step { Kind = StepKind.Reveal, Ui = ["status"] }], EventSubject.World, repeat: EventRepeat.Again, after: 60));
		world.ReportUiUsed("start");

		var loaded = SaveAndLoad(world);
		var run = loaded.EventRuns.Single();
		Assert.That((run.Event.Id, run.Subject, run.Sequence.Step, run.Hints), Is.EqualTo(("teach", loaded.Player, 1, new[] { 0 })));
		var teacher = run.Roles["teacher"];
		Assert.That(teacher.Current?.Run, Is.EqualTo(run));
		Assert.That(loaded.GetHints().Single().Text, Is.EqualTo("Open the map."));
		Assert.That(loaded.IsRevealed("status"), Is.True);
		Assert.That(loaded.State.Events["remind"].Cooldowns, Has.Count.EqualTo(1));

		loaded.AdvanceTime(loaded.GameData.Calendar.CreateTimeOffset(0, 0, 40));
		loaded.ReportUiUsed("map");
		Assert.That(loaded.State.Properties.GetFlag(KnightArrived), Is.True);
	}

	[Test]
	public async Task AnEventThatStartsWhileThePlayerWalksStartsWhereTheyArriveAsync()
	{
		// The event comes as the walk ends, while the player is still where they set out from.
		var started = CreateWorld(false);
		var parts = started.GameData.Calendar.GetParts(started.Time);
		var minute = (parts.Hour * 60) + parts.Minute + 1;
		var narrate = new Step { Kind = StepKind.Narrate, Text = Text("On the way.") };
		var trigger = new EventTrigger { When = new Condition { World = new WorldCheck { Time = new TimeRange { Start = minute, End = minute + 1 } } } };
		var world = CreateWorld(false, Event("walking", trigger, [narrate, SetWorldFlag()]));
		var player = world.Player;
		var to = player.Location.Connections[0];
		Assert.That(world.GameData.Calendar.GetTotalMinutes(world.GetTravelTime(player.Location, to)), Is.GreaterThanOrEqualTo(1));

		// It isn't given up as though they'd left, and is told once they're there.
		Assert.That(await world.WalkPlayerToAsync(to), Is.True);
		Assert.That((player.Location, world.GetNarration()?.Text), Is.EqualTo((to, "On the way.")));
		await world.ContinueNarrationAsync();
		Assert.That(world.State.Properties.GetFlag(KnightArrived), Is.True);
	}

	[Test]
	public async Task NarrationWaitingForThePlayerIsSavedAsync()
	{
		var narrate = new Step { Kind = StepKind.Narrate, Text = Text("You wake."), Minutes = Amount(10) };
		var world = CreateWorld(false, Event("wake", OnUi("start"), [narrate, SetWorldFlag()]));
		world.ReportUiUsed("start");

		var loaded = SaveAndLoad(world);
		Assert.That(loaded.GetNarration(), Is.EqualTo(new EventNarration("You wake.", IsThought: false)));
		await loaded.ContinueNarrationAsync();
		Assert.That(loaded.State.Properties.GetFlag(KnightArrived), Is.True);
	}

	[Test]
	public async Task TheStoryShowsTheParagraphBeforeAndIsLoggedAsync()
	{
		var thought = new Step { Kind = StepKind.Narrate, Text = Text("Time to get up."), Thought = true };
		var choose = new Step { Kind = StepKind.Choose, Options = [Option("Get up"), Option("Sleep in")] };
		var narrate = new Step { Kind = StepKind.Narrate, Text = Text("The house is cold.") };
		var world = CreateWorld(false, Event("wake", OnUi("start"), [thought, choose, narrate, SetWorldFlag()]));
		world.ReportUiUsed("start");

		var story = world.GetEventStory()!;
		Assert.That((story.Previous, story.Current, story.Options), Is.EqualTo(((EventStoryParagraph?) null, new EventStoryParagraph("Time to get up.", EventStoryKind.Thought), Array.Empty<StepOption>())));

		await world.ContinueNarrationAsync();
		story = world.GetEventStory()!;
		Assert.That((story.Previous, story.Current), Is.EqualTo((new EventStoryParagraph("Time to get up.", EventStoryKind.Thought), (EventStoryParagraph?) null)));
		Assert.That(story.Options.Select(x => x.Player?.Title), Is.EqualTo(new[] { "Get up", "Sleep in" }));

		await world.ChoosePlayerOptionAsync(story.Sequence, story.Options[0]);
		story = world.GetEventStory()!;
		Assert.That((story.Previous, story.Current), Is.EqualTo((new EventStoryParagraph("Get up", EventStoryKind.Choice), new EventStoryParagraph("The house is cold.", EventStoryKind.Narration))));

		// The paragraph before and the log are saved.
		var loaded = SaveAndLoad(world);
		Assert.That(loaded.GetEventStory()?.Previous, Is.EqualTo(new EventStoryParagraph("Get up", EventStoryKind.Choice)));
		var told = loaded.EventLog.Entries.Where(x => x.Kind is LogEntryKind.Narrated or LogEntryKind.Chose).ToList();
		Assert.That(told.Select(x => (x.Kind, GameWorld.DescribeStory(x.EventStep!, x.Roles, x.Other).Text)), Is.EqualTo(new[]
		{
			(LogEntryKind.Narrated, "Time to get up."),
			(LogEntryKind.Chose, "Get up"),
		}));
	}

	[Test]
	public async Task TheParagraphBeforeIsForgottenAtAGateAsync()
	{
		var first = new Step { Kind = StepKind.Narrate, Text = Text("You wake.") };
		var gate = new Step { Kind = StepKind.Gate, On = new EventHappening { UsedUi = "map" } };
		var second = new Step { Kind = StepKind.Narrate, Text = Text("You look at the map.") };
		var world = CreateWorld(false, Event("wake", OnUi("start"), [first, gate, second]));
		world.ReportUiUsed("start");

		await world.ContinueNarrationAsync();
		world.ReportUiUsed("map");
		var story = world.GetEventStory()!;
		Assert.That((story.Previous, story.Current?.Text), Is.EqualTo(((EventStoryParagraph?) null, "You look at the map.")));
	}

	[Test]
	public void ANewGameWithoutTutorialEventsStartsWithTheTutorialSkipped()
	{
		var gameData = CreateGameData(withSchedules: true);
		var world = GameWorld.CreateNewGame(gameData, CreatePlayerTraits(gameData), new Random(0));
		Assert.That((world.State.IsTutorialSkipped, world.IsRevealed("map")), Is.EqualTo((true, true)));

		gameData.Schedules.Events = [Event("teach", OnUi("start"), [SetWorldFlag()], kind: EventKind.Tutorial)];
		world = GameWorld.CreateNewGame(gameData, CreatePlayerTraits(gameData), new Random(0));
		Assert.That((world.State.IsTutorialSkipped, world.IsRevealed("map")), Is.EqualTo((false, false)));
	}

	private const string KnightArrived = "knightArrived";

	// A character flag the test data has, standing in for being in the knight's household.
	private const string KnightsHousehold = "takenToKeep";

	private static StepOption Option(string title) => new() { Player = new StepOptionPlayer { Title = title } };

	/// <summary>
	/// A tutorial event that offers to skip the tutorial, as the introduction starts, setting the world flag when it's
	/// skipped.
	/// </summary>
	private static GameEvent SkipOffer()
	{
		var narrate = new Step { Kind = StepKind.Narrate, Text = Text("You wake.") };
		var skip = new StepOption { Player = new StepOptionPlayer { Title = "Skip" }, Steps = [new Step { Kind = StepKind.SkipTutorial }] };
		var choose = new Step { Kind = StepKind.Choose, Options = [skip, Option("Play")] };
		return Event("offer", OnUi("start"), [narrate, choose], kind: EventKind.Tutorial, onSkip: [SetWorldFlag()]);
	}

	private static GameWorld CreateWorld(bool isHeadless, params GameEvent[] events) => CreateWorld(isHeadless, 0, events);

	private static GameWorld CreateWorld(bool isHeadless, int seed, params GameEvent[] events)
	{
		var gameData = CreateGameData(withSchedules: true);
		gameData.Schedules.Events = events;
		var random = new Random(seed);
		var world = GameWorld.CreateFromTown(gameData, TownGenerator.Generate(gameData, CreatePlayerTraits(gameData), random), random);
		world.IsHeadless = isHeadless;
		return world;
	}

	private static GameWorld SaveAndLoad(GameWorld world)
	{
		var settings = new SaveSettings("Title", "", "", [], "");
		var json = SaveFile.Create(world, settings, DateTimeOffset.UnixEpoch).Serialize();
		var loaded = SaveFile.Deserialize(json).Load(world.GameData, settings.GameTitle, new Random(0));
		Assert.That(SaveFile.Create(loaded, settings, DateTimeOffset.UnixEpoch).Serialize(), Is.EqualTo(json));
		loaded.IsHeadless = world.IsHeadless;
		return loaded;
	}

	private static GameEvent Event(string id, EventTrigger trigger, IReadOnlyList<Step> steps, EventSubject subject = EventSubject.Player, EventRepeat repeat = EventRepeat.Once,
		int? after = null, IReadOnlyDictionary<string, EventRole?>? people = null, EventKind kind = EventKind.Story, IReadOnlyList<Step>? onSkip = null) =>
		new() { Id = id, Trigger = trigger, Steps = steps, Subject = subject, Repeat = repeat, After = after is { } minutes ? new Duration(minutes) : null, People = people, Kind = kind, OnSkip = onSkip };

	private static EventTrigger OnUi(string id) => new() { On = new EventHappening { UsedUi = id } };

	private static EventTrigger OnAsked(PlayerAskKind kind) => new() { On = new EventHappening { Asked = kind } };

	private static EventTrigger OnDay(int day) => new() { When = new Condition { World = new WorldCheck { Numbers = new Dictionary<string, NumberRange> { [Condition.GameDayNumber] = new() { Minimum = day } } } } };

	private static Condition WorldFlag() => new() { World = new WorldCheck { Flags = new Dictionary<string, bool> { [KnightArrived] = true } } };

	private static Step SetWorldFlag() => new() { Kind = StepKind.Set, Set = new StepSet { World = new PropertyChanges { Flags = new Dictionary<string, bool> { [KnightArrived] = true } } } };

	private static Dictionary<string, EventRole?> Teacher() => new() { ["teacher"] = new() { Who = InHousehold(true) } };
}
