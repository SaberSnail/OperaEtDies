using GoldenAnvil.Utility;

namespace OperaEtDies.Data;

/// <summary>
/// A part in the story's cast, such as the player's spouse or best friend: someone special to the story, chosen when the
/// world is created, whom events and conditions can refer to by the part's id. See Docs/DataFiles.md.
/// </summary>
public sealed class CastPart : IIdentified
{
	/// <summary>
	/// The name of the cast section of the data.
	/// </summary>
	public const string SectionName = "cast";

	public required string Id { get; init; }

	/// <summary>
	/// Where whoever fills the part comes from.
	/// </summary>
	public required CastSource From { get; init; }

	/// <summary>
	/// For a part filled from a household in the data, the id of the household.
	/// </summary>
	[AllowedFor(nameof(From), CastSource.Household)]
	[RequiredFor(nameof(From), CastSource.Household)]
	public string? Household { get; init; }

	/// <summary>
	/// For a part filled from a household in the data, the id of the category of its members to choose from, or null for
	/// any of them.
	/// </summary>
	[AllowedFor(nameof(From), CastSource.Household)]
	public string? Member { get; init; }

	/// <summary>
	/// Who can fill the part: the character is the player, and the other character is the one considered. Without it,
	/// anyone from where the part comes from can.
	/// </summary>
	public Condition? Who { get; init; }

	/// <summary>
	/// Which of those who can fill the part are more likely to.
	/// </summary>
	public CastPreferences? Prefer { get; init; }

	/// <summary>
	/// Whether the part must be filled, so it's an error if no one can fill it.
	/// </summary>
	public bool Required { get; init; }

	/// <summary>
	/// Whether someone who already fills another part can fill it too.
	/// </summary>
	public bool Shared { get; init; }

	/// <summary>
	/// The relationship score with the player that whoever fills the part is given, or null to leave it as it is.
	/// </summary>
	public IntegerRange? Score { get; init; }

	/// <summary>
	/// What conditions in the part can check: the player, the one considered, and the world.
	/// </summary>
	public const ConditionScope WhoScope = ConditionScope.Self | ConditionScope.Other | ConditionScope.World | ConditionScope.Live;

	/// <summary>
	/// Checks the part against the rest of the data: the households, and the conditions.
	/// </summary>
	internal IEnumerable<string> Validate(string path, IReadOnlyList<HouseholdTemplate> households, ConditionIds ids)
	{
		if (GameEvent.ReservedRoleNames.Contains(Id, StringComparer.Ordinal))
			yield return OurResources.CastIdReserved.FormatCurrentCulture(Id);


		foreach (var (property, isSet) in new[] { (nameof(Household), Household is not null), (nameof(Member), Member is not null) })
		{
			var name = DataRules.GetDataName(typeof(CastPart), property);
			switch (DataRules.Check(this, property, isSet))
			{
			case DataRuleViolation.NotAllowed:
				yield return OurResources.CastSettingNotAllowed.FormatCurrentCulture($"{path}.{name}");
				break;
			case DataRuleViolation.Missing:
				yield return OurResources.DataValueMissing.FormatCurrentCulture($"{path}.{name}");
				break;
			}
		}

		if (From == CastSource.Household && !string.IsNullOrWhiteSpace(Household))
		{
			if (households.FirstOrDefault(x => x?.Id == Household) is not { } household)
				yield return OurResources.DataIdUnknown.FormatCurrentCulture($"{path}.household", Household, HouseholdTemplate.SectionName);
			else if (Member is not null && !(household.Members ?? []).Any(x => x?.Id == Member))
				yield return OurResources.DataIdUnknown.FormatCurrentCulture($"{path}.member", Member, "members");
		}

		if (Who is not null)
		{
			foreach (var error in Who.Validate($"{path}.who", WhoScope, ids))
				yield return error;
		}

		if (Prefer is { } prefer)
		{
			if (prefer.Nearby is { } nearby && nearby < 1)
				yield return OurResources.DataNumberTooSmall.FormatCurrentCulture($"{path}.prefer.nearby", nearby, 1);
			if (prefer.SimilarAge is { } similarAge && similarAge < 1)
				yield return OurResources.DataNumberTooSmall.FormatCurrentCulture($"{path}.prefer.similarAge", similarAge, 1);
		}

		if (Score is { } score)
		{
			foreach (var error in RelationshipSettings.ValidateScoreRange($"{path}.score", score))
				yield return error;
		}
	}
}

/// <summary>
/// Where whoever fills a part in the cast comes from.
/// </summary>
public enum CastSource
{
	/// <summary>
	/// The player's household, other than the player.
	/// </summary>
	PlayerHousehold,

	/// <summary>
	/// The village's households, other than the player's and those from the data.
	/// </summary>
	Village,

	/// <summary>
	/// A household from the data.
	/// </summary>
	Household,
}

/// <summary>
/// Which of those who can fill a part in the cast are more likely to. Each preference multiplies how likely each one is.
/// </summary>
public sealed class CastPreferences
{
	/// <summary>
	/// Someone whose home is this many quarters away from the player's is half as likely to be chosen as someone in the
	/// same quarter, or null for no preference.
	/// </summary>
	public int? Nearby { get; init; }

	/// <summary>
	/// Someone this many years older or younger than the player is half as likely to be chosen as someone of the same age,
	/// or null for no preference.
	/// </summary>
	public int? SimilarAge { get; init; }

	/// <summary>
	/// Whether only the oldest of those who can fill the part are chosen from.
	/// </summary>
	public bool Oldest { get; init; }
}
