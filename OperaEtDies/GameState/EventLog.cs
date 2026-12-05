using System.Collections.ObjectModel;
using GoldenAnvil.Utility;
using GoldenAnvil.Utility.Calendar;
using OperaEtDies.Data;

namespace OperaEtDies.GameState;

/// <summary>
/// What the player has seen happen: everything that happened to anyone in the player's location while they were there,
/// including the player themselves, oldest first. Only the most recent <see cref="MaxEntries"/> are kept.
/// </summary>
public sealed class EventLog : NotifyPropertyChangedBase, IWorldObject
{
	internal EventLog(WorldId id, IEnumerable<LogEntry> entries)
	{
		Id = id;
		m_entries = [.. entries];
		Entries = new ReadOnlyObservableCollection<LogEntry>(m_entries);
	}

	/// <summary>
	/// The most entries kept. Adding another drops the oldest.
	/// </summary>
	public const int MaxEntries = 500;

	public WorldId Id { get; }

	/// <summary>
	/// The entries, oldest first.
	/// </summary>
	public ReadOnlyObservableCollection<LogEntry> Entries { get; }

	/// <summary>
	/// Adds an entry, dropping the oldest once there are too many.
	/// </summary>
	internal void Add(LogEntry entry)
	{
		m_entries.Add(entry);
		while (m_entries.Count > MaxEntries)
			m_entries.RemoveAt(0);
	}

	/// <summary>
	/// Gets the latest entry about someone (as the one it happened to), of those that match, if given, or null if there's
	/// none.
	/// </summary>
	internal LogEntry? GetLatest(Person person, Func<LogEntry, bool>? isMatch = null)
	{
		for (var index = m_entries.Count - 1; index >= 0; index--)
		{
			if (m_entries[index].Person == person && (isMatch?.Invoke(m_entries[index]) ?? true))
				return m_entries[index];
		}

		return null;
	}

	public WorldObjectRecord CreateRecord() => new EventLogRecord(Id, m_entries.Select(x => x.CreateRecord()).ToList());

	private readonly ObservableCollection<LogEntry> m_entries;
}

/// <summary>
/// Something the player saw happen. What else it holds depends on its kind. Its text is built from these when it's shown.
/// </summary>
/// <param name="Time">When it happened.</param>
/// <param name="Kind">What happened.</param>
/// <param name="Person">Who it happened to.</param>
/// <param name="Location">Where it happened.</param>
/// <param name="Other">Anyone else it involved, such as who they talked with, waited for, or followed, for
/// <see cref="LogEntryKind.Busy"/>, the partner its activity names, and for <see cref="LogEntryKind.Failed"/>, who it was
/// down to (who said no, didn't come, or was too shy), if anyone in particular.</param>
/// <param name="Place">For <see cref="LogEntryKind.Arrived"/>, where they came from, and for <see cref="LogEntryKind.Left"/>,
/// where they went.</param>
/// <param name="Need">For <see cref="LogEntryKind.Busy"/>, the need they spent time on, and for
/// <see cref="LogEntryKind.Failed"/>, the need whose step failed.</param>
/// <param name="Step">The index of the step in <paramref name="Need"/>'s steps: the "do" step they spent time on, or the
/// step that failed.</param>
/// <param name="Cause">For <see cref="LogEntryKind.Failed"/>, why the step failed.</param>
/// <param name="EventStep">For <see cref="LogEntryKind.Narrated"/>, the "narrate" step, for <see cref="LogEntryKind.Chose"/>,
/// the "choose" step and the option chosen, and for <see cref="LogEntryKind.Busy"/>, the event's step they spent time on, in
/// place of <paramref name="Need"/> and <paramref name="Step"/>.</param>
/// <param name="Roles">With <paramref name="EventStep"/>, the people in the event's roles, by name, which its text can name.</param>
public sealed record LogEntry(TimePoint Time, LogEntryKind Kind, Person Person, Location Location, Person? Other = null, Location? Place = null, Need? Need = null, int? Step = null,
	FailCause? Cause = null, EventStepRef? EventStep = null, IReadOnlyDictionary<string, Person>? Roles = null)
{
	internal LogEntryRecord CreateRecord() => new(Time.SaveToString(), Kind, Person.Id, Location.Id, Other?.Id, Place?.Id, Need?.Id, Step, Cause, EventStep?.CreateRecord(),
		Roles is null || Roles.Count == 0 ? null : Roles.ToDictionary(x => x.Key, x => x.Value.Id, StringComparer.Ordinal));

	/// <summary>
	/// Whether it's the same as another entry, other than when it happened.
	/// </summary>
	public bool IsSameAs(LogEntry other) =>
		other is not null && Kind == other.Kind && Person == other.Person && Location == other.Location && Other == other.Other && Place == other.Place && Need == other.Need &&
		Step == other.Step && Cause == other.Cause && EventStep == other.EventStep &&
		(Roles ?? s_noRoles).Count == (other.Roles ?? s_noRoles).Count && (Roles ?? s_noRoles).All(x => other.Roles!.GetValueOrDefault(x.Key) == x.Value);

	private static readonly Dictionary<string, Person> s_noRoles = [];
}

/// <summary>
/// What happened, for a <see cref="LogEntry"/>.
/// </summary>
public enum LogEntryKind
{
	/// <summary>
	/// Someone arrived, from <see cref="LogEntry.Place"/>. For the player, they arrived at <see cref="LogEntry.Location"/>.
	/// </summary>
	Arrived,

	/// <summary>
	/// Someone left, for <see cref="LogEntry.Place"/>.
	/// </summary>
	Left,

	/// <summary>
	/// Someone started spending time on a need.
	/// </summary>
	Busy,

	/// <summary>
	/// Someone started being idle, with nothing to do.
	/// </summary>
	Idle,

	/// <summary>
	/// Someone started changing clothes.
	/// </summary>
	ChangingClothes,

	/// <summary>
	/// Someone started talking with <see cref="LogEntry.Other"/>.
	/// </summary>
	Talking,

	/// <summary>
	/// Someone started waiting for <see cref="LogEntry.Other"/>, who they called out to or asked something.
	/// </summary>
	Waiting,

	/// <summary>
	/// Someone started waiting to meet <see cref="LogEntry.Other"/> for an appointment.
	/// </summary>
	Meeting,

	/// <summary>
	/// Someone started following <see cref="LogEntry.Other"/>.
	/// </summary>
	Following,

	/// <summary>
	/// A step of someone's failed.
	/// </summary>
	Failed,

	/// <summary>
	/// Someone the player was to meet gave up waiting for them.
	/// </summary>
	GaveUpWaiting,

	/// <summary>
	/// Someone the player was to meet never came.
	/// </summary>
	NeverCame,

	/// <summary>
	/// Someone started changing into more clothes, being less covered than they were comfortable with.
	/// </summary>
	CoveringUp,

	/// <summary>
	/// Someone started heading home to cover up, with no clothes at hand that were enough.
	/// </summary>
	Retreating,

	/// <summary>
	/// Someone looked embarrassed at being less covered than they were comfortable with, with no way to cover up, or only
	/// people passing through to see them.
	/// </summary>
	Embarrassed,

	/// <summary>
	/// Someone started waiting for others to leave before changing.
	/// </summary>
	WaitingForPrivacy,

	/// <summary>
	/// The player found themselves less covered than they were comfortable with.
	/// </summary>
	Exposed,

	/// <summary>
	/// The player was told the narration of an event's "narrate" step (<see cref="LogEntry.EventStep"/>), or their
	/// character's thoughts.
	/// </summary>
	Narrated,

	/// <summary>
	/// The player chose an option of an event's "choose" step (<see cref="LogEntry.EventStep"/>).
	/// </summary>
	Chose,
}

/// <summary>
/// The saved form of the event log.
/// </summary>
public sealed record EventLogRecord(WorldId Id, IReadOnlyList<LogEntryRecord> Entries) : WorldObjectRecord(Id)
{
	internal override IWorldObject Create(WorldLoader loader) => new EventLog(Id, (Entries ?? []).Select(x => x.Load(loader, Id)).ToList());
}

/// <summary>
/// The saved form of an entry in the event log.
/// </summary>
public sealed record LogEntryRecord(string Time, LogEntryKind Kind, WorldId Person, WorldId Location, WorldId? Other = null, WorldId? Place = null, string? Need = null, int? Step = null,
	FailCause? Cause = null, EventStepRefRecord? EventStep = null, IReadOnlyDictionary<string, WorldId>? Roles = null)
{
	internal LogEntry Load(WorldLoader loader, WorldId log)
	{
		var need = Need is null ? null : loader.GameData.Schedules.Needs.FirstOrDefault(x => x.Id == Need) ?? throw new SaveLoadException(OurResources.SaveDataNotFound.FormatCurrentCulture("need", Need));
		if (Step is { } step && (need is null || step < 0 || step >= need.Steps.Count))
			throw new SaveLoadException(OurResources.SaveLogEntryInvalid.FormatCurrentCulture(log, Time));

		// Narration and choices are of an event's step of their kind, and only they and time spent on an event's step have one.
		var eventStep = EventStep?.Load(loader, () => new SaveLoadException(OurResources.SaveLogEntryInvalid.FormatCurrentCulture(log, Time)));
		var isEventStepValid = Kind switch
		{
			LogEntryKind.Narrated => eventStep is { Data.Kind: StepKind.Narrate, Option: null },
			LogEntryKind.Chose => eventStep is { Data.Kind: StepKind.Choose, Option: not null },
			LogEntryKind.Busy => eventStep is null || (eventStep.Option is null && need is null),
			_ => eventStep is null,
		};
		if (!isEventStepValid || (Roles is not null && eventStep is null))
			throw new SaveLoadException(OurResources.SaveLogEntryInvalid.FormatCurrentCulture(log, Time));

		var roles = Roles?.ToDictionary(x => x.Key, x => loader.Get<Person>(x.Value), StringComparer.Ordinal);
		return new LogEntry(loader.LoadTime(Time), Kind, loader.Get<Person>(Person), loader.Get<Location>(Location), Other is { } other ? loader.Get<Person>(other) : null,
			Place is { } place ? loader.Get<Location>(place) : null, need, Step, Cause, eventStep, roles);
	}
}
