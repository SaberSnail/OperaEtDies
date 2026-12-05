using GoldenAnvil.Utility;
using OperaEtDies.Data;
using OperaEtDies.GameState;
using OperaEtDies.Town;
using static OperaEtDies.Test.TestData;

namespace OperaEtDies.Test.Data;

/// <summary>
/// Text the player is shown that names the other person in what they're doing, with their character's text.
/// </summary>
[TestFixture]
public sealed class OtherTextTests
{
	[Test]
	public void OtherTextsAreFilledInFromTheOtherPersonsCharacter()
	{
		var gameData = CreateGameData();
		var random = new Random(0);
		var world = GameWorld.CreateFromTown(gameData, TownGenerator.Generate(gameData, CreatePlayerTraits(gameData), random), random);
		var other = world.Npcs[0];
		var pronoun = other.Traits.GetOption("gender").Text["pronoun"];

		// The name, a template, and a property's text, with a format, and literal braces left alone.
		Assert.That(ActivityText.FillOther("{other} / {other.fullName} / {other.gender.pronoun:first_upper} {{x}}", other),
			Is.EqualTo($"{other.FullName} / {other.FullName} / {char.ToUpperInvariant(pronoun[0])}{pronoun[1..]} {{x}}"));

		// The player is "you", and without anyone to name, it's "someone".
		Assert.That(ActivityText.FillOther("{other}", world.Player), Is.EqualTo(OurResources.LogYouObject));
		// How they're related to the player, or their name if they're not in the player's family.
		var spouse = world.Player.Family.Members.Single(x => x.Role == FamilyRole.Spouse);
		Assert.That(spouse.PlayerRelation, Is.Not.Null);
		Assert.That(ActivityText.FillOther("{other.relation}", spouse), Is.EqualTo(spouse.PlayerRelation));
		var stranger = world.Npcs.First(x => x.Family != world.Player.Family);
		Assert.That(ActivityText.FillOther("{other.relation}", stranger), Is.EqualTo(stranger.FullName));
		Assert.That(EventRun.FillText("{spouse.relation}", null, new Dictionary<string, Person> { ["spouse"] = spouse }), Is.EqualTo(spouse.PlayerRelation));

		Assert.That(ActivityText.FillOther("{other} and {other.gender.pronoun}", null), Is.EqualTo($"{OurResources.ActivityPartnerUnknown} and {OurResources.ActivityPartnerUnknown}"));

		// Given the places, a hint names the town's quarter of a kind.
		var quarter = world.Locations.First(x => x.Template is QuarterTemplate);
		var kind = ((QuarterTemplate) quarter.Template).Kind;
		Assert.That(EventRun.FillText($"At {{quarter.{kind}}}.", null, null, world.Locations), Is.EqualTo($"At {quarter.Title}."));
	}

	[Test]
	public void HintsCanNameAKindOfQuarter()
	{
		var characters = CreateCharacterData();
		var properties = characters.Properties.ToDictionary(x => x.Id, StringComparer.Ordinal);
		var templateIds = characters.Templates.Select(x => x.Id).ToHashSet(StringComparer.Ordinal);
		var roles = new HashSet<string>(StringComparer.Ordinal);
		var kinds = new HashSet<string>(["square"], StringComparer.Ordinal);
		IReadOnlyList<string> Validate(string text, IReadOnlySet<string>? quarterKinds) =>
			OtherText.Validate("text", text, properties, templateIds, roles, quarterKinds: quarterKinds).ToList();

		Assert.That(Validate("Go to {quarter.square:first_upper}.", kinds), Is.Empty);
		Assert.That(Validate("Go to {quarter.well}.", kinds), Is.EqualTo(new[] { OurResources.EventTextQuarterUnknown.FormatCurrentCulture("text", "well") }));
		Assert.That(Validate("Go to {quarter}.", kinds), Is.EqualTo(new[] { OurResources.EventTextQuarterUnknown.FormatCurrentCulture("text", "") }));

		// Only hints can name one.
		Assert.That(Validate("Go to {quarter.square}.", null), Is.EqualTo(new[] { OurResources.EventTextPlaceholderUnknown.FormatCurrentCulture("text", "quarter") }));
	}

	[Test]
	public void OtherTextsAreChecked()
	{
		var characters = CreateCharacterData();
		var properties = characters.Properties.ToDictionary(x => x.Id, StringComparer.Ordinal);
		var templateIds = characters.Templates.Select(x => x.Id).ToHashSet(StringComparer.Ordinal);
		IReadOnlyList<string> Validate(string text) => OtherText.Validate("text", text, properties, templateIds).ToList();

		Assert.That(Validate("Ask whether {other.gender.pronoun} would like {other.fullName} to come. {{Braces}}"), Is.Empty);
		Assert.That(Validate("Ask your {other.relation}"), Is.Empty);
		Assert.That(Validate("Ask {them}"), Is.EqualTo(new[] { OurResources.OtherTextPlaceholderUnknown.FormatCurrentCulture("text", "them") }));
		Assert.That(Validate("Ask {other"), Is.EqualTo(new[] { OurResources.TemplateMalformed.FormatCurrentCulture("text") }));
		Assert.That(Validate("Ask {other:shout}"), Is.EqualTo(new[] { OurResources.TemplateFormatUnknown.FormatCurrentCulture("text", "shout") }));
		Assert.That(Validate("Ask {other.unknown}"), Is.EqualTo(new[] { OurResources.TemplatePropertyUnknown.FormatCurrentCulture("text", "unknown") }));
		Assert.That(Validate("Ask {other.gender.object}"), Is.EqualTo(new[]
		{
			OurResources.TemplateFieldMissing.FormatCurrentCulture("text", "gender", "object", "male"),
			OurResources.TemplateFieldMissing.FormatCurrentCulture("text", "gender", "object", "female"),
		}));
	}
}
