namespace OperaEtDies.Data;

/// <summary>
/// The kind of value a property holds.
/// </summary>
public enum CharacterPropertyType
{
	/// <summary>
	/// Text, which can have default values to pick from.
	/// </summary>
	String,

	/// <summary>
	/// A whole number within a range.
	/// </summary>
	Integer,

	/// <summary>
	/// One of a list of values defined in the data.
	/// </summary>
	ValueList,

	/// <summary>
	/// Set or not. A flag that isn't set has no value.
	/// </summary>
	Flag,
}

/// <summary>
/// What a property is a value of.
/// </summary>
public enum PropertyOwner
{
	/// <summary>
	/// Each character.
	/// </summary>
	Character,

	/// <summary>
	/// Each location.
	/// </summary>
	Location,

	/// <summary>
	/// The world.
	/// </summary>
	World,
}
