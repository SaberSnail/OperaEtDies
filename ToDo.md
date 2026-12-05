# To Do

## Long Term

### Story and the Knight

* Create todo items for the story
* The reeve after the knight sets them aside: whether they turn bitter, resist quietly, or are kept on as the knight's mouthpiece, and how that shows in their behavior.
* Random events: events with a mean time to happen, planned at the start of each day and checked again when they're due.
* Events that apply to a group of people chosen by a filter (a Condition, plus filters relative to someone), beyond an event's `player`, `world`, or `trigger` subject and its roles.
* Forced event effects that wait on other systems: taking clothing (once clothing can be bought), fines (once there's money), forcing a path locked (once paths can be locked), temporary conditions such as a limp, searching the house, and taking a family member away for the week.
* Consequences of not paying the knight's tribute, once there's money.
* Tune how fast the knight converts villagers: uncontested, about 4 picks a week takes close to 4 years to convert everyone, which seems long. Converts helping him will speed it up.
* A curfew set by the knight, making it risky to be out after dark.
* Concerns entries for the knight, once the game has them: the tribute due and how much is saved (as a bar), who the knight has taken to the keep this week, and villagers who are wavering. Concerns only shows today's appointments so far.
* Factions as data, each with an id, a name, a main color, a second color, a tint, and an emblem. The crown: crimson `#8E1B22` and black `#1A1416`, tint `#E9CFC9`, a crown emblem. The resistance: woad blue `#2F4F7A` and linen `#E2D6BA`, tint `#CFD9E6`, with an emblem still to choose (the mockups use a pitchfork). Unaligned villagers get no color or emblem. Minor side factions will come later with their own colors (candidates were teal and pewter, and forest green and bronze; avoid purple and anything near red). Color can carry meaning here, but each faction's emblem goes with its color anyway.
* Degrees of alignment: show how firmly a villager is aligned, such as the faction emblem going from an outline (leaning) to filled (committed), or a small tilt marker between the two emblems. Decide which.

### Village Life

* When the washing is dry, a need for the household to bring it in (with its own time), which goes away once someone has done it, rather than the washing unpacking itself. Needs that are turned on for a group of people would make this possible.
* Clothing that gets dirty, and is only clean again once laundry has been through drying.
* Formal occasions, such as church, whose places or steps have a negative `modestyComfort`, calling for more covering.
* Seasonal clothing: outfits that depend on the season (or the weather), so no one works bare-chested in winter, and warmer clothes such as cloaks are worn when it's cold.
* Character needs: flesh them out beyond the basic needs added with schedules.
* More needs and things to do, so every hour is accounted for by a goal. Idle time in the report means there isn't enough to do, so resting should be its own goal. Ideally the day isn't long enough to do everything.
* Leisure at home: time with the family at home, the household's version of meeting at the well, and a daily chance for the player to spend time with their family.
* Errands to businesses (such as bread from the baker or ale from the brewer), and chores that take people to landmarks and the outskirts.
* Jobs marked as working from home all work at home for now. Split them into categories with their own behavior (working away at a site, gathering in the forest, visiting other homes).
* Church: the seventh day of the week is for church, as a need that brings villagers to the churchyard.
* Church bells at noon (and maybe other hours) that the player notices, marking the time of day.
* Landmark purposes: lookout points that show who is in nearby quarters, gathering places (the well, a crier's spot), a wandering peddler. Most need NPC movement or events first.
* Player actions that take time are only interrupted by someone asking to chat, not by anything else yet, such as someone coming in while the player sleeps.
* Life events over time: aging, births, marriages, deaths, and households changing.
* Festivals, and introducing them the first time one comes up (none falls in the introduction's week).

### Consequences

* Penalties for being forced into situations a character wouldn't choose, such as wearing a prison outfit.
* Sleep: sleep isn't forced, but going without it has consequences.
* Negative effects of high fatigue and restlessness.
* Negative effects of skipped chores, different for each chore.
* More consequences for waking someone than a little fatigue, such as annoying them.
* A penalty for working without work clothes (worn in everyday clothes when the work clothes aren't at home, such as on wash day).

### People and Relationships

* Personality traits.
* Special people for the player beyond the guaranteed best friend, such as a mentor and a rival.
* Personality traits that change how urgent each need is for a person (such as loving the market), so villagers fall out of step with each other.
* Relations to the player only cover their own household. Relatives in other households (such as married children) will need relationships between characters.
* Steps that meet a need for both people at once, such as socializing, or two people of the same trade working together.
* Gossip: trust secondhand sightings less than firsthand ones, and let gossip be wrong.
* Traveling as a group: following someone, being followed, or escorting someone slower.
* Whether the player is following someone isn't saved, and NPCs can't follow anyone yet. Following will need to move into the world once group travel exists.

### Economy and Possessions

* Inventory beyond clothing: other kinds of items, using the item containers and screens added with clothing.
* Money and trade: buying, selling, wages, and what the knight takes.
* The purse in the left column during play, once there's money.
* Tutorial advice to keep some savings for unexpected chances to spend, once there's money.
* The player's own trade: working, earning, and helpers.
* What the player knows about when businesses are usually open, and a screen showing it.
* Clothing by wealth: a condition on the household's wealth, so finer clothing (the sideless surcoat, the ring brooch) goes to wealthier people rather than just being rare.

### The Village and Its Surroundings

* Village names: generate a name for each village (from the data), keep it in the game state so it's saved, and show it in the game.
* Change map generation so rivers can run through towns, not just past them.
* Locks on the paths into houses and businesses, with ways around them.
* Seasonal and day/night variants of quarter descriptions and quarter kind portrait backgrounds.
* Weather: chosen each day, saved, and shown in the game, and maybe affecting descriptions, schedules, and events.
* Darkness and silence as obscuring states: darkness hiding how people look at night or in unlit places, and silence hiding the voice of someone who hasn't spoken. Clothing replaced the old top-level obscurers, which had both.

### Starting a Game

* Customize the family and villagers at the start of the game.
* Customize some game configuration parameters when starting a game.
* Choose the starting date when starting a game, since some seasons may be harder to start in.
* Warn when the player picks a profession that's harder to play, such as one with appointments (only the midwife so far, who is female-only).
* More new game steps, such as family and village, once those can be chosen. New game has one step (the character) so far, set up for more.

### Telling the Player What's Going On

* Show more of the game's status
* A journal or notes recording what has happened and what the player has learned about people.
* Make it clear where firewood can be gathered (any wayside or fields quarter). Nothing tells the player that, so they don't know where to go.
* Make it clear to the player when a rest day cuts a night shift in half.
* A calendar screen showing upcoming appointments and other known events for the next week (or longer).

### Interface and Saves

* Overhaul the look of the map and the mini-map.
* Compact side columns by height too: a short window with large text keeps the full left column and scrolls.
* Icons for each profession's work, so the Work line in Concerns shows the player's trade (the data's icons can be reused for this).
* Pictures and simple animation, such as a clearer map style, or small illustrations for places.
* Naming saves, so the player can tell them apart.
* Alternate themes, such as a dark one: turn the `theme` data section into a list of themes for the settings screen to choose from. The theme resources are already named by role and filled from the data, so a new palette needs no new XAML or art.
* Save titles: show the village name and the in-game date and time in each save's title, alongside the main character's name. The in-game date and time need the passage of time first.
* Choose a destination from the status sheet's appointments too (they're only text so far), and from places in the log.
* Give other names of people the person tooltip (portrait, name, relationship, profession) as they become links, such as the character sheet's relationships and sightings, and the appointments in Concerns and on the status sheet.
* Consider showing the other prompts about someone in the location (someone asking the player a question for their steps, or asking to start an appointment) in that person's line, as asking to chat is.

### Tuning

* Tune schedules with `--simulate-days` once most systems are in place: most villagers go to bed right at 21:00 when the sleep hours open, and wake around 5:00.
* Work only grows urgent once its hours are open, and isn't urgent enough to start at once when the hours are long, so people start a couple of hours after their work opens (bakers around 4:40 for 4:00, fishers 6:00 for 4:00, everyone else 8:30 for 6:00). Part of tuning work, once most systems are in place.
* Tune the chore times and leads with `--simulate-days`. Weekly chores (firewood, mending) mostly get done midweek, and Crownday is still mostly idle.
* Tune socializing with `--simulate-days`. After three days, people without friends stay fully lonely (as expected), and about one in twenty with friends does too.

### Portraits

* Portrait variation: people with the same visual properties and clothing look identical. Vary face proportions from a stored per-person seed.
* Portrait editor: add and remove path points (and change a segment's command) with the mouse, instead of only by typing the path.
* Portrait editor: copying edits as mod operations, and a way to carry an edited shape back to `Art/Portraits/Portraits.sh`, since Portraits.json is generated.

### Data and Mods

* Look for things that need to move to data
* Switch the remaining settings that only take whole hours (`Hours`, a `wait` step's `untilHour`, the start's `wakeHour`) to times of day written like `"5:34"`, as conditions' `time` is.
* Mod support beyond the basics: validating a mod on its own, showing which mod changed what, and example mods.
* Mods that copy a value from the data go stale: a mod that writes in a value it read from the base data (such as a portrait shape's stroke color, used as a new color's default) keeps the old value if the base data changes, silently undoing the change. One fix is a `from` path on `insert`, `replace`, and `set`, used in place of `value`, that copies the data at that path when the operation runs.
* Mods have to find list items without ids (such as portrait shapes) by index, which points at the wrong item if the base data adds, removes, or reorders items in the list. One fix is optional ids on those items (such as portrait shapes), ignored by the game, so mods can find them by id.

### Engine

* GameWorld's lists (locations, families, people, and so on) are built once when the world is created, so they'll need updating once objects can be added or removed during play (births, deaths, new businesses).
* Automatic checks on generation: turn the statistics checked by hand in the village report into tests with limits, and fail on errors logged while generating, such as a property with no allowed value or a template with no usable variant (which the data's validation no longer checks).

### Testing

* Named start points in the introduction (such as after fetching water, or Crownday morning), built from the start options, as presets in the data or a scenario file. `--pass`, `--set`, `--advance`, and `--fire` cover it for now.

### Key Bindings

* Let the player change the hotkeys in settings. The keys are one map in code (`Hotkeys`) for now, which the tooltips and badges are built from.

## Current Work
The introduction sequence: the first event in a new event system, which teaches the game and starts the story.

### Design

- [x] The game starts at midnight on Dawnday, a week before the knight arrives, and the first event comes when the player wakes. The first week teaches normal life, and the knight arrives at noon on Crownday.
- [x] The knight collects tribute and chooses who serves him at noon every Crownday, starting the day he arrives. Church is worked around it, since there's no work that day.
- [x] The tutorial mixes scripted moments with guided actions, teaching each thing when it first comes up (a need getting low, the first time out of the house) rather than in a fixed order, with reminders later for the harder parts. No walls of text, and the world is introduced along the way rather than in a lore dump. A slow first day is fine, since the player can carry on the next day.
- [x] Day one: waking (a look around the house in the player's thoughts, about 10 minutes, while the wife wakes and dresses), the wife (people, talking, the character sheet), the log and shortcuts, hunger (needs), fetching water (chores, the map and destination, walking, the inventory and bundles, carrying out steps), work (clothing, the wardrobe, work), socializing once it's half gone (villagers, friends, sightings), then fatigue and sleep. Later days: the other chores, washing on Highday, and market on Moonday.
- [x] Each sheet is introduced at its natural moment.
- [x] Parts of the UI are hidden until they're introduced. Some keep their space, and others collapse (such as chores not introduced yet). "Do it for me" and "Do it all for me" stay hidden until late in the tutorial, so the player gets comfortable carrying out steps themselves.
- [x] The introduction can be skipped at its start. Skipping passes the tutorial events (setting their flags and revealing the UI), not the knight's arrival on Crownday.
- [x] The family in the tutorial is mostly the wife (always there for a male player) and the child (always there, but sometimes a son), with text that fits either. People who only exist in the story can be named as villagers.
- [x] The knight and his men are generated with the village, in professions no one else can have, and kept out of the world until they arrive. In the story they take over a building. In the engine it's a hidden location, revealed when they move in.
- [x] Terms: a **flag** is set or not, and a **variable** has a value.
- [x] The lessons are listed under Introduction Content, to be refined when that work starts.
- [x] Fetching water, laundry, and market are kept for the player. The other chores are clear enough once the player has fetched water.
- [x] Early on the first day, a household member teaches, kept from going off to do other things until the player leaves. A visitor who's in the village for the week comes later, as a real NPC the player meets somewhere, through an appointment that teaches appointments.
- [x] The knight takes over a single location for now, such as one off the square. Later work fleshes it out.
- [x] Tribute is only narrative for now, until there's money.
- [x] A female player (only possible in developer mode) gets a warning in character creation that the tutorial will be off, and the game starts with it off. The visitor is still in the village, without the first appointment, which the tutorial makes.

### Flags, Variables, and Conditions

- [x] Variables are properties: the `properties` section declares every value, so a typo is an error. A property has an `on` (`character`, the default, `location`, or `world`), and gains a `flag` type (set or not), beside `valueList`, `integer`, and `string`. Location and world properties only have what the game sets (no generation, regions, or new game settings) and start at a default (unset, 0, their first value, or blank). Ids are unique across all of them. Conditions check a flag as a true or false value. Showing location and world properties to the player waits until something needs it.
- [x] Decide whether flags and variables can expire: they don't. Something that lasts a while is cleared by an event after a delay, so there's one delay mechanism (in the Event Data Format), expanded as needed.
- [x] One unified Condition used everywhere in the data (character properties, templates, portraits, clothing, steps, descriptions, events), replacing Condition, Portrait Condition, Step Condition, and Step Who. It checks values on the character (`self`), the other character (`other`), the location, and the world, and has `any` and `not` (from Long Term). Who and where each subject is comes from where the condition is used: `self` is the person taking the steps, the person an event applies to, or the player reading a description; `other` is the partner or the event's other person; the location is the one described, or where `self` is. A subject that isn't there (no world during character creation, `other` in a description) is null. Exact shape still to settle.
- [x] The calendar as values on the world for conditions (such as the season, week, day, special day, day part, sky, and hour), including the date counted from the start of the game, so events can be driven by dates (such as week 8, day 1 in the morning, if a flag is set on the player).
- [x] Replace the exhaustive combination checks (`MaxConditionCombinations`) in character data validation, which won't scale to unified conditions. Property order already comes from the dependency graph (`CharacterDependencies`). The completeness checks (every property has an allowed value, every template has a usable variant) are gone: a property with no allowed value has none, and a template with no usable variant is empty. The low-chance warnings and the new game screen's check for properties the player can never have still work out combinations, giving up past the limit, since they only warn or hide.
- [x] Migrate every condition in the data to the unified Condition, including SubCorona's `Art/Portraits/Portraits.sh` (regenerating Portraits.json), and update `Docs/DataFiles.md`.
- [x] Optional paragraphs in location descriptions, shown by condition, so the village can change with the story, the season, or the weather: a `when` on each `long` paragraph, and `medium` a list of sentences where all but the first can have a `when`. Descriptions are built when shown, not when the location is created.
- [x] Rewrite the location descriptions without the knight, moving his lines into optional paragraphs shown once he's arrived (`knightArrived` on the world), splitting paragraphs that mix knight lines with other content into before and after versions.
- [x] Saving flags and variables: one shared set of values held by `Person`, `Location`, and a new single world-level world object (like `EventLog`), saving only values that differ from the default, raising a change event for the Event Engine's triggers. Save format version 9, round-trip tests, `Docs/SaveFiles.md`, and `Docs/DataFiles.md`.
- [x] Clothing conditions don't check flags and variables until something needs them (they still use the unified Condition).
- [x] Conditions checked from a character's value ids alone (portraits, outfits and modesty rules, generation, player relations, professions' helpers) can't see their numbers or flags, so a `numbers` or `flags` check on `self` there is never met. Pass the whole character (as an `IConditionSubject`) instead of a function that gets value ids. The combinations worked out for the low-chance warnings and the new game screen still only know value ids and groups, so they treat `numbers` and `flags` checks as unmet.
- [x] With the completeness checks gone, log an error when a character property that applies has no allowed value, or a template has no usable variant.

### Event Data Format

- [x] Events in an `events` section: a trigger, who it applies to, how often, a `priority`, a `kind` (`story`, the default, or `tutorial`), roles, and steps (`steps`, `onFail`, and `finally`, laid out like a need's, with `call` for step lists).
- [x] Triggers check a condition: `trigger: { when: Condition, on: happening }`, with at least one. An event fires when its condition is met while it's armed. Firing disarms it, and it re-arms once its condition is unmet again (and any `again` has passed). `on` is for moments a condition can't see: a sequence of a need starting, finishing, or failing, reaching a kind of step, using a part of the UI, and another event finishing.
- [x] No delays on triggers: a `gate` step at the start of the steps delays it, and a `stop` with a `when` after it checks again.
- [x] Condition extensions, usable by steps too: `self.flags.asleep` (built in, like `other.flags.household`), and `self.needs` (a Number Range on each need: a level need's level, or the percent of a quota need's quota done this period). Location and being out of the house use `steps.at`, with the event's sequence as the steps subject.
- [x] How often: `repeat` is `once` (the default), `perPerson`, or `again`, with `after` (a duration) for `again`.
- [x] Who it applies to (`for`): `player`, `world`, or `trigger` (the person whose change triggered it).
- [x] Roles (`people`): other people in the event, chosen when it starts by a Condition (`self` the event's subject, `other` the one considered). A role that can't be filled keeps the event from firing. Text can name them, such as `{teacher.subject}`.
- [x] `gate` step: pauses the event without holding anyone up, until a condition (`until`), a happening (`on`), or both (the happening while the condition is met), with an optional `timeout` (a duration range) that fails as `timeout`, or else for a `delay` (a duration range). `wait` also gains `until`, waiting in place until a condition is met.
- [x] New event step kinds: `narrate` (long text, a `thought` style, and the minutes it takes), `hint` (text and the id of a part of the UI), `set` (flags, values, and numbers on `self`, a role, the location, or the world), `reveal` (parts of the UI), and `direct` (gives a role steps of their own to carry out, forced, waiting for them or not). Choices are a `choose` step's options.
- [x] Which existing step kinds events can use: `goTo`, `wait`, `dress`, `undress`, `take`, `put`, `make`, `choose`, `group`, `call`, `stop`, `remember`, `lead`, `release`, `talk`, and `do` with minutes (meeting no need). Not `repeat`, `countRun`, `meet`, `seek`, `ask`, or `wander` yet.
- [x] What skipping each tutorial event does (`onSkip`): instant steps (`set` and `reveal`), carried out for each tutorial event that hasn't finished when the introduction is skipped (or starts off), marking it done. Skipping also reveals all the UI.
- [x] Reusable blocks of steps: events can `call` step lists.
- [x] Load and validate events, with clear errors, make sure mods can change them, and document them in `Docs/DataFiles.md`.

### Event Engine

- [x] Sequences with a source: a need, an event, or a `direct` step's steps, laid out the same way (`StepLayout`), with the `Need` only for sequences of a need's steps. Code about the need itself (quota, shift, jobs) checks for it.
- [x] Each running event is a world object (`EventRun`) with its own sequence (its track), its subject, and its roles. Steps that take no time and don't move anyone (`gate`, `set`, `reveal`, `hint`, `choose`, `direct` without `waits`) run on the track without holding anyone up. A step that needs the person (`narrate` with minutes, `wait`, `goTo`, `dress`, and so on) puts the sequence on the person as their current one until the next gate or the event's end. The player's current sequence goes on hold; an NPC's fails as `interrupted` and finishes up first, as for setting off for an appointment (which is how waking someone works). Only one event acts on a person at a time: another that reaches a step needing them waits its turn, by priority, while its instant steps and gates carry on. Events for the world never take anyone.
- [x] Carry out the event step kinds (`gate`, `narrate`, `hint`, `set`, `reveal`, `direct`, and `wait` with `until`), the `timeout` failure, and roles (choosing them when an event starts, and naming them in text).
- [x] `narrate` and an event's `choose` for the player are decisions for the player, like being asked something: time stops until they go on, then the narration's minutes pass.
- [x] A hint stays until the next gate after it passes, its event ends, or the player dismisses it, and is saved. What's been revealed is a set of UI ids in the world.
- [x] `direct`: the role's steps start with the event's subject as their partner (so `lead` leads the player), and steps without `waits` are given up (with their `finally` steps) when the event ends. Steps that should outlive the event use `waits` at its end.
- [x] Lay out events' steps (and each `direct` step's steps, which aren't laid out with the event's) like a need's, with the step lists, and document how events' steps are carried out in `Docs/Steps.md`.
- [x] Check triggers when something they depend on changes: a task of the subject's ending, anything the player does, a property changing (batched), a happening, and the times conditions change on their own (calendar values, need thresholds), scheduled exactly rather than polled: the next time any calendar value changes, and for each person, when a need next crosses one of its levels (worked out whenever their task changes). One at a time by `priority`, then data order, each firing event running its instant steps before the next is checked, with a cap on rounds so a `set` can't re-trigger forever. Keep whether each event is armed (per person for `perPerson`, with when it last fired for `again`).
- [x] Every step an event has a person carry out is forced: no Stop, no being asked to chat or too busy to talk, no choosing a new goal, setting off for an appointment waits, and covering up doesn't make them leave. Sheets and saving still work. Forced means the player can't abandon it, not that time jumps: stopping time pauses it without clearing their tasks, and waiting carries it on. A forced walk stops at each quarter it reaches, until the player waits to go on.
- [x] Forced effects the introduction needs: leading someone somewhere, waiting without moving, waking someone and keeping them from starting anything else, wearing an outfit, taking bundles, taking progress off a quota, and changing needs.
- [x] Someone forced to stay where they're not covered enough still shows the covering-up reaction (and it's logged), but doesn't leave.
- [x] Gates pass however a step got done: document that `until` is for states (such as water fetched today) and `on` for moments, since a happening before the gate is reached is missed.
- [x] Data format: `set` gains a `household` target (everyone in the subject's household but them) and `needs` on characters (a level need's level, or the percent of a quota done), and a new instant `skipTutorial` step. `Docs/DataFiles.md`.
- [x] Data format: `self.needs` maps a need id to a Need Check. For a level need, `levels` (a list of the need's level ids; each Level gains an `id`, unique within its need) or `value` (a Number Range on the level). For a quota need, `done` (what's done this period: minutes as a range of durations for one measured in time, or runs for one measured in runs, counting the family's for a shared one) or `met` (whether the quota for the period is met, which holds whatever the family's size). The percent of a quota is gone. `set`'s `needs` takes a Need Change: a `level` by id, a `value`, or what's `done`.
- [x] Data format: the world's `hour` number becomes a `time` range in the World Check, with times of day written like durations (`"5:34"`), wrapping past midnight when the end is before the start.
- [x] Keep a chore for the player (fetching water, laundry, market) in data: an event sets a flag on the rest of the household, the need's `when` leaves out anyone with it, and a later event clears it.
- [x] Keep someone from going off to do other things until a condition is met (such as the player leaving the house): `direct` them with a `wait`, without `waits`, followed by a gate.
- [x] `usedUi` is only a happening, reported by the view models to the world. The world keeps no list of what's been used; data sets flags for what reminders need.
- [x] `skipTutorial`: carries out `onSkip` for each tutorial event that hasn't finished and marks it done, ends running tutorial events, and reveals all the UI. New games with the tutorial off use the same code.
- [x] New games start on Dawnday: the first day of the week already is.
- [x] The first event triggers when the player wakes, and creating the world stops at a narration waiting for the player.
- [x] Save running events (with directed sequences on their people, linked to their run), whether each is armed, hints, and what's been revealed: save format version 10, round-trip tests, and `Docs/SaveFiles.md`.
- [x] Headless runs (the village report and `--simulate-days`) skip the introduction by default, so story events still run: narration goes on by itself, choices go by frequency, and hints do nothing. Running it headless is for Testing Tools.
- [x] Village report records for running events, event state, what's been revealed, and location and world properties, written from the world and the same with `--through-save`.
- [ ] A `direct` step among a `direct` step's steps does nothing: report it as an error in the data's validation, or support it.
- [ ] Test the remaining forced effects through events (leading the player, dressing, taking bundles, covering up without leaving, a forced walk stopping at each quarter), once the introduction content uses them.

### Event Interface

- [x] Narration, the player's thoughts, and choices in a story block inside the location, in the slot of the Wait and Start row and the player's steps, with the people and exits moved down below it and disabled, as for conversations. Story font, thoughts in italics. It shows the current paragraph and the one before it, where a choice counts as a paragraph (the choice made, muted, as what the player says is in conversations). Continue is choice 1, and a `choose` step's options take its place, numbered from 1. To be tried in game before considering other placements.
- [x] The paragraph before the current one is kept on the running event (`EventRun`) and saved: a narration, or the option chosen. It's cleared at a gate, or at a step that takes the player's time other than narration (such as a forced walk), so nothing from before a change of scene lingers.
- [x] Stable ids for parts of the UI, in a list in code (no WPF) that the data validation checks against, some with a data id (`need.<id>`, `chore.<id>`). A first set for the introduction's lessons: the toolbar (`character`, `villagers`, `map`, `wardrobe`, `inventory`, `status`, `mainMenu`), the left column (`clock`, `appointment`, `needs`, `need.<id>`, `miniMap`), the center (`stopTime`, `examine`, `wait`, `start`, `steps`, `doForMe`, `talk`, `follow`, `paths`, `places`), and the right column (`work`, `household`, `chore.<id>`, `destination`, `goTo`, `appointments`, `log`). More as the content needs them. Elements are tagged with their id in XAML by an attached property.
- [x] Check the UI ids in events (`hint`, `reveal`, and the `usedUi` happening) against the stable ids when the data loads. The Event Data Format only checks that they're filled in.
- [x] Hints about the UI as adorners: an accent ring around the part they're about, in its nearest adorner layer (so it's clipped with its scroll area and lets clicks through), pulsing a few times and then steady (steady with reduced motion), and a card beside it in the window's top-level adorner layer (so it isn't clipped, and reaches the title bar), with the hint in the interface font, set apart from the story's text, and a button that dismisses it. Only the card takes clicks. A hint about several parts puts its card beside the first. A card waits while its part is hidden, covered by a sheet, or scrolled out of view.
- [x] Hiding parts of the UI until they're introduced: regions keep their space (toolbar buttons, the needs, Work, Household, the log, the Wait and Start row, the clock), and items in rows collapse (single needs and chores, menu items). Hidden numbered buttons keep their numbers, and a hidden part's hotkey does nothing and its badge is hidden. Revealing fades in through `Motion`. Skipping reveals everything.
- [x] Hide "Do it for me" and "Do it all for me" until the tutorial introduces them. While hidden, a step the player can do themselves (such as going somewhere) shows as a disabled label naming it, without a menu.
- [x] Steps that only pass time where the player is (`do` without a `player` title, `wait`, `meet`, `lead`, `wander`, and `seek`) get their own button, named by the step (such as "Wait for Anna (15 minutes)"), in place of "Do it for me", so it's always shown and needs no introducing.
- [x] Steps forced by an event: no Stop, no list of the steps after it, no "Do it for me", and Wait and Start disabled. A "Go on" split button (choice 1) names the activity and how long it takes, and goes on after a forced walk stops at a quarter. It keeps the "What's happening" heading.
- [x] Use the engine's side: `GameWorld.GetNarration` and `ContinueNarrationAsync`, `GetHints` and `DismissHint`, `IsRevealed` (`WorldState.IsAllRevealed` after skipping), `ReportUiUsed` from the view models' commands (one helper), `CanStopPlayerSteps`, `PlayerStartBlock.Busy` while forced, and waiting to go on after a forced walk stops at a quarter.
- [x] Log narration and thoughts (in the story font) and the choices made (by their option's title), not hints or reveals. Log entries gain an event id, a step index, and the roles' people, so the text is rebuilt after the event's gone: save format version 11, round-trip tests, and `Docs/SaveFiles.md`.
- [x] Developer mode doesn't reveal hidden parts, and adds the event id and step index to the story block and hint cards, in `DeveloperBorderStyle`.
- [x] Refresh the location screen's description when a property it depends on changes (such as the knight arriving). It's only worked out when the screen is shown.
- [x] Document it in `Docs/UI.md`.
- [x] A new game whose data has no tutorial events starts with the tutorial skipped, so nothing is hidden before the introduction's content exists.
- [x] A walk an event forces on the player stops at each quarter when they go on with "Go on", not only when time passes otherwise.
- [ ] Look at it in the game: the story block's placement, the hint cards and rings (only checked in tests without a window), and parts fading in as they're revealed.

### Hidden Locations and the Knight's Men

- [x] Hidden locations: generated with the village, but left off the map, the mini-map, Go to, and exits, and out of NPCs' routes, until they're revealed.
- [x] Generate the knight's building as a single hidden location, such as one off the square.
- [x] Professions only the game gives out, for the knight and his men.
- [x] Generate the knight and his men with the village, outside its households and relationships, waiting in a place off the map until an event brings them in.
- [x] Their schedules, clothing (livery, mail), and portrait art.
- [x] Saving and village report records for them.
- [x] Remove every mention of "the manor" from the descriptions (the baker's, carpenter's, and fisher's, and the manor court in the hall, the bellman's stone, and the common), the knight's men sleeping in the tithe barn, and the man posted at the ford, which won't match how it works.
- [x] The knight and his men are one household (a `Family`) with one home, though the text can describe it as several houses. Its chores come through `when`, and a flag given only to the knight keeps him from doing household chores. Watch for code that assumes things about families that won't hold for them.
- [x] Generating households from data with categories of members, each with a count and its locked values, separate from how the village's families are generated. Moving the family rules into data isn't worth it for now.
- [x] The knight's household lives in a nicer part of the village with some larger houses: a quarter that's visible from the start, placed early so it's near the middle of the village. Its description changes when the knight arrives, and his house in it is hidden until then. The households turned out of it aren't people in the game.
- [x] The men-at-arms' duties are needs of their own, not work.
- [x] People coming into the village don't arrive with needs that make them act strangely at once (such as needs left as they were at the start of the game).
- [x] Professions replace `player` with `availableTo` (`player`, `resident`): who can be given it at random. A household definition can lock any profession. A profession without a business no longer has to be a homemaker or infirm.
- [x] Households from data: a `households` section, each with a quarter kind for its home, its home (a house template), its wealth level, whether it starts on the road, and categories of members (a count, locked values and flags, and an age range). Members have no business; their duties are needs. They start with relationships at a new stranger score with everyone outside the household.
- [x] The knight's quarter: a new kind of village quarter, exactly one, placed in the core like the square, with room for a couple of wealthy villager households beside the knight's house. It isn't a landmark.
- [x] The road: a quarter kind in a new `beyond` area, one quarter off the map joined to an outskirts quarter at its edge, where people come from and go to. The player never sees it (not in exits, the map, or Go to) and can't walk or follow anyone into it, and places never choose it, but NPCs sent there can walk to it. People there are offstage: they don't act on their own needs (only events move them), and their needs don't change. An `away` flag in conditions says whether someone is there. Its descriptions are still required (a short one, which the player never reads).
- [x] Hidden houses: `hidden` on a house template, saved on the location, and revealed by a `reveal` step's `places`. A hidden house isn't in exits, routes, the places NPCs choose, Go to, or the villagers sheet (with its household, and the people the player can ask about).
- [x] Arriving from the road: each level need is set from a new optional `arriveLevel` range on the need (or its `startLevel`), and quotas are left alone. Events can `set` needs too.
- [x] Barring the door: an `enter` condition on a location (checking the one entering, the location they're entering from, and the world), with a new location check for the people there, and the text the player sees when it isn't met. The player sees the exit but can't take it, and NPCs don't choose a place they can't enter. The guard stands in the knight's quarter and bars his house to anyone outside the household.
- [x] Duty needs, every day: guard duty, patrol (the sergeant and the two patrollers), the night watch, and the knight's lordship (holding court at home in the morning, riding out in the afternoon). They have no business, so `need_work` doesn't apply to them.
- [x] Livery: outfits can fix a piece's colors, and a clothing color can be left out of random choices (`random: false`), with a crimson for the crown. New clothing: a livery tabard, a mail hauberk, a kettle hat, and a sword belt, with portrait art, and a workplace background for the knight.
- [x] Saving hidden locations (an optional `hidden` on the location record, so older saves still load and the format stays at version 11), round-trip tests, `Docs/SaveFiles.md`, and village report columns for `hidden`, `beyond`, and `away`.
- [x] The company is the knight, a sergeant, and four men-at-arms with fixed duties, so the player gets to know them: one guards the knight's household by day, one keeps watch at night, and two patrol. The men-at-arms work on Crownday, and everyone but the guard and the night watchman comes to the tribute.
- [ ] A `when` on a `repeat` step doesn't keep its steps from running when it isn't met (the guard ended up patrolling when guard duty and patrol were one need). Report it in the data's validation, or support it.
- [ ] The knight is idle much of the early morning (about seven hours a day in all), since he does no chores. He needs more to do, as part of tuning.
- [x] The events that keep chores for the player set a flag that household needs' `when` checks; those needs now also check `noChores`, so the two conditions need combining when the chore events are written. They're both in the `flags` of `self` (`need_water` checks `noChores` and `waterKeptForPlayer`).

### The Player's Friends and the Visitor

- [x] Guarantee the player a best friend: a household nearby, friends from the start.
- [x] The cast: special people in the story (the best friend, the visitor, the spouse, the child, later others such as a mentor or rival), so events refer to all of them the same way. A `cast` section in the data, each part with a condition choosing who fills it (`self` the player, `other` the candidate), where they come from (the player's household, the village's households, or a member category of a household from the data), preferences the condition can't express (quarters away, closeness in age), whether it must be filled (an error is logged if it can't be), and changes made to whoever fills it (a score range with the player for now, flags and values later). Parts are filled when the world is created, in data order. One person can fill several parts, though parts don't overlap unless a part allows it. Each person saves the parts they fill, so a part can be recast later.
- [x] Unify the cast with events' `people`: an event's role names are looked up in its own `people` first and then in the cast, so `{spouse.subject}`, `{visitor.subject}`, and `{teacher.subject}` work the same way. Conditions check `other.cast.<id>` (and `self.cast`). Parts can also be given out during play: `set` can put the person in one of an event's roles into a cast part, making it lasting.
- [x] The spouse and the child as cast parts from the player's household (the child the eldest, of either sex), so events never refer to family members through `headRelation`. The family roles used by generation (head, wife, child, household elder) stay as they are underneath.
- [x] The visitor: generated with the village as an NPC who's only in the village for the week, with somewhere to stay and something to do.
- [x] The visitor is a recurring character the villagers know and like, not a stranger, with a connection to the player. They're social, and will later sell special items (once there's money). This week they stay for specific days and leave before the knight arrives, and they come back from time to time through recurring events triggered by time.
- [x] The visitor stays in a camp on the outskirts of the village, shown while they're there and hidden while they're away.
- [x] Hiding locations, as well as revealing them.
- [x] Appointments made by events: `ask` with `appointment` in the steps an event directs. An event can force the player to accept, through the usual conversation but without a way to say no (to the conversation or the appointment).
- [x] The visitor's household template gains an optional score range toward everyone outside the household (friendly for the visitor), in place of `strangerScore`. The visitor's cast part gives a higher score with the player.
- [x] The visitor's first visit: they start at their camp, which starts revealed, and a leaving event sends them to the road before Crownday. Each later visit is a pair of world events on calendar conditions with `repeat: again`: arriving reveals the camp and sends them from the road to it, and leaving sends them to the road and hides the camp once it's empty. On the road they're offstage, with their needs frozen.
- [x] Forced appointments: when an event directs someone to `ask` the player with `forced`, the player only gets the yes answer, and can't decline being asked to chat either. Keeping the appointment isn't forced (setting off is part of the lesson); the content handles a missed appointment with a gate's timeout.
- [x] Village report: a `template` column on the `household` record, written from the world (so `Family` keeps and saves its household template).

### Playing as a Woman

Replaces turning off the tutorial for a female player (from the Design decisions): the player can be a man or a woman, and the tutorial works for both.

- [x] The player always heads their household, with a spouse of the other sex. Generalize the wife to a spouse for the player's household: a head relation for a husband, the husband can have a business of his own, and every place that treats the wife as female (child ages, the household elder, wealth, player relations such as "husband") handles a husband.
- [x] It's a low-fantasy medieval world, not a historical one, so village households can be headed by a woman too, with a husband: less likely than a man, but possible, not only a widow.
- [x] Spouse in the engine: `FamilyRole.Spouse`, a single `headRelation_spouse` (replacing `headRelation_husband`, since what matters is the relation, and gender can be checked on its own), Families.json's `wife` section becomes `spouse`. Words stay sex-specific in the data: player relations and the description's "his wife" or "her husband" check gender.
- [x] `ageDifference` stays the wife's age minus the husband's, whoever heads the household.
- [x] Woman-headed households: `head.femaleChance` about 15, and the spouse chance by the head's gender (about 80 for men, 45 for women), so married women heads and widows are each about 7%. `femaleMinWealth` only applies to an unmarried woman. A married woman heads the household because it's her family's house or trade, so her husband takes her name: her parents share the household's name, and his don't. Her children follow `sonChance`, and her household elder can be from either side.
- [x] A husband helps in his wife's business if he's allowed to, or else has a business of his own in any profession (not only working from home).
- [x] Professions: most male-only locks become rare for women (by frequency rather than a lock), so the player can choose any of them. Midwife, dairymaid, and spinster stay female-only, the knight's men male-only, and helpers' conditions stay as they are.
- [x] Remove the developer-mode override that lets the player choose a gender the data doesn't allow, and allow both genders for the player in the data. The new game screen's developer-only properties go with it. The player is always married.
- [x] Introduction text refers to the spouse and child through the cast (`{spouse.pronoun}` and so on), so it fits either. The player relation's title is available in text as `{<role>.relation}` (such as "husband" or "daughter"). (The introduction has no text yet, so this is the support for it.)
- [x] Rename `CharacterRole` (player or NPC) to `CharacterKind`, since the cast and other roles make the name confusing. The data keys `player` and `npc` stay.
- [x] Save format version 12 (the `wife` role is now `spouse`), round-trip tests, and `Docs/SaveFiles.md`. The village report's roles follow.
- [x] Portrait art, clothing, and modesty checked for a female player and a husband, and for women in the professions newly open to them.

### Testing Tools

- [x] Start options are generic building blocks that work for any event, not checkpoints in the introduction, since the content doesn't exist yet. Saves aren't the way to start partway: a running event is saved by its step index, which changes as content is written, while the options rebuild the state from the current data. In `CommandLineOptions.cs`, `--help`, and `Docs/CommandLine.md`.
- [x] `--new-game`: skips the main menu and character creation with a random player, and `--seed` also sets a new game's random seed, so a test starts with one command and can be repeated.
- [x] `--skip-tutorial`: starts a new game with the tutorial skipped, as a `skipTutorial` step does.
- [x] `--pass <event>` (repeatable): passes one event as skipping does (carrying out its `onSkip` steps and marking it done), so the interface earlier lessons reveal is revealed. `SkipTutorial` becomes a loop over the same helper.
- [x] `--set <target>.<property>[=<value>]` (repeatable): sets a flag or value on `world`, `player`, or the person in a cast part (such as `spouse` or `visitor`), through the same code as a `set` step.
- [x] `--advance <day and time>`: runs the world headless until then (the player living their day like everyone else), then hands it to the player, such as to start just before the knight arrives.
- [x] `--fire <event>` (repeatable): starts an event at once, ignoring its trigger but still filling its roles.
- [x] The start options are applied in a fixed order (skip, pass, set, advance, fire), to a new game and to each village of `--generate-villages`.
- [x] A developer view of events and story state: a sheet opened from a developer-only toolbar button (in `DeveloperBorderStyle`). It reads and changes the world and holds no state of its own.
- [x] In it, every event in the data: its kind, whether it has fired or finished, its cooldowns, and why it isn't firing now (whether it's armed, its trigger is met, and its roles can be filled), with buttons to fire it now (ignoring its trigger), pass it, and arm it again.
- [x] In it, the running events: their subject and roles, the step each is on (index and kind), what a gate is waiting for and until when, hints, and the steps `direct` steps gave roles, with buttons to end one and to pass the gate it's at.
- [x] In it, the world's properties and those of the player's location, editable, whether the tutorial is skipped, what's been revealed, and a button that reveals everything. "Planned" means when events are next checked and when gates' delays and cooldowns end, since random events planned each day are still in Long Term.
- [x] Each person's flags and values, editable, in the developer part of their character sheet, beside the needs and relationships.
- [x] Changes made by developers go through the engine's own code (the setters a `set` step uses, firing, passing as skipping does), followed by the usual check of events, so triggers fire as they would in play. The changes are game state and are saved.
- [x] Headless runs still skip the tutorial by default. A new option runs it headless instead, with a stand-in player who answers each hint at once by reporting the parts it's about as used, so gates waiting for `usedUi` pass. Tested with a small tutorial in the tests.
- [x] An `eventStep` record in the village report: each time an event fires, carries out or passes a step, or ends, with when, giving a timeline of events for tuning their pacing.
- [ ] Look at the events sheet, the flags and values on the character sheet, and `--new-game` in the game (only checked in tests without a window).

### Introduction Content

- [x] The work is split into chunks, each written, tried, and adjusted in its own session, in order: the skeleton (what's hidden at the start and which lesson reveals it, the skip offer, the lesson pattern), the morning of day one, fetching water, the rest of day one, the peddler's appointment, the later days, Crownday, and tuning.
- [x] Story text stays in the world: narration and thoughts never mention the interface, and hints (in the interface font) do all the explaining, tersely.
- [x] Voice: narration in the second person, present tense ("You wake before the bells…"), and thoughts in the first person, short and dry. A beat is at most two paragraphs of two or three sentences.
- [x] Lessons are independent: each triggers on its own condition (a need reaching a level, being out of the house), so doing things in another order never stalls one. Chains only where there's a real dependency, and kept few, since a chain can put a lesson off indefinitely.
- [x] Reminders are timeouts within a lesson (the hint again if the player hasn't acted after a while), not separate events days later. Saving, the main menu, and the settings are a hint each, not lessons.
- [x] The tutorial knows it was skipped through data: a tutorial event whose `onSkip` sets a world flag, which story events check before giving hints.
- [x] The peddler carries the story as well as the appointment lesson: a childhood friend who has come through the village for years. On Foreday they make an appointment for that evening at their camp and bring rumors from the road of a royal knight settling villages to the south, and on Moonday evening they leave early, uneasy. The village hears rumors through the week rather than being surprised at noon on Crownday.
- [x] Before the knight, a reeve ran the village's affairs. Modern players may not know the word, so the text explains it through context (who keeps the accounts and settles quarrels) rather than defining it.
- [x] Tone: quiet everyday warmth through the week, turning cold on Crownday.
- [x] The game starts in spring (the first day of the calendar already is).
- [x] Children are always adults for now, so text about the child doesn't need to allow for their age.
- [x] A player without work never gets the work lesson, which is fine, since Work only appears for a player with work. Clothing and the wardrobe are taught somewhere everyone reaches, such as dressing in the morning, not in the work lesson.
- [x] Draft outline. Dawnday: waking in the dark, the house, the spouse dressing, breakfast, water, work, the best friend in the afternoon, sleep. Foreday: the other chores (a hint each), the peddler's appointment and the first rumor. Highday: washing day, planning around clothes drying. Aftday: "Do it for me", saving and the menu. Duskday: quiet, the rumor grown (from the best friend, or a stranger on the road). Moonday: market, and the peddler leaving ("Keep your head down this week"). Crownday: the rest day, then at the noon bell the knight and his five men ride to the square, he reads a proclamation, takes the best house in the Close (its family turned out offstage), and names the tribute.
- [x] Where the data goes: the tutorial (everything skipping it skips) in SubCorona's `Tutorial.json`, the story's events in `Story.json`, and other events in `Events.json`.
- [x] The story outline, in SubCorona: `Docs/Story.md`, with the week, the cast, the rumors, Crownday, what's hidden and which lesson reveals it, and the lesson pattern. Later sessions add to it.
- [x] Skipping the introduction, offered at its start: `event_intro_start` in `Tutorial.json`, a line of waking and then a choice. Playing sets `tutorialStarted` (every lesson checks it), and skipping sets `tutorialSkipped` (story events check it before giving hints). Headless, narration goes on at once and the stand-in never chooses to skip. A gate that times out ends its hints, so a lesson's reminder stands alone.
- [x] New games start on the first day of a random week (the report shows Late Summer and other seasons), but the introduction is set in spring. Start new games in the first week of spring, or settle what "starts in spring" means. The calendar has an optional `startSeason` and `startWeek` (random without them), and Calendar.json starts in early spring.
- [x] The player is already hungry when they wake (hunger reaches `level_hungry` around 3:00), so a hunger lesson triggered on the level fires right after the skip offer. Tune hunger's start level, or trigger the lesson on breakfast instead. It waits for the log lesson, and for the player to be hungry.
- [x] In play, the skip offer comes as the player wakes and puts their sleep's steps (changing out of night clothes) on hold. Check what they're wearing when it ends, since the waking lesson teaches dressing. The held step was being lost (counted as done with its tasks dropped, then failing). An event taking over the player now leaves their steps on hold for them to take up, so they start the morning in night clothes with changing out of them among their steps.
- [ ] The reeve is the oldest head of a village household, which is in their thirties in a few villages (12 of 500). Decide whether that's fine, or whether the village should always have an older household.
- [x] Waking: a look around the house in the player's thoughts (the location screen, the basics of a place), about 10 minutes while the spouse wakes and dresses and is kept from starting anything else. Dressing, the wardrobe, and modesty here, since everyone reaches it.
- [x] The household member: people, talking, and the character sheet, kept home until the player leaves. The player can talk with someone an event keeps waiting with them.
- [x] The log and the shortcuts (hotkeys, numbered choices, what the player can start).
- [x] Hunger: needs, and starting one from the left column. Other needs are introduced as they get low.
- [ ] The morning's text (the thoughts and hints of waking, the household member, the log, and hunger) is a draft until the author has gone over it.
- [x] Look at the morning in the game: the location and wardrobe hints showing at once, the player's step for changing out of night clothes beside the wardrobe hint, and the spouse kept at home while the player talks with them. The author's playthrough led to the items below.
- [x] Hints one at a time, the first whose part is shown. A "do" hint (no close button) stays until the player does what it asks, so it needs no reminder; a "read" hint (`close`) is closed by the player, and the event waits for it.
- [x] The hint card has a tail pointing at its part, on the side facing it, and takes clicks over the title bar (the wardrobe hint's close button did nothing).
- [x] Hints and `usedUi` gates can be about one role's controls (`role`), so the talk hint points at the spouse's button, not another family member's.
- [x] New parts for the lessons to walk through: `outfits`, `closeSheet`, `chat`, `endConversation`, and `personSheet`.
- [x] The spouse is introduced as "my wife, Constance" and then named by first name, and names in narration (and narration in the log) are links to character sheets once the character sheet is revealed.
- [x] The morning's lessons rewritten a step at a time: opening and changing in the wardrobe and closing it, talking, chatting, and leaving the conversation without mention of time before it's open, the character sheets and closing them, Start and closing it, and doing the steps after starting hunger.
- [ ] Look at the reworked morning in the game: the hint tails, one hint at a time, and whether the new steps read well.
- [x] Third playthrough: the player's steps (what's left of waking) are hidden until the waking lesson asks them to dress (`steps` is now a part the tutorial reveals). How the last action went is cleared once the player does something else that takes time. The log hint, the first the player closes, says to close it.
- [x] Second playthrough: "Time I was dressed." now comes after More, as its own thought, and the waking thought no longer passes ten minutes. The hint about the ways out pointed at `paths`, which a house doesn't have (only `places`), so it was never shown and the lesson stalled before revealing the wardrobe. It's gone. `--play-tutorial` now warns when a hint points at a part that's still hidden (`UiParts.IsHidden`, checked against the views' hidden parts by a test), though it can't tell a part the place doesn't have.
- [ ] Villagers wake nearly famished (the player at 77 to 92 hunger in the first seeds), since hunger builds all night. Consider it when tuning.
- [ ] The spouse is kept waiting at home without eating until the player leaves (or three hours pass). Check that it reads well, and whether they should eat breakfast with the player.
- [x] Fetching water: household chores in Concerns, the status sheet, the map and a destination before leaving, walking at the first exit, the inventory and carrying a bundle, and carrying out steps. Three beats, each on its own happening: chores after breakfast, setting out once the bucket is made, and the water on reaching it. The rest of the household leaves the water to the player until they've put theirs away, or until mid-afternoon.
- [ ] The water's text (the thoughts and hints of chores, setting out, and the water) is a draft until the author has gone over it.
- [ ] Look at fetching water in the game: the chores lesson after breakfast, the destination and map hints, the exit hints at home and outside, and the last hint about leaving a chore partway.
- [x] Pressing a step that takes no time (such as putting the water away) didn't check events, so what it finished waited for the player's next action. Events are now checked after any of the player's steps are carried out for them or pressed.
- [ ] A gate passed over because its `when` isn't met doesn't end the hints before it, so the hint stays up. The water lessons avoid it (only the hints have a `when`). Decide whether such a gate should end them.
- [ ] The headless stand-in (`--play-tutorial`) only reports the parts a hint points at: it doesn't start the chore a hint points at, and drops its steps once an event's narration puts them on hold. So it gets through the water lessons only when it happens to fetch water itself (15 of 50 villages finish them). The tests walk through all of it.
- [x] Second look at water: Start is revealed and explained after breakfast, at the end of the hunger lesson, as another way to begin things (eating among them), not in the log lesson, whose keys hint now points at the character button. The chores lesson waits for the hunger lesson.
- [x] A hint whose part is scrolled out of view held back with nothing to say what to do. It's now still the hint shown, pinned inside the edge of the scrolled area the part is past, with its tail pointing that way, until the part is scrolled into view.
- [x] The walk-home hint was on the destination, though it asked the player to walk. The destination now gets a hint the player closes (clearing it, and that heading elsewhere gives up the chore), then a hint at the exit the arrow marks. That exit is a new part, `way`, which the setting-out hints use too, rather than the whole list of paths or places.
- [x] Work: work clothes and work in Concerns, for a player with work. On a working day before 17:00, once no other lesson is underway (in play, as the water ends): Work in Concerns, the work clothes from home (changed into there, or taken along for work that changes there), the way to work and changing in the inventory if needed, then the steps, which show what the work needs next whatever the profession.
- [x] Socializing, once it's half gone: the villagers sheet, friends, sightings, and following. Once the day's work is done (or from 17:00), the best friend goes home to wait, and the player finds them through their sheet's relationships and the villagers sheet, is told about asking where people were last seen, chats, and is told about following. Socializing is raised to 44 at noon on day one, so it's half gone by mid-afternoon.
- [x] Fatigue and sleep, in the evening. From 20:00, once tired: Fatigue, home, night clothes, Sleep.
- [x] Time: the clock, the day dial, the bells, waiting, and stopping time. Right after breakfast, ahead of the chores, all read hints.
- [x] Lessons that could overlap take turns: from breakfast on, each checks and holds the `lessonUnderway` world flag, and any gate the player could leave unmet for good gives the lesson up after a while (including the water's, which now gives up if the chore is never started, the bucket never taken, or the water set aside on the way).
- [ ] The rest of day one's text (the thoughts and hints of time, work, socializing, and fatigue) is a draft until the author has gone over it.
- [ ] Look at the rest of day one in the game: time after breakfast before the chores, work after the water (including a profession that changes at home and works elsewhere, and one that takes the clothes along), the best friend waiting at home after work, and going to bed.
- [ ] The give-up timeouts (two hours on a walk, an hour at the water or to talk with the friend, three hours to find the friend) are guesses. Tune them once the lessons have been played.
- [x] With work, socializing came around 17:00, after the working day, leaving the player nothing to do once the work was done. It now comes at noon (friendDue makes the player lonely then), and sends the player back to work after.
- [x] Sightings were taught by a hint the player closes. Now the best friend is seen at the square by a witness, and the player goes there and asks the witness after them (new `askAbout` and `askDoing` parts), then finds the friend's home in the villagers sheet. Your friends come before setting out, and the villagers sheet after asking.
- [x] The witness can only say which way the best friend went (a sighting records the next place on someone's way), so the lesson guesses "Home, most likely". Decide whether people should be able to tell that someone was heading home, or whatever else someone could plainly see. Done: people who part after talking now tell each other where they're off to, and the friend chats with the witness before heading home.
- [ ] The household lesson's chat hint says "Everything said here takes a few minutes", but chatting takes half an hour (`chatMinutes`).
- [x] Work time lost when something stops it partway: stopping time or being asked to chat dropped the rest of the hour the Work button had taken, so the day's work ended short (7 hours, 43 minutes of 8) and picking it up again did nothing. Dropped tasks now give their time back, and the step's button shows no more than what's left.
- [x] Hint rings keep pulsing while they're shown, and a hint's close button is the sheets' red X.
- [x] The work lesson's closing hints: Work's bar, the way to work, the button in the steps, and Keep going after the first stretch (a new `keepGoing` part), in place of the hint about the steps. A closed hint now also goes when the player uses the part it's about, so a hint on the way can't be left waiting once it's gone.
- [x] Passing several lessons at once (`--pass`, or the tests) let a lesson started by one be cleared by the others' `onSkip`. They're now all passed before any event can fire.
- [ ] Changing into work clothes at home in the wardrobe, leaving the day clothes there, makes work anywhere else fail as soon as the player leaves ("Missing"), since the steps need the replaced clothes at hand to change back. Decide how the player should be kept out of that (carry what's taken off when changing into work clothes, let the player change back by hand at home, or say so in the lesson).
- [ ] Clicking Fetching water away from home leaves the bucket until the player gets home, and the chores lesson gives up after two hours if they don't. Check whether that reads well in play.
- [ ] Meeting the visitor through an appointment: making one, setting off, meeting, and appointments in Concerns.
- [x] The square was named "the square" in the hints, but the Go to menu names it (Village Green, Market Cross, or Hall Square). Hints can now name the town's quarter of a kind (`{quarter.square}`).
- [x] Heading off to the square from work failed the work ("you left before it was done"). Choosing a destination while doing steps where the player is (such as work) now asks first whether to give them up, as it does for a destination the steps chose.
- [x] The Have you seen hint names the friend in full, in case two share a first name.
- [x] The villagers sheet hint points at Head there beside the friend's family (a new `headThere` part, which is a family's), then a separate hint says to close the sheet.
- [x] The work hints said to click Work, but it's the button beside it (Start, or Carry on).
- [x] A shared chore others in the household plan to finish said "Done for today" though it wasn't (water at 3 of 4). It now says someone else in the household is seeing to the rest.
- [x] Day one runs out of things to do by early evening (work, socializing, eating, and the chores done before 19:00, with fatigue not until 20:00). Fill the time, or send the player exploring. Supper and exploring now fill the evening.
- [x] Supper: on the first day the rest of the household leaves the last half hour of cooking to the player (a new conditional `heldBack` on time quotas), who cooks it, and the household gathers to eat.
- [x] Exploring: on the first evening, after supper, the whole map, choosing the churchyard on it, and walking there. The setting-out map hint now says there'll be time to look around in the evening.
- [ ] Supper and exploring's text is a draft until the author has gone over it.
- [ ] Washing day on Highday, and planning around clothes while they dry.
- [ ] Market day on Moonday.
- [ ] The rest day.
- [ ] Being interrupted: being asked to chat, and appointments coming due.
- [x] A happening for the player being asked (to chat, or a question), so the lesson on being interrupted can trigger on it. `asked` (`chat`, `question`, `appointment` for being asked to start one, or `any`), seen as it's put to the player, and while headless as the game answers for the stand-in.
- [ ] Being asked whether to set off for an appointment that's coming due isn't an `asked` happening (it's the player's own step, not someone asking). If the lesson on being interrupted needs to trigger on it, add a happening for it (or check whether a condition on the player's steps covers it).
- [ ] "Do it for me" and "Do it all for me", late in the tutorial.
- [ ] The main menu, saving and quick save, and the settings (text size, how fast time passes).
- [ ] Reminders for the harder parts.
- [ ] Introducing the world along the way, without a lore dump.
- [x] Group roles: a role in `people` with `all: true` is filled with everyone who meets its `who` (none still lets the event fire). A `direct` to it directs each of them (with `waits`, waiting for all), and a `set` on it sets each. It can't be named in text or given a cast part, and is saved as a list on the running event. For the tribute, the villagers (not the knight's household, anyone away, or anyone asleep) are directed to the square around 11:30 and wait there until a world flag is set, forced so nothing draws them into chatting on the way. They're let go when the event ends.
- [x] The player is always forced to the tribute on Crownday, with a forced walk that stops at each quarter as usual. That can change later, once missing it has consequences.
- [x] The reeve is a cast part: an older villager of some standing, chosen from the village's households, who keeps their own home and trade (a reeve was a villager chosen to hold the office alongside their own work). The player can meet them during the week, and on Crownday the knight sets them aside in front of everyone, which explains the office without defining it. What they do after that (bitter, quietly resisting, or kept on as the knight's mouthpiece) is for the story after the introduction.
- [ ] The knight's arrival at noon on Crownday, a narrative first tribute, and his men moving in.
- [ ] Play through it and adjust the pacing and wording.
- [ ] Make sure the village report and `--simulate-days` still work with the introduction: skipping it (the knight's arrival and other story events still run), and running it headless, adjusting the stand-in player to fit the lessons.
- [x] The work lesson's hint about the button in the steps came while the player was still at home. It now waits until they're at work.
- [x] Clicking Head there didn't clear its hint until the villagers sheet closed, since its use didn't refresh the hints.
- [x] The supper lesson made cooking sound like eating. It now explains that cooking gets food ready for meals to come.
- [x] Hints can point at the button for one kind of outfit in the wardrobe (`outfit.everyday`, `outfit.work`, `outfit.night`, `outfit.nothing`). The waking and fatigue lessons point at the everyday and night clothes buttons.
- [x] A player whose work opens late (a brewer, from noon) could start work before its hours, and then no time passed working, stuck at none of the day's work done: the shift is chosen when the work starts, and it's 0 outside its hours. The player can no longer start a quota need outside its hours (or with too little of them left to get there), and the note gives their profession's hours. A new `open` steps check lets the work lesson wait until the player's work is open.
- [x] A hint's card and ring could be out of place, the wrong size, or missing until the mouse moved or the wheel scrolled, since they were only placed after layout passes, and a sheet sliding in, a part loaded after the pass, or a sheet closing don't lay anything out. They're now checked each frame while a hint is shown.
- [x] An event that started while the player walked from one place to the next failed as soon as they arrived ("Couldn't finish "Busy": you left before it was done"), since its steps started where they set out from. They now start where the player arrives. On day one, the supper lesson failed this way, which left `lessonUnderway` set, so no lesson came after it, not even fatigue, which reveals sleep.
- [x] Each lesson that sets `lessonUnderway` (time, water, work, socializing, supper, exploring, and fatigue) clears it, marks itself done, and reveals what it would have in `finally`, so a lesson that fails can't hold up the rest.

### Cleanup

- [ ] Move items that turn out to be about later events (random events, side stories) to Long Term.
