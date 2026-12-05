using System.Text.Json.Serialization;
using GoldenAnvil.Utility;
using OperaEtDies.Utility.Random;

namespace OperaEtDies.Data;

/// <summary>
/// A place that can be added to the town when a new game is created. Each template is meant to be used once, but can
/// be used again if the town runs out.
/// </summary>
public abstract class LocationTemplate : IIdentified, IHasFrequency
{
	public required string Id { get; init; }

	/// <summary>
	/// The name shown for the place. Houses don't have one, since they're named after the family that lives there.
	/// </summary>
	public string? Title { get; init; }

	/// <summary>
	/// The descriptions of the location.
	/// </summary>
	public required LocationDescription Description { get; init; }

	/// <summary>
	/// One sentence, used when the location is listed as a place to go.
	/// </summary>
	[JsonIgnore]
	public string ShortDescription => Description.Short.Text;

	/// <summary>
	/// Gets the paragraph shown when arriving at the location: the medium description's sentences whose conditions are
	/// met, joined with spaces.
	/// </summary>
	public string GetMediumDescription(ConditionContext context) =>
		string.Join(" ", Description.Medium.Where(x => Condition.IsMet(x.When, context)).Select(x => x.Text));

	/// <summary>
	/// Gets the paragraphs shown when examining the location: the long description's paragraphs whose conditions are met.
	/// </summary>
	public IReadOnlyList<string> GetLongDescription(ConditionContext context) =>
		Description.Long.Where(x => Condition.IsMet(x.When, context)).Select(x => x.Text).ToList();

	/// <summary>
	/// Gets the conditions of the medium and long descriptions, with the path to each, for checking against the
	/// properties and the calendar.
	/// </summary>
	internal IEnumerable<(string Path, Condition Condition)> GetDescriptionConditions(string path) =>
		(Description.Medium ?? []).Select((x, index) => (Text: x, Path: $"{path}.description.medium[{index}].when"))
			.Concat((Description.Long ?? []).Select((x, index) => (Text: x, Path: $"{path}.description.long[{index}].when")))
			.Where(x => x.Text?.When is not null)
			.Select(x => (x.Path, x.Text.When!));

	/// <summary>
	/// How likely the template is to be chosen, compared to the other templates that could be used.
	/// </summary>
	public FrequencyLevel Frequency { get; init; } = new(Utility.Random.Frequency.Common);

	/// <summary>
	/// How likely someone is to come by, which decides how comfortable someone there alone is with how covered they are,
	/// or null to use the quarter kind's, or the modesty settings' for its kind of location.
	/// </summary>
	public FrequencyLevel? Traffic { get; init; }

	/// <summary>
	/// How much more (or, when negative, less) comfortable people there are with how covered they are, or null to use the
	/// quarter kind's.
	/// </summary>
	public int? ModestyComfort { get; init; }

	/// <summary>
	/// Who can come in, and what the player is told when they can't, or null if anyone can.
	/// </summary>
	public LocationEntry? Enter { get; init; }

	/// <summary>
	/// Checks that every description is filled in.
	/// </summary>
	internal IEnumerable<string> ValidateDescriptions()
	{
		if (string.IsNullOrWhiteSpace(ShortDescription))
			yield return OurResources.LocationDescriptionMissing.FormatCurrentCulture(Id, "description.short");
		var medium = Description.Medium ?? [];
		if (medium.Count == 0)
			yield return OurResources.LocationDescriptionMissing.FormatCurrentCulture(Id, "description.medium");
		else if (medium.Any(x => string.IsNullOrWhiteSpace(x?.Text)))
			yield return OurResources.LocationDescriptionParagraphBlank.FormatCurrentCulture(Id, "description.medium");
		else if (medium[0].When is not null)
			yield return OurResources.LocationDescriptionFirstConditional.FormatCurrentCulture(Id);
		var paragraphs = Description.Long ?? [];
		if (paragraphs.Count == 0)
			yield return OurResources.LocationDescriptionMissing.FormatCurrentCulture(Id, "description.long");
		else if (paragraphs.Any(x => string.IsNullOrWhiteSpace(x?.Text)))
			yield return OurResources.LocationDescriptionParagraphBlank.FormatCurrentCulture(Id, "description.long");
	}
}

/// <summary>
/// A group of houses and businesses, such as a lane, a square, or a cluster of farms, connected to other quarters. A
/// quarter with neither is a landmark, such as a churchyard or a common.
/// </summary>
public sealed class QuarterTemplate : LocationTemplate
{
	/// <summary>
	/// The kind of quarter, which decides which businesses can be in it.
	/// </summary>
	public required string Kind { get; init; }

	/// <summary>
	/// How many houses the quarter holds, and how wealthy the households living in them are. Optional; without it, nobody
	/// lives in the quarter.
	/// </summary>
	public QuarterHouses? Houses { get; init; }

	/// <summary>
	/// How wealthy the households living in the quarter are, or null if it has no houses.
	/// </summary>
	[JsonIgnore]
	public WealthLevel? Wealth => Houses?.Wealth;

	/// <summary>
	/// The most businesses the quarter holds.
	/// </summary>
	public int Businesses { get; init; }

	/// <summary>
	/// The quarter's size on the map. It can be turned either way.
	/// </summary>
	public QuarterSize Size { get; init; } = new();

	/// <summary>
	/// Whether the quarter is a landmark: a place with no houses or businesses of its own.
	/// </summary>
	public bool IsLandmark => Houses is null && Businesses == 0;

	/// <summary>
	/// The id of a map feature the quarter borders, such as a forest, beyond any its kind borders. The quarter is only used
	/// in towns that have the feature.
	/// </summary>
	public string? Borders { get; init; }

	/// <summary>
	/// Sentences used instead of a map feature's own text when the quarter borders it, by feature id. Each is a template
	/// whose only placeholder is the direction the feature is in.
	/// </summary>
	public IReadOnlyDictionary<string, LongText>? FeatureText { get; init; }

	/// <summary>
	/// The most houses the quarter holds.
	/// </summary>
	public int MaxHouses => Houses?.Maximum ?? 0;

	/// <summary>
	/// The fewest houses the quarter should have, if there are enough households to fill it.
	/// </summary>
	public int MinHouses => Houses?.Minimum ?? 0;
}

/// <summary>
/// A home for one household.
/// </summary>
public sealed class HouseTemplate : LocationTemplate
{
	/// <summary>
	/// How wealthy the household living in the house is.
	/// </summary>
	public required WealthLevel Wealth { get; init; }

	/// <summary>
	/// Whether the house starts hidden, until an event reveals it. Hidden houses are only for households from the data.
	/// </summary>
	public bool Hidden { get; init; }

	/// <summary>
	/// Whether the house is out in the open, such as a camp, so portraits of the people in it are drawn as they would be in
	/// its quarter rather than in a home.
	/// </summary>
	public bool Outdoors { get; init; }
}


/// <summary>
/// Who can come into a location, and what the player is told when they can't.
/// </summary>
public sealed class LocationEntry
{
	/// <summary>
	/// Who can come in. It checks the one coming in, the location they're coming in from, and the world.
	/// </summary>
	public required Condition When { get; init; }

	/// <summary>
	/// What the player is told when they can't come in.
	/// </summary>
	public required LongText Refused { get; init; }
}

/// <summary>
/// A place where a business is run, such as a forge or a mill.
/// </summary>
public sealed class BusinessTemplate : LocationTemplate
{
	/// <summary>
	/// The id of the profession whose businesses can be run from this place.
	/// </summary>
	public required string Profession { get; init; }

	/// <summary>
	/// The kinds of quarter the business can be in.
	/// </summary>
	public required IReadOnlyList<string> QuarterKinds { get; init; }
}

/// <summary>
/// How many houses a quarter holds, and how wealthy the households living in them are.
/// </summary>
public sealed class QuarterHouses
{
	public required int Minimum { get; init; }

	public required int Maximum { get; init; }

	/// <summary>
	/// Weights how many houses the quarter is planned to have, or null to lean toward fewer.
	/// </summary>
	public WeightShape? Shape { get; init; }

	public required WealthLevel Wealth { get; init; }
}

/// <summary>
/// The descriptions of a location.
/// </summary>
public sealed class LocationDescription
{
	/// <summary>
	/// One sentence, used when the location is listed as a place to go.
	/// </summary>
	public required LongText Short { get; init; }

	/// <summary>
	/// The sentences of the paragraph shown when arriving at the location, joined with spaces. Each but the first can be
	/// shown only when its condition is met.
	/// </summary>
	public required IReadOnlyList<DescriptionText> Medium { get; init; }

	/// <summary>
	/// Several paragraphs, shown when examining the location, each only when its condition is met.
	/// </summary>
	public required IReadOnlyList<DescriptionText> Long { get; init; }
}

/// <summary>
/// Text in a location's description, which can be shown only when a condition is met.
/// </summary>
public sealed class DescriptionText
{
	public required string Text { get; init; }

	/// <summary>
	/// Whether AI wrote the text, rather than a person.
	/// </summary>
	public required bool Ai { get; init; }

	/// <summary>
	/// When the text is shown. Without it, it always is.
	/// </summary>
	public Condition? When { get; init; }

	public override string ToString() => Text;
}
