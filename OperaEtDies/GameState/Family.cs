using GoldenAnvil.Utility;
using OperaEtDies.Data;

namespace OperaEtDies.GameState;

/// <summary>
/// The people who live together in one house.
/// </summary>
public sealed class Family : NotifyPropertyChangedBase, IWorldObject
{
	internal Family(WorldId id, string lastName, IReadOnlyList<Person> members, Location home, WealthLevel wealthLevel, HouseholdTemplate? template = null)
	{
		if (members.Count == 0)
			throw new ArgumentException("A family must have at least one member.", nameof(members));

		Id = id;
		LastName = lastName;
		Members = members;
		Home = home;
		WealthLevel = wealthLevel;
		Template = template;

		foreach (var member in members)
			member.SetFamily(this);
		home.Family = this;
	}

	public WorldId Id { get; }

	/// <summary>
	/// The last name of the head of the family.
	/// </summary>
	public string LastName { get; }

	/// <summary>
	/// The members of the family, starting with the head.
	/// </summary>
	public IReadOnlyList<Person> Members { get; }

	public Person Head => Members[0];

	/// <summary>
	/// The house the family lives in.
	/// </summary>
	public Location Home { get; }

	public WealthLevel WealthLevel { get; }

	/// <summary>
	/// The household in the data the family was made from, or null for a family generated with the village.
	/// </summary>
	public HouseholdTemplate? Template { get; }

	public WorldObjectRecord CreateRecord() => new FamilyRecord(Id, LastName, Members.Select(x => x.Id).ToList(), Home.Id, WealthLevel, Template?.Id);
}

/// <summary>
/// The saved form of a family: its last name, its members starting with the head, its house, its wealth level, and the
/// household in the data it was made from, if any.
/// </summary>
public sealed record FamilyRecord(WorldId Id, string LastName, IReadOnlyList<WorldId> Members, WorldId Home, WealthLevel WealthLevel, string? Template = null) : WorldObjectRecord(Id)
{
	internal override IWorldObject Create(WorldLoader loader)
	{
		if (Members.Count == 0)
			throw new SaveLoadException(OurResources.SaveFamilyEmpty.FormatCurrentCulture(Id));
		var template = Template is null ? null : loader.GameData.Households.Find(Template) ?? throw new SaveLoadException(OurResources.SaveDataNotFound.FormatCurrentCulture("household", Template));
		return new Family(Id, LastName, Members.Select(loader.Get<Person>).ToList(), loader.Get<Location>(Home), WealthLevel, template);
	}
}

