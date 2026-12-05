namespace OperaEtDies.Data;

/// <summary>
/// The stable ids of the parts of the interface that events can point hints at, reveal, and wait for the player to use.
/// The interface tags each part with its id, and the data's ids are checked against these when it loads. Some ids are a
/// prefix and the id of a need, such as "need.hunger" for one of the player's needs.
/// </summary>
public static class UiParts
{
	// The toolbar.
	public const string Character = "character";
	public const string Villagers = "villagers";
	public const string Map = "map";
	public const string Wardrobe = "wardrobe";
	public const string Inventory = "inventory";
	public const string Status = "status";
	public const string MainMenu = "mainMenu";

	// The left column.
	public const string Clock = "clock";
	public const string Appointment = "appointment";
	public const string Needs = "needs";
	public const string MiniMap = "miniMap";

	// The center.
	public const string StopTime = "stopTime";
	public const string Examine = "examine";
	public const string Wait = "wait";
	public const string Start = "start";
	public const string Steps = "steps";
	public const string DoForMe = "doForMe";
	public const string Talk = "talk";
	public const string Follow = "follow";
	public const string Paths = "paths";
	public const string Places = "places";

	/// <summary>
	/// The button that keeps going with what the player is doing when they're asked whether to, after each pass of steps
	/// repeated, such as each stretch of work.
	/// </summary>
	public const string KeepGoing = "keepGoing";

	/// <summary>
	/// The exit marked as the way to the player's destination, whichever it is. It's one of the paths or places, and
	/// there's only one while the player has a destination they aren't at.
	/// </summary>
	public const string Way = "way";

	// One person's controls in the center (a hint can point at a particular person's).
	public const string PersonSheet = "personSheet";

	// In a conversation.
	/// <summary>
	/// Asking what the one talked with is doing. Its use names them as the other.
	/// </summary>
	public const string AskDoing = "askDoing";

	/// <summary>
	/// Asking whether the one talked with has seen someone: the person to ask about and the button. Its use names the one
	/// asked about as the other.
	/// </summary>
	public const string AskAbout = "askAbout";

	public const string Chat = "chat";
	public const string EndConversation = "endConversation";

	// In the sheets.
	public const string Outfits = "outfits";

	/// <summary>
	/// The button in the wardrobe that changes into one of the player's outfits of a kind, such as their night clothes
	/// (the first, if they have more than one). Its use is changing into that outfit there.
	/// </summary>
	public const string OutfitEveryday = "outfit.everyday";
	public const string OutfitWork = "outfit.work";
	public const string OutfitNight = "outfit.night";
	public const string OutfitNothing = "outfit.nothing";

	public const string CloseSheet = "closeSheet";

	/// <summary>
	/// The button beside a family in the villagers sheet that makes their home the destination. It's the family's, so a
	/// hint about a person's points at their family's.
	/// </summary>
	public const string HeadThere = "headThere";

	// The right column.
	public const string Work = "work";
	public const string Household = "household";
	public const string Destination = "destination";
	public const string GoTo = "goTo";
	public const string Appointments = "appointments";
	public const string Log = "log";

	/// <summary>
	/// The prefix of the id of one of the player's personal needs in the left column, followed by the need's id.
	/// </summary>
	public const string NeedPrefix = "need.";

	/// <summary>
	/// The prefix of the id of one of the household's chores in Concerns, followed by the need's id.
	/// </summary>
	public const string ChorePrefix = "chore.";

	/// <summary>
	/// The ids that aren't followed by a need's id.
	/// </summary>
	public static IReadOnlyList<string> Fixed { get; } =
	[
		Character, Villagers, Map, Wardrobe, Inventory, Status, MainMenu,
		Clock, Appointment, Needs, MiniMap,
		StopTime, Examine, Wait, Start, Steps, DoForMe, Talk, Follow, Paths, Places, Way, KeepGoing,
		PersonSheet, AskDoing, AskAbout, Chat, EndConversation, Outfits, OutfitEveryday, OutfitWork, OutfitNight, OutfitNothing, CloseSheet, HeadThere,
		Work, Household, Destination, GoTo, Appointments, Log,
	];

	/// <summary>
	/// Whether the interface hides a part until the tutorial reveals it: those tagged with <c>UiPart.Hiding</c>, "Do it for
	/// me" (which the code leaves out), and every need and chore. The rest are always shown, though the number keys of the
	/// paths and places wait for them to be revealed. Keep it in step with them.
	/// </summary>
	public static bool IsHidden(string id) =>
		id.StartsWith(NeedPrefix, StringComparison.Ordinal) || id.StartsWith(ChorePrefix, StringComparison.Ordinal) || s_hidden.Contains(id);

	private static readonly HashSet<string> s_hidden = new(StringComparer.Ordinal)
	{
		Character, Villagers, Map, Wardrobe, Inventory, Status,
		Clock, Appointment, Needs, MiniMap,
		Wait, Start, Steps, DoForMe,
		Work, Household, Destination, Appointments, Log,
	};

	/// <summary>
	/// Gets the id of the button in the wardrobe that changes into one of the player's outfits of a kind.
	/// </summary>
	public static string ForOutfit(OutfitKind kind) => kind switch
	{
		OutfitKind.Work => OutfitWork,
		OutfitKind.Night => OutfitNight,
		OutfitKind.Nothing => OutfitNothing,
		_ => OutfitEveryday,
	};

	/// <summary>
	/// Gets the id of one of the player's personal needs in the left column.
	/// </summary>
	public static string ForNeed(string needId) => NeedPrefix + needId;

	/// <summary>
	/// Gets the id of one of the household's chores in Concerns.
	/// </summary>
	public static string ForChore(string needId) => ChorePrefix + needId;

	/// <summary>
	/// Gets every id there is with the given needs: the fixed ones, and one for each personal need and household chore.
	/// </summary>
	public static IReadOnlySet<string> GetAll(IEnumerable<Need> needs)
	{
		var ids = new HashSet<string>(Fixed, StringComparer.Ordinal);
		foreach (var need in needs)
		{
			if (need.Category == NeedCategory.Personal)
				ids.Add(ForNeed(need.Id));
			else if (need.Category == NeedCategory.Household)
				ids.Add(ForChore(need.Id));
		}

		return ids;
	}
}
