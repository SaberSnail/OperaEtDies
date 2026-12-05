using GoldenAnvil.Utility;

namespace OperaEtDies.Data;

/// <summary>
/// Checks that the parts of the data agree with each other, once each part has been checked on its own.
/// </summary>
internal static class GameDataValidation
{
	/// <summary>
	/// Checks the households from the data against the rest of the data. Every hidden house must be one of their homes.
	/// </summary>
	private static IEnumerable<string> ValidateHouseholds(IReadOnlyList<HouseholdTemplate> households, LocationList locations, IReadOnlyDictionary<string, CharacterProperty> properties, FamilyRoles roles)
	{
		foreach (var error in DataValidation.ValidateIdentifiedItems(HouseholdTemplate.SectionName, households, x => x.Id, null, allowEmpty: true))
			yield return error;
		foreach (var household in households.Where(x => x is not null && !string.IsNullOrWhiteSpace(x.Id)))
		{
			foreach (var error in household.Validate($"{HouseholdTemplate.SectionName}[{household.Id}]", locations, properties, roles))
				yield return error;
		}

		var homes = households.Where(x => x is not null).Select(x => x.Home).ToHashSet(StringComparer.Ordinal);
		foreach (var house in locations.Houses.Where(x => x is { Hidden: true } && !homes.Contains(x.Id)))
			yield return OurResources.HouseholdHouseHiddenUnused.FormatCurrentCulture(house.Id);
	}

	public static IReadOnlyList<string> Validate(CharacterData characters, LocationList locations, ProfessionList professions, FamilySettings families, RelationshipSettings relationships, CalendarSettings calendar, ScheduleSettings schedules, PortraitData? portraits = null, ClothingData? clothing = null, IReadOnlyList<HouseholdTemplate>? households = null)
	{
		var properties = new Dictionary<string, CharacterProperty>(StringComparer.Ordinal);
		foreach (var property in characters.Properties.Where(x => x is not null && !string.IsNullOrWhiteSpace(x.Id)))
			properties.TryAdd(property.Id, property);

		var ids = ConditionIds.Create(characters.Properties.Concat(characters.OtherProperties), calendar, schedules.Needs, schedules.Cast);


		var errors = new List<string>();
		errors.AddRange(ValidateFamilies(families, characters, properties));
		errors.AddRange(relationships.PlayerRelations.OfType<PlayerRelation>().SelectMany((x, index) => x.When.Validate($"{RelationshipSettings.SectionName}.playerRelations[{index}].when", ConditionScope.Character, ids)));

		var professionProperty = characters.FindRole(CharacterData.ProfessionRole);
		errors.AddRange(ValidateProfessions(professions, professionProperty, properties, ids, locations));
		errors.AddRange(ValidateBusinesses(locations, professions));
		errors.AddRange(ValidateHouseholds(households ?? [], locations, properties, characters.GetFamilyRoles()));
		errors.AddRange(DataValidation.ValidateIdentifiedItems(CastPart.SectionName, schedules.Cast, x => x.Id, null, allowEmpty: true));
		errors.AddRange(schedules.Cast.Where(x => x is not null && !string.IsNullOrWhiteSpace(x.Id)).SelectMany(x => x.Validate($"{CastPart.SectionName}[{x.Id}]", households ?? [], ids)));


		// Who can come into a place is about people in the world: the one coming in, where they're coming in from, and the world.
		var entryTemplates = locations.Quarters.Where(x => x is not null).Select(x => ($"quarters[{x.Id}]", (LocationTemplate) x))
			.Concat(locations.Houses.Where(x => x is not null).Select(x => ($"houses[{x.Id}]", (LocationTemplate) x)))
			.Concat(locations.Businesses.Where(x => x is not null).Select(x => ($"businesses[{x.Id}]", (LocationTemplate) x)));
		foreach (var (path, template) in entryTemplates.Where(x => x.Item2.Enter is not null))
		{
			if (template is QuarterTemplate)
				errors.Add(OurResources.LocationEnterOnQuarter.FormatCurrentCulture($"{path}.enter"));
			if (template.Enter!.When is null)
				errors.Add(OurResources.DataValueMissing.FormatCurrentCulture($"{path}.enter.when"));
			else
				errors.AddRange(template.Enter.When.Validate($"{path}.enter.when", ConditionScope.Self | ConditionScope.Location | ConditionScope.World | ConditionScope.Live, ids));
			if (string.IsNullOrWhiteSpace(template.Enter.Refused?.Text))
				errors.Add(OurResources.DataValueMissing.FormatCurrentCulture($"{path}.enter.refused"));
		}

		// Descriptions can change with the story, the season, or the weather.
		var templates = locations.Quarters.Where(x => x is not null).Select(x => ($"quarters[{x.Id}]", (LocationTemplate) x))
			.Concat(locations.Houses.Where(x => x is not null).Select(x => ($"houses[{x.Id}]", (LocationTemplate) x)))
			.Concat(locations.Businesses.Where(x => x is not null).Select(x => ($"businesses[{x.Id}]", (LocationTemplate) x)));
		foreach (var (path, template) in templates)
			errors.AddRange(template.GetDescriptionConditions(path).SelectMany(x => x.Condition.Validate(x.Path, ConditionScope.Description, ids)));

		// House titles are filled in from the head's character properties.
		if (TextTemplate.TryParse(locations.Village.HouseTitle ?? "", out var houseTitle))
			errors.AddRange(CharacterData.ValidatePlaceholders("village.houseTitle", houseTitle, null, properties, new HashSet<string>(StringComparer.Ordinal), allowsClothing: false));

		// Schedules use the character properties, the kinds of quarter, and the days of the week.
		errors.AddRange(ValidateSchedules(schedules, ids, locations, calendar, professions, households ?? []));

		// What the player is shown can name the other person, with their character properties and templates.
		var templateIds = characters.Templates.Where(x => !string.IsNullOrWhiteSpace(x?.Id)).Select(x => x.Id).ToHashSet(StringComparer.Ordinal);
		var quarterKinds = locations.QuarterKinds.Where(x => !string.IsNullOrWhiteSpace(x?.Id)).Select(x => x.Id).ToHashSet(StringComparer.Ordinal);
		errors.AddRange(schedules.GetOtherTexts().SelectMany(x => OtherText.Validate(x.Path, x.Text, properties, templateIds)));
		errors.AddRange(schedules.GetEventTexts().SelectMany(x => OtherText.Validate(x.Path, x.Text, properties, templateIds, x.Roles, x.Groups, x.IsHint ? quarterKinds : null)));

		// Events set the values of the character, location, and world properties.
		var allProperties = new Dictionary<string, CharacterProperty>(StringComparer.Ordinal);
		foreach (var property in characters.Properties.Concat(characters.OtherProperties).Where(x => x is not null && !string.IsNullOrWhiteSpace(x.Id)))
			allProperties.TryAdd(property.Id, property);
		errors.AddRange(schedules.GetPropertyChanges().SelectMany(x => x.Changes.ValidateProperties(x.Path, x.Owner, allProperties)));
		errors.AddRange(schedules.GetPropertyChanges().SelectMany(x => x.Changes.ValidateNeeds(x.Path, x.Owner, ids.Needs!)));

		// Portrait conditions use the character properties, like other conditions outside of templates.
		if (portraits is not null)
		{
			errors.AddRange(ValidatePortraits(portraits, ids, quarterKinds, professionProperty, clothing ?? ClothingData.None));
		}

		// Outfits and modesty rules are given to characters by their properties.
		if (clothing is not null)
			errors.AddRange(clothing.GetConditions().SelectMany(x => x.Condition.Validate(x.Path, ConditionScope.Character, ids)));

		// Properties show on regions of the body. Without clothing, there are no regions, and clothing never hides anything.
		var slotIds = (clothing ?? ClothingData.None).Slots.Where(x => !string.IsNullOrWhiteSpace(x?.Id)).Select(x => x.Id).ToHashSet(StringComparer.Ordinal);
		foreach (var property in properties.Values.Where(x => x.Regions is { Count: > 0 } && slotIds.Count != 0))
			errors.AddRange(ValidateRegions($"properties[{property.Id}].regions", property.Regions, slotIds));

		// Boldness comes from an integer property.
		if ((clothing ?? ClothingData.None).Modesty?.Boldness is { Property: { } boldness } && !string.IsNullOrWhiteSpace(boldness))
		{
			var path = $"{ModestySettings.SectionName}.boldness.property";
			if (!properties.TryGetValue(boldness, out var property))
				errors.Add(OurResources.DataIdUnknown.FormatCurrentCulture(path, boldness, "properties"));
			else if (property.Type != CharacterPropertyType.Integer)
				errors.Add(OurResources.PropertyNotInteger.FormatCurrentCulture(path, boldness));
		}

		return errors;
	}

	/// <summary>
	/// Checks a list of regions of the body: unique clothing slot ids.
	/// </summary>
	private static IEnumerable<string> ValidateRegions(string path, IReadOnlyList<string> regions, IReadOnlySet<string> slotIds) =>
		DataValidation.ValidateStrings(path, regions)
			.Concat(regions.Where(x => !string.IsNullOrWhiteSpace(x) && !slotIds.Contains(x)).Select(x => OurResources.DataIdUnknown.FormatCurrentCulture(path, x, "clothingSlots")));

	/// <summary>
	/// Checks the portrait data against the character properties, the kinds of quarter, the skies, and the profession property (if
	/// it's known), and against the clothing: the regions whose coverage hides layers, the clothing layers draw, and the
	/// colors of that clothing they use.
	/// </summary>
	public static IEnumerable<string> ValidatePortraits(PortraitData portraits, ConditionIds ids, IReadOnlySet<string> quarterKinds, CharacterProperty? professionProperty, ClothingData clothing)
	{
		var clothingById = new Dictionary<string, ClothingItem>(StringComparer.Ordinal);
		foreach (var item in clothing.Items.Where(x => !string.IsNullOrWhiteSpace(x?.Id)))
			clothingById.TryAdd(item.Id, item);

		// Layers are hidden by how much clothing covers regions of the body.
		var slotIds = clothing.Slots.Where(x => !string.IsNullOrWhiteSpace(x?.Id)).Select(x => x.Id).ToHashSet(StringComparer.Ordinal);
		var clothingErrors = new List<string>();
		foreach (var layer in portraits.Layers.Where(x => x?.HiddenBy is not null && slotIds.Count != 0))
			clothingErrors.AddRange(ValidateRegions($"portraitLayers[{layer.Id}].hiddenBy.regions", layer.HiddenBy!.Regions ?? [], slotIds));
		foreach (var layer in portraits.Layers.Where(x => x?.Cut is not null && slotIds.Count != 0))
			clothingErrors.AddRange(ValidateRegions($"portraitLayers[{layer.Id}].cut.regions", layer.Cut!.Regions ?? [], slotIds));

		foreach (var layer in portraits.Layers.Where(x => x?.Clothing is not null))
		{
			foreach (var id in layer.Clothing!.Where(x => !string.IsNullOrWhiteSpace(x) && !clothingById.ContainsKey(x)))
				clothingErrors.Add(OurResources.DataIdUnknown.FormatCurrentCulture($"portraitLayers[{layer.Id}].clothing", id, "clothing"));
		}

		// A clothing layer's shapes can use the colors of each article of clothing it draws.
		foreach (var (path, layerClothing, color) in portraits.GetClothingColors())
		{
			foreach (var item in layerClothing.Select(clothingById.GetValueOrDefault).OfType<ClothingItem>().Where(x => !(x.Colors ?? []).Contains(color, StringComparer.Ordinal)))
				clothingErrors.Add(OurResources.PortraitClothingColorUnknown.FormatCurrentCulture(path, color, item.Id));
		}

		var errors = portraits.GetConditions()
			.SelectMany(x => x.Condition.Validate(x.Path, x.Scope, ids))
			.ToList();

		// Layers are drawn in kinds of quarter, and in the workplaces of professions.
		errors.AddRange(portraits.GetQuarterKinds()
			.Where(x => !quarterKinds.Contains(x.QuarterKind))
			.Select(x => OurResources.PortraitQuarterKindUnknown.FormatCurrentCulture(x.Path, x.QuarterKind)));
		if (professionProperty is not null)
		{
			var professionIds = professionProperty.GetConditionValueIds().ToHashSet(StringComparer.Ordinal);
			errors.AddRange(portraits.GetWorkplaces()
				.Where(x => !professionIds.Contains(x.Profession))
				.Select(x => OurResources.PortraitWorkplaceUnknown.FormatCurrentCulture(x.Path, x.Profession, professionProperty.Id)));
		}

		errors.AddRange(clothingErrors);
		return errors;
	}

	private static IEnumerable<string> ValidateFamilies(FamilySettings families, CharacterData characters, IReadOnlyDictionary<string, CharacterProperty> properties)
	{
		const string path = FamilySettings.SectionName;
		var errors = new List<string>();

		// Households whose usual last name is taken, and in-laws, pick from the other last names.
		if (characters.FindRole("lastName") is { Type: CharacterPropertyType.String } lastName && lastName.GetDefaults(CharacterKind.Npc)?.OtherValues is not { Count: > 0 })
			errors.Add(OurResources.FamilyLastNameOtherValuesMissing.FormatCurrentCulture(lastName.Id));

		if (characters.FindRole("age") is { Type: CharacterPropertyType.Integer } age)
		{
			var groupIds = age.GetConditionValueIds();
			foreach (var group in families.Elder.InfirmChance.Keys.Where(x => !groupIds.Contains(x, StringComparer.Ordinal)))
				errors.Add(OurResources.FamilyAgeGroupUnknown.FormatCurrentCulture($"{path}.elder.infirmChance", group, age.Id));
			foreach (var group in families.Wealth.HeadAge.Keys.Where(x => !groupIds.Contains(x, StringComparer.Ordinal)))
				errors.Add(OurResources.FamilyAgeGroupUnknown.FormatCurrentCulture($"{path}.wealth.headAge", group, age.Id));

			if (age.Range is not null || age.Npc?.Range is not null)
			{
				var range = age.GetRange(CharacterKind.Npc);
				if (families.Head.Age.Minimum < range.Minimum || families.Head.Age.Maximum > range.Maximum)
					errors.Add(OurResources.FamilyHeadAgeOutOfRange.FormatCurrentCulture(families.Head.Age.Minimum, families.Head.Age.Maximum, age.Id, range.Minimum, range.Maximum));

				// The player's age comes from the head ages, from the youngest age at which they can have an adult child.
				var minPlayerAge = GameData.GetMinPlayerAge(age, families);
				if (families.Head.Age.Maximum < minPlayerAge)
					errors.Add(OurResources.FamilyHeadAgeTooYoung.FormatCurrentCulture(minPlayerAge));
			}

			if (age.Player?.Range is not null)
				errors.Add(OurResources.FamilyAgePlayerRangeNotAllowed.FormatCurrentCulture(age.Id));
		}

		// The properties the generator sets for itself can't also be inherited.
		foreach (var (inherited, index) in families.InheritedProperties.Select((x, i) => (x, i)).Where(x => x.x is not null))
		{
			var inheritedPath = $"{path}.inheritedProperties[{index}]";
			var property = properties.GetValueOrDefault(inherited.Property);
			if (property is { Role: not null } && CharacterData.PropertyRoles.Any(x => x.Role == property.Role))
			{
				errors.Add(OurResources.FamilyInheritedPropertyNotAllowed.FormatCurrentCulture($"{inheritedPath}.property", inherited.Property));
			}
			else if (property is not { Type: CharacterPropertyType.ValueList })
			{
				errors.Add(OurResources.FamilyPropertyInvalid.FormatCurrentCulture($"{inheritedPath}.property", inherited.Property, "valueList"));
			}
			else
			{
				var valueIds = property.Values?.Select(x => x.Id).ToList() ?? [];
				foreach (var valueId in inherited.Unblended.Where(x => !valueIds.Contains(x, StringComparer.Ordinal)))
					errors.Add(OurResources.FamilyValueUnknown.FormatCurrentCulture($"{inheritedPath}.unblended", valueId, property.Id));
			}
		}

		return errors;
	}

	private static IEnumerable<string> ValidateProfessions(ProfessionList professions, CharacterProperty? professionProperty, IReadOnlyDictionary<string, CharacterProperty> properties, ConditionIds ids, LocationList locations)
	{
		var items = professions.Professions.Where(x => x is not null && !string.IsNullOrWhiteSpace(x.Id)).ToList();
		var professionsWithBusinesses = locations.Businesses.Where(x => x is not null).Select(x => x.Profession).ToHashSet(StringComparer.Ordinal);
		foreach (var profession in items)
		{
			// Profession defaults are only used by string properties keyed by the profession property, which don't list
			// their own values for each key.
			if (professionProperty is not null && profession.Defaults is not null)
			{
				foreach (var propertyId in profession.Defaults.Keys)
				{
					var property = properties.GetValueOrDefault(propertyId);
					var isUsed = property is { Type: CharacterPropertyType.String }
						&& new[] { property.Defaults, property.Player?.Defaults, property.Npc?.Defaults }.Any(x => x?.KeyedBy == professionProperty.Id && x.HasProfessionValuesByKey);
					if (!isUsed)
						yield return OurResources.ProfessionDefaultsPropertyInvalid.FormatCurrentCulture(profession.Id, propertyId, professionProperty.Id);
				}
			}

			if (profession.HelperWhen is { } helperWhen)
			{
				foreach (var error in helperWhen.Validate($"professions[{profession.Id}].business.helperWhen", ConditionScope.Character, ids))
					yield return error;
			}

			if (profession.Business?.ForHouseholdElders == true && professionsWithBusinesses.Contains(profession.Id))
				yield return OurResources.ProfessionElderTradeNotFromHome.FormatCurrentCulture(profession.Id);
		}
	}

	private static IEnumerable<string> ValidateSchedules(ScheduleSettings schedules, ConditionIds ids, LocationList locations, CalendarSettings calendar, ProfessionList professions, IReadOnlyList<HouseholdTemplate> households)
	{
		// Only the homes of households from the data can be hidden, as for houses that start hidden.
		var businessProfessions = professions.Professions.Where(x => x is not null && x.IsBusiness).Select(x => x.Id).ToHashSet(StringComparer.Ordinal);
		var quarterKinds = locations.QuarterKinds.Where(x => x?.Id is not null).Select(x => x.Id).ToHashSet(StringComparer.Ordinal);
		var days = calendar.Days.Where(x => x?.Id is not null).Select(x => x.Id).ToHashSet(StringComparer.Ordinal);
		return schedules.GetConditions().SelectMany(x => x.Condition.Validate(x.Path, x.Scope, ids))
			.Concat(schedules.GetQuarterKinds().Where(x => !quarterKinds.Contains(x.QuarterKind)).Select(x => OurResources.DataIdUnknown.FormatCurrentCulture(x.Path, x.QuarterKind, "quarterKinds")))
			.Concat(schedules.GetDays().Where(x => !days.Contains(x.Day)).Select(x => OurResources.DataIdUnknown.FormatCurrentCulture(x.Path, x.Day, "days")))
			.Concat(schedules.GetBusinessProfessions().Where(x => !businessProfessions.Contains(x.Profession)).Select(x => OurResources.DataIdUnknown.FormatCurrentCulture(x.Path, x.Profession, "professions")))
			.Concat(schedules.GetHiddenPlaces().Where(x => !households.Any(household => household is not null && household.Home == x.Place) || !locations.Houses.Any(house => house is not null && house.Id == x.Place))
				.Select(x => OurResources.StepHidePlaceNotHome.FormatCurrentCulture(x.Path, x.Place)))

			.Concat(schedules.GetRevealedPlaces().Where(x => !locations.Houses.Any(house => house is not null && house.Id == x.Place && (house.Hidden || schedules.GetHiddenPlaces().Any(hidden => hidden.Place == x.Place))))
				.Select(x => OurResources.StepRevealPlaceNotHidden.FormatCurrentCulture(x.Path, x.Place)));
	}


	private static IEnumerable<string> ValidateBusinesses(LocationList locations, ProfessionList professions)
	{
		var professionsById = new Dictionary<string, Profession>(StringComparer.Ordinal);
		foreach (var profession in professions.Professions.Where(x => x is not null && x.IsBusiness))
			professionsById.TryAdd(profession.Id, profession);

		foreach (var business in locations.Businesses.Where(x => x is not null))
		{
			if (!professionsById.ContainsKey(business.Profession))
				yield return OurResources.BusinessProfessionUnknown.FormatCurrentCulture(business.Id, business.Profession);
		}
	}
}
