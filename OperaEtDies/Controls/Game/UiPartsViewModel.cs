using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using GoldenAnvil.Utility;
using OperaEtDies.GameState;

namespace OperaEtDies.Controls.Game;

/// <summary>
/// The parts of the interface events know about by their stable ids (see <see cref="Data.UiParts"/>): which of them the
/// tutorial has revealed, the hints events are giving the player about them, and the player using them, which events can
/// wait for. Parts of the interface are tagged with their ids in XAML (see <see cref="UiPart"/>), which hides them until
/// they're revealed and points hints at them.
/// </summary>
public sealed class UiPartsViewModel : ViewModelBase, IDisposable
{
	/// <summary>
	/// Follows the parts of the interface revealed in a world, and its hints. The player using a part, and closing a hint,
	/// are reported through the given actions, so what follows from them can be shown. Developers also see which event's
	/// step each hint is.
	/// </summary>
	public UiPartsViewModel(GameWorld world, Action<string> reportUsed, Action<EventHint>? closeHint = null, bool isDeveloper = false)
	{
		m_world = world;
		m_reportUsed = reportUsed;
		m_closeHint = closeHint ?? world.CloseHint;
		m_isDeveloper = isDeveloper;
		m_hints = [];
		Hints = new ReadOnlyObservableCollection<UiHintViewModel>(m_hints);
		m_world.State.PropertyChanged += OnStatePropertyChanged;
		Refresh();
	}

	/// <summary>
	/// Raised when a part of the interface is revealed, so the parts tagged in XAML can show themselves.
	/// </summary>
	public event EventHandler? RevealedChanged;

	/// <summary>
	/// The hints events are giving the player, in the order the events fired. They're shown one at a time: the first whose
	/// part of the interface is shown now (see <see cref="UiPart"/>).
	/// </summary>
	public ReadOnlyObservableCollection<UiHintViewModel> Hints { get; }

	/// <summary>
	/// Whether a part of the interface has been revealed, so the player is shown it.
	/// </summary>
	public bool IsRevealed(string id) => m_world.IsRevealed(id);

	/// <summary>
	/// Tells events that the player used a part of the interface.
	/// </summary>
	public void ReportUsed(string id)
	{
		VerifyAccess();
		m_reportUsed(id);
	}

	/// <summary>
	/// Brings the hints up to date with the events giving them, keeping those still given as they are.
	/// </summary>
	public void Refresh()
	{
		VerifyAccess();
		var hints = m_world.GetHints();
		for (var index = m_hints.Count - 1; index >= 0; index--)
		{
			if (!hints.Any(x => x.Run == m_hints[index].Hint.Run && x.Step == m_hints[index].Hint.Step))
				m_hints.RemoveAt(index);
		}

		foreach (var hint in hints.Where(x => !m_hints.Any(y => y.Hint.Run == x.Run && y.Hint.Step == x.Step)))
			m_hints.Add(new UiHintViewModel(hint, Dismiss, m_isDeveloper));
	}

	public void Dispose() => m_world.State.PropertyChanged -= OnStatePropertyChanged;

	private void Dismiss(UiHintViewModel hint)
	{
		m_closeHint(hint.Hint);
		Refresh();
	}

	private void OnStatePropertyChanged(object? sender, PropertyChangedEventArgs e)
	{
		if (e.PropertyName is nameof(WorldState.Revealed) or nameof(WorldState.IsAllRevealed) or null or "")
			RevealedChanged.Raise(this);
	}

	private readonly GameWorld m_world;
	private readonly Action<string> m_reportUsed;
	private readonly Action<EventHint> m_closeHint;
	private readonly bool m_isDeveloper;
	private readonly ObservableCollection<UiHintViewModel> m_hints;
}

/// <summary>
/// A hint an event is giving the player about parts of the interface: its text, beside the first of them, with a ring
/// around each, until the player closes it, if they can, or the event moves on.
/// </summary>
public sealed class UiHintViewModel : ViewModelBase
{
	internal UiHintViewModel(EventHint hint, Action<UiHintViewModel> dismiss, bool isDeveloper)
	{
		Hint = hint;
		m_dismiss = dismiss;
		DeveloperText = isDeveloper ? string.Create(CultureInfo.InvariantCulture, $"{hint.Run.Event.Id} @ {hint.Step}: {string.Join(", ", hint.Ui)}") : null;
	}

	internal EventHint Hint { get; }

	public string Text => Hint.Text;

	/// <summary>
	/// The ids of the parts of the interface it's about. Its text goes beside the first.
	/// </summary>
	public IReadOnlyList<string> Ui => Hint.Ui;

	/// <summary>
	/// The person whose controls it points at, or null if it points at the first of each part.
	/// </summary>
	public Person? Person => Hint.Person;

	/// <summary>
	/// Whether the player closes it, which the event waits for. Otherwise it asks them to do something, and lasts until
	/// they have.
	/// </summary>
	public bool CanClose => Hint.Close;

	/// <summary>
	/// For developers, the event and the index of its "hint" step, and the parts it's about, or null.
	/// </summary>
	public string? DeveloperText { get; }

	/// <summary>
	/// Closes the hint, if the player can.
	/// </summary>
	public void Dismiss()
	{
		VerifyAccess();
		if (CanClose)
			m_dismiss(this);
	}

	private readonly Action<UiHintViewModel> m_dismiss;
}
