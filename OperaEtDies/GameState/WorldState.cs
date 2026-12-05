using System.Text.Json;
using GoldenAnvil.Utility;
using GoldenAnvil.Utility.Calendar;
using OperaEtDies.Data;

namespace OperaEtDies.GameState;

/// <summary>
/// The state of the world as a whole: when the game started, and the values of the world's properties.
/// </summary>
public sealed class WorldState : NotifyPropertyChangedBase, IWorldObject
{
	internal WorldState(WorldId id, TimePoint startTime, PropertyValues properties)
	{
		Id = id;
		StartTime = startTime;
		Properties = properties;
	}

	public WorldId Id { get; }

	/// <summary>
	/// When the game started: midnight on its first day.
	/// </summary>
	public TimePoint StartTime { get; }

	/// <summary>
	/// The values of the world's properties.
	/// </summary>
	public PropertyValues Properties { get; }

	/// <summary>
	/// The ids of the parts of the interface events have revealed.
	/// </summary>
	public IReadOnlySet<string> Revealed => m_revealed;

	/// <summary>
	/// Whether events have revealed every part of the interface, as skipping the tutorial does.
	/// </summary>
	public bool IsAllRevealed
	{
		get => m_isAllRevealed;
		internal set => SetPropertyField(value, ref m_isAllRevealed);
	}

	/// <summary>
	/// Whether a part of the interface has been revealed.
	/// </summary>
	public bool IsRevealed(string id) => m_isAllRevealed || m_revealed.Contains(id);

	internal void Reveal(IEnumerable<string> ids)
	{
		var isChanged = false;
		foreach (var id in ids)
			isChanged |= m_revealed.Add(id);
		if (isChanged)
			RaisePropertyChanged(nameof(Revealed));
	}

	/// <summary>
	/// Whether the tutorial has been skipped (or turned off), so tutorial events no longer fire.
	/// </summary>
	public bool IsTutorialSkipped
	{
		get => m_isTutorialSkipped;
		internal set => SetPropertyField(value, ref m_isTutorialSkipped);
	}

	/// <summary>
	/// What's known about each event that has fired, by event id.
	/// </summary>
	public IReadOnlyDictionary<string, EventStatus> Events => m_events;

	/// <summary>
	/// Gets what's known about an event, adding it if there's nothing yet.
	/// </summary>
	internal EventStatus GetEventStatus(GameEvent gameEvent)
	{
		if (!m_events.TryGetValue(gameEvent.Id, out var status))
		{
			status = new EventStatus();
			m_events.Add(gameEvent.Id, status);
		}

		return status;
	}

	/// <summary>
	/// Forgets what's known about an event, so it's armed again as if it had never fired.
	/// </summary>
	internal void ResetEventStatus(string id) => m_events.Remove(id);

	public WorldObjectRecord CreateRecord() => new WorldStateRecord(Id, StartTime.SaveToString(), Properties.CreateRecord(),
		m_events.Where(x => !x.Value.IsEmpty).ToDictionary(x => x.Key, x => x.Value.CreateRecord(), StringComparer.Ordinal) is { Count: > 0 } events ? events : null,
		m_revealed.Count == 0 ? null : [.. m_revealed.Order(StringComparer.Ordinal)], m_isAllRevealed ? true : null, m_isTutorialSkipped ? true : null);

	internal void LoadEvents(IReadOnlyDictionary<string, EventStatus> events, IEnumerable<string> revealed, bool isAllRevealed, bool isTutorialSkipped)
	{
		foreach (var (id, status) in events)
			m_events[id] = status;
		m_revealed.UnionWith(revealed);
		m_isAllRevealed = isAllRevealed;
		m_isTutorialSkipped = isTutorialSkipped;
	}

	private readonly Dictionary<string, EventStatus> m_events = new(StringComparer.Ordinal);
	private readonly HashSet<string> m_revealed = new(StringComparer.Ordinal);
	private bool m_isAllRevealed;
	private bool m_isTutorialSkipped;
}

/// <summary>
/// What's known about an event: whether it has fired and finished, who it has fired for (for one that fires once for each
/// person), and for one that fires again, when it last fired for each subject and whether its trigger has stopped being
/// met since, until it's armed again.
/// </summary>
public sealed class EventStatus
{
	/// <summary>
	/// Whether it has fired.
	/// </summary>
	public bool HasFired { get; internal set; }

	/// <summary>
	/// Whether it has finished its steps, or was passed when the tutorial was skipped.
	/// </summary>
	public bool HasFinished { get; internal set; }

	/// <summary>
	/// For an event that fires once for each person, who it has fired for.
	/// </summary>
	public IReadOnlySet<Person> FiredFor => m_firedFor;

	internal void AddFiredFor(Person person) => m_firedFor.Add(person);

	/// <summary>
	/// For an event that fires again, when it last fired for each subject (null for an event for the player or the world)
	/// that it isn't armed for again yet.
	/// </summary>
	public IReadOnlyList<EventCooldown> Cooldowns => m_cooldowns;

	internal EventCooldown? GetCooldown(Person? subject) => m_cooldowns.FirstOrDefault(x => x.Subject == subject);

	internal void AddCooldown(EventCooldown cooldown)
	{
		if (GetCooldown(cooldown.Subject) is { } existing)
			m_cooldowns.Remove(existing);
		m_cooldowns.Add(cooldown);
	}

	internal void RemoveCooldown(EventCooldown cooldown) => m_cooldowns.Remove(cooldown);

	internal bool IsEmpty => !HasFired && !HasFinished && m_firedFor.Count == 0 && m_cooldowns.Count == 0;

	internal EventStatusRecord CreateRecord() => new(HasFired ? true : null, HasFinished ? true : null, m_firedFor.Count == 0 ? null : [.. m_firedFor.Select(x => x.Id)],
		m_cooldowns.Count == 0 ? null : [.. m_cooldowns.Select(x => new EventCooldownRecord(x.Subject?.Id, x.LastFired.SaveToString(), x.HasBeenUnmet ? true : null))]);

	private readonly HashSet<Person> m_firedFor = [];
	private readonly System.Collections.ObjectModel.Collection<EventCooldown> m_cooldowns = [];
}

/// <summary>
/// When an event that fires again last fired for a subject (null for none), and whether its trigger has stopped being met
/// since.
/// </summary>
public sealed class EventCooldown(Person? subject, TimePoint lastFired)
{
	public Person? Subject { get; } = subject;

	public TimePoint LastFired { get; } = lastFired;

	public bool HasBeenUnmet { get; internal set; }
}

/// <summary>
/// The saved form of the world's state: when the game started, the values of the world's properties that have one, what's
/// known about the events, and the parts of the interface they've revealed.
/// </summary>
public sealed record WorldStateRecord(WorldId Id, string StartTime, IReadOnlyDictionary<string, JsonElement>? Properties = null, IReadOnlyDictionary<string, EventStatusRecord>? Events = null,
	IReadOnlyList<string>? Revealed = null, bool? AllRevealed = null, bool? TutorialSkipped = null) : WorldObjectRecord(Id)
{
	internal override IWorldObject Create(WorldLoader loader)
	{
		var state = new WorldState(Id, loader.LoadTime(StartTime), PropertyValues.Load(loader.GameData.WorldProperties, Properties, Id, "world property"));
		var events = new Dictionary<string, EventStatus>(StringComparer.Ordinal);
		foreach (var (id, record) in Events ?? new Dictionary<string, EventStatusRecord>())
		{
			if (!loader.GameData.Schedules.Events.Any(x => x.Id == id))
				throw new SaveLoadException(OurResources.SaveDataNotFound.FormatCurrentCulture("event", id));
			events[id] = record.Load(loader);
		}

		state.LoadEvents(events, Revealed ?? [], AllRevealed ?? false, TutorialSkipped ?? false);
		return state;
	}
}

/// <summary>
/// The saved form of an <see cref="EventStatus"/>.
/// </summary>
public sealed record EventStatusRecord(bool? Fired = null, bool? Finished = null, IReadOnlyList<WorldId>? FiredFor = null, IReadOnlyList<EventCooldownRecord>? Cooldowns = null)
{
	internal EventStatus Load(WorldLoader loader)
	{
		var status = new EventStatus { HasFired = Fired ?? false, HasFinished = Finished ?? false };
		loader.Defer(() =>
		{
			foreach (var person in FiredFor ?? [])
				status.AddFiredFor(loader.Get<Person>(person));
			foreach (var cooldown in Cooldowns ?? [])
				status.AddCooldown(new EventCooldown(cooldown.Subject is { } subject ? loader.Get<Person>(subject) : null, loader.LoadTime(cooldown.LastFired)) { HasBeenUnmet = cooldown.Unmet ?? false });
		});
		return status;
	}
}

/// <summary>
/// The saved form of an <see cref="EventCooldown"/>.
/// </summary>
public sealed record EventCooldownRecord(WorldId? Subject, string LastFired, bool? Unmet = null);

/// <summary>
/// The world as conditions see it at a time: the values of its properties, and the calendar's values for that time.
/// </summary>
public sealed class WorldSubject(GameWorld world, TimePoint time) : IConditionSubject
{
	public string? GetValueId(string id)
	{
		var calendar = world.GameData.Calendar;
		return id switch
		{
			Condition.SeasonValue => calendar.GetSeason(time).Id,
			Condition.WeekValue => calendar.GetWeek(time).Id,
			Condition.DayValue => calendar.GetDayOfWeek(time).Id,
			Condition.SpecialDayValue => calendar.GetSpecialDays(time) is { Count: > 0 } specialDays ? specialDays[0].Id : null,
			Condition.DayPartValue => calendar.GetDayPart(time).Id,
			Condition.SkyValue => calendar.GetSky(time)?.Id,
			_ => world.State.Properties.GetValueId(id),
		};
	}

	public IEnumerable<string> GetValueIds(string id) =>
		id == Condition.SpecialDayValue ? world.GameData.Calendar.GetSpecialDays(time).Select(x => x.Id) : GetValueId(id) is { } valueId ? [valueId] : [];

	public int? GetNumber(string id) => id switch
	{
		Condition.GameDayNumber => (int) GetDaysSinceStart() + 1,
		Condition.GameWeekNumber => (int) (GetDaysSinceStart() / world.GameData.Calendar.DaysInWeek) + 1,
		_ => world.State.Properties.GetNumber(id),
	};

	public bool GetFlag(string id) => world.State.Properties.GetFlag(id);

	public int? GetMinuteOfDay()
	{
		var parts = world.GameData.Calendar.GetParts(time);
		return (parts.Hour * 60) + parts.Minute;
	}

	public bool HasVisibleValue(string id) => GetValueId(id) is not null || GetNumber(id) is not null || GetFlag(id);

	private long GetDaysSinceStart()
	{
		var calendar = world.GameData.Calendar;
		return calendar.GetParts(calendar.GetStartOfDay(time) - calendar.GetStartOfDay(world.State.StartTime)).Days;
	}
}
