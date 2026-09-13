## 1.1.5 | 29 August 2026

* Fixed rebirth failing to return your follower after a recent Cult of the Lamb update.
* Added clearer startup and diagnostic logging to make troubleshooting easier.

## 1.1.4 | 2 February 2026

* Improved Configuration Manager UI formatting with visual section separators and sub-setting indentation.

## 1.1.3 | 1 February 2026

* Changed death notification during rebirth to show "succumbed to unknown forces..." (localized for all supported languages).

## 1.1.2 | 1 February 2026

* Added "Preserve Unique Followers" option (enabled by default) to control whether unique followers (Webber, Sozo, Ratau, etc.) keep their skin and traits when reborn.

## 1.1.1 | 24 January 2026

* Woolhaven update.
* Added configurable settings for all rebirth mechanics (XP penalty chance/amount, token cost).
* Added configurable settings for token drops (enemy drop rate, drop quantity).
* Added configurable settings for dungeon chests (spawn chance, token amounts).
* Added configurable settings for refinery (bone cost, duration).
* Added configurable settings for missions (reward range, appearance chance).
* All settings accessible via in-game mod settings menu and BepInEx config file.
* Fixed body piles rolling for token drops twice.
* Fixed rebirth notifications showing internal object name instead of follower name.
* Fixed interaction menu potentially not closing after confirming rebirth.
* Fixed XP penalty calculation during rebirth.
* Updated Configuration Manager dependency to 18.4.1.

## 1.0.8 | 24 August 2024

* Removal of Costura Fody as it's no longer required, and causes delays with updates on Thunderstore.

## 1.0.7 | 23 August 2024

* Maintenance update for 1.4.4.592
* Reverted/removed UnityDebuggerAssistant requirement

## 1.0.6 | 23 August 2024

* Maintenance update for 1.4.4.590
* API version dependency update to 0.2.5
* Implemented hard dependency UnityDebuggerAssistant

## 1.0.5 | 17 August 2024

* Maintenance update for Unholy Alliance

## 1.0.4 | 25 January 2024

* Maintenance update for Sins of The Flesh

## 1.0.3 | 20 January 2024

* Maintenance update for Sins of The Flesh

## 1.0.3 | 9 May 2023

* ???

## 1.0.2 | 3 December 2022

* Added support for changing config options from within the Cult of the Lamb Mod settings menu.

## 1.0.1 | 25 November 2022

* Compatibility update for COTL API 0.1.10
* Added ability to rebirth elderly followers. Default is off. Can be changed in the config file.

## 1.0.0 | 17 October 2022

* Moved the token from the common to rare pool of the offering shrine.
* Added token as a refinery item to the refinery. 15 bones for 1 token.
* Added a token mission to the Missionary structure.
* Re-activated the custom quest. Will be expanded a little (different zones) provided there is no further issues.
* Fixed followers being reset to level 1 on Rebirth. They now keep their level and XP provided they're lucky enough to not trigger the 10% chance of losing half their XP and 1 level.

## 0.1.3 | 25 September 2022

* Disabled the quest until I get a chance to look at what broke (if the follower comes to you with it, it softlocks. Pressing ESC/B (on controller) appears to resolve it.)

## 0.1.201 | 25 September 2022

* Dependency update. Enforcing a version means I get less "it's not working messages".

## 0.1.1 | 25 September 2022

* The token now spawns as an actual item.
* The token can appear in the offering shrines.
* Each time you start the game it will add a quest to go collect a random amount (between 15 and 25) of them from one of the dungeons you have completed.

## 0.1.0 | 10 September 2022

* Initial release
