# Data Files

The game reads its data from the `Data` folder next to the executable. Mods can change it (see [Mods.md](Mods.md)).

## Files and Sections

Every `.json` file in the data folder and its subfolders is read, in order of their paths. File names don't matter: each file is an object whose properties are **sections**, and any section can be in any file.

* A **list section** is a list of items, each with an `id`. Lists with the same name are joined, in file order. An id already used in the list is an error.
* A **settings section** is an object. Objects with the same name are joined property by property. A property already set by another file is an error.
* `comments` isn't a section. It's an optional string saying what the file is for, for the people editing the data, and the game ignores it. Objects in the data can have comments too (see General Rules).

Problems are reported against the file holding the item or setting they're about.

| Section | Kind | Holds |
|---|---|---|
| `game` | settings | [Game](#game) |
| `properties` | list | [Character Property](#character-property) |
| `templates` | list | [Character Template](#character-template) |
| `clothingSlots` | list | [Clothing Slot](#clothing-slot). Optional. |
| `clothingBulks` | list | [Clothing Bulk](#clothing-bulk). Optional. |
| `clothingSettings` | settings | [Clothing Settings](#clothing-settings). Optional. |
| `clothingLayers` | list | [Clothing Layer](#clothing-layer). Optional. |
| `clothingColors` | list | [Clothing Color](#clothing-color). Optional, unless a clothing item has `colors`. |
| `clothing` | list | [Clothing Item](#clothing-item). Optional. |
| `outfits` | list | [Outfit](#outfit). Optional. |
| `modestyRules` | list | [Modesty Rule](#modesty-rule). Optional. |
| `modestySettings` | settings | [Modesty Settings](#modesty-settings). Optional (each setting at its default). |
| `professions` | list | [Profession](#profession) |
| `families` | settings | [Families](#families) |
| `households` | list | [Household Template](#household-template). Optional. |
| `cast` | list | [Cast Part](#cast-part). Optional. |
| `relationships` | settings | [Relationships](#relationships) |
| `village` | settings | [Village](#village-settings) |
| `quarterKinds` | list | [Quarter Kind](#quarter-kind) |
| `layouts` | list | [Layout](#layout) |
| `features` | list | [Map Feature](#map-feature). Optional. |
| `quarters` | list | [Quarter](#quarter) |
| `houses` | list | [House](#house) |
| `businesses` | list | [Business Place](#business-place) |
| `calendar` | settings | [Calendar](#calendar-settings) |
| `days`, `weeks`, `seasons` | list | [Calendar Item](#calendar-item) |
| `dayParts` | list | [Day Part](#day-part) |
| `specialDays` | list | [Special Day](#special-day). Optional. |
| `skies` | list | [Sky](#sky). Optional. |
| `schedules` | settings | [Schedules](#schedules-settings). Optional; without it, people stay at home. |
| `needs` | list | [Need](#need). Optional. |
| `stepLists` | list | [Step List](#step-list). Optional. |
| `events` | list | [Event](#event). Optional. |
| `urgencyFactors` | list | [Urgency Factor](#urgency-factor). Optional. |
| `travelTimeFactors` | list | [Travel Time Factor](#travel-time-factor). Optional. |
| `portraits` | settings | [Portraits](#portraits-settings). Optional; without it, characters have no portraits. |
| `portraitColors` | list | [Portrait Color](#portrait-color). Optional. |
| `portraitScales` | list | [Portrait Scale](#portrait-scale). Optional. |
| `portraitOffsets` | list | [Portrait Offset](#portrait-offset). Optional. |
| `portraitShapeSets` | list | [Portrait Shape Set](#portrait-shape-set). Optional. |
| `portraitLayers` | list | [Portrait Layer](#portrait-layer). Required with `portraits`. |
| `theme` | settings | [Theme Settings](#theme-settings). Optional; without it, the game uses its built-in theme. |
| `icons` | list | [Game Icon](#game-icon). Optional, unless something refers to one. |

## General Rules

* Files are JSON. Comments and trailing commas are allowed.
* Property names are camelCase, but matching ignores case. An unknown property is an error.
* Every object described by a table below (an item, a settings section, or an object inside one) can also have an optional `comments` string, which can be empty. It's for the people editing the data, and the game ignores it. Maps and lists can't have comments. A settings section's `comments` is joined like its other properties, so only one file can set it.
* A property is required unless marked optional. A required property can't be `null`, and list items can't be `null`.
* Text must be filled in (not empty or only whitespace), and lists and maps must not be empty, unless marked otherwise.
* Ids are case-sensitive and unique within their list.
* Wherever a list of strings is expected, a single string can be written for a list of one.
* Any problem stops the data from loading, and every problem found is reported.

A **chance** is a percentage from 0 to 100. A **wealth level** is `veryLow`, `low`, `medium`, or `high`, worth 1, 2, 4, and 8.

## Shared Types

#### Frequency

A string saying how common an item is when chosen at random: `common`, `uncommon`, `rare`, or `veryRare`, optionally followed by `+`, `++`, `-`, or `--`, as in `rare++`. In a list, the uncommon items share the uncommon chance (see [Frequency Chances](#frequency-chances)) equally, the rare and very rare items share theirs, and the common items share the rest. A frequency with no items gives its chance to the common items, or, if there are none, to the other frequencies in proportion. Each step then multiplies or divides an item's chance by the `stepMultiplier`, and the chances are scaled to add up to 100. Shares are worked out from the whole list; items that can't be chosen (conditions not met, a limit reached, already used) are left out, and the rest keep their chances compared to each other.

#### Long Text

Text of a sentence or more.

| Property | Type | Notes |
|---|---|---|
| `text` | string | The text. |
| `ai` | boolean | Whether AI wrote the text. Not used by the game. |

#### Integer Range

| Property | Type | Notes |
|---|---|---|
| `minimum` | integer | The lowest number. |
| `maximum` | integer | At least `minimum`. |
| `shape` | [Shape](#shape) | Optional. Weights the numbers by their order. Without it, every number is equally likely. |

#### Duration Range

A range of lengths of time, chosen as a whole number of minutes.

| Property | Type | Notes |
|---|---|---|
| `minimum` | [Duration](#duration) | The shortest. |
| `maximum` | [Duration](#duration) | At least `minimum`. |
| `shape` | [Shape](#shape) | Optional. Weights the numbers of minutes by their order. Without it, every number is equally likely. |

#### Shape

Weights an ordered list by a bell curve.

| Property | Type | Notes |
|---|---|---|
| `peak` | string | `low`, `middle`, or `high`: the first, middle, or last item is the most likely. Each `+` or `-` (up to two) moves the peak a tenth of the way along the list. `low` can't move down, and `high` can't move up. |
| `mostWithin` | number | More than 0. About two-thirds of choices fall within this many steps of the peak. |

#### Weighted Value

| Property | Type | Notes |
|---|---|---|
| `value` | string | The value. |
| `frequency` | [Frequency](#frequency) | Optional (`common`). How often it's chosen. |

#### Condition

A condition on the values of the character (`self`), the other character (`other`), the location, and the world, and on the steps being carried out. It's met when every part it has is met, and has at least one. Where a condition is used, its notes say which parts it can check, and who and where they are; any other part is an error. A part on a subject that isn't there, such as `other` when there's no other character, isn't met. Conditions in steps (`when`, `who`, and `until`, and options' `when`) and in events' triggers and roles are about people in the world, so their character checks can also check `needs`, `cast`, and the `asleep` and `away` flags, and their location checks `people`.

| Property | Type | Notes |
|---|---|---|
| `self` | [Character Check](#character-check) | Optional. Values the character must have. |
| `other` | [Character Check](#character-check) | Optional. Values the other character must have. Its `flags` can also list `household`, set when they're in the character's household, and `friend`, set when they're one of the character's friends (a [Relationships](#relationships) score of at least `friendScore`). |
| `location` | [Location Check](#location-check) | Optional. Values the location must have. |
| `world` | [World Check](#world-check) | Optional. Values the world must have. |
| `steps` | [Steps Check](#steps-check) | Optional. What must be true of the steps being carried out. |
| `not` | [Condition](#condition) | Optional. Met when this condition isn't. |
| `any` | list of [Condition](#condition) | Optional. At least one item. Met when at least one of these conditions is. |

#### Character Check

Values a character must have: their character properties (see [Character Property](#character-property)). It has at least one of its settings, and is met when every part it has is met.

| Property | Type | Notes |
|---|---|---|
| `values` | map of string to list of string | Optional. Each key is a value list property, with its value ids or value group ids (see [Character Value](#character-value)), or outside templates, an integer property with `groups`, with group ids. Met when every listed property has one of its listed values. A property with no value never meets it. |
| `notValues` | map of string to list of string | Optional. Like `values`, but met when every listed property has a value that isn't listed. |
| `flags` | map of string to boolean | Optional. Each key is a flag property, or where the characters are people in the world (see [Condition](#condition)), `asleep`, set while the character is asleep, or `away`, set while they're beyond the village (in a quarter of a kind whose `area` is `beyond`). Met when each is set (true) or not set (false). |
| `numbers` | map of string to [Number Range](#number-range) | Optional. Each key is an integer property. Met when each has a number in its range. |
| `needs` | map of string to [Need Check](#need-check) | Optional. Only where the characters are people in the world (see [Condition](#condition)). Each key is a need id. Met when each need meets its check. A need the character doesn't have never meets it. |
| `cast` | map of string to boolean | Optional. Only where the characters are people in the world (see [Condition](#condition)). Each key is the id of a [Cast Part](#cast-part). Met when the character fills each part (true) or doesn't (false). |
| `hidden` | list of string | Optional. Only where noted (in templates). Unique property ids that must have no visible value. Character templates can also list `clothing`. In templates, a property whose value is obscured counts as having no value. |

#### Need Check

What a need must be. Has at least one of its settings: `levels` and `value` for a level need, and `done` and `met` for a quota need. Met when every part it has is met.

| Property | Type | Notes |
|---|---|---|
| `levels` | list of string | Optional. Level needs only. At least one item, unique. Ids of the need's levels (see [Level](#level)). Met when the need is at one of them: the last level at or below its level. A need below all its levels is at none. |
| `value` | [Number Range](#number-range) | Optional. Level needs only. Met when the need's level, rounded down, is in the range. |
| `done` | [Amount Range](#amount-range) | Optional. Quota needs only. Met when what's done of the quota this period (by the family, for one it shares) is in the range: minutes, or runs for a quota measured in runs. |
| `met` | boolean | Optional. Quota needs only. Met when this is whether the quota for the period is met (by the family, for one it shares). |

#### Amount Range

A range of minutes or of a count. Each end is a [Duration](#duration), whose number of minutes is the count for a count.

| Property | Type | Notes |
|---|---|---|
| `minimum` | [Duration](#duration) | Optional (no lower limit). The lowest allowed. |
| `maximum` | [Duration](#duration) | Optional (no upper limit). At least `minimum`. The highest allowed. Has at least one of `minimum` and `maximum`. |

#### Location Check

Values a location must have: its location properties (see [Character Property](#character-property)), and who must be there. Like a [Character Check](#character-check), without `hidden` and `needs`.

| Property | Type | Notes |
|---|---|---|
| `values` | map of string to list of string | Optional. As for a [Character Check](#character-check), with value list location properties. |
| `notValues` | map of string to list of string | Optional. As for a [Character Check](#character-check). |
| `flags` | map of string to boolean | Optional. As for a [Character Check](#character-check), with flag location properties. |
| `numbers` | map of string to [Number Range](#number-range) | Optional. As for a [Character Check](#character-check), with integer location properties. |
| `people` | [Character Check](#character-check) | Optional. Only where the characters are people in the world (see [Condition](#condition)). Met when someone at the location other than the character meets it. |

#### World Check

Values the world must have: its world properties (see [Character Property](#character-property)), and the calendar's values at the time. Like a [Character Check](#character-check), without `hidden`. Its `values` can also list `season`, `week` (the week of the season), `day` (the day of the week), `specialDay` (met by any of the day's special days, and with no value on other days), `dayPart`, and `sky`, with the ids of the calendar's items, and its `numbers` can also list `gameDay` (the day of the game, 1 on the day it starts), and `gameWeek` (1 for the game's first seven days, 2 for the next seven, and so on).

| Property | Type | Notes |
|---|---|---|
| `values` | map of string to list of string | Optional. As for a [Character Check](#character-check), with value list world properties and the calendar's values. |
| `notValues` | map of string to list of string | Optional. As for a [Character Check](#character-check). |
| `flags` | map of string to boolean | Optional. As for a [Character Check](#character-check), with flag world properties. |
| `numbers` | map of string to [Number Range](#number-range) | Optional. As for a [Character Check](#character-check), with integer world properties and the calendar's numbers. |
| `time` | [Time Range](#time-range) | Optional. Met when the time of day is in the range. |

#### Time Range

Times of day from `start` up to `end`, wrapping past midnight when `end` is before `start`. Each is a [Duration](#duration), the time since midnight. Has at least one of them, and they aren't the same time of day.

| Property | Type | Notes |
|---|---|---|
| `start` | [Duration](#duration) | Optional (midnight). Less than 24 hours. The time of day it starts at. |
| `end` | [Duration](#duration) | Optional (midnight at the end of the day). From 1 minute to 24 hours. The time of day it ends at, which isn't in it. |

#### Number Range

| Property | Type | Notes |
|---|---|---|
| `minimum` | integer | Optional (no lower limit). The lowest number allowed. |
| `maximum` | integer | Optional (no upper limit). At least `minimum`. The highest number allowed. Has at least one of `minimum` and `maximum`. |

#### Frequency Override

| Property | Type | Notes |
|---|---|---|
| `when` | [Condition](#condition) | Checks `self`. When the override applies. |
| `frequency` | [Frequency](#frequency) | Used in place of the usual frequency when `when` is met. |

In a list of overrides, the first whose condition is met is used. The item then has the chance an item of the new frequency has among the list's usual frequencies, and the chances are scaled to add up to 100.

#### Template

A string with placeholders. `{id}` is replaced by the visible value of the property with that id (its text, number, or value `title`), or by the text of the template with that id. `{id.name}` is replaced by the `name` entry of the `text` of a value list property's value. Either can end with `:first_upper`, which capitalizes the first character. Literal braces are written `{{` and `}}`. Every placeholder must name a property or template, and a named entry must exist on every value the variant's condition allows. A template can't use itself, directly or through other templates. In the result, runs of spaces become one, and spaces at the ends or before `.`, `,`, `;`, `:`, `!`, or `?` are removed.

#### Other Person Text

The `text` of a [Long Text](#long-text) the player is shown that can name the other person in what they're doing: the one they're asking or talking with, the one asking them, or the other of an appointment. It's a [Template](#template) whose only placeholder is `other`. `{other}` is their name (or "you" for the player, or "someone" if no one is known). `{other.x}` is what the character placeholder `{x}` would be for them (see [Template](#template)), as far as can be seen through their clothing, such as `{other.subject}` for a character template or `{other.gender.pronoun}` for the `pronoun` text of their gender. `{other.relation}` is how they're related to the player, from the first [Player Relation](#player-relation) whose `when` is met, or their name if they're not in the player's family or none is met. Either can end with `:first_upper`. What `x` names must be a character property or template (other than `relation`), and a named entry must exist on every value of the property.

#### Hours

The hours of the day something happens in.

| Property | Type | Notes |
|---|---|---|
| `start` | integer | From 0 to 23. The hour it starts. |
| `end` | integer | From 1 to 24 (midnight), and different from `start`. An end before the start runs past midnight. |
| `days` | list of string | Optional (every day). Only where noted. Day ids, each listed once. |
| `onSpecialDays` | boolean | Optional (true). Only where noted. |

## Game

#### Game

The `game` settings section.

| Property | Type | Notes |
|---|---|---|
| `title` | string | Mods can't change it. The game's name. |
| `description` | [Long Text](#long-text) | Shown when choosing a game to play. |
| `icon` | string | Optional. Path of the application icon, relative to the data folder. Not rooted, and no invalid path characters. Mods can't change it. |
| `frequencyChances` | [Frequency Chances](#frequency-chances) | Optional. The chance of each frequency. |
| `lowChanceWarning` | number | Optional. At least 0 and less than 100. A warning is logged when the data loads for every character value with this chance or less of being chosen, for each role. |

#### Frequency Chances

Percentages. `uncommon`, `rare`, and `veryRare` together must be less than 100.

| Property | Type | Notes |
|---|---|---|
| `uncommon` | number | Optional (20). At least 0. The chance shared by the uncommon items in a list. |
| `rare` | number | Optional (5). At least 0. The chance shared by the rare items in a list. |
| `veryRare` | number | Optional (0.5). At least 0. The chance shared by the very rare items in a list. |
| `stepMultiplier` | number | Optional (1.5). At least 1. How much each `+` multiplies a chance by, and each `-` divides it by. |

## Characters

#### Character Property

| Property | Type | Notes |
|---|---|---|
| `id` | string | Unique within `properties`, and not `clothing` or a value the world, the other character, or every character in the world has of its own (see [World Check](#world-check), [Condition](#condition), and [Character Check](#character-check)). |
| `title` | string | Shown on the new game screen. |
| `type` | string | `string`, `integer`, `valueList`, or `flag`. A flag is set or not, and has no value while it isn't set. |
| `on` | string | Optional (`character`). `character`, `location`, or `world`. What the property is a value of: each character, each location, or the world. |
| `role` | string | Optional. See [Roles](#roles). |
| `when` | [Condition](#condition) | Optional. Checks `self`. A character only has the property when it's met. |
| `setByGame` | boolean | Optional (false). The game sets the value, and it isn't shown on the new game screen. |
| `follows` | string | Optional. Another property's id. This property comes right after it (see Order). No two properties can follow the same one. |
| `values` | list of [Character Value](#character-value) | Value lists only, and required for them unless the property has the `profession` role, whose values are the professions. |
| `shape` | [Shape](#shape) | Optional. Value lists only. Weights the allowed values by their order instead of by frequency. The values must then all be common, without `frequencyWhen`. |
| `sortByTitle` | boolean | Optional (false). Value lists only. Lists the values alphabetically when choosing one. |
| `range` | [Integer Range](#integer-range) | Integers only. Optional if both `player` and `npc` have one. |
| `groups` | list of [Integer Group](#integer-group) | Optional. Integers only. Named parts of the numbers that conditions can use. Groups can't overlap; a number in no group counts as no value. |
| `defaults` | [String Defaults](#string-defaults) | Optional. Strings only. |
| `player` | [Character Kind Settings](#character-kind-settings) | Optional. Replaces settings for the player. |
| `npc` | [Character Kind Settings](#character-kind-settings) | Optional. Replaces settings for everyone else. |
| `regions` | list of string | Optional (none). Unique clothing slot ids, when there are clothing slots: the regions of the body the property shows on. Worn clothing hides a value when it covers every one of them at least as much as the value's prominence (string and integer values have a prominence of 10). How much a region is covered is the most `coverage` any worn piece gives it. Without regions, clothing never hides the property. |
| `form` | boolean | Optional (false). Whether the property is about the form of the body, such as a paunch or broad shoulders: only worn clothing whose `bulk` has `hidesForm` counts toward hiding it. |

A flag character property must have `setByGame`, and characters start without it. A location or world property only has `id`, `title`, `type`, `on`, and for a value list, `values` (each with only `id`, `title`, and `text`). It starts without a value (or at 0, for an integer) until the game sets it, and conditions check it with `location` or `world`.

A value list property picks a value, by frequency or shape, from those whose conditions are met, and picks again when its value's condition stops being met. An integer picks a number in its range. A string picks a default, or is blank. On the new game screen, the player must fill in every string property they have; a property is hidden while it has no value or only one possible value.

**Order.** A property **depends on** the properties its conditions, its values' conditions and `frequencyWhen` conditions, and its defaults' `keyedBy` use. Properties are chosen and shown in an order where each comes after what it depends on, a property with `follows` comes right after the one it follows (which waits for its follower's dependencies too), and otherwise in the order listed. A property can't depend on itself, directly or indirectly.

#### Character Value

| Property | Type | Notes |
|---|---|---|
| `id` | string | Unique within the property. |
| `title` | string | Shown on the new game screen, and in templates by `{id}`. |
| `role` | string | Optional. See [Roles](#roles). |
| `groups` | list of string | Optional. Groups the value is in. A condition listing a group id means every value in the group. A group can't be the id of one of the property's values. |
| `frequency` | [Frequency](#frequency) | Optional (`common`). How often it's chosen. |
| `frequencyWhen` | list of [Frequency Override](#frequency-override) | Optional. Frequencies that replace `frequency` when their conditions are met. |
| `text` | map of string to string | Optional. Named text for templates. For a value with the `male` or `female` role, the game also uses its `possessive`, if it has one, such as "her", to describe things that are theirs, such as "her home". |
| `when` | [Condition](#condition) | Optional. Checks `self`. A character can only have the value when it's met. |
| `prominence` | integer | Optional (10). From 1 to 10: how much clothing must cover the property's `regions` to hide the value. Only allowed when the property has `regions`. |

#### Integer Group

| Property | Type | Notes |
|---|---|---|
| `id` | string | Unique within `groups`. |
| `minimum` | integer | Optional (no lower limit). The lowest number in the group. |
| `maximum` | integer | Optional (no upper limit). At least `minimum`. |

#### String Defaults

Has `values`, or `keyedBy` with `valuesByKey`. A list whose key is a value of the `profession` property can come from that profession's `defaults` instead of `valuesByKey`.

| Property | Type | Notes |
|---|---|---|
| `values` | list of [Weighted Value](#weighted-value) | Optional. The defaults to pick from. |
| `keyedBy` | string | Optional. A value list property. Its value picks the list, and a new default is picked when it changes. |
| `valuesByKey` | map of string to list of [Weighted Value](#weighted-value) | Optional. Each key is a value of `keyedBy`. Unless there are `otherValues`, every value `keyedBy` can have (for each role using these defaults) needs a list. |
| `otherValues` | list of [Weighted Value](#weighted-value) | Optional. Keyed defaults only. Used for keys without a list, and what randomizing just this property on the new game screen picks from. |

#### Character Kind Settings

Each setting is only allowed for the property type it applies to, and replaces the property's setting of the same name.

| Property | Type | Notes |
|---|---|---|
| `values` | list of string | Optional. Value lists only. The value ids allowed. Can be empty, in which case that kind of character never has the property. |
| `range` | [Integer Range](#integer-range) | Optional. Integers only. |
| `defaults` | [String Defaults](#string-defaults) | Optional. Strings only. |

#### Character Template

Has `template` or `variants`. The ids `fullName` and `description` must exist. Their templates can also use `{clothing}`, without a named entry: in `description` and the templates it uses, the `description` of each piece of clothing worn that can be seen (see [Clothing Layer](#clothing-layer)), in the order of the first slot each takes in `clothingSlots` and then from the outermost layer in, joined into a list such as "a, b, and c". It has no visible value when nothing is worn, or in `fullName`.

| Property | Type | Notes |
|---|---|---|
| `id` | string | Unique within `templates`, not a property id, and not `clothing`. |
| `template` | string | Optional. [Template](#template). The text, for a template without variants. |
| `variants` | list of [Template Variant](#template-variant) | Optional. The first variant whose `when` is met is used. |

#### Template Variant

| Property | Type | Notes |
|---|---|---|
| `when` | [Condition](#condition) | Optional. Checks `self`, which can use `hidden`. Without it, the variant is always used. |
| `template` | string | [Template](#template). Can be empty. The text. |

A template whose variants' conditions are all unmet is empty.

### Roles

The game finds the properties and values it depends on by their `role`. Each role is used by exactly one property, of the given type, whose values must include one of each value role. Values can only have roles in these properties.

| Role | Type | Value roles |
|---|---|---|
| `gender` | `valueList` | `male`, `female` |
| `age` | `integer` | |
| `profession` | `valueList` | (the professions' roles) |
| `lastName` | `string` | |
| `workRole` | `valueList`, set by game | `independent`, `helper` |
| `householdRole` | `valueList`, set by game | `head`, `member` |
| `headRelation` | `valueList`, set by game | `self` (for the head), `spouse` (for the head's husband or wife), `father` and `mother` (for the head's children), `son` and `daughter` (for a parent of the head), `sonInLaw` (for a parent of a man's wife, where he's the head), `daughterInLaw` (for a parent of a woman's husband or late husband, where she's the head) |
| `headName` | `string`, set by game | |
| `atWork` | `valueList`, set by game | `atWork`, `notAtWork` |
| `married` | `valueList`, set by game | `married`, `unmarried` |

The `lastName` property's non-player defaults need `otherValues`. The `age` property can't have a `player` range, since the player's age comes from the families' [Head](#head) `age`. The game sets `headName` to the full name of the head of each character's household, and `atWork` to `atWork` while a character is in the place of the business they own or help in (or, working from home, half the time they arrive home) and `notAtWork` otherwise.

## Professions

#### Profession

A value of the `profession` property, and how its businesses work. The roles `homemaker` (a household elder who keeps house) and `infirm` (a household elder too frail to work) must each be on one profession, without `business`.

| Property | Type | Notes |
|---|---|---|
| `id` | string | Unique within `professions`. |
| `title` | string | Shown on the new game screen, and in templates by `{profession}`. |
| `role` | string | Optional. `homemaker` or `infirm`. |
| `groups` | list of string | Optional. As for a [Character Value](#character-value). |
| `availableTo` | list of string | Optional (`player` and `resident`). Can be empty. `player` (the player can choose it on the new game screen) and `resident` (people generated in the village's families can be given it at random). A profession without `business` can't have `player`. A [Household Member](#household-member) can be given any profession. |
| `frequency` | [Frequency](#frequency) | Optional (`common`). How often it's chosen. |
| `frequencyWhen` | list of [Frequency Override](#frequency-override) | Optional. Frequencies that replace `frequency` when their conditions are met. |
| `text` | map of string to string | Optional. Named text for templates. |
| `when` | [Condition](#condition) | Optional. Checks `self`. A character can only have the profession when it's met. |
| `defaults` | map of string to list of [Weighted Value](#weighted-value) | Optional. Each key is a string property whose defaults are keyed by the `profession` property without their own `valuesByKey`. The profession's usual values, such as its last names. |
| `business` | [Business](#business) | Optional. Without it, the profession isn't a business. |

#### Business

| Property | Type | Notes |
|---|---|---|
| `wealth` | string | A wealth level, optionally followed by `+`, `++`, `-`, or `--`. Each step moves a fifth of the way to the next level: a step up adds a fifth of the level's amount and a step down takes away a tenth, so `low++` is 2.8 and `high-` is 7.2. What a business earns. |
| `maxBusinesses` | integer | Optional (no limit). At least 1. The most businesses in the village. |
| `helpers` | integer | Optional (no limit). At least 0. The most members of the owner's household who can help. |
| `helperWhen` | [Condition](#condition) | Optional. Checks `self`. Who can help. Without it, anyone can. |
| `forHouseholdElders` | boolean | Optional (false). Only for a business that works from home (see below). A household elder can take it up. |
| `activity` | string | Optional. What the people in a business in this profession are shown doing while they work (on a step of a [need](#need) that's work without an `activity` of its own), instead of the need's `activity`. |
| `steps` | list of [Step](#step) | Optional. At least one item, with at least one `do` step, and for a need measured in time, a `do` or `wander` step with `meetsQuota`. What the people in a business in this profession do to work, replacing the steps of each [need](#need) that's work. Checked as the steps of each need that's work, which there must be. |
| `hours` | [Hours](#hours) | Optional. Without `days` or `onSpecialDays`. Used in place of the hours of the needs met at the workplace. |

A business works from home, with no place of its own, when no [Business Place](#business-place) is for its profession. Its work is done at home or wherever its steps take its people.

## Clothing

#### Clothing Slot

A region of the body. Clothing is anchored in its `slots`, and someone wears at most one piece of clothing in each slot in each layer. How much of each region clothing covers, whether it's anchored there or not, is its `coverage`. Worn clothing is described in the order of the first slot each piece takes.

| Property | Type | Notes |
|---|---|---|
| `id` | string | |
| `title` | string | Shown when the player must cover it more. |

#### Clothing Layer

How close to the body clothing is worn, listed from the innermost out. A worn piece is left out of the description of what someone is wearing when each of its slots is covered at least as much as the [Clothing Settings](#clothing-settings) `hidesClothingAt` by worn pieces in layers outside its own.

| Property | Type | Notes |
|---|---|---|
| `id` | string | |
| `title` | string | Its name. |

#### Clothing Bulk

How loose or heavy clothing is.

| Property | Type | Notes |
|---|---|---|
| `id` | string | |
| `title` | string | Its name. |
| `modesty` | integer | Optional (0). From -10 to 10. How much more (or less, when negative) modesty clothing of the bulk gives than its `coverage`, in each region it covers. |
| `hidesForm` | boolean | Optional (false). Whether clothing of the bulk hides the form of the body under it, for character properties with `form`. |

#### Clothing Settings

The `clothingSettings` settings section. Optional.

| Property | Type | Notes |
|---|---|---|
| `hidesClothingAt` | integer | Optional (10). From 0 to 10. How much each slot of a worn piece must be covered, by pieces in layers outside it, to leave it out of the description of what someone is wearing. |

#### Clothing Color

Any clothing can be any color chosen at random, and an outfit can give its clothing any color (see [Outfit](#outfit)).

| Property | Type | Notes |
|---|---|---|
| `id` | string | |
| `name` | string | The color in descriptions. |
| `color` | string | `#RRGGBB`. How it's drawn in portraits. |
| `article` | string | Optional (`a`). Goes before `name` where a description asks for it. |
| `frequency` | [Frequency](#frequency) | Optional (`common`). How often a piece is given it. |
| `random` | boolean | Optional (true). Whether a piece can be given it at random. If any clothing has `colors`, at least one color must have it. |

#### Clothing Item

An article of clothing. Each piece of it has a clothing color for each of its `colors`.

| Property | Type | Notes |
|---|---|---|
| `id` | string | |
| `title` | string | Its name, such as "Tunic". |
| `slots` | list of string | Unique clothing slot ids. Where it's anchored, which decides what it can be worn with. |
| `layer` | string | A clothing layer id. How close to the body it's worn. |
| `coverage` | map of string to integer | Optional (none). Can be empty. Each key is a clothing slot id, and each value from 0 to 10: how much of that region a worn piece covers, from 0 (none of it) to 10 (all of it), whether it takes the slot or not. A region that isn't listed is 0. |
| `bulk` | string | Optional. A clothing bulk id. Without it, the piece's coverage counts as it is for modesty, and it doesn't hide form. |
| `accessory` | boolean | Optional (`false`). Whether it's an accessory, such as shoes or a belt. Accessories aren't washed, and someone given several outfits with the same accessory gets one piece of it, which the outfits share. |
| `colors` | list of string | Optional (none). Unique names for the clothing's colors. Each piece has a color for each, which `description` and portrait layers use by name. |
| `description` | string | A few words describing a piece. Its placeholders are names in `colors`, replaced with the color's `name`, or with `article` and `name` when written `{name.a}`. The only format is `first_upper`. |
| `text` | [Long Text](#long-text) | What it looks like. |

#### Outfit

Clothing worn together, given to people when they're created. Each person is given outfits of each kind chosen by `frequency` from those whose `when` they meet and that can be made of clothing (see [Outfit Clothing](#outfit-clothing)) that covers them enough by their modesty rule (see [Modesty Rule](#modesty-rule)), as if seen by the `anyone` company (see [Modesty Settings](#modesty-settings)) for `everyday` and `work` outfits, and by the `household` company for `night` outfits, with their boldness added. For a `work` outfit, comfort is also lowered by the most any step of the person's work takes away with its `modestyComfort` (steps that add comfort don't count), and one that isn't `complete` must cover them enough over each of their `everyday` outfits, in place of the clothing it overlaps. `nothing` outfits aren't checked. When none of a kind covers them enough, they're given one of those that leave them least short of it, with a warning.

| Property | Type | Notes |
|---|---|---|
| `id` | string | |
| `kind` | string | `everyday`, `work`, `night`, or `nothing` (what people have on when they'd otherwise wear nothing, such as for swimming, which is always complete). |
| `when` | [Condition](#condition) | Optional. Checks `self`. Who can be given it. |
| `frequency` | [Frequency](#frequency) | Optional (`common`). How often it's given. |
| `clothing` | list of [Outfit Clothing](#outfit-clothing) | Can be a single entry instead of a list. No two entries can hold clothing that takes the same slot in the same layer, and no clothing item can be in it twice. Can be empty when `complete`, or for a `night` or `nothing` outfit. The clothing in the outfit. |
| `complete` | boolean | Optional (false). Work outfits only. Whether it's a complete set of clothes worn on its own, such as a uniform: everything else is taken off when it's put on. Otherwise work clothes go over what's being worn. |
| `colors` | map of string to map of string to string | Optional. Each key is the id of clothing the outfit can hold, with a map of its color names (see [Clothing Item](#clothing-item)) to the ids of the clothing colors it's given. Colors not listed are chosen at random. An accessory shared with an outfit given before keeps that outfit's colors. |

#### Outfit Clothing

An entry in an outfit's `clothing`: a clothing item id, or an object with `options`, one of which is chosen for each person given the outfit. Only the options whose `when` the person meets can be chosen, and an entry with none they meet holds nothing for them. The options are chosen with the outfit: an outfit is given only if some choice of its entries' options covers the person enough, and each entry's option is then chosen in turn by `frequency` from those that still leave a choice of the rest that covers them enough (or, when none does, that leaves them least short of it).

| Property | Type | Notes |
|---|---|---|
| `options` | list of [Outfit Clothing Option](#outfit-clothing-option) | Can't be empty. The options. |

#### Outfit Clothing Option

One of the options of an entry in an outfit's `clothing`.

| Property | Type | Notes |
|---|---|---|
| `clothing` | string | Optional. A clothing item id. Without it, the option is nothing. |
| `when` | [Condition](#condition) | Optional. Checks `self`. Who can be given it. |
| `frequency` | [Frequency](#frequency) | Optional (`common`). How often it's chosen among the entry's options. |

#### Modesty Rule

How well covered people must be. Each person follows the first rule whose `when` they meet, and one who meets none can wear anything. In each slot a rule lists, the modesty of the worn clothing must be at least the minimum for the person's comfort (see [Modesty Settings](#modesty-settings)): the most any worn piece covering the region gives, which is its `coverage` plus its `bulk`'s `modesty` (kept from 0 to 10). The minimum is that of the last entry whose `comfort` the person's comfort reaches, or below the first entry, the first entry's.

The player can't close the inventory or wardrobe while they aren't covered enough where they are, unless they're covered at least as much in every slot as when they opened it. They're warned and stopped when they wouldn't be covered enough where they're going, with the people there now (when travelling, or following someone), unless they aren't covered enough where they are and it's on the way home; or for a step they take, with its `modestyComfort`, in what they're wearing, for a `dress` step, in the outfit it would change them into, or for an `undress` step, in what they'd have on after it, unless that leaves them no less covered than now. A step's `modestyComfort` counts for anyone taking part in it, such as an appointment's client.

| Property | Type | Notes |
|---|---|---|
| `id` | string | |
| `when` | [Condition](#condition) | Optional. Checks `self`. Who follows the rule. Without it, everyone does. |
| `slots` | map of string to list of [Modesty Minimum](#modesty-minimum) | Optional (none). Can be empty. Each key is a clothing slot id, and each list has at least one item, in order of `comfort`, each more than the one before it. |

#### Modesty Minimum

| Property | Type | Notes |
|---|---|---|
| `comfort` | integer | From 0 to 100. The comfort from which the minimum applies. |
| `minimum` | integer | From 0 to 10. The least modesty the slot needs. |

#### Modesty Settings

The `modestySettings` settings section. How comfortable someone is with how covered they are, from 0 to 100, which decides the minimums of their [Modesty Rule](#modesty-rule). It starts from the company they're in: the least of the comfort of each other person where they are, by `company` (a spouse is the head of the household and the head's spouse). Someone asleep counts `asleep` percent of the way from the comfort of no one being there to that. When everyone there is of the person's gender, `sameGender` is added. With no one else there, it's the comfort of the location's traffic (its own `traffic`, or for a quarter, its kind's, or else the `traffic` setting for its kind of location): the comfort of its frequency, less `traffic.step` for each step it's more common, counting the current [Day Part](#day-part)'s `trafficSteps`. Then the location's `modestyComfort` (or for a quarter without one, its kind's), the `modestyComfort` of the step the person is on, and `boldness` are added, and the comfort is kept from 0 to 100.

| Property | Type | Notes |
|---|---|---|
| `company` | [Modesty Company](#modesty-company) | Optional (each at its default). |
| `sameGender` | integer | Optional (10). From -100 to 100. |
| `asleep` | integer | Optional (50). From 0 to 100. |
| `traffic` | [Modesty Traffic](#modesty-traffic) | Optional (each at its default). |
| `boldness` | [Modesty Boldness](#modesty-boldness) | Optional. Without it, boldness adds nothing. |
| `coverUp` | [Modesty Cover Up](#modesty-cover-up) | Optional (each at its default). |

#### Modesty Company

The comfort of being seen by each kind of person, each from 0 to 100. The first that applies is used.

| Property | Type | Notes |
|---|---|---|
| `spouse` | integer | Optional (75). |
| `household` | integer | Optional (55). Anyone else in the person's household. |
| `friend` | integer | Optional (40). Someone the person counts as a friend (see [Relationships](#relationships)). |
| `anyone` | integer | Optional (30). |

#### Modesty Traffic

| Property | Type | Notes |
|---|---|---|
| `common` | integer | Optional (40). From 0 to 100. The comfort of being alone where someone commonly comes by. |
| `uncommon` | integer | Optional (60). From 0 to 100. |
| `rare` | integer | Optional (80). From 0 to 100. |
| `veryRare` | integer | Optional (90). From 0 to 100. |
| `step` | integer | Optional (5). From -100 to 100. Taken away for each step more common, and added for each step less common. |
| `quarter` | [Frequency](#frequency) | Optional (`common`). The traffic of a quarter whose kind gives none. |
| `house` | [Frequency](#frequency) | Optional (`rare`). The traffic of a house that gives none. |
| `business` | [Frequency](#frequency) | Optional (`uncommon`). The traffic of a business place that gives none. |

#### Modesty Boldness

| Property | Type | Notes |
|---|---|---|
| `property` | string | An integer property. Each point of a character's value above `neutral` adds `perPoint` to their comfort, and each point below takes it away. A character without the property gets nothing. |
| `neutral` | integer | Optional (50). |
| `perPoint` | number | Optional (0.4). |

#### Modesty Cover Up

How people react when they find themselves less covered than their comfort calls for. Whenever someone arrives at a location, leaves it, wakes there, or falls asleep there, everyone there checks their comfort. Someone the game decides for who's awake, not covered enough, and not already changing clothes, talking, or walking somewhere changes into the first of these that would leave them covered enough, with every piece at hand (unless they'd be covered enough but for people only passing through, walking on somewhere else or following someone who is, when they only look embarrassed, and cover up if any of them stays), which interrupts what they were doing: out of their `nothing` or `night` outfit, if they changed into it, back into the pieces it replaced that are at hand; or into an `everyday` outfit, then a `work` outfit, they aren't dressed in. If they become covered enough before the change is done, such as when whoever made them uncomfortable leaves, it's called off and they carry on. With no such change, if someone else there is awake and not walking somewhere, they give up the steps they were on (which fail as `shy`) and head home the quickest way, unless they're home already or can't get there. Otherwise they're only shown looking embarrassed. The player is told when they find themselves exposed (see [Modesty Rule](#modesty-rule) for what they can do).

| Property | Type | Notes |
|---|---|---|
| `activity` | string | Optional (`Covering up`). What someone covering up is shown doing. |
| `retreatActivity` | string | Optional (`Hurrying home to cover up`). What someone heading home to cover up is shown doing. |
| `embarrassedActivity` | string | Optional (`Looking embarrassed`). What someone who doesn't cover up is shown doing. |
| `waitActivity` | string | Optional (`Waiting for some privacy`). What someone waiting before a `dress` step is shown doing (see [Step](#step)). |
| `exposed` | [Long Text](#long-text) | Optional. What the player notices when they find themselves less covered than their comfort calls for. Without it, a default message is shown. |
| `waitMinutes` | integer | Optional (60). At least 0. The most minutes someone waits on a `dress` step for others to leave, when only people from outside their household (other than a partner changing with them) keep them from changing. |
| `checkMinutes` | integer | Optional (5). At least 1. How many minutes they wait at a time before checking again. |

### How Clothing Is Given

Everyone in a new game gets two `everyday` outfits, one `work` outfit, one `night` outfit, and one `nothing` outfit, each chosen as [Outfit](#outfit) and [Outfit Clothing](#outfit-clothing) describe (the work outfit must cover them enough over both everyday outfits). A kind with no outfit they can have is skipped, except `nothing`: someone with no `nothing` outfit they can have gets one that's nothing at all (as does everyone in a game saved before there were any). Each piece's colors are chosen by frequency from all the clothing colors. Everyone starts in their night outfit (or, without one, their first everyday outfit), and everything else is kept at home. Someone who starts at work wears their first everyday outfit with their work outfit over it, carrying the everyday pieces it replaces (those in the same slot and layer), or for a `complete` work outfit, wears just that, carrying their first everyday outfit.

## Families and Relationships

#### Families

The `families` settings section.

| Property | Type | Notes |
|---|---|---|
| `head` | [Head](#head) | The head of each household. |
| `spouse` | [Spouse](#spouse) | The spouse of the head of a household. |
| `children` | [Children](#children) | The children living with a household. |
| `elder` | [Elder](#elder) | A parent of the head or the spouse living with the household. |
| `parentAge` | [Parent Age](#parent-age) | The ages at which people can have children. |
| `helperChance` | number | Chance. That a member helps in a household business, when allowed and there's room. |
| `wealth` | [Family Wealth](#family-wealth) | How wealthy each household is. |
| `inheritedProperties` | list of [Inherited Property](#inherited-property) | Optional (none). Can be empty. Properties children get from their parents. |

#### Head

| Property | Type | Notes |
|---|---|---|
| `femaleChance` | number | Chance. That the head is a woman. |
| `femaleMinWealth` | string | Wealth level. The lowest wealth an unmarried woman at the head of a household can have from her profession. |
| `age` | [Integer Range](#integer-range) | Within the `age` property's non-player range, with a maximum of at least that range's minimum plus the [Parent Age](#parent-age) `minimum` (the youngest age at which the player can have an adult child). The player's age is the part of this range from that age up. |

#### Spouse

The spouse of the head of a household, of the other gender.

| Property | Type | Notes |
|---|---|---|
| `chance` | [Gender Chances](#gender-chances) | Each a chance. That the head has a spouse, by the head's gender. |
| `ageDifference` | [Integer Range](#integer-range) | The wife's age minus her husband's, whichever of them is the head. |

#### Children

| Property | Type | Notes |
|---|---|---|
| `count` | [Integer Range](#integer-range) | Minimum at least 0. How many children live with the household, if their parents' ages allow it. |
| `age` | [Shape](#shape) | Weights the age of the first child chosen, over the ages they could be. |
| `siblingAgeSpread` | number | More than 0. About two-thirds of the other children are within this many years of the first. |
| `sonChance` | number | Chance. That a child is a son, when a man is allowed. |
| `homemakerChance` | number | Chance. That a daughter who doesn't help in a household business keeps house. |

#### Elder

A household elder: a parent of the head or the spouse.

| Property | Type | Notes |
|---|---|---|
| `chance` | number | Chance. That a household elder lives with the household. |
| `femaleChance` | number | Chance. That the elder is a woman, when a man is allowed. |
| `ageGap` | [Shape](#shape) | Weights how much older the elder is than their child, from the [Parent Age](#parent-age) `minimum` to the oldest possible. |
| `minAge` | [Gender Ages](#gender-ages) | Each at least 0. The youngest age at which a man or a woman can be an elder. |
| `infirmChance` | map of string to number | Optional (none). Each key is an `age` group, and each value a chance: that a woman who is an elder is infirm. |
| `homemakerChance` | number | Chance. That a woman who is an elder, and doesn't help in a household business, keeps house rather than taking up a profession for elders. |

#### Gender Chances

| Property | Type | Notes |
|---|---|---|
| `male` | number | The chance for men. |
| `female` | number | The chance for women. |

#### Gender Ages

| Property | Type | Notes |
|---|---|---|
| `male` | integer | The age for men. |
| `female` | integer | The age for women. |

#### Parent Age

| Property | Type | Notes |
|---|---|---|
| `minimum` | integer | At least 0. The youngest age at which someone can have a child. |
| `maxMother` | integer | At least `minimum`. The oldest age at which a woman can have a child. |
| `maxFather` | integer | At least `minimum`. The oldest age at which a man can have a child. |

#### Family Wealth

| Property | Type | Notes |
|---|---|---|
| `helper` | number | From 0 to 1. The part of a business's wealth its first helper adds. |
| `helperFalloff` | number | From 0 to 1. Each later helper adds this fraction of what the one before added. |
| `homemaker` | number | What each homemaker adds. |
| `infirm` | number | What each infirm member adds. Can be negative. |
| `fortune` | [Integer Range](#integer-range) | Minimum at least 0. A percentage each household's wealth is multiplied by. |
| `headAge` | map of string to number | Optional (100 for every group). Each key is an `age` group, and each value a percentage of at least 0 that a household's wealth is multiplied by, by the head's age. |
| `thresholds` | [Wealth Thresholds](#wealth-thresholds) | The household wealth needed for each wealth level. |

#### Wealth Thresholds

| Property | Type | Notes |
|---|---|---|
| `medium` | number | At least 0. The household wealth needed for `medium`. |
| `high` | number | At least `medium`. The household wealth needed for `high`. |

#### Inherited Property

| Property | Type | Notes |
|---|---|---|
| `property` | string | A value list property without a role. |
| `blend` | [Shape](#shape) | Optional. Weights the values a child of two parents can have, from one parent's to the other's in list order, leaving out `unblended` values and values the child can't have (except the parents' own). Without it, the child has one parent's value or the other's. |
| `unblended` | list of string | Optional (none). Can be empty. Values of the property that don't blend. |
| `unblendedChance` | number | Optional (50). Chance. That a child of one parent with an `unblended` value and one without has that value; otherwise the other parent's. Two parents with `unblended` values give a random value. |

#### Relationships

The `relationships` settings section. Every two characters share a score from 0 to 100.

| Property | Type | Notes |
|---|---|---|
| `score` | [Integer Range](#integer-range) | From 0 to 100. The starting score. |
| `strangerScore` | [Integer Range](#integer-range) | Optional (`score`). From 0 to 100. The starting score of a member of a household from `households` and anyone outside their household, without bonuses, unless their household's `score` applies (see [Household Template](#household-template)). |
| `familyBonus` | integer | At least 0. Added to the starting score of two members of a household not covered by another bonus. |
| `spouseBonus` | integer | At least 0. Added for a married couple in a household. |
| `elderBonus` | integer | At least 0. Added for an elder and their child, or a child of the head. |
| `elderInLawBonus` | integer | At least 0. Added for an elder and their child's spouse. |
| `neighborBonus` | integer | At least 0. For characters in different households whose houses share a quarter. |
| `friendScore` | integer | From 0 to 100. Characters with at least this score are friends. |
| `levels` | list of [Relationship Level](#relationship-level) | In order of `minimum`: the first's is 0, and each after is higher, up to 100. A score is shown as the title of the last level it reaches. |
| `playerRelations` | list of [Player Relation](#player-relation) | Optional (none). Can be empty. How members of the player's household are related to the player; the first whose `when` is met is shown. |

Within a household, the bonus comes from the head relation values: the head and wife, or two elders who are both parents of the head or of the wife, get `spouseBonus`; an elder and their own child or any child of the head get `elderBonus`; an elder and their child's spouse get `elderInLawBonus`; anyone else gets `familyBonus`. Scores are capped at 100.

#### Relationship Level

| Property | Type | Notes |
|---|---|---|
| `minimum` | integer | The lowest score with this title. |
| `title` | string | Shown for a score in the level. |

#### Player Relation

| Property | Type | Notes |
|---|---|---|
| `when` | [Condition](#condition) | Checks `self`. Who the relation is for. |
| `title` | string | Shown as in "This is your {title}". |

### How Households Are Generated

The player's household comes first, with the player at its head, then the [Village](#village-settings) `familyCount` more. Everyone else uses the non-player settings and the household's last name, unless noted. Each head gets the `head` household role and everyone else `member`, along with the fitting head relation and the head's full name.

* The head is a woman with `head.femaleChance`; a widow at the head (a woman without a spouse) lives with no men. The head's age comes from `head.age`. Their usual last name is their `lastName` value, but an unused other last name is used if that's blank or taken, or another head has the same profession.
* The head has a spouse of the other gender with `spouse.chance` for the head's gender; the player always does if the ages allow a spouse who could be the other parent of an adult child. The spouse takes the head's last name. The head and spouse get `married` and everyone else `unmarried`, before other values are chosen. On the new game screen the player is always `married`.
* Children are added from oldest to youngest, each a son with `children.sonChance` (a widow's are all daughters), with different ages within the `age` range, each parent's age minus the child's from `parentAge.minimum` to their maximum. The player always has one if possible.
* A household elder is added with `elder.chance`: a parent of the head or the spouse, with even chances (for a widow, her own parent or her late husband's, and for a man without a spouse, his own parent). The elder is a woman with `elder.femaleChance`, and always is for a widow. The head's own parent shares the household's last name, and a spouse's parent has an other last name, except that a widow's late husband's parent shares it and her own parent doesn't. An elder outside the age range or under `elder.minAge` isn't added.
* Each inherited property is set first: an elder has their child's value, a child of the head alone the head's, and a child of the head and spouse takes after both. A relative's value the character can't have is ignored.
* A man who is an elder is infirm; a woman is infirm with `elder.infirmChance` for her age group, and otherwise helps as a member would, keeps house with `elder.homemakerChance`, or takes up a profession with `forHouseholdElders` (by frequency, within `maxBusinesses`), or keeps house if there's none.
* Each member besides the head helps with `helperChance` in the head's or else the spouse's business, if allowed and there's room, and gets the `helper` work role; everyone else gets `independent`. A husband who doesn't help starts a business. A wife or child who doesn't help keeps house (a daughter, with `children.homemakerChance`) or starts a business that works from home (or any business, if they can't have one that does). The head always starts a business. Businesses are chosen among the professions the person can have that have a place in the village and haven't reached `maxBusinesses`, dropping either rule if it leaves nothing. A woman at the head without a spouse chooses among professions with at least `head.femaleMinWealth`, if she can have any. The player's choice is never limited.
* A household's wealth is the sum of its businesses' wealth, what helpers add, and `wealth.homemaker` and `wealth.infirm` for each, multiplied by the `wealth.headAge` percentage and a percentage from `wealth.fortune`. Its level is `high` or `medium` if it reaches that threshold, and `low` otherwise.

Then each household in `households` is added, in order (see [Household Template](#household-template)).

#### Household Template

A household generated with the village after its families, such as people in the story, made from categories of members rather than as a family. Its members have no businesses, and start with relationships at its `score` with everyone in the village's other households, and at the [Relationships](#relationships) `strangerScore` with everyone else outside the household.

| Property | Type | Notes |
|---|---|---|
| `id` | string | Unique within `households`. |
| `quarterKind` | string | A quarter kind whose `area` isn't `beyond`, with at least one quarter in `quarters`. The kind of quarter its home is in: the village's first quarter of the kind, or one added for it. |
| `home` | string | A house id. Its home, which takes up none of the quarter's houses. |
| `wealth` | string | `low`, `medium`, or `high`. |
| `score` | [Integer Range](#integer-range) | Optional (the [Relationships](#relationships) `strangerScore`). From 0 to 100. The starting score of its members and everyone in the village's households (not those from `households`), without bonuses. |
| `startsAway` | boolean | Optional (false). Whether its members start beyond the village, in the quarter of a kind whose `area` is `beyond`, dressed, until something brings them in. There must be such a kind with a `count` `min` of at least 1. |
| `members` | list of [Household Member](#household-member) | Each id unique. Its members' categories, in order. The first category's member is the head of the household. |

#### Household Member

A category of a household's members. Each is given the category's values and an age in its range, and everything else is chosen at random among the non-player values (other than the values it gives), in the household's role values: the head gets the `head` household role and their head relation is `self`, everyone else gets `member` and the head's full name, and everyone gets the `independent` work role. The household's last name is the head's.

| Property | Type | Notes |
|---|---|---|
| `id` | string | |
| `count` | integer | Optional (1). At least 1, and 1 for the first category. How many members it has. |
| `age` | [Integer Range](#integer-range) | Within the `age` property's non-player range. Their ages. |
| `values` | map of string to string | Optional. Each key is a value list character property other than the age, last name, work role, household role, head name, and at work roles' (and for the first category, the head relation's), with the id of one of its values to give each member. The categories after the first must give the head relation's. |
| `flags` | map of string to boolean | Optional. Each key is a flag character property, set (true) or not (false) for each member. |

#### Cast Part

Someone special to the story, such as the player's spouse or best friend, whom events and conditions refer to by the part's id (see [Events](#events) and [Character Check](#character-check)). The parts are filled once the world is created, in order: one of the people from `from` who meet `who` (other than the player, and anyone filling another part, unless it's `shared`) is chosen at random, weighted by `prefer`, and given `score`. A part no one can fill is left empty, which is logged as an error for a `required` part. A `set` step can give a part to someone else (see [Step Set](#step-set)).

| Property | Type | Notes |
|---|---|---|
| `id` | string | Unique within `cast`. Not `other`, `quarter`, or `self`. |
| `from` | string | `playerHousehold` (the player's household), `village` (the village's households, other than the player's and those from `households`), or `household` (a household from `households`). Where whoever fills it comes from. |
| `household` | string | Required for `from` `household`, and not allowed otherwise. A household id. |
| `member` | string | Optional. Only for `from` `household`. The id of one of the household's member categories, to choose only from its members. |
| `who` | [Condition](#condition) | Optional. Checks `self` (the player), `other` (the one considered), and `world`. Who can fill it. Without it, anyone can. |
| `prefer` | [Cast Preferences](#cast-preferences) | Optional. Who is more likely to fill it. |
| `required` | boolean | Optional (false). Whether it must be filled. |
| `shared` | boolean | Optional (false). Whether someone filling another part can fill it too. |
| `score` | [Integer Range](#integer-range) | Optional. From 0 to 100. The relationship score with the player whoever fills it starts with. Without it, it's left as it is. |

#### Cast Preferences

Who is more likely to fill a [Cast Part](#cast-part). Each preference multiplies how likely each one is.

| Property | Type | Notes |
|---|---|---|
| `nearby` | integer | Optional. At least 1. Someone whose home is this many quarters' walk from the player's is half as likely as someone in the same quarter, a quarter as likely at twice the distance, and so on. |
| `similarAge` | integer | Optional. At least 1. Someone this many years older or younger than the player is half as likely as someone of the same age, a quarter as likely at twice the difference, and so on. |
| `oldest` | boolean | Optional (false). Whether only the oldest of them can fill it. |

## Village

#### Village Settings

The `village` settings section.

| Property | Type | Notes |
|---|---|---|
| `familyCount` | [Integer Range](#integer-range) | Minimum at least 0. Households besides the player's. |
| `landmarkCount` | [Integer Range](#integer-range) | Minimum at least 0. Landmark quarters, counting landmarks the village must have for their kinds' `count`. |
| `featureCount` | [Integer Range](#integer-range) | Required if there are `features`. Minimum at least 0. |
| `buildingTravelTime` | integer | At least 0. Minutes to go into or out of a house or business. |
| `houseTitle` | string | [Template](#template) filled in with the properties (not templates) of the household's head. Every house's title. |

#### Quarter Kind

| Property | Type | Notes |
|---|---|---|
| `id` | string | |
| `area` | string | `village`, `outskirts`, or `beyond` (off the map, beyond the village, where people are away). |
| `count` | [Quarter Count](#quarter-count) | Optional (no limits). How many quarters of the kind a village has. |
| `optional` | [Quarter Kind Optional](#quarter-kind-optional) | Optional. Only for kinds with a `count` `min`. Can't be a layout's center. |
| `path` | string | What a path to or from the kind is called. |
| `borders` | string | Optional. Not for kinds with a `count` `min`. A feature id. Quarters of the kind border it, and are only used in villages that have it. |
| `travelTime` | integer | At least 0. Minutes to walk a path to or from the kind. A path takes the longer of its ends' times. |
| `traffic` | [Frequency](#frequency) | Optional (the [Modesty Traffic](#modesty-traffic) `quarter`). How likely someone is to come by a quarter of the kind (see [Modesty Settings](#modesty-settings)). |
| `modestyComfort` | integer | Optional (0). From -100 to 100. How much more (or less, when negative) comfortable people in a quarter of the kind are with how covered they are. |
| `goTo` | boolean | Optional (false). Whether the player's "Go to" menu offers the quarter of the kind they can reach most quickly. |
| `core` | boolean | Optional (false). Whether quarters of the kind go in the village's core, around its center. |

#### Quarter Count

| Property | Type | Notes |
|---|---|---|
| `min` | integer | Optional (0). At least 0. Every village has at least this many quarters of the kind. The kind needs a quarter that doesn't have `borders`. |
| `max` | integer | Optional (no limit). At least 1 and at least `min`. No village has more quarters of the kind. |

#### Quarter Kind Optional

A village with the feature only has the kind's `count` `min` quarters `chance` percent of the time, unless none of its houses' and businesses' quarters border the feature.

| Property | Type | Notes |
|---|---|---|
| `with` | string | A feature id. |
| `chance` | number | Optional (50). Chance. |

#### Layout

| Property | Type | Notes |
|---|---|---|
| `id` | string | |
| `shape` | string | `radial`, `linear`, `crossroads`, or `warren`. |
| `center` | string | A village kind with a `count` `min` and `max` of 1 and without `optional`, the shape is built around. |
| `frequency` | [Frequency](#frequency) | Optional (`common`). How often it's chosen. |

#### Map Feature

| Property | Type | Notes |
|---|---|---|
| `id` | string | |
| `title` | string | Shown on the map. |
| `type` | string | `river`: a channel one cell wide across the map. `area`: a rectangle next to the quarters that border it. |
| `frequency` | [Frequency](#frequency) | Optional (`common`). How often it's chosen. |
| `size` | [Quarter Size](#quarter-size) | Areas only, and required for them. |
| `crossings` | list of string | Rivers only, and required for them. Each unique. What a path across can be called. |
| `text` | list of [Long Text](#long-text) | Sentences that can be added to a bordering quarter's description. Each is a [Template](#template) whose only placeholder is `{direction}` (optionally `{direction:first_upper}`), the direction the feature is in. |

#### Location Description

| Property | Type | Notes |
|---|---|---|
| `short` | [Long Text](#long-text) | One sentence, shown when the location is listed as a place to go. |
| `medium` | list of [Description Text](#description-text) | The sentences of one paragraph, shown on arrival, joined with spaces. The first can't have a `when`. |
| `long` | list of [Description Text](#description-text) | Paragraphs shown when examining the location. |

#### Description Text

A [Long Text](#long-text) in a location's description that can be shown only when a condition is met.

| Property | Type | Notes |
|---|---|---|
| `text` | string | The text. |
| `ai` | boolean | Whether AI wrote the text. Not used by the game. |
| `when` | [Condition](#condition) | Optional. Checks `self` (the player), `location` (the location described), and `world`. When the text is shown. Without it, it always is. |

#### Quarter

A group of houses and businesses, or a landmark if it has neither. Quarter, house, and business ids are unique across all three lists.

| Property | Type | Notes |
|---|---|---|
| `id` | string | |
| `title` | string | Its name, shown in the game and on the map. |
| `description` | [Location Description](#location-description) | What the player reads about it. |
| `frequency` | [Frequency](#frequency) | Optional (`common`). How often it's chosen. |
| `kind` | string | A quarter kind. |
| `houses` | [Quarter Houses](#quarter-houses) | Optional (no houses). How many houses it has, and their wealth. |
| `businesses` | integer | Optional (0). At least 0. The most businesses. |
| `size` | [Quarter Size](#quarter-size) | Optional (1 by 1). Can be turned either way. |
| `borders` | string | Optional. A feature it borders beyond its kind's. Only used in villages with it. |
| `featureText` | map of string to [Long Text](#long-text) | Optional. Each key is a feature id, and each value a sentence like a feature's `text`, used instead of it. |
| `traffic` | [Frequency](#frequency) | Optional (its kind's). How likely someone is to come by (see [Modesty Settings](#modesty-settings)). |
| `modestyComfort` | integer | Optional (its kind's). From -100 to 100. How much more (or less, when negative) comfortable people there are with how covered they are. |
| `enter` | [Location Entry](#location-entry) | Not allowed on a quarter, since paths lead through quarters. |

#### Quarter Houses

| Property | Type | Notes |
|---|---|---|
| `minimum` | integer | At least 0. The fewest houses, if there are enough households. |
| `maximum` | integer | At least `minimum` and at least 1. |
| `shape` | [Shape](#shape) | Optional. Weights the planned number of houses. Without it, the plan leans toward fewer. |
| `wealth` | string | `low`, `medium`, or `high`. The wealth of the households living there. |

#### Quarter Size

| Property | Type | Notes |
|---|---|---|
| `length` | integer | Optional (1). At least 1. How many map cells long it is. |
| `width` | integer | Optional (1). At least 1. How many map cells wide it is. |

#### House

| Property | Type | Notes |
|---|---|---|
| `id` | string | |
| `description` | [Location Description](#location-description) | What the player reads about it. |
| `frequency` | [Frequency](#frequency) | Optional (`common`). How often it's chosen. |
| `wealth` | string | `low`, `medium`, or `high`. |
| `traffic` | [Frequency](#frequency) | Optional (the [Modesty Traffic](#modesty-traffic) `house`). How likely someone is to come by (see [Modesty Settings](#modesty-settings)). |
| `modestyComfort` | integer | Optional (0). From -100 to 100. How much more (or less, when negative) comfortable people there are with how covered they are. |
| `enter` | [Location Entry](#location-entry) | Optional. Without it, anyone can come in. |
| `hidden` | boolean | Optional (false). Whether it starts hidden, until a `reveal` step reveals it. It must be the `home` of a [Household Template](#household-template). |
| `outdoors` | boolean | Optional (false). Whether it's out of doors, such as a camp, so portraits of people there are drawn as in its quarter. |

A house has no `title`; it's titled by the village's `houseTitle`. Houses that are the home of a household from `households` are only used for them. A hidden house (one that starts hidden, or that a `hide` step hides) has no exits leading to it, so no one can walk there, it isn't one of the places people choose, and the player doesn't see the household that lives there (or its members) among the villagers, until it's revealed.

#### Business Place

| Property | Type | Notes |
|---|---|---|
| `id` | string | |
| `title` | string | Its name, shown in the game. |
| `description` | [Location Description](#location-description) | What the player reads about it. |
| `frequency` | [Frequency](#frequency) | Optional (`common`). How often it's chosen. |
| `profession` | string | A business profession that doesn't work from home. |
| `quarterKinds` | list of string | Each unique and a quarter kind. At least one must have a quarter with room for businesses. |
| `traffic` | [Frequency](#frequency) | Optional (the [Modesty Traffic](#modesty-traffic) `business`). How likely someone is to come by (see [Modesty Settings](#modesty-settings)). |
| `modestyComfort` | integer | Optional (0). From -100 to 100. How much more (or less, when negative) comfortable people there are with how covered they are. |
| `enter` | [Location Entry](#location-entry) | Optional. Without it, anyone can come in. |

#### Location Entry

Who can come into a house or business's place. The player sees the way in, but can't take it when `when` isn't met (and is told `refused`), can't follow someone in, and stops before it when walking to a destination. People don't choose another household's home as a place to go when they can't come into it.

| Property | Type | Notes |
|---|---|---|
| `when` | [Condition](#condition) | Checks `self` (the one coming in), `location` (the quarter it's in, which they come in from), and `world`, as for people in the world. Who can come in. |
| `refused` | [Long Text](#long-text) | What the player is told when they can't come in. |

There must be a house, and a quarter with houses, for each of `low`, `medium`, and `high`. Every kind with a `count` `min` needs a quarter without `borders`, and there must be a landmark quarter if `landmarkCount` can be more than 0.

### How the Village Is Laid Out

* **Features.** First the village chooses `featureCount` features by frequency, with at most one river, adding any the player's profession needs for a place. A profession has a place if it works from home, or one of its places can go in a kind whose `borders` feature (if any) the village has. Quarters and places needing a missing feature are never used.
* **Quarters.** The village gets each kind's `count` `min` quarters (an optional kind's are decided once houses and businesses are placed), and never more than its `max`; quarters of an optional kind are only added that way. Each family gets a house of its wealth in a quarter of that wealth: the quarters it already has plan a number of houses within their range, then quarters are added until there's room, each planning a number within its range (at least one); each added quarter gets one, then each quarter its minimum, and the rest are spread. Hidden houses and households' homes aren't used for families. Each household from `households` then gets its `home` in a quarter of its kind. Each business that doesn't work from home gets a place of its profession in a quarter of one of its kinds with room, adding a quarter (preferring one with a minimum of 0 houses) if needed and its kind allows, or using a full one with a warning. Landmarks are added up to `landmarkCount`, alternating between the village and the outskirts (never beyond). Unused templates are chosen first, by frequency; reusing one logs a warning.
* **Shape.** A layout is chosen by frequency and arranges quarters as non-overlapping rectangles on a grid from its `center`. `radial` rings the center with four to six quarters; `linear` runs a main street of four to six through it, half the time with a second street alongside; `crossroads` sends arms of one or two quarters out in four directions; `warren` crowds quarters together with many small loops. The core is taken from `core` kinds first, then roughly richest first, the rest of the village branches off it near quarters of the same wealth, and landmarks come first. The outskirts leave in two or three groups (from the ends of the street or arms, or different sides) as chains, loops of three, hubs, or ladders.
* **Connections.** Quarters only connect where their edges meet, at most two per side. Each connection gets a direction (its side, or one step toward the nearer end), with no quarter having two exits in one direction, dropping connections that can't unless needed. A connection is named by the outskirts kind's `path` if one end is in the outskirts, or else either kind's (preferring one without a `count` `max` of 1), or a river's `crossings` across a river.
* **Beyond.** A quarter of a kind beyond the village isn't on the map. It's joined to the outskirts quarter farthest from the center that has a direction free facing away from the center (or one step to either side), or failing that the farthest other quarter, by a path named by its kind's `path`. People can walk there, but the player never sees it or the path to it, can't follow anyone there, and it's never chosen as a place to go unless steps name its kind. Someone there is away: they don't act on their own needs, which don't change, until steps an event gives them bring them back. Coming back, each level need is set to its `arriveLevel`.
* **River.** The river runs along one side of the village, touching the outermost quarters or one cell beyond. A quarter growing into it goes on the far bank, an outskirts quarter can connect across it, and quarters that border it are placed last, as close as there's room.
* **Areas.** Each area feature is placed touching a quarter that borders it, or else an outskirts quarter far from the center. A quarter that should border a feature but doesn't logs a warning.
* **Descriptions.** For each feature a quarter borders (touching a river, or sharing an edge with an area), its `featureText` or a random feature `text` is added to its medium description, with the direction.

## Calendar

A year is made of seasons, each of weeks, each of days, in list order. A day has 24 hours. Times are shown with the day, the week and season, and the time, and the year when shown in full.

#### Calendar Settings

The `calendar` settings section.

| Property | Type | Notes |
|---|---|---|
| `startYear` | integer | At least 1. The year a new game starts in. |
| `startSeason` | string | Optional (a random season). The id of a season. The season a new game starts in. |
| `startWeek` | string | Optional (a random week). The id of a week. The week of the season a new game starts in. |
| `yearFormat` | string | How a year is shown. Must include `{year}`. |
| `sunrise` | integer | Optional (6). From 0 to 23. The hour the sun rises. The day dial's sun crosses its arc from sunrise to sunset, and the moon from sunset to sunrise. |
| `sunset` | integer | Optional (18). After `sunrise`, and at most 24. The hour the sun sets. |

#### Calendar Item

A day of the week, a week of each season, or a season of the year.

| Property | Type | Notes |
|---|---|---|
| `id` | string | |
| `title` | string | Shown in dates. |

#### Day Part

Each lasts until the next starts, and the last until the first starts the next day.

| Property | Type | Notes |
|---|---|---|
| `id` | string | |
| `title` | string | Shown with the time of day. |
| `start` | integer | From 0 to 23, after the one before. |
| `announcement` | [Long Text](#long-text) | Optional. What the player notices when it starts while they wait. Without it, they're told which part has begun. |
| `trafficSteps` | integer | Optional (0). How many steps more common (or less, when negative) it is for someone to come by while it lasts (see [Modesty Settings](#modesty-settings)). |

#### Sky

Each lasts until the next starts, in order of the time they start, and the last until the first starts the next day. Portrait layers can be drawn only under some of them.

| Property | Type | Notes |
|---|---|---|
| `id` | string | |
| `from` | string | `sunrise` or `sunset`. What its start is measured from. |
| `minutes` | integer | Optional (0). Less than a day either way. How many minutes after (or before, when negative) `from` it starts. No two can start at the same time. |

#### Special Day

A day of the year with its own title, the same day every year.

| Property | Type | Notes |
|---|---|---|
| `id` | string | |
| `title` | string | Shown with the date. |
| `season` | string | A season id. |
| `week` | string | A week id. |
| `day` | string | A day id. |

## Schedules

Everyone works through their goal's [steps](#step) in order, each worked out into tasks when it's reached. Someone other than the player who has no tasks or steps left chooses one of their needs with an urgency of at least `minimumUrgency`, with chances in proportion to urgency raised to `urgencyPower`, among those whose steps can be started from where they are: every `goTo` step that isn't in a `choose` option, other than one going to a remembered place or the partner's home, can reach a place like its own, and for a need that looks for friends, there's somewhere to look. If none can be, or the need chosen has no time left to spend on it, they're idle. Reconsidering a `repeat` loop only gives way to a need whose steps can be started the same way. Urgency runs from 0 to 100, then is multiplied by every urgency factor that applies. Someone at home puts away the household's clothes they're carrying (as on getting home) before choosing.

#### Schedules Settings

The `schedules` settings section.

| Property | Type | Notes |
|---|---|---|
| `minimumUrgency` | number | At least 0. Needs less urgent than this aren't chosen as goals. |
| `urgencyPower` | number | More than 0. Urgency is raised to this power to weigh the choice of goal. |
| `sightingHours` | integer | At least 1. How long people remember the last time they saw someone. |
| `carryWarningDelay` | [Duration](#duration) | Optional (`4:00`). How long the player can keep a bundle to finish their steps later (see [Step Failure](#step-failure)) before they're reminded of it. |
| `askToStartAgain` | [Duration](#duration) | Optional (`0:15`). How long after someone says no to starting an appointment they're asked again, while they stay (see [Step Appointment](#step-appointment)). |
| `sleep` | [Sleep](#sleep) | How sleep works. |
| `clothing` | [Clothing Schedule](#clothing-schedule) | How people change their clothes. |
| `talking` | [Talking](#talking) | How talking works. |
| `socializing` | [Socializing](#socializing) | How people chat with and seek out friends. |
| `idle` | [Idle](#idle) | What people do without a goal. |
| `start` | [Start](#start) | How a new game starts. |
| `player` | [Player Time Settings](#player-time-settings) | Optional (none offered). The other ways the player can wait, and the shorter shifts they can choose. |

#### Sleep

About the need with the `sleep` role. Choosing it below `napBelow` is a nap of `napMinutes` (once between full sleeps), unless it's bedtime. For someone with a work need whose sleep level is above its `urgentFrom`, sleep is also as urgent as a quota need with `bedtimeLead` would be, counting the minutes until work next starts less the sleep they need.

| Property | Type | Notes |
|---|---|---|
| `napBelow` | number | From 0 to 100. Sleep chosen while the sleep need is below this is a nap. |
| `napMinutes` | [Duration Range](#duration-range) | Minimum at least 1. How long a nap lasts. |
| `bedtimeLead` | integer | At least 1. Bedtime becomes urgent once there are fewer spare minutes than this before work. |
| `dayClothesFactor` | number | More than 0, and at most 1. How fast sleep meets the need, as a share of its `satisfyPerHour`, while wearing any of the sleeper's everyday or work clothes. |

#### Clothing Schedule

How people handle their [clothing](#clothing-item). A piece is at hand when it's worn or carried, or kept at home while its wearer is there, and it isn't still drying. Needs change clothes and handle them through their [steps](#step). Night clothes put on at other times stay on.

Someone choosing a goal (or being idle) first changes out of their `nothing` outfit if they changed into it and not back out, then out of their `work` outfit if they're wearing any of it once they're outside its hours or have no work left that day, unless the goal is work or sleep, and out of their `night` outfit if they're wearing any of it, unless the goal is sleep, each taking `changeMinutes`. Changing out of an outfit puts back on the pieces it replaced, if they're at hand, then the rest of the other day clothes they're partly wearing (the outfit with the most pieces on), or failing that, the `everyday` outfit with the most pieces at hand, from the pieces at hand. Changing into an outfit takes off everything else first, for a `complete` one, or otherwise what's in the same slots in the same layers. What's taken off is carried, even at home, and the household's clothes they carry are put away on getting home, except the pieces of outfits they're partly wearing (other than through accessories), the pieces a later `undress` step of one of their sequences will put back on, and the clothes in their bundles. Someone whose sleep stops without its steps (such as the player woken to talk) keeps their night clothes on until they choose something other than sleep (or, for the player, change out of them). The player brings their own work clothes.

| Property | Type | Notes |
|---|---|---|
| `changeMinutes` | [Duration](#duration) | At least 1. How long changing clothes takes. Also how long the player takes to change clothes in the inventory or wardrobe, taken once as they close it, if they're wearing something different from when they opened it. |

#### Talking

Talking pauses what someone was doing until it's over. If their goal is a quota need that's then closed or done, they give up on it and choose again.

| Property | Type | Notes |
|---|---|---|
| `refuseUrgency` | number | At least 0. Someone whose goal is at least this urgent refuses to talk, as does someone following someone, or on their way to an appointment that hasn't started. Someone waiting at an appointment refuses anyone but the player, whatever their goal. |
| `agreeUrgency` | number | At least 0. Someone asked by an `ask` step with `forMinutes` or an `appointment` only says yes if none of their needs would be at least this urgent by the end of that time. |
| `wakeLevel` | number | From 0 to 100. How much the sleep need rises for someone woken to talk. |
| `askAboutMinutes` | [Duration](#duration) | At least 1. Asking whether someone has seen a person. |
| `askDoingMinutes` | [Duration](#duration) | At least 1. Asking what someone is doing. |

#### Socializing

About the need with the `socializing` role, met (at its `satisfyPerHour`) only while chatting with a friend (a [Relationships](#relationships) score of at least `friendScore`). It's chosen with its urgency times `seekFactor`. A need with a `seek` step looking for friends is only chosen by someone with a friend, when there's somewhere to look for one.

When someone starts a task, they and each friend there may chat: each is willing by their socializing urgency times their score out of 100, less their goal's urgency times `chatGoalWeight` (unless their goal is socializing), and the more willing starts if at least `chatUrgency`. Neither can be talking, the starter can't be asleep or on their way to an appointment, and the other can't be asleep (unless the starter's socializing urgency is at least `wakeUrgency`). The other agrees unless their goal is at least `refuseUrgency`, and if they don't, the next most willing pair is tried. The player decides for themselves: someone asking the player stops time until the player answers, and waits `askPlayerAgainHours` after being turned down. Unless told what the friend is doing since their goal was chosen, they ask what it is first (taking `askDoingMinutes` more). When any talk between two people the game decides for ends with them still together, each tells the other what they're off to do next, once both have chosen it, such as walking home, and each remembers it as what the other said they were doing.

Seeking out a friend with a `seek` step, the person picks a friend and place from clues, each weighing its weight in `clues`: the friend's workplace during their work hours, or home otherwise; their last sighting (or where they said they were going), fading to nothing after `sightingHours`; and places for needs met in a quarter on some days, within hours and not done. Each weight is divided by 1 plus the walk in minutes over `nearMinutes`, and multiplied by the hours since they last talked over that plus `recentHours`. The current place is never chosen. They look around for the step's `minutes`, calling out to a friend leaving the place they're heading to, and otherwise ask someone there what they've seen of their friends.

| Property | Type | Notes |
|---|---|---|
| `chatMinutes` | [Duration](#duration) | At least 1. How long a chat takes. |
| `chatUrgency` | number | At least 0. How willing someone must be to start a chat. |
| `chatGoalWeight` | number | At least 0. How much a goal's urgency counts against stopping to chat. |
| `wakeUrgency` | number | At least 0. How urgent socializing must be to wake a sleeping friend. |
| `seekFactor` | number | More than 0. Multiplies socializing's urgency when choosing a goal. |
| `recentHours` | number | More than 0. How quickly a friend not talked with lately becomes the likelier one to seek. |
| `nearMinutes` | number | More than 0. How quickly places farther away become less likely to be searched. |
| `askPlayerAgainHours` | number | More than 0. How long someone the player turned down waits before asking again. |
| `clues` | [Seek Clues](#seek-clues) | How much each kind of clue weighs. |

#### Seek Clues

| Property | Type | Notes |
|---|---|---|
| `workplace` | number | At least 0. The friend's workplace during their work hours. |
| `home` | number | At least 0. The friend's home outside their work hours. |
| `sighting` | number | At least 0. Where the friend was last seen, or said they were going. |
| `gathering` | number | At least 0. Places where people gather for a need met only on some days. |

#### Idle

Someone who doesn't choose a need waits at a place, then decides again.

| Property | Type | Notes |
|---|---|---|
| `place` | [Place](#place) | Where they wait. |
| `minutes` | [Duration Range](#duration-range) | Minimum at least 1. How long they wait. |
| `activity` | string | Optional. What they're shown to be doing. |

#### Start

A new game starts at midnight on the first day of a week of the calendar's `startYear`: its `startSeason` and `startWeek`, or a random one where it has none (see [Calendar Settings](#calendar-settings)). Everyone is at home asleep, with each level need at its `startLevel`, except anyone other than the player whose work hours include midnight on a working day, who starts awake at work. Each sleeper wakes `wakeMinutes` from `wakeHour` (at least a minute after midnight), and time runs until the player has woken and finished their sleep's steps, such as changing out of night clothes, which are done for them. An event that fires as they wake (such as the offer to skip the introduction) puts those steps on hold, and they're left for the player to take themselves.

| Property | Type | Notes |
|---|---|---|
| `wakeHour` | integer | From 0 to 23. The hour people wake around. |
| `wakeMinutes` | [Integer Range](#integer-range) | How many minutes from `wakeHour` each sleeper wakes. |

#### Player Time Settings

The other ways the player is offered to wait, besides until someone arrives or leaves or the next part of the day starts, and the shorter shifts they can choose when they start a quota need measured in time. A shift is offered only if it's shorter than the shift anyone else would choose; it counts the time spent on the need's `do` steps, so one that lasts until a time takes off the least walking to its first `do` step. Each is offered once, in order.

| Property | Type | Notes |
|---|---|---|
| `waits` | list of [Player Time Choice](#player-time-choice) | Optional (empty). |
| `shifts` | list of [Player Time Choice](#player-time-choice) | Optional (empty). |

#### Player Time Choice

How long to wait or spend on something. Has exactly one of `minutes` and `until`.

| Property | Type | Notes |
|---|---|---|
| `minutes` | [Duration](#duration) | At least 1. So many minutes. |
| `until` | string | `nextDayPart`: until the next part of the day starts. |

#### Place

`"home"`, `"workplace"` (the business's place, or home if it's run from home), `"otherHome"` (the home of another household, weighted by 1 over 1 plus the walk in minutes, or the nearest for an estimate; any house but their own counts as one for the player and for `at`), in steps only `"partnerHome"` (the home of the person's partner, the one these steps last talked with or asked) and `"jobSite"` (the place of the person's job for the need, taken on by an `ask` step with a `job`, while it isn't done; nowhere without one), or an object: a quarter, with `quarterKinds`, or in steps only, a place a `remember` step before it remembered, with `remembered`.

| Property | Type | Notes |
|---|---|---|
| `quarterKinds` | list of [Quarter Choice](#quarter-choice) | Optional. Not with `remembered`. The kind is chosen by frequency among the village's kinds, then a quarter of it, weighted by 1 over 1 plus the walk in minutes. |
| `nearest` | boolean | Optional (false). Not with `remembered`. The nearest quarter of any of the kinds instead. |
| `remembered` | string | Optional. Not with `quarterKinds`. The name of a place a `remember` step remembered. |

#### Quarter Choice

| Property | Type | Notes |
|---|---|---|
| `quarterKind` | string | A quarter kind id. |
| `frequency` | [Frequency](#frequency) | Optional (`common`). How often the kind is chosen. |

#### Need

Has exactly one of `level` and `quota`, and exactly one of `place` and `steps`. A need with a `place` has two steps: going there, then a `do` step without minutes of its own (which meets the quota, for a quota measured in time). A need is work if any of its own steps goes to `"workplace"`. Only people with a business have it, and their profession's business `hours`, if it has them, replace its own. For people in a business whose profession has `steps`, those replace the need's own steps. The need's main place is where the first `do` step of its own steps is done (the place of the last `goTo` step before it).

| Property | Type | Notes |
|---|---|---|
| `id` | string | |
| `title` | string | Shown to the player, with its level's title for a need with `levels`. |
| `icon` | string | A Game Icon id. Stands for the need where it's shown to the player. |
| `category` | string | `personal`, `work`, or `household`: where it's shown to the player, with their own needs, their work, or their household's chores. `work` and `household` are only for quota needs. |
| `role` | string | Optional. `sleep` (required on one need when there are needs) or `socializing`, each on at most one level need. |
| `activity` | string | Optional (the title). What someone meeting it is shown doing, unless their step has its own. For a need that's work, the activity of the profession of the person's business comes before it. Someone seen meeting it is described with the activity of the step they were on, and someone asked what they're doing for it tells the activity of the step they're on, or else of their next `do` step. |
| `when` | [Condition](#condition) | Optional. Checks `self`. Who has the need. Without it, everyone does. |
| `place` | [Place](#place) | Optional. Where it's met, for a need without `steps`. |
| `steps` | list of [Step](#step) | Optional. At least one item, with at least one `do`, `wander`, or `seek` step. What people do to meet it, in order, for a need without a `place`. |
| `onFail` | [Step Failure](#step-failure) | Optional (`stop`). What happens when one of its steps fails, for causes nothing closer to the step gives a result for. |
| `finally` | list of [Step](#step) | Optional. Only with `steps`. Steps carried out whenever its steps are left (see [Step](#step)), for a need that's work, after a profession's steps too, but not after an appointment's. |
| `hours` | [Hours](#hours) | Required for quota needs, with `days` and `onSpecialDays` allowed. Optional for level needs, without them. |
| `level` | [Level Need](#level-need) | Optional. Makes it a level need. |
| `quota` | [Quota Need](#quota-need) | Optional. Makes it a quota need. |

#### Step

One step of what someone does to meet a need. Each kind of step allows only some of the settings. The steps are carried out in order, each checked when it's reached: a step whose `when` isn't met is passed, a step that's already done (such as being where a `goTo` step goes) is passed, and otherwise it's carried out. Steps that take time can be interrupted by talking, after which they carry on.

A step fails when it can't be done, and then what happens is its `onFail` for the cause, or that of the `repeat`, `group`, or `choose` step, option, step list, or need it's in, the closest first (see [Step Failure](#step-failure)), except that a step in a `finally` always goes on to the next step. The causes are `no` (an `ask` step answered no, or someone said no to starting an appointment), `nobody` (no one to talk with, ask, lead, or find), `unreachable` (nowhere to go, or no way there), `missing` (what the step needs isn't at hand), `left` (the person left where the steps after the last step that goes somewhere were being done, other than through a step that goes somewhere; a `talk` or `ask` step `with` `sought` goes back to the `seek` step before it instead), `interrupted` (an appointment for another need took over), `hours` (it was reached outside its `hours`, or they ended while it was being carried out, or the need's hours ended while time spent on it was interrupted), `noShow` (no one came to an appointment, or a `meet` step's wait ended without it starting, and no one said no), `noOption` (none of a `choose` step's options can be chosen), `shy` (someone wouldn't be covered enough for their [Modesty Rule](#modesty-rule), on a `dress` step or an `ask` step that makes an appointment), and `timeout` (a `gate` step's `timeout` passed).

* `goTo`: done once the person is at a place like `place` (required). Otherwise they walk there the quickest way, and it fails as `unreachable` if there's nowhere to go or they don't get there. For the need with the `socializing` role, it goes where the person chose to look for a friend instead.
* `do`: spends time where the person is, meeting a level need, or for a quota need with `meetsQuota`, counting toward it. Without `minutes`, it takes the rest of the time chosen for the goal: for a level need, until it's met (or for a nap, the nap's length), and for a quota need, what's left of the shift chosen when the goal was chosen. With `minutes` and `meetsQuota`, in a need measured in time, it takes at most what's left of the shift. Either way, it uses up that much of the shift, and is passed once none is left. With `atWork`, they're at work while doing it. With `hours`, it stops at their end, and fails as `hours`. With `partnerMeets`, the person's partner has that need met while they follow the person through it (such as an appointment's client), if they have it.
* `take`: done once the person carries its `bundle`. Otherwise they pick up things of `kind` (required) from `from` (required), if they're at home (or it fails as `missing`), and carry them in the bundle: for `clothing` from the `wardrobe`, the clothes kept at home that can be worn now, their own, or their household's with `owner` `household`; only the pieces of their own outfits of the kind `outfit`, if given; and only those that aren't accessories, unless `accessories`.
* `put`: done once the person no longer carries its `bundle` (or never took it). Otherwise they put it down: with `kind`, its things go to `to` (required with `kind`), if they're at home (or it fails as `missing`), where with `afterDelay` they can't be used until that long after, and are shown doing `delayActivity` until then; without `kind` (for a bundle a `make` step made), it's done with. Only a `bundle` taken or made by a step before it can be put down, with the same `kind` it was taken with, or without one, for one that was made.
* `make`: makes `bundle` for the person to carry, in place of the bundle `replaces`, if given, which must be one taken or made before it. The bundle made carries the things of the one it replaces, as the same kind of things.
* `group`: carries out its `steps` (required, with at least one item), as though they were in its place.
* `dress`: done once the person has on all of one of their outfits of the kind `outfit` (required) (for one that's nothing at all, once they're wearing nothing). Otherwise they change into their first outfit of the kind with every piece at hand, taking `changeMinutes`, or it fails as `missing`. While they, or a partner changing with them (see `withPartner`), wouldn't be covered enough for their [Modesty Rule](#modesty-rule) in it, where they are, on the step, they wait for others to leave, `checkMinutes` at a time (see [Modesty Cover Up](#modesty-cover-up)), and it fails as `shy` once they've waited `waitMinutes`, or at once if they'd still be too shy with only their own households and each other there. The person remembers the pieces it replaced (everything else they had on, for a complete outfit, or what its pieces overlap), however long they wear it.
* `undress`: done once the person has none of their outfits of the kind `outfit` (required) changed into (for one that's nothing at all, that they changed into from other clothes). Otherwise they change out of it, taking `changeMinutes`, putting back on the pieces it replaced that are at hand, and then filling any gaps from the rest of the day clothes they're partly wearing, or after a complete outfit, from the everyday outfit with the most pieces at hand. Changing out of night or work clothes when choosing a goal works the same way.
* `countRun`: counts a run of a quota measured in runs.
* `choose`: carries on with the steps of one of its `options` (required, with at least one item), or past the `choose` step for one without steps. With `first`, it's the first whose `when` is met, or if none is, the step is passed. Otherwise, it's one chosen by frequency among those whose `when` is met and whose places (other than remembered ones) can be reached, with each frequency's chance shared as it would be among all the options, and it fails as `noOption` if there's none. For a quota need, someone the game carries the steps out for leaves out options whose steps from there to the end could take longer, with the most minutes of their `do` steps and the walking, than is left of the need's hours today, unless none would fit.
* `call`: carries out the steps of the step list whose id is `list` (required), as though they were in its place. A step list can't call itself, directly or through other step lists.
* `stop`: skips the rest of the steps.
* `remember`: remembers where the person is by `name` (required), for a later step to go to (or check they're at) with a remembered place.
* `wait`: done once `minutes` have passed since it was reached, the next time it's `untilHour` (at once, if it's that hour exactly), or once `until` is met, meanwhile without meeting the need. It has exactly one of them.
* `wander`: done once `minutes` (required) have passed since it was reached. Until then, they walk to another quarter of one of `place`'s kinds (required, and a quarter), with the kind chosen by frequency and nearer quarters more likely, and stay `stopMinutes` (required, minimum at least 1) there, again and again, staying less to finish on time. The time staying meets the need, and counts toward its quota with `meetsQuota`, which also takes the minutes from the shift. With `atWork`, they're at work while staying.
* `seek`: looks for someone for `minutes` (required), walks there, and looks around, which doesn't meet the need. Looking for friends (see `who`), it looks for a friend who meets `who`: it picks a friend and a place they might be from clues (see [Socializing](#socializing)). Otherwise it looks for anyone who meets `who` (anyone at all, without it, the person's own household included), at a place like `place`, or without one, in any quarter: for a quarter, a kind chosen by frequency, then a quarter of it weighted by 1 plus how many such people the person has seen there within `sightingHours`, over 1 plus the walk in minutes over `nearMinutes` (see [Socializing](#socializing)), and for `"otherHome"`, another household's home weighted by 0.25 plus how many such people live there and work from home, plus how many the person has seen there, over the same. Without a place, or for `"otherHome"`, the place they're in isn't chosen. With `meetsQuota`, looking around takes from the time chosen for the goal and counts toward the quota, as with `do`, so looking for clients can be work. It fails as `nobody` if there's nowhere to look.
* `talk`: talks for `minutes` (required) with someone where the person is, as a chat, which meets the socializing need of each of them who counts the other as a friend. With `meetsQuota`, the time talking counts toward the quota and takes from the shift instead, as with `do`, and doesn't meet the person's socializing need. With `partnerMeets`, the one talked with has that need met while they talk, if they have it, instead of socializing. It's someone who isn't asleep, talking, or too busy to talk, meets `who`, and is the one `with` names, or the player (unless the world is headless) if they aren't doing anything or being asked something else, and haven't turned the one asking down within `askPlayerAgainHours`, see [Socializing](#socializing). They become the person's partner. It fails as `nobody` if there's no one. The player is asked whether they'll talk, and stops time until they answer. If they say no, it fails as `no`.
* `ask`: asks such a person (or the player, if they aren't doing anything or being asked something else, and haven't turned the one asking down within `askPlayerAgainHours`, see [Socializing](#socializing)) a question, which takes `minutes` (required), and remembers the answer by `name` (required) for the `answeredYes` and `answeredNo` conditions of later steps. The answer is yes by `chance` (required). With `forMinutes`, it's also no unless the one asked can spare that many minutes: none of their needs would be at least `agreeUrgency` (see [Talking](#talking)) by the end of them, with their level needs rising meanwhile and that much less time left for their quotas. The one asked becomes the person's partner. With `appointment`, a yes also makes an appointment (see [Step Appointment](#step-appointment)), and the answer is no if there's no time for one, or if either of them would be too shy for it: at its place and time, with only the other there, they wouldn't be covered enough for their [Modesty Rule](#modesty-rule) in their first outfit of the kind of a `dress` step of its steps they change for (all of them for the person, and those `withPartner` for the one asked), on that step. A no for that fails it as `shy` instead of `no`, and the player can't say yes to one they'd be too shy for. With `job`, a yes also takes on a job (see [Step Job](#step-job)), and the answer is no if there's no place for it. With `forced`, which only events can have, the player has to say yes: they're asked even if they turned the one asking down lately, they can't say no, and they aren't too shy for its appointment. Asking meets the goal's quota and the partner's need with `meetsQuota` and `partnerMeets`, as for `talk`. The player answers yes or no themselves, with time stopped until they do (no `forMinutes` check applies to them), and saying no counts as turning the one asking down. A no fails it as `no`, and having no one to ask, as `nobody`. It requires a `player`, with which the player asks it in conversation (see [Step Player](#step-player)).
* `lead`: has the person's partner, if they're there, awake, and not talking or already following someone, follow the person for at most `minutes` (required), going wherever they go, or else it fails as `nobody`. The player follows them as part of their steps instead (putting their own on hold), until they're let go, `minutes` are up, they stop, or they call it off in conversation. It interrupts whatever the partner was doing, and someone following is too busy to talk.
* `release`: lets go of anyone following the person, who then choose what to do next. Anyone still following is also let go when the person is done with the steps (or gives up on them).
* `meet`: only directly among an appointment's `steps` (see [Step Appointment](#step-appointment)). Done once the appointment starts (see [Step Appointment](#step-appointment)). Otherwise the person walks to the appointment's place, and waits there until its time, and then for up to `minutes` (required) past it for the other. Once that's over, it fails as `no` if someone said no to starting it and neither has left since, or otherwise as `noShow`, or as `unreachable` if there's no way there. With `meetsQuota`, the time the worker spends waiting there counts toward the quota. It can't have an `onFail`: failing for any cause gives up the steps, which calls off the appointment.
* `repeat`: carries out its `steps` (required, with at least one item, and including a `do` step with `meetsQuota`), then carries them out again for as long as some of the shift is left and the need is open and not done. With `reconsider`, after a pass, if another of their needs would be considered as a goal and weighs more than the goal does, someone other than the player stops. The player is asked whether to keep going after every pass of one that reconsiders, with time stopped until they answer. The steps after it are carried out once it stops. Only for needs measured in time.
* `gate`: only in events. Done once `until` is met, once `on` happens (while `until` is met, if it has both), or with neither, once `delay` has passed since it was reached, chosen then. It holds no one up. With `until` or `on`, it fails as `timeout` once `timeout` has passed since it was reached, if it has one. It has at least one of `until`, `on`, and `delay`, and doesn't have `delay` with `until` or `on`, or `timeout` without them.
* `narrate`: only in events. Tells the player `text` (required), as their character's thoughts with `thought`, taking `minutes` if it has them.
* `hint`: only in events. Gives the player `text` (required) as a hint about the parts of the interface whose ids are in `ui` (required), without interrupting them. With `role`, it's about that person's parts, such as the talk button beside their name. With `close`, the player closes it, or uses the first part it's about (such as taking the way), and the event waits until they have.
* `set`: only in events. Sets the values in `set` (required).
* `reveal`: only in events. Reveals the parts of the interface whose ids are in `ui`, and the hidden houses whose ids are in `places`. It has at least one of them.
* `hide`: only in events. Hides the houses whose ids are in `places` (required), each the `home` of a [Household Template](#household-template), until a `reveal` step reveals them (see [House](#house)).
* `direct`: only in events. Gives the event's role named `role` (required) its `steps` (required, with at least one item) and `finally` to carry out as steps of their own, which start with nothing taken, remembered, or asked; a group role gives everyone in it their own copy. With `waits`, the event's steps go on once the role's are done (for a group role, everyone's).
* `skipTutorial`: only in events. Skips the tutorial (see [Events](#events)).

Steps other than `goTo`, `do`, `dress`, `undress`, `wait`, `wander`, `seek`, `talk`, `ask`, `meet`, `repeat`, `narrate`, and `direct` with `waits` take no time.

| Property | Type | Notes |
|---|---|---|
| `step` | string | `goTo`, `do`, `take`, `put`, `make`, `dress`, `undress`, `countRun`, `repeat`, `group`, `choose`, `call`, `stop`, `remember`, `wait`, `wander`, `seek`, `talk`, `ask`, `lead`, `release`, `meet`, `gate`, `narrate`, `hint`, `set`, `reveal`, `hide`, `direct`, or `skipTutorial`. |
| `id` | string | Optional. Unique among the steps of its need, step list, appointment, or profession (including those of its `repeat` and `group` steps, options, and `finally` steps). Names it for an `onFail` to skip to, or for a `repeat` step, to go on with or leave. |
| `when` | [Condition](#condition) | Optional. Checks `self` (the person), `other` (their partner), `location` (where they are), `world`, and `steps`. When it's carried out. |
| `hours` | [Hours](#hours) | Optional (any hour). Without `days` or `onSpecialDays`. The hours it can be carried out in. |
| `onFail` | [Step Failure](#step-failure) | Optional. Not allowed in a `finally`. What happens when it fails, and for a `repeat`, `group`, or `choose` step, when any step in it fails, for causes nothing closer gives a result for. |
| `place` | [Place](#place) | `goTo`, `wander`, and `seek` only. Required for `goTo` and `wander`. Not allowed for `seek` looking for friends. Where to go, or for `seek`, where to look (anywhere, without it). |
| `minutes` | [Family Duration](#family-duration) | `do`, `wait`, `wander`, `seek`, `talk`, `ask`, `lead`, `meet`, and `narrate` only. Optional, but required for a `do` step of a need measured in runs or of an event, for a `wait` step without `untilHour` or `until`, and for `wander`, `seek`, `talk`, `ask`, `lead`, and `meet` steps. Whole numbers. How long it takes, for `lead`, the longest the partner follows, or for `meet`, how long past the appointment's time to wait for the other. |
| `early` | [Duration](#duration) | `meet` only. Optional (0). How long before the appointment's time to arrive. |
| `untilHour` | integer | `wait` only. Optional. From 0 to 23. The hour it waits until. |
| `until` | [Condition](#condition) | `wait` and `gate` only. Optional. Checks what `when` checks. For `wait`, the condition it waits for, and for `gate`, the condition it waits for (with `on`, the condition `on` must happen while). |
| `on` | [Event Happening](#event-happening) | `gate` only. Optional. What it waits for to happen. |
| `delay` | [Duration Range](#duration-range) | `gate` only. Optional. Minimum at least 1. How long it waits, without `until` or `on`. |
| `timeout` | [Duration Range](#duration-range) | `gate` only. Optional. Minimum at least 1. How long it waits for `until` or `on` before it fails as `timeout`. |
| `text` | [Long Text](#long-text) | `narrate` and `hint` only. What the player is told. A [Template](#template) whose only placeholders are `other` and, in an event's own steps, the event's roles other than its group roles (see [Event Role](#event-role)), each used as `{other}` is in an [Other Person Text](#other-person-text) for the other person or that role, and in a `hint`, `quarter`: `{quarter.x}` is the title of the town's first quarter of the kind `x`, which must be a [Quarter Kind](#quarter-kind) id. |
| `thought` | boolean | `narrate` only. Optional (false). Whether it's the player character's thoughts rather than narration. |
| `ui` | list of string | `hint` (required) and `reveal` (optional) only. Unique and not blank. The ids of the parts of the interface it points at or reveals (see [Events](#events)). |
| `places` | list of string | `reveal` and `hide` only. Optional for `reveal`. Not blank. The ids of the houses it reveals (each one that starts hidden or that a `hide` step hides) or hides. |
| `set` | [Step Set](#step-set) | `set` only. The values it sets. |
| `role` | string | `direct` (required) and `hint` (optional) only. The name of one of the event's roles (see [Event](#event)), other than a group role for `hint`. For `direct`, who carries out its steps, and for `hint`, whose parts of the interface it's about. |
| `waits` | boolean | `direct` only. Optional (false). Whether the event's steps wait for the role's to be done. |
| `close` | boolean | `hint` only. Optional (false). Whether the player closes the hint, which the event waits for. Using the first part of the interface it's about closes it too. Otherwise the player can't close it. |
| `stopMinutes` | [Duration Range](#duration-range) | `wander` only. How long they stay at each quarter. |
| `activity` | string | `do`, `wait`, and `wander` only. Optional (the need's activity). What someone doing it is shown doing. `{partner}` in it stands for their partner (the one their steps last talked with or asked, such as an appointment's client), by name, or "you" for the player, such as `Teaching {partner} to swim`. |
| `meetsQuota` | boolean | `do`, `wander`, `seek`, `talk`, `ask`, and `meet` only. Optional (false). Only for a quota measured in time. The time spent on it counts toward the quota (for `meet`, the worker's time waiting). |
| `partnerMeets` | string | `do`, `talk`, and `ask` only. Optional. A need id. The need the step meets for the partner while it lasts, if they have it. |
| `atWork` | boolean | `do`, `wander`, and `seek` only. Optional (false). The person is at work while doing it. |
| `kind` | string | `take` and `put` only. Required for `take`. `clothing`. The kind of things it takes or puts down. |
| `from` | string | `take` only. `wardrobe` (where the household keeps its clothes at home). Where it takes things from. |
| `to` | string | `put` only. Required with `kind`, and not allowed without it. `wardrobe`. Where it puts things. |
| `owner` | string | `take` only. Optional (`self`). `self` or `household`. Whose clothes it takes. |
| `outfit` | string | `take`, `dress`, and `undress` only. Optional for `take`. `everyday`, `work`, `night`, or `nothing`. |
| `withPartner` | boolean | `dress` and `undress` only. Optional (false). The partner (the one these steps last talked with or asked) changes the same way at the same time, if they're there, awake, and not talking, such as a friend going swimming with them. It interrupts what they were doing, such as following. The player's clothes are changed at once. |
| `modestyComfort` | integer | `do`, `dress`, `undress`, `wait`, `wander`, `seek`, `talk`, `ask`, and `meet` only. Optional (0). From -100 to 100. How much more (or less, when negative) comfortable people are with how covered they are while it's the step they're on, such as for a swimming lesson (see [Modesty Settings](#modesty-settings)). |
| `accessories` | boolean | `take` only. Optional (true). Whether it takes accessories too. |
| `bundle` | [Step Bundle](#step-bundle) | `take`, `put`, and `make` only. The bundle it takes things into or makes (with its `title`), or for `put`, the id of the bundle it puts down (without one). |
| `replaces` | string | `make` only. Optional. The id of a bundle the one it makes replaces. |
| `afterDelay` | [Duration](#duration) | `put` only, with `kind`. Optional. How long until its things can be used. |
| `delayActivity` | string | `put` only. Required with `afterDelay`, and not allowed without it. Not blank. What its things are shown doing until they can be used, such as "Drying". |
| `steps` | list of [Step](#step) | `repeat`, `group`, and `direct` only. The steps it repeats, or for `group`, carries out, or for `direct`, gives the role. |
| `finally` | list of [Step](#step) | `repeat`, `group`, and `direct` only. Optional. Steps carried out whenever its steps are left, for `repeat`, once the loop as a whole is done. |
| `reconsider` | boolean | `repeat` only. Optional (false). Whether someone stops repeating (or the player is asked) when something else is more urgent. |
| `options` | list of [Step Option](#step-option) | `choose` only. The options it chooses from. |
| `first` | boolean | `choose` only. Optional (false). Whether it takes the first option whose `when` is met. |
| `list` | string | `call` only. A step list id. |
| `name` | string | `remember` and `ask` only. The name it remembers the place or the answer by. |
| `with` | string | `talk` and `ask` only. `sought` (the friend a `seek` step chose to look for, or after a `seek` step with `who`, anyone there), `partner` (the one these steps last talked with or asked), or `anyone`. Who to talk with. |
| `who` | [Condition](#condition) | `talk`, `ask`, and `seek` only. Optional. Checks `self` (the person), `other` (the one considered), `location` (where the person is), and `world`. Without it, anyone can, the person's own household included. Only people who meet it can be talked with or are looked for. A `seek` step whose `who` has `other` with the `friend` flag set (outside its `not` and `any`) looks for friends: it picks a friend and where they might be from clues (see [Socializing](#socializing)), so it can't have a `place`. |
| `chance` | [Step Chance](#step-chance) | `ask` only. The chance the answer is yes. |
| `forMinutes` | [Family Duration](#family-duration) | `ask` only. Optional. Whole numbers. How long saying yes takes the one asked, such as going with the person to their home, which they must be able to spare. |
| `appointment` | [Step Appointment](#step-appointment) | `ask` only. Optional. An appointment a yes makes, to meet later at a time that suits the one asked. |
| `job` | [Step Job](#step-job) | `ask` only. Optional. Not with `appointment`. A job a yes takes on. |
| `forced` | boolean | `ask` only. Optional (false). Only in events. Whether the player has to say yes. |
| `player` | [Step Player](#step-player) | `goTo`, `do`, `take`, `put`, `dress`, `undress`, `wait`, and `ask` only. Required for `ask`. How the player takes the step. |

A person can be in the middle of several needs' steps: their current ones, others on hold, and steps for appointments waiting for them to set off. Each keeps its own bundles, remembered places, partner, and answers, and forgets them once it's done or given up. A bundle is carried in the person's inventory, standing for the things taken into it, which are carried with it, and only its step can put it down. When steps are given up, the things in their bundles stay carried, and the bundles are done with. Someone other than the player only has others on hold while an appointment for the same need is under way (see [Step Appointment](#step-appointment)). When the current ones end, the last ones put on hold carry on.

Estimates of walking follow every way the person could go from where they are, with conditions as they are now: every option of a `choose` step they could choose (with `first`, only the first whose `when` is met), up to 64 ways, past which only the first option is followed, and the steps a `repeat` step repeats count once. Each estimate is the fewest and most minutes of the ways. How urgent a quota is counts the most walking, so people set out in time whichever way they go, while whether there's time today for a shift or run counts the least, so people don't turn down what they could do. Setting off for an appointment allows for the most. A `wander` step counts the walk to the nearest quarter of its kinds. Choosing a need as a goal only needs the places of steps outside `choose` options and appointments to be reachable (other than remembered places, partners' homes, and job sites). A run counts toward its quota as the most minutes of `do` steps any way through the need's steps could take: every option of a `choose` step (and none, for one with `first` whose options all have a `when`), and steps with a `when` both carried out and passed by. Whether a run fits in today's hours counts the fewest.

#### Step Failure

What happens when a step fails: `"next"` (carry on with the step after it), `"stop"` (give up the steps), `"loopContinue"` (end this pass of the nearest `repeat` step around where the `onFail` is, for a `repeat` step's own, itself, which then decides whether to go round again), `"loopBreak"` (leave that loop, carrying on after it), an object with `skipTo` (carry on from the step with that `id`, among the steps of the same need, step list, appointment, or profession as where the `onFail` is), an object with `loopContinue` or `loopBreak` naming the `id` of a `repeat` step around where the `onFail` is, to go on with or leave that loop, or an object with a result for each cause, whose property names are causes (see [Step](#step)) and whose values are one of the others. A cause it has no result for is left to what the step is in. Going on with or leaving a loop needs a `repeat` step around where the `onFail` is (an appointment's steps are in none), and `skipTo` can't name a `repeat` step it's inside. Skipping to a step that isn't found gives up the steps.

Leaving steps that have a `finally` (the steps of a need, step list, option, appointment, or `repeat` or `group` step), however that happens, carries out their `finally` steps first, innermost first, then carries on where it was going: by finishing them, skipping elsewhere, `loopBreak`, giving up the steps, or the steps being given up from outside, such as when setting off for an appointment for another need (which finishes up first, on the way). A `meet` step that fails, or an appointment that's called off, gives up its steps at once, without its `finally` steps. Heading home to cover up (see [Modesty Cover Up](#modesty-cover-up)) does too. The player keeps a bundle a `make` step made, rather than the steps being given up, when a later `put` step puts it down: they carry on from the last `goTo` step before that `put` step (or the `put` step itself), to finish later. Someone the game decides for drops it.

| Property | Type | Notes |
|---|---|---|
| `skipTo` | string | Optional. The `id` of the step to carry on from. Not with causes, `loopContinue`, or `loopBreak`. |
| `loopContinue` | string | Optional. The `id` of a `repeat` step around where the `onFail` is, to end this pass of. Not with causes, `skipTo`, or `loopBreak`. |
| `loopBreak` | string | Optional. The `id` of a `repeat` step around where the `onFail` is, to leave. Not with causes, `skipTo`, or `loopContinue`. |

#### Step Bundle

The id of a bundle, or an object:

| Property | Type | Notes |
|---|---|---|
| `id` | string | Not blank. |
| `title` | string | Required for `take` and `make`, and not allowed for `put`. What the bundle is called, such as "Washing". |

#### Duration

A whole number of minutes, at least 0, or text with hours and minutes (`"1:30"`), or days, hours (up to 23), and minutes (`"2:15:35"`), with two digits of minutes up to 59.

#### Step Appointment

An appointment an `ask` step makes when the answer is yes, for the one asking (the worker) and the one asked (the client), either of whom can be the player. In the same conversation, the worker first asks to meet right away: as soon as they're done talking and both could set off and get to `place` (see below). If that doesn't fit, they ask for the earliest later time on the hour or half hour. Either way, it must be up to `withinHours` ahead, all within `hours`, that's at least `gap` (beyond how long it takes) from either one's other appointments, and when the client could spare the time it takes them: the walk to it and the minutes of the `do` and `wait` steps after its `meet` step (or the `ask` step's `forMinutes`, if it has them). Like `forMinutes`, they can spare it if none of their needs would be at least `agreeUrgency` (see [Talking](#talking)) by the end of it: level needs rise for that long, from where they are now if it's within the hour, or else from nothing (they'd see to them in the meantime), and quota needs have that much less of their hours left from then, with as much still to do as now, or all of it in a later day or week. If there's no such time, the answer is no.

Its `steps` have exactly one `meet` step, directly among them. When it's made, each of them has steps for it, waiting until it's time to set off: the worker its `steps`, and the client their part in them, from its `meet` step. Waiting steps don't change what they're doing. Each sets off when there's just time to change out of night or work clothes they won't need, then, for the worker, carry out the steps before its `meet` step, and walk there to arrive its `meet` step's `early` before its time, as estimated from where they are (following the steps before it as other estimates of walking do, and counting `changeMinutes` for each change of clothes they'd make). Those steps can only be `goTo`, `take`, `put`, `make`, `dress`, `undress`, `remember`, `choose`, and `stop` steps, such as putting on work clothes. Setting off, the worker puts the steps they were in the middle of on hold if they're for the same need, or otherwise fails their current step as `interrupted`. The client's current step fails as `interrupted`, they let go of anyone following them, and they take part in the worker's steps instead: going there, meeting the worker, and following them. Both go there and wait with its `meet` step. It starts once one asks the other and they say yes, even before its time. A worker the game decides for asks the client once the worker is ready: at its place, having set off for it, on its `meet` step, and not walking, talking, or asleep. The client can be asked once they're there and not walking, talking, or asleep (and for the player, not doing anything or being asked something else). Anyone the game decides for says yes if they're ready, as above. Someone who said no isn't asked again until either of them leaves and comes back, the schedules' `askToStartAgain` (see [Schedules Settings](#schedules-settings)) has passed, or, if they said no before its time, its time. Once someone has said no, a client the game decides for tells the worker once they're ready, and the worker answers the same way. Once it starts, the worker carries out the steps after it, with the client as their partner, while the client follows them (staying with them, or going wherever the steps go) until they're done, or for at most as long as those steps take and `patience` more. Calling it off, or a `meet` step that fails (such as when the other hasn't come by the end of its wait), gives up the worker's steps for it and the client's part in them, and anyone who had set off chooses what to do next. Either of them giving up their steps for it calls it off.

The player's appointments are shown in the sidebar (the next one) and on their status page, with the quarter a house or business is off, and the quarter of the next one is marked on the maps, as is the way to its place. When it's time for them to set off, time stops, and they're asked whether to set off or call it off, rather than changing clothes for them. Calling it off lets the other go on with their day. Setting off starts their part, as for anyone else: as the worker, the steps before its `meet` step first, then going there, and meeting the other, which they can each have done for them (meeting waits there for the other, and asks or answers as anyone else would). Whenever the other asks the player whether they're ready, or tells them they're ready now, time stops, and they're asked whether to start it. In conversation with the other while both are at its place, the player can ask whether they're ready to start it, as its worker, or once someone has said no to starting it, tell the worker they're ready now, as its client, which takes no time. Either of them who hadn't set off for it yet sets off as it starts. As the worker, they then take its `steps`, while the client follows them, and is let go once they're done or give them up. As the client, they stay with the worker, going where they go, until they're let go. The other waits for the player as for anyone else, and the player is told if the other gave up waiting, or never came.

| Property | Type | Notes |
|---|---|---|
| `place` | [Place](#place) | Where they meet, worked out for the worker when it's made, with the client as their partner (so `partnerHome` is the client's home). |
| `withinHours` | integer | Optional (24). At least 1. How many hours ahead to look for a time. |
| `hours` | [Hours](#hours) | Optional (any hour). Without `days` or `onSpecialDays`. The hours the whole appointment must be within. |
| `gap` | [Duration](#duration) | How far apart, beyond how long it takes, someone's appointments must be. |
| `patience` | [Duration](#duration) | How much longer than its steps take the client stays with the worker once it starts. |
| `steps` | list of [Step](#step) | At least one item, with exactly one `meet` step directly among them (and none in their `repeat` steps, options, or called step lists), only the kinds of steps above before it, at least one `do` step, each `do` step with `minutes`, and no step making another appointment. What the worker does once they set off (before the `meet` step), going there and meeting (the `meet` step), and once both are there (after it). They start with nothing taken, remembered, or asked, and the steps are done once they are. Only the need's `onFail` applies to them, beyond their own. |
| `finally` | list of [Step](#step) | Optional. Steps the worker carries out whenever its steps are left, other than through its `meet` step failing or it being called off. |
| `start` | [Appointment Line](#appointment-line) | Optional (generic text). How the worker asks the client whether they're ready to start it. |
| `ready` | [Appointment Line](#appointment-line) | Optional (generic text). How the client tells the worker they're ready to start it now. |

#### Appointment Line

What one of an appointment's two says to the other about starting it (see [Step Appointment](#step-appointment)).

| Property | Type | Notes |
|---|---|---|
| `title` | string | Required. What the player can choose in conversation to say it. |
| `text` | [Long Text](#long-text) | Optional. What the player says (the `title`, without it). An [Other Person Text](#other-person-text), naming the other of the appointment. |
| `asked` | [Long Text](#long-text) | Optional. What the player is told when the other says it to them (generic text, without it). An [Other Person Text](#other-person-text), naming the other of the appointment. |

#### Step Job

A job an `ask` step takes on when the answer is yes: work for the one asked, for the need whose steps it's in. Someone has at most one job for each need, and taking on another replaces it. Until it's done, a `"jobSite"` place is where the job is, and the `hasJob` condition is met. The time they spend there meeting the need's quota (on steps with `meetsQuota`, or talking for one) counts toward the job, and once it reaches `minutes`, the job is done.

| Property | Type | Notes |
|---|---|---|
| `place` | [Place](#place) | Not `"jobSite"`. Where the work is done, worked out for the one asking when it's taken on, with the one asked as their partner (so `partnerHome` is their home). |
| `minutes` | [Duration](#duration) | At least 1. How long the work takes in all, over as many days as it takes. |

#### Step Chance

The chance, from 0 to 100, that someone asked by an `ask` step says yes: `base`, plus `perScore` times their relationship score with the one asking over 100, multiplied by the `factor` of each of `factors` whose condition they meet, less `busy` times the urgency of the goal they're busy with, if any.

| Property | Type | Notes |
|---|---|---|
| `base` | number | From 0 to 100. |
| `perScore` | number | Optional (0). Added for the highest relationship score, in proportion for less. |
| `factors` | list of [Chance Factor](#chance-factor) | Optional (none). |
| `busy` | number | Optional (0). At least 0. Taken off for each point of the urgency of the goal they're busy with. |

#### Chance Factor

| Property | Type | Notes |
|---|---|---|
| `when` | [Condition](#condition) | Checks `self` (the one asking) and `other` (the one asked). Who it applies to. |
| `factor` | number | At least 0. Multiplies the chance. |

#### Step Option

| Property | Type | Notes |
|---|---|---|
| `frequency` | [Frequency](#frequency) | Optional (`common`). How often it's chosen. |
| `when` | [Condition](#condition) | Optional. Checks what a step's `when` checks. When it can be chosen. |
| `player` | [Step Option Player](#step-option-player) | Required for the options of a `choose` step without `first`. How the player sees it. |
| `onFail` | [Step Failure](#step-failure) | Optional. What happens when one of its steps fails, for causes nothing closer gives a result for. |
| `steps` | list of [Step](#step) | Optional (none). The steps carried out when it's chosen. |
| `finally` | list of [Step](#step) | Optional. Steps carried out whenever its steps are left. |

#### Step Option Player

| Property | Type | Notes |
|---|---|---|
| `title` | string | Not blank. What the option is called, such as "Gather herbs". |

#### Step List

Steps that `call` steps can carry out, so needs and events can share them. Its steps are checked as part of each need or event that calls it. A step list that no need, profession, or event calls, directly or through other step lists, is checked on its own, leaving out what depends on the need calling it or on the bundles, places, and answers of the steps before it, and a warning is logged, since it's never carried out. Only a step list called by events, and by no need or profession, can have the kinds of step only events have.

| Property | Type | Notes |
|---|---|---|
| `id` | string | |
| `onFail` | [Step Failure](#step-failure) | Optional. What happens when one of its steps fails, for causes nothing closer gives a result for (and then what the `call` step is in). |
| `steps` | list of [Step](#step) | Optional (none). |
| `finally` | list of [Step](#step) | Optional. Steps carried out whenever its steps are left. |

#### Steps Check

What must be true of the steps being carried out, and the person carrying them out. Has at least one of its settings, and every setting it has must be met.

| Property | Type | Notes |
|---|---|---|
| `outfitAtHome` | string | Optional. `everyday`, `work`, `night`, or `nothing`. Met when the person's first outfit of the kind isn't one they're dressed in, every piece of it is worn, carried, or kept at home ready to wear, and some of it is at home. |
| `wearing` | string | Optional. `everyday`, `work`, `night`, or `nothing`. Met when the person is wearing any piece of their outfits of the kind, or for `nothing`, when they're dressed in an outfit of nothing. |
| `doneForToday` | boolean | Optional. Quota needs only. Met when this is whether the quota for the day or week is done (counting time others in the family plan to spend on a shared one), or the need's hours are over for now. For the player, it's always done, since what they started ends when they say so. |
| `open` | string | Optional. Not blank. The id of a need with a quota. Met when the person has the need and it's open now: within its hours (their profession's business `hours`, for work, if it has them), on a day it can be met (or overdue, as for starting it). |
| `at` | [Place](#place) | Optional. Met when the person is at a place like it: their home or workplace, a quarter of one of its kinds, or the remembered place. |
| `shiftLeft` | integer | Optional. More than 0. Met when at least this many minutes are left of the time chosen for the goal. |
| `businessProfession` | string | Optional. A profession id, of a profession with a business. Met when the person owns or helps in a business in that profession. |
| `answeredYes` | string | Optional. The `name` of an `ask` step before it. Met when the answer was yes. |
| `answeredNo` | string | Optional. The `name` of an `ask` step before it. Met when the answer was no, or nobody was asked. |
| `hasJob` | boolean | Optional. Met when this is whether the person has a job for the need (see [Step Job](#step-job)) that isn't done. |
| `carrying` | string | Optional. Not blank. The id of a bundle taken or made by a step before it (or in a `finally`, by any step of its steps, even one made in place of it since). Met when the person carries it. |

#### Step Player

How the player takes a step. The player starts a need's steps, as anyone else choosing it as a goal would, with the time anyone else would choose for it, when it's one they have, except a quota need once its quota is met, on a day it can't be met (unless overdue), outside its hours (their profession's business `hours`, for work, if it has them), or when the time anyone else would choose for it would be none (too little of its hours left once they've walked to its first `do` step), and a need with somewhere its steps go that can't be reached, or with a `seek` step looking for friends when they have none. Starting a need they're in the middle of carries on with it. Starting one puts any others they're in the middle of on hold, and they can switch between them. Each step is checked as for anyone else, and the player's steps are checked again after anything they do, all of them, so a step done for one counts, such as putting down a bundle at home.

The player takes `goTo`, `take` (gathering all of its `outfit`, or with a `title`), `dress`, `undress`, and `seek` steps themselves: walking where it goes, taking along, putting on, or taking off clothes in their inventory or wardrobe, or being where someone it looks for is. They talk with or ask someone for `talk` and `ask` steps in conversation. A `wait` or `wander` step is done once its time is up, whatever they do meanwhile. A step with a `title` (other than `ask`) has a button with that title that carries it out, as anyone else would, and they're told its `result` and how long it took, and the `text` of the next `goTo` step with one. They choose the option of a `choose` step without `first` themselves, from those that can be chosen, and are asked whether to keep going after each pass of a `repeat` step with `reconsider`. Every other step is carried out as they go. The step they're on, or all of their steps, can instead be done for them, as anyone else would carry them out, other than asking whether to keep going. Anything that stops time for them, such as someone asking to chat, stops what's being done for them.

| Property | Type | Notes |
|---|---|---|
| `title` | string | Required for any step but `goTo`, and not allowed for `goTo`. What its button is called, or for an `ask` step, the button in conversation that asks it, such as "Offer to help with a birth". |
| `result` | string | Required for any step but `goTo` and `ask`, and not allowed for them. What the player is told after doing it. |
| `text` | [Long Text](#long-text) | Required for a `goTo` step, optional for an `ask` step, and not allowed otherwise. For `goTo`, what to tell the player to do while it's next. For `ask`, what the player says when they ask (the `title`, without it). An [Other Person Text](#other-person-text), naming the partner of the steps for `goTo`, or the one asked for `ask`. |
| `asked` | [Long Text](#long-text) | Optional. Only for an `ask` step. What the player is told when someone else asks them its question (without it, the `title`). An [Other Person Text](#other-person-text), naming the one asking. |

In conversation with someone, the player can ask the question of an `ask` step one of their sequences is on (once they've met anyone they set off to meet), if the one they're talking with is someone it asks: they meet its `who`, and with `with` `partner`, they're the player's partner, or with `sought`, they're the friend the player looked for, if any. It takes the step's `minutes`, and is answered as for anyone else, appointments included. The player is told the answer, and with an appointment, where and when they'll meet. Talking with someone in conversation in any way does a `talk` step one of their sequences is on, if it talks with them. The player can also tell someone they're calling off what they're doing together: an appointment between them that hasn't started (or as its worker, letting the client go), or following them as part of their steps. The other carries on without them.

#### Level Need

A level from 0 to 100 that grows by `perHour` each hour, except while it's met (dropping by `satisfyPerHour`) or a `pausedBy` need is met. It's met while someone does a `do` step of it, and a `do` step without `minutes` lasts until it's 0. Its urgency rises from 0 at `urgentFrom` to 100 at 100, and is 0 outside its hours.

| Property | Type | Notes |
|---|---|---|
| `perHour` | number | At least 0. How much the level grows each hour. |
| `satisfyPerHour` | number | More than 0. How much the level drops each hour while it's met. |
| `pausedBy` | list of string | Optional. Need ids. Needs that stop this one growing while they're met. |
| `urgentFrom` | number | Optional (0). At least 0 and less than 100. The level at which it starts to be urgent. |
| `wakeUrgency` | number | Optional. At least 0. A sleeper (not the player) wakes once this need's urgency reaches it and passes sleep's, unless sleep pauses it. Without it, the need never wakes anyone. |
| `startLevel` | [Integer Range](#integer-range) | Optional (0). From 0 to 100. The level at the start of a new game. |
| `arriveLevel` | [Integer Range](#integer-range) | Optional (`startLevel`). From 0 to 100. The level when someone comes into the village from beyond it. |
| `levels` | list of [Level](#level) | Optional. The words for how high it is, shown to the player. |

#### Level

The title of the last level at or below the need's level is shown.

| Property | Type | Notes |
|---|---|---|
| `id` | string | Unique among the need's levels. Names the level for conditions and `set` steps. |
| `minimum` | number | From 0 to 100, higher than the one before. |
| `title` | string | Shown to the player. |

#### Quota Need

A quota for each day or week, measured in time or runs, met within its hours, which starts again each day or week. Measured in time, only time spent on `do` steps with `meetsQuota` counts, and steps must include at least one. Measured in runs, a run counts when its `countRun` step is carried out, steps must include one (so the need can't have a `place`), and each run counts as the minutes its `do` steps take, which must be at least 1 for one person. For a need shared by the family, everyone's progress counts, including what others plan to do: the time left in their `do` steps that meet it, or a whole run while they're partway through one (before its `countRun` step, or with it pending, for the player). Its urgency is 0 outside its hours, on other days, or once met; otherwise it's 0 while the spare time left (minutes left in its hours this period, less the quota left, and less the walking estimated for each shift or run left: every `goTo` step whose condition is met now, from where the person is, counting the steps a `repeat` step repeats once) is at least `lead`, rising to 100 as it runs out. Choosing it chooses a shift: `shift` minutes, shortened if less of the quota is left, or less of the day's hours once the person has walked to its first `do` step. A run is only started if its `do` steps fit in the day's hours with the walking up to the last of them. With no time left, they're idle instead. Talking can interrupt it, after which someone whose need is then closed or done gives up on it. Has exactly one of `time` and `runs`, and the quota for one person must fit in its hours for the period.

| Property | Type | Notes |
|---|---|---|
| `period` | string | Optional (`day`). `day` or `week`. |
| `lead` | integer | More than 0. It starts to become urgent once fewer spare minutes than this are left. |
| `overdueUrgency` | number | Optional. From 0 to 100. Weekly needs with `hours.days` only. Once its days have passed this week with the quota unmet, it can be met on any day of the week (other than special days it skips) with this urgency. |
| `sharedByFamily` | boolean | Optional (false). Met for the whole family by anyone in it. |
| `time` | [Quota Time](#quota-time) | Optional. Measures the quota in time. |
| `runs` | [Family Amount](#family-amount) | Optional. Measures the quota in runs: how many each period, rounded up. |

#### Quota Time

| Property | Type | Notes |
|---|---|---|
| `minutes` | [Family Duration](#family-duration) | Whole numbers. The minutes it takes each period. |
| `shift` | integer | More than 0. The most minutes spent at once. |
| `heldBack` | [Quota Held Back](#quota-held-back) | Optional. Only for a quota by the day. Part of each day's quota that people meeting a condition leave for others. |

#### Quota Held Back

Part of a quota by the day that people meeting a condition leave for others. For them, the time left to do counts these minutes as done, so they stop once the rest is.

| Property | Type | Notes |
|---|---|---|
| `minutes` | [Duration](#duration) | More than 0. The minutes they leave for others. |
| `when` | [Condition](#condition) | Checks `self`. Who leaves them. |

#### Family Amount

A number, or an object:

| Property | Type | Notes |
|---|---|---|
| `base` | number | Optional (0). At least 0. The amount for the whole family. |
| `perMember` | number | Optional. At least 0. Added for each family member. Only for needs shared by the family, in a quota or a step's `minutes`. |

The object needs at least one of them.

#### Family Duration

A length of time, in minutes, that can grow with the size of the family: as a [Family Amount](#family-amount), except that the number, `base`, and `perMember` can each also be text with hours and minutes, or days, hours, and minutes, as for a [Duration](#duration).

| Property | Type | Notes |
|---|---|---|
| `base` | number or text | Optional (0). As for a [Family Amount](#family-amount). |
| `perMember` | number or text | Optional. As for a [Family Amount](#family-amount). |

#### Urgency Factor

| Property | Type | Notes |
|---|---|---|
| `id` | string | |
| `when` | [Condition](#condition) | Checks `self`. Who it applies to. |
| `needs` | list of string | Need ids, each listed once. |
| `factor` | number | More than 0. Multiplies those needs' urgency. |

#### Travel Time Factor

Walking takes its travel time times every factor that applies, rounded up.

| Property | Type | Notes |
|---|---|---|
| `id` | string | |
| `when` | [Condition](#condition) | Checks `self`. Who it applies to. |
| `factor` | number | More than 0. Multiplies the walking time. |

## Events

Something that happens in the game when its trigger fires: steps carried out for the player, for a person, or for the world, such as a scripted moment of the story or a lesson of the tutorial. An event's steps are laid out and fail as a need's are (see [Step](#step)), with what events' steps can have:

* They can't be `repeat`, `countRun`, `seek`, or `wander` steps, and their `ask` steps can't have `job`. Only events and the step lists only they call can have `gate`, `narrate`, `hint`, `set`, `reveal`, `hide`, `direct`, and `skipTutorial` steps, and `ask` steps with `forced`.
* `do` steps need `minutes`, no step can have `meetsQuota`, no place can be `"jobSite"`, and the steps checks of their conditions can't have `doneForToday`, `shiftLeft`, or `hasJob`.
* No one carries out the steps of an event for the world, other than a `direct` step's steps, so they can't be `goTo`, `do`, `take`, `put`, `make`, `dress`, `undress`, `remember`, `wait`, `talk`, `ask`, `meet`, `lead`, or `release` steps, their conditions can only check `world`, and their `set` steps can't set `self`, `household`, or `location`.
* Only an event for the player can have `narrate` and `hint` steps, outside a `direct` step's steps.

A `direct` step's steps are checked the same way, as the steps of the role it directs.

Events' triggers are checked whenever something they depend on may have changed: as anyone's task ends, after anything the player does, when something happens (see [Event Happening](#event-happening)), and at the times their conditions can change on their own (when a calendar value or a time of day they check changes, and when a need would reach a level or limit they check). Events that fire at once go highest `priority` first, then in the order of the data, each carrying out the steps it can at once before the next is checked. Firing disarms an event, until it can fire again (see `repeat`), and an event doesn't fire while it's running for the same one it's for. A tutorial event doesn't fire once the tutorial is skipped.

An event's steps run on their own, holding no one up: steps that take no one's time (`gate`, `set`, `reveal`, `hide`, `hint`, `skipTutorial`, `choose` for an event for the world or with `first`, and `direct`) are carried out as it reaches them, and it waits at a `gate` step, or for a role's steps with a `direct` step with `waits`. Once it reaches any other step, it becomes the current steps of the one it's for (once they aren't carrying out another event's steps), until it reaches a `gate` step or a `direct` step with `waits`, or ends. What they were doing stops: the player's steps are put on hold, and anyone else's current step fails as `interrupted`. Steps an event has someone carry out (its own, and a `direct` step's) are forced: the player can't stop them, start other steps, or have them stopped by stopping time (which only pauses them), the game carries them out for the player (other than `narrate` and `choose` steps), no one carrying them out is asked to chat or talks (other than with someone else the same event has carrying out its steps, through a `talk` or `ask` step, and with the player while on a `wait` step of a `direct` step of an event for the player), and no one sets off for an appointment meanwhile. Someone forced to stay where they're not covered enough still covers up or looks embarrassed, but doesn't head home. A walk the player is forced to take stops at each place they reach, until they wait to go on. Steps that take over the player while they're walking from one place to the next start where they arrive. A `narrate` step stops time until the player goes on, after which its `minutes` pass. A `hint` without `close` lasts until the next `gate` step after it passes or times out, or the event ends. A `hint` with `close` holds the event until the player closes it or uses its first part, or the event ends; with no one playing, the event goes on at once. The player is shown one hint at a time, the first given whose first part of the interface is shown. A `direct` step's steps start with the one the event is for as the role's partner, and those without `waits` are given up (with their `finally` steps) when the event ends. An appointment an `ask` step in an event's steps makes belongs to the event too: a `direct` step with `waits` waits until its role's appointments are kept, and the event ending calls them off.

The parts of the interface events can point hints at, reveal, and wait for the player to use are named by these ids: `character`, `villagers`, `map`, `wardrobe`, `inventory`, `status`, and `mainMenu` (the toolbar); `clock`, `appointment` (the next appointment), `needs`, `need.` followed by the id of a need in the `personal` category, and `miniMap` (the left column); `stopTime`, `examine`, `wait`, `start`, `steps` (the player's steps), `doForMe`, `talk`, `follow`, `personSheet` (a person's name, which opens their character sheet), `paths`, `places`, and `way` (the exit marked as the way to the player's destination, used by taking it or walking all the way), and `keepGoing` (the button that keeps going when the player is asked whether to, after each pass of repeated steps such as each stretch of work; the center); `askDoing` (asking what they're doing), `askAbout` (asking whether they've seen someone: the person to ask about and the button; its use names the one asked about as the other, for a `role` to match), `chat`, and `endConversation` (in a conversation); `outfits` (the outfits in the wardrobe, used by changing clothes there), `outfit.everyday`, `outfit.work`, `outfit.night`, and `outfit.nothing` (the button in the wardrobe that changes into the player's first outfit of that kind, used by changing into an outfit of that kind there), `headThere` (the button beside a family in the villagers sheet that makes their home the destination), and `closeSheet` (closing a sheet); and `work`, `household`, `chore.` followed by the id of a need in the `household` category, `destination`, `goTo`, `appointments`, and `log` (the right column). Of these, `talk`, `follow`, and `personSheet` are one person's, and `headThere` is one family's, which a `role` names by one of its members.

Skipping the tutorial (a `skipTutorial` step, or starting a game with it turned off, or without any tutorial events in the data) carries out the `onSkip` steps of each tutorial event that hasn't finished, for the player (for an event for the player) and roles chosen then, marking it finished, ends tutorial events that are running, without their `finally` steps, and reveals every part of the interface.

#### Event

| Property | Type | Notes |
|---|---|---|
| `id` | string | |
| `kind` | string | Optional (`story`). `story` or `tutorial`. Skipping the introduction skips tutorial events. |
| `trigger` | [Event Trigger](#event-trigger) | When it fires. |
| `for` | string | Optional (`player`). `player`, `world`, or `trigger` (the person whose change triggered it). Who its steps are for: who carries them out (no one, for the world), and who conditions see as the character. |
| `repeat` | string | Optional (`once`). `once`, `perPerson` (once for each person; only for `trigger`), or `again` (again once `after` has passed since it last fired, and its trigger has stopped being met). How often it can fire. |
| `after` | [Duration](#duration) | Required for `repeat` `again`, and not allowed otherwise. At least 1. How long after it fires before it can fire again. |
| `priority` | integer | Optional (0). Events that fire at once go highest first, then in the order of the data. |
| `people` | map of string to [Event Role](#event-role) | Optional. The event's roles: the other people in it, by name, chosen when it fires. A name can't be blank, `other`, `quarter`, or `self`, and a group role's can't be the id of a [Cast Part](#cast-part). Each [Cast Part](#cast-part) is also one of its roles, by its id, unless one of these has that name: whoever fills it. An event whose steps name a part no one fills (as a `direct` step's `role`, or in a `set` step's `people` or `cast`) doesn't fire. |
| `steps` | list of [Step](#step) | At least one item. What happens, in order. |
| `onFail` | [Step Failure](#step-failure) | Optional (`stop`). What happens when one of its steps fails, for causes nothing closer to the step gives a result for. |
| `finally` | list of [Step](#step) | Optional. Steps carried out whenever its steps are left. |
| `onSkip` | list of [Step](#step) | Optional. Only for `tutorial`. At least one item, each a `set`, `reveal`, or `hide` step. What's carried out in its place when the introduction is skipped. |

#### Event Trigger

When an event fires: when `when` is met, when `on` happens, or with both, when `on` happens while `when` is met. Has at least one of them. For an event for the player, only what happens to the player (or to no one in particular) counts, and for an event for `trigger`, the one it happens to is the one it's for.

| Property | Type | Notes |
|---|---|---|
| `when` | [Condition](#condition) | Optional. Checks `self` (the player, or the person whose change triggered it), `location` (where they are), `world`, and `steps`, or for an event for the world, only `world`. Its steps checks can't have `carrying`, `answeredYes`, `answeredNo`, `doneForToday`, `shiftLeft`, or `hasJob`. |
| `on` | [Event Happening](#event-happening) | Optional. Something that happens. |

#### Event Happening

Something that happens. Has exactly one of `started`, `finished`, `failed`, `reached`, `usedUi`, `eventFinished`, and `asked`. A trigger or `gate` step only sees it if it happens while it's waiting, so what's already true is better checked with a condition.

| Property | Type | Notes |
|---|---|---|
| `started` | string | Optional. A need id. Steps of the need starting. |
| `finished` | string | Optional. A need id. Steps of the need being finished. |
| `failed` | string | Optional. A need id. Steps of the need being given up after a step fails. |
| `reached` | string | Optional. A kind of step (see [Step](#step)), other than those only events have. A step of the kind being reached. |
| `need` | string | Optional. Only with `reached`. A need id. The need whose steps the step must be among. |
| `usedUi` | string | Optional. The id of a part of the interface (see [Events](#events)). The player using it. |
| `role` | string | Optional. Only with `usedUi`, in an event's `gate` step. The name of one of the event's roles, other than a group role. The part of the interface must be that person's, such as the talk button beside their name. |
| `eventFinished` | string | Optional. An event id. The event's steps being finished. |
| `asked` | string | Optional. One of `chat` (whether they'll talk, to chat or for the one asking's `talk` step), `question` (the one asking's `ask` step), `appointment` (whether to start an appointment with the one asking), or `any`. Someone else putting it to the player, as it's put to them, whether the player answers or the game answers for them. |

#### Event Role

One of the other people in an event, chosen at random when it fires from the people in the village other than the one it's for and the people chosen for its other roles. An event whose roles can't all be filled doesn't fire. A group role (with `all`) is filled once the others are, with everyone who can be chosen for it other than the people in the event's other roles (including the parts in the cast its steps name); it can be empty, which doesn't stop the event firing.

| Property | Type | Notes |
|---|---|---|
| `who` | [Condition](#condition) | Optional. Checks `self` (the one the event is for), `other` (the one considered), `location` (where `self` is), and `world`, or for an event for the world, `other` and `world`. Who can be chosen. Without it, anyone can. |
| `all` | boolean | Optional (false). Whether it's a group role. Text can't name a group role, and a `set` step's `cast` can't give it a part. |

#### Step Set

The values a `set` step sets. Has at least one of its settings.

| Property | Type | Notes |
|---|---|---|
| `self` | [Property Changes](#property-changes) | Optional. Character properties of the one carrying out the steps (the one the event is for, or the role a `direct` step directs). |
| `household` | [Property Changes](#property-changes) | Optional. Character properties of everyone in their household but them. |
| `location` | [Property Changes](#property-changes) | Optional. Location properties of where they are. |
| `world` | [Property Changes](#property-changes) | Optional. World properties. |
| `people` | map of string to [Property Changes](#property-changes) | Optional. Character properties of the event's roles, by name, for a group role of everyone in it. Each a role of the event whose steps it's in. |
| `cast` | map of string to string | Optional. Each key is the id of a [Cast Part](#cast-part), with who fills it from now on, in place of whoever did: the name of one of the event's roles other than its group roles, or `self` for the one carrying out the steps (only when there is one). |

#### Property Changes

New values for properties of the subject (see [Character Property](#character-property)), each of the subject's kind (character, location, or world), and for a character, changes to their needs. Has at least one of its settings.

| Property | Type | Notes |
|---|---|---|
| `values` | map of string to string | Optional. Each key is a value list property, with the id of one of its values to set it to. |
| `flags` | map of string to boolean | Optional. Each key is a flag property, to set (true) or clear (false). |
| `numbers` | map of string to integer | Optional. Each key is an integer property, with the number to set it to. |
| `needs` | map of string to [Need Change](#need-change) | Optional. Characters only. Each key is a need id, with how to change it. A need the character doesn't have isn't changed. |

#### Need Change

How a need is changed. Has exactly one of its settings: `level` or `value` for a level need, and `done` for a quota need.

| Property | Type | Notes |
|---|---|---|
| `level` | string | Optional. Level needs only. The id of one of the need's levels (see [Level](#level)). Sets the need to that level's `minimum`. |
| `value` | number | Optional. Level needs only. From 0 to 100. Sets the need's level. |
| `done` | [Duration](#duration) | Optional. Quota needs only. Sets what's done of the quota this period: minutes, or runs for a quota measured in runs (its number of minutes). For a need the family shares, it's what the family has done, all of it counted as the character's. |

## Portraits

A portrait is drawn from its layers, bottom to top, and cut off at its edges. A **color** is `#RRGGBB`, `#AARRGGBB`, or the id of a Portrait Color. In a layer, it can also be one of the layer's own `colors`, or a color name of the clothing it draws (which must be a color of every article of clothing in its `clothing`). The layer's own colors take the place of clothing colors and Portrait Colors with the same id, and clothing colors take the place of Portrait Colors.

#### Portraits Settings

The `portraits` settings section.

| Property | Type | Notes |
|---|---|---|
| `width` | number | More than 0, in the units the paths use. |
| `height` | number | More than 0, in the units the paths use. |

#### Portrait Color

Worked out for each character in list order, using only colors before it.

| Property | Type | Notes |
|---|---|---|
| `id` | string | |
| `color` | string | Color, unless a variant applies. |
| `variants` | list of [Portrait Color Variant](#portrait-color-variant) | Optional. The first whose `when` is met replaces `color`. |
| `mix` | string | Optional, with `amount`. Color blended in. |
| `amount` | number | Optional, with `mix`. From 0 to 1. |

#### Portrait Color Variant

| Property | Type | Notes |
|---|---|---|
| `when` | [Condition](#condition) | Checks `self`. Who the variant is for. |
| `color` | string | Color. |

#### Portrait Scale

A stretch that doesn't change outline widths.

| Property | Type | Notes |
|---|---|---|
| `id` | string | |
| `originX` | number | Optional (0). The horizontal position that stays in place. |
| `originY` | number | Optional (0). The vertical position that stays in place. |
| `x` | number | Optional (1). More than 0. How much it stretches across. |
| `y` | number | Optional (1). More than 0. How much it stretches up and down. |
| `variants` | list of [Portrait Scale Variant](#portrait-scale-variant) | Optional. The first whose `when` is met replaces `x` and `y`. |

#### Portrait Scale Variant

| Property | Type | Notes |
|---|---|---|
| `when` | [Condition](#condition) | Checks `self`. Who the variant is for. |
| `x` | number | Optional (1). More than 0. How much it stretches across. |
| `y` | number | Optional (1). More than 0. How much it stretches up and down. |

#### Portrait Offset

A shift, applied after stretching.

| Property | Type | Notes |
|---|---|---|
| `id` | string | |
| `x` | number | Optional (0). How far right. |
| `y` | number | Optional (0). How far down. |
| `variants` | list of [Portrait Offset Variant](#portrait-offset-variant) | Optional. The first whose `when` is met replaces `x` and `y`. |

#### Portrait Offset Variant

| Property | Type | Notes |
|---|---|---|
| `when` | [Condition](#condition) | Checks `self`. Who the variant is for. |
| `x` | number | Optional (0). How far right. |
| `y` | number | Optional (0). How far down. |

#### Portrait Layer

| Property | Type | Notes |
|---|---|---|
| `id` | string | |
| `when` | [Condition](#condition) | Optional. Checks `self`, and the `world`'s `sky` alone: the sky the character is under, which is the sky of the game's time, or on the new game screen the sky at noon. Who the layer is drawn for, and under which skies. |
| `at` | [Portrait Place](#portrait-place) | Optional. Without it, drawn anywhere. |
| `backdrop` | boolean | Optional (false). Whether the layer is behind the character, so `onCharacter` layers are never drawn over it. |
| `scale` | string | Optional. A Portrait Scale id, for shapes without their own. |
| `offset` | string | Optional. A Portrait Offset id, for all shapes. |
| `clothing` | list of string | Optional. Unique clothing item ids. The layer is only drawn while one of them is worn, and uses the color names of the first one in the list that is. |
| `hiddenBy` | [Portrait Hidden By](#portrait-hidden-by) | Optional. Without it, clothing never hides the layer. |
| `cut` | [Portrait Cut](#portrait-cut) | Optional. Without it, the layer cuts nothing away from the layers under it. |
| `onCharacter` | boolean | Optional (false). Whether the layer is only drawn over the character: over the filled shapes (other than included shape sets) of the layers under it that have no `at` and aren't a `backdrop`, as they're drawn. |
| `colors` | list of [Portrait Color](#portrait-color) | Optional. Unique ids. The layer's own colors, worked out after the Portrait Colors and its clothing's colors, each using only the layer colors before it. |
| `shapes` | list of [Portrait Shape](#portrait-shape) | Drawn bottom to top. |
| `ai` | boolean | Whether AI drew the layer. Not used by the game. |

#### Portrait Cut

What a layer cuts away while it's drawn: the parts inside `path` of the layers under it whose `hiddenBy` names any of the `regions`.

| Property | Type | Notes |
|---|---|---|
| `path` | string | WPF path markup, placed with the layer's scale and offset. The area cut away. |
| `regions` | list of string | Can't be empty. Clothing slot ids, when there are clothing slots. The layers cut are those that clothing over these regions can hide. |

#### Portrait Hidden By

When worn clothing hides a layer: when it covers every one of the `regions` at least as much as `coverage`. How much a region is covered is the most `coverage` any worn piece gives it.

| Property | Type | Notes |
|---|---|---|
| `regions` | list of string | Unique clothing slot ids, when there are clothing slots. The regions of the body that must be covered. |
| `coverage` | integer | From 1 to 10. How much each region must be covered. |

#### Portrait Place

Has `home` set to true, `quarterKinds`, `workplaces`, or several. A character is in a workplace in a business's place, or at home while `atWork`; in a home in any other house; and otherwise in their quarter's kind. On the new game screen the player is at home and not at work.

| Property | Type | Notes |
|---|---|---|
| `home` | boolean | Optional (false). Drawn in a home. |
| `quarterKinds` | list of string | Optional. Unique quarter kind ids. Drawn in a quarter of one of the kinds. |
| `workplaces` | list of string | Optional. Unique professions. Drawn in a place of the profession, or at home for someone working from home in it. |

#### Portrait Shape

Has a `path` and `fill`, `stroke`, or both; or has `include`, with nothing else but `when` and `clip`.

| Property | Type | Notes |
|---|---|---|
| `path` | string | Optional. WPF path markup (SVG path data, optionally starting with `F0` for even-odd fill, the default, or `F1` for nonzero). |
| `when` | [Condition](#condition) | Optional. Checks `self`. Who the shape is drawn for. |
| `fill` | string | Optional. Color. |
| `gradient` | string | Optional, with `fill`. `vertical`, `horizontal`, or `radial`, from `fill` to `fillTo` across the shape's bounds. |
| `fillTo` | string | Optional, with `gradient`. Color. Without it, `fill` fades to transparent. |
| `stroke` | string | Optional. Color, with rounded ends and corners. |
| `strokeWidth` | number | Optional (1). More than 0. How wide the outline is. |
| `opacity` | number | Optional (1). From 0 to 1. How opaque it is. |
| `scale` | string | Optional. A Portrait Scale id, used in place of the layer's. |
| `include` | string | Optional. A Portrait Shape Set id, whose shapes are drawn in its place, in the layer's colors. |
| `clip` | boolean | Optional (false), with `include`. Whether the included shapes are only drawn over the layer's other drawn shapes that have a `fill`. |

#### Portrait Shape Set

Shapes that are only drawn where layers include them.

| Property | Type | Notes |
|---|---|---|
| `id` | string | |
| `scale` | string | Optional. A Portrait Scale id, for shapes without their own. Without it, the including layer's. |
| `shapes` | list of [Portrait Shape](#portrait-shape) | Drawn bottom to top. None can have `include`. |
| `ai` | boolean | Whether AI drew the shape set. Not used by the game. |

## Icons

#### Game Icon

An item of the `icons` list: a line drawing that stands for something in the data, such as a need, wherever that's shown to the player. It's drawn on a 24 by 24 grid, with round line ends, in the theme's colors.

| Property | Type | Notes |
|---|---|---|
| `id` | string | |
| `path` | string | The lines, as path data (the same as SVG path data). Must be valid. |
| `ai` | boolean | Whether AI drew the icon. Not used by the game. |

## Theme

How the game looks. A **color** is `#RRGGBB` or `#AARRGGBB`. A **font** is a font family name, or several separated by commas, of which the first that's available is used. Each family is looked for among the font files in the data folder's `Fonts` folder, then among the fonts installed on the computer. Mods can change the fonts, but can't add font files.

#### Theme Settings

The `theme` settings section.

| Property | Type | Notes |
|---|---|---|
| `colors` | [Theme Colors](#theme-colors) | |
| `fonts` | [Theme Fonts](#theme-fonts) | |
| `fontSize` | number | From 6 to 72. The size of ordinary text, in pixels. The other sizes are worked out from it. |
| `fontScales` | [Theme Font Scales](#theme-font-scales) | |

#### Theme Colors

Every color is required.

| Property | Type | Notes |
|---|---|---|
| `surface` | color | The background of the window and the center area. |
| `panel` | color | The background of the side columns, and of panels set apart from the surface. |
| `chrome` | color | The background of the title bar and toolbar. |
| `inset` | color | The background of recessed areas, such as the portrait frame. |
| `track` | color | The empty part of a bar or meter. |
| `meter` | color | The filled part of a bar or meter. |
| `sun` | color | The sun on the day dial, which shows the time of day. |
| `moon` | color | The moon on the day dial at night. |
| `text` | color | Ordinary text, and icons drawn in the same color. |
| `textMuted` | color | Secondary text, such as labels, hints, and notes. |
| `textDisabled` | color | The text of disabled controls. |
| `textOnDark` | color | Text on a dark background, such as a tooltip. |
| `textOnAccent` | color | Text on the `accent` color. |
| `rule` | color | Rules, borders, and dividers. |
| `ruleStrong` | color | Stronger rules and borders, such as those of controls under the mouse. |
| `accent` | color | Drop caps, small-caps labels, and things to notice. |
| `threat` | color | Danger and errors. |
| `control` | color | The background of controls, such as buttons. |
| `controlHover` | color | The background of a control under the mouse, or a text box being typed in. |
| `controlPressed` | color | The background of a control being pressed, or a toggle that's on. |
| `controlDisabled` | color | The background of a disabled control. |
| `mapVillage` | color | Village quarters on the map. |
| `mapOutskirts` | color | Outskirts quarters on the map. |
| `mapLandmark` | color | Landmark quarters on the map. |
| `mapBorder` | color | The borders of quarters on the map. |
| `mapCurrent` | color | The player's quarter on the map. |
| `mapPath` | color | The paths between quarters on the map. |
| `mapRiver` | color | The river on the map. |
| `mapArea` | color | Areas on the map. |

#### Theme Fonts

| Property | Type | Notes |
|---|---|---|
| `narrative` | font | Not empty. The game's story: descriptions, conversations, and the log. |
| `interface` | font | Not empty. Everything else. |

#### Theme Font Scales

The size of other text, as a multiple of `fontSize`. Each is more than 0 and at most 10.

| Property | Type | Notes |
|---|---|---|
| `small` | number | Small text, such as notes. |
| `large` | number | Larger text, such as headings within a screen. |
| `title` | number | Titles, such as the name of a place or a screen. |
| `caption` | number | Small-caps labels. |

# Adding to the Data

Most mistakes stop the data from loading. These steps are **not checked**, and only show up as something missing in the game. Afterward, generate villages with the village report (see `Docs/CommandLine.md`) and check its `log` records.

Portraits.json is generated, so portrait art is added to SubCorona's `Art/Portraits/Portraits.sh`, as described in SubCorona's `Docs/Portraits.md`.

Saved games refer to properties, values, location and map feature templates, and needs by id, so renaming or removing one stops older saves from loading.

* **Profession:** give it the `text` entries the templates use, and `player: false` if the player shouldn't have it. Make sure there are enough business places for `maxBusinesses`, or businesses end up in full quarters with a warning, or give it none if it works from home. Add it to the value groups that fit, and to the conditions that list professions it should be in, such as those of the outfits it should be given. Give it a `work` outfit if it has work clothes, and give the steps of its work `modestyComfort` if they call for more or less covering. Add portrait art: a workplace background, and anything that depends on the work as well as the clothes (drawn with `wears` and a profession condition).
* **Character property:** use it in a template `description` uses, with the `text` entries those templates need. Give it the `regions` it shows on (and `form` if it's about the body's form) if clothing should hide it, and add it to `families.inheritedProperties` if family members share it. Add portrait art if it changes how a character looks, with `hiddenBy` if clothing should cover it.
* **Character value:** add it to any `player` or `npc` `values` lists and value groups it belongs in, and check the conditions that list other values of the property: a `notValues` list lets it through, and a `values` list leaves it out. Outfits and modesty rules need checking too, so a character with the value is still given every kind of outfit and follows the right rule. Give it a `prominence` if its property has `regions` and it should be easier to hide. Add portrait art if the property shows in portraits. Its place in the list matters for a property with a `shape`, and for an inherited property with a `blend`.
* **Template:** use it from `description` or a template it uses, or it's never shown.
* **Quarter kind:** add quarters of the kind, add it to the `quarterKinds` of the business places that can be in it, and add a portrait background.
* **Quarter or house:** make sure there are enough for each kind and wealth level, or templates are reused with a warning.
* **Map feature:** set `borders` on the quarter kinds or quarters that belong beside it; otherwise an area is placed next to an outskirts quarter.
* **Day:** add it to the `hours.days` of the needs met on it, and check the special days still fall where they should.
* **Need:** add it to the `pausedBy` of level needs that shouldn't grow while it's met, and to the urgency factors that apply to it.
* **Clothing item:** add it to the outfits it belongs in (or to their options), or nobody is given it. Give it `coverage` for every region it covers (which decides its modesty, what it hides from descriptions, and which portrait layers and character properties it hides), a `bulk` if it's light or bulky, and `accessory` if it's shared between outfits and isn't washed. Add portrait art drawn with `wears`, leaving out shapes that show the body's form, such as a paunch, for clothing whose bulk hides form.
* **Outfit:** make sure every character can be given an outfit of each kind they should have: one with no outfit of a kind they can have goes without. Outfits are only given to those they cover enough, so make sure the shyest characters (with the least boldness) still have an outfit of each kind that covers them enough, or they're given one that doesn't, with a warning. Less modest outfits are only given to bolder characters.
* **Clothing slot:** add it to the modesty rules if it should be checked, to the `slots` of the clothing anchored in it, to the `coverage` of the clothing that covers it, and to the `regions` of the character properties and portrait layers that show on it. Its place in the list decides the order worn clothing is described in.
* **Clothing layer:** its place in the list decides which clothing covers which, from the innermost out.
* **Modesty rule:** check every character follows a rule: the first one whose `when` they meet applies, and one who meets none can wear anything.
