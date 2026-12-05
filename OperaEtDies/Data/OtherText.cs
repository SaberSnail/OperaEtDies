using GoldenAnvil.Utility;

namespace OperaEtDies.Data;

/// <summary>
/// Text the player is shown that can name the other person in what they're doing (the one they're asking or talking
/// with, or the one asking them): "{other}" is their name, and "{other.x}" is what a character placeholder "{x}" would
/// be for them, such as "{other.subject}" (a character template) or "{other.gender.pronoun}" (a property's text). "{other.relation}"
/// is how they're related to the player, such as "wife" or "daughter", or their name if they're not in the player's family.
/// </summary>
public static class OtherText
{
	/// <summary>
	/// The id of the placeholder that names the other person.
	/// </summary>
	public const string OtherId = "other";

	/// <summary>
	/// The field that gives how a person is related to the player, such as "{spouse.relation}" for "wife".
	/// </summary>
	public const string RelationField = "relation";

	/// <summary>
	/// The id of the placeholder that names the village's quarter of a kind in a hint, such as "{quarter.square}".
	/// </summary>
	public const string QuarterId = "quarter";

	/// <summary>
	/// Checks a text that can name the other person: its placeholders are well formed, all name the other person (or with
	/// roles, the other person or one of an event's roles), use a known format, and name a character template or property
	/// (with text that every value has). An event's group roles (the groups) can't be named. Given the kinds of quarter, it
	/// can also name the title of the village's quarter of a kind, as "{quarter.kind}".
	/// </summary>
	internal static IEnumerable<string> Validate(string path, string text, IReadOnlyDictionary<string, CharacterProperty> properties, IReadOnlySet<string> templateIds, IReadOnlySet<string>? roles = null,
		IReadOnlySet<string>? groups = null, IReadOnlySet<string>? quarterKinds = null)
	{
		if (!TextTemplate.TryParse(text, out var template))
		{
			yield return OurResources.TemplateMalformed.FormatCurrentCulture(path);
			yield break;
		}

		foreach (var placeholder in template.Placeholders)
		{
			if (quarterKinds is not null && placeholder.Id == QuarterId)
			{
				if (placeholder.Field is not { } kind || !quarterKinds.Contains(kind))
					yield return OurResources.EventTextQuarterUnknown.FormatCurrentCulture(path, placeholder.Field ?? "");
				else if (placeholder.Format is { } format && !TextTemplate.IsKnownFormat(format))
					yield return OurResources.TemplateFormatUnknown.FormatCurrentCulture(path, format);
			}
			else if (groups?.Contains(placeholder.Id) ?? false)
				yield return OurResources.EventTextGroupRole.FormatCurrentCulture(path, placeholder.Id);
			else if (placeholder.Id != OtherId && !(roles?.Contains(placeholder.Id) ?? false))
				yield return (roles is null ? OurResources.OtherTextPlaceholderUnknown : OurResources.EventTextPlaceholderUnknown).FormatCurrentCulture(path, placeholder.Id);
			else if (placeholder.Format is { } format && !TextTemplate.IsKnownFormat(format))
				yield return OurResources.TemplateFormatUnknown.FormatCurrentCulture(path, format);
			else if (placeholder.Field is { } field && field != RelationField)
			{
				// The field is what a character placeholder would be, such as "gender.pronoun" for "{gender.pronoun}".
				if (!TextTemplate.TryParse($"{{{field}}}", out var inner))
					yield return OurResources.TemplateMalformed.FormatCurrentCulture(path);
				else
				{
					foreach (var error in CharacterData.ValidatePlaceholders(path, inner, null, properties, templateIds, allowsClothing: false))
						yield return error;
				}
			}
		}
	}
}
