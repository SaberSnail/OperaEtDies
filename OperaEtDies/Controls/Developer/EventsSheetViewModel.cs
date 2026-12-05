using System.Text.Json;
using System.Text.Json.Serialization;
using GoldenAnvil.Utility;
using GoldenAnvil.Utility.Calendar;
using OperaEtDies.Data;
using OperaEtDies.GameState;

namespace OperaEtDies.Controls.Developer;

/// <summary>
/// For developers, a sheet showing the state of the story and a way to change it: whether the tutorial is skipped and
/// what's been revealed, the properties of the world and of where the player is, the events running, and every event in
/// the data with why it is or isn't firing. Everything is read from the world and changed through it, so events'
/// triggers fire as they would in play. It holds no state of its own.
/// </summary>
public sealed class EventsSheetViewModel : ViewModelBase, ISheet
{
	public EventsSheetViewModel(GameWorld world)
	{
		m_world = world;
		var gameData = world.GameData;
		WorldProperties = DeveloperPropertyViewModel.CreateAll(gameData.WorldProperties, world.State.Properties.Get, (id, value) => world.SetPropertyValue(world.State.Properties, id, value), Refresh);
		var location = world.Player.Location;
		LocationTitle = OurResources.DeveloperLocationProperties.FormatCurrentCulture(location.Title);
		LocationProperties = DeveloperPropertyViewModel.CreateAll(gameData.LocationProperties, location.Properties.Get, (id, value) => world.SetPropertyValue(location.Properties, id, value), Refresh);
		Events = gameData.Schedules.Events.Select(x => new DeveloperEventViewModel(x, world, Refresh)).ToList();
		Refresh();
	}

	public string Title => OurResources.DeveloperEventsTitle;

	public bool IsFullWidth => false;

	/// <summary>
	/// Whether the tutorial is skipped, and what's been revealed.
	/// </summary>
	public string TutorialText { get; private set; } = "";

	/// <summary>
	/// When events are next checked whether or not anything else happens.
	/// </summary>
	public string NextCheckText { get; private set; } = "";

	public bool CanSkipTutorial => !m_world.State.IsTutorialSkipped;

	public bool CanRevealAll => !m_world.State.IsAllRevealed;

	/// <summary>
	/// The world's properties.
	/// </summary>
	public IReadOnlyList<DeveloperPropertyViewModel> WorldProperties { get; }

	/// <summary>
	/// The heading of the properties of the place the player was when the sheet opened.
	/// </summary>
	public string LocationTitle { get; }

	/// <summary>
	/// The properties of the place the player was when the sheet opened.
	/// </summary>
	public IReadOnlyList<DeveloperPropertyViewModel> LocationProperties { get; }

	public bool HasLocationProperties => LocationProperties.Count != 0;

	/// <summary>
	/// The events running, in the order they fired.
	/// </summary>
	public IReadOnlyList<DeveloperEventRunViewModel> Runs { get; private set; } = [];

	public bool HasNoRuns => Runs.Count == 0;

	/// <summary>
	/// Every event in the data, in its order.
	/// </summary>
	public IReadOnlyList<DeveloperEventViewModel> Events { get; }

	public bool HasNoEvents => Events.Count == 0;

	/// <summary>
	/// Skips the tutorial, as a "skipTutorial" step does.
	/// </summary>
	public void SkipTutorial()
	{
		VerifyAccess();
		m_world.SkipTutorial();
		Refresh();
	}

	/// <summary>
	/// Reveals every part of the interface, without skipping the tutorial.
	/// </summary>
	public void RevealAll()
	{
		VerifyAccess();
		m_world.RevealAll();
		Refresh();
	}

	/// <summary>
	/// Shows everything again, once anything may have changed it.
	/// </summary>
	public void Refresh()
	{
		VerifyAccess();
		var state = m_world.State;
		var calendar = m_world.GameData.Calendar;
		var revealed = state.IsAllRevealed ? OurResources.DeveloperRevealedAll : state.Revealed.Count == 0 ? OurResources.DeveloperNone : string.Join(", ", state.Revealed.Order(StringComparer.Ordinal));
		TutorialText = OurResources.DeveloperTutorialState.FormatCurrentCulture(FormatYesNo(state.IsTutorialSkipped), revealed);
		NextCheckText = m_world.NextEventCheck is { } next ? OurResources.DeveloperNextEventCheck.FormatCurrentCulture(calendar.FormatTime(next, TimeFormat.Long)) : OurResources.DeveloperNoEventCheck;
		Runs = m_world.EventRuns.Select(x => new DeveloperEventRunViewModel(x, m_world, Refresh)).ToList();
		foreach (var item in Events)
			item.Refresh();
		foreach (var property in WorldProperties.Concat(LocationProperties))
			property.Refresh();
		RaisePropertyChanged(nameof(TutorialText), nameof(NextCheckText), nameof(CanSkipTutorial), nameof(CanRevealAll), nameof(Runs), nameof(HasNoRuns));
	}

	internal static string FormatYesNo(bool value) => value ? OurResources.DeveloperYes : OurResources.DeveloperNo;

	internal static string FormatPerson(Person? person) => person?.FullName ?? OurResources.DeveloperEventWorld;

	/// <summary>
	/// Describes something an event waits to happen, as it's written in the data.
	/// </summary>
	internal static string FormatHappening(EventHappening happening) => JsonSerializer.Serialize(happening, s_happeningOptions);

	private static readonly JsonSerializerOptions s_happeningOptions = new()
	{
		PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
		DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
		Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
	};

	private readonly GameWorld m_world;
}

/// <summary>
/// For developers, an event in the data: what it is, what's known about it, and why it is or isn't firing now, with ways
/// to fire it, pass it, and arm it again.
/// </summary>
public sealed class DeveloperEventViewModel : ViewModelBase
{
	internal DeveloperEventViewModel(GameEvent gameEvent, GameWorld world, Action changed)
	{
		m_event = gameEvent;
		m_world = world;
		m_changed = changed;
		Title = OurResources.DeveloperEventSummary.FormatCurrentCulture(gameEvent.Id, FormatEnum(gameEvent.Kind), FormatEnum(gameEvent.Subject), FormatEnum(gameEvent.Repeat));
	}

	/// <summary>
	/// The event's id, kind, who it's for, and how often it fires.
	/// </summary>
	public string Title { get; }

	/// <summary>
	/// What's known about it: whether it has fired and finished, who for, and when it can fire again.
	/// </summary>
	public string StatusText { get; private set; } = "";

	/// <summary>
	/// Why it is or isn't firing now.
	/// </summary>
	public string DiagnosisText { get; private set; } = "";

	public void Fire()
	{
		VerifyAccess();
		m_world.FireEvent(m_event);
		m_changed();
	}

	public void Pass()
	{
		VerifyAccess();
		m_world.PassEvent(m_event);
		m_changed();
	}

	public void Rearm()
	{
		VerifyAccess();
		m_world.RearmEvent(m_event);
		m_changed();
	}

	internal void Refresh()
	{
		var calendar = m_world.GameData.Calendar;
		var status = m_world.State.Events.GetValueOrDefault(m_event.Id);
		var parts = new List<string> { OurResources.DeveloperEventStatus.FormatCurrentCulture(FormatYesNo(status?.HasFired ?? false), FormatYesNo(status?.HasFinished ?? false)) };
		if (status is { FiredFor.Count: > 0 })
			parts.Add(OurResources.DeveloperEventFiredFor.FormatCurrentCulture(string.Join(", ", status.FiredFor.Select(x => x.FullName))));
		if (status is { Cooldowns.Count: > 0 })
			parts.Add(OurResources.DeveloperEventCooldowns.FormatCurrentCulture(string.Join(", ", status.Cooldowns.Select(x => $"{EventsSheetViewModel.FormatPerson(x.Subject)} @ {calendar.FormatTime(x.LastFired, TimeFormat.Long)}"))));
		StatusText = string.Join(" ", parts);

		var diagnosis = m_world.DiagnoseEvent(m_event);
		DiagnosisText = (diagnosis.IsRunning ? OurResources.DeveloperEventRunning + " " : "") +
			OurResources.DeveloperEventDiagnosis.FormatCurrentCulture(FormatYesNo(diagnosis.IsArmed), FormatYesNo(diagnosis.IsTriggerMet), FormatYesNo(diagnosis.CanFillRoles)) +
			(m_event.Trigger?.On is { } on ? " " + OurResources.DeveloperEventWaitsFor.FormatCurrentCulture(EventsSheetViewModel.FormatHappening(on)) : "");
		RaisePropertyChanged(nameof(StatusText), nameof(DiagnosisText));
	}

	private static string FormatYesNo(bool value) => EventsSheetViewModel.FormatYesNo(value);

	private static string FormatEnum<T>(T value)
		where T : struct, Enum => JsonNamingPolicy.CamelCase.ConvertName(value.ToString());

	private readonly GameEvent m_event;
	private readonly GameWorld m_world;
	private readonly Action m_changed;
}

/// <summary>
/// For developers, an event that's running: who it's for, its roles, the step it's on, what a gate is waiting for, the
/// hints it's giving, and the steps it gave roles, with ways to end it and to pass the gate it's at.
/// </summary>
public sealed class DeveloperEventRunViewModel : ViewModelBase
{
	internal DeveloperEventRunViewModel(EventRun run, GameWorld world, Action changed)
	{
		m_run = run;
		m_world = world;
		m_changed = changed;
		var calendar = world.GameData.Calendar;
		var sequence = run.Sequence;
		var step = sequence.CurrentStep;
		Title = OurResources.DeveloperRunSummary.FormatCurrentCulture(run.Event.Id, EventsSheetViewModel.FormatPerson(run.Subject), sequence.Step,
			step is null ? "" : JsonNamingPolicy.CamelCase.ConvertName(step.Kind.ToString()));

		var details = new List<string>();
		if (run.Roles.Count + run.Groups.Count != 0)
		{
			// A group role lists its people while there are few of them, and otherwise says how many there are.
			var groups = run.Groups.Select(x => $"{x.Key} = " + (x.Value.Count is > 0 and <= MaxGroupNames ? $"({string.Join(", ", x.Value.Select(y => y.FullName))})" : OurResources.DeveloperGroupCount.FormatCurrentCulture(x.Value.Count)));
			details.Add(OurResources.DeveloperRunRoles.FormatCurrentCulture(string.Join(", ", run.Roles.Select(x => $"{x.Key} = {x.Value.FullName}").Concat(groups))));
		}
		if (step is { Kind: StepKind.Gate } && !run.IsOnSubject)
		{
			IsAtGate = true;
			var waits = new List<string>();
			if (step.Until is not null)
				waits.Add(OurResources.DeveloperGateCondition);
			if (step.On is { } on)
				waits.Add(EventsSheetViewModel.FormatHappening(on));
			if (sequence.Until is { } until)
				waits.Add(OurResources.DeveloperGateUntil.FormatCurrentCulture(calendar.FormatTime(until, TimeFormat.Long)));
			details.Add(OurResources.DeveloperRunGate.FormatCurrentCulture(string.Join(", ", waits)));
		}

		if (run.IsOnSubject)
			details.Add(OurResources.DeveloperRunOnSubject);
		if (run.Hints.Count != 0)
			details.Add(OurResources.DeveloperRunHints.FormatCurrentCulture(string.Join(", ", run.Hints)));
		foreach (var person in world.People)
		{
			foreach (var directed in person.Sequences.Where(x => x.Run == run && x != sequence && x.Source is DirectedSteps))
				details.Add(OurResources.DeveloperRunDirected.FormatCurrentCulture(person.FullName, directed.Step, ((DirectedSteps) directed.Source).DirectStep));
		}

		Details = details;
	}

	/// <summary>
	/// The event, who it's for, and the step it's on.
	/// </summary>
	public string Title { get; }

	/// <summary>
	/// Its roles, what its gate is waiting for, its hints, and the steps it gave roles.
	/// </summary>
	public IReadOnlyList<string> Details { get; }

	/// <summary>
	/// Whether its track is waiting at a gate.
	/// </summary>
	public bool IsAtGate { get; }

	public void End()
	{
		VerifyAccess();
		m_world.EndEventRun(m_run);
		m_changed();
	}

	public void PassGate()
	{
		VerifyAccess();
		m_world.PassEventGate(m_run);
		m_changed();
	}

	public bool CanPassGate() => IsAtGate;

	private const int MaxGroupNames = 5;

	private readonly EventRun m_run;
	private readonly GameWorld m_world;
	private readonly Action m_changed;
}
