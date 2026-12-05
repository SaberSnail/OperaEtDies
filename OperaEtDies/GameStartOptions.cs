using System.Globalization;
using GoldenAnvil.Utility.Calendar;
using OperaEtDies.Data;
using OperaEtDies.GameState;

namespace OperaEtDies;

/// <summary>
/// The command line options that set up a new game for testing: skipping the tutorial, passing events, setting flags and
/// values, running the world until a time, and firing events. They're building blocks that work for any event, applied
/// in that order once the world is created, to each new game and to each village of the village report.
/// </summary>
public sealed class GameStartOptions
{
	/// <summary>
	/// The command line argument that starts a new game at once, with a random player, skipping the main menu and
	/// creating a character.
	/// </summary>
	public const string NewGameArgument = "--new-game";

	/// <summary>
	/// The command line argument, followed by a number, for the random seed of a new game. The village report uses it for
	/// its first village.
	/// </summary>
	public const string SeedArgument = "--seed";

	/// <summary>
	/// The command line argument that starts new games with the tutorial skipped.
	/// </summary>
	public const string SkipTutorialArgument = "--skip-tutorial";

	/// <summary>
	/// The command line argument, followed by an event's id, that passes the event as skipping the tutorial does. It can be
	/// given more than once.
	/// </summary>
	public const string PassArgument = "--pass";

	/// <summary>
	/// The command line argument, followed by "target.property" or "target.property=value", that sets a flag or value. It
	/// can be given more than once.
	/// </summary>
	public const string SetArgument = "--set";

	/// <summary>
	/// The command line argument, followed by "day@time", that runs the world with no one playing until then.
	/// </summary>
	public const string AdvanceArgument = "--advance";

	/// <summary>
	/// The command line argument, followed by an event's id, that fires the event at once. It can be given more than once.
	/// </summary>
	public const string FireArgument = "--fire";

	/// <summary>
	/// The target of <see cref="SetArgument"/> for the world's properties.
	/// </summary>
	public const string WorldTarget = "world";

	/// <summary>
	/// The target of <see cref="SetArgument"/> for the player's properties.
	/// </summary>
	public const string PlayerTarget = "player";

	/// <summary>
	/// Reads the start options from the command line. Returns null and an error if one is invalid.
	/// </summary>
	public static GameStartOptions? Parse(IReadOnlyList<string> args, out string? error)
	{
		ArgumentNullException.ThrowIfNull(args);
		string? problem = null;
		var (isNewGame, isTutorialSkipped) = (false, false);
		int? seed = null;
		StartTime? advance = null;
		var (pass, set, fire) = (new List<string>(), new List<StartSet>(), new List<string>());
		for (var index = 0; index < args.Count && problem is null; index++)
		{
			var argument = args[index];
			string? GetValue(string description)
			{
				index++;
				if (index < args.Count && !string.IsNullOrWhiteSpace(args[index]))
					return args[index];
				problem = $"{argument} must be followed by {description}.";
				return null;
			}

			if (Is(argument, NewGameArgument))
			{
				isNewGame = true;
			}
			else if (Is(argument, SkipTutorialArgument))
			{
				isTutorialSkipped = true;
			}
			else if (Is(argument, SeedArgument))
			{
				if (GetValue("a whole number") is { } text)
				{
					if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
						seed = number;
					else
						problem = $"{SeedArgument} must be followed by a whole number.";
				}
			}
			else if (Is(argument, PassArgument))
			{
				if (GetValue("an event's id") is { } id)
					pass.Add(id);
			}
			else if (Is(argument, FireArgument))
			{
				if (GetValue("an event's id") is { } id)
					fire.Add(id);
			}
			else if (Is(argument, SetArgument))
			{
				if (GetValue("target.property or target.property=value") is { } text)
				{
					if (StartSet.Parse(text) is { } parsed)
						set.Add(parsed);
					else
						problem = $"{SetArgument} must be followed by target.property or target.property=value, not \"{text}\".";
				}
			}
			else if (Is(argument, AdvanceArgument))
			{
				if (GetValue("day@time") is { } text)
				{
					if (StartTime.Parse(text) is { } time)
						advance = time;
					else
						problem = $"{AdvanceArgument} must be followed by day@time, such as 7@11:00 or day_sevenday@11:00, not \"{text}\".";
				}
			}
		}

		error = problem;
		return problem is not null ? null : new GameStartOptions
		{
			IsNewGame = isNewGame, Seed = seed, IsTutorialSkipped = isTutorialSkipped, Pass = pass, Set = set, Advance = advance, Fire = fire,
		};
	}

	/// <summary>
	/// Whether to start a new game at once, with a random player.
	/// </summary>
	public bool IsNewGame { get; init; }

	/// <summary>
	/// The random seed for a new game, or null for a random one.
	/// </summary>
	public int? Seed { get; init; }

	/// <summary>
	/// Whether new games start with the tutorial skipped.
	/// </summary>
	public bool IsTutorialSkipped { get; init; }

	/// <summary>
	/// The ids of the events to pass, in order.
	/// </summary>
	public IReadOnlyList<string> Pass { get; init; } = [];

	/// <summary>
	/// The flags and values to set, in order.
	/// </summary>
	public IReadOnlyList<StartSet> Set { get; init; } = [];

	/// <summary>
	/// When to run the world until, with no one playing, or null to start when the player wakes.
	/// </summary>
	public StartTime? Advance { get; init; }

	/// <summary>
	/// The ids of the events to fire, in order.
	/// </summary>
	public IReadOnlyList<string> Fire { get; init; } = [];

	/// <summary>
	/// Whether any of the options change the world once it's created.
	/// </summary>
	public bool ChangesWorld => IsTutorialSkipped || Pass.Count != 0 || Set.Count != 0 || Advance is not null || Fire.Count != 0;

	/// <summary>
	/// Applies the options to a newly created world, in order: skipping the tutorial, passing events, setting flags and
	/// values, running the world until a time, and firing events. Each goes through the same code as play, and events are
	/// checked after each. Returns the problems found, such as an event id that isn't in the data; the rest of the options
	/// are still applied.
	/// </summary>
	public IReadOnlyList<string> Apply(GameWorld world)
	{
		ArgumentNullException.ThrowIfNull(world);
		var errors = new List<string>();
		var events = world.GameData.Schedules.Events;
		GameEvent? FindEvent(string argument, string id)
		{
			var found = events.FirstOrDefault(x => x.Id == id);
			if (found is null)
				errors.Add($"{argument} {id}: there's no event with that id.");
			return found;
		}

		if (IsTutorialSkipped)
			world.SkipTutorial();

		world.PassEvents(Pass.Select(id => FindEvent(PassArgument, id)).OfType<GameEvent>().ToList());

		foreach (var set in Set)
		{
			if (set.Apply(world) is { } error)
				errors.Add($"{SetArgument} {set}: {error}");
		}

		if (Advance is { } advance)
		{
			if (advance.GetTime(world) is not { } time)
				errors.Add($"{AdvanceArgument} {advance}: there's no day with the id \"{advance.Day}\".");
			else if (time <= world.Time)
				errors.Add($"{AdvanceArgument} {advance}: the game is already past then.");
			else
				AdvanceTo(world, time);
		}

		foreach (var id in Fire)
		{
			if (FindEvent(FireArgument, id) is { } gameEvent && !world.FireEvent(gameEvent))
				errors.Add($"{FireArgument} {id}: it's already running, or its roles can't all be filled.");
		}

		return errors;
	}

	/// <summary>
	/// Runs the world until a time with no one playing, the player living their day like everyone else. Unless the tutorial
	/// is skipped, a stand-in player answers its hints, including any being given now, so it can go on meanwhile.
	/// </summary>
	private static void AdvanceTo(GameWorld world, TimePoint time)
	{
		var (wasHeadless, answeredHints) = (world.IsHeadless, world.AnswersHints);
		world.IsHeadless = true;
		world.AnswersHints = !world.State.IsTutorialSkipped;
		if (world.AnswersHints)
			world.AnswerHints();

		world.AdvanceTime(time - world.Time);
		world.AnswersHints = answeredHints;
		world.IsHeadless = wasHeadless;
	}

	private static bool Is(string argument, string option) => string.Equals(argument, option, StringComparison.OrdinalIgnoreCase);

}

/// <summary>
/// A flag or value to set when a game starts: the target (the world, the player, or the person in a part of the cast),
/// the property's id, and the value as text, or null to set a flag.
/// </summary>
public sealed record StartSet(string Target, string Property, string? Value)
{
	/// <summary>
	/// Reads "target.property" or "target.property=value", or returns null if it isn't one.
	/// </summary>
	public static StartSet? Parse(string text)
	{
		var equals = text.IndexOf('=', StringComparison.Ordinal);
		var name = equals < 0 ? text : text[..equals];
		var dot = name.IndexOf('.', StringComparison.Ordinal);
		if (dot <= 0 || dot == name.Length - 1)
			return null;
		return new StartSet(name[..dot], name[(dot + 1)..], equals < 0 ? null : text[(equals + 1)..]);
	}

	/// <summary>
	/// Sets the value in a world, as a "set" step would. Returns what's wrong, or null if it was set.
	/// </summary>
	public string? Apply(GameWorld world)
	{
		ArgumentNullException.ThrowIfNull(world);
		var gameData = world.GameData;
		Person? person = null;
		if (Target == GameStartOptions.PlayerTarget)
			person = world.Player;
		else if (Target != GameStartOptions.WorldTarget && (person = world.GetCast(Target)) is null)
			return gameData.Schedules.Cast.Any(x => x.Id == Target) ? $"no one is in the part \"{Target}\"." : $"\"{Target}\" isn't world, player, or a part in the cast.";

		var property = (person is null ? gameData.WorldProperties : gameData.CharacterProperties).Find(Property);
		if (property is null)
			return $"there's no {(person is null ? "world" : "character")} property \"{Property}\".";
		var (value, error) = ParseValue(property);
		if (error is not null)
			return error;

		if (person is null)
			world.SetPropertyValue(world.State.Properties, property.Id, value);
		else
			world.SetPropertyValue(person, property.Id, value);
		return null;
	}

	public override string ToString() => Value is null ? $"{Target}.{Property}" : $"{Target}.{Property}={Value}";

	private (object? Value, string? Error) ParseValue(CharacterProperty property)
	{
		switch (property.Type)
		{
		case CharacterPropertyType.Flag:
			if (Value is null || bool.TryParse(Value, out _))
				return (Value is null || bool.Parse(Value), null);
			return (null, $"a flag is set to true or false, not \"{Value}\".");
		case CharacterPropertyType.Integer:
			if (int.TryParse(Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
				return (number, null);
			return (null, $"\"{Property}\" needs a whole number.");
		case CharacterPropertyType.ValueList:
			if (property.Values?.FirstOrDefault(x => x.Id == Value) is { } option)
				return (option, null);
			return (null, $"\"{Value}\" isn't a value of \"{Property}\".");
		default:
			return (Value ?? "", null);
		}
	}
}

/// <summary>
/// A time to run a new game until: a day, either the number of the game's day (1 for the first) or the id of a day of
/// the week (the first such day of the game), and the time of day.
/// </summary>
public sealed record StartTime(string Day, int Minutes)
{
	/// <summary>
	/// Reads "day@time", such as "7@11:00" or "day_sevenday@11:00", or returns null if it isn't one.
	/// </summary>
	public static StartTime? Parse(string text)
	{
		var parts = text.Split('@');
		if (parts.Length != 2 || parts[0].Length == 0 || DurationConverter.Parse(parts[1]) is not { Minutes: < 24 * 60 } time)
			return null;
		if (parts[0].All(char.IsAsciiDigit) && (!int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var day) || day < 1))
			return null;
		return new StartTime(parts[0], time.Minutes);
	}

	/// <summary>
	/// Gets the time in a world's game, or null if the day isn't a number or the id of a day of the week.
	/// </summary>
	public TimePoint? GetTime(GameWorld world)
	{
		ArgumentNullException.ThrowIfNull(world);
		var calendar = world.GameData.Calendar;
		var start = world.State.StartTime;
		int dayIndex;
		if (int.TryParse(Day, NumberStyles.None, CultureInfo.InvariantCulture, out var number))
		{
			dayIndex = number - 1;
		}
		else
		{
			dayIndex = Enumerable.Range(0, calendar.DaysInWeek).FirstOrDefault(x => calendar.GetDayOfWeek(calendar.AddMinutes(start, x * 24L * 60)).Id == Day, -1);
			if (dayIndex < 0)
				return null;
		}

		return calendar.AddMinutes(start, (dayIndex * 24L * 60) + Minutes);
	}

	public override string ToString() => $"{Day}@{Minutes / 60}:{Minutes % 60:00}";
}
