# GalaxyCapacity

Lets Dyson Sphere Program hold galaxies of up to 2048 stars.

The game sizes its tables for 255 stars. This mod sizes them from the galaxy that is made or loaded, never below the game's own
size, so a galaxy of up to 255 stars costs and looks what it does without the mod.

[Titan Worlds](https://github.com/TomSunSoya/TitanWorlds) makes the bigger galaxies; this mod only raises its star limit (255
without this mod) when both are loaded. Titan Worlds and MultiSun work without it, at 255 stars. The mod depends on neither.

## Install
With a mod manager, or put the folder `GalaxyCapacity` into `BepInEx/plugins`. The bigger galaxies need Titan Worlds 1.2.0 or newer.

## What it changes
| Game table | Was | Now |
|---|---|---|
| `GalaxyData` astro tables | 25700 | the galaxy's stars, when more than 256 |
| Sector model pose arrays and buffers | 25600 | the galaxy's stars, when more than 255 |
| Reference speed tip table | 25700 | the galaxy's stars, when more than 256 |
| Statistics star view filter | 1024 stars | the galaxy's stars |
| Runtime import loops | 25600 planets | the galaxy's planets, when more |
| Initial hives of a new game | stars below index 100 | every star |
| Star placement walk | 256 rounds | enough rounds for the count, past 255 stars |

Galaxies of up to 255 stars keep their stars, positions and planets: the walk stops at its count as before, and the tables
stay the game's size. From 256 stars up, the walk can place more stars than the game's (the game ends short at about 300).

## Known limits
- Speed: with 999 systems the game ran at 16 to 32 of its 60 ticks per second in tests on a Mac.
- 2048 stars, hosts and suns together (the game's own astro id bound).
- Nebula keeps a table of its own, sized 25700: it needs its own fix (pending upstream).
- Stars past index 127 share a physics chunk with a star 128 lower; the game's raycast copes with that.

## Build
- Clone and build [Titan Worlds](https://github.com/TomSunSoya/TitanWorlds) (1.2.0 or newer) into `../TitanWorlds`,
  or set `TitanWorldsDist=<folder of its build>`.
- `scripts/build.sh` builds `dist/GalaxyCapacity` and runs the tests on the installed game's code (`GameDir`; from the modding
  folder's `scripts/env.sh` when this sits in its `mods/`). A test fails once a game update changes a limit this relies on.
- `scripts/lint.sh` runs the checks, `scripts/package.sh` packs the mod for Thunderstore.

Licence: GPL-3.0.
