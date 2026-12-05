using System.Text.Json.Serialization;
using GoldenAnvil.Utility;

namespace OperaEtDies.Data;

/// <summary>
/// Something that happens in the game when its trigger fires: steps carried out for the player, a person, or the world,
/// such as a scripted moment of the story or a lesson of the tutorial. See Docs/DataFiles.md.
/// </summary>
public sealed class GameEvent : IIdentified
{
	/// <summary>
	/// The name of the events section of the data.
	/// </summary>
	public const string SectionName = "events";

	public required string Id { get; init; }

	/// <summary>
	/// What kind of event it is, which decides whether skipping the introduction skips it.
	/// </summary>
	public EventKind Kind { get; init; }

	/// <summary>
	/// When it fires.
	/// </summary>
	public EventTrigger? Trigger { get; init; }

	/// <summary>
	/// Who it applies to: whose steps they are, and who conditions see as the character.
	/// </summary>
	[JsonPropertyName("for")]
	public EventSubject Subject { get; init; }

	/// <summary>
	/// How often it can fire.
	/// </summary>
	public EventRepeat Repeat { get; init; }

	/// <summary>
	/// For an event that fires again, how long after it fires before it can fire again.
	/// </summary>
	[AllowedFor(nameof(Repeat), EventRepeat.Again)]
	[RequiredFor(nameof(Repeat), EventRepeat.Again)]
	public Duration? After { get; init; }

	/// <summary>
	/// Which goes first when several events fire at once: the highest first, then in the order of the data.
	/// </summary>
	public int Priority { get; init; }

	/// <summary>
	/// The other people in the event, by the name its steps and text use for them, chosen when it fires.
	/// </summary>
	public IReadOnlyDictionary<string, EventRole?>? People { get; init; }

	/// <summary>
	/// What happens, in order.
	/// </summary>
	public IReadOnlyList<Step?>? Steps { get; init; }

	/// <summary>
	/// What happens when one of its steps fails, for causes nothing closer to the step gives a result for. Without it, the
	/// steps are given up.
	/// </summary>
	public StepFailure? OnFail { get; init; }

	/// <summary>
	/// Steps carried out whenever its steps are left, however that happens.
	/// </summary>
	public IReadOnlyList<Step?>? Finally { get; init; }

	/// <summary>
	/// For a tutorial event, what's carried out in its place when the introduction is skipped.
	/// </summary>
	[AllowedFor(nameof(Kind), EventKind.Tutorial)]
	public IReadOnlyList<Step?>? OnSkip { get; init; }

	/// <summary>
	/// The kinds of step only events can have.
	/// </summary>
	public static IReadOnlySet<StepKind> EventOnlyKinds { get; } = new HashSet<StepKind> { StepKind.Gate, StepKind.Narrate, StepKind.Hint, StepKind.Set, StepKind.Reveal, StepKind.Hide, StepKind.Direct, StepKind.SkipTutorial };

	/// <summary>
	/// The kinds of step events can't have.
	/// </summary>
	public static IReadOnlySet<StepKind> NeedOnlyKinds { get; } = new HashSet<StepKind> { StepKind.Repeat, StepKind.CountRun, StepKind.Seek, StepKind.Wander };

	/// <summary>
	/// The kinds of step that need a person to carry them out, which an event for the world only has among a "direct" step's
	/// steps.
	/// </summary>
	public static IReadOnlySet<StepKind> PersonKinds { get; } = new HashSet<StepKind>
	{
		StepKind.GoTo, StepKind.Do, StepKind.Take, StepKind.Put, StepKind.Make, StepKind.Dress, StepKind.Undress, StepKind.Remember, StepKind.Wait, StepKind.Talk, StepKind.Ask, StepKind.Meet, StepKind.Lead, StepKind.Release,

	};

	/// <summary>
	/// The kinds of step only the player sees, which only an event for the player has, outside a "direct" step's steps.
	/// </summary>
	public static IReadOnlySet<StepKind> PlayerKinds { get; } = new HashSet<StepKind> { StepKind.Narrate, StepKind.Hint };

	/// <summary>
	/// The kinds of step "onSkip" can have.
	/// </summary>
	public static IReadOnlySet<StepKind> SkipKinds { get; } = new HashSet<StepKind> { StepKind.Set, StepKind.Reveal, StepKind.Hide };

	/// <summary>
	/// The role names the event's text can't use, since they mean something else.
	/// </summary>
	public static IReadOnlyList<string> ReservedRoleNames { get; } = [OtherText.OtherId, OtherText.QuarterId, "self"];

	/// <summary>
	/// Its own steps, laid out, with its "onFail" and "finally" steps.
	/// </summary>
	[JsonIgnore]
	public EventSteps Source => m_source ??= new EventSteps(this);

	/// <summary>
	/// Gets the steps a "direct" step among its own steps gives a role, by the index of the "direct" step.
	/// </summary>
	public DirectedSteps GetDirected(int directStep)
	{
		if (!m_directed.TryGetValue(directStep, out var directed))
		{
			if (directStep < 0 || directStep >= Source.Steps.Count || Source.Steps[directStep].Kind != StepKind.Direct)
				throw new ArgumentOutOfRangeException(nameof(directStep), $"Step {directStep} of event {Id} isn't a \"direct\" step.");
			directed = new DirectedSteps(this, directStep);
			m_directed[directStep] = directed;
		}

		return directed;
	}

	/// <summary>
	/// The step lists by id, which its "call" steps carry out.
	/// </summary>
	internal IReadOnlyDictionary<string, StepList>? StepLists
	{
		get => m_stepLists;
		set
		{
			m_stepLists = value;
			m_source = null;
			m_directed.Clear();
		}
	}

	/// <summary>
	/// The ids of the parts in the cast, which its steps and text can name as roles too.
	/// </summary>
	[JsonIgnore]
	internal IReadOnlySet<string> CastIds { get; set; } = new HashSet<string>(StringComparer.Ordinal);

	/// <summary>
	/// The names of its own roles, chosen when it fires.
	/// </summary>
	[JsonIgnore]
	public IReadOnlySet<string> PeopleNames => (People ?? new Dictionary<string, EventRole?>()).Keys.Where(x => !string.IsNullOrWhiteSpace(x)).ToHashSet(StringComparer.Ordinal);

	/// <summary>
	/// The names of its roles: its own, and the parts in the cast. A name that's both is its own role.
	/// </summary>
	[JsonIgnore]
	public IReadOnlySet<string> RoleNames => PeopleNames.Concat(CastIds).ToHashSet(StringComparer.Ordinal);

	/// <summary>
	/// The names of its group roles, each filled with everyone who meets its condition.
	/// </summary>
	[JsonIgnore]
	public IReadOnlySet<string> GroupNames => (People ?? new Dictionary<string, EventRole?>()).Where(x => !string.IsNullOrWhiteSpace(x.Key) && x.Value is { All: true }).Select(x => x.Key).ToHashSet(StringComparer.Ordinal);

	/// <summary>
	/// The names of its roles that hold one person (all but its group roles), which its text can name.
	/// </summary>
	[JsonIgnore]
	public IReadOnlySet<string> PersonRoleNames => RoleNames.Except(GroupNames).ToHashSet(StringComparer.Ordinal);

	/// <summary>
	/// The parts in the cast its steps name as roles (the role a "direct" step directs, and the roles a "set" step changes
	/// or casts), other than its own roles. It can only fire while they're all filled.
	/// </summary>
	public IReadOnlySet<string> GetNamedCast()
	{
		var people = PeopleNames;
		var steps = Source.Steps.Concat(Source.Steps.Select((step, index) => (step, index)).Where(x => x.step.Kind == StepKind.Direct).SelectMany(x => GetDirected(x.index).Steps));
		var names = steps.SelectMany(x => new[] { x.Kind == StepKind.Direct ? x.Role : null }
			.Concat(x.Set?.People?.Keys ?? [])
			.Concat(x.Set?.Cast?.Values ?? []));
		return names.OfType<string>().Where(x => CastIds.Contains(x) && !people.Contains(x)).ToHashSet(StringComparer.Ordinal);
	}

	/// <summary>
	/// What its trigger's condition can check: the character (the player, or the person whose change triggered it), where
	/// they are, the world, and their steps, or for an event for the world, only the world.
	/// </summary>
	[JsonIgnore]
	public ConditionScope TriggerScope => Subject == EventSubject.World ? ConditionScope.World : ConditionScope.Self | ConditionScope.Location | ConditionScope.World | ConditionScope.Steps | ConditionScope.Live;

	/// <summary>
	/// What its roles' conditions can check: the character, the one considered for the role (the other character), where
	/// the character is, and the world, or for an event for the world, the one considered and the world.
	/// </summary>
	[JsonIgnore]
	public ConditionScope RoleScope => Subject == EventSubject.World
		? ConditionScope.Other | ConditionScope.World | ConditionScope.Live
		: ConditionScope.Self | ConditionScope.Other | ConditionScope.Location | ConditionScope.World | ConditionScope.Live;

	/// <summary>
	/// What its own steps can have, outside "direct" steps' steps.
	/// </summary>
	[JsonIgnore]
	internal EventStepRules StepRules => new(IsPlayer: Subject == EventSubject.Player, HasPerson: Subject != EventSubject.World, IsSkip: false, Roles: RoleNames, Groups: GroupNames, CastIds: CastIds);

	/// <summary>
	/// Gets the conditions of its trigger and roles, with where each one is and what it can check.
	/// </summary>
	internal IEnumerable<(string Path, Condition Condition, ConditionScope Scope)> GetConditions(string path)
	{
		if (Trigger?.When is { } when)
			yield return ($"{path}.trigger.when", when, TriggerScope);
		foreach (var (name, role) in People ?? new Dictionary<string, EventRole?>())
		{
			if (role?.Who is { } who)
				yield return ($"{path}.people.{name}.who", who, RoleScope);
		}
	}

	/// <summary>
	/// Validates the event's own settings, other than its steps, given the ids of the needs and events.
	/// </summary>
	internal IEnumerable<string> Validate(IReadOnlySet<string> needIds, IReadOnlySet<string> eventIds)
	{
		var path = $"{SectionName}[{Id}]";
		var errors = new List<string>();
		IEnumerable<string> Check(string property, bool isSet)
		{
			var name = DataRules.GetDataName(typeof(GameEvent), property);
			return DataRules.Check(this, property, isSet) switch
			{
				DataRuleViolation.NotAllowed => [OurResources.EventSettingNotAllowed.FormatCurrentCulture($"{path}.{name}")],
				DataRuleViolation.Missing => [OurResources.DataValueMissing.FormatCurrentCulture($"{path}.{name}")],
				_ => [],
			};
		}

		errors.AddRange(Check(nameof(After), After is not null));
		errors.AddRange(Check(nameof(OnSkip), OnSkip is not null));
		if (After is { } after && after < 1)
			errors.Add(OurResources.DataNumberTooSmall.FormatCurrentCulture($"{path}.after", after.Minutes, 1));
		if (Repeat == EventRepeat.PerPerson && Subject != EventSubject.Trigger)
			errors.Add(OurResources.EventPerPersonNotTrigger.FormatCurrentCulture($"{path}.repeat"));

		if (Trigger is null)
			errors.Add(OurResources.DataValueMissing.FormatCurrentCulture($"{path}.trigger"));
		else
		{
			errors.AddRange(Trigger.Validate($"{path}.trigger", needIds, eventIds));
			if (Trigger.When is { } when)
				errors.AddRange(when.Validate($"{path}.trigger.when", TriggerScope, null));
		}

		if (People is { } people)
		{
			if (people.Count == 0)
				errors.Add(OurResources.DataListEmpty.FormatCurrentCulture($"{path}.people"));
			foreach (var (name, role) in people)
			{
				if (string.IsNullOrWhiteSpace(name))
					errors.Add(OurResources.DataListItemIdMissing.FormatCurrentCulture($"{path}.people"));
				else if (ReservedRoleNames.Contains(name, StringComparer.Ordinal))
					errors.Add(OurResources.EventRoleNameReserved.FormatCurrentCulture($"{path}.people", name));
				else if (role is { All: true } && CastIds.Contains(name))
					errors.Add(OurResources.EventGroupRoleIsCast.FormatCurrentCulture($"{path}.people.{name}", name));
				if (role is null)
					errors.Add(OurResources.DataValueMissing.FormatCurrentCulture($"{path}.people.{name}"));
				else if (role.Who is not null)
					errors.AddRange(role.Who.Validate($"{path}.people.{name}.who", RoleScope, null));
			}
		}

		if (Steps is null)
			errors.Add(OurResources.DataValueMissing.FormatCurrentCulture($"{path}.steps"));
		else if (Steps.Count == 0)
			errors.Add(OurResources.DataListEmpty.FormatCurrentCulture($"{path}.steps"));
		if (OnSkip is { Count: 0 })
			errors.Add(OurResources.DataListEmpty.FormatCurrentCulture($"{path}.onSkip"));
		return errors;
	}

	private readonly Dictionary<int, DirectedSteps> m_directed = [];
	private EventSteps? m_source;
	private IReadOnlyDictionary<string, StepList>? m_stepLists;
}

/// <summary>
/// What kind of event it is.
/// </summary>
public enum EventKind
{
	/// <summary>
	/// Part of the story, which always happens.
	/// </summary>
	Story,

	/// <summary>
	/// Part of the tutorial, which skipping the introduction skips.
	/// </summary>
	Tutorial,
}

/// <summary>
/// Who an event applies to.
/// </summary>
public enum EventSubject
{
	/// <summary>
	/// The player.
	/// </summary>
	Player,

	/// <summary>
	/// The world, with no one carrying out its steps but the roles they direct.
	/// </summary>
	World,

	/// <summary>
	/// The person whose change triggered it.
	/// </summary>
	Trigger,
}

/// <summary>
/// What someone puts to the player for them to answer, which an <see cref="EventHappening"/> can wait for.
/// </summary>
public enum PlayerAskKind
{
	/// <summary>
	/// Any of the others.
	/// </summary>
	Any,

	/// <summary>
	/// Whether they'll talk: to chat, or for a "talk" step of the one asking.
	/// </summary>
	Chat,

	/// <summary>
	/// The question of an "ask" step of the one asking, including asking to make an appointment.
	/// </summary>
	Question,

	/// <summary>
	/// Whether to start an appointment they have with the one asking.
	/// </summary>
	Appointment,
}

/// <summary>
/// How often an event can fire.
/// </summary>
public enum EventRepeat
{
	/// <summary>
	/// Only once in the game.
	/// </summary>
	Once,

	/// <summary>
	/// Once for each person, for an event for the person whose change triggered it.
	/// </summary>
	PerPerson,

	/// <summary>
	/// Again, once a while has passed since it last fired and its trigger has stopped being met.
	/// </summary>
	Again,
}

/// <summary>
/// When an event fires: when its condition is met, when something happens, or when something happens while its
/// condition is met.
/// </summary>
public sealed class EventTrigger
{
	/// <summary>
	/// The condition that must be met.
	/// </summary>
	public Condition? When { get; init; }

	/// <summary>
	/// Something that must happen.
	/// </summary>
	public EventHappening? On { get; init; }

	internal IEnumerable<string> Validate(string path, IReadOnlySet<string> needIds, IReadOnlySet<string> eventIds)
	{
		if (When is null && On is null)
			yield return OurResources.EventTriggerEmpty.FormatCurrentCulture(path);

		// Nothing has been carried out for the event before it fires, so the steps check can only check the person.
		foreach (var (checkPath, check) in Need.GetConditionsWithin($"{path}.when", When))
		{
			foreach (var error in check.Validate(checkPath, null))
				yield return error;
			foreach (var name in check.GetSequenceSettings())
				yield return OurResources.EventTriggerStepsCheckInvalid.FormatCurrentCulture($"{checkPath}.{name}");
			foreach (var name in check.GetNeedSettings())
				yield return OurResources.EventStepsCheckInvalid.FormatCurrentCulture($"{checkPath}.{name}");
		}

		if (On is not null)
		{
			foreach (var error in On.Validate($"{path}.on").Concat(On.ValidateIds($"{path}.on", needIds, eventIds)))
				yield return error;
			if (On.Role is not null)
				yield return OurResources.EventHappeningRoleNotInGate.FormatCurrentCulture($"{path}.on.role");
		}
	}
}

/// <summary>
/// Something that happens, which an event's trigger or a "gate" step can wait for. It has exactly one of its settings,
/// other than <see cref="Need"/>.
/// </summary>
public sealed class EventHappening
{
	/// <summary>
	/// A sequence of steps of the need with this id starting.
	/// </summary>
	public string? Started { get; init; }

	/// <summary>
	/// A sequence of steps of the need with this id finishing its steps.
	/// </summary>
	public string? Finished { get; init; }

	/// <summary>
	/// A sequence of steps of the need with this id being given up after a step fails.
	/// </summary>
	public string? Failed { get; init; }

	/// <summary>
	/// A step of this kind being reached.
	/// </summary>
	public StepKind? Reached { get; init; }

	/// <summary>
	/// With <see cref="Reached"/>, the id of the need whose steps it must be among.
	/// </summary>
	[AllowedFor(nameof(Reached))]
	public string? Need { get; init; }

	/// <summary>
	/// The player using the part of the interface with this id.
	/// </summary>
	public string? UsedUi { get; init; }

	/// <summary>
	/// With <see cref="UsedUi"/>, in an event's "gate" step, the name of the event's role whose part of the interface it must
	/// be, such as the talk button beside their name.
	/// </summary>
	[AllowedFor(nameof(UsedUi))]
	public string? Role { get; init; }

	/// <summary>
	/// The event with this id finishing its steps.
	/// </summary>
	public string? EventFinished { get; init; }

	/// <summary>
	/// Someone else putting something of this kind to the player for them to answer.
	/// </summary>
	public PlayerAskKind? Asked { get; init; }

	internal IEnumerable<string> Validate(string path)
	{
		var count = new object?[] { Started, Finished, Failed, Reached, UsedUi, EventFinished, Asked }.Count(x => x is not null);
		if (count != 1)
			yield return OurResources.EventHappeningInvalid.FormatCurrentCulture(path);
		if (DataRules.Check(this, nameof(Need), Need is not null) == DataRuleViolation.NotAllowed)
			yield return OurResources.EventHappeningNeedWithoutReached.FormatCurrentCulture($"{path}.need");
		if (DataRules.Check(this, nameof(Role), Role is not null) == DataRuleViolation.NotAllowed)
			yield return OurResources.EventHappeningRoleWithoutUsedUi.FormatCurrentCulture($"{path}.role");
		if (Reached is { } kind && GameEvent.EventOnlyKinds.Contains(kind))
			yield return OurResources.EventHappeningReachedInvalid.FormatCurrentCulture($"{path}.reached", JsonNamingPolicyName(kind));
		foreach (var (name, value) in new[] { ("started", Started), ("finished", Finished), ("failed", Failed), ("need", Need), ("usedUi", UsedUi), ("role", Role), ("eventFinished", EventFinished) })
		{
			if (value is not null && string.IsNullOrWhiteSpace(value))
				yield return OurResources.DataValueMissing.FormatCurrentCulture($"{path}.{name}");
		}
	}

	/// <summary>
	/// Checks that the needs and events it names are in the data.
	/// </summary>
	internal IEnumerable<string> ValidateIds(string path, IReadOnlySet<string> needIds, IReadOnlySet<string> eventIds)
	{
		foreach (var (name, value) in new[] { ("started", Started), ("finished", Finished), ("failed", Failed), ("need", Need) })
		{
			if (!string.IsNullOrWhiteSpace(value) && !needIds.Contains(value))
				yield return OurResources.DataIdUnknown.FormatCurrentCulture($"{path}.{name}", value, "needs");
		}

		if (!string.IsNullOrWhiteSpace(EventFinished) && !eventIds.Contains(EventFinished))
			yield return OurResources.DataIdUnknown.FormatCurrentCulture($"{path}.eventFinished", EventFinished, GameEvent.SectionName);
	}

	private static string JsonNamingPolicyName(StepKind kind) => System.Text.Json.JsonNamingPolicy.CamelCase.ConvertName(kind.ToString());
}

/// <summary>
/// One of the other people in an event, chosen when it fires from the people in the village other than the event's
/// subject. An event whose roles can't all be filled doesn't fire. A group role is filled with everyone who can be
/// chosen for it, other than the people in the event's other roles, and doesn't stop the event firing when that's no one.
/// </summary>
public sealed class EventRole
{
	/// <summary>
	/// Who can be chosen, as the other character. Without it, anyone can.
	/// </summary>
	public Condition? Who { get; init; }

	/// <summary>
	/// Whether it's a group role, filled with everyone who can be chosen for it.
	/// </summary>
	public bool All { get; init; }
}

/// <summary>
/// The values a "set" step sets, on each subject.
/// </summary>
public sealed class StepSet
{
	/// <summary>
	/// The values of the character carrying out the steps (the event's subject, or the role a "direct" step directs).
	/// </summary>
	public PropertyChanges? Self { get; init; }

	/// <summary>
	/// The values of everyone in the character's household but them.
	/// </summary>
	public PropertyChanges? Household { get; init; }

	/// <summary>
	/// The values of the location the character is in.
	/// </summary>
	public PropertyChanges? Location { get; init; }

	/// <summary>
	/// The values of the world.
	/// </summary>
	public PropertyChanges? World { get; init; }

	/// <summary>
	/// The values of the event's roles, by name. For a group role, each person in it.
	/// </summary>
	public IReadOnlyDictionary<string, PropertyChanges?>? People { get; init; }

	/// <summary>
	/// The parts in the cast it gives to people, by the part's id: the name of the role whose person is given it, or
	/// "self" for the character carrying out the steps. Whoever had the part before no longer has it.
	/// </summary>
	public IReadOnlyDictionary<string, string>? Cast { get; init; }

	/// <summary>
	/// The name that stands for the character carrying out the steps in <see cref="Cast"/>.
	/// </summary>
	public const string SelfName = "self";

	/// <summary>
	/// Gets each set of changes, with where it is and whose properties it changes.
	/// </summary>
	internal IEnumerable<(string Path, PropertyChanges Changes, PropertyOwner Owner)> GetChanges(string path)
	{
		if (Self is not null)
			yield return ($"{path}.self", Self, PropertyOwner.Character);
		if (Household is not null)
			yield return ($"{path}.household", Household, PropertyOwner.Character);
		if (Location is not null)
			yield return ($"{path}.location", Location, PropertyOwner.Location);
		if (World is not null)
			yield return ($"{path}.world", World, PropertyOwner.World);
		foreach (var (name, changes) in People ?? new Dictionary<string, PropertyChanges?>())
		{
			if (changes is not null)
				yield return ($"{path}.people.{name}", changes, PropertyOwner.Character);
		}
	}

	internal IEnumerable<string> Validate(string path)
	{
		if (Self is null && Household is null && Location is null && World is null && People is null && Cast is null)
			yield return OurResources.DataValueMissing.FormatCurrentCulture(path);
		if (People is { Count: 0 })
			yield return OurResources.DataListEmpty.FormatCurrentCulture($"{path}.people");
		if (Cast is { Count: 0 })
			yield return OurResources.DataListEmpty.FormatCurrentCulture($"{path}.cast");
		foreach (var (id, name) in Cast ?? new Dictionary<string, string>())
		{
			if (string.IsNullOrWhiteSpace(id))
				yield return OurResources.DataListItemIdMissing.FormatCurrentCulture($"{path}.cast");
			if (string.IsNullOrWhiteSpace(name))
				yield return OurResources.DataValueMissing.FormatCurrentCulture($"{path}.cast.{id}");
		}

		foreach (var (name, changes) in People ?? new Dictionary<string, PropertyChanges?>())
		{
			if (string.IsNullOrWhiteSpace(name))
				yield return OurResources.DataListItemIdMissing.FormatCurrentCulture($"{path}.people");
			if (changes is null)
				yield return OurResources.DataValueMissing.FormatCurrentCulture($"{path}.people.{name}");
		}

		foreach (var (changesPath, changes, _) in GetChanges(path))
		{
			foreach (var error in changes.Validate(changesPath))
				yield return error;
		}
	}
}

/// <summary>
/// New values for some properties of a character, a location, or the world.
/// </summary>
public sealed class PropertyChanges
{
	/// <summary>
	/// The value each value list property is set to, by property id: the id of one of its values.
	/// </summary>
	public IReadOnlyDictionary<string, string>? Values { get; init; }

	/// <summary>
	/// Whether each flag property is set (true) or cleared (false), by property id.
	/// </summary>
	public IReadOnlyDictionary<string, bool>? Flags { get; init; }

	/// <summary>
	/// The number each integer property is set to, by property id.
	/// </summary>
	public IReadOnlyDictionary<string, int>? Numbers { get; init; }

	/// <summary>
	/// For a character, how each of their needs is changed, by need id.
	/// </summary>
	public IReadOnlyDictionary<string, NeedChange?>? Needs { get; init; }

	internal IEnumerable<string> Validate(string path)
	{
		if (Values is null && Flags is null && Numbers is null && Needs is null)
			yield return OurResources.DataValueMissing.FormatCurrentCulture(path);
		foreach (var (name, count) in new[] { ("values", Values?.Count), ("flags", Flags?.Count), ("numbers", Numbers?.Count), ("needs", Needs?.Count) })
		{
			if (count == 0)
				yield return OurResources.DataListEmpty.FormatCurrentCulture($"{path}.{name}");
		}

		foreach (var (id, value) in Values ?? new Dictionary<string, string>())
		{
			if (string.IsNullOrWhiteSpace(value))
				yield return OurResources.DataValueMissing.FormatCurrentCulture($"{path}.values.{id}");
		}

		foreach (var (id, change) in Needs ?? new Dictionary<string, NeedChange?>())
		{
			if (change is null || new object?[] { change.Level, change.Value, change.Done }.Count(x => x is not null) != 1)
				yield return OurResources.NeedChangeInvalid.FormatCurrentCulture($"{path}.needs.{id}");
			else if (change.Value is { } value && (value < 0 || value > Need.MaximumLevel))
				yield return OurResources.NeedLevelOutOfRange.FormatCurrentCulture($"{path}.needs.{id}.value", Need.MaximumLevel);
		}
	}

	/// <summary>
	/// Checks the needs it changes: only a character's, each a need in the data, changed in a way that suits it.
	/// </summary>
	internal IEnumerable<string> ValidateNeeds(string path, PropertyOwner owner, IReadOnlyDictionary<string, NeedConditionInfo> needs)
	{
		if (Needs is null)
			yield break;
		if (owner != PropertyOwner.Character)
			yield return OurResources.NeedChangeNotCharacter.FormatCurrentCulture($"{path}.needs");
		foreach (var (id, change) in Needs)
		{
			if (!needs.TryGetValue(id, out var info))
				yield return OurResources.DataIdUnknown.FormatCurrentCulture($"{path}.needs", id, "needs");
			else if (change is not null && info.IsQuota && (change.Level is not null || change.Value is not null))
				yield return OurResources.ConditionNeedNotLevel.FormatCurrentCulture($"{path}.needs.{id}");
			else if (change is not null && !info.IsQuota && change.Done is not null)
				yield return OurResources.ConditionNeedNotQuota.FormatCurrentCulture($"{path}.needs.{id}");
			else if (change?.Level is { } level && !info.LevelIds.Contains(level))
				yield return OurResources.DataIdUnknown.FormatCurrentCulture($"{path}.needs.{id}.level", level, "levels");
		}
	}

	/// <summary>
	/// Checks the properties it sets against the properties of the subject it changes: each a property of the right type,
	/// with a value list property set to one of its values.
	/// </summary>
	internal IEnumerable<string> ValidateProperties(string path, PropertyOwner owner, IReadOnlyDictionary<string, CharacterProperty> properties)
	{
		var ownerName = JsonNamingPolicyName(owner);
		string? CheckProperty(string mapPath, string id, CharacterPropertyType type, string typeName)
		{
			var found = properties.GetValueOrDefault(id);
			if (found is null || found.On != owner)
				return OurResources.SetPropertyUnknown.FormatCurrentCulture(mapPath, id, ownerName);
			if (found.Type != type)
				return OurResources.SetPropertyWrongType.FormatCurrentCulture(mapPath, id, typeName);
			return null;
		}

		foreach (var (id, value) in Values ?? new Dictionary<string, string>())
		{
			if (CheckProperty($"{path}.values", id, CharacterPropertyType.ValueList, "value list") is { } error)
				yield return error;
			else if (!string.IsNullOrWhiteSpace(value) && properties[id].Values is { } options && !options.Any(x => x?.Id == value))
				yield return OurResources.ConditionValueUnknown.FormatCurrentCulture($"{path}.values", value, id);
		}

		foreach (var id in (Flags ?? new Dictionary<string, bool>()).Keys)
		{
			if (CheckProperty($"{path}.flags", id, CharacterPropertyType.Flag, "flag") is { } error)
				yield return error;
		}

		foreach (var id in (Numbers ?? new Dictionary<string, int>()).Keys)
		{
			if (CheckProperty($"{path}.numbers", id, CharacterPropertyType.Integer, "integer") is { } error)
				yield return error;
		}
	}

	private static string JsonNamingPolicyName(PropertyOwner owner) => System.Text.Json.JsonNamingPolicy.CamelCase.ConvertName(owner.ToString());
}

/// <summary>
/// How a "set" step changes a need: a level need to one of its named levels (its minimum) or to a level, or what's done
/// of a quota need this period. Has exactly one.
/// </summary>
public sealed class NeedChange
{
	/// <summary>
	/// For a level need, the id of the named level to set it to, at the level's minimum.
	/// </summary>
	public string? Level { get; init; }

	/// <summary>
	/// For a level need, the level to set it to.
	/// </summary>
	public double? Value { get; init; }

	/// <summary>
	/// For a quota need, what's done of it this period: minutes, or runs for a quota measured in runs, the family's for a
	/// need the family shares.
	/// </summary>
	public Duration? Done { get; init; }
}

/// <summary>
/// What the steps of an event can have where they are: whether they're the player's (so the player can be told things),
/// whether a person carries them out, whether they're carried out in place of the event when it's skipped, and the
/// names of the event's roles, with those of its group roles.
/// </summary>
internal sealed record EventStepRules(bool IsPlayer, bool HasPerson, bool IsSkip, IReadOnlySet<string> Roles, IReadOnlySet<string> Groups, IReadOnlySet<string> CastIds);
