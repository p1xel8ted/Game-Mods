## 0.1.4 | 13 September 2026

- Added clearer startup and diagnostic logging to make troubleshooting easier.

## 0.1.3 | 1 March 2026

**Fixes:**
- Fixed shop failing to open after changing settings or updating the mod

## 0.1.2 | 24 February 2026

**Fixes:**
- Fixed crash when moving or editing Apple Arcade decorations (e.g., overgrown well)
- Fixed Apple clothing not being craftable at the Tailor

## 0.1.1 | 8 February 2026

**New Features:**
- Added configurable God Tear cost per item (default 1, range 1-10)
  - Increasing cost requires confirmation and is locked per save (cannot be decreased)
  - Cost can only be changed while a save is loaded
  - Automatically cleared when a save is deleted or overwritten
- Added exclusive content to the shop
  - 5 Apple Arcade follower skins, 2 clothing items, 1 fleece, 5 decorations
- Added optional content behind config settings (disabled by default)
  - 5 Woolhaven DLC necklaces (Death's Door, Winter, Frozen, Targeted, Weird)
  - 31 boss follower skins
- Apple decorations can be placed from the build menu with proper placement preview
- Items display with clear labels indicating their source (e.g., "Follower Skin (Apple)", "Follower Skin (Boss)")
- Added 2 quest-locked follower skins (Nightwolf, Snail) — disabled by default, enable in config
- Purchase warnings now show context-specific messages for boss skins, quest skins, and overbuy situations
- Shop labels, interaction prompts, warnings, and configuration UI localized in 15 languages

**Fixes:**
- Fixed Crystal Doctrine Stones showing -1 quantity for players with the Woolhaven DLC

## 0.1.0 | 4 February 2026

- Initial release of Mystic Assistant Redux
- Adopted and updated from Ciarenni's original Mystic Assistant mod (v2.1.0)
- Updated for compatibility with latest game version

**Fixes:**
- Fixed issue where certain items could never be selected from randomized categories
