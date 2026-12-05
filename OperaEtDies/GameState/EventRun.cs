using GoldenAnvil.Utility;
using GoldenAnvil.Utility.Calendar;
using OperaEtDies.Data;

namespace OperaEtDies.GameState;

/// <summary>
/// An event that fired and hasn't finished: who it's for, the people chosen for its roles, and the sequence that runs
/// through its steps (its track). The track runs on its own, holding no one up, until it reaches a step that needs the one
/// it's for, when it becomes their current sequence until it reaches a gate or ends. See Docs/Steps.md.
/// </summary>
public sealed class EventRun : NotifyPropertyChangedBase, IWorldObject
{
	internal EventRun(WorldId id, GameEvent gameEvent, Person? subject, IReadOnlyDictionary<string, Person> roles, IReadOnlyDictionary<string, IReadOnlyList<Person>> groups, StepSequence sequence,
		TimePoint started)
	{
		Id = id;
		Event = gameEvent;
		Subject = subject;
		Roles = roles;
		Groups = groups;
		Sequence = sequence;
		Started = started;
		sequence.Run = this;
	}

	public WorldId Id { get; }

	/// <summary>
	/// The event.
	/// </summary>
	public GameEvent Event { get; }

	/// <summary>
	/// Who it's for (the player, or the person whose change triggered it), or null for an event for the world.
	/// </summary>
	public Person? Subject { get; internal set; }

	/// <summary>
	/// The people chosen for its roles, by role name.
	/// </summary>
	public IReadOnlyDictionary<string, Person> Roles { get; }

	/// <summary>
	/// The people in its group roles, by role name. A group role can be empty.
	/// </summary>
	public IReadOnlyDictionary<string, IReadOnlyList<Person>> Groups { get; }

	/// <summary>
	/// Gets the people in one of its roles: the person in a role, or everyone in a group role (none, for a name that's
	/// neither).
	/// </summary>
	public IReadOnlyList<Person> GetPeople(string name) =>
		Roles.TryGetValue(name, out var person) ? [person] : Groups.TryGetValue(name, out var group) ? group : [];

	/// <summary>
	/// The sequence that runs through its steps.
	/// </summary>
	public StepSequence Sequence { get; }

	/// <summary>
	/// When it fired.
	/// </summary>
	public TimePoint Started { get; }

	/// <summary>
	/// Whether its sequence is the current sequence of the one it's for, carrying out a step that needs them, rather than
	/// running on its own.
	/// </summary>
	public bool IsOnSubject => Subject is { } subject && subject.Sequences.Contains(Sequence);

	/// <summary>
	/// The indexes of its "hint" steps the player is being given, which last until the next "gate" step after them passes
	/// or times out, the event ends, or the player dismisses them.
	/// </summary>
	public IReadOnlyList<int> Hints => m_hints;

	internal void AddHint(int step)
	{
		if (!m_hints.Contains(step))
		{
			m_hints.Add(step);
			RaisePropertyChanged(nameof(Hints));
		}
	}

	internal void RemoveHint(int step)
	{
		if (m_hints.Remove(step))
			RaisePropertyChanged(nameof(Hints));
	}

	/// <summary>
	/// The paragraph of its story the player was told before the one they're being told now: narration they went on from,
	/// or the option they chose, or null if there's none. It's cleared at a "gate" step, and once a step takes the player's
	/// time other than narration, so nothing from before a change of scene lingers.
	/// </summary>
	public EventStepRef? Previous
	{
		get => m_previous;
		internal set => SetPropertyField(value, ref m_previous);
	}

	internal void ClearHints()
	{
		if (m_hints.Count != 0)
		{
			m_hints.Clear();
			RaisePropertyChanged(nameof(Hints));
		}
	}

	/// <summary>
	/// Fills in text of one of its steps: the other person (the partner of the steps), or one of its roles (other than its
	/// group roles), by their name or what a character placeholder is for them, as for <see cref="ActivityText.FillOther"/>.
	/// Given the places in the town, a hint can also name the title of the quarter of a kind.
	/// </summary>
	public string FillText(string text, Person? other, IReadOnlyList<Location>? places = null) => FillText(text, other, Roles, places);

	/// <summary>
	/// Fills in text of one of an event's steps: the other person, or one of the event's roles, given by name, and given
	/// the places in the town, the title of the first quarter of a kind, such as "{quarter.square}".
	/// </summary>
	public static string FillText(string text, Person? other, IReadOnlyDictionary<string, Person>? roles, IReadOnlyList<Location>? places = null)
	{
		ArgumentNullException.ThrowIfNull(text);
		return TextTemplate.TryParse(text, out var template)
			? template.Format(x => places is not null && x.Id == OtherText.QuarterId
				? places.FirstOrDefault(y => y.Template is QuarterTemplate quarter && quarter.Kind == x.Field)?.Title ?? ""
				: ActivityText.FormatPerson(x.Id == OtherText.OtherId ? other : roles?.GetValueOrDefault(x.Id), x.Field))
			: text;
	}

	/// <summary>
	/// Fills in text of one of an event's steps as <see cref="FillText(string, Person?, IReadOnlyDictionary{string, Person}?)"/>
	/// does, in pieces, so the people it names can be told apart: by their name, by how they're related to the player, or
	/// by a placeholder that's part of their name, such as their first name. The player is never one of them.
	/// </summary>
	public static IReadOnlyList<TextPart> FillTextParts(string text, Person? other, IReadOnlyDictionary<string, Person>? roles)
	{
		ArgumentNullException.ThrowIfNull(text);
		if (!TextTemplate.TryParse(text, out var template))
			return [new TextPart(text)];

		var parts = new List<TextPart>();
		foreach (var (piece, placeholder) in template.FormatPieces(x => ActivityText.FormatPerson(GetPerson(x), x.Field)))
		{
			var person = placeholder is null ? null : GetPerson(placeholder);
			var isName = person is { IsPlayer: false } && (placeholder!.Field is null || placeholder.Field == OtherText.RelationField || IsPartOfName(piece, person.FullName));
			if (isName)
				parts.Add(new TextPart(piece, person));
			else if (parts.Count != 0 && parts[^1].Person is null)
				parts[^1] = new TextPart(parts[^1].Text + piece);
			else if (piece.Length != 0)
				parts.Add(new TextPart(piece));
		}

		return parts;

		Person? GetPerson(TextTemplatePlaceholder placeholder) => placeholder.Id == OtherText.OtherId ? other : roles?.GetValueOrDefault(placeholder.Id);
	}

	/// <summary>
	/// Whether text is whole words of a name, such as a first name.
	/// </summary>
	private static bool IsPartOfName(string text, string name)
	{
		var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
		var nameWords = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
		return words.Length != 0 && Enumerable.Range(0, nameWords.Length - words.Length + 1).Any(x => nameWords.Skip(x).Take(words.Length).SequenceEqual(words, StringComparer.Ordinal));
	}

	public WorldObjectRecord CreateRecord() =>
		new EventRunRecord(Id, Event.Id, Subject?.Id, Roles.Count == 0 ? null : Roles.ToDictionary(x => x.Key, x => x.Value.Id, StringComparer.Ordinal), Sequence.CreateRecord(),
			Started.SaveToString(), IsOnSubject ? true : null, m_hints.Count == 0 ? null : [.. m_hints], m_previous?.CreateRecord(),
			Groups.Count == 0 ? null : Groups.ToDictionary(x => x.Key, x => (IReadOnlyList<WorldId>) x.Value.Select(y => y.Id).ToList(), StringComparer.Ordinal));

	private readonly System.Collections.ObjectModel.Collection<int> m_hints = [];
	private EventStepRef? m_previous;
}

/// <summary>
/// The saved form of an <see cref="EventRun"/>. Its sequence is saved here even while it's the current sequence of the one
/// it's for, rather than with them.
/// </summary>
public sealed record EventRunRecord(WorldId Id, string Event, WorldId? Subject, IReadOnlyDictionary<string, WorldId>? Roles, StepSequenceRecord Sequence, string Started,
	bool? OnSubject = null, IReadOnlyList<int>? Hints = null, EventStepRefRecord? Previous = null, IReadOnlyDictionary<string, IReadOnlyList<WorldId>>? Groups = null) : WorldObjectRecord(Id)
{
	internal override IWorldObject Create(WorldLoader loader)
	{
		var gameEvent = loader.GameData.Schedules.Events.FirstOrDefault(x => x.Id == Event) ?? throw new SaveLoadException(OurResources.SaveDataNotFound.FormatCurrentCulture("event", Event));
		if (Sequence.Event != Event || Sequence.Directed is not null || Sequence.Need is not null)
			throw new SaveLoadException(OurResources.SaveEventRunInvalid.FormatCurrentCulture(Event));
		if (Subject is null && (gameEvent.Subject != EventSubject.World || OnSubject == true))
			throw new SaveLoadException(OurResources.SaveEventRunInvalid.FormatCurrentCulture(Event));
		var groupNames = gameEvent.GroupNames;
		foreach (var name in (Roles ?? new Dictionary<string, WorldId>()).Keys.Where(x => !gameEvent.RoleNames.Contains(x) || groupNames.Contains(x)))
			throw new SaveLoadException(OurResources.SaveDataNotFound.FormatCurrentCulture("role", name));
		foreach (var name in (Groups ?? new Dictionary<string, IReadOnlyList<WorldId>>()).Keys.Where(x => !groupNames.Contains(x)))
			throw new SaveLoadException(OurResources.SaveDataNotFound.FormatCurrentCulture("group role", name));
		if ((Hints ?? []).Any(x => x < 0 || x >= gameEvent.Source.Steps.Count || gameEvent.Source.Steps[x].Kind != StepKind.Hint))
			throw new SaveLoadException(OurResources.SaveEventRunInvalid.FormatCurrentCulture(Event));

		var sequence = Sequence.Load(loader);
		var roles = new Dictionary<string, Person>(StringComparer.Ordinal);
		var groups = new Dictionary<string, IReadOnlyList<Person>>(StringComparer.Ordinal);
		var run = new EventRun(Id, gameEvent, null, roles, groups, sequence, loader.LoadTime(Started));
		foreach (var hint in Hints ?? [])
			run.AddHint(hint);
		if (Previous is { } previous)
		{
			var reference = previous.Load(loader, () => new SaveLoadException(OurResources.SaveEventRunInvalid.FormatCurrentCulture(Event)));
			if (reference.Event != gameEvent || reference.Data.Kind is not (StepKind.Narrate or StepKind.Choose) || (reference.Data.Kind == StepKind.Choose) != (reference.Option is not null))
				throw new SaveLoadException(OurResources.SaveEventRunInvalid.FormatCurrentCulture(Event));
			run.Previous = reference;
		}

		// The people are set once every object exists, and the sequence goes back to the one it's for if it was theirs, after
		// their own sequences, as their current one.
		loader.Defer(() =>
		{
			foreach (var (name, id) in Roles ?? new Dictionary<string, WorldId>())
				roles[name] = loader.Get<Person>(id);
			foreach (var (name, ids) in Groups ?? new Dictionary<string, IReadOnlyList<WorldId>>())
				groups[name] = ids.Select(loader.Get<Person>).ToList();
			if (Subject is { } subject)
			{
				run.Subject = loader.Get<Person>(subject);
				if (OnSubject == true)
					loader.DeferLast(() => run.Subject.AddSequence(sequence));
			}
		});
		return run;
	}
}

/// <summary>
/// Narration the player is being told: its text, and whether it's their character's thoughts.
/// </summary>
public sealed record EventNarration(string Text, bool IsThought, IReadOnlyList<TextPart>? Parts = null)
{
	public bool Equals(EventNarration? other) => other is not null && Text == other.Text && IsThought == other.IsThought && TextPart.AreSame(Parts, other.Parts);

	public override int GetHashCode() => HashCode.Combine(Text, IsThought);
}

/// <summary>
/// A piece of text from the data: plain text, or a person it names.
/// </summary>
public sealed record TextPart(string Text, Person? Person = null)
{
	/// <summary>
	/// Whether text in pieces is the same, piece by piece. Text with no pieces given is the same as any, since it's
	/// only plain text.
	/// </summary>
	internal static bool AreSame(IReadOnlyList<TextPart>? first, IReadOnlyList<TextPart>? second) => first is null || second is null || first.SequenceEqual(second);
}

/// <summary>
/// A hint the player is being given by a running event, about parts of the interface: the event, the index of its "hint"
/// step, its text, the ids of the parts of the interface it's about, whether the player closes it, and the person whose
/// controls it points at, if it's one person's.
/// </summary>
public sealed record EventHint(EventRun Run, int Step, string Text, IReadOnlyList<string> Ui, bool Close = false, Person? Person = null);

/// <summary>
/// One of an event's steps: among its own steps, or among the steps of one of its "direct" steps (by that step's index),
/// with, for a "choose" step, the index of the option chosen among its options.
/// </summary>
public sealed record EventStepRef(GameEvent Event, int? Directed, int Step, int? Option = null)
{
	/// <summary>
	/// The steps it's among.
	/// </summary>
	public StepSource Source => Directed is { } directed ? Event.GetDirected(directed) : Event.Source;

	/// <summary>
	/// The step.
	/// </summary>
	public Step Data => Source.Steps[Step];

	/// <summary>
	/// The option chosen, for a "choose" step.
	/// </summary>
	public StepOption? ChosenOption => Option is { } option ? Source.GetOptions(Step)[option].Option : null;

	/// <summary>
	/// Gets the step of an event's that a sequence is among, or null if it isn't the steps of an event.
	/// </summary>
	internal static EventStepRef? Create(StepSequence sequence, int step, int? option = null) => sequence.Source switch
	{
		EventSteps steps => new EventStepRef(steps.Event, null, step, option),
		DirectedSteps directed => new EventStepRef(directed.Event, directed.DirectStep, step, option),
		_ => null,
	};

	internal EventStepRefRecord CreateRecord() => new(Event.Id, Directed, Step, Option);
}

/// <summary>
/// The saved form of an <see cref="EventStepRef"/>.
/// </summary>
public sealed record EventStepRefRecord(string Event, int? Directed, int Step, int? Option = null)
{
	/// <summary>
	/// Loads it, throwing the exception given when it isn't a step (or option) the event has.
	/// </summary>
	internal EventStepRef Load(WorldLoader loader, Func<Exception> invalid)
	{
		var gameEvent = loader.GameData.Schedules.Events.FirstOrDefault(x => x.Id == Event) ?? throw new SaveLoadException(OurResources.SaveDataNotFound.FormatCurrentCulture("event", Event));
		if (Directed is { } directed && (directed < 0 || directed >= gameEvent.Source.Steps.Count || gameEvent.Source.Steps[directed].Kind != StepKind.Direct))
			throw invalid();
		var reference = new EventStepRef(gameEvent, Directed, Step, Option);
		if (Step < 0 || Step >= reference.Source.Steps.Count || (Option is { } option && (option < 0 || option >= reference.Source.GetOptions(Step).Count)))
			throw invalid();
		return reference;
	}
}

/// <summary>
/// What an event's story is telling the player now: the sequence telling it, the paragraph before (if any), the narration
/// they're being told (or null while they're choosing), the options they're choosing from (or none while they're being
/// told narration), and the step it's on.
/// </summary>
public sealed record EventStory(StepSequence Sequence, EventStoryParagraph? Previous, EventStoryParagraph? Current, IReadOnlyList<StepOption> Options, EventStepRef? Step);

/// <summary>
/// A paragraph of an event's story: its text, and what kind of paragraph it is.
/// </summary>
public sealed record EventStoryParagraph(string Text, EventStoryKind Kind, IReadOnlyList<TextPart>? Parts = null)
{
	public bool Equals(EventStoryParagraph? other) => other is not null && Text == other.Text && Kind == other.Kind && TextPart.AreSame(Parts, other.Parts);

	public override int GetHashCode() => HashCode.Combine(Text, Kind);
}

/// <summary>
/// What kind of paragraph of an event's story something is.
/// </summary>
public enum EventStoryKind
{
	/// <summary>
	/// Narration.
	/// </summary>
	Narration,

	/// <summary>
	/// The player character's thoughts.
	/// </summary>
	Thought,

	/// <summary>
	/// An option the player chose, by its title.
	/// </summary>
	Choice,
}
