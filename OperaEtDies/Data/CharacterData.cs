using GoldenAnvil.Utility;
using OperaEtDies.Utility.Random;

namespace OperaEtDies.Data;

/// <summary>
/// The properties that describe a character, and the templates used to name and describe characters, from the properties and templates in the data, and what the clothing in the data can hide.
/// </summary>
public sealed class CharacterData : IValidatedData
{
	/// <summary>
	/// The id of the template that creates a character's full name.
	/// </summary>
	public const string FullNameTemplateId = "fullName";

	/// <summary>
	/// The id of the template that creates a description of a character.
	/// </summary>
	public const string DescriptionTemplateId = "description";

	/// <summary>
	/// The placeholder that the description templates fill in with the clothing a character is wearing. Properties and
	/// templates can't use it as their id.
	/// </summary>
	public const string ClothingPlaceholderId = "clothing";

	/// <summary>
	/// The role of the property whose values are the professions.
	/// </summary>
	public const string ProfessionRole = "profession";

	/// <summary>
	/// The most combinations of condition values worked out when checking whether a property can have a value, or how
	/// likely its values are. Past this, a property is assumed to be able to have a value, and its chances aren't checked.
	/// </summary>
	public const int MaxConditionCombinations = 10000;

	/// <summary>
	/// Templates that create text about a character from their properties and from other templates.
	/// </summary>
	public required IReadOnlyList<CharacterTemplate> Templates { get; init; }

	/// <summary>
	/// The properties each character has.
	/// </summary>
	public required IReadOnlyList<CharacterProperty> Properties { get; init; }

	/// <summary>
	/// The properties of locations and of the world, which share the properties section (and its ids) with the
	/// character properties.
	/// </summary>
	public IReadOnlyList<CharacterProperty> OtherProperties { get; init; } = [];

	/// <summary>
	/// Fills in the values of the properties whose values come from the professions, and the defaults of string
	/// properties keyed by them. Without professions, those properties are left without values.
	/// </summary>
	internal CharacterData WithProfessions(IReadOnlyList<Profession>? professions)
	{
		var data = this;
		if (professions is not null && Properties.Any(TakesProfessions))
		{
			var items = professions.Where(x => x is not null && !string.IsNullOrWhiteSpace(x.Id)).ToList();
			var values = items.Select(x => x.ToOption()).ToList();
			var professionPropertyIds = Properties.Where(TakesProfessions).Select(x => x.Id).ToHashSet(StringComparer.Ordinal);
			data = new CharacterData
			{
				Templates = Templates,
				OtherProperties = OtherProperties,
				Properties = Properties.Select(x => x is null ? x! : TakesProfessions(x) ? x.WithValues(values) : x.WithProfessionDefaults(professionPropertyIds, items)).ToList(),
				LowChanceWarning = LowChanceWarning,
			};
		}

		return data;
	}

	/// <summary>
	/// Whether a property should get the professions as its values: a value list property with no values of its own
	/// that takes its values from the professions. Anything else is reported when the data is checked.
	/// </summary>
	private static bool TakesProfessions(CharacterProperty? property) =>
		property is { Type: CharacterPropertyType.ValueList, Values: null, Role: ProfessionRole };

	/// <summary>
	/// A percentage chance. Any value that has this chance or less of being chosen is reported as a warning when the
	/// data is loaded. Optional.
	/// </summary>
	public double? LowChanceWarning { get; init; }

	public IEnumerable<string> Validate()
	{
		var errors = new List<string>();
		errors.AddRange(DataValidation.ValidateIdentifiedItems("properties", Properties.Concat(OtherProperties).ToList(), x => x.Id, x => x.Title));

		// Items that are empty or missing an id are already reported above.
		var properties = Properties.Where(x => x is not null && !string.IsNullOrWhiteSpace(x.Id)).ToList();

		var allProperties = new Dictionary<string, CharacterProperty>(StringComparer.Ordinal);
		foreach (var property in properties)
			allProperties.TryAdd(property.Id, property);
		var ids = ConditionIds.Create(properties, null);

		foreach (var property in properties)
			errors.AddRange(ValidateProperty(property, allProperties, ids).Distinct(StringComparer.Ordinal));
		foreach (var property in OtherProperties.Where(x => x is not null && !string.IsNullOrWhiteSpace(x.Id)))
			errors.AddRange(ValidateOtherProperty(property));

		// Conditions see some values of the world and the other character that aren't properties.
		var reserved = Condition.WorldValueIds.Concat(Condition.WorldNumberIds).Concat(Condition.OtherFlagIds).Concat(Condition.LiveFlagIds).ToHashSet(StringComparer.Ordinal);
		foreach (var property in Properties.Concat(OtherProperties).Where(x => x is not null && reserved.Contains(x.Id)))
			errors.Add(OurResources.PropertyIdReserved.FormatCurrentCulture(property.Id));

		// Only one property can come right after another.
		foreach (var group in properties.Where(x => x.Follows is not null).GroupBy(x => x.Follows!, StringComparer.Ordinal).Where(x => x.Count() > 1))
			errors.Add(OurResources.PropertyFollowedTwice.FormatCurrentCulture(group.Key, string.Join(", ", group.Select(x => $"\"{x.Id}\""))));

		// Properties that depend on each other can't be chosen in any order.
		var cycle = CharacterDependencies.FindCycle(properties);
		if (cycle.Count != 0)
			errors.Add(OurResources.PropertyDependencyCycle.FormatCurrentCulture(string.Join(", ", cycle.Select(x => $"\"{x.Id}\""))));


		errors.AddRange(ValidateValueGroups(properties));
		errors.AddRange(ValidateTemplates(allProperties, ids));

		return errors;
	}

	/// <summary>
	/// Gets every condition in the character data: those of the properties, their values, their values' frequency
	/// overrides, and the template variants.
	/// </summary>
	internal IEnumerable<Condition?> GetConditions() =>
		Properties.Where(x => x is not null).SelectMany(property => new[] { property.When }
				.Concat((property.Values ?? []).Where(x => x is not null).SelectMany(value => new[] { value.When }.Concat((value.FrequencyWhen ?? []).Select(x => x?.When)))))
			.Concat(Templates.Where(x => x?.Variants is not null).SelectMany(x => x.Variants!).Select(x => x?.When));

	/// <summary>
	/// The roles a property can have, what kind of property each must be, and the roles its values must have. The engine
	/// finds the properties and values it depends on by these roles.
	/// </summary>
	internal static IReadOnlyList<PropertyRoleDefinition> PropertyRoles { get; } =
	[
		new("gender", CharacterPropertyType.ValueList, false, ["male", "female"]),
		new("age", CharacterPropertyType.Integer, false, []),
		new(ProfessionRole, CharacterPropertyType.ValueList, false, []),
		new("lastName", CharacterPropertyType.String, false, []),
		new("workRole", CharacterPropertyType.ValueList, true, ["independent", "helper"]),
		new("householdRole", CharacterPropertyType.ValueList, true, ["head", "member"]),
		new("headRelation", CharacterPropertyType.ValueList, true, ["self", "spouse", "father", "mother", "son", "daughter", "sonInLaw", "daughterInLaw"]),
		new("headName", CharacterPropertyType.String, true, []),
		new("atWork", CharacterPropertyType.ValueList, true, ["atWork", "notAtWork"]),
		new("married", CharacterPropertyType.ValueList, true, ["married", "unmarried"]),
	];

	/// <summary>
	/// Gets the property with the given role, or null if there's none.
	/// </summary>
	public CharacterProperty? FindRole(string role) => Properties.FirstOrDefault(x => x?.Role == role);

	/// <summary>
	/// Gets the properties and values the family generator depends on, found by their roles. Any that are missing are empty.
	/// </summary>
	internal FamilyRoles GetFamilyRoles()
	{
		string? Property(string role) => FindRole(role)?.Id;
		string? Value(string propertyRole, string valueRole) => FindRole(propertyRole)?.Values?.FirstOrDefault(x => x?.Role == valueRole)?.Id;

		var properties = new FamilyProperties
		{
			Gender = Property("gender") ?? "",
			Age = Property("age") ?? "",
			Profession = Property(ProfessionRole) ?? "",
			LastName = Property("lastName") ?? "",
			WorkRole = Property("workRole") ?? "",
			HouseholdRole = Property("householdRole") ?? "",
			HeadRelation = Property("headRelation") ?? "",
			HeadName = Property("headName") ?? "",
			AtWork = Property("atWork") ?? "",
			Married = Property("married") ?? "",
		};

		var roles = new FamilyRoles
		{
			Properties = properties,
			Male = Value("gender", "male") ?? "",
			Female = Value("gender", "female") ?? "",
			Homemaker = Value(ProfessionRole, ProfessionList.HomemakerRole) ?? "",
			Infirm = Value(ProfessionRole, ProfessionList.InfirmRole) ?? "",
			Independent = Value("workRole", "independent") ?? "",
			Helper = Value("workRole", "helper") ?? "",
			Head = Value("householdRole", "head") ?? "",
			Member = Value("householdRole", "member") ?? "",
			HeadRelations = new HeadRelations
			{
				Self = Value("headRelation", "self") ?? "",
				Spouse = Value("headRelation", "spouse") ?? "",
				Father = Value("headRelation", "father") ?? "",
				Mother = Value("headRelation", "mother") ?? "",
				Son = Value("headRelation", "son") ?? "",
				Daughter = Value("headRelation", "daughter") ?? "",
				SonInLaw = Value("headRelation", "sonInLaw") ?? "",
				DaughterInLaw = Value("headRelation", "daughterInLaw") ?? "",
			},
			AtWork = Value("atWork", "atWork") ?? "",
			NotAtWork = Value("atWork", "notAtWork") ?? "",
			Married = Value("married", "married") ?? "",
			Unmarried = Value("married", "unmarried") ?? "",
		};

		return roles;
	}

	/// <summary>
	/// Checks the roles of the properties and their values: every role must be used once, by a property of the right
	/// kind, and a property with a role must have a value for each of its value roles.
	/// </summary>
	internal IEnumerable<string> ValidateRoles()
	{
		var properties = Properties.Where(x => x is not null && !string.IsNullOrWhiteSpace(x.Id)).ToList();
		var errors = new List<string>();
		errors.AddRange(DataValidation.ValidateRoles("properties", properties, x => x.Id, x => x.Role, PropertyRoles.Select(x => x.Role).ToList()));
		foreach (var definition in PropertyRoles)
		{
			var property = properties.FirstOrDefault(x => x.Role == definition.Role);
			if (property is null)
			{
				errors.Add(OurResources.RoleMissing.FormatCurrentCulture("properties", definition.Role));
			}
			else if (property.Type != definition.Type)
			{
				errors.Add(OurResources.RoleWrongType.FormatCurrentCulture($"properties[{property.Id}]", definition.Role, $"{JsonNamingPolicyName(definition.Type)} property"));
			}
			else
			{
				if (definition.SetByGame && !property.SetByGame)
					errors.Add(OurResources.FamilyPropertyNotSetByGame.FormatCurrentCulture(property.Id));

				// The professions' roles are checked with the professions.
				if (definition.Role != ProfessionRole)
				{
					var values = (property.Values ?? []).Where(x => x is not null && !string.IsNullOrWhiteSpace(x.Id)).ToList();
					var listName = $"properties[{property.Id}].values";
					errors.AddRange(DataValidation.ValidateRoles(listName, values, x => x.Id, x => x.Role, definition.ValueRoles));
					foreach (var role in definition.ValueRoles.Where(role => !values.Any(x => x.Role == role)))
						errors.Add(OurResources.RoleMissing.FormatCurrentCulture(listName, role));
				}
			}
		}

		// Values can only have roles in the properties whose roles give their values roles.
		foreach (var property in properties.Where(x => x.Role is null || PropertyRoles.All(definition => definition.Role != x.Role)))
		{
			foreach (var value in (property.Values ?? []).Where(x => x?.Role is not null))
				errors.Add(OurResources.RoleNotAllowed.FormatCurrentCulture($"properties[{property.Id}].values[{value.Id}]", value.Role));
		}

		return errors;
	}

	/// <summary>
	/// Checks the groups values are in: each must be filled in, and must not be the id of one of the property's values.
	/// </summary>
	private static IEnumerable<string> ValidateValueGroups(IReadOnlyList<CharacterProperty> properties)
	{
		foreach (var property in properties)
		{
			var values = (property.Values ?? []).Where(x => x is not null).ToList();
			var valueIds = values.Select(x => x.Id).ToHashSet(StringComparer.Ordinal);
			foreach (var value in values)
			{
				var path = $"properties[{property.Id}].values[{value.Id}].groups";
				foreach (var group in value.Groups ?? [])
				{
					if (string.IsNullOrWhiteSpace(group))
						yield return OurResources.DataListItemBlank.FormatCurrentCulture(path);
					else if (valueIds.Contains(group))
						yield return OurResources.ValueGroupIsValue.FormatCurrentCulture(path, group, property.Id);
				}
			}
		}
	}

	/// <summary>
	/// Checks a location or world property, which only has an id, a title, a type, and for a value list, its values (each
	/// with only an id, a title, and text), since the game sets it.
	/// </summary>
	private static IEnumerable<string> ValidateOtherProperty(CharacterProperty property)
	{
		var id = property.Id;
		var settings = new (string Name, bool IsSet)[]
		{
			("role", property.Role is not null), ("when", property.When is not null), ("follows", property.Follows is not null), ("setByGame", property.SetByGame),
			("shape", property.Shape is not null), ("sortByTitle", property.SortByTitle), ("range", property.Range is not null), ("groups", property.Groups is not null),
			("defaults", property.Defaults is not null), ("player", property.Player is not null), ("npc", property.Npc is not null), ("regions", property.Regions.Count != 0),
			("form", property.Form),
		};
		foreach (var (name, _) in settings.Where(x => x.IsSet))
			yield return OurResources.OtherPropertySettingNotAllowed.FormatCurrentCulture(id, name);

		if (property.Type == CharacterPropertyType.ValueList)
		{
			if (property.Values is null)
			{
				yield return OurResources.CharacterSettingMissing.FormatCurrentCulture(id, "values");
			}
			else
			{
				var listName = $"{id}.values";
				foreach (var error in DataValidation.ValidateIdentifiedItems(listName, property.Values, x => x.Id, x => x.Title))
					yield return error;
				foreach (var option in property.Values.Where(x => x is not null && (x.When is not null || x.FrequencyWhen is not null || x.Groups is not null || x.Prominence is not null || x.Role is not null)))
					yield return OurResources.OtherPropertyValueSettingNotAllowed.FormatCurrentCulture(option.Id, listName);
			}
		}
		else if (property.Values is not null)
		{
			yield return OurResources.CharacterSettingNotAllowed.FormatCurrentCulture(id, "values");
		}
	}

	private static string JsonNamingPolicyName(CharacterPropertyType type) => System.Text.Json.JsonNamingPolicy.CamelCase.ConvertName(type.ToString());

	private static IEnumerable<string> ValidateProperty(CharacterProperty property, IReadOnlyDictionary<string, CharacterProperty> allProperties, ConditionIds ids)
	{
		var id = property.Id;
		var type = property.Type;

		if (property.When is not null)
		{
			foreach (var error in property.When.Validate($"{id}.when", ConditionScope.Character, ids))
				yield return error;
		}

		// The game sets flags, so characters start without them.
		if (type == CharacterPropertyType.Flag && !property.SetByGame)
			yield return OurResources.FlagPropertyNotSetByGame.FormatCurrentCulture(id);

		if (property.Follows is { } follows)
		{
			if (follows == id)
				yield return OurResources.PropertyFollowsItself.FormatCurrentCulture(id);
			else if (!allProperties.ContainsKey(follows))
				yield return OurResources.PropertyFollowsUnknown.FormatCurrentCulture(id, follows);
		}

		if (property.Role == ProfessionRole && property.Values is not null && !property.HasSourceValues)
			yield return OurResources.ProfessionPropertyValuesNotAllowed.FormatCurrentCulture(id);

		// Which types allow each setting is marked on the setting.
		var typedSettings = new[]
		{
			(nameof(CharacterProperty.Shape), property.Shape is not null), (nameof(CharacterProperty.Values), property.Values is not null), (nameof(CharacterProperty.SortByTitle), property.SortByTitle),
			(nameof(CharacterProperty.Range), property.Range is not null), (nameof(CharacterProperty.Groups), property.Groups is not null), (nameof(CharacterProperty.Defaults), property.Defaults is not null),
		};
		foreach (var (setting, isSet) in typedSettings)
		{
			if (isSet && !DataRules.IsAllowed(property, setting))
				yield return OurResources.CharacterSettingNotAllowed.FormatCurrentCulture(id, DataRules.GetDataName(typeof(CharacterProperty), setting));
		}

		if (type == CharacterPropertyType.ValueList)
		{
			if (property.Values is null)
			{
				if (property.Role != ProfessionRole)
					yield return OurResources.CharacterSettingMissing.FormatCurrentCulture(id, "values");
			}
			else
			{
				foreach (var error in ValidateOptions(id, property.Values, property.Regions is { Count: > 0 }, ids))
					yield return error;
			}

			if (property.Shape is { } shape)
			{
				foreach (var error in shape.Validate($"{id}.shape"))
					yield return error;
				foreach (var option in (property.Values ?? []).Where(x => x is not null && (x.Frequency != Frequency.Common || x.FrequencyWhen is not null)))
					yield return OurResources.ShapeFrequencyNotAllowed.FormatCurrentCulture(option.Id, id);
			}
		}

		if (type == CharacterPropertyType.Integer)
		{
			if (property.Range is null && (property.Player?.Range is null || property.Npc?.Range is null))
				yield return OurResources.CharacterSettingMissing.FormatCurrentCulture(id, "range");
			if (property.Range is not null)
			{
				foreach (var error in ValidateRange($"{id}.range", property.Range))
					yield return error;
			}

			if (property.Groups is not null)
			{
				foreach (var error in ValidateGroups(id, property.Groups))
					yield return error;
			}
		}

		if (type == CharacterPropertyType.String)
		{
			if (property.Defaults is not null)
			{
				foreach (var error in ValidateDefaults($"{id}.defaults", property.Defaults, allProperties))
					yield return error;
			}
		}

		foreach (var role in s_kinds)
		{
			if (property.GetKindSettings(role) is { } settings)
			{
				foreach (var error in ValidateKindSettings(property, role, settings, allProperties))
					yield return error;
			}
		}

		if (type == CharacterPropertyType.String)
		{
			foreach (var error in ValidateDefaultsCoverKeys(property, allProperties))
				yield return error;
		}
	}

	private static IEnumerable<string> ValidateOptions(string propertyId, IReadOnlyList<CharacterPropertyOption?> options, bool hasRegions, ConditionIds ids)
	{
		var listName = $"{propertyId}.values";
		foreach (var error in DataValidation.ValidateIdentifiedItems(listName, options, x => x.Id, x => x.Title))
			yield return error;

		foreach (var option in options.Where(x => x is not null && !string.IsNullOrWhiteSpace(x.Id)))
		{
			foreach (var (name, text) in option!.Text)
			{
				if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(text))
					yield return OurResources.CharacterOptionTextBlank.FormatCurrentCulture(option.Id, propertyId, name);
			}

			if (option.When is not null)
			{
				foreach (var error in option.When.Validate($"{listName}.{option.Id}.when", ConditionScope.Character, ids))
					yield return error;
			}

			if (option.Prominence is { } prominence && !CharacterObscuring.IsValidStrength(prominence))
				yield return OurResources.ProminenceInvalid.FormatCurrentCulture(option.Id, listName, prominence, CharacterObscuring.MinStrength, CharacterObscuring.MaxStrength);

			if (option.Prominence is not null && !hasRegions)
				yield return OurResources.ProminenceWithoutRegions.FormatCurrentCulture(option.Id, listName, propertyId);

			if (option.FrequencyWhen is { } frequencyWhen)
			{
				var overridesName = $"{listName}.{option.Id}.frequencyWhen";
				if (frequencyWhen.Count == 0)
					yield return OurResources.DataListEmpty.FormatCurrentCulture(overridesName);

				for (var index = 0; index < frequencyWhen.Count; index++)
				{
					// JSON deserialization doesn't stop null list items, even when the type is non-nullable.
					if (frequencyWhen[index] is null)
					{
						yield return OurResources.DataListItemEmpty.FormatCurrentCulture(overridesName);
					}
					else
					{
						foreach (var error in frequencyWhen[index].When.Validate($"{overridesName}[{index}].when", ConditionScope.Character, ids))
							yield return error;
					}
				}
			}
		}
	}

	/// <summary>
	/// Checks that an integer property's groups have unique ids, valid limits, and don't overlap each other.
	/// </summary>
	private static IEnumerable<string> ValidateGroups(string propertyId, IReadOnlyList<IntegerGroup?> groups)
	{
		var listName = $"{propertyId}.groups";
		if (groups.Count == 0)
			yield return OurResources.DataListEmpty.FormatCurrentCulture(listName);

		var ids = new HashSet<string>(StringComparer.Ordinal);
		var validGroups = new List<IntegerGroup>();
		foreach (var group in groups)
		{
			// JSON deserialization doesn't stop null list items, even when the type is non-nullable.
			if (group is null)
			{
				yield return OurResources.DataListItemEmpty.FormatCurrentCulture(listName);
			}
			else if (string.IsNullOrWhiteSpace(group.Id))
			{
				yield return OurResources.DataListItemIdMissing.FormatCurrentCulture(listName);
			}
			else
			{
				if (!ids.Add(group.Id))
					yield return OurResources.DataListItemIdDuplicate.FormatCurrentCulture(group.Id, listName);

				if (group is { Minimum: { } minimum, Maximum: { } maximum } && maximum < minimum)
				{
					yield return OurResources.IntegerRangeInvalid.FormatCurrentCulture($"{listName}.{group.Id}", maximum, minimum);
				}
				else
				{
					foreach (var other in validGroups.Where(x => x.Overlaps(group.Minimum ?? int.MinValue, group.Maximum ?? int.MaxValue)))
						yield return OurResources.IntegerGroupsOverlap.FormatCurrentCulture(other.Id, group.Id, propertyId);
					validGroups.Add(group);
				}
			}
		}
	}

	internal static IEnumerable<string> ValidateRange(string path, IntegerRange range)
	{
		if (range.Maximum < range.Minimum)
			yield return OurResources.IntegerRangeInvalid.FormatCurrentCulture(path, range.Maximum, range.Minimum);
		foreach (var error in range.Shape?.Validate($"{path}.shape") ?? [])
			yield return error;
	}

	/// <summary>
	/// Checks whether a property can have a value for the role in any combination of the values its conditions can
	/// see. A property that can't, such as one that needs a gender the role can't have, never applies.
	/// </summary>
	internal static bool CanHaveValue(IReadOnlyList<CharacterProperty> properties, CharacterProperty property, CharacterKind role)
	{
		// If there are too many combinations to check, assume the property can have a value.
		var combinations = GetConditionCombinations(GetAvailabilityClosure(properties, property.GetAvailabilityPropertyIds()), role);
		return combinations is null || combinations.Any(x => property.HasValue(role, new ConditionSubject(id => x.GetValueOrDefault(id))));
	}

	/// <summary>
	/// Gets the properties with the given ids, plus the properties their conditions use, and so on. They're in
	/// dependency order, so each property comes after the properties its conditions use.
	/// </summary>
	internal static IReadOnlyList<CharacterProperty> GetConditionClosure(IReadOnlyList<CharacterProperty> properties, IEnumerable<string> ids) =>
		GetClosure(properties, ids, x => x.GetConditionPropertyIds());

	/// <summary>
	/// Gets the properties with the given ids, plus the properties that decide which values they can have, and so on,
	/// leaving out the properties that only change frequencies. That's every property that can change whether a
	/// property has a value or which values it can have. They're in dependency order.
	/// </summary>
	internal static IReadOnlyList<CharacterProperty> GetAvailabilityClosure(IReadOnlyList<CharacterProperty> properties, IEnumerable<string> ids) =>
		GetClosure(properties, ids, x => x.GetAvailabilityPropertyIds());

	private static IReadOnlyList<CharacterProperty> GetClosure(IReadOnlyList<CharacterProperty> properties, IEnumerable<string> ids, Func<CharacterProperty, IEnumerable<string>> getIds)
	{
		var propertiesById = properties.ToDictionary(x => x.Id, StringComparer.Ordinal);
		var closureIds = new HashSet<string>(StringComparer.Ordinal);
		var pending = new Stack<string>(ids);
		while (pending.TryPop(out var id))
		{
			if (closureIds.Add(id) && propertiesById.TryGetValue(id, out var property))
			{
				foreach (var nextId in getIds(property))
					pending.Push(nextId);
			}
		}

		return CharacterDependencies.GetOrder(properties.Where(x => closureIds.Contains(x.Id)).ToList());
	}

	/// <summary>
	/// Describes the values of the properties in a combination of condition values, for messages.
	/// </summary>
	internal static string DescribeCombination(IReadOnlyList<CharacterProperty> properties, IReadOnlyDictionary<string, string> combination) =>
		DescribeCombination(properties, combination, []);

	private static IEnumerable<string> ValidateKindSettings(CharacterProperty property, CharacterKind role, CharacterKindSettings settings, IReadOnlyDictionary<string, CharacterProperty> allProperties)
	{
		var id = property.Id;
		var path = $"{id}.{GetKindName(role)}";

		if (settings.Values is not null)
		{
			if (!DataRules.IsAllowed(settings, nameof(CharacterKindSettings.Values), property))
			{
				yield return OurResources.CharacterSettingNotAllowed.FormatCurrentCulture(id, $"{GetKindName(role)}.values");
			}
			else
			{
				// An empty list means characters of this role never have the property.
				var listName = $"{path}.values";
				foreach (var error in settings.Values.Count == 0 ? Enumerable.Empty<string>() : ValidateIds(listName, settings.Values, GetValueIds(property), x => OurResources.RoleValueUnknown.FormatCurrentCulture(listName, x)))
					yield return error;
			}
		}

		if (settings.Range is not null)
		{
			if (!DataRules.IsAllowed(settings, nameof(CharacterKindSettings.Range), property))
			{
				yield return OurResources.CharacterSettingNotAllowed.FormatCurrentCulture(id, $"{GetKindName(role)}.range");
			}
			else
			{
				foreach (var error in ValidateRange($"{path}.range", settings.Range))
					yield return error;
			}
		}

		if (settings.Defaults is not null)
		{
			if (!DataRules.IsAllowed(settings, nameof(CharacterKindSettings.Defaults), property))
			{
				yield return OurResources.CharacterSettingNotAllowed.FormatCurrentCulture(id, $"{GetKindName(role)}.defaults");
			}
			else
			{
				foreach (var error in ValidateDefaults($"{path}.defaults", settings.Defaults, allProperties))
					yield return error;
			}
		}
	}

	/// <summary>
	/// Checks that a list of ids isn't empty, and that its ids are filled in and unique. If the known ids are given,
	/// also checks that each id is one of them.
	/// </summary>
	private static IEnumerable<string> ValidateIds(string listName, IReadOnlyList<string?> ids, IReadOnlySet<string>? knownIds, Func<string, string> formatUnknown)
	{
		if (ids.Count == 0)
		{
			yield return OurResources.DataListEmpty.FormatCurrentCulture(listName);
		}
		else
		{
			var seenIds = new HashSet<string>(StringComparer.Ordinal);
			foreach (var id in ids)
			{
				if (string.IsNullOrWhiteSpace(id))
					yield return OurResources.DataListItemIdMissing.FormatCurrentCulture(listName);
				else if (!seenIds.Add(id))
					yield return OurResources.DataListItemIdDuplicate.FormatCurrentCulture(id, listName);
				else if (knownIds is not null && !knownIds.Contains(id))
					yield return formatUnknown(id);
			}
		}
	}

	private static HashSet<string> GetValueIds(CharacterProperty property) =>
		(property.Values ?? []).Where(x => x is not null).Select(x => x.Id).ToHashSet(StringComparer.Ordinal);

	private static IEnumerable<string> ValidateDefaults(string path, StringDefaults defaults, IReadOnlyDictionary<string, CharacterProperty> allProperties)
	{
		var isKeyed = defaults.KeyedBy is not null;
		if (isKeyed ? defaults.ValuesByKey is null || defaults.Values is not null : defaults.Values is null || defaults.ValuesByKey is not null || defaults.OtherValues is not null)
		{
			yield return OurResources.StringDefaultsFormInvalid.FormatCurrentCulture(path);
		}
		else if (defaults.Values is not null)
		{
			foreach (var error in DataValidation.ValidateWeightedStrings($"{path}.values", defaults.Values))
				yield return error;
		}
		else if (defaults.KeyedBy is { } keyedBy && defaults.ValuesByKey is { } valuesByKey)
		{
			var keyProperty = GetValueListProperty(keyedBy, allProperties);
			if (keyProperty is null)
				yield return OurResources.StringDefaultsKeyedByInvalid.FormatCurrentCulture(path, keyedBy);

			var keyIds = (keyProperty?.Values ?? []).Where(x => x is not null).Select(x => x.Id).ToHashSet(StringComparer.Ordinal);
			foreach (var (key, values) in valuesByKey)
			{
				if (keyProperty is not null && !keyIds.Contains(key))
					yield return OurResources.StringDefaultsKeyUnknown.FormatCurrentCulture(path, key, keyedBy);
				foreach (var error in DataValidation.ValidateWeightedStrings($"{path}.valuesByKey.{key}", values))
					yield return error;
			}

			if (defaults.OtherValues is not null)
			{
				foreach (var error in DataValidation.ValidateWeightedStrings($"{path}.otherValues", defaults.OtherValues))
					yield return error;
			}
		}
	}

	/// <summary>
	/// Checks that keyed defaults have values for every value the key property can have, for each role, unless they have
	/// other values to fall back on.
	/// </summary>
	private static IEnumerable<string> ValidateDefaultsCoverKeys(CharacterProperty property, IReadOnlyDictionary<string, CharacterProperty> allProperties)
	{
		foreach (var role in s_kinds)
		{
			var defaults = property.GetDefaults(role);
			if (defaults?.KeyedBy is { } keyedBy && defaults.ValuesByKey is { } valuesByKey && defaults.OtherValues is null && GetValueListProperty(keyedBy, allProperties) is { } keyProperty)
			{
				var path = property.GetKindSettings(role)?.Defaults is not null ? $"{property.Id}.{GetKindName(role)}.defaults" : $"{property.Id}.defaults";
				foreach (var option in keyProperty.GetOptions(role).Where(x => x is not null && !valuesByKey.ContainsKey(x.Id)))
					yield return OurResources.StringDefaultsKeyMissing.FormatCurrentCulture(path, option.Id, keyedBy);
			}
		}
	}

	private static CharacterProperty? GetValueListProperty(string id, IReadOnlyDictionary<string, CharacterProperty> properties) =>
		properties.GetValueOrDefault(id) is { Type: CharacterPropertyType.ValueList } property ? property : null;

	private IEnumerable<string> ValidateTemplates(IReadOnlyDictionary<string, CharacterProperty> properties, ConditionIds ids)
	{
		var templateIds = new HashSet<string>(StringComparer.Ordinal);
		foreach (var template in Templates)
		{
			// JSON deserialization doesn't stop null list items, even when the type is non-nullable.
			if (template is null)
			{
				yield return OurResources.DataListItemEmpty.FormatCurrentCulture("templates");
			}
			else if (string.IsNullOrWhiteSpace(template.Id))
			{
				yield return OurResources.DataListItemIdMissing.FormatCurrentCulture("templates");
			}
			else
			{
				if (!templateIds.Add(template.Id))
					yield return OurResources.DataListItemIdDuplicate.FormatCurrentCulture(template.Id, "templates");
				if (properties.ContainsKey(template.Id))
					yield return OurResources.TemplateIdIsProperty.FormatCurrentCulture(template.Id);
			}
		}

		foreach (var requiredId in s_requiredTemplateIds.Where(x => !templateIds.Contains(x)))
			yield return OurResources.TemplateRequired.FormatCurrentCulture(requiredId);

		if (properties.ContainsKey(ClothingPlaceholderId) || templateIds.Contains(ClothingPlaceholderId))
			yield return OurResources.CharacterIdReserved.FormatCurrentCulture(ClothingPlaceholderId);

		// The ids each template uses in its placeholders, across all of its variants.
		var references = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
		foreach (var template in Templates.Where(x => x is not null && !string.IsNullOrWhiteSpace(x.Id)))
		{
			var templateReferences = new HashSet<string>(StringComparer.Ordinal);
			foreach (var error in ValidateTemplate(template, properties, ids, templateIds, templateReferences))
				yield return error;
			references.TryAdd(template.Id, templateReferences);
		}

		foreach (var id in references.Keys.Where(x => RefersToItself(x, references)))
			yield return OurResources.TemplateCycle.FormatCurrentCulture(id);
	}

	/// <summary>
	/// Checks a template's form and each of its variants, adding the ids its placeholders use to the given set.
	/// </summary>
	private static IEnumerable<string> ValidateTemplate(CharacterTemplate template, IReadOnlyDictionary<string, CharacterProperty> properties, ConditionIds ids, IReadOnlySet<string> templateIds, ISet<string> references)
	{
		var id = template.Id;
		if ((template.Template is null) == (template.Variants is null))
		{
			yield return OurResources.TemplateFormInvalid.FormatCurrentCulture(id);
		}
		else if (template.Variants is { Count: 0 })
		{
			yield return OurResources.DataListEmpty.FormatCurrentCulture($"{id}.variants");
		}
		else
		{
			var variants = template.GetVariants();
			for (var index = 0; index < variants.Count; index++)
			{
				var variant = variants[index];
				var name = GetVariantName(template, index);

				// JSON deserialization doesn't stop null list items, even when the type is non-nullable.
				if (variant is null)
				{
					yield return OurResources.DataListItemEmpty.FormatCurrentCulture($"{id}.variants");
				}
				else
				{
					if (variant.When is not null)
					{
						foreach (var error in variant.When.Validate($"{name}.when", ConditionScope.Character | ConditionScope.Hidden, ids))
							yield return error;
					}

					// Variants can be empty, so a template can leave out text.
					if (template.Variants is null ? string.IsNullOrWhiteSpace(variant.Template) : variant.Template is null)
					{
						yield return OurResources.TemplateBlank.FormatCurrentCulture(name);
					}
					else if (!TextTemplate.TryParse(variant.Template, out var parsed))
					{
						yield return OurResources.TemplateMalformed.FormatCurrentCulture(name);
					}
					else
					{
						references.UnionWith(parsed.Placeholders.Select(x => x.Id));
						foreach (var error in ValidatePlaceholders(name, parsed, variant.When, properties, templateIds, allowsClothing: true).Distinct(StringComparer.Ordinal))
							yield return error;
					}
				}
			}
		}
	}

	/// <summary>
	/// Gets the name of a template variant for error messages: the template's id, plus the variant's position if it has variants.
	/// </summary>
	private static string GetVariantName(CharacterTemplate template, int index) =>
		template.Variants is null ? template.Id : $"{template.Id}.variants[{index}]";

	/// <summary>
	/// Checks whether a template uses itself, directly or through other templates.
	/// </summary>
	private static bool RefersToItself(string id, IReadOnlyDictionary<string, HashSet<string>> references)
	{
		IEnumerable<string> GetReferences(string templateId) => references[templateId].Where(references.ContainsKey);

		var visited = new HashSet<string>(StringComparer.Ordinal);
		var pending = new Stack<string>(GetReferences(id));
		var found = false;
		while (!found && pending.TryPop(out var next))
		{
			if (next == id)
			{
				found = true;
			}
			else if (visited.Add(next))
			{
				foreach (var reference in GetReferences(next))
					pending.Push(reference);
			}
		}

		return found;
	}

	/// <summary>
	/// Checks the placeholders of a template. A placeholder with a field needs that text on every value the template's
	/// condition allows for its property. The clothing placeholder is only allowed in character templates.
	/// </summary>
	internal static IEnumerable<string> ValidatePlaceholders(string templateName, TextTemplate template, Condition? when, IReadOnlyDictionary<string, CharacterProperty> properties, IReadOnlySet<string> templateIds, bool allowsClothing)
	{
		foreach (var placeholder in template.Placeholders)
		{
			if (placeholder.Format is { } format && !TextTemplate.IsKnownFormat(format))
				yield return OurResources.TemplateFormatUnknown.FormatCurrentCulture(templateName, format);

			var property = properties.GetValueOrDefault(placeholder.Id);
			if (allowsClothing && placeholder.Id == ClothingPlaceholderId)
			{
				if (placeholder.Field is { } clothingField)
					yield return OurResources.TemplateFieldNotAllowed.FormatCurrentCulture(templateName, placeholder.Id, clothingField);
			}
			else if (property is null)
			{
				if (!templateIds.Contains(placeholder.Id))
					yield return OurResources.TemplatePropertyUnknown.FormatCurrentCulture(templateName, placeholder.Id);
				else if (placeholder.Field is { } templateField)
					yield return OurResources.TemplateFieldNotAllowed.FormatCurrentCulture(templateName, placeholder.Id, templateField);
			}
			else if (placeholder.Field is { } field)
			{
				if (property.Type != CharacterPropertyType.ValueList)
				{
					yield return OurResources.TemplateFieldNotAllowed.FormatCurrentCulture(templateName, placeholder.Id, field);
				}
				else
				{
					var allowedIds = when?.Self?.Values?.GetValueOrDefault(property.Id);
					var notAllowedIds = when?.Self?.NotValues?.GetValueOrDefault(property.Id) ?? [];
					foreach (var option in (property.Values ?? []).Where(x => x is not null && (allowedIds?.Contains(x.Id) ?? true) && !notAllowedIds.Contains(x.Id) && !x.Text.ContainsKey(field)))
						yield return OurResources.TemplateFieldMissing.FormatCurrentCulture(templateName, placeholder.Id, field, option.Id);
				}
			}
		}
	}

	/// <summary>
	/// Gets every combination of values the given value list properties can have for the role, as maps from property
	/// id to value id, added to the given starting values. A property with no value is left out of the map. The
	/// properties must be in dependency order, and the properties they depend on must be among them or in the starting
	/// values. Returns null if there are too many combinations.
	/// </summary>
	internal static IReadOnlyList<IReadOnlyDictionary<string, string>>? GetConditionCombinations(IReadOnlyList<CharacterProperty> properties, CharacterKind role, IReadOnlyDictionary<string, string>? start = null)
	{
		var combinations = new List<Dictionary<string, string>> { start is null ? new(StringComparer.Ordinal) : new(start, StringComparer.Ordinal) };
		for (var index = 0; index < properties.Count && combinations.Count <= MaxConditionCombinations; index++)
		{
			var property = properties[index];
			var next = new List<Dictionary<string, string>>();
			foreach (var combination in combinations)
			{
				var subject = new ConditionSubject(id => combination.GetValueOrDefault(id));
				var valueIds = property.HasValue(role, subject) ? GetPossibleConditionValueIds(property, role, subject) : [null];
				next.AddRange(valueIds.Select(x => x is null ? combination : new Dictionary<string, string>(combination, StringComparer.Ordinal) { [property.Id] = x }));
			}

			combinations = next;
		}

		return combinations.Count <= MaxConditionCombinations ? combinations : null;
	}

	/// <summary>
	/// Gets the ids conditions can see for a property that has a value: the ids of the values whose conditions are met
	/// for a value list property, or the ids of the groups an integer property's range overlaps for the role. A null id
	/// stands for numbers in no group.
	/// </summary>
	private static IReadOnlyList<string?> GetPossibleConditionValueIds(CharacterProperty property, CharacterKind role, IConditionSubject character)
	{
		IReadOnlyList<string?> valueIds = [null];
		if (property.Type == CharacterPropertyType.ValueList)
		{
			valueIds = property.GetOptions(role, character).Select(x => (string?) x.Id).ToList();
		}
		else if (property.Type == CharacterPropertyType.Integer && property.Groups is { } groups)
		{
			var range = property.GetRange(role);
			var groupIds = groups.Where(x => x.Overlaps(range.Minimum, range.Maximum)).Select(x => (string?) x.Id);
			var isCovered = Enumerable.Range(range.Minimum, range.Maximum - range.Minimum + 1).All(x => groups.Any(g => g.Contains(x)));
			valueIds = (isCovered ? groupIds : groupIds.Append(null)).ToList();
		}

		return valueIds;
	}

	private static string DescribeCombination(IReadOnlyList<CharacterProperty> properties, IReadOnlyDictionary<string, string> combination, IEnumerable<string> hiddenIds) =>
		string.Join(", ", properties
			.Select(x => combination.TryGetValue(x.Id, out var valueId)
				? OurResources.ConditionCombinationValue.FormatCurrentCulture(x.Id, valueId)
				: OurResources.ConditionCombinationNoValue.FormatCurrentCulture(x.Id))
			.Concat(hiddenIds.Order(StringComparer.Ordinal).Select(x => OurResources.ConditionCombinationHidden.FormatCurrentCulture(x))));

	internal static string GetKindName(CharacterKind kind) => kind switch
	{
		CharacterKind.Player => "player",
		CharacterKind.Npc => "npc",
		_ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
	};

	internal static IReadOnlyList<CharacterKind> Kinds => s_kinds;

	private static readonly CharacterKind[] s_kinds = [CharacterKind.Player, CharacterKind.Npc];
	private static readonly string[] s_requiredTemplateIds = [FullNameTemplateId, DescriptionTemplateId];
}

/// <summary>
/// A role a character property can have: the kind of property it must be, whether the game must set it, and the roles its
/// values must have.
/// </summary>
internal sealed record PropertyRoleDefinition(string Role, CharacterPropertyType Type, bool SetByGame, IReadOnlyList<string> ValueRoles);
