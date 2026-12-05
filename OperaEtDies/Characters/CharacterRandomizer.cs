using GoldenAnvil.Utility.Logging;
using OperaEtDies.Data;
using OperaEtDies.Utility.Random;

namespace OperaEtDies.Characters;

/// <summary>
/// Picks random values for every character property, using the settings for the given kind of character. Any value can be
/// predefined by setting it, and locked so that randomizing leaves it alone. A string property whose defaults are
/// keyed by another property picks a new value when that property changes, unless it's locked. A property whose
/// condition isn't met has a null value, and a value list property picks a new value when its current value's
/// condition stops being met.
/// </summary>
public sealed class CharacterRandomizer : IConditionSubject
{
	public CharacterRandomizer(GameData gameData, Random random, CharacterKind kind)
	{
		Kind = kind;
		Properties = gameData.CharacterProperties;
		m_random = random;
		m_frequencyChances = gameData.FrequencyChances;
		m_gameData = gameData;
		m_propertiesById = gameData.CharacterProperties.ToDictionary(x => x.Id, StringComparer.Ordinal);
		m_values = new Dictionary<string, RandomizedValue<object?>>(StringComparer.Ordinal);
		m_propertiesInDependencyOrder = CharacterDependencies.GetOrder(Properties);

		// Properties are created in dependency order, so the values a property is keyed by or conditioned on already
		// exist when it picks its starting value. Validation makes sure there are no cycles.
		foreach (var property in m_propertiesInDependencyOrder)
		{
			var value = new RandomizedValue<object?>(() => PickRandom(property));
			m_values.Add(property.Id, value);

			if (property.Type == CharacterPropertyType.String && property.GetDefaults(kind)?.KeyedBy is { } keyedBy)
				m_values[keyedBy].ValueChanged += (_, _) => value.Randomize();

			foreach (var conditionId in property.GetConditionPropertyIds())
				m_values[conditionId].ValueChanged += (_, _) => UpdateForConditions(property);
		}

		if (kind == CharacterKind.Player)
			LockPlayerMarried();
	}

	public CharacterKind Kind { get; }

	public IReadOnlyList<CharacterProperty> Properties { get; }

	/// <summary>
	/// Gets the value of the property with the given id. The value is null if the property's condition isn't met.
	/// </summary>
	public RandomizedValue<object?> this[string propertyId] => m_values[propertyId];

	/// <summary>
	/// Whether the property has a value, given the current values of the properties its conditions use.
	/// </summary>
	public bool HasValue(CharacterProperty property) => property.HasValue(Kind, this);

	/// <summary>
	/// Gets the values a value list property can have for this kind of character, given the current values of the properties
	/// its values' conditions use.
	/// </summary>
	public IReadOnlyList<CharacterPropertyOption> GetOptions(CharacterProperty property) => property.GetOptions(Kind, this);

	/// <summary>
	/// Gets the values a value list property can have for any kind of character, given the current values of the properties its
	/// values' conditions use.
	/// </summary>
	public IReadOnlyList<CharacterPropertyOption> GetAllOptions(CharacterProperty property) => property.GetAllOptions(this);

	/// <summary>
	/// Gets the range of an integer property for this kind of character.
	/// </summary>
	public IntegerRange GetRange(CharacterProperty property) => m_gameData.GetRange(property, Kind);

	/// <summary>
	/// Gets the default values a string property currently picks from, which may depend on the value of another
	/// property. Returns null if there are none.
	/// </summary>
	public IReadOnlyList<WeightedString>? GetDefaultValues(CharacterProperty property)
	{
		var defaults = property.GetDefaults(Kind);
		var keyValueId = defaults?.KeyedBy is { } keyedBy ? GetValueId(keyedBy) : null;
		return defaults?.GetValues(keyValueId) is { Count: > 0 } values ? values : null;
	}

	/// <summary>
	/// Picks a new value for a property by itself, unlocking it first. A string property with other values (see
	/// <see cref="StringDefaults.OtherValues"/>) picks one of those instead of a usual value.
	/// </summary>
	public void RandomizeAlone(CharacterProperty property)
	{
		var value = m_values[property.Id];
		value.IsLocked = false;
		if (property.Type == CharacterPropertyType.String && HasValue(property) && property.GetDefaults(Kind)?.OtherValues is { Count: > 0 } otherValues)
		{
			value.Value = m_frequencyChances.Choose(m_random, otherValues).Value;
		}
		else
		{
			value.Randomize();
		}
	}

	/// <summary>
	/// Picks new random values for every property that isn't locked.
	/// </summary>
	public void RandomizeAll()
	{
		foreach (var property in m_propertiesInDependencyOrder)
			m_values[property.Id].Randomize();
	}

	/// <summary>
	/// Gets the current values of every property that has one.
	/// </summary>
	/// <summary>
	/// Creates a player character with every value chosen at random, as the new game screen starts out.
	/// </summary>
	public static CharacterTraits CreateRandomPlayer(GameData gameData, Random random) =>
		new CharacterRandomizer(gameData, random, CharacterKind.Player).GetTraits();

	public CharacterTraits GetTraits() => new(m_values
		.Where(x => x.Value.Value is not null)
		.ToDictionary(x => x.Key, x => x.Value.Value!, StringComparer.Ordinal));

	/// <summary>
	/// Gets the id conditions see for the current value of a property, or null if it has none.
	/// </summary>
	public string? GetValueId(string propertyId) => m_propertiesById.GetValueOrDefault(propertyId)?.GetConditionValueId(m_values[propertyId].Value);

	int? IConditionSubject.GetNumber(string id) => m_values.GetValueOrDefault(id)?.Value as int?;

	bool IConditionSubject.GetFlag(string id) => m_values.GetValueOrDefault(id)?.Value is true;

	bool IConditionSubject.HasVisibleValue(string id) => m_values.GetValueOrDefault(id)?.Value is not null;

	/// <summary>
	/// Makes the value fit the current values of the properties the conditions use: no value if the property no
	/// longer applies, a new value if it starts applying, and a new value if its current value isn't allowed anymore.
	/// A value that still fits is kept. A locked value only has to be one some kind of character could have, so a household from the
	/// data can give its members values they can't be given at random, such as professions.
	/// </summary>
	private void UpdateForConditions(CharacterProperty property)
	{
		var value = m_values[property.Id];
		if (!HasValue(property))
		{
			// A value list property that applies, without any value whose condition is met, is a mistake in the data.
			if (property.Type == CharacterPropertyType.ValueList && Condition.IsMet(property.When, this) && property.GetKindSettings(Kind)?.Values is not { Count: 0 })
				Log.Error($"The property \"{property.Id}\" has no values whose conditions are met for a character ({DescribeValues()}).");
			value.IsLocked = false;
			value.Value = null;
		}
		else if (value.Value is null || (value.Value is CharacterPropertyOption option && !(value.IsLocked ? GetAllOptions(property) : GetOptions(property)).Contains(option)))
		{
			value.Value = PickRandom(property);
		}
	}

	/// <summary>
	/// Locks the player's married value, so conditions on it hold while the player's other values are chosen: the
	/// player always heads their household with a spouse. The game sets it again when it creates the player's
	/// household. Nothing is locked if the character properties don't have the family properties, which only happens
	/// with character data that wasn't checked against Families.json.
	/// </summary>
	private void LockPlayerMarried()
	{
		var families = m_gameData.Families;
		var marriedValue = m_propertiesById.GetValueOrDefault(families.Roles.Properties.Married)?.Values?.FirstOrDefault(x => x.Id == families.Roles.Married);
		if (marriedValue is not null)
			m_values[families.Roles.Properties.Married].Lock(marriedValue);
	}

	private object? PickRandom(CharacterProperty property)
	{
		object? value = null;
		if (HasValue(property))
		{
			value = property.Type switch
			{
				CharacterPropertyType.String => GetDefaultValues(property) is { } values ? m_frequencyChances.Choose(m_random, values).Value : "",
				CharacterPropertyType.Integer => PickInteger(GetRange(property)),
				CharacterPropertyType.ValueList => PickOption(property),
				CharacterPropertyType.Flag => null,
				_ => throw new InvalidOperationException($"Unknown property type {property.Type}."),
			};
		}

		return value;
	}

	private CharacterPropertyOption PickOption(CharacterProperty property)
	{
		var options = GetOptions(property);
		var chances = property.GetChances(options, m_frequencyChances, this);
		return options[m_random.NextWeighted(Enumerable.Range(0, options.Count).ToList(), x => chances[x])];
	}

	private int PickInteger(IntegerRange range)
	{
		var chances = range.GetChances();
		return range.Minimum + m_random.NextWeighted(Enumerable.Range(0, chances.Count).ToList(), x => chances[x]);
	}

	/// <summary>
	/// Describes the character's value list values so far, for messages.
	/// </summary>
	private string DescribeValues() =>
		string.Join(", ", m_values.Where(x => x.Value.Value is CharacterPropertyOption).Select(x => $"{x.Key} is \"{((CharacterPropertyOption) x.Value.Value!).Id}\""));

	private static ILogSource Log { get; } = LogManager.CreateLogSource(nameof(CharacterRandomizer));

	private readonly GameData m_gameData;
	private readonly Random m_random;
	private readonly FrequencyChances m_frequencyChances;
	private readonly Dictionary<string, CharacterProperty> m_propertiesById;
	private readonly IReadOnlyList<CharacterProperty> m_propertiesInDependencyOrder;
	private readonly Dictionary<string, RandomizedValue<object?>> m_values;
}
