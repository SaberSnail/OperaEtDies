using GoldenAnvil.Utility;

namespace OperaEtDies.Data;

/// <summary>
/// A condition on the values of the character (<see cref="Self"/>), the other character (<see cref="Other"/>), the
/// location, and the world, and on the steps being carried out. It's met when every part it has is met. Who and where
/// each subject is depends on where the condition is used (see <see cref="ConditionContext"/>), and a part on a subject
/// that isn't there isn't met.
/// </summary>
public sealed class Condition
{
	/// <summary>
	/// The id of the world value that holds the season's id.
	/// </summary>
	public const string SeasonValue = "season";

	/// <summary>
	/// The id of the world value that holds the week's id (the week of the season).
	/// </summary>
	public const string WeekValue = "week";

	/// <summary>
	/// The id of the world value that holds the day of the week's id.
	/// </summary>
	public const string DayValue = "day";

	/// <summary>
	/// The id of the world value that holds the ids of today's special days.
	/// </summary>
	public const string SpecialDayValue = "specialDay";

	/// <summary>
	/// The id of the world value that holds the part of the day's id.
	/// </summary>
	public const string DayPartValue = "dayPart";

	/// <summary>
	/// The id of the world value that holds the sky's id.
	/// </summary>
	public const string SkyValue = "sky";

	/// <summary>
	/// The id of the world number that holds the day of the game, starting at 1 on the day it starts.
	/// </summary>
	public const string GameDayNumber = "gameDay";

	/// <summary>
	/// The id of the world number that holds the week of the game, starting at 1 for its first seven days.
	/// </summary>
	public const string GameWeekNumber = "gameWeek";

	/// <summary>
	/// The id of the flag on the other character that's set when they're in the same household as the character.
	/// </summary>
	public const string HouseholdFlag = "household";

	/// <summary>
	/// The id of the flag on the other character that's set when they're one of the character's friends.
	/// </summary>
	public const string FriendFlag = "friend";

	/// <summary>
	/// The id of the flag on a character in the world that's set while they're asleep.
	/// </summary>
	public const string AsleepFlag = "asleep";

	/// <summary>
	/// The id of the flag on a character in the world that's set while they're away from the village, on the road beyond
	/// it.
	/// </summary>
	public const string AwayFlag = "away";

	/// <summary>
	/// The ids of the world's own values, which hold the ids of calendar items.
	/// </summary>
	public static IReadOnlyList<string> WorldValueIds { get; } = [SeasonValue, WeekValue, DayValue, SpecialDayValue, DayPartValue, SkyValue];

	/// <summary>
	/// The ids of the world's own numbers.
	/// </summary>
	public static IReadOnlyList<string> WorldNumberIds { get; } = [GameDayNumber, GameWeekNumber];

	/// <summary>
	/// The ids of the flags the other character has relative to the character.
	/// </summary>
	public static IReadOnlyList<string> OtherFlagIds { get; } = [HouseholdFlag, FriendFlag];

	/// <summary>
	/// The ids of the flags every character in the world has of their own, which conditions can only check where the
	/// characters are people in the world (see <see cref="ConditionScope.Live"/>).
	/// </summary>
	public static IReadOnlyList<string> LiveFlagIds { get; } = [AsleepFlag, AwayFlag];

	/// <summary>
	/// Values the character must have.
	/// </summary>
	public CharacterCheck? Self { get; init; }

	/// <summary>
	/// Values the other character must have.
	/// </summary>
	public CharacterCheck? Other { get; init; }

	/// <summary>
	/// Values the location must have.
	/// </summary>
	public LocationCheck? Location { get; init; }

	/// <summary>
	/// Values the world must have.
	/// </summary>
	public WorldCheck? World { get; init; }

	/// <summary>
	/// What must be true of the steps being carried out, and the person carrying them out.
	/// </summary>
	public StepsCheck? Steps { get; init; }

	/// <summary>
	/// Met when this condition isn't met.
	/// </summary>
	public Condition? Not { get; init; }

	/// <summary>
	/// Met when at least one of these conditions is met.
	/// </summary>
	public IReadOnlyList<Condition>? Any { get; init; }

	/// <summary>
	/// Whether it requires the other character to be one of the character's friends, outside its "any" and "not", so only
	/// friends need to be considered.
	/// </summary>
	public bool RequiresFriend => Other?.Flags?.GetValueOrDefault(FriendFlag) ?? false;

	/// <summary>
	/// Checks a condition. A missing condition is always met.
	/// </summary>
	public static bool IsMet(Condition? condition, ConditionContext context) =>
		condition is null ||
		((condition.Self is null || condition.Self.IsMet(context.Self)) &&
			(condition.Other is null || condition.Other.IsMet(context.Other)) &&
			(condition.Location is null || condition.Location.IsMet(context.Location, context.Self)) &&
			(condition.World is null || condition.World.IsMet(context.World)) &&
			(condition.Steps is null || (context.Steps?.IsMet(condition.Steps) ?? false)) &&
			(condition.Not is null || !IsMet(condition.Not, context)) &&
			(condition.Any is null || condition.Any.Any(x => IsMet(x, context))));

	/// <summary>
	/// Checks a condition where only the character is there. A missing condition is always met.
	/// </summary>
	public static bool IsMet(Condition? condition, IConditionSubject character) =>
		condition is null || IsMet(condition, new ConditionContext { Self = character });

	/// <summary>
	/// Gets every condition it's made of: itself, its "not", and its "any", and theirs in turn.
	/// </summary>
	public IEnumerable<Condition> GetAll()
	{
		yield return this;
		foreach (var nested in (Not?.GetAll() ?? []).Concat((Any ?? []).Where(x => x is not null).SelectMany(x => x.GetAll())))
			yield return nested;
	}

	/// <summary>
	/// Gets every condition it's made of, as <see cref="GetAll"/> does, each with its path, given its own.
	/// </summary>
	public IEnumerable<(string Path, Condition Condition)> GetAllWithPaths(string path)
	{
		yield return (path, this);
		if (Not is not null)
		{
			foreach (var nested in Not.GetAllWithPaths($"{path}.not"))
				yield return nested;
		}

		var any = Any ?? [];
		for (var index = 0; index < any.Count; index++)
		{
			if (any[index] is not { } item)
				continue;
			foreach (var nested in item.GetAllWithPaths($"{path}.any[{index}]"))
				yield return nested;
		}
	}

	/// <summary>
	/// Gets the ids of the character's values it checks, anywhere in it.
	/// </summary>
	public IEnumerable<string> GetSelfIds() => GetAll().SelectMany(x => x.Self?.GetIds() ?? []).Distinct(StringComparer.Ordinal);

	/// <summary>
	/// Gets the ids of the other character's values it checks, anywhere in it.
	/// </summary>
	public IEnumerable<string> GetOtherIds() => GetAll().SelectMany(x => x.Other?.GetIds() ?? []).Distinct(StringComparer.Ordinal);

	/// <summary>
	/// Replaces the group ids in the value lists of its character checks with the ids of the values in each group,
	/// given a function that gets the ids of the values in a group of a property (or null if there's no such group).
	/// </summary>
	internal void ResolveGroups(Func<string, string, IReadOnlyList<string>?> getGroupValues)
	{
		foreach (var condition in GetAll())
		{
			condition.Self?.ResolveGroups(getGroupValues);
			condition.Other?.ResolveGroups(getGroupValues);
			condition.Location?.People?.ResolveGroups(getGroupValues);
		}
	}

	/// <summary>
	/// Checks the condition's form and the ids it uses, for a place in the data where the given subjects are there.
	/// Without ids, only its form is checked. The step check is never checked here, since what it uses depends on the
	/// steps it's in.
	/// </summary>
	public IEnumerable<string> Validate(string path, ConditionScope scope, ConditionIds? ids)
	{
		if (Self is null && Other is null && Location is null && World is null && Steps is null && Not is null && Any is null)
			yield return OurResources.ConditionEmpty.FormatCurrentCulture(path);

		var isLive = (scope & ConditionScope.Live) != 0;
		var parts = new (string Name, ValueCheck? Check, ConditionScope Scope, IReadOnlyDictionary<string, ConditionValueInfo>? Values)[]
		{
			("self", Self, ConditionScope.Self, isLive ? ids?.LiveCharacter : ids?.Character),
			("other", Other, ConditionScope.Other, isLive ? ids?.LiveOther : ids?.Other),
			("location", Location, ConditionScope.Location, ids?.Location),
			("world", World, ConditionScope.World, (scope & ConditionScope.SkyOnly) != 0 ? ids?.Sky : ids?.World),
		};
		foreach (var (name, check, partScope, values) in parts)
		{
			if (check is null)
				continue;
			if ((scope & partScope) == 0)
			{
				yield return OurResources.ConditionSubjectNotAllowed.FormatCurrentCulture(path, name);
			}
			else
			{
				foreach (var error in check.Validate($"{path}.{name}", values, isTemplate: name == "self" && (scope & ConditionScope.Hidden) != 0))
					yield return error;
				if (check is LocationCheck { People: { } people })
				{
					if (!isLive)
						yield return OurResources.ConditionPeopleNotAllowed.FormatCurrentCulture($"{path}.{name}");
					foreach (var error in people.Validate($"{path}.{name}.people", ids?.LiveCharacter, isTemplate: false).Concat(people.ValidateNeeds($"{path}.{name}.people", isLive, ids?.Needs))
						.Concat(people.ValidateCast($"{path}.{name}.people", isLive, ids?.Cast)))
						yield return error;
				}
				if (check is CharacterCheck characterCheck)
				{
					foreach (var error in characterCheck.ValidateNeeds($"{path}.{name}", isLive, ids?.Needs).Concat(characterCheck.ValidateCast($"{path}.{name}", isLive, ids?.Cast)))
						yield return error;
				}
			}
		}

		if (Steps is not null && (scope & ConditionScope.Steps) == 0)
			yield return OurResources.ConditionSubjectNotAllowed.FormatCurrentCulture(path, "steps");

		if (Not is not null)
		{
			foreach (var error in Not.Validate($"{path}.not", scope, ids))
				yield return error;
		}

		if (Any is not null)
		{
			if (Any.Count == 0)
				yield return OurResources.DataListEmpty.FormatCurrentCulture($"{path}.any");
			for (var index = 0; index < Any.Count; index++)
			{
				// JSON deserialization doesn't stop null list items, even when the type is non-nullable.
				if (Any[index] is not { } item)
				{
					yield return OurResources.DataListItemEmpty.FormatCurrentCulture($"{path}.any");
				}
				else
				{
					foreach (var error in item.Validate($"{path}.any[{index}]", scope, ids))
						yield return error;
				}
			}
		}
	}
}

/// <summary>
/// Which subjects a condition can check where it's used in the data.
/// </summary>
[Flags]
public enum ConditionScope
{
	None = 0,
	Self = 1,
	Other = 2,
	Location = 4,
	World = 8,
	Steps = 16,

	/// <summary>
	/// The character check can use "hidden", for conditions in templates.
	/// </summary>
	Hidden = 32,

	/// <summary>
	/// The world check can only check the sky.
	/// </summary>
	SkyOnly = 64,

	/// <summary>
	/// The characters are people in the world, so the character checks can use their needs and the flags every character
	/// in the world has (see <see cref="Condition.LiveFlagIds"/>).
	/// </summary>
	Live = 128,

	/// <summary>
	/// Conditions on a character's own values, such as those in the character data.
	/// </summary>
	Character = Self,

	/// <summary>
	/// Conditions in the steps a person carries out.
	/// </summary>
	Step = Self | Other | Location | World | Steps | Live,

	/// <summary>
	/// Who a step talks with, asks, or looks for: the other character is the one considered.
	/// </summary>
	Who = Self | Other | Location | World | Live,

	/// <summary>
	/// Paragraphs of a location's description: the character is the player, and the location is the one described.
	/// </summary>
	Description = Self | Location | World,
}

/// <summary>
/// What a condition is checked against: the character, the other character, the location, the world, and the steps,
/// each null when it isn't there.
/// </summary>
public sealed class ConditionContext
{
	public IConditionSubject? Self { get; init; }

	public IConditionSubject? Other { get; init; }

	public IConditionSubject? Location { get; init; }

	public IConditionSubject? World { get; init; }

	public IStepConditionChecker? Steps { get; init; }
}

/// <summary>
/// The values a condition checks on a subject (a character, a location, or the world).
/// </summary>
public interface IConditionSubject
{
	/// <summary>
	/// Gets the id conditions see for a value: a value list's value, an integer's group, or the id of a calendar item,
	/// or null if there's none.
	/// </summary>
	string? GetValueId(string id);

	/// <summary>
	/// Gets the ids conditions see for a value, for values that can have more than one (such as special days).
	/// </summary>
	IEnumerable<string> GetValueIds(string id) => GetValueId(id) is { } valueId ? [valueId] : [];

	/// <summary>
	/// Gets a number, or null if there's none.
	/// </summary>
	int? GetNumber(string id);

	/// <summary>
	/// Gets whether a flag is set.
	/// </summary>
	bool GetFlag(string id);

	/// <summary>
	/// Gets whether a value can be seen, for templates' hidden checks.
	/// </summary>
	bool HasVisibleValue(string id);

	/// <summary>
	/// Gets how far along a need is, for a character in the world. Null if they don't have the need, or the subject isn't a
	/// character in the world.
	/// </summary>
	NeedStatus? GetNeed(string id) => null;

	/// <summary>
	/// Gets the time of day in minutes since midnight, for the world. Null for any other subject.
	/// </summary>
	int? GetMinuteOfDay() => null;

	/// <summary>
	/// Gets the people there, for a location in the world. Empty for any other subject.
	/// </summary>
	IEnumerable<IConditionSubject> GetPeople() => [];

	/// <summary>
	/// Gets whether a character in the world fills a part in the cast. False for any other subject.
	/// </summary>
	bool IsCast(string id) => false;
}

/// <summary>
/// How far along a need is, as conditions see it: for a level need, its level and the id of the named level it's at (or
/// null if it's below them all, or has none), and for a quota need, what's done of it this period (minutes, or runs for a
/// quota measured in runs) and whether its quota for the period is met.
/// </summary>
public sealed record NeedStatus(double? Level = null, string? LevelId = null, long? Done = null, bool Met = false);

/// <summary>
/// Checks the step part of conditions, for the steps a person is carrying out.
/// </summary>
public interface IStepConditionChecker
{
	bool IsMet(StepsCheck check);
}

/// <summary>
/// A subject made from functions that get the id conditions see for a value, and optionally the value itself (an
/// integer for numbers, or true for a flag that's set) and whether a value can be seen.
/// </summary>
public sealed class ConditionSubject(Func<string, string?> getValueId, Func<string, object?>? getValue = null, Func<string, bool>? hasVisibleValue = null) : IConditionSubject
{
	public string? GetValueId(string id) => getValueId(id);

	public int? GetNumber(string id) => getValue?.Invoke(id) is int number ? number : null;

	public bool GetFlag(string id) => getValue?.Invoke(id) is true;

	public bool HasVisibleValue(string id) => hasVisibleValue?.Invoke(id) ?? (getValueId(id) is not null || getValue?.Invoke(id) is not null);
}

/// <summary>
/// A character as conditions see them, from the values of their properties: a <see cref="CharacterPropertyOption"/>, an
/// integer, a string, or true for a flag that's set, or null for none.
/// </summary>
public sealed class PropertySubject(Func<string, CharacterProperty?> findProperty, Func<string, object?> getValue) : IConditionSubject
{
	/// <summary>
	/// Creates the subject for values keyed by property id, of the properties in a catalog.
	/// </summary>
	public PropertySubject(DataCatalog<CharacterProperty> properties, IReadOnlyDictionary<string, object> values)
		: this(properties.Find, id => values.GetValueOrDefault(id))
	{
	}

	public string? GetValueId(string id) => findProperty(id)?.GetConditionValueId(getValue(id));

	public int? GetNumber(string id) => getValue(id) as int?;

	public bool GetFlag(string id) => getValue(id) is true;

	public bool HasVisibleValue(string id) => getValue(id) is not null;
}

/// <summary>
/// Values a subject must have. Each part it has must be met.
/// </summary>
public abstract class ValueCheck
{
	/// <summary>
	/// The ids allowed for each value: value ids (or group ids) of value list properties, group ids of integer
	/// properties, or ids of calendar items.
	/// </summary>
	public IReadOnlyDictionary<string, IReadOnlyList<string>>? Values { get => m_values; init => m_values = value; }

	/// <summary>
	/// The ids not allowed for each value. A value with nothing in it doesn't meet this either.
	/// </summary>
	public IReadOnlyDictionary<string, IReadOnlyList<string>>? NotValues { get => m_notValues; init => m_notValues = value; }

	/// <summary>
	/// Whether each flag must be set (true) or not set (false).
	/// </summary>
	public IReadOnlyDictionary<string, bool>? Flags { get; init; }

	/// <summary>
	/// The range each number must be in.
	/// </summary>
	public IReadOnlyDictionary<string, NumberRange>? Numbers { get; init; }

	/// <summary>
	/// Whether the check is met by a subject. A missing subject doesn't meet it.
	/// </summary>
	public bool IsMet(IConditionSubject? subject) =>
		subject is not null &&
		(Values ?? s_emptyValues).All(x => subject.GetValueIds(x.Key).Any(id => x.Value.Contains(id, StringComparer.Ordinal))) &&
		(NotValues ?? s_emptyValues).All(x => subject.GetValueIds(x.Key).ToList() is { Count: > 0 } ids && !ids.Any(id => x.Value.Contains(id, StringComparer.Ordinal))) &&
		(Flags ?? s_emptyFlags).All(x => subject.GetFlag(x.Key) == x.Value) &&
		(Numbers ?? s_emptyNumbers).All(x => subject.GetNumber(x.Key) is { } number && x.Value.Contains(number)) &&
		IsMetMore(subject);

	/// <summary>
	/// Checks what a derived check adds.
	/// </summary>
	protected virtual bool IsMetMore(IConditionSubject subject) => true;

	/// <summary>
	/// Gets the ids of the values it checks.
	/// </summary>
	public virtual IEnumerable<string> GetIds() =>
		(Values?.Keys ?? []).Concat(NotValues?.Keys ?? []).Concat(Flags?.Keys ?? []).Concat(Numbers?.Keys ?? []).Distinct(StringComparer.Ordinal);

	internal void ResolveGroups(Func<string, string, IReadOnlyList<string>?> getGroupValues)
	{
		m_values = Resolve(m_values, getGroupValues);
		m_notValues = Resolve(m_notValues, getGroupValues);
	}

	/// <summary>
	/// Checks the ids it uses against what the subject has.
	/// </summary>
	internal virtual IEnumerable<string> Validate(string path, IReadOnlyDictionary<string, ConditionValueInfo>? known, bool isTemplate)
	{
		if (Values is null && NotValues is null && Flags is null && Numbers is null && !HasMore)
			yield return OurResources.ConditionCheckEmpty.FormatCurrentCulture(path);

		foreach (var (name, values) in new[] { ("values", Values), ("notValues", NotValues) })
		{
			if (values is null)
				continue;
			var mapPath = $"{path}.{name}";
			if (values.Count == 0)
				yield return OurResources.DataListEmpty.FormatCurrentCulture(mapPath);
			foreach (var (id, valueIds) in values)
			{
				var listName = $"{mapPath}.{id}";
				var info = known?.GetValueOrDefault(id);
				if (known is not null && (info is not { ValueIds: not null } || (isTemplate && !info.IsValueList)))
				{
					yield return (info is null ? OurResources.ConditionValueIdUnknown : OurResources.ConditionValueIdNotValues).FormatCurrentCulture(mapPath, id);
				}
				else if (valueIds is null || valueIds.Count == 0)
				{
					yield return OurResources.DataListEmpty.FormatCurrentCulture(listName);
				}
				else
				{
					var seen = new HashSet<string>(StringComparer.Ordinal);
					foreach (var valueId in valueIds)
					{
						if (string.IsNullOrWhiteSpace(valueId))
							yield return OurResources.DataListItemIdMissing.FormatCurrentCulture(listName);
						else if (!seen.Add(valueId))
							yield return OurResources.DataListItemIdDuplicate.FormatCurrentCulture(valueId, listName);
						else if (info?.ValueIds is { } allowedIds && !allowedIds.Contains(valueId))
							yield return OurResources.ConditionValueUnknown.FormatCurrentCulture(listName, valueId, id);
					}
				}
			}
		}

		if (Flags is not null)
		{
			if (Flags.Count == 0)
				yield return OurResources.DataListEmpty.FormatCurrentCulture($"{path}.flags");
			foreach (var id in Flags.Keys.Where(x => known is not null && known.GetValueOrDefault(x) is not { IsFlag: true }))
				yield return (known!.ContainsKey(id) ? OurResources.ConditionFlagIdNotFlag : OurResources.ConditionValueIdUnknown).FormatCurrentCulture($"{path}.flags", id);
		}

		if (Numbers is not null)
		{
			if (Numbers.Count == 0)
				yield return OurResources.DataListEmpty.FormatCurrentCulture($"{path}.numbers");
			foreach (var (id, range) in Numbers)
			{
				if (known is not null && known.GetValueOrDefault(id) is not { IsNumber: true })
					yield return (known.ContainsKey(id) ? OurResources.ConditionNumberIdNotNumber : OurResources.ConditionValueIdUnknown).FormatCurrentCulture($"{path}.numbers", id);
				if (range is null || (range.Minimum is null && range.Maximum is null))
					yield return OurResources.DataValueMissing.FormatCurrentCulture($"{path}.numbers.{id}");
				else if (range is { Minimum: { } minimum, Maximum: { } maximum } && maximum < minimum)
					yield return OurResources.IntegerRangeInvalid.FormatCurrentCulture($"{path}.numbers.{id}", maximum, minimum);
			}
		}
	}

	/// <summary>
	/// Whether a derived check has parts of its own.
	/// </summary>
	protected virtual bool HasMore => false;

	private static IReadOnlyDictionary<string, IReadOnlyList<string>>? Resolve(IReadOnlyDictionary<string, IReadOnlyList<string>>? values, Func<string, string, IReadOnlyList<string>?> getGroupValues) =>
		values?.ToDictionary(
			x => x.Key,
			x => x.Value is null ? x.Value! : (IReadOnlyList<string>) x.Value.SelectMany(id => id is null ? [id!] : getGroupValues(x.Key, id) ?? [id]).Distinct(StringComparer.Ordinal).ToList(),
			StringComparer.Ordinal);

	private IReadOnlyDictionary<string, IReadOnlyList<string>>? m_values;
	private IReadOnlyDictionary<string, IReadOnlyList<string>>? m_notValues;

	private static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> s_emptyValues = new Dictionary<string, IReadOnlyList<string>>();
	private static readonly IReadOnlyDictionary<string, bool> s_emptyFlags = new Dictionary<string, bool>();
	private static readonly IReadOnlyDictionary<string, NumberRange> s_emptyNumbers = new Dictionary<string, NumberRange>();
}

/// <summary>
/// Values a character must have: their properties, and for the other character, how they're related to the character.
/// </summary>
public sealed class CharacterCheck : ValueCheck
{
	/// <summary>
	/// The ids of properties that must have no visible value, because they're obscured or have no value. Only
	/// template conditions can use this, and character templates can also list "clothing".
	/// </summary>
	public IReadOnlyList<string>? Hidden { get; init; }

	/// <summary>
	/// What each need must be, by need id. Only where the characters are people in the world.
	/// </summary>
	public IReadOnlyDictionary<string, NeedCheck>? Needs { get; init; }

	/// <summary>
	/// Whether the character must fill (true) or not fill (false) each part in the cast, by the part's id. Only where the
	/// characters are people in the world.
	/// </summary>
	public IReadOnlyDictionary<string, bool>? Cast { get; init; }

	public override IEnumerable<string> GetIds() => base.GetIds().Concat(Hidden ?? []).Distinct(StringComparer.Ordinal);

	protected override bool IsMetMore(IConditionSubject subject) =>
		(Hidden ?? []).All(x => !subject.HasVisibleValue(x)) &&
		(Needs ?? s_emptyNeeds).All(x => subject.GetNeed(x.Key) is { } status && x.Value is not null && x.Value.IsMet(status)) &&
		(Cast ?? s_emptyCast).All(x => subject.IsCast(x.Key) == x.Value);

	protected override bool HasMore => Hidden is not null || Needs is not null || Cast is not null;

	/// <summary>
	/// Checks the parts of the cast it checks: only where the characters are people in the world, each a part in the cast
	/// (when the cast is known).
	/// </summary>
	internal IEnumerable<string> ValidateCast(string path, bool isLive, IReadOnlySet<string>? castIds)
	{
		if (Cast is null)
			yield break;

		var mapPath = $"{path}.cast";
		if (!isLive)
			yield return OurResources.ConditionCastNotAllowed.FormatCurrentCulture(path);
		if (Cast.Count == 0)
			yield return OurResources.DataListEmpty.FormatCurrentCulture(mapPath);
		foreach (var id in Cast.Keys.Where(x => castIds is not null && !castIds.Contains(x)))
			yield return OurResources.DataIdUnknown.FormatCurrentCulture(mapPath, id, CastPart.SectionName);
	}

	private static readonly IReadOnlyDictionary<string, bool> s_emptyCast = new Dictionary<string, bool>();

	/// <summary>
	/// Checks the needs it checks: only where the characters are people in the world, each a need (when the needs are
	/// known), checked in a way that suits it.
	/// </summary>
	internal IEnumerable<string> ValidateNeeds(string path, bool isLive, IReadOnlyDictionary<string, NeedConditionInfo>? needs)
	{
		if (Needs is null)
			yield break;

		var mapPath = $"{path}.needs";
		if (!isLive)
			yield return OurResources.ConditionNeedsNotAllowed.FormatCurrentCulture(path);
		if (Needs.Count == 0)
			yield return OurResources.DataListEmpty.FormatCurrentCulture(mapPath);
		foreach (var (id, check) in Needs)
		{
			NeedConditionInfo? info = null;
			if (needs is not null && !needs.TryGetValue(id, out info))
				yield return OurResources.DataIdUnknown.FormatCurrentCulture(mapPath, id, "needs");
			if (check is null)
			{
				yield return OurResources.DataValueMissing.FormatCurrentCulture($"{mapPath}.{id}");
			}
			else
			{
				foreach (var error in check.Validate($"{mapPath}.{id}", info))
					yield return error;
			}
		}
	}

	private static readonly IReadOnlyDictionary<string, NeedCheck> s_emptyNeeds = new Dictionary<string, NeedCheck>();

	internal override IEnumerable<string> Validate(string path, IReadOnlyDictionary<string, ConditionValueInfo>? known, bool isTemplate)
	{
		foreach (var error in base.Validate(path, known, isTemplate))
			yield return error;

		if (Hidden is { } hidden)
		{
			var listName = $"{path}.hidden";
			if (!isTemplate)
			{
				yield return OurResources.ConditionHiddenNotAllowed.FormatCurrentCulture(path);
			}
			else if (hidden.Count == 0)
			{
				yield return OurResources.DataListEmpty.FormatCurrentCulture(listName);
			}
			else
			{
				var seen = new HashSet<string>(StringComparer.Ordinal);
				foreach (var id in hidden)
				{
					if (string.IsNullOrWhiteSpace(id))
						yield return OurResources.DataListItemIdMissing.FormatCurrentCulture(listName);
					else if (!seen.Add(id))
						yield return OurResources.DataListItemIdDuplicate.FormatCurrentCulture(id, listName);
					else if (known is not null && id != CharacterData.ClothingPlaceholderId && !known.ContainsKey(id))
						yield return OurResources.TemplateHiddenPropertyUnknown.FormatCurrentCulture(listName, id);
				}
			}
		}
	}
}

/// <summary>
/// Values a location must have, and who must be there.
/// </summary>
public sealed class LocationCheck : ValueCheck
{
	/// <summary>
	/// Values someone at the location, other than the character, must have. Only where the characters are people in the
	/// world.
	/// </summary>
	public CharacterCheck? People { get; init; }

	/// <summary>
	/// Whether the check is met by a location, with the character, who doesn't count among the people there.
	/// </summary>
	public bool IsMet(IConditionSubject? subject, IConditionSubject? character) =>
		IsMet(subject) && (People is null || subject!.GetPeople().Any(x => x != character && People.IsMet(x)));

	protected override bool HasMore => People is not null;
}

/// <summary>
/// Values the world must have, including the calendar's, and the time of day it must be.
/// </summary>
public sealed class WorldCheck : ValueCheck
{
	/// <summary>
	/// The times of day it must be within.
	/// </summary>
	public TimeRange? Time { get; init; }

	protected override bool IsMetMore(IConditionSubject subject) => Time is null || (subject.GetMinuteOfDay() is { } minute && Time.Contains(minute));

	protected override bool HasMore => Time is not null;

	internal override IEnumerable<string> Validate(string path, IReadOnlyDictionary<string, ConditionValueInfo>? known, bool isTemplate)
	{
		foreach (var error in base.Validate(path, known, isTemplate))
			yield return error;
		if (Time is not null)
		{
			foreach (var error in Time.Validate($"{path}.time"))
				yield return error;
		}
	}
}

/// <summary>
/// The times of day from a start to an end, which wraps past midnight when the end is before the start.
/// </summary>
public sealed class TimeRange
{
	/// <summary>
	/// The time of day it starts at, in minutes since midnight, or null for midnight.
	/// </summary>
	public Duration? Start { get; init; }

	/// <summary>
	/// The time of day it ends at, not included, in minutes since midnight, or null for midnight at the end of the day.
	/// </summary>
	public Duration? End { get; init; }

	/// <summary>
	/// Whether a time of day, in minutes since midnight, is within it.
	/// </summary>
	public bool Contains(int minute)
	{
		var start = Start?.Minutes ?? 0;
		var end = End?.Minutes ?? MinutesPerDay;
		return start < end ? minute >= start && minute < end : minute >= start || minute < end;
	}

	/// <summary>
	/// The times of day it starts or ends at, in minutes since midnight, when whether it's met can change.
	/// </summary>
	public IEnumerable<int> Changes => new[] { Start?.Minutes ?? 0, (End?.Minutes ?? MinutesPerDay) % MinutesPerDay }.Distinct();

	internal IEnumerable<string> Validate(string path)
	{
		if (Start is null && End is null)
			yield return OurResources.DataValueMissing.FormatCurrentCulture(path);
		if (Start is { } start && start >= MinutesPerDay)
			yield return OurResources.DataNumberTooLarge.FormatCurrentCulture($"{path}.start", start.Minutes, MinutesPerDay - 1);
		if (End is { } end && end > MinutesPerDay)
			yield return OurResources.DataNumberTooLarge.FormatCurrentCulture($"{path}.end", end.Minutes, MinutesPerDay);
		if (End is { } last && last < 1)
			yield return OurResources.DataNumberTooSmall.FormatCurrentCulture($"{path}.end", last.Minutes, 1);
		if ((Start?.Minutes ?? 0) == (End?.Minutes ?? MinutesPerDay) % MinutesPerDay && Start is not null && End is not null)
			yield return OurResources.TimeRangeEmpty.FormatCurrentCulture(path);
	}

	private const int MinutesPerDay = 24 * 60;
}

/// <summary>
/// What a need of a character in the world must be: for a level need, at one of its named levels, or its level in a range,
/// and for a quota need, what's done of it this period in a range, or whether its quota is met. Has at least one, of those
/// that suit the need.
/// </summary>
public sealed class NeedCheck
{
	/// <summary>
	/// For a level need, the ids of its named levels, one of which it must be at.
	/// </summary>
	public IReadOnlyList<string>? Levels { get; init; }

	/// <summary>
	/// For a level need, the range its level (rounded down) must be in.
	/// </summary>
	public NumberRange? Value { get; init; }

	/// <summary>
	/// For a quota need, the range what's done this period must be in: minutes, or runs for a quota measured in runs.
	/// </summary>
	public AmountRange? Done { get; init; }

	/// <summary>
	/// For a quota need, whether its quota for the period must be met (true) or not (false).
	/// </summary>
	public bool? Met { get; init; }

	public bool IsMet(NeedStatus status) =>
		(Levels is null || (status.LevelId is { } levelId && Levels.Contains(levelId, StringComparer.Ordinal))) &&
		(Value is null || (status.Level is { } level && Value.Contains((int) Math.Floor(level)))) &&
		(Done is null || (status.Done is { } done && Done.Contains(done))) &&
		(Met is null || (status.Done is not null && status.Met == Met));

	internal IEnumerable<string> Validate(string path, NeedConditionInfo? info)
	{
		if (Levels is null && Value is null && Done is null && Met is null)
			yield return OurResources.ConditionCheckEmpty.FormatCurrentCulture(path);
		if (info is not null && info.IsQuota && (Levels is not null || Value is not null))
			yield return OurResources.ConditionNeedNotLevel.FormatCurrentCulture(path);
		if (info is not null && !info.IsQuota && (Done is not null || Met is not null))
			yield return OurResources.ConditionNeedNotQuota.FormatCurrentCulture(path);
		if (Levels is not null)
		{
			var listName = $"{path}.levels";
			if (Levels.Count == 0)
				yield return OurResources.DataListEmpty.FormatCurrentCulture(listName);
			var seen = new HashSet<string>(StringComparer.Ordinal);
			foreach (var id in Levels)
			{
				if (string.IsNullOrWhiteSpace(id))
					yield return OurResources.DataListItemIdMissing.FormatCurrentCulture(listName);
				else if (!seen.Add(id))
					yield return OurResources.DataListItemIdDuplicate.FormatCurrentCulture(id, listName);
				else if (info is { IsQuota: false } && !info.LevelIds.Contains(id))
					yield return OurResources.DataIdUnknown.FormatCurrentCulture(listName, id, "levels");
			}
		}

		if (Value is not null)
		{
			if (Value.Minimum is null && Value.Maximum is null)
				yield return OurResources.DataValueMissing.FormatCurrentCulture($"{path}.value");
			else if (Value is { Minimum: { } minimum, Maximum: { } maximum } && maximum < minimum)
				yield return OurResources.IntegerRangeInvalid.FormatCurrentCulture($"{path}.value", maximum, minimum);
		}

		if (Done is not null)
		{
			foreach (var error in Done.Validate($"{path}.done"))
				yield return error;
		}
	}
}

/// <summary>
/// A range an amount must be in, with either end left open: minutes, written as a duration, or a count.
/// </summary>
public sealed class AmountRange
{
	public Duration? Minimum { get; init; }

	public Duration? Maximum { get; init; }

	public bool Contains(long amount) => amount >= (Minimum?.Minutes ?? long.MinValue) && amount <= (Maximum?.Minutes ?? long.MaxValue);

	internal IEnumerable<string> Validate(string path)
	{
		if (Minimum is null && Maximum is null)
			yield return OurResources.DataValueMissing.FormatCurrentCulture(path);
		else if (Minimum is { } minimum && Maximum is { } maximum && maximum < minimum)
			yield return OurResources.IntegerRangeInvalid.FormatCurrentCulture(path, maximum.Minutes, minimum.Minutes);
	}
}

/// <summary>
/// What conditions can check about a need: whether it's a quota need, and the ids of a level need's named levels.
/// </summary>
public sealed record NeedConditionInfo(bool IsQuota, IReadOnlySet<string> LevelIds);

/// <summary>
/// A range a number must be in, with either end left open.
/// </summary>
public sealed class NumberRange
{
	/// <summary>
	/// The lowest number allowed, or null for no lower limit.
	/// </summary>
	public int? Minimum { get; init; }

	/// <summary>
	/// The highest number allowed, or null for no upper limit.
	/// </summary>
	public int? Maximum { get; init; }

	public bool Contains(int number) => number >= (Minimum ?? int.MinValue) && number <= (Maximum ?? int.MaxValue);
}

/// <summary>
/// What a condition can check about one value of a subject: the ids it can have (for "values" and "notValues"), and
/// whether it's a flag or a number.
/// </summary>
public sealed record ConditionValueInfo(IReadOnlySet<string>? ValueIds, bool IsValueList = false, bool IsFlag = false, bool IsNumber = false);

/// <summary>
/// What conditions can check on each subject, by id.
/// </summary>
public sealed class ConditionIds
{
	public IReadOnlyDictionary<string, ConditionValueInfo> Character { get; init; } = s_empty;

	/// <summary>
	/// The other character's values: the character's, plus how they're related to the character.
	/// </summary>
	public IReadOnlyDictionary<string, ConditionValueInfo> Other { get; init; } = s_empty;

	public IReadOnlyDictionary<string, ConditionValueInfo> Location { get; init; } = s_empty;

	public IReadOnlyDictionary<string, ConditionValueInfo> World { get; init; } = s_empty;

	/// <summary>
	/// The world's values for conditions that can only check the sky.
	/// </summary>
	public IReadOnlyDictionary<string, ConditionValueInfo> Sky { get; init; } = s_empty;

	/// <summary>
	/// The character's values where characters are people in the world: their own, plus the flags every character in the
	/// world has.
	/// </summary>
	public IReadOnlyDictionary<string, ConditionValueInfo> LiveCharacter { get; init; } = s_empty;

	/// <summary>
	/// The other character's values where characters are people in the world.
	/// </summary>
	public IReadOnlyDictionary<string, ConditionValueInfo> LiveOther { get; init; } = s_empty;

	/// <summary>
	/// What conditions can check about each need, by id, or null if the needs aren't known.
	/// </summary>
	public IReadOnlyDictionary<string, NeedConditionInfo>? Needs { get; init; }

	/// <summary>
	/// The ids of the parts in the cast, or null if the cast isn't known.
	/// </summary>
	public IReadOnlySet<string>? Cast { get; init; }

	/// <summary>
	/// Creates the ids conditions can check from the properties, the calendar, the needs, and the cast. Without a calendar,
	/// the world has no calendar values, and without needs or a cast, the needs and parts conditions check aren't checked.
	/// </summary>
	public static ConditionIds Create(IEnumerable<CharacterProperty> properties, CalendarSettings? calendar, IEnumerable<Need?>? needs = null, IEnumerable<CastPart?>? cast = null)
	{
		var character = new Dictionary<string, ConditionValueInfo>(StringComparer.Ordinal);
		var location = new Dictionary<string, ConditionValueInfo>(StringComparer.Ordinal);
		var world = new Dictionary<string, ConditionValueInfo>(StringComparer.Ordinal);
		foreach (var property in properties.Where(x => x is not null && !string.IsNullOrWhiteSpace(x.Id)))
		{
			var target = property.On switch
			{
				PropertyOwner.Location => location,
				PropertyOwner.World => world,
				_ => character,
			};
			target.TryAdd(property.Id, GetInfo(property));
		}

		var other = new Dictionary<string, ConditionValueInfo>(character, StringComparer.Ordinal);
		foreach (var id in Condition.OtherFlagIds)
			other.TryAdd(id, new ConditionValueInfo(null, IsFlag: true));

		var sky = new Dictionary<string, ConditionValueInfo>(StringComparer.Ordinal);
		if (calendar is not null)
		{
			static IReadOnlySet<string> Ids<T>(IEnumerable<T>? items) where T : IIdentified => (items ?? []).Where(x => x is not null).Select(x => x.Id).ToHashSet(StringComparer.Ordinal);
			world.TryAdd(Condition.SeasonValue, new ConditionValueInfo(Ids(calendar.Seasons), IsValueList: true));
			world.TryAdd(Condition.WeekValue, new ConditionValueInfo(Ids(calendar.Weeks), IsValueList: true));
			world.TryAdd(Condition.DayValue, new ConditionValueInfo(Ids(calendar.Days), IsValueList: true));
			world.TryAdd(Condition.SpecialDayValue, new ConditionValueInfo(Ids(calendar.SpecialDays), IsValueList: true));
			world.TryAdd(Condition.DayPartValue, new ConditionValueInfo(Ids(calendar.DayParts), IsValueList: true));
			sky[Condition.SkyValue] = new ConditionValueInfo(Ids(calendar.Skies), IsValueList: true);
			world.TryAdd(Condition.SkyValue, sky[Condition.SkyValue]);
			foreach (var id in Condition.WorldNumberIds)
				world.TryAdd(id, new ConditionValueInfo(null, IsNumber: true));
		}

		var liveCharacter = new Dictionary<string, ConditionValueInfo>(character, StringComparer.Ordinal);
		var liveOther = new Dictionary<string, ConditionValueInfo>(other, StringComparer.Ordinal);
		foreach (var id in Condition.LiveFlagIds)
		{
			liveCharacter.TryAdd(id, new ConditionValueInfo(null, IsFlag: true));
			liveOther.TryAdd(id, new ConditionValueInfo(null, IsFlag: true));
		}

		return new ConditionIds
		{
			Character = character,
			Other = other,
			Location = location,
			World = world,
			Sky = sky,
			LiveCharacter = liveCharacter,
			LiveOther = liveOther,
			Cast = cast?.Where(x => x is not null && !string.IsNullOrWhiteSpace(x.Id)).Select(x => x!.Id).ToHashSet(StringComparer.Ordinal),

			Needs = needs?.Where(x => x is not null && !string.IsNullOrWhiteSpace(x.Id))
				.GroupBy(x => x!.Id, StringComparer.Ordinal)
				.ToDictionary(x => x.Key, x => new NeedConditionInfo(x.First()!.Quota is not null,
					(x.First()!.Level?.Levels ?? []).Where(level => level is not null && !string.IsNullOrWhiteSpace(level.Id)).Select(level => level.Id).ToHashSet(StringComparer.Ordinal)), StringComparer.Ordinal),
		};
	}

	/// <summary>
	/// Gets what conditions can check about a property: the ids of a value list's values, or an integer's groups (if it
	/// has any) and its numbers, or whether a flag is set. Strings can't be checked.
	/// </summary>
	public static ConditionValueInfo GetInfo(CharacterProperty property) => property.Type switch
	{
		CharacterPropertyType.ValueList => new ConditionValueInfo(property.GetConditionValueIds().ToHashSet(StringComparer.Ordinal), IsValueList: true),
		CharacterPropertyType.Integer => new ConditionValueInfo(property.Groups is null ? null : property.GetConditionValueIds().ToHashSet(StringComparer.Ordinal), IsNumber: true),
		CharacterPropertyType.Flag => new ConditionValueInfo(null, IsFlag: true),
		_ => new ConditionValueInfo(null),
	};

	private static readonly IReadOnlyDictionary<string, ConditionValueInfo> s_empty = new Dictionary<string, ConditionValueInfo>();
}
