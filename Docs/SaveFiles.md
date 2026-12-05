# Save Files

Saved games are kept in `%LocalAppData%\Golden Anvil\<game title>\Saves`, where any characters in the title that can't be used in a folder name are replaced with `_`. Each save is a separate file, named after the player and the time it was saved, with the extension `.json`. The quick save (F5) is the one exception: it's always `Quick save.json`, replaced by each quick save, and the list of saved games marks it as the quick save. Every `.json` file in the folder is listed when loading a game.

## General Rules

* Files are JSON, written indented. Property names and enum values are camelCase.
* Every property is required unless marked optional, and can't be `null` unless marked optional.
* A **world id** is a whole number of at least 1 that identifies an object in the world. Every object in a save has a different world id. World ids mean nothing on their own.
* Data ids refer to items in the game data, and are compared case-sensitively.
* Saves hold only the source of truth. Anything that can be worked out from the rest (a location's people, a person's home and workplace, house titles, descriptions) is rebuilt from the save and the current game data when it's loaded.
* Any problem stops the save from loading, and the first problem found is reported.

## Save File

| Property | Type | Notes |
|---|---|---|
| `version` | number | The save format version. Must be 12. |
| `gameTitle` | string | The title of the game it was saved from. Must match the loaded game's title. |
| `dataHash` | string | A hash of every file in the data folder, including their paths within it. |
| `modsHash` | string | Optional (defaults to empty). A hash of every file in each mod folder, in order, including their paths within their folders. Empty if the game was saved without mods. |
| `mods` | list of string | The mod folders that were loaded, in order. Not used when loading. |
| `savedAt` | string | When the game was saved, as an ISO 8601 date and time with its offset. Only used to show the save. |
| `playerName` | string | The player's full name. Only used to show the save. |
| `nextId` | number | The world id the next new object will get. Must be greater than every world id in the save. |
| `time` | string | The current time in the game, as written by the game's calendar. Must be a time the calendar can read: a whole number of seconds since the start of year 1, at least 0. |
| `objects` | list of World Object | Every object in the world. Each object's `kind` property says which kind it is. Objects can refer to objects anywhere in the list. |

If either hash doesn't match the loaded data or mods, the player is asked whether to load the save anyway.

There must be exactly one player, everyone must be in exactly one family, and no one can own or help in more than one business. Every two people must have exactly one relationship. An item can be in at most one place: one location's or person's items, or worn.

## World Objects

Every world object has these properties:

| Property | Type | Notes |
|---|---|---|
| `kind` | string | `feature`, `location`, `person`, `family`, `business`, `relationship`, `clothing`, `outfit`, `appointment`, `bundle`, `job`, `eventLog`, `worldState`, or `eventRun`. Must come first. |
| `id` | world id | |

**Feature** (`feature`)

A map feature, such as a river or a forest.

| Property | Type | Notes |
|---|---|---|
| `template` | string | The id of a map feature in `features`. |
| `bounds` | Rect | Where it is on the map. |

**Location** (`location`)

A quarter, house, or business's place.

| Property | Type | Notes |
|---|---|---|
| `type` | string | `quarter`, `house`, or `business`: which list (`quarters`, `houses`, or `businesses`) `template` is from. |
| `template` | string | The id of a quarter, house, or business template. |
| `bounds` | Rect | Optional. For a quarter, where it is on the map. |
| `exits` | list of Exit | The ways out of the location. |
| `surroundings` | list of Surrounding | For a quarter, the map features it borders. |
| `items` | list of world id | Optional. The items kept there, such as what a household keeps at home. Missing or `null` if there are none. Each must be an item. |
| `properties` | Property Values | Optional. The location's values of the location properties. Missing or `null` if none has a value. |
| `hidden` | boolean | Optional. Whether the location is hidden, so no exits lead to it. Missing or `null` when it's as its template starts: hidden for a house whose template is `hidden`, and not hidden otherwise. |

**Exit**

| Property | Type | Notes |
|---|---|---|
| `location` | world id | The location it leads to. |
| `direction` | string | Optional. For a path between quarters, the direction it leads: `north`, `northEast`, `east`, `southEast`, `south`, `southWest`, `west`, or `northWest`. |
| `path` | string | Optional. For a path between quarters, its name. |
| `isCrossing` | boolean | Whether the path crosses the river. |

**Surrounding**

| Property | Type | Notes |
|---|---|---|
| `feature` | world id | The map feature. Must be a feature. |
| `direction` | string | The direction the feature is in from the quarter, as for an exit. |
| `text` | string | The sentence describing it, added to the end of the quarter's medium description. |

**Person** (`person`)

| Property | Type | Notes |
|---|---|---|
| `isPlayer` | boolean | Whether the person is the player. |
| `role` | string | How the person is related to the head of their family: `head`, `spouse`, `child`, `householdElder`, or `member` (a member of a household from the data who isn't its head). |
| `location` | world id | Where the person is. Must be a location. |
| `traits` | object | The person's character property values, keyed by character property id. Written as Property Values. Each key must be the id of a character property. The property with the `atWork` role must have a value. |
| `tasks` | list of Task | The person's tasks, in order: those left for the step of their current sequence they're on (or for being idle), and any change of clothes before it. Can be empty. |
| `taskEnd` | string | Optional. When the first task ends, written the same way as `time`, if the person is doing it. `null` if they aren't doing anything, as for the player while they decide what to do. Ignored when there are no tasks. |
| `needs` | object | The level of each level need, keyed by need id, as of `time`. Each key must be the id of a level need in `needs`, and each level must be from 0 to 100. A level need that isn't listed is at 0. |
| `progress` | object | What's been done of quota needs this day or week (as each need's period says), keyed by need id, as of `time`: the minutes spent on a quota measured in time, or the runs finished of one measured in runs. Each key must be the id of a quota need in `needs`, and each value must be a whole number of at least 0. A quota need that isn't listed has had nothing done of it. |
| `sequences` | list of Sequence | Optional. The sequences of steps the person is in the middle of (other than an event's own steps, which are saved with its Event Run), in the order they were last current, so the last that has set off is the one they're carrying out (whose need is their goal), and the others are on hold, or for appointments, waiting for them to set off. Missing or `null` if there are none. |
| `replacedClothes` | list of Replaced Clothes | Optional. For each outfit the person changed into that replaced clothes they were wearing, the pieces it replaced, which they change back into when they change out of it, and each outfit of nothing at all they changed into, with what it replaced, even if that was nothing. |
| `goalChoice` | Goal Choice | Optional. How the person last chose their goal from their needs. Missing or `null` if their plan was last set some other way, as for the player. |
| `sightings` | list of Sighting | Optional. The last time the person saw each other person, or heard about them, in the last `sightingHours` hours (from `schedules`). Missing or `null` if there are none. At most one for each other person, and none of the person themselves. |
| `talkRequest` | world id | Optional. For the player, someone who asked them to chat and is waiting for an answer, or `null` if no one is. Must be a person. |
| `askRequest` | world id | Optional. For the player, someone who asked them the question of the `ask` step they're on, while they're waiting for an answer, or `null` if no one is. Must be a person. |
| `startRequest` | world id | Optional. For the player, an appointment of theirs whose other one asked whether they're ready to start it, or told them they're ready now, while waiting for an answer, or `null` if there's none. Must be an appointment. |
| `destination` | world id | Optional. For the player, the place they're heading for, chosen by them or by their steps, or `null` if they aren't heading anywhere in particular. Reaching it clears it. Must be a location. |
| `hasNapped` | boolean | Optional (defaults to false). Whether the person has napped since they last slept until rested. |
| `inventory` | list of world id | Optional. The items the person is carrying. Missing or `null` if there are none. Each must be an item. |
| `clothing` | list of world id | Optional. The clothing the person is wearing. Missing or `null` if there is none. Each must be clothing, and no two can take the same clothing slot in the same layer. |
| `cast` | list of string | Optional. The ids of the parts in `cast` the person fills. Missing or `null` if they fill none. No two people can fill the same part. |

**Family** (`family`)

| Property | Type | Notes |
|---|---|---|
| `lastName` | string | The last name of the head of the family. |
| `members` | list of world id | The members, starting with the head. Each must be a person. Must not be empty. |
| `home` | world id | The house the family lives in. Must be a location. |
| `wealthLevel` | string | `veryLow`, `low`, `medium`, or `high`. |
| `template` | string | Optional. The id of the household in `households` the family was made from, or `null` for a family generated with the village. |

**Business** (`business`)

| Property | Type | Notes |
|---|---|---|
| `profession` | string | The id of a profession in `professions`. |
| `owner` | world id | Must be a person. |
| `helpers` | list of world id | Each must be a person. |
| `location` | world id | Optional. The place the business is run from, or `null` if it's run from the owner's home. Must be a location. |

**Relationship** (`relationship`)

How two people get along, which is the same both ways.

| Property | Type | Notes |
|---|---|---|
| `first` | world id | Must be a person. |
| `second` | world id | Must be a person other than `first`. |
| `score` | number | A whole number from 0 to 100. |
| `lastTalked` | string | Optional. When the two last talked, written the same way as `time`, or `null` if they haven't talked since the game started. |
| `lastDeclined` | string | Optional. When the player last turned down a request to chat from the other one, written the same way as `time`, or `null` if they haven't. |

**Appointment** (`appointment`)

A time and place two people agreed to meet, made by an `ask` step with an `appointment`, until it's kept or called off. Whether each has set off for it is in their sequence for it.

| Property | Type | Notes |
|---|---|---|
| `worker` | world id | The one who asked, who carries out the appointment's steps. Must be a person. |
| `client` | world id | The one asked. Must be a person other than `worker`. |
| `need` | string | Optional. The id of the need in `needs` whose `ask` step made it. Has exactly one of `need` and `event`. |
| `event` | string | Optional. The id of the event in `events` whose `ask` step made it. |
| `directed` | number | Optional. With `event`, for an `ask` step among the steps one of its `direct` steps gives a role, the index of that `direct` step among the event's own steps as the engine lays them out. Must be a `direct` step. |
| `step` | number | The index of that `ask` step in its steps. It must make appointments. |
| `place` | world id | Where they meet. Must be a location. |
| `time` | string | When they meet, written the same way as `time`. |
| `isStarted` | boolean | Optional (false). Whether it started, and the worker is carrying out its steps. |
| `declinedBy` | world id | Optional. Who last said no to starting it, if neither has left its place since, or `null` if no one has. Must be `worker` or `client`. |
| `declinedAt` | string | Required with `declinedBy`. When they said no, written the same way as `time`. |

**Job** (`job`)

Work someone took on for someone else, made by an `ask` step with a `job`, until it's done. While it isn't, the worker's steps to `"jobSite"` go to its place, and the time they spend there meeting its need's quota counts toward it. The worker's jobs are worked out from these.

| Property | Type | Notes |
|---|---|---|
| `worker` | world id | The one who asked, who does the work. Must be a person. |
| `client` | world id | The one asked, who it's done for. Must be a person other than `worker`. |
| `need` | string | The id of the need in `needs` it's done for. |
| `place` | world id | Where the work is done. Must be a location. |
| `minutes` | number | At least 1. How many minutes the work takes in all. |
| `minutesDone` | number | At least 0. How many minutes of the work are done. |

**Clothing** (`clothing`)

A piece of clothing, which is an item. Where it is comes from the location or person that has it.

| Property | Type | Notes |
|---|---|---|
| `clothing` | string | The id of an article of clothing in `clothing`. |
| `colors` | object | The id of a color in `clothingColors` for each of the clothing's colors, keyed by color name. Must have exactly the clothing's color names. |
| `owner` | world id | Optional. Who the piece belongs to, or `null` if nobody. Must be a person. |
| `readyAt` | string | Optional. When the piece can be worn again, such as once washing hung out to dry is dry, written the same way as `time`, or `null` if it was never put away to be ready later. |
| `delayActivity` | string | Optional. What the piece is shown doing until `readyAt`, such as "Drying", from the step that put it away, or `null` if it was never put away to be ready later. |

**Bundle** (`bundle`)

Something a step has a person carry until a later step puts it down, which is an item. Where it is comes from the person that has it.

| Property | Type | Notes |
|---|---|---|
| `owner` | world id | The person carrying it. Must be a person. |
| `title` | string | What it's called. |
| `items` | list of world id | Optional. The items it stands for, which are carried with it. Missing or `null` if there are none. Each must be an item. |

**Outfit** (`outfit`)

Clothing a person owns that's worn together.

| Property | Type | Notes |
|---|---|---|
| `owner` | world id | Must be a person. |
| `outfitKind` | string | When it's worn: `everyday`, `work`, `night`, or `nothing`. |
| `template` | string | Optional. The id of the outfit in `outfits` it was made from, or `null` if none. |
| `pieces` | list of world id | Each must be clothing. No piece can be listed twice, and no two can take the same clothing slot in the same layer. |

**World State** (`worldState`)

The state of the world as a whole. There must be exactly one.

| Property | Type | Notes |
|---|---|---|
| `startTime` | string | When the game started: midnight on its first day, written the same way as `time`. |
| `properties` | Property Values | Optional. The world's values of the world properties. Missing or `null` if none has a value. |
| `events` | map of string to Event Status | Optional. What's known about events, keyed by event id. Each key must be the id of an event in `events`. Missing or `null` if nothing is. |
| `revealed` | list of string | Optional. The ids of the parts of the interface events have revealed. |
| `allRevealed` | boolean | Optional (false). Whether every part of the interface has been revealed, as skipping the tutorial does. |
| `tutorialSkipped` | boolean | Optional (false). Whether the tutorial has been skipped or turned off, so tutorial events no longer fire. |

**Event Status**

| Property | Type | Notes |
|---|---|---|
| `fired` | boolean | Optional (false). Whether the event has fired. |
| `finished` | boolean | Optional (false). Whether it has finished its steps, or was passed when the tutorial was skipped. |
| `firedFor` | list of world id | Optional. For an event that fires once for each person, who it has fired for. Each must be a person. |
| `cooldowns` | list of Event Cooldown | Optional. For an event that fires again, when it last fired for each subject it isn't armed for again yet. |

**Event Cooldown**

| Property | Type | Notes |
|---|---|---|
| `subject` | world id | Optional. The person it fired for, or `null` for an event for the player or the world. Must be a person. |
| `lastFired` | string | When it last fired for them, written the same way as `time`. |
| `unmet` | boolean | Optional (false). Whether its trigger has stopped being met since. |

**Event Run** (`eventRun`)

An event that has fired and hasn't finished.

| Property | Type | Notes |
|---|---|---|
| `event` | string | The id of an event in `events`. |
| `subject` | world id | Optional. Who it's for, or `null` for an event for the world (and only then). Must be a person. |
| `roles` | map of string to world id | Optional. The people chosen for its roles, by role name. Each key must be one of the event's roles other than its group roles, and each value a person. |
| `groups` | map of string to list of world id | Optional. The people in its group roles, by role name (an empty list for one no one is in). Each key must be one of the event's group roles, and each item a person. A group role that's left out has no one in it. |
| `sequence` | Sequence | The sequence that runs through its own steps. Its `event` must be this event, without `need` or `directed`. |
| `started` | string | When it fired, written the same way as `time`. |
| `onSubject` | boolean | Optional (false). Whether its sequence is its subject's current sequence, after their own sequences, carrying out a step that needs them. Only with a `subject`. |
| `hints` | list of integer | Optional. The indexes, among its own steps as the engine lays them out, of the `hint` steps the player is being given. Each must be a `hint` step. |
| `previous` | Event Step | Optional. The paragraph of its story the player was told before the one they're being told now: a `narrate` step they went on from (without `option`), or a `choose` step and the option they chose. Must be a step of this event. |

**Property Values**

An object holding the values of properties, keyed by property id. A string property's value is a string, an integer property's value is a whole number, a value list property's value is the id of one of its values, and a flag property that's set is `true`. A flag that isn't set, and for a location or world, a property without a value (or an integer property at 0), is left out. Each key must be the id of a property of the right kind (character, location, or world).

**Event Log** (`eventLog`)

What the player has seen happen: everything that happened to anyone in the player's location while they were there, including the player. There must be at most one. A save without one starts with an empty log.

| Property | Type | Notes |
|---|---|---|
| `entries` | list of Log Entry | Oldest first. The game keeps only the most recent 500. |

**Log Entry**

Something the player saw happen. Its text is built from these and the game data when it's shown.

| Property | Type | Notes |
|---|---|---|
| `time` | string | When it happened, written the same way as `time`. |
| `kind` | string | What happened: `arrived` (from `place`, or for the player, at `location`), `left` (for `place`), `busy` (started spending time on `need`, with `other` being the partner its activity names, if it names one), `idle`, `changingClothes`, `talking` (with `other`), `waiting` (for `other`, who they called out to or asked something), `meeting` (waiting to meet `other` for an appointment), `following` (`other`), `failed` (a step of `need` failed, with `other` being who it was down to, if anyone in particular: who said no, never came, or was too shy), `gaveUpWaiting` (`person`, who the player was to meet, gave up waiting for them), `neverCame` (`person`, who the player was to meet, never came), `coveringUp` (started changing into more clothes), `retreating` (started heading home to cover up), `embarrassed` (looked embarrassed at being less covered than they were comfortable with), `waitingForPrivacy` (started waiting for others to leave before changing), `exposed` (the player found themselves less covered than they were comfortable with), `narrated` (the player was told the narration, or their character's thoughts, of `eventStep`, with `other` being the other person its text names), or `chose` (the player chose an option of `eventStep`). |
| `person` | world id | Who it happened to. Must be a person. |
| `location` | world id | Where it happened. Must be a location. |
| `other` | world id | Optional. Anyone else it involved, or `null`. Must be a person. |
| `place` | world id | Optional. Where they came from or went to, for `arrived` and `left`, or `null`. Must be a location. |
| `need` | string | Optional. The id of a need in `needs`, for `busy` and `failed`, or `null`. |
| `step` | number | Optional. The index of a step in `need`'s steps: the `do` step they started, or the step that failed, or `null`. Needs `need`. |
| `cause` | string | Optional. Why the step failed, for `failed`, as in the cause of a failure in the data (`no`, `nobody`, `unreachable`, `missing`, `left`, `interrupted`, `hours`, `noShow`, or `noOption`), or `null`. |
| `eventStep` | Event Step | Optional. For `narrated`, the `narrate` step (without `option`), for `chose`, the `choose` step and the option chosen, and for `busy`, the step of an event they started, in place of `need` and `step`. Not allowed for other kinds. |
| `roles` | map of string to world id | Optional. With `eventStep`, the people in the event's roles, by role name, which its text can name. Each must be a person. |

**Event Step**

One of an event's steps.

| Property | Type | Notes |
|---|---|---|
| `event` | string | The id of an event in `events`. |
| `directed` | number | Optional. The index of one of the event's `direct` steps, as the engine lays them out, when the step is among that step's steps, or `null` for one of the event's own steps. |
| `step` | number | The index of the step among the event's own steps, or the `direct` step's, as the engine lays them out. |
| `option` | number | Optional. For a `choose` step, the index of the option chosen among its options, or `null`. |

**Goal Choice**

| Property | Type | Notes |
|---|---|---|
| `time` | string | When the goal was chosen, written the same way as `time`. |
| `urgencies` | list of Need Urgency | Each need that was at all urgent then, with how urgent it was. Can be empty. |
| `need` | string | Optional. The id of the need in `needs` chosen from the ones urgent enough, or `null` if none were. |
| `result` | string | `chosen` if the need became the goal, or why the person went idle instead: `nothingUrgent`, `noPlace` (nowhere to meet the need), or `noTime` (no time left for it). |

**Seek Choice**

| Property | Type | Notes |
|---|---|---|
| `friend` | world id | The friend being looked for, or `null` when looking for anyone who meets a condition. Must be a person. |
| `place` | world id | Where they're looking. Must be a location. |
| `clue` | string | Why they're looking there: `workplace` (the friend's workplace, during their work hours), `home` (the friend's home), `sighting` (where the friend was last seen or said they were going), `gathering` (where people gather today), or `people` (one of the places to look for anyone who meets a condition). |

**Need Urgency**

| Property | Type | Notes |
|---|---|---|
| `need` | string | The id of a need in `needs`. |
| `urgency` | number | At least 0. |

**Sighting**

| Property | Type | Notes |
|---|---|---|
| `person` | world id | The person seen. Must be a person. |
| `location` | world id | Where they were seen. Must be a location. |
| `time` | string | When they were last seen, written the same way as `time`. |
| `activity` | string | What they were doing: `none` (nothing in particular), `idle`, `busy` (spending time on `need`), `walking` (setting off along a path to `destination`), `left` (leaving for `destination`), or `talking`. |
| `need` | string | The id of a need in `needs` for `busy`, and `null` otherwise. |
| `destination` | world id | The next place on their way for `walking` and `left`, and `null` otherwise. Must be a location. |
| `source` | world id | Optional. Who told the person about the sighting, or `null` if they saw it themselves. Must be a person. |
| `plan` | Sighting Plan | Optional. What the person seen said they were doing, if they were asked or told it as they parted after talking, or `null` if not. |
| `doing` | string | Optional. For `busy`, what they were shown doing, such as "Washing clothes" (the activity of the step they were on, with the partner it names filled in), or `null`. |
| `with` | world id | Optional. For `talking`, who they were talking with, or `null`. Must be a person. |

**Sighting Plan**

| Property | Type | Notes |
|---|---|---|
| `goal` | string | The id of a need in `needs`, or `null` if they were idle. |
| `destination` | world id | Where their walk ended, or `null` if they weren't walking. Must be a location. |
| `doing` | string | Optional. What they said they were doing for `goal` or were about to, such as "Washing clothes", or `null` if they were idle. |

**Sequence**

One run through a need's steps by a person, or through an event's steps: its own, or those one of its `direct` steps gave one of its roles.

| Property | Type | Notes |
|---|---|---|
| `need` | string | Optional. The id of a need in `needs`, for a need's steps. Has exactly one of `need` and `event`. |
| `event` | string | Optional. The id of an event in `events`, for an event's steps. |
| `directed` | number | Optional. With `event`, for the steps one of its `direct` steps gives a role, the index of that `direct` step among the event's own steps as the engine lays them out. Must be a `direct` step. |
| `run` | world id | Optional. For the steps a `direct` step gave a role, or for an appointment an event's steps made, the running event they're part of. Must be an event run. |
| `failed` | boolean | Optional (false). Whether it's being given up after one of its steps failed, rather than finishing its steps. |
| `step` | number | The index in its steps of the step it's on, or the number of steps once it's done. |
| `minutesLeft` | number | Optional. At least 0. What's left of the minutes chosen for it, which `do` steps that take from it use up, or `null` for a level need met until it's met, or a quota measured in runs. |
| `isCarriedOut` | boolean | Optional (false). Whether the step it's on has been carried out by the game, with the tasks it gave, so it's only checked once they're done. |
| `isCut` | boolean | Optional (false). Whether carrying out the step it's on was cut short by the end of the step's hours. |
| `until` | string | Optional. When the `wait` or `wander` step it's on is over, or the delay or timeout of the `gate` step it's on ends, written the same way as `time`, once it's been reached, or for following someone who leads them, when their following is over. |
| `place` | world id | Optional. Where the person was once they got to where the steps it's on are done, or `null` while it's waiting to set off for an appointment, or on hold for an appointment for the same need. Must be a location. |
| `takeover` | string | Optional (`none`). For the player, how much of it the game carries out for them: `none`, `step` (the step it's on), or `all`. |
| `appointment` | world id | Optional. The appointment it's for: its steps, for its worker, or the client's part in them. Must be an appointment. |
| `setOff` | string | Optional (`gone`). For an appointment's sequence, whether the person has set off for it: `gone` (they have, as for any other sequence), `waiting` (it isn't time yet), or `due` (it's time for the player to set off, and they're being asked whether to). Only `gone` without an `appointment`. |
| `partner` | world id | Optional. The person its steps last talked with or asked. Must be a person. |
| `seeking` | Seek Choice | Optional. Which friend its `seek` step chose to look for (or that it's looking for anyone who meets a condition), where, and why. |
| `answers` | object | Optional. The answers to the questions its steps asked, keyed by name, as booleans (true for yes). |
| `shyAnswers` | map of string to world id | Optional. The questions in `answers` that were answered no because someone would have been too shy for what they asked, by name, with the person who would have been. |
| `rememberedPlaces` | object | Optional. The places its steps remembered, keyed by name, as world ids. Each must be a location. |
| `bundles` | object | Optional. The bundles its steps took or made, keyed by the step's bundle id, as world ids. Each must be a bundle. |
| `role` | string | Optional (`steps`). `steps` for a run through the need's steps, or for taking part in someone else's: `client` (keeping an appointment as its client, whose steps are the worker's) or `follower` (following someone who leads them, as part of the leader's `need`). |
| `leader` | world id | Optional. For taking part in someone else's steps, who the person follows, once they're following. Must be a person. |
| `unwind` | Step Unwind | Optional. While it's leaving its steps, carrying out their `finally` steps on the way somewhere, where it's going, or `null`. |
| `keptSince` | string | Optional. For the player, when they started keeping a bundle its steps made to finish later, rather than the steps being given up, written the same way as `time`, or `null`. |

**Step Unwind**

The indexes are of its steps as the engine lays them out, as for `step`.

| Property | Type | Notes |
|---|---|---|
| `running` | integer | The index of the first `finally` step of the list of steps whose `finally` steps it's carrying out. Must be one. |
| `queue` | list of integer | Optional. The first `finally` steps of the other lists of steps it's leaving, to carry out after those, innermost first. Each must be one. |
| `to` | integer | The step it goes on to once they're done, or the number of steps, to end it. From 0 to the number of steps. |

**Replaced Clothes**

| Property | Type | Notes |
|---|---|---|
| `outfit` | world id | The outfit changed into. Must be an outfit. |
| `pieces` | list of world id | The pieces it replaced, which can be empty for an outfit of nothing at all. Each must be a piece of clothing. |

**Task**

One step toward a person's goal. Each task's `kind` property says which kind it is, and must come first. A talk or wait task, or a `changeClothes` task covering up, can come before the person's other tasks, since it interrupts them.

| Kind | Other properties | Notes |
|---|---|---|
| `travel` | `destination` (world id), `isRetreat` (boolean, optional) | Walks to a location next to the person's. Must be a location. With `isRetreat` true, it's part of heading home to cover up. |
| `busy` | `minutes` (number, optional), `step` (number, optional), `isAside` (boolean, optional) | Spends time where the person is, for the step of the goal's steps with the index `step`, if any. Without `minutes` (or with `null`), it lasts until the goal's level need reaches 0. With `isAside` true, it's time aside from the goal, such as the player changing clothes, which meets no need. |
| `atWork` | `isAtWork` (boolean) | Starts or stops work, which takes no time. |
| `talk` | `with` (world id), `minutes` (number), `need` (string, optional) | Talks with someone for that many minutes, interrupting what the person was doing. `with` must be a person. `need`, if given, is the id of a need in `needs` met while they talk, such as socializing with a friend, or the quota of a `talk` step that meets it. |
| `wait` | `for` (world id), `minutes` (number) | Waits where the person is for someone who called out to them, for that many minutes, interrupting what the person was doing. `for` must be a person. |
| `follow` | `leader` (world id), `minutes` (number) | Follows someone wherever they go, for at most that many minutes, interrupting what the person was doing, until they're let go. `leader` must be a person. |
| `meet` | `appointment` (world id), `minutes` (number) | Waits where the person is for an appointment, for that many minutes: until its time, or a while longer for the other to arrive. `appointment` must be an appointment. |
| `changeClothes` | `outfit` (world id), `isTakingOff` (boolean), `isCoverUp` (boolean, optional) | Changes into the outfit, or out of it, such as out of work clothes after work, which takes the `changeMinutes` in the `schedules` settings. Must be an outfit. With `isCoverUp` true, it's covering up, interrupting what the person was doing, and it's called off if they become comfortable before it ends. |
| `privacy` | `minutes` (number) | Waits where the person is for that many minutes, without spending the time on anything, for others to leave so they can change clothes. |

A `travel`, `busy`, `talk`, `wait`, `follow`, `meet`, `changeClothes`, or `privacy` task that was interrupted has `resumeMinutes` (number), the minutes it had left, which it takes when it starts again. It's missing or `null` for a task that wasn't interrupted.
**Rect**

| Property | Type | Notes |
|---|---|---|
| `x` | number | |
| `y` | number | |
| `width` | number | |
| `height` | number | |
