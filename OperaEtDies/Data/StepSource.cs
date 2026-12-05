using System.Text.Json.Serialization;

namespace OperaEtDies.Data;

/// <summary>
/// Steps a sequence runs through, laid out in the order they're carried out (see <see cref="StepLayout"/>): a need's, an
/// event's, or the steps a "direct" step gives one of an event's roles.
/// </summary>
public abstract class StepSource
{
	/// <summary>
	/// Every step, laid out in the order they're carried out.
	/// </summary>
	[JsonIgnore]
	public IReadOnlyList<Step> Steps => Layout.Steps;

	/// <summary>
	/// The need whose steps they are, or null for an event's steps.
	/// </summary>
	[JsonIgnore]
	public virtual Need? AsNeed => null;

	/// <summary>
	/// The event whose steps they are (or whose "direct" step gives them), or null for a need's steps.
	/// </summary>
	[JsonIgnore]
	public virtual GameEvent? AsEvent => null;

	/// <summary>
	/// What they're called where they're shown to the player.
	/// </summary>
	[JsonIgnore]
	public virtual string Name => OurResources.EventStepsName;

	/// <summary>
	/// Gets what someone carrying out one of the steps (or the steps in general, without one) is shown to be doing.
	/// </summary>
	public virtual string GetActivity(int? step, string? businessProfession = null) =>
		(step is { } index && index >= 0 && index < Steps.Count ? Steps[index].Activity : null) ?? OurResources.EventStepsActivity;

	/// <summary>
	/// Gets the index of the first step a "repeat" step repeats.
	/// </summary>
	public int GetLoopStart(int repeatStep) => Layout.LoopStarts[repeatStep];

	/// <summary>
	/// Gets the step that comes after one: the next, or past the other options of a "choose" step, or the end of the steps
	/// after an appointment's.
	/// </summary>
	public int GetNextStep(int step) => Layout.Next.TryGetValue(step, out var next) ? next : step + 1;

	/// <summary>
	/// Gets the steps of the appointment an "ask" step makes: the first, its "meet" step, and the index after the last, or
	/// null if it makes none.
	/// </summary>
	public (int Start, int Meet, int End)? GetAppointmentSteps(int askStep) => Layout.Appointments.TryGetValue(askStep, out var steps) ? steps : null;

	/// <summary>
	/// Gets the options of a "choose" step, with the index of the first of their steps and the index after the last of them.
	/// </summary>
	public IReadOnlyList<(StepOption Option, int Start, int End)> GetOptions(int chooseStep) => Layout.Options.GetValueOrDefault(chooseStep) ?? [];

	/// <summary>
	/// Whether a step is among some "finally" steps.
	/// </summary>
	public bool IsInFinally(int step) => Layout.IsInFinally(step);

	/// <summary>
	/// Gets the lists of steps with "finally" steps that going from one step to another leaves, innermost first (see
	/// <see cref="StepLayout.GetBlocksLeft"/>).
	/// </summary>
	internal IReadOnlyList<FinallyBlock> GetBlocksLeft(int from, int to) => Layout.GetBlocksLeft(from, to);

	/// <summary>
	/// Gets the list of steps whose "finally" steps start at a step, or null if there's none.
	/// </summary>
	internal FinallyBlock? GetBlockFinallyAt(int finallyStart) => Layout.GetBlockFinallyAt(finallyStart);

	/// <summary>
	/// Whether a step is part of a "choose" step's option or an appointment, which only some runs carry out.
	/// </summary>
	public bool IsOptional(int step) => Layout.Optional.Contains(step);

	/// <summary>
	/// Gets what happens when a step fails for a cause: going on to the next step, giving up, or skipping to a step
	/// (see <see cref="StepLayout.GetFailure"/>).
	/// </summary>
	public (StepFailureKind Kind, int? Target) GetFailure(int step, FailCause cause) => Layout.GetFailure(step, cause);

	/// <summary>
	/// Gets the "choose" step and the option a step is in, the innermost if there are several, or null if it isn't in one.
	/// </summary>
	public (int Choose, int Start)? GetOptionOf(int step) => Layout.GetOption(step);

	/// <summary>
	/// Gets where a step is done: the place of the last "goTo" step carried out before it on the way to it, or null if
	/// there's none.
	/// </summary>
	public SchedulePlace? GetPlaceOf(int step) => Layout.GetPlaceOf(step);

	/// <summary>
	/// The steps laid out.
	/// </summary>
	internal abstract StepLayout Layout { get; }
}

/// <summary>
/// An event's own steps, with its "onFail" and "finally" steps. A "direct" step's steps aren't laid out with them.
/// </summary>
public sealed class EventSteps : StepSource
{
	internal EventSteps(GameEvent gameEvent) => Event = gameEvent;

	public GameEvent Event { get; }

	public override GameEvent? AsEvent => Event;

	internal override StepLayout Layout => m_layout ??= StepLayout.Create(Event.Steps ?? [], Event.StepLists, Event.OnFail, Event.Finally);

	internal void Reset() => m_layout = null;

	private StepLayout? m_layout;
}

/// <summary>
/// The steps a "direct" step of an event gives one of its roles, with the "direct" step's "finally" steps, by the index of
/// the "direct" step among the event's own steps.
/// </summary>
public sealed class DirectedSteps : StepSource
{
	internal DirectedSteps(GameEvent gameEvent, int directStep)
	{
		Event = gameEvent;
		DirectStep = directStep;
	}

	public GameEvent Event { get; }

	/// <summary>
	/// The index of the "direct" step among the event's own steps.
	/// </summary>
	public int DirectStep { get; }

	public override GameEvent? AsEvent => Event;

	internal override StepLayout Layout
	{
		get
		{
			if (m_layout is null)
			{
				var direct = Event.Source.Steps[DirectStep];
				m_layout = StepLayout.Create(direct.Steps ?? [], Event.StepLists, null, direct.Finally);
			}

			return m_layout;
		}
	}

	private StepLayout? m_layout;
}
