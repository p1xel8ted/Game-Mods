![QoL Logo](https://i.ibb.co/5W3HT7j/nexus-main-logo.png)

## Features

### Menu & UI
- Remove menu clutter (Discord, bug report, Twitch buttons)
- Remove pause menu buttons (Help, Twitch, Photo Mode)
- Hide main menu ads
- Toggle main menu dark mode glitch effect
- Hide New Game button when saves exist
- Hide all notifications (with option to allow critical ones like deaths)
- Suppress notification flood on save load

### Saves
- Auto-load into a specific save slot on game start
- Save on quit to desktop/menu
- Quick save keybind

### Gameplay
- Easy fishing (auto-reel, no button mashing)
- Prevent game over when at zero followers

### Rituals
- Fast rituals and sermons (adjustable speed multiplier, 1.5x to 10x)
- Reverse Ritual of Enrichment nerf (coins scale with follower level)
- Customise ritual cooldowns
- Customise ritual costs (increase or decrease material requirements)
- Set the faith change from Gluttony of Cannibals for cults with the Cannibal trait (remove the penalty or gain faith instead)

### Combat & Movement
- Modify run, dodge, and lunge speeds
- Exclude dungeons or combat from run speed boost
- Modify base damage multiplier
- Reverse Golden Fleece damage cap (patch 1.0.13)
- Customise Golden Fleece damage multiplier

### Game Speed
- Manipulate game speed with keybinds (up to 5x)
- Use large speed steps (1x, 2x, 3x) instead of fine 0.25x increments
- Slow down time (make days longer)
- Speed up Knucklebones animations (1x to 10x multiplier)

### Tarot Cards
- Customisable rare card draw chance multiplier (1x to 5x)
- Rare cards only mode

### Loot
- Magnetize all loot to player
- Customise magnet range multiplier

### Followers
- Cleanse illness/exhaustion on level up
- Uncap follower level benefits beyond level 10
- Collect tithe from elderly followers
- Intimidate elderly followers
- Elder work mode (disabled, all work, or light work only - worship, cooking, brewing, research)
- Replace follower necklaces (old one drops to ground)
- Customise life expectancy range
- Prioritize followers with active requests in selection lists
- Auto-select best mating pair in Mating Tent

### Animals
- Immortal farm animals (prevent old age death)
- Customise minimum age before animals can die of old age (vanilla: 15 days)
- Customise guaranteed death age — the age at which old age death becomes certain (vanilla: 100 days). Daily death chance scales linearly from the minimum age to this value
- Mass pet farm animals
- Mass clean stinky animals
- Mass feed hungry animals
- Mass milk animals
- Mass shear animals

### Farm
- Rot fertilizer decay - ground warming expires after configurable days instead of lasting forever

### Mass Actions
- Configurable mass action costs (gold, time advancement, faith reduction for Bless/Inspire) with per-action or per-object mode and optional cost preview when hovering
- Mass inspire, bless, bribe, extort, intimidate
- Mass fertilize, water, plant seeds
- Mass level up (with optional instant soul collection)
- Mass bully, reassure, reeducate
- Mass romance, pet follower (dogs, Poppy, and pettable followers by default, or all followers)
- Mass sin extract
- Mass open scarecrow traps
- Mass fill/collect wolf traps
- Configurable notification threshold - consolidate per-follower notifications into a single summary

### Mass Fill
- Fill to capacity in one action: Troughs, Carpentry Stations, Medic Stations, Seed Silos, Fertiliser Silos
- Mass fill Troughs, Carpentry Stations, Medic Stations, Seed Silos, Fertiliser Silos

### Mass Collect
- Mass collect from beds, outhouses, offering shrines
- Mass collect from passive shrines, compost bins, harvest totems
- Mass clean poop piles and vomit puddles
- Collect all god tears at once

### Structures
- Exclude grass from "Deposit All Seeds" on seed silos
- Use Rotburn as shrine brazier fuel (configurable fuel weight)
- Fueled shrine brazier provides warmth during winter
- Furnace heater scaling - each proximity heater increases furnace fuel drain during winter
- Customise Harvest Totem radius
- Customise Propaganda Speaker radius (mute audio, turn off at night)
- Customise Farm Station radius
- Customise Farm Plot Sign radius
- Customise Lightning Rod radius (level 1 and 2)
- Heal exhausted followers in Healing Bay
- Hide healthy followers from Healing Bay
- Show only dissenters in Prison

### Resource Production
- Lumber/stone mines: extend lifespan (50%, 100%, or unlimited)
- Lumber stations produce spider webs
- Mining stations produce crystal shards
- Kitchens produce bones from meat meals
- Offering shrines can generate spider webs and crystals

### Capacities
- Customise soul capacity multiplier
- Customise silo capacity multiplier
- Use multiples of 32 for silo capacity

### Auto-Collect
- Auto-loot from lumber/mine/farm/refinery chests when nearby
- Customise trigger amount and range
- Fast collection speed from shrines, beds, and chests
- Instant shrine devotion collection (single tap instead of holding)
- Disable camera shake from devotion orbs and souls

### Crafting Stations
- Halve refinery material requirements
- Refine Poop + Rotgrit into Rot Fertilizer (refinery recipe)
- Mass fill refinery, cooking fire, kitchen, and pub queues with one click

### Weather
- Weather change triggers (on location change, phase change, or both)
- Unlock all weather types (including snow) regardless of season
- Customise weather overlay colors
- Weather and phase change notifications

### Notifications
- Scarecrow trap catches
- Bed collapse warnings
- Low fuel warnings

### Unlocks
- Unlock Twitch drops and pre-order DLC
- Customise Sin Unlock boss amount

### Post Processing
- Remove vignette UI overlay
- Fix game graphics settings not applying in DLC zones

### Sound
- Toggle resource chest deposit sounds (when followers deposit)
- Toggle resource chest collect sounds (when collecting from chests)

### Fixes
- Auto-repair missing lore tablets (for saves affected by a previous bug)

## Installation

* Install [BepInExPack CultOfTheLamb](https://thunderstore.io/c/cult-of-the-lamb/p/BepInEx/BepInExPack_CultOfTheLamb/)
* Install [BepInEx Configuration Manager](https://thunderstore.io/c/cult-of-the-lamb/p/p1xel8ted/BepInEx_Configuration_Manager/) (for in-game configuration)
* Place the plugin DLLs into your "...\Cult of the Lamb\BepInEx\plugins" folder.

## Configuration

* Press F1 in game to open the configuration manager.
* The configuration file can be found in the "...\Cult of the Lamb\BepInEx\config" folder.

## Recommendation

While not required, I recommend installing [Unity Debugger Assistant](https://thunderstore.io/c/cult-of-the-lamb/p/LethalCompanyModding/UnityDebuggerAssistant/) for better log files when reporting bugs.

## Related Mods

Some features have been moved to dedicated mods:
- **[Skip of the Lamb](https://thunderstore.io/c/cult-of-the-lamb/p/p1xel8ted/Skip_of_the_Lamb/)** - Skip intros, splash screens, and videos
- **[Skip of the Lamb Lite](https://thunderstore.io/c/cult-of-the-lamb/p/p1xel8ted/Skip_of_the_Lamb_Lite/)** - Just skips splash screens, no config needed
- **[Trait Control](https://thunderstore.io/c/cult-of-the-lamb/p/p1xel8ted/Trait_Control/)** - Replace negative traits, control trait probabilities

## My Other Mods

- [Cult of QoL](https://thunderstore.io/c/cult-of-the-lamb/p/p1xel8ted/Cult_of_QoL_Collection/) - Massive quality-of-life overhaul with 100+ features
- [Mystic Assistant Redux](https://thunderstore.io/c/cult-of-the-lamb/p/p1xel8ted/Mystic_Assistant_Redux/) - Buy specific Mystic Shop rewards instead of spinning the wheel
- [Rebirth](https://thunderstore.io/c/cult-of-the-lamb/p/p1xel8ted/Rebirth/) - Followers can be reborn with new names and appearances
- [Namify](https://thunderstore.io/c/cult-of-the-lamb/p/p1xel8ted/Namify/) - Random name generation from 1000+ names plus custom names
- [Skip of the Lamb](https://thunderstore.io/c/cult-of-the-lamb/p/p1xel8ted/Skip_of_the_Lamb/) - Skip intros, splash screens, and videos
- [Skip of the Lamb Lite](https://thunderstore.io/c/cult-of-the-lamb/p/p1xel8ted/Skip_of_the_Lamb_Lite/) - Just skips splash screens, no config needed
- [Trait Control](https://thunderstore.io/c/cult-of-the-lamb/p/p1xel8ted/Trait_Control/) - Replace negative traits, control trait probabilities
- [Quick Menus](https://thunderstore.io/c/cult-of-the-lamb/p/p1xel8ted/Quick_Menus/) - Hotkey-based quick access to game menus from anywhere
- [Glyph Override](https://thunderstore.io/c/cult-of-the-lamb/p/p1xel8ted/Glyph_Override/) - Force specific controller button prompts

## Donate

If you enjoy the mod, please consider donating [here](https://ko-fi.com/p1xel8ted) or hit that thumbs up button!

[![KoFiLogo](https://ko-fi.com/img/githubbutton_sm.svg)](https://ko-fi.com/p1xel8ted)

## Issues

Please report bugs on the [Nexus Mods](https://www.nexusmods.com/cultofthelamb/mods/1?tab=bugs) page.
