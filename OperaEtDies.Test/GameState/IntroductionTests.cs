using OperaEtDies.Characters;
using OperaEtDies.Data;
using OperaEtDies.GameState;
using GoldenAnvil.Utility.Calendar;

namespace OperaEtDies.Test.GameState;

/// <summary>
/// The introduction in the shipped data (SubCorona's Tutorial.json): what a new game opens with, and skipping it.
/// </summary>
[TestFixture]
public sealed class IntroductionTests
{
	[Test]
	public async Task ANewGameOpensWithTheOfferToSkipTheIntroductionAsync()
	{
		foreach (var isSkipping in new[] { false, true })
		{
			var world = CreateWorld(0);
			Assert.That((world.GetNarration() is not null, world.IsPlayerAsked), Is.EqualTo((true, true)));

			await world.ContinueNarrationAsync();
			var story = world.GetEventStory()!;
			Assert.That(story.Options.Select(x => x.Player?.Title), Is.EqualTo(new[] { "Play the introduction", "Skip the introduction" }));

			await world.ChoosePlayerOptionAsync(story.Sequence, story.Options[isSkipping ? 1 : 0]);
			Assert.That((world.State.IsTutorialSkipped, world.State.Properties.GetFlag(TutorialSkipped), world.IsRevealed(UiParts.Map)), Is.EqualTo((isSkipping, isSkipping, isSkipping)));
			Assert.That((world.State.Events["event_intro_start"].HasFinished, world.State.Properties.GetFlag(TutorialStarted)), Is.EqualTo((true, !isSkipping)));
		}
	}

	[Test]
	public void AGameStartedWithTheTutorialOffKnowsItWasSkipped()
	{
		var random = new Random(0);
		var world = GameWorld.CreateNewGame(s_gameData, CharacterRandomizer.CreateRandomPlayer(s_gameData, random), random, isTutorialSkipped: true);
		Assert.That((world.GetNarration(), world.State.Properties.GetFlag(TutorialSkipped)), Is.EqualTo(((EventNarration?) null, true)));
	}

	[Test]
	public void NewGamesStartInTheFirstWeekOfSpring()
	{
		for (var seed = 0; seed < 5; seed++)
		{
			var world = CreateWorld(seed);
			var calendar = world.GameData.Calendar;
			Assert.That((calendar.GetSeason(world.Time).Id, calendar.GetWeek(world.Time).Id, calendar.GetDayOfWeek(world.Time).Id), Is.EqualTo(("season_spring", "week_early", "day_oneday")), $"Seed {seed}");
		}
	}

	[Test]
	public async Task ThePlayerIsLeftToChangeOutOfTheirNightClothesAfterTheOfferAsync()
	{
		foreach (var isSkipping in new[] { false, true })
		{
			var world = await PlayIntroductionAsync(0, isSkipping);
			var player = world.Player;
			Assert.That(ClothingRules.IsWearingClothesOf(player, OutfitKind.Night), Is.True);

			// Changing out of them, the last of waking up, is on hold, theirs to take up rather than done for them.
			var waking = player.Sequences.Single(x => x.Need?.Id == "need_fatigue");
			Assert.That((waking.CurrentStep?.Kind, waking.IsCarriedOut, waking.Takeover), Is.EqualTo(((StepKind?) StepKind.Undress, false, StepTakeover.None)));
			Assert.That(world.GetNarration() is not null, Is.EqualTo(!isSkipping));
		}
	}

	[Test]
	public async Task TheMorningTeachesDressingTheSpouseTheLogAndHungerAsync()
	{
		for (var seed = 0; seed < 4; seed++)
		{
			var world = await PlayIntroductionAsync(seed, isSkipping: false);
			var player = world.Player;
			var spouse = world.GetCast("spouse")!;
			var message = $"Seed {seed}";

			// Waking: a look around while the spouse gets up and is kept at home, then dressing, a step at a time. The spouse is
			// named by how they're related to the player and their first name, as people the player can see.
			var firstName = spouse.FormatPlaceholder("firstName");
			var narration = world.GetNarration()!;
			Assert.That(narration, Is.EqualTo(new EventNarration($"Same beams, same draught under the door, same crack in the shutter I keep meaning to see to. My {spouse.PlayerRelation}, {firstName}, is up too, moving about in the half-dark.", IsThought: true)), message);
			Assert.That(narration.Parts!.Where(x => x.Person is not null).Select(x => (x.Text, x.Person)), Is.EqualTo(new[] { (spouse.PlayerRelation, spouse), (firstName, spouse) }), message);
			Assert.That(spouse.Current?.Source, Is.InstanceOf<DirectedSteps>(), message);
			var start = world.Time;
			await world.ContinueNarrationAsync();
			Assert.That(world.Time, Is.EqualTo(start), message);

			// Hints come one at a time, each asking the player to do something (or explaining, which the player closes).
			AssertHint(world, UiParts.Examine, isClosed: false, message);
			world.ReportUiUsed(UiParts.Examine);
			Assert.That((world.GetNarration()?.Text, world.GetHints().Count, world.IsRevealed(UiParts.Wardrobe), world.IsRevealed(UiParts.Steps)), Is.EqualTo(("Time I was dressed.", 0, false, false)), message);
			await world.ContinueNarrationAsync();

			// The player's steps, with what's left of waking, are only shown once it's time to dress.
			Assert.That((world.IsRevealed(UiParts.Wardrobe), world.IsRevealed(UiParts.Steps)), Is.EqualTo((true, true)), message);
			AssertHint(world, UiParts.Wardrobe, isClosed: false, message);
			world.ReportUiUsed(UiParts.Wardrobe);
			AssertHint(world, UiParts.OutfitEveryday, isClosed: false, message);
			var wornBefore = player.Clothing.Pieces.ToList();
			world.PlayerChangeInto(player.GetOutfits(OutfitKind.Everyday).First());
			world.ReportUiUsed(UiParts.Outfits);
			world.ReportUiUsed(UiParts.OutfitEveryday);
			AssertHint(world, UiParts.CloseSheet, isClosed: false, message);
			await world.FinishPlayerChangingAsync(wornBefore);
			Assert.That(GetFlag(world, "lessonWakingDone"), Is.False, message);
			world.ReportUiUsed(UiParts.CloseSheet);
			Assert.That((ClothingRules.IsWearingClothesOf(player, OutfitKind.Night), GetFlag(world, "lessonWakingDone")), Is.EqualTo((false, true)), message);
			Assert.That(player.Sequences.Any(x => x.Need?.Id == "need_fatigue"), Is.False, message);

			// The household member: the spouse, kept at home, will talk. The hints point at the spouse's own talk button and
			// name, and using someone else's doesn't count.
			Assert.That(world.GetNarration()?.IsThought, Is.True, message);
			await world.ContinueNarrationAsync();
			Assert.That(world.IsRevealed(UiParts.Character), Is.False, message);
			AssertHint(world, UiParts.Talk, isClosed: false, message, spouse);
			Assert.That((world.IsTooBusyToTalk(spouse), spouse.Current?.Source is DirectedSteps), Is.EqualTo((false, true)), message);
			world.ReportUiUsed(UiParts.Talk);
			AssertHint(world, UiParts.Talk, isClosed: false, message, spouse);
			Assert.That(await world.TalkToAsync(spouse, 5), Is.Not.Null, message);
			world.ReportUiUsed(UiParts.Talk, spouse);
			AssertHint(world, UiParts.Chat, isClosed: false, message);
			world.ReportUiUsed(UiParts.Chat);
			AssertHint(world, UiParts.EndConversation, isClosed: false, message);
			world.ReportUiUsed(UiParts.EndConversation);
			Assert.That(world.IsRevealed(UiParts.Character), Is.True, message);
			AssertHint(world, UiParts.PersonSheet, isClosed: false, message, spouse);
			world.ReportUiUsed(UiParts.PersonSheet, spouse);
			AssertHint(world, UiParts.CloseSheet, isClosed: false, message);
			world.ReportUiUsed(UiParts.CloseSheet);
			AssertHint(world, UiParts.Character, isClosed: false, message);
			world.ReportUiUsed(UiParts.Character);
			AssertHint(world, UiParts.CloseSheet, isClosed: false, message);
			Assert.That(GetFlag(world, "lessonHouseholdDone"), Is.False, message);
			world.ReportUiUsed(UiParts.CloseSheet);
			Assert.That(GetFlag(world, "lessonHouseholdDone"), Is.True, message);

			// The log and the shortcuts.
			Assert.That(world.GetNarration()?.IsThought, Is.True, message);
			await world.ContinueNarrationAsync();
			Assert.That((world.IsRevealed(UiParts.Log), world.IsRevealed(UiParts.Start), world.IsRevealed(UiParts.Needs)), Is.EqualTo((true, false, false)), message);
			AssertHint(world, UiParts.Log, isClosed: true, message);
			world.CloseHint(world.GetHints().Single());
			AssertHint(world, UiParts.Character, isClosed: true, message);
			world.CloseHint(world.GetHints().Single());
			Assert.That(GetFlag(world, "lessonLogDone"), Is.True, message);

			// Hunger: the player woke hungry, so it comes now, with breakfast, and then doing the steps, eating to the end,
			// and then Start, as another way to begin things.
			Assert.That(world.GetNarration()?.IsThought, Is.True, message);
			await world.ContinueNarrationAsync();
			Assert.That((world.IsRevealed(UiParts.Needs), world.IsRevealed(UiParts.ForNeed("need_hunger")), world.IsRevealed(UiParts.Map)), Is.EqualTo((true, true, false)), message);
			AssertHint(world, UiParts.ForNeed("need_hunger"), isClosed: false, message);
			world.ReportUiUsed(UiParts.ForNeed("need_hunger"));
			AssertHint(world, UiParts.Steps, isClosed: false, message);
			world.ReportUiUsed(UiParts.Steps);
			AssertHint(world, UiParts.Steps, isClosed: false, message);
			Assert.That(world.IsRevealed(UiParts.Start), Is.False, message);
			await world.StartPlayerStepsAsync(GetNeed("need_hunger"), isAutomatic: true);
			Assert.That(world.IsRevealed(UiParts.Start), Is.True, message);
			AssertHint(world, UiParts.Start, isClosed: false, message);
			world.ReportUiUsed(UiParts.Start);
			AssertHint(world, UiParts.CloseSheet, isClosed: false, message);
			Assert.That(GetFlag(world, "lessonHungerDone"), Is.False, message);
			world.ReportUiUsed(UiParts.CloseSheet);
			Assert.That(GetFlag(world, "lessonHungerDone"), Is.True, message);

			// Time comes right after breakfast, ahead of the chores, which wait their turn: the clock, the bells, and waiting,
			// all explained.
			Assert.That((world.GetNarration()?.IsThought, world.EventRuns.Any(x => x.Event.Id == "event_lesson_chores")), Is.EqualTo(((bool?) true, false)), message);
			Assert.That(GetFlag(world, LessonUnderway), Is.True, message);
			await world.ContinueNarrationAsync();
			Assert.That((world.IsRevealed(UiParts.Clock), world.IsRevealed(UiParts.Wait)), Is.EqualTo((true, true)), message);
			foreach (var ui in new[] { UiParts.Clock, UiParts.Log, UiParts.Wait })
			{
				AssertHint(world, ui, isClosed: true, message);
				world.CloseHint(world.GetHints().Single());
			}

			Assert.That(GetFlag(world, "lessonTimeDone"), Is.True, message);

			// Fetching water comes next (see FetchingWaterIsKeptForThePlayerAndTaughtABeatAtATimeAsync).
			Assert.That((world.GetNarration()?.IsThought, world.EventRuns.Any(x => x.Event.Id == "event_lesson_chores"), GetFlag(world, LessonUnderway)), Is.EqualTo(((bool?) true, true, true)), message);
			world.PassEvent(GetEvent("event_lesson_chores"));
			Assert.That(world.EventRuns.Any(x => x.Event.Id == "event_lesson_work"), Is.True, message);
			world.PassEvent(GetEvent("event_lesson_work"));

			// The spouse stays at home until the player leaves.
			Assert.That((spouse.Location, spouse.Current?.Source is DirectedSteps), Is.EqualTo((player.Home, true)), message);
			Assert.That(await world.WalkPlayerToAsync(player.Home.Connections[0]), Is.True, message);
			Assert.That(spouse.Sequences.Any(x => x.Run is not null), Is.False, message);
			Assert.That(world.EventRuns.Select(x => x.Event.Id), Is.EqualTo(new[] { "event_intro_waterKept", "event_intro_supperKept" }), message);
		}
	}

	[Test]
	public async Task FetchingWaterIsKeptForThePlayerAndTaughtABeatAtATimeAsync()
	{
		var water = GetNeed("need_water");
		for (var seed = 0; seed < 4; seed++)
		{
			var message = $"Seed {seed}";
			var world = await PlayPastTheMorningAsync(seed);
			var player = world.Player;
			var household = player.Family.Members.Where(x => x != player).ToList();

			// The rest of the household leaves the water to the player.
			Assert.That(household.Select(x => (((IConditionSubject) x).GetFlag(WaterKept), Scheduler.HasNeed(x, water))), Is.All.EqualTo((true, false)), message);
			Assert.That(Scheduler.HasNeed(player, water), Is.True, message);

			// Chores come once breakfast is over and the hunger lesson is done.
			Assert.That(world.GetNarration()?.IsThought, Is.True, message);
			await world.ContinueNarrationAsync();
			Assert.That(new[] { UiParts.Household, UiParts.ForChore("need_water"), UiParts.Status, UiParts.Inventory }.Select(world.IsRevealed), Is.EqualTo(new[] { true, true, true, false }), message);
			AssertHint(world, UiParts.Household, isClosed: true, message);
			world.CloseHint(world.GetHints().Single());
			AssertHint(world, UiParts.Status, isClosed: false, message);
			world.ReportUiUsed(UiParts.Status);
			AssertHint(world, UiParts.CloseSheet, isClosed: false, message);
			world.ReportUiUsed(UiParts.CloseSheet);
			AssertHint(world, UiParts.ForChore("need_water"), isClosed: false, message);
			var sequence = world.StartPlayerSteps(water);
			world.ReportUiUsed(UiParts.Household);
			world.ReportUiUsed(UiParts.ForChore("need_water"));
			Assert.That(GetFlag(world, "lessonChoresDone"), Is.True, message);

			// Setting out: the bucket, the destination the steps chose, the map, and the way there.
			await world.UpdatePlayerStepsAsync();
			Assert.That((sequence.Bundles.ContainsKey("bucket"), world.GetNarration()?.IsThought), Is.EqualTo((true, (bool?) true)), message);
			await world.ContinueNarrationAsync();
			Assert.That((world.IsRevealed(UiParts.Inventory), world.IsRevealed(UiParts.Destination)), Is.EqualTo((true, false)), message);
			AssertHint(world, UiParts.Inventory, isClosed: false, message);
			world.ReportUiUsed(UiParts.Inventory);
			AssertHint(world, UiParts.CloseSheet, isClosed: false, message);
			world.ReportUiUsed(UiParts.CloseSheet);
			Assert.That(new[] { UiParts.Destination, UiParts.Map, UiParts.MiniMap }.Select(world.IsRevealed), Is.All.True, message);
			var well = player.Destination;
			Assert.That((well?.Template as QuarterTemplate)?.Kind, Is.AnyOf("well", "riverside"), message);
			AssertHint(world, UiParts.Destination, isClosed: true, message);
			world.CloseHint(world.GetHints().Single());
			AssertHint(world, UiParts.Map, isClosed: false, message);
			world.ReportUiUsed(UiParts.Map);
			AssertHint(world, UiParts.CloseSheet, isClosed: false, message);
			world.ReportUiUsed(UiParts.CloseSheet);
			// The hints point at the exit the arrow marks, at home and on the way.
			Assert.That(new[] { UiParts.Places, UiParts.Paths }.Select(world.IsRevealed), Is.All.True, message);
			AssertHint(world, UiParts.Way, isClosed: false, message);
			Assert.That(await world.WalkPlayerToAsync(world.GetPlayerWayToDestination()!), Is.True, message);
			if (player.Location != well)
				AssertHint(world, UiParts.Way, isClosed: false, message);
			while (player.Location != well)
				Assert.That(await world.WalkPlayerToAsync(world.GetPlayerWayToDestination()!), Is.True, message);
			Assert.That(GetFlag(world, "lessonSettingOutDone"), Is.True, message);

			// At the water: fetching it, carrying it home, and putting it away.
			Assert.That(world.GetNarration()?.IsThought, Is.True, message);
			await world.ContinueNarrationAsync();
			AssertHint(world, UiParts.Steps, isClosed: false, message);
			await world.DoPlayerStepAsync(sequence);
			Assert.That((sequence.Bundles.ContainsKey("water"), world.GetNarration()?.IsThought), Is.EqualTo((true, (bool?) true)), message);
			await world.ContinueNarrationAsync();
			Assert.That(player.Destination, Is.EqualTo(player.Home), message);
			AssertHint(world, UiParts.Destination, isClosed: true, message);
			world.CloseHint(world.GetHints().Single());
			AssertHint(world, UiParts.Way, isClosed: false, message);
			while (player.Location != player.Home)
				Assert.That(await world.WalkPlayerToAsync(world.GetPlayerWayToDestination()!), Is.True, message);
			await world.UpdatePlayerStepsAsync();
			AssertHint(world, UiParts.Steps, isClosed: false, message);
			await world.DoPlayerStepAsync(sequence);
			Assert.That(player.Sequences.Contains(sequence), Is.False, message);
			AssertHint(world, UiParts.Household, isClosed: true, message);
			world.CloseHint(world.GetHints().Single());
			Assert.That(GetFlag(world, "lessonWaterDone"), Is.True, message);

			// The household goes back to fetching their own.
			Assert.That(household.Select(x => (((IConditionSubject) x).GetFlag(WaterKept), Scheduler.HasNeed(x, water))), Is.All.EqualTo((false, true)), message);

			// The water lessons let the next one have its turn.
			Assert.That(GetFlag(world, LessonUnderway), Is.True, message);
			Assert.That(world.EventRuns.Select(x => x.Event.Id), Is.EqualTo(new[] { "event_intro_supperKept", "event_lesson_work" }), message);
		}
	}

	[Test]
	public async Task TheOtherLessonsWaitForTheWaterAndGoOnIfItsNeverStartedAsync()
	{
		var world = await PlayPastTheMorningAsync(0);
		await world.ContinueNarrationAsync();
		world.CloseHint(world.GetHints().Single());
		world.ReportUiUsed(UiParts.Status);
		world.ReportUiUsed(UiParts.CloseSheet);

		// The player clicks Fetching water, but never takes up the bucket. The work lesson, due now, waits meanwhile.
		world.ReportUiUsed(UiParts.ForChore("need_water"));
		Assert.That((GetFlag(world, "lessonChoresDone"), GetFlag(world, LessonUnderway)), Is.EqualTo((true, true)));
		var start = world.Time;
		await AdvanceUntilAsync(world, world.GameData.Calendar.AddMinutes(start, 115), isStoppingForNarration: false);
		Assert.That((world.EventRuns.Any(x => x.Event.Id == "event_lesson_chores"), world.EventRuns.Any(x => x.Event.Id == "event_lesson_work")), Is.EqualTo((true, false)));

		// After two hours, the chores lesson gives up the rest of the water, and work has its turn.
		await AdvanceUntilNarrationAsync(world, 1);
		Assert.That(world.Time <= world.GameData.Calendar.AddMinutes(start, 125), Is.True);
		Assert.That(new[] { "lessonSettingOutDone", "lessonWaterDone", LessonUnderway }.Select(x => GetFlag(world, x)), Is.EqualTo(new[] { true, true, true }));
		Assert.That((world.EventRuns.Any(x => x.Event.Id == "event_lesson_chores"), world.EventRuns.Any(x => x.Event.Id == "event_lesson_work")), Is.EqualTo((false, true)));
		Assert.That(world.GetNarration()?.Text, Is.EqualTo("And the day's work won't do itself."));
	}

	[Test]
	public async Task TheRestOfDayOneTeachesWorkSocializingAndSleepAsync()
	{
		var work = GetNeed("need_work");
		var socializing = GetNeed("need_socializing");
		var fatigue = GetNeed("need_fatigue");
		for (var seed = 0; seed < 4; seed++)
		{
			var message = $"Seed {seed}";
			var world = await PlayPastTheWaterAsync(seed);
			var player = world.Player;

			// Work: Work in Concerns, then the work clothes, changed into at home with the day clothes carried, so the work can go
			// on away from home (they could be taken along, for work that has the player change there). It waits for work's
			// hours, if the player got through the morning before six.
			await AdvanceUntilNarrationAsync(world, 1);
			Assert.That(world.GetNarration()?.Text, Is.EqualTo("And the day's work won't do itself."), message);
			await world.ContinueNarrationAsync();
			Assert.That((world.IsRevealed(UiParts.Work), world.IsRevealed(UiParts.Inventory)), Is.EqualTo((true, true)), message);
			AssertHint(world, UiParts.Work, isClosed: false, message);
			var working = world.StartPlayerSteps(work);
			world.ReportUiUsed(UiParts.Work);
			Assert.That(player.Location, Is.EqualTo(player.Home), message);
			AssertHint(world, UiParts.Wardrobe, isClosed: false, message);
			var wornBefore = player.Clothing.Pieces.ToList();
			world.PlayerChangeInto(player.GetOutfits(OutfitKind.Work).First(), isCarried: true);
			world.ReportUiUsed(UiParts.Outfits);
			AssertHint(world, UiParts.Wardrobe, isClosed: false, message);
			await world.FinishPlayerChangingAsync(wornBefore);
			world.ReportUiUsed(UiParts.CloseSheet);
			Assert.That(ClothingRules.IsWearingClothesOf(player, OutfitKind.Work), Is.True, message);

			// How the day's work is measured, then the way to work, if it's elsewhere, and once the player is there, the button
			// in the steps, whatever the work.
			AssertHint(world, UiParts.Work, isClosed: true, message);
			world.CloseHint(world.GetHints().Single());
			if (player.Location != player.Workplace)
			{
				AssertHint(world, UiParts.Way, isClosed: false, message);
				await WalkToDestinationAsync(world, message);
				Assert.That(player.Location, Is.EqualTo(player.Workplace), message);
			}
			AssertHint(world, UiParts.Steps, isClosed: true, message);
			world.CloseHint(world.GetHints().Single());

			// After the first stretch of work, the player is asked to keep going, which the lesson ends on.
			AssertHint(world, UiParts.KeepGoing, isClosed: false, message);
			for (var tries = 0; tries < 20 && player.Sequences.Contains(working) && !world.IsAskingPlayerToKeepGoing(working); tries++)
			{
				await world.DoPlayerStepsAutomaticallyAsync(working);
				await DeclineAsync(world);
			}
			Assert.That(world.IsAskingPlayerToKeepGoing(working), Is.True, message);
			world.ReportUiUsed(UiParts.KeepGoing);
			Assert.That((GetFlag(world, "lessonWorkDone"), GetFlag(world, LessonUnderway)), Is.EqualTo((true, false)), message);

			// Socializing: late in the morning, the best friend and a witness are sent to the square, where they chat, and the
			// friend tells the witness they're off home. At noon, the player is lonely.
			var friend = world.GetCast("bestFriend")!;
			player.Sequences.ToList().ForEach(x => world.StopPlayerSteps(x));
			await AdvanceUntilNarrationAsync(world, 12);
			var calendar = world.GameData.Calendar;
			Assert.That((world.GetNarration()?.Text, calendar.GetParts(world.Time).Hour), Is.EqualTo(($"Hardly a word with anyone outside the house all morning. I could do with {friend.FormatPlaceholder("firstName")}'s company.", 12)), message);
			Assert.That(player.GetLevel(socializing), Is.GreaterThanOrEqualTo(50), message);
			var witness = world.EventRuns.Single(x => x.Event.Id == "event_lesson_socializing").Roles["witness"];
			var square = witness.Location;
			Assert.That((square.QuarterKind, friend.Location == square), Is.EqualTo(("square", false)), message);
			Assert.That(friend.Current?.Source, Is.InstanceOf<DirectedSteps>(), message);
			await world.ContinueNarrationAsync();
			Assert.That((world.IsRevealed(UiParts.ForNeed("need_socializing")), world.IsRevealed(UiParts.Villagers)), Is.EqualTo((true, true)), message);
			AssertHint(world, UiParts.ForNeed("need_socializing"), isClosed: true, message);
			world.CloseHint(world.GetHints().Single());
			foreach (var ui in new[] { UiParts.Character, UiParts.CloseSheet })
			{
				AssertHint(world, ui, isClosed: false, message);
				world.ReportUiUsed(ui);
			}

			// The player heads for the square, where people gather.
			if (player.Location != square)
			{
				AssertHint(world, UiParts.GoTo, isClosed: false, message);
				Assert.That(world.GetHints().Single().Text, Does.Contain(square.Title), message);
				world.SetPlayerDestination(square);
				world.ReportUiUsed(UiParts.GoTo);
				AssertHint(world, UiParts.Way, isClosed: false, message);
				await WalkToDestinationAsync(world, message);
			}

			// The friend isn't there, but the witness is, and saw them leave for home.
			AssertHint(world, UiParts.Talk, isClosed: false, message, witness);
			Assert.That(await world.TalkToAsync(witness, 5), Is.Not.Null, message);
			world.ReportUiUsed(UiParts.Talk, witness);
			AssertHint(world, UiParts.AskAbout, isClosed: false, message);
			var answer = await world.AskAboutAsync(witness, friend);
			Assert.That((answer.Sighting?.Location, answer.Sighting?.Activity, answer.Sighting?.Plan?.Destination), Is.EqualTo(((Location?) square, (SightingActivity?) SightingActivity.Left, (Location?) friend.Home)), message);
			world.ReportUiUsed(UiParts.AskAbout, friend);
			AssertHint(world, UiParts.EndConversation, isClosed: false, message);
			world.ReportUiUsed(UiParts.EndConversation);
			Assert.That(GetFlag(world, "lessonAskedAbout"), Is.True, message);

			// On their way home: the villagers sheet, Head there beside the friend's family, closing it, and the way.
			foreach (var ui in new[] { UiParts.Villagers, UiParts.HeadThere, UiParts.CloseSheet })
			{
				AssertHint(world, ui, isClosed: false, message, ui == UiParts.HeadThere ? friend : null);
				if (ui == UiParts.HeadThere)
					world.SetPlayerDestination(friend.Home);
				world.ReportUiUsed(ui);
			}
			AssertHint(world, UiParts.Way, isClosed: false, message);
			await WalkToDestinationAsync(world, message);
			for (var minutes = 0; minutes < 60 && friend.Location != player.Location; minutes += 5)
				await world.AdvanceTimeAsync(calendar.CreateTimeOffset(0, 0, 5));
			Assert.That(witness.Sequences.Any(x => x.Run is not null), Is.False, message);
			AssertHint(world, UiParts.Talk, isClosed: false, message, friend);
			Assert.That(await world.TalkToAsync(friend, 5), Is.Not.Null, message);
			world.ReportUiUsed(UiParts.Talk, friend);
			AssertHint(world, UiParts.Chat, isClosed: false, message);
			var lonely = player.GetLevel(socializing);
			await world.SocializeAsync(friend);
			world.ReportUiUsed(UiParts.Chat);
			Assert.That(player.GetLevel(socializing), Is.LessThan(lonely - 20), message);
			AssertHint(world, UiParts.EndConversation, isClosed: false, message);
			world.ReportUiUsed(UiParts.EndConversation);
			AssertHint(world, UiParts.Follow, isClosed: true, message, friend);
			world.CloseHint(world.GetHints().Single());

			// The day's work isn't done, so the player is sent back to it.
			AssertHint(world, UiParts.Work, isClosed: true, message);
			world.CloseHint(world.GetHints().Single());
			Assert.That((GetFlag(world, "lessonSocializingDone"), GetFlag(world, LessonUnderway)), Is.EqualTo((true, false)), message);
			Assert.That(friend.Sequences.Any(x => x.Run is not null), Is.False, message);

			// Supper, from 17:00: the rest of the household has left it to the player, who cooks it at home.
			await AdvanceUntilNarrationAsync(world, 10);
			Assert.That((world.GetNarration()?.Text, calendar.GetParts(world.Time).Hour >= 17), Is.EqualTo(("Getting on for supper, and it's my turn at the pot tonight.", true)), message);
			await world.ContinueNarrationAsync();
			Assert.That(world.IsRevealed(UiParts.ForChore("need_cooking")), Is.True, message);
			AssertHint(world, UiParts.ForChore("need_cooking"), isClosed: false, message);
			var cooking = GetNeed("need_cooking");
			var supper = world.StartPlayerSteps(cooking);
			world.ReportUiUsed(UiParts.ForChore("need_cooking"));
			if (!world.GetHints().Single().Ui.Contains(UiParts.Steps))
			{
				AssertHint(world, UiParts.Way, isClosed: false, message);
				await WalkToDestinationAsync(world, message);
				await world.UpdatePlayerStepsAsync();
			}
			AssertHint(world, UiParts.Steps, isClosed: false, message);
			Assert.That(supper.CurrentStep?.Kind, Is.EqualTo(StepKind.Do), message);
			await world.DoPlayerStepAsync(supper);
			world.ReportUiUsed(UiParts.Steps);
			await AdvanceUntilNarrationAsync(world, 1);
			Assert.That(world.GetNarration()?.Text, Does.StartWith("The pot simmers by the fire"), message);
			await world.ContinueNarrationAsync();
			Assert.That((GetFlag(world, "lessonSupperDone"), player.Family.Members.Any(x => ((IConditionSubject) x).GetFlag("supperKeptForPlayer"))), Is.EqualTo((true, false)), message);

			// Exploring, before dark: the whole map, choosing the churchyard on it, and walking there.
			await AdvanceUntilNarrationAsync(world, 3);
			Assert.That(world.GetNarration()?.Text, Does.StartWith("There's light left yet."), message);
			await world.ContinueNarrationAsync();
			AssertHint(world, UiParts.Map, isClosed: false, message);
			world.ReportUiUsed(UiParts.Map);
			AssertHint(world, UiParts.CloseSheet, isClosed: false, message);
			var churchyard = world.Locations.First(x => x.Template is QuarterTemplate && x.QuarterKind == "churchyard");
			Assert.That(world.GetHints().Single().Text, Does.Contain(churchyard.Title), message);
			world.SetPlayerDestination(churchyard);
			world.ReportUiUsed(UiParts.CloseSheet);
			if (player.Location != churchyard)
			{
				AssertHint(world, UiParts.Way, isClosed: false, message);
				await WalkToDestinationAsync(world, message);
			}
			await AdvanceUntilNarrationAsync(world, 1);
			Assert.That(world.GetNarration()?.Text, Does.StartWith("Quiet here at this hour."), message);
			await world.ContinueNarrationAsync();
			AssertHint(world, UiParts.MiniMap, isClosed: true, message);
			world.CloseHint(world.GetHints().Single());
			Assert.That((GetFlag(world, "lessonExploreDone"), GetFlag(world, LessonUnderway)), Is.EqualTo((true, false)), message);

			// Fatigue and sleep, in the evening: home, night clothes, and bed.
			await AdvanceUntilNarrationAsync(world, 10);
			Assert.That((world.GetNarration()?.Text, calendar.GetParts(world.Time).Hour >= 20), Is.EqualTo(("Dead on my feet. Time I was in bed.", true)), message);
			await world.ContinueNarrationAsync();
			Assert.That(world.IsRevealed(UiParts.ForNeed("need_fatigue")), Is.True, message);
			AssertHint(world, UiParts.ForNeed("need_fatigue"), isClosed: false, message);
			var sleep = world.StartPlayerSteps(fatigue);
			world.ReportUiUsed(UiParts.ForNeed("need_fatigue"));
			AssertHint(world, UiParts.Way, isClosed: false, message);
			await WalkToDestinationAsync(world, message);
			await world.UpdatePlayerStepsAsync();
			AssertHint(world, UiParts.Wardrobe, isClosed: false, message);
			world.ReportUiUsed(UiParts.Wardrobe);
			AssertHint(world, UiParts.OutfitNight, isClosed: false, message);
			wornBefore = player.Clothing.Pieces.ToList();
			world.PlayerChangeInto(player.GetOutfits(OutfitKind.Night).First());
			world.ReportUiUsed(UiParts.Outfits);
			world.ReportUiUsed(UiParts.OutfitNight);
			AssertHint(world, UiParts.CloseSheet, isClosed: false, message);
			await world.FinishPlayerChangingAsync(wornBefore);
			world.ReportUiUsed(UiParts.CloseSheet);
			await world.UpdatePlayerStepsAsync();
			AssertHint(world, UiParts.Steps, isClosed: false, message);
			Assert.That(sleep.CurrentStep?.Kind, Is.EqualTo(StepKind.Do), message);
			world.ReportUiUsed(UiParts.Steps);
			Assert.That((GetFlag(world, "lessonFatigueDone"), GetFlag(world, LessonUnderway), world.GetHints().Count), Is.EqualTo((true, false, 0)), message);
		}
	}

	[Test]
	public async Task TheHouseholdTakesTheWaterBackByTheAfternoonIfThePlayerLeavesItAsync()
	{
		var world = await PlayPastTheMorningAsync(0);
		world.PassEvent(GetEvent("event_lesson_chores"));
		world.PassEvent(GetEvent("event_lesson_work"));
		world.PassEvent(GetEvent("event_lesson_socializing"));
		var household = world.Player.Family.Members.Where(x => x != world.Player).ToList();
		Assert.That(household.Select(x => ((IConditionSubject) x).GetFlag(WaterKept)), Is.All.True);

		await AdvanceUntilAsync(world, world.GameData.Calendar.AddMinutes(world.Time, 9 * 60), isStoppingForNarration: false);
		Assert.That(household.Select(x => ((IConditionSubject) x).GetFlag(WaterKept)), Is.All.True);
		await AdvanceUntilAsync(world, world.GameData.Calendar.AddMinutes(world.Time, 60), isStoppingForNarration: false);
		Assert.That(household.Select(x => ((IConditionSubject) x).GetFlag(WaterKept)), Is.All.False);
		Assert.That(world.EventRuns.Any(x => x.Event.Id == "event_intro_waterKept"), Is.False);
	}

	[Test]
	public async Task SkippingTheIntroductionLeavesTheWaterToTheHouseholdAsync()
	{
		var world = await PlayIntroductionAsync(0, isSkipping: true);
		var water = GetNeed("need_water");
		Assert.That(world.Player.Family.Members.Select(x => (((IConditionSubject) x).GetFlag(WaterKept), Scheduler.HasNeed(x, water))), Is.All.EqualTo((false, true)));
	}

	[Test]
	public void TheHungerLessonWaitsForThePlayerToBeHungryAgainIfTheyAte()
	{
		var world = CreateWorld(0);
		world.PassEvent(GetEvent("event_intro_start"));
		foreach (var id in new[] { "event_lesson_waking", "event_lesson_household", "event_lesson_log" })
			world.PassEvent(GetEvent(id));
		world.SetPropertyValue(world.State.Properties, TutorialSkipped, false);
		var hunger = s_gameData.Schedules.Needs.First(x => x.Id == "need_hunger");
		world.Player.SetLevel(hunger, 45);
		world.SetPropertyValue(world.State.Properties, TutorialStarted, true);
		Assert.That(world.EventRuns.Any(x => x.Event.Id == "event_lesson_hunger"), Is.False);

		for (var minutes = 0; minutes < 60 && world.GetNarration() is null; minutes += 5)
			world.AdvanceTime(world.GameData.Calendar.CreateTimeOffset(0, 0, 5));
		Assert.That((world.GetNarration()?.Text, world.Player.GetLevel(hunger) >= 50), Is.EqualTo(("My stomach has been patient long enough.", true)));
	}

	private static async Task<GameWorld> PlayIntroductionAsync(int seed, bool isSkipping)
	{
		var world = CreateWorld(seed);
		await world.ContinueNarrationAsync();
		var story = world.GetEventStory()!;
		await world.ChoosePlayerOptionAsync(story.Sequence, story.Options[isSkipping ? 1 : 0]);
		return world;
	}

	/// <summary>
	/// Plays the introduction past the morning's lessons (passing them), with the player dressed for the day, at home, and
	/// the chores lesson starting.
	/// </summary>
	private static async Task<GameWorld> PlayPastTheMorningAsync(int seed)
	{
		var world = await PlayIntroductionAsync(seed, isSkipping: false);
		foreach (var id in new[] { "event_lesson_waking", "event_lesson_household", "event_lesson_log" })
			world.PassEvent(GetEvent(id));
		var player = world.Player;
		var wornBefore = player.Clothing.Pieces.ToList();
		world.PlayerChangeInto(player.GetOutfits(OutfitKind.Everyday).First());
		await world.FinishPlayerChangingAsync(wornBefore);
		world.PassEvent(GetEvent("event_lesson_hunger"));
		world.PassEvent(GetEvent("event_lesson_time"));
		return world;
	}

	/// <summary>
	/// Plays the introduction past the water (passing it), with the player at home and the work lesson starting.
	/// </summary>
	private static async Task<GameWorld> PlayPastTheWaterAsync(int seed)
	{
		var world = await PlayPastTheMorningAsync(seed);
		world.PassEvents(new[] { "event_lesson_chores", "event_lesson_settingOut", "event_lesson_water" }.Select(GetEvent));
		return world;
	}

	/// <summary>
	/// Lets time pass until the player is told something or the given number of hours pass (see <see cref="AdvanceUntilAsync"/>).
	/// </summary>
	private static Task AdvanceUntilNarrationAsync(GameWorld world, int hours) =>
		AdvanceUntilAsync(world, world.GameData.Calendar.AddMinutes(world.Time, hours * 60), isStoppingForNarration: true);

	/// <summary>
	/// Lets time pass, five minutes at a time, until the given time, or until the player is told something, turning down
	/// anyone who asks the player something meanwhile.
	/// </summary>
	private static async Task AdvanceUntilAsync(GameWorld world, TimePoint until, bool isStoppingForNarration)
	{
		var calendar = world.GameData.Calendar;
		for (var tries = 0; tries < 1000 && world.Time < until && !(isStoppingForNarration && world.GetNarration() is not null); tries++)
		{
			if (!await DeclineAsync(world))
				await world.AdvanceTimeAsync(Min(calendar.CreateTimeOffset(0, 0, 5), until - world.Time));
		}
	}

	/// <summary>
	/// Turns down whatever the player is being asked, if anything: a chat, a question, or starting an appointment. Returns
	/// whether there was anything.
	/// </summary>
	private static async Task<bool> DeclineAsync(GameWorld world)
	{
		var isAsked = true;
		if (world.Player.TalkRequest is not null)
			world.DeclineTalk();
		else if (world.Player.AskRequest is not null)
			await world.AnswerAskAsync(isYes: false);
		else if (world.Player.StartRequest is not null)
			await world.AnswerStartAsync(isYes: false);
		else
			isAsked = false;
		return isAsked;
	}

	private static TimeOffset Min(TimeOffset first, TimeOffset second) => first < second ? first : second;

	/// <summary>
	/// Walks the player along the way to their destination until they're there, turning down anyone who stops them on the
	/// way.
	/// </summary>
	private static async Task WalkToDestinationAsync(GameWorld world, string message)
	{
		for (var paths = 0; paths < 50 && world.Player.Destination is { } destination && world.Player.Location != destination; paths++)
		{
			if (!await world.WalkPlayerToAsync(world.GetPlayerWayToDestination()!))
				Assert.That(await DeclineAsync(world), Is.True, message);
		}
		Assert.That(world.Player.Location, Is.EqualTo(world.Player.Destination ?? world.Player.Location), message);
	}

	private static Need GetNeed(string id) => s_gameData.Schedules.Needs.First(x => x.Id == id);

	private static bool GetFlag(GameWorld world, string id) => world.State.Properties.GetFlag(id);

	/// <summary>
	/// Checks that the player is given one hint, about a part of the interface (one person's, if one is given), and whether
	/// they close it.
	/// </summary>
	private static void AssertHint(GameWorld world, string ui, bool isClosed, string message, Person? person = null) =>
		Assert.That(world.GetHints().Select(x => (x.Ui[0], x.Close, x.Person)), Is.EqualTo(new[] { (ui, isClosed, person) }), message + ": " + string.Join(", ", world.GetHints().Select(x => $"{x.Run.Event.Id}@{x.Step}")));

	private static GameEvent GetEvent(string id) => s_gameData.Schedules.Events.First(x => x.Id == id);

	private static GameWorld CreateWorld(int seed)
	{
		var random = new Random(seed);
		return GameWorld.CreateNewGame(s_gameData, CharacterRandomizer.CreateRandomPlayer(s_gameData, random), random);
	}

	private const string TutorialSkipped = "tutorialSkipped";

	private const string TutorialStarted = "tutorialStarted";

	private const string WaterKept = "waterKeptForPlayer";

	private const string LessonUnderway = "lessonUnderway";

	private static readonly GameData s_gameData = GameData.Load(JsonDataLoader.DefaultDataDirectory).Value!;
}
