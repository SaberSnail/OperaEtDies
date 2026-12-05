using System.Globalization;
using GoldenAnvil.Utility;
using OperaEtDies.Controls.Log;
using OperaEtDies.Data;
using OperaEtDies.GameState;

namespace OperaEtDies.Controls.Locations;

/// <summary>
/// The story an event is telling the player, shown in the location in place of what they can do there: the paragraph
/// before (narration, their character's thoughts, or what they chose), the narration they're being told, and the buttons
/// to go on from it, or the options to choose from, numbered from 1.
/// </summary>
public sealed class EventStoryViewModel : ViewModelBase, INumberedChoices
{
	/// <summary>
	/// Creates the story, which goes on, or chooses an option, through the given actions. The people it names are links that
	/// examine them through the given action, if there is one. Developers also see which event's step it is.
	/// </summary>
	public EventStoryViewModel(EventStory story, Action goOn, Action<StepOption> choose, bool isDeveloper = false, Action<Person>? examine = null)
	{
		ArgumentNullException.ThrowIfNull(story);
		Previous = story.Previous is { } previous ? new EventStoryParagraphViewModel(previous, examine) : null;
		Current = story.Current is { } current ? new EventStoryParagraphViewModel(current, examine) : null;
		Choices = story.Current is not null
			? [new PlayerStepActionViewModel(OurResources.StoryContinue, isEnabled: true, note: null, goOn)]
			: story.Options.Select(option => new PlayerStepActionViewModel(option.Player?.Title ?? "", isEnabled: true, note: null, () => choose(option))).ToList();
		for (var index = 0; index < Choices.Count; index++)
			Choices[index].Badge = Hotkeys.GetChoiceKeyText(index + 1);
		DeveloperText = isDeveloper && story.Step is { } step
			? string.Create(CultureInfo.InvariantCulture, $"{step.Event.Id}{(step.Directed is { } directed ? $"/{directed}" : null)} @ {step.Step}")
			: null;
	}

	/// <summary>
	/// The paragraph the player was told before, or null if there's none.
	/// </summary>
	public EventStoryParagraphViewModel? Previous { get; }

	/// <summary>
	/// The narration the player is being told, or null while they're choosing.
	/// </summary>
	public EventStoryParagraphViewModel? Current { get; }

	/// <summary>
	/// Going on from the narration, or the options to choose from.
	/// </summary>
	public IReadOnlyList<PlayerStepActionViewModel> Choices { get; }

	/// <summary>
	/// For developers, the event and the index of its step being told, or null.
	/// </summary>
	public string? DeveloperText { get; }

	public bool ChooseNumber(int number)
	{
		VerifyAccess();
		var isChosen = number >= 1 && number <= Choices.Count && Choices[number - 1].CanDo();
		if (isChosen)
			Choices[number - 1].Do();
		return isChosen;
	}

	public bool OpenChoiceMenu(int number) => false;
}

/// <summary>
/// A paragraph of an event's story: narration, the player character's thoughts (in italics), or an option they chose
/// (muted, as what the player says is in conversations). The people it names are links, as in the event log, if they can
/// be examined.
/// </summary>
public sealed class EventStoryParagraphViewModel(EventStoryParagraph paragraph, Action<Person>? examine = null) : ViewModelBase
{
	public string Text { get; } = paragraph.Text;

	/// <summary>
	/// The text in pieces, with the people it names as links if they can be examined.
	/// </summary>
	public IReadOnlyList<LogTextPartViewModel> Parts { get; } = (paragraph.Parts ?? [new TextPart(paragraph.Text)])
		.Select(x => new LogTextPartViewModel(x.Text, x.Person is { } person && examine is not null ? () => examine(person) : null, examine is null ? null : x.Person))
		.ToList();

	public bool IsThought { get; } = paragraph.Kind == EventStoryKind.Thought;

	public bool IsChoice { get; } = paragraph.Kind == EventStoryKind.Choice;
}
