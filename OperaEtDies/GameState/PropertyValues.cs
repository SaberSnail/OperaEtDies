using System.Text.Json;
using GoldenAnvil.Utility;
using OperaEtDies.Data;

namespace OperaEtDies.GameState;

/// <summary>
/// The values of the properties of a location or of the world, which start without a value (or at 0, for an integer)
/// until the game sets them. Only the values that differ from that are kept, and saved.
/// </summary>
public sealed class PropertyValues : IConditionSubject
{
	internal PropertyValues(DataCatalog<CharacterProperty> properties, IReadOnlyDictionary<string, object>? values = null)
	{
		m_properties = properties;
		m_values = values is null ? new(StringComparer.Ordinal) : new(values, StringComparer.Ordinal);
	}

	/// <summary>
	/// The values that differ from where they start, by property id.
	/// </summary>
	public IReadOnlyDictionary<string, object> Values => m_values;

	/// <summary>
	/// Raised with the property's id when a value changes.
	/// </summary>
	public event EventHandler<PropertyValueChangedEventArgs>? ValueChanged;

	/// <summary>
	/// Gets a property's value: a <see cref="CharacterPropertyOption"/>, an integer, a string, or true for a flag that's
	/// set, or null if it has no value. An integer without a value is 0.
	/// </summary>
	public object? Get(string propertyId) =>
		m_values.GetValueOrDefault(propertyId) ?? (m_properties.Find(propertyId) is { Type: CharacterPropertyType.Integer } ? 0 : null);

	/// <summary>
	/// Sets a value list property to the value with an id.
	/// </summary>
	public void SetValueId(string propertyId, string valueId) => Set(propertyId, m_properties.Get(propertyId).Values!.First(x => x.Id == valueId));

	/// <summary>
	/// Sets a property's value, of the kind <see cref="Get"/> returns. Setting it to null (or 0, for an integer, or false,
	/// for a flag) takes its value away.
	/// </summary>
	public void Set(string propertyId, object? value)
	{
		var property = m_properties.Get(propertyId);
		var stored = value switch
		{
			null or false or 0 => null,
			true when property.Type == CharacterPropertyType.Flag => value,
			int when property.Type == CharacterPropertyType.Integer => value,
			string when property.Type == CharacterPropertyType.String => value,
			CharacterPropertyOption option when property.Type == CharacterPropertyType.ValueList && (property.Values?.Contains(option) ?? false) => value,
			_ => throw new ArgumentException($"{value} isn't a value of the property \"{propertyId}\".", nameof(value)),
		};

		if (!Equals(m_values.GetValueOrDefault(propertyId), stored))
		{
			if (stored is null)
				m_values.Remove(propertyId);
			else
				m_values[propertyId] = stored;
			ValueChanged.Raise(this, new PropertyValueChangedEventArgs(propertyId));
		}
	}

	public string? GetValueId(string id) => m_properties.Find(id)?.GetConditionValueId(Get(id));

	public int? GetNumber(string id) => Get(id) as int?;

	public bool GetFlag(string id) => Get(id) is true;

	public bool HasVisibleValue(string id) => Get(id) is not null;

	/// <summary>
	/// Creates the saved form of the values.
	/// </summary>
	internal IReadOnlyDictionary<string, JsonElement>? CreateRecord() =>
		m_values.Count == 0 ? null : m_values.ToDictionary(x => x.Key, x => SaveValue(x.Value), StringComparer.Ordinal);

	/// <summary>
	/// Gets the saved form of a property's value.
	/// </summary>
	internal static JsonElement SaveValue(object value) => JsonSerializer.SerializeToElement(value switch
	{
		CharacterPropertyOption option => option.Id,
		_ => value,
	});

	/// <summary>
	/// Reads a property's saved value, or returns null if it isn't a value of the property.
	/// </summary>
	internal static object? LoadValue(CharacterProperty property, JsonElement element) => (property.Type, element.ValueKind) switch
	{
		(CharacterPropertyType.String, JsonValueKind.String) => element.GetString(),
		(CharacterPropertyType.Integer, JsonValueKind.Number) when element.TryGetInt32(out var number) => number,
		(CharacterPropertyType.ValueList, JsonValueKind.String) => property.Values?.FirstOrDefault(x => x.Id == element.GetString()),
		(CharacterPropertyType.Flag, JsonValueKind.True) => true,
		_ => null,
	};

	/// <summary>
	/// Reads saved values, failing to load if a property isn't in the catalog or a value isn't one of its values.
	/// </summary>
	internal static PropertyValues Load(DataCatalog<CharacterProperty> properties, IReadOnlyDictionary<string, JsonElement>? saved, WorldId owner, string kind)
	{
		var values = new Dictionary<string, object>(StringComparer.Ordinal);
		foreach (var (propertyId, element) in saved ?? new Dictionary<string, JsonElement>())
		{
			var property = WorldLoader.GetData(properties, propertyId, kind);
			values.Add(propertyId, LoadValue(property, element) ?? throw new SaveLoadException(OurResources.SavePropertyValueInvalid.FormatCurrentCulture(owner, element.GetRawText(), propertyId)));
		}

		return new PropertyValues(properties, values);
	}

	private readonly DataCatalog<CharacterProperty> m_properties;
	private readonly Dictionary<string, object> m_values;
}

/// <summary>
/// Says which property's value changed.
/// </summary>
public sealed class PropertyValueChangedEventArgs(string propertyId) : EventArgs
{
	public string PropertyId { get; } = propertyId;
}
