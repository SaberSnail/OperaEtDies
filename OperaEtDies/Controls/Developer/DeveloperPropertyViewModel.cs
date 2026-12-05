using System.Globalization;
using GoldenAnvil.Utility;
using OperaEtDies.Data;

namespace OperaEtDies.Controls.Developer;

/// <summary>
/// For developers, a property of a person, a location, or the world, with its value and a way to change it: a check box
/// for a flag, a list of its values for a value list, and text for an integer or a string. Changing it goes through the
/// world, as a "set" step does, so events' triggers see it.
/// </summary>
public sealed class DeveloperPropertyViewModel : ViewModelBase
{
	public DeveloperPropertyViewModel(CharacterProperty property, Func<object?> getValue, Action<object?> setValue)
	{
		ArgumentNullException.ThrowIfNull(property);
		m_property = property;
		m_getValue = getValue;
		m_setValue = setValue;
		if (property.Type == CharacterPropertyType.ValueList)
			Options = [new DeveloperPropertyOption(OurResources.DeveloperPropertyNone, null), .. (property.Values ?? []).Select(x => new DeveloperPropertyOption($"{x.Title} ({x.Id})", x))];
	}

	/// <summary>
	/// The property's title, with its id.
	/// </summary>
	public string Title => $"{m_property.Title} ({m_property.Id})";

	public bool IsFlag => m_property.Type == CharacterPropertyType.Flag;

	public bool IsValueList => m_property.Type == CharacterPropertyType.ValueList;

	public bool IsText => m_property.Type is CharacterPropertyType.Integer or CharacterPropertyType.String;

	/// <summary>
	/// For a flag, whether it's set.
	/// </summary>
	public bool IsSet
	{
		get => VerifyAccess(m_getValue() is true);
		set
		{
			VerifyAccess();
			if (value != IsSet)
				m_setValue(value);
		}
	}

	/// <summary>
	/// For a value list, its values, starting with having none.
	/// </summary>
	public IReadOnlyList<DeveloperPropertyOption> Options { get; } = [];

	/// <summary>
	/// For a value list, the value it has.
	/// </summary>
	public DeveloperPropertyOption? SelectedOption
	{
		get => VerifyAccess(Options.FirstOrDefault(x => Equals(x.Value, m_getValue())) ?? (Options.Count == 0 ? null : Options[0]));
		set
		{
			VerifyAccess();
			if (value is not null && !Equals(value.Value, m_getValue()))
				m_setValue(value.Value);
		}
	}

	/// <summary>
	/// For an integer or a string, its value as text. Text that isn't a whole number leaves an integer as it was, and empty
	/// text takes a string's value away.
	/// </summary>
	public string Text
	{
		get => VerifyAccess(Convert.ToString(m_getValue(), CultureInfo.CurrentCulture) ?? "");
		set
		{
			VerifyAccess();
			if (m_property.Type == CharacterPropertyType.Integer)
			{
				if (int.TryParse(value, NumberStyles.Integer, CultureInfo.CurrentCulture, out var number) && !Equals(number, m_getValue()))
					m_setValue(number);
				else
					RaisePropertyChanged(nameof(Text));
			}
			else if (value != Text)
			{
				m_setValue(string.IsNullOrEmpty(value) ? null : value);
			}
		}
	}

	/// <summary>
	/// Shows the value again, once anything may have changed it.
	/// </summary>
	public void Refresh() => RaisePropertyChanged(nameof(IsSet), nameof(SelectedOption), nameof(Text));

	/// <summary>
	/// Creates the editors for a person's or a place's properties, in the order of the data, which refresh each other
	/// whenever one changes, since events can change others.
	/// </summary>
	public static IReadOnlyList<DeveloperPropertyViewModel> CreateAll(IEnumerable<CharacterProperty> properties, Func<string, object?> getValue, Action<string, object?> setValue, Action? changed = null)
	{
		var editors = new List<DeveloperPropertyViewModel>();
		foreach (var property in properties)
		{
			editors.Add(new DeveloperPropertyViewModel(property, () => getValue(property.Id), value =>
			{
				setValue(property.Id, value);
				foreach (var editor in editors)
					editor.Refresh();
				changed?.Invoke();
			}));
		}

		return editors;
	}

	private readonly CharacterProperty m_property;
	private readonly Func<object?> m_getValue;
	private readonly Action<object?> m_setValue;
}

/// <summary>
/// One of the values a developer can give a value list property, or having none.
/// </summary>
public sealed record DeveloperPropertyOption(string Title, CharacterPropertyOption? Value)
{
	public override string ToString() => Title;
}
