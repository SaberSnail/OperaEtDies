# Command Line Options

OperaEtDies.exe accepts these options. Options are matched ignoring case, can come in any order, and anything the game doesn't recognize is ignored. Run the game with `--help` for a short list.

| Option | Does |
|---|---|
| `--help` | Shows the list of options and exits. |
| `--no-mods` | Starts without loading any mods. |
| `--mod <folder>` | Loads the mod in the folder instead of the mods in the mod list. Can be given more than once. |
| `--developer` | Shows extra information and controls for developing the game. |
| `--reset-settings` | Forgets the settings chosen on the settings screen, so the game starts with the defaults. |
| `--new-game` | Starts a new game at once with a random player, skipping the main menu and creating a character. |
| `--seed <number>` | The random seed of a new game, or with `--generate-villages`, of the first village. |
| `--skip-tutorial` | Starts new games with the tutorial skipped. |
| `--pass <event>` | Passes an event in new games, as skipping the tutorial does. Can be given more than once. |
| `--set <target.property[=value]>` | Sets a flag or value in new games, on `world`, `player`, or a part in the cast. Can be given more than once. |
| `--advance <day@time>` | Runs new games with no one playing until a day and time. |
| `--fire <event>` | Fires an event at once in new games. Can be given more than once. |
| `--generate-villages <count>` | Generates villages, writes them to standard output, and exits without showing the game. |
| `--portraits <folder>` | With `--generate-villages`, also saves each person's portrait to the folder as a PNG file. |
| `--portraits-at-work` | With `--generate-villages`, draws everyone's portrait at work in their own workplace, instead of where they start the game. |
| `--portraits-sky <sky>` | With `--generate-villages`, draws everyone's portrait under the sky with this id, instead of the sky at the time. |
| `--through-save` | With `--generate-villages`, saves each village and loads it again before writing it, to check that saving keeps everything. |
| `--simulate-days <days>` | With `--generate-villages`, runs each village for this many days after it's created, writing what people do. |
| `--play-tutorial` | With `--generate-villages`, plays the tutorial with a stand-in player who follows every hint, instead of skipping it. |

If more than one is given, `--help` wins over `--generate-villages`, which wins over starting the game.

## Output from a windowed program

OperaEtDies.exe is a windowed program, not a console program, so anything it writes to standard output only appears if the output is redirected to a file or piped to another program. How to do that depends on the shell:

* **Git Bash:** `>` works as usual.
* **Command Prompt:** `>` works, but Command Prompt doesn't wait for a windowed program, so the prompt comes back while the file is still being written.
* **Windows PowerShell:** `>` doesn't work. PowerShell neither waits for a windowed program nor captures its output, so the file is created but stays empty. Pipe the output to `Out-File` instead, or use `Start-Process` with `-RedirectStandardOutput` (see the examples below).

In every shell, run the program from its own folder as `.\OperaEtDies.exe` (PowerShell) or `./OperaEtDies.exe` (Git Bash), or give its full path. A path starting with `\` points at the root of the drive.

## --help

Writes the list of options to standard output and exits. When the output isn't redirected, the list is also shown in a message box, since there's no console to show it in.

## --no-mods

Loads only the game's own data files, ignoring every mod in the game's mod list and any given with `--mod`. Without it, the mods in the mod list are applied in order, as described in [Mods.md](Mods.md). This also applies to `--generate-villages`.

## --mod

Loads the mod in the given folder instead of the mods in the game's mod list, which is left as it is for the next time. Each `--mod` adds one folder, and the mods are applied in the order they're given. A relative folder is relative to the folder the game was started from. A folder that doesn't exist stops the data from loading, as a missing folder in the mod list does, and a `--mod` with no folder after it is ignored. The Manage Mods screen still shows and changes the mod list, with a note that it isn't loaded this time. This also applies to `--generate-villages`. The [mod editor](ModEditor.md) uses it to run the game with the mod being edited.

```bash
OperaEtDies/bin/Debug/net9.0-windows/OperaEtDies.exe --mod "D:/Mods/My Mod" --developer
```

## --developer

Turns on developer UI. Every piece of developer UI has a solid blue border with a faint blue wash behind it, so it's clearly not part of the game. Currently:

* The main menu shows "Developer Mode" in its bottom-left corner.
* The villagers view shows each family's wealth level, and a button with the name of the family's house that closes the view and goes to the house.
* On the map of the town, which everyone can open from the sidebar, clicking a quarter goes there.
* The toolbar has a button that opens the events sheet, showing the story's state and ways to change it (see [UI.md](UI.md)).
* Each person's character sheet lists their flags and values, with a way to change each.

## --reset-settings

Forgets the settings chosen on the settings screen (the text size, full screen, reducing motion, and how fast time passes), so the game starts with their defaults: text at 100%, in a window, following Windows' setting for animations, and time at the normal speed. It's a way out if a setting makes the game hard to use. The mod list and where the window was are kept.

```powershell
OperaEtDies.exe --reset-settings
```

## Starting a game for testing

`--new-game`, `--seed`, `--skip-tutorial`, `--pass`, `--set`, `--advance`, and `--fire` set up a new game for testing, such as to start partway through the introduction. They're building blocks that work for any event, rather than points in the introduction, and they rebuild the state from the data as it is now, so they keep working as events are written and their steps renumbered (a saved game in the middle of an event doesn't). They apply to every new game started while the game runs (from `--new-game`, or from creating a character), and to each village of `--generate-villages`.

Once the world is created (when the player wakes), they're applied in this order, whatever order they're given in, each going through the same code as play, with events checked after each:

1. `--skip-tutorial` skips the tutorial, as a `skipTutorial` step does.
2. Each `--pass` passes an event, as skipping the tutorial passes a tutorial event: it ends if it's running (without its `finally` steps), and unless it has finished, its `onSkip` steps are carried out and it's marked as finished. It's disarmed as firing it would be, so it doesn't fire later. It works for any event, so passing the lessons before the one being tested reveals the interface they would have. Every `--pass` is applied before any event can fire, so a lesson one of them lets start isn't caught up in passing the others.
3. Each `--set` sets a flag or value, as a `set` step does.
4. `--advance` runs the world until a time with no one playing, the player living their day like everyone else, then hands it to the player. Unless the tutorial is skipped, a stand-in player follows every hint meanwhile (see `--play-tutorial`).
5. Each `--fire` fires an event at once, whatever its trigger and whether it's armed, for the player (or the world, for an event for the world), as long as it isn't running already and its roles can all be filled.

A problem applying one (an event or property that isn't in the data, a value that doesn't fit, a time that's already past) is logged as an error, or written as a `log` record by `--generate-villages`, and the rest are still applied. An option that can't be read (such as `--pass` with no id) is an invalid option: the game logs it and uses none of the start options, and `--generate-villages` exits with code 2.

```bash
OperaEtDies/bin/Debug/net9.0-windows/OperaEtDies.exe --no-mods --developer --new-game --seed 7 --pass event_wake --set world.knightArrived --advance day_sevenday@11:00
```

### --new-game

Starts a new game as soon as the data has loaded, with a random player, without showing the main menu or creating a character. It isn't started if the data has errors. Leaving the game shows the main menu as usual.

### --skip-tutorial

Starts new games with the tutorial skipped, so every part of the interface is shown and tutorial events don't fire.

### --pass

Followed by an event's id. Passes the event (see above).

### --set

Followed by `target.property` or `target.property=value`. The target is `world` (a world property), `player`, or the id of a part in the cast, such as `spouse` or `visitor` (a character property of whoever fills it). A flag is set by its name alone, or to `true` or `false`; an integer takes a whole number; a value list takes the id of one of its values; and a string takes any text.

```bash
--set world.knightArrived --set spouse.noChores=false --set player.takenToKeep=true
```

### --advance

Followed by `day@time`: the day is the number of the game's day (1 is the first, when the game starts) or the id of a day of the week (the first such day of the game), and the time is hours and minutes, such as `7@11:00` or `day_sevenday@11:00`. A time the game has already passed (the world is created when the player wakes) is a problem, and time doesn't pass.

### --fire

Followed by an event's id. Fires the event at once (see above).

## --generate-villages

Loads the data and generates the given number of villages, exactly as a new game does, each with a random player. It writes what was generated to standard output as tab-separated records, writes any data loading errors to standard error, and exits without showing any UI. The count must be a whole number of at least 1. About 500 villages take 5 seconds.

**Exit codes**

| Code | Meaning |
|---|---|
| 0 | The villages were generated. |
| 1 | The game data couldn't be loaded. The errors are written to standard error. |
| 2 | The options are invalid, such as a missing or non-numeric count. The problem is written to standard error. |

**Records**

Each line is one record, and its first field is the record type. The output starts with one header line per record type: the type with `#` in front of it, followed by the names of that type's columns. Check the headers rather than assuming where a column is, since columns get added.

| Type | One record for each |
|---|---|
| `village` | Village: its seed, counts of households, people, businesses, and locations, and its layout: the shape, how many landmarks, paths between quarters, and dead ends there are (and how many dead ends are landmarks), the most exits any quarter has, its map features, how many paths cross the river, and when the game starts (the time, and the id of the season). |
| `household` | Household: its last name, size, wealth, and house. |
| `person` | Person: their family role and work, the location they start the game in (`location`) and the kind of place it is for their portrait (`place`: `home`, `quarter:<quarter kind>`, or `workplace:<profession>`), the ids of the portrait layers drawn for them (`portraitLayers`, separated by spaces), the id of the need they're trying to meet (`goal`, empty if idle), their current task (`task`: `travel`, `busy`, `talk`, `wait`, `follow`, `meet`, `changeClothes`, or `changeBack`, empty if none) and when it ends (`taskEnd`), the index of the step of their goal they're on (`step`, empty if they aren't carrying out steps), while they're leaving its steps, the first steps of the `finally` steps they're carrying out and still to carry out, and the step they'll go on to (`unwinding`: `<step index>,...><step index>`, the number of steps for its end), the other sequences of steps they're in the middle of, on hold or waiting to set off for an appointment (`onHold`: `<need id>@<step index>`, followed by `~Waiting` or `~Due` for one waiting to set off, separated by spaces), the items in each of the bundles their steps took or made (`bundles`: `id=count`, separated by spaces), the places their steps remembered (`remembered`: `name=location`, separated by spaces), the clothes each outfit they changed into replaced (`replacedClothes`: `kind=count`, separated by spaces), how many friends they have (`friends`), how comfortable they are with how covered they are where they are, from 0 to 100 (`comfort`), the clothing slots they aren't covered enough in for that (`uncovered`, separated by spaces, empty if none), the location they're heading for (`destination`, only ever the player's, empty if none), one column for each need in `needs`, holding a level need's level or what's been done of a quota need this day or week (minutes, or runs for a quota measured in runs), plus one column for each character property in Characters.json, holding the value id they start the game with. |
| `business` | Business: its profession, owner, helpers, and location. |
| `clothing` | Piece of clothing: its owner (household and member numbers, as in the `person` record), the id of its clothing, its colors (`name=colorId`, separated by spaces), the outfit it's part of and that outfit's kind (`everyday`, `work`, `night`, or `nothing`), where it is (`worn`, `carried`, or the location it's kept in), its description, and when it can be worn again, if it was put away to be ready later (`readyAt`), with what it's shown doing until then (`delayActivity`). |
| `relationship` | Pair of people: who (the household and member numbers of each, as in the `person` record), their relationship score, whether they're friends, how they're related if they're in the same household (`familyTie`: `spouse`, `elder`, `elderInLaw`, or `other`, empty if they aren't), whether their houses are on the same quarter, and when they last talked (empty if they haven't). |
| `appointment` | Appointment still to keep: the worker and the client (household and member numbers, as in the `person` record), the id of the need and the index of the `ask` step that made it, where (`place`) and when (`time`) it is, whether each has set off for it, whether it has started, and who last said no to starting it (`declinedBy`: `worker`, `client`, or empty) and when (`declinedAt`). |
| `job` | Job still to finish: the worker and the client (household and member numbers, as in the `person` record), the id of the need it's for, where it's done (`place`), and how many minutes it takes in all (`minutes`) and are done (`minutesDone`). |
| `event` | Entry in the event log: something the player saw happen where they were (since no one plays, the player lives their day like everyone else). When, what (`kind`: `arrived`, `left`, `busy`, `idle`, `changingClothes`, `talking`, `waiting`, `meeting`, `following`, `failed`, `gaveUpWaiting`, or `neverCame`), who it happened to and anyone else it involved (household and member numbers, as in the `person` record), where, the place they came from or went to (`place`), the id of the need and the index of the step they started or that failed, why a step failed (`cause`, as in the `failure` record), and the entry's text as the game shows it. Only the most recent 500 are kept. |
| `sighting` | Last time someone saw (or heard about) another person in the last `sightingHours` hours (from `schedules`): who saw whom (household and member numbers, as in the `person` record), where and when, what the person was doing (`activity`: `none`, `idle`, `busy`, `walking`, `left`, or `talking`), the id of the need they were busy with and what they were shown doing (`doing`), the next place on their way when walking or leaving (`destination`), and who told them about it if they didn't see it themselves (`source`, as `household-member`). If the person seen was asked what they were doing, it also has the id of the need they said was their goal (`toldGoal`, `idle` if none), where they said their walk ended (`toldDestination`), and what they said they were doing for it (`toldDoing`). For `talking`, it has who they were talking with (`with`, as `household-member`). |
| `location` | Quarter, house, and business location: its template, its connections, whether it's a landmark, and for a quarter, its position and size on the map, and the map features it borders, each with its direction. |
| `exit` | Direction of each path between quarters: where it starts and ends, its compass direction, what the path is called, and whether it crosses the river. Each path has two, one for each end. |
| `feature` | Map feature, such as the river or a forest: its type, its position and size on the map, and how many quarters border it. |
| `eventRun` | Event running: its id, who it's for (`household-member`, or empty for the world), its roles (`name=household-member`, separated by spaces), its group roles (`name=household-member,household-member`, separated by spaces), when it fired, the index of the step it's on, whether it's the current steps of the one it's for, when its `gate` step's delay or timeout ends, the indexes of the `hint` steps being given, and the steps its `direct` steps gave roles (`household-member:event/step@step`). |
| `eventStatus` | Event that has fired or been passed: whether it fired and finished, who it fired for (for one that fires once for each person), and for one that fires again, when it last fired for each subject (`household-member` or `world`, then `@` and the time, and `!` if its trigger has stopped being met since). |
| `interface` | Village (one record): whether the tutorial was skipped (it always is, since no one plays), whether every part of the interface was revealed, and the ids of the parts events revealed. |
| `property` | Location or world property with a value: whose it is (`world` or `location`, with the location's id), the property's id, and its value. |
| `eventStep` | Something that happened to an event, written as it happens, from when the world is created: when, what (`kind`: `fired`, `step` when its steps or the steps it gave someone reach a step, `ended`, `failed` when its steps were given up after a step failed, `skipped` when skipping or passing ended it, or `passed` when it was passed and its `onSkip` steps carried out), the event's id, who it's for (`subject`, as `household-member`, empty for the world), and for a step, who's carrying it out (`person`, empty for the event's own track), the index of the `direct` step that gave them the steps (`directed`, empty for the event's own steps), the step's index, and its kind (`stepKind`). Together they're a timeline of events, for tuning their pacing. |
| `activity` | Task someone starts while `--simulate-days` runs: when (the time, and the id of the day of the week), who (their household and member numbers, as in the `person` record), the id of the need they're trying to meet (empty if idle), the index of the step of it they're on (`step`, empty if none), the task (`travel`, `retreat` (heading home to cover up), `busy`, `talk`, `wait`, `follow`, `meet`, `privacy` (waiting for others to leave before changing), `changeClothes`, `changeBack`, `coverUp` and `coverUpBack` (changing into or out of an outfit to cover up), `startWork`, or `stopWork`), how many minutes it takes, where they are, and for `travel`, where they're going. |
| `failure` | Step that fails while `--simulate-days` runs: when, who (their household and member numbers, as in the `person` record), the id of the need (or event), the index of the step and its kind, why it failed (`cause`: `no`, `nobody`, `unreachable`, `missing`, `left`, `interrupted`, `hours`, `noShow`, or `noOption`), and where they are. |
| `log` | Warning or error logged while loading or generating, such as a location template being used twice. |


Everything is written as of the time the game starts, when the player wakes up, or after the start options and `--simulate-days` if they're given. Each village starts with the tutorial skipped, since its events wait for the player to use the interface, so story events still run, unless `--play-tutorial` is given. The start options (see above) are applied to each village before it's simulated.

## --seed

Sets the random seed of a new game (the player, the village, and the game's random numbers), so a test can be repeated. With `--generate-villages`, it sets the random seed of the first village generated instead. Village `i` (counting from 0) uses the seed plus `i`, so any village can be generated again from the `seed` column of its `village` record: `--generate-villages 1 --seed <that seed>`. The seed must be a whole number. Without it, the first seed is random.

## --portraits

With `--generate-villages`, draws each person's portrait at its full size and saves it in the given folder as `<village>-<household>-<member>.png`, using the numbers from the `person` record. Each person is drawn where they start the game, unless `--portraits-at-work` is given. The folder is created if it doesn't exist, and existing files with the same names are replaced. Without Portraits.json in the data, nothing is saved. A missing folder name is an invalid option (exit code 2).

## --portraits-at-work

With `--generate-villages`, draws everyone at work in their own workplace instead of where they start the game: in their business's place, or at home for those who work from home, with the at work property set to working. This shows each profession's portrait art. It changes the portraits saved by `--portraits` and the `portraitLayers` column of the `person` records, but not the other columns.

## --portraits-sky

With `--generate-villages`, draws everyone's portrait under the sky with the given id (from the calendar's `skies`), such as `sky_night`, instead of the sky at the time, to see how the portraits look at another time of day. It changes the portraits saved by `--portraits` and the `portraitLayers` column of the `person` records, but not the other columns. An id that isn't a sky draws no sky. A missing id is an invalid option (exit code 2).

## --simulate-days

With `--generate-villages`, runs each village for the given number of days after it's created, with the player deciding what to do like everyone else, and writes an `activity` record each time someone starts walking a path or spending time somewhere. The other records are written once it's done. The number must be a whole number of at least 0, and 0 runs nothing. Each day of 50 villages takes about a second. With `--through-save`, the village is saved and loaded after it runs.

## --play-tutorial

With `--generate-villages`, plays the tutorial instead of skipping it, with a stand-in player who follows each hint at once: whenever an event gives the player a hint, the parts of the interface it's about are reported as used, so a `gate` waiting for them passes. Everything else the player does, they do as everyone else does, so a gate waiting for a state (such as water fetched today) passes once their own needs get it done. A hint the player doesn't close about a need or chore asks them to click it, so the stand-in starts it. A hint whose text names a quarter, or about Head there for someone, has the stand-in make that quarter, or that person's home, their destination, and a hint about the way then has them walk there, giving up the steps they're in the middle of and waiting there a while. The stand-in does these at once, stopping what they're doing, unless an event's steps are keeping them busy, in which case they do them once those let them go. A need or chore is only started if it can be started then, and an event cutting in puts the player's steps on hold, as it would for a player, rather than making them fail. A hint the player closes is closed at once. A hint about a part of the interface that hasn't been revealed yet, which a player couldn't see, is written as a warning in a `log` record. Narration goes on by itself, and choices are chosen by frequency, as for story events, except that the stand-in never chooses an option that skips the tutorial. The `eventStep` records show how far the tutorial gets and how long each part takes, and an `eventRun` record shows where it's stuck, if it is.

```bash
OperaEtDies/bin/Debug/net9.0-windows/OperaEtDies.exe --no-mods --generate-villages 20 --seed 0 --play-tutorial --simulate-days 2 > tutorial.tsv
awk -F'\t' '$1=="eventStep" && $4!="step"' tutorial.tsv
```

## --through-save

With `--generate-villages`, saves each village as a saved game would be (in memory, not to a file), loads it again, and writes the loaded village instead of the generated one. Everything a save keeps is written from the loaded village. The `wealth` and `fortune` columns of the `household` records and the `shape` column of the `village` record only exist while a village is generated, so they always come from the generated village. Saving and loading keep everything the report shows if the output is the same with and without this option. A village that fails to load is written as a `log` record with the reason, in place of its other records.

## Examples

Each example generates 500 villages without mods, starting from seed 0, and saves them to `villages.tsv`.

**Git Bash**, from the folder holding the solution, after building:

```bash
dotnet build -v q -nologo
OperaEtDies/bin/Debug/net9.0-windows/OperaEtDies.exe --no-mods --generate-villages 500 --seed 0 > villages.tsv
```

**Command Prompt**, from the same folder. The path needs backslashes, and the file is finished a few seconds after the prompt returns:

```bat
OperaEtDies\bin\Debug\net9.0-windows\OperaEtDies.exe --no-mods --generate-villages 500 --seed 0 > villages.tsv
```

**Windows PowerShell**, from the folder holding OperaEtDies.exe, piping the output to a file:

```powershell
.\OperaEtDies.exe --no-mods --generate-villages 500 --seed 0 | Out-File -Encoding utf8 villages.tsv
```

In Windows PowerShell, `-Encoding utf8` starts the file with a byte order mark, which can trip up tools that read the first column of the first line. `Start-Process` saves the output exactly as the game writes it:

```powershell
Start-Process .\OperaEtDies.exe -ArgumentList '--no-mods --generate-villages 500 --seed 0' -Wait -NoNewWindow -RedirectStandardOutput villages.tsv
```

To check the exit code after `Start-Process`, add `-PassThru` and read the `ExitCode` of the process it returns.

**Reproducing one village** whose `village` record has seed 1234:

```bash
OperaEtDies/bin/Debug/net9.0-windows/OperaEtDies.exe --no-mods --generate-villages 1 --seed 1234 > village.tsv
```

**Saving portraits** of everyone in one village to a `portraits` folder:

```bash
OperaEtDies/bin/Debug/net9.0-windows/OperaEtDies.exe --no-mods --generate-villages 1 --seed 1234 --portraits portraits > village.tsv
```

**Saving portraits at work**, to see everyone's profession art:

```bash
OperaEtDies/bin/Debug/net9.0-windows/OperaEtDies.exe --no-mods --generate-villages 1 --seed 1234 --portraits portraits --portraits-at-work > village.tsv
```

**Seeing a week of village life**, with when everyone goes to bed:

```bash
OperaEtDies/bin/Debug/net9.0-windows/OperaEtDies.exe --no-mods --generate-villages 50 --seed 0 --simulate-days 7 > week.tsv
awk -F'\t' '$1=="activity" && $8=="busy" && $7=="need_fatigue"{split($3,a,", "); split(a[4],t,":"); print t[1]}' week.tsv | sort -n | uniq -c
```

**Checking saving and loading**, by comparing the report with and without `--through-save`:

```bash
OperaEtDies/bin/Debug/net9.0-windows/OperaEtDies.exe --no-mods --generate-villages 500 --seed 0 > villages.tsv
OperaEtDies/bin/Debug/net9.0-windows/OperaEtDies.exe --no-mods --generate-villages 500 --seed 0 --through-save > saved.tsv
cmp villages.tsv saved.tsv
```

**Seeing the options** from PowerShell (in a message box if you leave off the pipe):

```powershell
.\OperaEtDies.exe --help | Out-String
```
