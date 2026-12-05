using GoldenAnvil.Utility.Calendar;
using GoldenAnvil.Utility.Logging;
using OperaEtDies.Data;
using System.Collections.ObjectModel;
using System.Text.RegularExpressions;
using OperaEtDies.Town;
using OperaEtDies.Utility.Random;

namespace OperaEtDies.GameState;

/// <summary>
/// How events run (see Docs/Steps.md): their triggers are checked whenever something they depend on may have changed, an
/// event fires when its trigger is met while it's armed, and its steps run on their own track (an <see cref="EventRun"/>),
/// holding no one up, until a step needs the one it's for, when the track becomes their current sequence until it reaches a
/// gate or ends. The steps events have people carry out are forced: they can't be stopped or interrupted.
/// </summary>
internal sealed partial class Scheduler
{
	/// <summary>
	/// Whether someone is carrying out steps an event gave them (its own, the steps of one of its "direct" steps, or
	/// following someone who is), which they can't stop, and which nothing interrupts.
	/// </summary>
	internal static bool IsForced(Person person) => person.Current?.Source.AsEvent is not null;

	/// <summary>
	/// Notes that something happened that events' triggers and "gate" steps can wait for. It's handled the next time events
	/// are checked, at the same time.
	/// </summary>
	internal void RaiseHappening(EventOccurrence occurrence)
	{
		if (m_world.GameData.Schedules.Events.Count != 0)
			m_happenings.Add(occurrence);
	}

	/// <summary>
	/// Notes that someone put something to the player for them to answer. It's noted when it's put to them, whether the
	/// player answers it or the game answers for them (while headless, or for an appointment an event decides).
	/// </summary>
	private void RaisePlayerAsked(Person player, PlayerAskKind kind) =>
		RaiseHappening(new EventOccurrence(EventOccurrenceKind.Asked, null, Person: player, Asked: kind));

	/// <summary>
	/// Whether the player arrived somewhere on a walk an event made them take, so time stops there until they go on.
	/// </summary>
	internal bool IsPlayerArrivedForced { get; set; }

	/// <summary>
	/// Checks events at a time: handles what happened, carries on with the events that are running, has anyone waiting
	/// for a condition carry on once it's met, fires the events whose triggers are met while they're armed (highest
	/// priority first, then in the order of the data), and arms events again. It goes round again while anything changes,
	/// up to a limit, so events that set values other events wait for follow at once.
	/// </summary>
	internal void CheckEvents(TimePoint time)
	{
		if (m_isCheckingEvents)
			return;
		if (!m_hasEventConditions && m_world.EventRuns.Count == 0)
		{
			m_happenings.Clear();
			return;
		}

		m_isCheckingEvents = true;
		try
		{
			foreach (var person in m_world.People)
				person.UpdateNeeds(time);

			for (var round = 0; round < MaxEventRounds; round++)
			{
				var isChanged = false;
				while (m_happenings.Count != 0)
				{
					var occurrence = m_happenings[0];
					m_happenings.RemoveAt(0);
					isChanged |= HandleHappening(occurrence, time);
				}

				foreach (var run in m_world.EventRuns.ToList())
					isChanged |= AdvanceTrack(run, time);
				isChanged |= ContinueWaiting(time);
				isChanged |= FireTriggers(time);
				Rearm(time);
				if (!isChanged && m_happenings.Count == 0)
					break;
			}
		}
		finally
		{
			m_isCheckingEvents = false;
		}
	}

	/// <summary>
	/// Gets the next time after a time that events need checking, though nothing else may have happened by then: when a
	/// calendar value or a time of day an event's conditions check changes, when a need of anyone's would reach a limit
	/// they check, when a "gate" step's delay or timeout ends, or when an event that fires again is due to be armed.
	/// Returns null if nothing would need checking.
	/// </summary>
	internal TimePoint? GetNextEventCheck(TimePoint after)
	{
		var events = m_world.GameData.Schedules.Events;
		if (!m_hasEventConditions)
			return null;

		TimePoint? next = null;
		void Consider(TimePoint? time)
		{
			if (time is { } found && found > after && (next is null || found < next))
				next = found;
		}

		// The calendar's values, and the times of day conditions check, change at known minutes of the day.
		var day = m_calendar.GetStartOfDay(after);
		var minute = (int) m_calendar.GetTotalMinutes(after - day);
		var change = m_checkMinutes.FirstOrDefault(x => x > minute, -1);
		Consider(change >= 0 ? m_calendar.AddMinutes(day, change) : m_calendar.AddMinutes(day, MinutesPerDay));

		// Steps waiting for a time, and events waiting to be armed again.
		foreach (var sequence in m_world.EventRuns.Select(x => x.Sequence).Concat(m_world.People.SelectMany(x => x.Sequences).Where(x => x.Run is not null)))
		{
			if (sequence.CurrentStep is { Kind: StepKind.Gate })
				Consider(sequence.Until);
		}

		foreach (var gameEvent in events.Where(x => x.Repeat == EventRepeat.Again && m_world.State.Events.ContainsKey(x.Id)))
		{
			foreach (var cooldown in m_world.State.Events[gameEvent.Id].Cooldowns)
				Consider(m_calendar.AddMinutes(cooldown.LastFired, gameEvent.After!.Value.Minutes));
		}

		// Needs reach the limits conditions check at times that can be worked out from how fast they're changing.
		if (m_needLimits.Count != 0)
		{
			foreach (var person in m_world.People.Where(x => !x.IsAway))
				Consider(GetNextNeedLimit(person, after));
		}

		return next;
	}

	/// <summary>
	/// Gets the parts of the interface the player is being given hints about by the events running, with the text of each
	/// hint, in the order the events fired.
	/// </summary>
	internal IReadOnlyList<(EventRun Run, int Step)> GetHints() =>
		m_world.EventRuns.SelectMany(run => run.Hints.Select(step => (run, step))).ToList();

	/// <summary>
	/// Skips the tutorial: the "onSkip" steps of every tutorial event that hasn't finished are carried out in its place,
	/// tutorial events still running end without their "finally" steps, and every part of the interface is revealed.
	/// Tutorial events no longer fire.
	/// </summary>
	internal void SkipTutorial(TimePoint time)
	{
		var state = m_world.State;
		if (state.IsTutorialSkipped)
			return;

		state.IsTutorialSkipped = true;
		foreach (var run in m_world.EventRuns.Where(x => x.Event.Kind == EventKind.Tutorial).ToList())
			EndRun(run, time, isSkipped: true);

		foreach (var gameEvent in m_world.GameData.Schedules.Events.Where(x => x.Kind == EventKind.Tutorial))
		{
			var status = state.GetEventStatus(gameEvent);
			if (!status.HasFinished)
				CarryOutOnSkip(gameEvent, status, time);
		}

		state.IsAllRevealed = true;
	}

	/// <summary>
	/// Passes an event as skipping the tutorial passes a tutorial event, for any event: it ends wherever it's running,
	/// without its "finally" steps, and unless it has finished, its "onSkip" steps are carried out in its place and it's
	/// marked as finished. It's disarmed as firing would disarm it, for the player or the world.
	/// </summary>
	internal void PassEvent(GameEvent gameEvent, TimePoint time)
	{
		foreach (var run in m_world.EventRuns.Where(x => x.Event == gameEvent).ToList())
			EndRun(run, time, isSkipped: true);

		var status = m_world.State.GetEventStatus(gameEvent);
		if (!status.HasFinished)
			CarryOutOnSkip(gameEvent, status, time);
		if (GetDefaultSubjects(gameEvent) is [var subject])
			Disarm(gameEvent, status, subject, time);
	}

	/// <summary>
	/// Marks an event as finished and carries out its "onSkip" steps in its place, with its roles chosen as for firing
	/// (none, if they can't all be filled).
	/// </summary>
	private void CarryOutOnSkip(GameEvent gameEvent, EventStatus status, TimePoint time)
	{
		status.HasFinished = true;
		var subject = gameEvent.Subject == EventSubject.Player ? m_world.Player : null;
		var roles = ChooseRoles(gameEvent, subject, time) ?? ChosenRoles.None;
		foreach (var step in gameEvent.OnSkip ?? [])
		{
			if (step is { Kind: StepKind.Set, Set: { } set })
				ApplySet(set, subject, roles.Roles, roles.Groups);
			else if (step is { Kind: StepKind.Reveal })
				Reveal(step);
			else if (step is { Kind: StepKind.Hide })
				Hide(step);
		}

		m_world.OnEventStepped(new EventStepEventArgs(EventStepKind.Passed, gameEvent, subject, time));
	}

	/// <summary>
	/// Fires an event for the player (or the world, for an event for the world) whatever its trigger and whether it's armed,
	/// as developers can, if it isn't running for them already and its roles can all be filled. It's disarmed as firing
	/// it would. Returns whether it fired.
	/// </summary>
	internal bool FireEvent(GameEvent gameEvent, TimePoint time)
	{
		var subject = gameEvent.Subject == EventSubject.World ? null : m_world.Player;
		if (m_world.EventRuns.Any(x => x.Event == gameEvent && x.Subject == subject) || ChooseRoles(gameEvent, subject, time) is not { } roles)
			return false;

		Fire(gameEvent, subject, roles, time);
		return true;
	}

	/// <summary>
	/// Arms an event again, as if it had never fired or been passed.
	/// </summary>
	internal void RearmEvent(GameEvent gameEvent) => m_world.State.ResetEventStatus(gameEvent.Id);

	/// <summary>
	/// Ends a running event as if its steps were done: the steps its "direct" steps gave roles are given up, with their
	/// "finally" steps, and it's marked as finished.
	/// </summary>
	internal void EndEventRun(EventRun run, TimePoint time) => EndRun(run, time);

	/// <summary>
	/// Passes the "gate" step a running event's track is waiting at, as if what it waits for had happened. Returns whether
	/// it was waiting at one.
	/// </summary>
	internal bool PassEventGate(EventRun run)
	{
		if (!m_world.EventRuns.Contains(run) || run.IsOnSubject || run.Sequence.CurrentStep is not { Kind: StepKind.Gate })
			return false;

		PassGate(run, run.Sequence);
		return true;
	}

	/// <summary>
	/// Works out why an event is or isn't firing now: whether it's running, whether it's armed, whether its trigger's
	/// condition is met, and whether its roles could be filled, for the subject it comes closest to firing for. Choosing
	/// roles isn't random here: a role can be filled if anyone other than the subject meets its condition, so roles that
	/// depend on the same few people may still fail when it fires.
	/// </summary>
	internal EventDiagnosis DiagnoseEvent(GameEvent gameEvent, TimePoint time)
	{
		var isRunning = m_world.EventRuns.Any(x => x.Event == gameEvent);
		var waits = gameEvent.Trigger?.On is not null;
		return GetDefaultSubjects(gameEvent)
			.Select(subject => new EventDiagnosis(isRunning, IsArmed(gameEvent, subject), IsTriggerMet(gameEvent, subject, time), CanFillRoles(gameEvent, subject, time), waits))
			.OrderByDescending(x => (x.IsArmed ? 4 : 0) + (x.IsTriggerMet ? 2 : 0) + (x.CanFillRoles ? 1 : 0))
			.FirstOrDefault() ?? new EventDiagnosis(isRunning, false, false, false, waits);
	}

	/// <summary>
	/// Gets who an event could be for: the player, the world (null), or for an event for the person whose change triggered
	/// it, everyone.
	/// </summary>
	private IReadOnlyList<Person?> GetDefaultSubjects(GameEvent gameEvent) => gameEvent.Subject switch
	{
		EventSubject.Player => [m_world.Player],
		EventSubject.Trigger => [.. m_world.People],
		_ => [null],
	};

	/// <summary>
	/// Whether each of an event's roles (other than its group roles, which can be empty) has someone other than its subject
	/// who meets its condition, and each part in the cast its steps name has someone in it.
	/// </summary>
	private bool CanFillRoles(GameEvent gameEvent, Person? subject, TimePoint time) =>
		(gameEvent.People ?? new Dictionary<string, EventRole?>()).All(role => role.Value is { All: true } || m_world.People.Any(x => x != subject && (role.Value?.Who is not { } who || Condition.IsMet(who, subject is null
			? new ConditionContext { Other = x, World = m_world.GetConditionSubject(time) }
			: CreateContext(subject, x, time))))) &&
		gameEvent.GetNamedCast().All(x => (gameEvent.People?.ContainsKey(x) ?? false) || m_world.GetCast(x) is not null);

	/// <summary>
	/// Handles something that happened: fires the events whose triggers wait for it (while their conditions are met), and
	/// passes the "gate" steps waiting for it. For an event for the player, only what happens to the player counts, and for
	/// an event for the person whose change triggered it, the one it happened to is the one it's for. Returns whether
	/// anything changed.
	/// </summary>
	private bool HandleHappening(EventOccurrence occurrence, TimePoint time)
	{
		var isChanged = false;
		foreach (var gameEvent in GetEventsInOrder().Where(x => x.Trigger?.On is { } on && occurrence.Matches(on)))
		{
			Person? subject = gameEvent.Subject switch
			{
				EventSubject.Player => m_world.Player,
				EventSubject.Trigger => occurrence.Person,
				_ => null,
			};
			if (IsFor(gameEvent, subject, occurrence))
				isChanged |= TryFire(gameEvent, subject, time);
		}

		// The track of a running event waits at a "gate" step, while the one it's for may wait at one in steps of their own.
		foreach (var run in m_world.EventRuns.ToList())
		{
			if (!run.IsOnSubject && run.Sequence.CurrentStep is { Kind: StepKind.Gate, On: { } on } gate && occurrence.Matches(on, run.Roles) && IsFor(run.Event, run.Subject, occurrence) &&
				Condition.IsMet(gate.Until, CreateEventContext(run.Subject, run.Sequence, time)))
			{
				PassGate(run, run.Sequence);
				isChanged = true;
			}
		}

		foreach (var person in m_world.People)
		{
			if (person.Current is { Run: not null, CurrentStep: { Kind: StepKind.Gate, On: { } on } gate } sequence && occurrence.Matches(on, sequence.Run.Roles) && (occurrence.Person is null || occurrence.Person == person) &&
				Condition.IsMet(gate.Until, CreateEventContext(person, sequence, time)))
			{
				PassGate(sequence.Run, sequence);
				person.SetTasks([]);
				Continue(person, time);
				isChanged = true;
			}
		}

		return isChanged;
	}

	/// <summary>
	/// Whether something that happened counts for an event, given who it's for: for the player, what happened to them (or to
	/// no one in particular), for someone whose change triggered it, what happened to them, and for the world, anything.
	/// </summary>
	private static bool IsFor(GameEvent gameEvent, Person? subject, EventOccurrence occurrence) => gameEvent.Subject switch
	{
		EventSubject.World => true,
		EventSubject.Trigger => subject is not null && (occurrence.Person is null || occurrence.Person == subject),
		_ => occurrence.Person is null || occurrence.Person == subject,
	};

	/// <summary>
	/// Fires the events whose triggers have no happening to wait for and whose conditions are met while they're armed, for
	/// each one they could be for. Returns whether any fired.
	/// </summary>
	private bool FireTriggers(TimePoint time)
	{
		var isFired = false;
		foreach (var gameEvent in GetEventsInOrder().Where(x => x.Trigger is { On: null, When: not null }))
		{
			IReadOnlyList<Person?> subjects = gameEvent.Subject switch
			{
				EventSubject.Player => [m_world.Player],
				EventSubject.Trigger => [.. m_world.People],
				_ => [null],
			};
			foreach (var subject in subjects.ToList())
				isFired |= TryFire(gameEvent, subject, time);
		}

		return isFired;
	}

	/// <summary>
	/// Fires an event for a subject, if it's armed for them, it isn't running for them already, its condition is met, and its
	/// roles can all be filled: it disarms, and its steps start running. Returns whether it fired.
	/// </summary>
	private bool TryFire(GameEvent gameEvent, Person? subject, TimePoint time)
	{
		if (!IsArmed(gameEvent, subject) || m_world.EventRuns.Any(x => x.Event == gameEvent && x.Subject == subject) ||
			!IsTriggerMet(gameEvent, subject, time) || ChooseRoles(gameEvent, subject, time) is not { } roles)
		{
			return false;
		}

		Fire(gameEvent, subject, roles, time);
		return true;
	}

	/// <summary>
	/// Fires an event for a subject with its roles chosen: it disarms, and its steps start running.
	/// </summary>
	private void Fire(GameEvent gameEvent, Person? subject, ChosenRoles roles, TimePoint time)
	{
		Disarm(gameEvent, m_world.State.GetEventStatus(gameEvent), subject, time);
		var run = m_world.AddEventRun(gameEvent, subject, roles.Roles, roles.Groups, new StepSequence(gameEvent.Source) { Place = subject?.Location }, time);
		m_world.OnEventStepped(new EventStepEventArgs(EventStepKind.Fired, gameEvent, subject, time) { Run = run });
		AdvanceTrack(run, time);
	}

	/// <summary>
	/// Disarms an event for a subject, as firing does: one that fires once has fired, one that fires once for each person
	/// has fired for them, and one that fires again waits to be armed again.
	/// </summary>
	private static void Disarm(GameEvent gameEvent, EventStatus status, Person? subject, TimePoint time)
	{
		status.HasFired = true;
		if (gameEvent.Repeat == EventRepeat.PerPerson && subject is not null)
			status.AddFiredFor(subject);
		else if (gameEvent.Repeat == EventRepeat.Again)
			status.AddCooldown(new EventCooldown(subject, time));
	}

	/// <summary>
	/// Whether an event is armed for a subject: it fires once and hasn't, fires once for each person and hasn't for them, or
	/// fires again and has been armed again since it last fired for them. Tutorial events aren't armed once the tutorial is
	/// skipped.
	/// </summary>
	private bool IsArmed(GameEvent gameEvent, Person? subject)
	{
		if (gameEvent.Kind == EventKind.Tutorial && m_world.State.IsTutorialSkipped)
			return false;
		if (!m_world.State.Events.TryGetValue(gameEvent.Id, out var status))
			return true;

		return gameEvent.Repeat switch
		{
			EventRepeat.Once => !status.HasFired,
			EventRepeat.PerPerson => subject is not null && !status.FiredFor.Contains(subject),
			_ => status.GetCooldown(subject) is null,
		};
	}

	/// <summary>
	/// Whether an event's trigger condition is met for a subject now. A trigger without one is met.
	/// </summary>
	private bool IsTriggerMet(GameEvent gameEvent, Person? subject, TimePoint time) =>
		gameEvent.Trigger?.When is not { } when || Condition.IsMet(when, subject is null
			? new ConditionContext { World = m_world.GetConditionSubject(time) }
			: CreateContext(subject, null, time, gameEvent.Source));

	/// <summary>
	/// Arms events that fire again once their trigger has stopped being met since they last fired (or for one with only a
	/// happening to wait for, at once) and the time they wait has passed.
	/// </summary>
	private void Rearm(TimePoint time)
	{
		foreach (var gameEvent in m_world.GameData.Schedules.Events.Where(x => x.Repeat == EventRepeat.Again && m_world.State.Events.ContainsKey(x.Id)))
		{
			var status = m_world.State.Events[gameEvent.Id];
			foreach (var cooldown in status.Cooldowns.ToList())
			{
				if (gameEvent.Trigger?.When is null || !IsTriggerMet(gameEvent, cooldown.Subject, time))
					cooldown.HasBeenUnmet = true;
				if (cooldown.HasBeenUnmet && time >= m_calendar.AddMinutes(cooldown.LastFired, gameEvent.After!.Value.Minutes))
					status.RemoveCooldown(cooldown);
			}
		}
	}

	/// <summary>
	/// Chooses the people for an event's roles, each a different person other than its subject who meets the role's
	/// condition, at random, and adds whoever fills each part in the cast, by the part's id, unless one of its own roles
	/// has that name. Its group roles are filled last, each with everyone else who meets its condition and isn't in another
	/// of its roles (or a part in the cast its steps name). Returns null if any of its own roles (other than its group roles) can't be filled, or
	/// a part in the cast its steps name has no one in it.
	/// </summary>
	private ChosenRoles? ChooseRoles(GameEvent gameEvent, Person? subject, TimePoint time)
	{
		bool IsCandidate(Person person, EventRole? role) => person != subject && (role?.Who is not { } who || Condition.IsMet(who, subject is null
			? new ConditionContext { Other = person, World = m_world.GetConditionSubject(time) }
			: CreateContext(subject, person, time)));

		var people = gameEvent.People ?? new Dictionary<string, EventRole?>();
		var roles = new Dictionary<string, Person>(StringComparer.Ordinal);
		foreach (var (name, role) in people.Where(x => x.Value is not { All: true }))
		{
			var candidates = m_world.People.Where(x => !roles.ContainsValue(x) && IsCandidate(x, role)).ToList();
			if (candidates.Count == 0)
				return null;
			roles[name] = candidates[m_world.Random.Next(candidates.Count)];
		}

		// The parts in the cast its steps name are among its roles, so they aren't in its group roles.
		var taken = roles.Values.ToHashSet();
		var namedCast = gameEvent.GetNamedCast();
		foreach (var part in m_world.GameData.Schedules.Cast.Where(x => !people.ContainsKey(x.Id)))
		{
			if (m_world.GetCast(part.Id) is { } person)
			{
				roles[part.Id] = person;
				if (namedCast.Contains(part.Id))
					taken.Add(person);
			}
		}

		if (!namedCast.All(roles.ContainsKey))
			return null;

		var groups = new Dictionary<string, IReadOnlyList<Person>>(StringComparer.Ordinal);
		foreach (var (name, role) in people.Where(x => x.Value is { All: true }))
		{
			var members = m_world.People.Where(x => !taken.Contains(x) && IsCandidate(x, role)).ToList();
			taken.UnionWith(members);
			groups[name] = members;
		}

		return new ChosenRoles(roles, groups);
	}

	/// <summary>
	/// The people chosen for an event's roles and group roles, by role name.
	/// </summary>
	private sealed record ChosenRoles(IReadOnlyDictionary<string, Person> Roles, IReadOnlyDictionary<string, IReadOnlyList<Person>> Groups)
	{
		public static ChosenRoles None { get; } = new(new Dictionary<string, Person>(), new Dictionary<string, IReadOnlyList<Person>>());
	}

	/// <summary>
	/// Gets the events in the order they're checked: highest priority first, then in the order of the data.
	/// </summary>
	private IReadOnlyList<GameEvent> GetEventsInOrder() => m_eventsInOrder ??= m_world.GameData.Schedules.Events.OrderByDescending(x => x.Priority).ToList();

	/// <summary>
	/// Carries an event's track on as far as it goes now: passing steps whose condition isn't met, carrying out steps that
	/// take no one's time, waiting at a "gate" step or for the steps a "direct" step gave a role, and once it reaches a step
	/// that needs the one it's for, making it their current sequence. Returns whether it changed.
	/// </summary>
	private bool AdvanceTrack(EventRun run, TimePoint time)
	{
		var sequence = run.Sequence;
		var isChanged = false;
		for (var count = 0; count < MaxStepsWithoutTime && m_world.EventRuns.Contains(run) && !run.IsOnSubject; count++)
		{
			if (sequence.IsDone)
			{
				EndRun(run, time);
				return true;
			}

			var index = sequence.Step;
			var step = sequence.CurrentStep!;
			AnnounceStep(run, sequence, null, index, time);
			var context = CreateEventContext(run.Subject, sequence, time);
			if (!Condition.IsMet(step.When, context))
			{
				MoveOn(sequence, GetNextStep(sequence, index));
				isChanged = true;
				continue;
			}

			switch (step.Kind)
			{
			case StepKind.Gate:
				// What the player was told before a gate is from before a change of scene.
				run.Previous = null;
				var check = CheckGate(sequence, step, context, time);
				if (check.State == StepState.Done)
					PassGate(run, sequence);
				else if (check.State == StepState.Failed)
					FailGate(run, check.Cause!.Value, time);
				else
					return isChanged;
				break;
			case StepKind.Direct:
				if (!sequence.IsCarriedOut)
				{
					StartDirected(run, index, time);
					sequence.IsCarriedOut = true;
				}

				if (step.Waits && IsDirectedRunning(run, index))
					return true;
				MoveOn(sequence, GetNextStep(sequence, index));
				break;
			case StepKind.Hint when step.Close && !m_world.IsHeadless:
				// A hint the player closes holds the track until they do.
				if (!sequence.IsCarriedOut)
				{
					run.AddHint(index);
					sequence.IsCarriedOut = true;
					isChanged = true;
				}

				if (run.Hints.Contains(index))
					return isChanged;
				MoveOn(sequence, GetNextStep(sequence, index));
				break;
			case StepKind.Set or StepKind.Reveal or StepKind.Hide or StepKind.Hint or StepKind.SkipTutorial or StepKind.Group or StepKind.Call:
				CarryOutInstant(run, run.Subject, sequence, step, index, time);
				if (m_world.EventRuns.Contains(run))
					MoveOn(sequence, GetNextStep(sequence, index));
				break;
			case StepKind.Stop:
				Leave(sequence, sequence.Source.Steps.Count);
				break;
			case StepKind.Choose when run.Subject is null || step.First:
				var options = sequence.Source.GetOptions(index).Where(x => Condition.IsMet(x.Option.When, context)).ToList();
				if (options.Count == 0 && !step.First)
				{
					FailTrack(run, FailCause.NoOption, time);
				}
				else if (options.Count == 0)
				{
					MoveOn(sequence, GetNextStep(sequence, index));
				}
				else
				{
					var chosen = step.First ? options[0] :
						options[Enumerable.Range(0, options.Count).First(x => options[x].Option == m_world.GameData.FrequencyChances.Choose(m_world.Random, options.Select(y => y.Option).ToList(), sequence.Source.GetOptions(index).Select(y => y.Option).ToList()))];
					MoveOn(sequence, GetOptionStart(sequence.Source, index, chosen));
				}

				break;
			default:
				// Any other step needs the one it's for, once they aren't carrying out another event's steps.
				if (run.Subject is not { } subject || IsForced(subject))
					return isChanged;
				TakeOver(subject, sequence, time);
				return true;
			}

			isChanged = true;
		}

		return isChanged;
	}

	/// <summary>
	/// Checks a "gate" step: done once its condition is met (with nothing to wait to happen) or its delay has passed, and
	/// failed as "timeout" once its timeout has passed. Its delay or timeout is chosen when it's reached.
	/// </summary>
	private StepCheck CheckGate(StepSequence sequence, Step step, ConditionContext context, TimePoint time)
	{
		if (sequence.Until is null && (step.Delay ?? step.Timeout) is { } range)
			sequence.Until = m_calendar.AddMinutes(time, Math.Max(m_world.Random.NextInRange((IntegerRange) range), 1));

		if (step.Until is not null || step.On is not null)
		{
			if (step.On is null && Condition.IsMet(step.Until, context))
				return StepCheck.Done;
			return sequence.Until is { } timeout && time >= timeout ? StepCheck.Fail(FailCause.Timeout) : StepCheck.NotDone;
		}

		return time >= sequence.Until ? StepCheck.Done : StepCheck.NotDone;
	}

	/// <summary>
	/// Passes a "gate" step, which ends the hints given before it.
	/// </summary>
	private static void PassGate(EventRun? run, StepSequence sequence)
	{
		if (run?.Sequence == sequence)
			run.ClearHints();
		MoveOn(sequence, GetNextStep(sequence, sequence.Step));
	}

	/// <summary>
	/// Fails a "gate" step an event's track is on, as its timeout has passed, which ends the hints given before it, as
	/// passing it would, so a reminder after it isn't shown beside them.
	/// </summary>
	private void FailGate(EventRun run, FailCause cause, TimePoint time)
	{
		run.ClearHints();
		FailTrack(run, cause, time);
	}

	/// <summary>
	/// Fails the step an event's track is on: it goes on, skips to a step, or gives up its steps, as its "onFail" says,
	/// carrying out the "finally" steps of the steps it leaves.
	/// </summary>
	private void FailTrack(EventRun run, FailCause cause, TimePoint time)
	{
		var sequence = run.Sequence;
		var (kind, target) = sequence.Source.GetFailure(sequence.Step, cause);
		if (kind == StepFailureKind.Next)
		{
			MoveOn(sequence, GetNextStep(sequence, sequence.Step));
		}
		else if (target is { } skipTo)
		{
			Leave(sequence, skipTo);
		}
		else
		{
			sequence.HasFailed = true;
			if (!sequence.IsUnwinding && sequence.Source.GetBlocksLeft(sequence.Step, sequence.Source.Steps.Count).Count != 0)
				Leave(sequence, sequence.Source.Steps.Count);
			else
				EndRun(run, time);
		}
	}

	/// <summary>
	/// Carries out a step that takes no time and needs no one: setting values, revealing parts of the interface, giving a
	/// hint, skipping the tutorial, or for a step that only stands for others ("call" and "group"), nothing.
	/// </summary>
	private void CarryOutInstant(EventRun? run, Person? person, StepSequence sequence, Step step, int index, TimePoint time)
	{
		switch (step.Kind)
		{
		case StepKind.Set:
			ApplySet(step.Set!, person, run?.Roles ?? ChosenRoles.None.Roles, run?.Groups ?? ChosenRoles.None.Groups);
			break;
		case StepKind.Reveal:
			Reveal(step);
			break;
		case StepKind.Hide:
			Hide(step);
			break;
		case StepKind.Hint when run is not null && run.Sequence == sequence && !m_world.IsHeadless:
			run.AddHint(index);
			break;
		case StepKind.Hint when run is not null && run.Sequence == sequence && m_world.AnswersHints:
			// With no one playing, a stand-in player uses the parts of the interface the hint is about at once. A player
			// couldn't see a part that's still hidden, so the hint would never be shown.
			foreach (var id in (step.Ui ?? []).Where(x => UiParts.IsHidden(x) && !m_world.IsRevealed(x)))
				Log.Warn($"A hint of {run.Event.Id} (step {index}) points at {id}, which hasn't been revealed, so the player couldn't see it.");
			foreach (var id in step.Ui ?? [])
				RaiseHappening(new EventOccurrence(EventOccurrenceKind.UsedUi, id, Person: m_world.Player, Other: step.Role is { } role ? run.Roles.GetValueOrDefault(role) : null));
			// A hint the player doesn't close about a need or chore asks them to click it, which starts it, so the stand-in
			// starts it once they're free to.
			if (!step.Close && m_settings.Needs.FirstOrDefault(x => step.Ui?.Contains(UiParts.ForNeed(x.Id)) is true || step.Ui?.Contains(UiParts.ForChore(x.Id)) is true) is { } hinted)
			{
				m_standInStart = hinted;
				m_isStandInWalking = false;
			}
			AnswerDestinationHint(step, run);
			InterruptStandIn(time);
			break;
		case StepKind.SkipTutorial:
			SkipTutorial(time);
			break;
		}
	}

	/// <summary>
	/// Has the stand-in player answering hints choose a destination as a hint asks: the quarter its text names (as choosing
	/// it from Go to or on the map would), or the home of the one it's about, from Head there. A hint about the way to a
	/// destination they chose this way has them walk there.
	/// </summary>
	private void AnswerDestinationHint(Step step, EventRun run)
	{
		var ui = step.Ui ?? [];
		var player = m_world.Player;
		var place = ui.Contains(UiParts.HeadThere) && step.Role is { } role && run.Roles.GetValueOrDefault(role) is { } other ? other.Home :
			step.Text is { } text && s_quarterPlaceholder.Match(text.Text) is { Success: true } match
				? m_world.Locations.FirstOrDefault(x => x.Template is QuarterTemplate quarter && quarter.Kind == match.Groups[1].Value)
				: null;
		if (place is not null && place != player.Location)
		{
			m_world.SetPlayerDestination(place);
			m_standInDestination = place;
		}
		if (ui.Contains(UiParts.Way) && player.Destination is { } destination && destination == m_standInDestination)
		{
			m_isStandInWalking = true;
			m_standInStart = null;
		}
	}

	/// <summary>
	/// Has the stand-in player stop the task they're in the middle of to do what a hint asked, as clicking would at once,
	/// unless an event's steps are keeping them busy, in which case they do it once those let them go.
	/// </summary>
	private void InterruptStandIn(TimePoint time)
	{
		var player = m_world.Player;
		if ((m_standInStart is not null || m_isStandInWalking) && !IsForced(player))
		{
			if (player.TaskEnd is not null)
			{
				player.UpdateNeeds(time);
				player.IsAtWork = false;
				player.DropTasks(time);
				if (player.Current is { } current)
					current.IsCarriedOut = false;
			}

			if (player.TaskEnd is null)
				Continue(player, time);
		}
	}

	/// <summary>
	/// Sets the values a "set" step sets: of the one carrying out the steps, the rest of their household, where they are,
	/// the world, and the event's roles (each person in a group role).
	/// </summary>
	private void ApplySet(StepSet set, Person? person, IReadOnlyDictionary<string, Person> roles, IReadOnlyDictionary<string, IReadOnlyList<Person>> groups)
	{
		if (person is not null)
		{
			if (set.Self is { } self)
				ApplyChanges(self, person);
			if (set.Household is { } household)
			{
				foreach (var member in person.Family.Members.Where(x => x != person))
					ApplyChanges(household, member);
			}

			if (set.Location is { } location)
				ApplyChanges(location, person.Location.Properties);
		}

		if (set.World is { } world)
			ApplyChanges(world, m_world.State.Properties);
		foreach (var (name, changes) in set.People ?? new Dictionary<string, PropertyChanges?>())
		{
			if (changes is not null && roles.TryGetValue(name, out var role))
				ApplyChanges(changes, role);
			else if (changes is not null && groups.TryGetValue(name, out var group))
			{
				foreach (var member in group)
					ApplyChanges(changes, member);
			}
		}

		foreach (var (id, name) in set.Cast ?? new Dictionary<string, string>())
		{
			if ((name == StepSet.SelfName ? person : roles.GetValueOrDefault(name)) is { } cast)
				m_world.SetCast(id, cast);
		}
	}


	/// <summary>
	/// Sets the values of a character's properties and changes their needs.
	/// </summary>
	private void ApplyChanges(PropertyChanges changes, Person person)
	{
		foreach (var (id, value) in changes.Values ?? new Dictionary<string, string>())
			person.SetValue(id, value);
		foreach (var (id, isSet) in changes.Flags ?? new Dictionary<string, bool>())
			person.SetFlag(id, isSet);
		foreach (var (id, number) in changes.Numbers ?? new Dictionary<string, int>())
			person.SetInteger(id, number);
		foreach (var (id, change) in changes.Needs ?? new Dictionary<string, NeedChange?>())
		{
			if (change is null || m_settings.Needs.FirstOrDefault(x => x.Id == id) is not { } need || !HasNeed(person, need))
				continue;
			if (change.Level is { } levelId && need.Levels?.FirstOrDefault(x => x.Id == levelId) is { } level)
				person.SetLevel(need, level.Minimum);
			else if (change.Value is { } value)
				person.SetLevel(need, value);
			else if (change.Done is { } done)
			{
				foreach (var member in need.SharedByFamily ? person.Family.Members.Where(x => x != person) : [])
					member.SetProgress(need, 0);
				person.SetProgress(need, done.Minutes);
			}
		}
	}

	/// <summary>
	/// Sets the values of a location's or the world's properties.
	/// </summary>
	private static void ApplyChanges(PropertyChanges changes, PropertyValues values)
	{
		foreach (var (id, value) in changes.Values ?? new Dictionary<string, string>())
			values.SetValueId(id, value);
		foreach (var (id, isSet) in changes.Flags ?? new Dictionary<string, bool>())
			values.Set(id, isSet);
		foreach (var (id, number) in changes.Numbers ?? new Dictionary<string, int>())
			values.Set(id, number);
	}

	/// <summary>
	/// Gives one of an event's roles the steps of one of its "direct" steps to carry out, with the one the event is for as
	/// their partner, or for a group role, each person in it their own copy of them. They're forced, taking over from what
	/// they were doing, or once they're done with another event's steps.
	/// </summary>
	private void StartDirected(EventRun run, int directStep, TimePoint time)
	{
		var step = run.Sequence.Source.Steps[directStep];
		if (step.Role is not { } role)
			return;

		foreach (var person in run.GetPeople(role))
		{
			var sequence = new StepSequence(run.Event.GetDirected(directStep)) { Run = run, Partner = run.Subject };
			TakeOver(person, sequence, time);
		}
	}

	/// <summary>
	/// Whether the steps one of an event's "direct" steps gave a role are still being carried out (for a group role, by
	/// anyone in it).
	/// </summary>
	private static bool IsDirectedRunning(EventRun run, int directStep) =>
		run.Roles.Values.Concat(run.Groups.Values.SelectMany(x => x)).Any(person => person.Sequences.Any(x => x.Run == run && x.Source is DirectedSteps directed && directed.DirectStep == directStep));

	/// <summary>
	/// Has someone carry out steps an event gave them, which become their current sequence. What they were doing stops: the
	/// player's steps are put on hold, and anyone else's current step fails as "interrupted" (finishing up first, if it
	/// gives up steps with "finally" steps). Someone carrying out another event's steps carries these out once they're done.
	/// The game carries the steps out for the player, other than those that ask them something.
	/// </summary>
	private void TakeOver(Person person, StepSequence sequence, TimePoint time)
	{
		var current = person.Current;
		if (current is not null && IsForced(person))
		{
			person.AddSequence(sequence);
			person.MakeCurrent(current);
			return;
		}

		person.UpdateNeeds(time);
		var isAutomatic = m_world.IsAutomatic(person);
		if (isAutomatic)
			person.IsAtWork = false;
		person.DropTasks(time);
		// A stand-in player answering hints keeps their steps on hold, as the player would, so they carry on with them
		// once the event's steps are done.
		if (current is not null && isAutomatic && !(person.IsPlayer && m_world.AnswersHints))
		{
			if (current.Role == SequenceRole.Steps && current.HasSetOff)
			{
				current.IsCarriedOut = false;
				FailStep(person, current, FailCause.Interrupted, time);
			}
			else
			{
				EndSequence(person, current, time);
			}

			Release(person, time);
		}
		else if (current is not null)
		{
			// The player's steps on hold are theirs to take up again, as when anything else stops what's being done for
			// them. The step they were on is checked again then, rather than counted as done with its tasks dropped.
			current.IsCarriedOut = false;
			current.Takeover = StepTakeover.None;
		}

		person.AddSequence(sequence);
		sequence.Place = person.Location;
		if (!isAutomatic)
			sequence.Takeover = StepTakeover.All;

		// Steps that were given up and are finishing up do that first.
		if (current is { IsFinishingUp: true } && person.Sequences.Contains(current))
			person.MakeCurrent(current);
		if (person.TaskEnd is null)
			Continue(person, time);
	}

	/// <summary>
	/// Takes an event's own sequence back from the one it's for when it reaches a step that holds no one up (a "gate" step,
	/// or a "direct" step that waits for the role), so it carries on on its own. What they were doing before carries on.
	/// </summary>
	private static void GiveBack(Person person, StepSequence sequence)
	{
		person.RemoveSequence(sequence);
		sequence.Takeover = StepTakeover.None;
		sequence.Place = null;
		if (person.Current is { Place: null } resumed)
			resumed.Place = person.Location;
	}

	/// <summary>
	/// Whether an event's own sequence, on the one it's for, has reached a step that holds no one up, so it goes back to
	/// running on its own: a "gate" step, a "direct" step that waits, or a hint the player closes.
	/// </summary>
	private static bool IsTrackStep(StepSequence sequence) =>
		sequence.Run?.Sequence == sequence && sequence.CurrentStep is { Kind: StepKind.Gate } or { Kind: StepKind.Direct, Waits: true } or { Kind: StepKind.Hint, Close: true };

	/// <summary>
	/// Ends a running event once its steps are done or given up: it's taken out of the world with its hints, the steps its
	/// "direct" steps gave roles that haven't finished are given up, and it's marked as finished, which other events can wait
	/// for. Skipping it (for a tutorial event, when the tutorial is skipped) ends everything at once, without "finally"
	/// steps.
	/// </summary>
	private void EndRun(EventRun run, TimePoint time, bool isSkipped = false)
	{
		if (!m_world.EventRuns.Contains(run))
			return;

		m_world.RemoveEventRun(run);
		run.ClearHints();
		if (run.Subject is { } subject && subject.Sequences.Contains(run.Sequence))
			EndSequence(subject, run.Sequence, time);

		foreach (var person in m_world.People)
		{
			foreach (var directed in person.Sequences.Where(x => x.Run == run && x != run.Sequence).ToList())
			{
				if (isSkipped || !GiveUp(person, directed, time))
					EndSequence(person, directed, time);
				directed.Run = null;
				if (person.TaskEnd is null)
					Continue(person, time);
			}
		}

		if (!isSkipped)
		{
			m_world.State.GetEventStatus(run.Event).HasFinished = true;
			RaiseHappening(new EventOccurrence(EventOccurrenceKind.EventFinished, run.Event.Id, Person: run.Subject));
		}

		m_world.OnEventStepped(new EventStepEventArgs(isSkipped ? EventStepKind.Skipped : run.Sequence.HasFailed ? EventStepKind.Failed : EventStepKind.Ended, run.Event, run.Subject, time) { Run = run });
	}

	/// <summary>
	/// Tells anyone watching events run that one of an event's sequences (its track, or the steps it gave someone) has
	/// reached a step, once each time it reaches one.
	/// </summary>
	internal void AnnounceStep(EventRun run, StepSequence sequence, Person? person, int index, TimePoint time)
	{
		if (sequence.AnnouncedStep == index)
			return;

		sequence.AnnouncedStep = index;
		m_world.OnEventStepped(new EventStepEventArgs(EventStepKind.Step, run.Event, run.Subject, time)
		{
			Run = run, Person = person, Directed = sequence.Source is DirectedSteps directed ? directed.DirectStep : null, Step = index,
			StepKind = sequence.Source.Steps[index].Kind,
		});
	}

	/// <summary>
	/// Carries out a "reveal" step: reveals the parts of the interface and the hidden houses it names. Routes are worked
	/// out again, since new places can be reached.
	/// </summary>
	private void Reveal(Step step)
	{
		m_world.State.Reveal(step.Ui ?? []);
		var places = (step.Places ?? []).ToHashSet(StringComparer.Ordinal);
		var revealed = m_world.Locations.Where(x => x.IsHidden && places.Contains(x.Template.Id)).ToList();
		foreach (var location in revealed)
			location.IsHidden = false;
		if (revealed.Count != 0)
			OnPlacesChanged();
	}

	/// <summary>
	/// Carries out a "hide" step: hides the houses it names. Anyone inside can still leave, but no one else can find their
	/// way in. Routes are worked out again, since places can no longer be reached.
	/// </summary>
	private void Hide(Step step)
	{
		var places = (step.Places ?? []).ToHashSet(StringComparer.Ordinal);
		var hidden = m_world.Locations.Where(x => !x.IsHidden && places.Contains(x.Template.Id)).ToList();
		foreach (var location in hidden)
			location.IsHidden = true;
		if (hidden.Count != 0)
			OnPlacesChanged();
	}

	private void OnPlacesChanged()
	{
		m_distances.Clear();
		m_world.OnPlacesChanged();
	}

	/// <summary>
	/// Has anyone waiting in steps an event gave them carry on once what they wait for is met: a "wait" step's condition, or
	/// a "gate" step's condition, delay, or timeout. Returns whether anyone did.
	/// </summary>
	private bool ContinueWaiting(TimePoint time)
	{
		var isChanged = false;
		foreach (var person in m_world.People)
		{
			if (person.Current is not { CurrentStep: { } step } sequence || (sequence.Run is null && step.Kind != StepKind.Wait) || person.CurrentTask is not BusyTask)
				continue;

			var context = CreateEventContext(person, sequence, time);
			var isOver = step.Kind switch
			{
				StepKind.Wait => step.Until is { } until && Condition.IsMet(until, context),
				StepKind.Gate => CheckGate(sequence, step, context, time).State != StepState.NotDone,
				_ => false,
			};
			if (isOver)
			{
				person.UpdateNeeds(time);
				person.SetTasks([]);
				Continue(person, time);
				isChanged = true;
			}
		}

		return isChanged;
	}

	/// <summary>
	/// Gets what the conditions of an event's steps are checked against: the one carrying them out (the one it's for, a
	/// role it directs, or no one for the world), their partner, where they are, the world, and their steps.
	/// </summary>
	private ConditionContext CreateEventContext(Person? person, StepSequence sequence, TimePoint time) =>
		person is null ? new ConditionContext { World = m_world.GetConditionSubject(time) } : CreateContext(person, sequence.Partner, time, sequence.Source, sequence);

	/// <summary>
	/// Works out the minutes of the day that whether events' conditions are met can change at, from the calendar's days,
	/// parts of the day, and skies, and the times of day the conditions of events and of the steps they carry out check;
	/// and the limits of needs those conditions check.
	/// </summary>
	private void FindEventChanges()
	{
		var minutes = new SortedSet<int> { 0 };
		var calendar = m_world.GameData.CalendarSettings;
		foreach (var part in calendar.DayParts)
			minutes.Add(part.Start * 60);
		foreach (var sky in calendar.Skies)
			minutes.Add(calendar.GetSkyStart(sky));

		// Conditions "wait" steps wait for are checked then too.
		var conditions = new List<Condition>();
		conditions.AddRange(m_settings.Needs.SelectMany(x => x.Steps).Concat(m_settings.StepLists.SelectMany(x => x.Steps ?? [])).Select(x => x?.Until).OfType<Condition>());
		foreach (var gameEvent in m_world.GameData.Schedules.Events)
		{
			if (gameEvent.Trigger?.When is { } when)
				conditions.Add(when);
			foreach (var step in gameEvent.Source.Steps.Concat(Enumerable.Range(0, gameEvent.Source.Steps.Count).Where(x => gameEvent.Source.Steps[x].Kind == StepKind.Direct).SelectMany(x => gameEvent.GetDirected(x).Steps)))
			{
				if (step.When is { } stepWhen)
					conditions.Add(stepWhen);
				if (step.Until is { } until)
					conditions.Add(until);
			}
		}

		foreach (var condition in conditions.SelectMany(x => x.GetAll()))
		{
			if (condition.World?.Time is { } range)
				minutes.UnionWith(range.Changes);

			// Whether a need is open changes as its hours start and end, or for work, any profession's work hours.
			if (condition.Steps?.Open is { } openId && m_settings.Needs.FirstOrDefault(x => x.Id == openId) is { Start: { } start, End: { } end } open)
			{
				minutes.Add(start * 60);
				minutes.Add(end % 24 * 60);
				if (open.IsWork)
				{
					foreach (var hours in m_world.GameData.Professions.Select(x => x.WorkHours).OfType<Hours>())
					{
						minutes.Add(hours.Start * 60);
						minutes.Add(hours.End % 24 * 60);
					}
				}
			}
			foreach (var (needId, check) in (condition.Self?.Needs ?? new Dictionary<string, NeedCheck>()).Concat(condition.Other?.Needs ?? new Dictionary<string, NeedCheck>()))
			{
				if (check is null || m_settings.Needs.FirstOrDefault(x => x.Id == needId) is not { } need)
					continue;
				if (!m_needLimits.TryGetValue(need, out var limits))
					m_needLimits[need] = limits = [];
				if (check.Levels is not null)
					limits.UnionWith((need.Levels ?? []).Select(x => x.Minimum));
				if (check.Value is { } value)
				{
					if (value.Minimum is { } minimum)
						limits.Add(minimum);
					if (value.Maximum is { } maximum)
						limits.Add(maximum + 1);
				}

				if (check.Done is { } done)
				{
					if (done.Minimum is { } minimum)
						limits.Add(minimum.Minutes);
					if (done.Maximum is { } maximum)
						limits.Add(maximum.Minutes + 1);
				}

				if (check.Met is not null)
					limits.Add(double.NaN);
			}
		}

		m_checkMinutes = [.. minutes.Where(x => x is >= 0 and < MinutesPerDay)];
		m_hasEventConditions = m_world.GameData.Schedules.Events.Count != 0 || conditions.Count != 0;
	}

	/// <summary>
	/// Gets when the first of a person's needs that events' conditions check would next reach one of the limits they check,
	/// at the rate it's changing now: a level need rising or falling, or a quota measured in time they're spending time on.
	/// Returns null if none would.
	/// </summary>
	private TimePoint? GetNextNeedLimit(Person person, TimePoint after)
	{
		TimePoint? next = null;
		var active = person.ActiveNeed;
		foreach (var (need, limits) in m_needLimits)
		{
			double current;
			double perMinute;
			if (need.Kind == NeedKind.Level)
			{
				current = person.GetLevel(need);
				perMinute = need == active ? -person.GetSatisfyPerHour(need) / 60 : active is not null && need.PausedBy?.Contains(active.Id, StringComparer.Ordinal) == true ? 0 : need.PerHour!.Value / 60;
			}
			else if (need == active && !need.IsRuns)
			{
				var people = need.SharedByFamily ? person.Family.Members : [person];
				current = people.Sum(x => x.GetProgress(need));
				perMinute = 1;
			}
			else
			{
				continue;
			}

			foreach (var limit in limits.Select(x => double.IsNaN(x) ? need.GetQuotaMinutes(need.SharedByFamily ? person.Family.Members.Count : 1) : x))
			{
				var minutes = perMinute == 0 ? double.PositiveInfinity : (limit - current) / perMinute;
				if (minutes > 0 && minutes < MinutesPerDay && m_calendar.AddMinutes(after, (long) Math.Ceiling(minutes)) is var reached && (next is null || reached < next))
					next = reached;
			}
		}

		return next;
	}

	/// <summary>
	/// Has the player go on from the narration they're being told: once they've read it, its minutes pass, which nothing
	/// interrupts. Returns whether they were being told any.
	/// </summary>
	internal bool ContinueNarration(Person player, TimePoint time)
	{
		if (player.Current is not { CurrentStep: { Kind: StepKind.Narrate } step, IsCarriedOut: false } sequence)
			return false;

		Apply(player, sequence, s_narrateHandler.CarryOut(this, new StepContext(player, sequence, step, sequence.Step, time)), time);
		Continue(player, time);
		return true;
	}

	/// <summary>
	/// Whether the player is being told narration they haven't gone on from yet.
	/// </summary>
	internal static bool IsNarrating(Person player) => player.Current is { CurrentStep.Kind: StepKind.Narrate, IsCarriedOut: false, Run: not null };

	/// <summary>
	/// Gets how many minutes someone waiting for something to be met waits before it's checked again, if nothing checks it
	/// sooner: until events are next checked (or the time given, if it's sooner), or an hour at most.
	/// </summary>
	private int GetWaitingMinutes(TimePoint time, TimePoint? until = null)
	{
		var next = GetNextEventCheck(time);
		var end = until is not null && (next is null || until < next) ? until : next;
		return end is null ? 60 : (int) Math.Clamp(m_calendar.GetTotalMinutes(end - time), 1, 60);
	}

	/// <summary>
	/// "gate": only in events. Done once its condition is met (with nothing to wait to happen), or once its delay has
	/// passed, and fails as "timeout" once its timeout has passed. The track of an event waits at one without the one it's
	/// for, so this is only for the steps a "direct" step gives a role, who waits where they are meanwhile.
	/// </summary>
	private sealed class GateHandler : StepHandler
	{
		public override StepCheck Check(Scheduler scheduler, StepContext context) =>
			scheduler.CheckGate(context.Sequence, context.Step, scheduler.CreateEventContext(context.Person, context.Sequence, context.Time), context.Time);

		public override StepWork CarryOut(Scheduler scheduler, StepContext context) =>
			StepWork.Give([new BusyTask(scheduler.GetWaitingMinutes(context.Time, context.Sequence.Until), context.Index)]);

		public override StepCheck AfterTasks(Scheduler scheduler, StepContext context) => Check(scheduler, context);

		public override bool IsForPlayer(Scheduler scheduler, StepContext context) => true;
	}

	/// <summary>
	/// "narrate": only in events for the player. Tells the player its text, and once they've read it, its minutes pass.
	/// </summary>
	private sealed class NarrateHandler : StepHandler
	{
		public override StepWork CarryOut(Scheduler scheduler, StepContext context)
		{
			scheduler.m_world.OnEventStoryTold(context.Person, context.Sequence, context.Index, null, context.Time);
			return context.Step.Minutes is { } amount ? StepWork.Give([new BusyTask(Math.Max((int) amount.GetAmount(0), 1), context.Index)]) : StepWork.Done;
		}

		public override bool IsAskingPlayer(Scheduler scheduler, StepContext context) => !context.Sequence.IsCarriedOut;
	}

	/// <summary>
	/// "set", "reveal", "hint", and "skipTutorial": only in events. Carried out at once, for everyone as they go.
	/// </summary>
	private sealed class InstantEventHandler : StepHandler
	{
		public override StepWork CarryOut(Scheduler scheduler, StepContext context)
		{
			scheduler.CarryOutInstant(context.Sequence.Run, context.Person, context.Sequence, context.Step, context.Index, context.Time);
			return StepWork.Done;
		}

		public override bool IsForPlayer(Scheduler scheduler, StepContext context) => true;
	}

	/// <summary>
	/// "direct": only in events. Gives one of the event's roles its steps. On the one an event is for, it doesn't wait for
	/// them (one that waits goes back to the event's track first).
	/// </summary>
	private sealed class DirectHandler : StepHandler
	{
		public override StepWork CarryOut(Scheduler scheduler, StepContext context)
		{
			if (context.Sequence.Run is { } run && run.Sequence == context.Sequence)
				scheduler.StartDirected(run, context.Index, context.Time);
			return StepWork.Done;
		}

		public override bool IsForPlayer(Scheduler scheduler, StepContext context) => true;
	}

	private static readonly NarrateHandler s_narrateHandler = new();

	private const int MaxEventRounds = 100;

	// What happened since events were last checked. It's always handled before time moves on, so it's never saved.
	private readonly Collection<EventOccurrence> m_happenings = [];
	private readonly Dictionary<Need, HashSet<double>> m_needLimits = [];
	private IReadOnlyList<int> m_checkMinutes = [0];
	private IReadOnlyList<GameEvent>? m_eventsInOrder;

	private static ILogSource Log { get; } = LogManager.CreateLogSource(nameof(Scheduler));
	private bool m_isCheckingEvents;

	// The need a stand-in player answering hints was asked to start, until they're free to start it. It isn't game state,
	// any more than the player's clicks are: only reports have a stand-in, and they don't save until it's done playing.
	private Need? m_standInStart;

	// Whether the stand-in player is to walk to the destination they chose, once they're free to (not game state either).
	private bool m_isStandInWalking;

	// The destination the stand-in player chose for a hint, which they walk to when a hint shows them the way.
	private Location? m_standInDestination;

	private static readonly Regex s_quarterPlaceholder = new(@"\{" + OtherText.QuarterId + @"\.([^}]+)\}", RegexOptions.CultureInvariant);
	private bool m_hasEventConditions;
}

/// <summary>
/// What kind of thing happened, which events' triggers and "gate" steps can wait for (see <see cref="EventHappening"/>).
/// </summary>
internal enum EventOccurrenceKind
{
	Started,
	Finished,
	Failed,
	Reached,
	UsedUi,
	EventFinished,
	Asked,
}

/// <summary>
/// Something that happened: its kind, the id it's about (a need, a part of the interface, or an event), the kind of step
/// reached, what was put to the player, and who it happened to, if anyone.
/// </summary>
internal sealed record EventOccurrence(EventOccurrenceKind Kind, string? Id, StepKind? Reached = null, Person? Person = null, PlayerAskKind? Asked = null, Person? Other = null)
{
	/// <summary>
	/// Whether it's the happening a trigger or "gate" step waits for. A part of the interface used for one of an event's
	/// roles must be theirs, so it needs the event's roles.
	/// </summary>
	public bool Matches(EventHappening happening, IReadOnlyDictionary<string, Person>? roles = null) => Kind switch
	{
		EventOccurrenceKind.Started => happening.Started == Id,
		EventOccurrenceKind.Finished => happening.Finished == Id,
		EventOccurrenceKind.Failed => happening.Failed == Id,
		EventOccurrenceKind.Reached => happening.Reached is { } kind && kind == Reached && (happening.Need is null || happening.Need == Id),
		EventOccurrenceKind.UsedUi => happening.UsedUi == Id && (happening.Role is null || (Other is not null && roles?.GetValueOrDefault(happening.Role) == Other)),
		EventOccurrenceKind.Asked => happening.Asked is { } asked && (asked == PlayerAskKind.Any || asked == Asked),
		_ => happening.EventFinished == Id,
	};
}

/// <summary>
/// Why an event is or isn't firing now: whether it's running, whether it's armed, whether its trigger's condition is met
/// (a trigger without one is), whether its roles could be filled, and whether its trigger also waits for something to
/// happen, which can't be checked ahead of time.
/// </summary>
public sealed record EventDiagnosis(bool IsRunning, bool IsArmed, bool IsTriggerMet, bool CanFillRoles, bool WaitsForHappening);

/// <summary>
/// What happened to an event, for anyone watching events run, such as the village report.
/// </summary>
public enum EventStepKind
{
	/// <summary>It fired.</summary>
	Fired,

	/// <summary>Its track, or the steps it gave someone, reached a step.</summary>
	Step,

	/// <summary>Its steps are done.</summary>
	Ended,

	/// <summary>Its steps were given up after a step failed.</summary>
	Failed,

	/// <summary>It was ended without its "finally" steps, by being skipped or passed.</summary>
	Skipped,

	/// <summary>It was passed in place of running, carrying out its "onSkip" steps.</summary>
	Passed,
}

/// <summary>
/// Says what happened to an event, and when: who it's for (null for the world), the run (except for one passed without
/// running), and for a step reached, who's carrying it out (null for the event's own track), which "direct" step gave
/// them the steps (null for the event's own steps), the step's index, and its kind.
/// </summary>
public sealed class EventStepEventArgs(EventStepKind kind, GameEvent gameEvent, Person? subject, TimePoint time) : EventArgs
{
	public EventStepKind Kind { get; } = kind;

	public GameEvent Event { get; } = gameEvent;

	public Person? Subject { get; } = subject;

	public TimePoint Time { get; } = time;

	public EventRun? Run { get; init; }

	public Person? Person { get; init; }

	public int? Directed { get; init; }

	public int? Step { get; init; }

	public StepKind? StepKind { get; init; }
}
