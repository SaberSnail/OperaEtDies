using GoldenAnvil.Utility;

namespace OperaEtDies.Data;

/// <summary>
/// The shape of the game's calendar and the names of its parts. A year is made of seasons,
/// each season of weeks, and each week of days. A day always has 24 hours of 60 minutes.
/// </summary>
public sealed class CalendarSettings : IValidatedData
{
	/// <summary>
	/// Where the year's number goes in <see cref="YearFormat"/>.
	/// </summary>
	public const string YearPlaceholder = "{year}";

	/// <summary>
	/// The days of the week, in order.
	/// </summary>
	public required IReadOnlyList<CalendarDay> Days { get; init; }

	/// <summary>
	/// The weeks of each season, in order, such as early, mid, and late. A week's title is shown with its season's
	/// title, as in "Early Spring".
	/// </summary>
	public required IReadOnlyList<CalendarWeek> Weeks { get; init; }

	/// <summary>
	/// The seasons of the year, in order.
	/// </summary>
	public required IReadOnlyList<CalendarSeason> Seasons { get; init; }

	/// <summary>
	/// The parts of the day, in order of the hour they start at. Each lasts until the next one starts, and the last lasts
	/// until the first one starts the next day.
	/// </summary>
	public required IReadOnlyList<CalendarDayPart> DayParts { get; init; }

	/// <summary>
	/// The days of the year that have their own name, such as festivals.
	/// </summary>
	public IReadOnlyList<CalendarSpecialDay> SpecialDays { get; init; } = [];

	/// <summary>
	/// The skies over the day, such as dawn and night, each starting a time before or after sunrise or sunset and lasting
	/// until the next one starts. Portrait layers can be drawn only under some of them.
	/// </summary>
	public IReadOnlyList<CalendarSky> Skies { get; init; } = [];

	/// <summary>
	/// The hour the sun rises, from 0 to 23.
	/// </summary>
	public int Sunrise { get; init; } = CalendarSection.DefaultSunrise;

	/// <summary>
	/// The hour the sun sets, after <see cref="Sunrise"/> and up to 24.
	/// </summary>
	public int Sunset { get; init; } = CalendarSection.DefaultSunset;

	/// <summary>
	/// The year a new game starts in.
	/// </summary>
	public required int StartYear { get; init; }

	/// <summary>
	/// The id of the season a new game starts in, or null for a random one.
	/// </summary>
	public string? StartSeason { get; init; }

	/// <summary>
	/// The id of the week of the season a new game starts in, or null for a random one.
	/// </summary>
	public string? StartWeek { get; init; }

	/// <summary>
	/// How a year is shown, with "{year}" where its number goes, such as "{year} CR".
	/// </summary>
	public required string YearFormat { get; init; }

	public IEnumerable<string> Validate()
	{
		var errors = new List<string>();
		errors.AddRange(DataValidation.ValidateIdentifiedItems("days", Days, x => x.Id, x => x.Title));
		errors.AddRange(DataValidation.ValidateIdentifiedItems("weeks", Weeks, x => x.Id, x => x.Title));
		errors.AddRange(DataValidation.ValidateIdentifiedItems("seasons", Seasons, x => x.Id, x => x.Title));
		errors.AddRange(DataValidation.ValidateIdentifiedItems("dayParts", DayParts, x => x.Id, x => x.Title));
		errors.AddRange(ValidateDayParts());
		if (SpecialDays.Count != 0)
		{
			errors.AddRange(DataValidation.ValidateIdentifiedItems("specialDays", SpecialDays, x => x.Id, x => x.Title));
			errors.AddRange(SpecialDays.OfType<CalendarSpecialDay>().SelectMany(ValidateSpecialDay));
		}
		if (Skies.Count != 0)
		{
			errors.AddRange(DataValidation.ValidateIdentifiedItems("skies", Skies, x => x.Id, null));
			errors.AddRange(ValidateSkies());
		}
		if (Sunrise < 0 || Sunrise >= 24 || Sunset <= Sunrise || Sunset > 24)
			errors.Add(OurResources.CalendarSunTimesInvalid.FormatCurrentCulture(Sunrise, Sunset));
		if (StartYear < 1)
			errors.Add(OurResources.DataNumberTooSmall.FormatCurrentCulture("startYear", StartYear, 1));
		if (StartSeason is not null && !Seasons.Any(x => x?.Id == StartSeason))
			errors.Add(OurResources.DataIdUnknown.FormatCurrentCulture("startSeason", StartSeason, "seasons"));
		if (StartWeek is not null && !Weeks.Any(x => x?.Id == StartWeek))
			errors.Add(OurResources.DataIdUnknown.FormatCurrentCulture("startWeek", StartWeek, "weeks"));
		if (string.IsNullOrWhiteSpace(YearFormat) || !YearFormat.Contains(YearPlaceholder, StringComparison.Ordinal))
			errors.Add(OurResources.CalendarYearFormatInvalid.FormatCurrentCulture(YearPlaceholder));
		return errors;
	}

	private IEnumerable<string> ValidateDayParts()
	{
		var previousStart = -1;
		foreach (var dayPart in DayParts.OfType<CalendarDayPart>())
		{
			if (dayPart.Start <= previousStart || dayPart.Start >= 24)
				yield return OurResources.CalendarDayPartStartOutOfOrder.FormatCurrentCulture(dayPart.Id, dayPart.Start);
			if (dayPart.Announcement is not null && string.IsNullOrWhiteSpace(dayPart.Announcement.Text))
				yield return OurResources.DataValueMissing.FormatCurrentCulture($"dayParts[{dayPart.Id}].announcement");
			previousStart = Math.Max(previousStart, dayPart.Start);
		}
	}

	/// <summary>
	/// Gets the minute of the day a sky starts at, from 0 to one less than the minutes in a day.
	/// </summary>
	public int GetSkyStart(CalendarSky sky)
	{
		ArgumentNullException.ThrowIfNull(sky);
		const int minutesInDay = 24 * 60;
		var anchor = (sky.From == CalendarSkyAnchor.Sunset ? Sunset : Sunrise) * 60;
		return (((anchor + sky.Minutes) % minutesInDay) + minutesInDay) % minutesInDay;
	}

	private IEnumerable<string> ValidateSkies()
	{
		// Two skies starting at the same minute would leave one of them never shown.
		var starts = new Dictionary<int, string>();
		foreach (var sky in Skies.OfType<CalendarSky>().Where(x => !string.IsNullOrWhiteSpace(x.Id)))
		{
			if (Math.Abs(sky.Minutes) >= 24 * 60)
				yield return OurResources.CalendarSkyMinutesOutOfRange.FormatCurrentCulture(sky.Id, sky.Minutes);
			else if (!starts.TryAdd(GetSkyStart(sky), sky.Id))
				yield return OurResources.CalendarSkySameStart.FormatCurrentCulture(sky.Id, starts[GetSkyStart(sky)]);
		}
	}

	private IEnumerable<string> ValidateSpecialDay(CalendarSpecialDay specialDay)
	{
		if (!Seasons.Any(x => x?.Id == specialDay.Season))
			yield return OurResources.CalendarSpecialDayUnknownPart.FormatCurrentCulture(specialDay.Id, "season", specialDay.Season, "seasons");
		if (!Weeks.Any(x => x?.Id == specialDay.Week))
			yield return OurResources.CalendarSpecialDayUnknownPart.FormatCurrentCulture(specialDay.Id, "week", specialDay.Week, "weeks");
		if (!Days.Any(x => x?.Id == specialDay.Day))
			yield return OurResources.CalendarSpecialDayUnknownPart.FormatCurrentCulture(specialDay.Id, "day", specialDay.Day, "days");
	}
}

/// <summary>
/// A day of the week.
/// </summary>
public sealed class CalendarDay : IIdentified
{
	public required string Id { get; init; }

	public required string Title { get; init; }
}

/// <summary>
/// A week of each season, such as the early weeks.
/// </summary>
public sealed class CalendarWeek : IIdentified
{
	public required string Id { get; init; }

	public required string Title { get; init; }
}

/// <summary>
/// A season of the year.
/// </summary>
public sealed class CalendarSeason : IIdentified
{
	public required string Id { get; init; }

	public required string Title { get; init; }
}

/// <summary>
/// A part of the day, such as morning, which lasts until the next part starts.
/// </summary>
public sealed class CalendarDayPart : IIdentified
{
	public required string Id { get; init; }

	public required string Title { get; init; }

	/// <summary>
	/// The hour the part of the day starts at, from 0 to 23.
	/// </summary>
	public required int Start { get; init; }

	/// <summary>
	/// What the player notices when the part of the day starts while they wait, such as a bell ringing, or null to say
	/// only which part of the day it is.
	/// </summary>
	public LongText? Announcement { get; init; }

	/// <summary>
	/// How many steps more common (or, when negative, less common) it is for someone to come by during this part of the
	/// day, which decides how comfortable someone alone is with how covered they are.
	/// </summary>
	public int TrafficSteps { get; init; }
}

/// <summary>
/// A sky over part of the day, such as dawn, which lasts until the next sky starts.
/// </summary>
public sealed class CalendarSky : IIdentified
{
	public required string Id { get; init; }

	/// <summary>
	/// Whether the sky starts from sunrise or sunset.
	/// </summary>
	public required CalendarSkyAnchor From { get; init; }

	/// <summary>
	/// How many minutes after (or, when negative, before) sunrise or sunset the sky starts.
	/// </summary>
	public int Minutes { get; init; }
}

/// <summary>
/// What a sky's start is measured from.
/// </summary>
public enum CalendarSkyAnchor
{
	Sunrise,
	Sunset,
}

/// <summary>
/// A day of the year that has its own name, such as a festival. It falls on the same day every year.
/// </summary>
public sealed class CalendarSpecialDay : IIdentified
{
	public required string Id { get; init; }

	public required string Title { get; init; }

	/// <summary>
	/// The id of the season it's in.
	/// </summary>
	public required string Season { get; init; }

	/// <summary>
	/// The id of the week of the season it's in.
	/// </summary>
	public required string Week { get; init; }

	/// <summary>
	/// The id of the day of the week it's on.
	/// </summary>
	public required string Day { get; init; }
}

/// <summary>
/// The calendar section of the data: the calendar's settings other than its lists.
/// </summary>
public sealed class CalendarSection
{
	public const int DefaultSunrise = 6;

	public const int DefaultSunset = 18;

	/// <summary>
	/// The hour the sun rises, from 0 to 23.
	/// </summary>
	public int Sunrise { get; init; } = DefaultSunrise;

	/// <summary>
	/// The hour the sun sets, after sunrise and up to 24.
	/// </summary>
	public int Sunset { get; init; } = DefaultSunset;

	/// <summary>
	/// The year a new game starts in.
	/// </summary>
	public required int StartYear { get; init; }

	/// <summary>
	/// The id of the season a new game starts in, or null for a random one.
	/// </summary>
	public string? StartSeason { get; init; }

	/// <summary>
	/// The id of the week of the season a new game starts in, or null for a random one.
	/// </summary>
	public string? StartWeek { get; init; }

	/// <summary>
	/// How a year is shown, with "{year}" where its number goes.
	/// </summary>
	public required string YearFormat { get; init; }
}
