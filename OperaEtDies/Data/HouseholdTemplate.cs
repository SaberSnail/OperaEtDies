using GoldenAnvil.Utility;

namespace OperaEtDies.Data;

/// <summary>
/// A household defined in the data, such as a knight and his men, generated with the village alongside its families.
/// Its members are made from categories, each with the values they're given, rather than as a family.
/// </summary>
public sealed class HouseholdTemplate : IIdentified
{
	public const string SectionName = "households";

	public required string Id { get; init; }

	/// <summary>
	/// The kind of quarter its home is in. A quarter of the kind is added to the village if it doesn't have one.
	/// </summary>
	public required string QuarterKind { get; init; }

	/// <summary>
	/// The id of the house template for its home.
	/// </summary>
	public required string Home { get; init; }

	/// <summary>
	/// How wealthy the household is.
	/// </summary>
	public required WealthLevel Wealth { get; init; }

	/// <summary>
	/// Whether its members start beyond the village, away until something brings them in.
	/// </summary>
	public bool StartsAway { get; init; }

	/// <summary>
	/// The relationship score its members start with toward everyone outside the household, in place of the relationships'
	/// stranger score, or null to use it.
	/// </summary>
	public IntegerRange? Score { get; init; }

	/// <summary>
	/// The categories of its members. The first member of the first category is the head of the household.
	/// </summary>
	public required IReadOnlyList<HouseholdMember> Members { get; init; }

	/// <summary>
	/// Checks the template against the rest of the data: the kinds of quarter, the houses, and the character properties.
	/// </summary>
	internal IEnumerable<string> Validate(string path, LocationList locations, IReadOnlyDictionary<string, CharacterProperty> properties, FamilyRoles roles)
	{
		if (string.IsNullOrWhiteSpace(QuarterKind))
			yield return OurResources.DataValueMissing.FormatCurrentCulture($"{path}.quarterKind");
		else if (locations.QuarterKinds.FirstOrDefault(x => x?.Id == QuarterKind) is not { } kind)
			yield return OurResources.DataIdUnknown.FormatCurrentCulture($"{path}.quarterKind", QuarterKind, "quarterKinds");
		else if (kind.Area == MapArea.Beyond)
			yield return OurResources.HouseholdQuarterKindBeyond.FormatCurrentCulture($"{path}.quarterKind", QuarterKind);
		else if (!locations.Quarters.Any(x => x?.Kind == QuarterKind))
			yield return OurResources.HouseholdQuarterKindNoQuarters.FormatCurrentCulture($"{path}.quarterKind", QuarterKind);

		if (string.IsNullOrWhiteSpace(Home))
			yield return OurResources.DataValueMissing.FormatCurrentCulture($"{path}.home");
		else if (!locations.Houses.Any(x => x?.Id == Home))
			yield return OurResources.DataIdUnknown.FormatCurrentCulture($"{path}.home", Home, "houses");

		if (StartsAway && !locations.QuarterKinds.Any(x => x is { Area: MapArea.Beyond, MinCount: > 0 }))
			yield return OurResources.HouseholdNoBeyond.FormatCurrentCulture($"{path}.startsAway");

		if (Score is { } score)
		{
			foreach (var error in RelationshipSettings.ValidateScoreRange($"{path}.score", score))
				yield return error;
		}


		var members = Members ?? [];
		foreach (var error in DataValidation.ValidateIdentifiedItems($"{path}.members", members, x => x.Id, null))
			yield return error;
		for (var index = 0; index < members.Count; index++)
		{
			if (members[index] is { } member && !string.IsNullOrWhiteSpace(member.Id))
			{
				foreach (var error in member.Validate($"{path}.members[{member.Id}]", isHead: index == 0, properties, roles))
					yield return error;
			}
		}
	}
}

/// <summary>
/// A category of the members of a household from the data: how many of them there are, and the values each is given.
/// Everything else about them is chosen at random, as for anyone else.
/// </summary>
public sealed class HouseholdMember : IIdentified
{
	public required string Id { get; init; }

	/// <summary>
	/// How many members are in the category.
	/// </summary>
	public int Count { get; init; } = 1;

	/// <summary>
	/// The range of their ages.
	/// </summary>
	public required IntegerRange Age { get; init; }

	/// <summary>
	/// The values of value list character properties each is given, by property id.
	/// </summary>
	public IReadOnlyDictionary<string, string>? Values { get; init; }

	/// <summary>
	/// The flag character properties each is given, set (true) or not (false), by property id.
	/// </summary>
	public IReadOnlyDictionary<string, bool>? Flags { get; init; }

	internal IEnumerable<string> Validate(string path, bool isHead, IReadOnlyDictionary<string, CharacterProperty> properties, FamilyRoles roles)
	{
		if (Count < 1)
			yield return OurResources.DataNumberTooSmall.FormatCurrentCulture($"{path}.count", Count, 1);
		if (isHead && Count != 1)
			yield return OurResources.HouseholdHeadCount.FormatCurrentCulture($"{path}.count");

		if (Age is null)
		{
			yield return OurResources.DataValueMissing.FormatCurrentCulture($"{path}.age");
		}
		else if (Age.Maximum < Age.Minimum)
		{
			yield return OurResources.IntegerRangeInvalid.FormatCurrentCulture($"{path}.age", Age.Maximum, Age.Minimum);
		}
		else if (properties.GetValueOrDefault(roles.Properties.Age) is { } age && age.GetRange(CharacterKind.Npc) is { } range && (Age.Minimum < range.Minimum || Age.Maximum > range.Maximum))
		{
			yield return OurResources.HouseholdAgeOutOfRange.FormatCurrentCulture($"{path}.age", range.Minimum, range.Maximum);
		}

		// The game gives everyone their roles, last name, and head's name.
		var set = new[] { roles.Properties.Age, roles.Properties.LastName, roles.Properties.WorkRole, roles.Properties.HouseholdRole, roles.Properties.HeadName, roles.Properties.AtWork };
		foreach (var (id, valueId) in Values ?? new Dictionary<string, string>())
		{
			var valuePath = $"{path}.values.{id}";
			if (properties.GetValueOrDefault(id) is not { } property)
				yield return OurResources.DataIdUnknown.FormatCurrentCulture($"{path}.values", id, "properties");
			else if (property.Type != CharacterPropertyType.ValueList)
				yield return OurResources.HouseholdValueNotValueList.FormatCurrentCulture($"{path}.values", id);
			else if (set.Contains(id, StringComparer.Ordinal) || (isHead && id == roles.Properties.HeadRelation))
				yield return OurResources.HouseholdValueSetByGame.FormatCurrentCulture($"{path}.values", id);
			else if (!(property.Values ?? []).Any(x => x?.Id == valueId))
				yield return OurResources.ConditionValueUnknown.FormatCurrentCulture(valuePath, valueId, id);
		}

		if (!isHead && Values?.ContainsKey(roles.Properties.HeadRelation) != true)
			yield return OurResources.HouseholdHeadRelationMissing.FormatCurrentCulture($"{path}.values", roles.Properties.HeadRelation);

		foreach (var id in (Flags ?? new Dictionary<string, bool>()).Keys)
		{
			if (properties.GetValueOrDefault(id) is not { } property)
				yield return OurResources.DataIdUnknown.FormatCurrentCulture($"{path}.flags", id, "properties");
			else if (property.Type != CharacterPropertyType.Flag)
				yield return OurResources.ConditionFlagIdNotFlag.FormatCurrentCulture($"{path}.flags", id);
		}
	}
}
