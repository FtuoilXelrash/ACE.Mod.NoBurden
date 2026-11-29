# NoBurden

![License](https://img.shields.io/badge/license-MIT-blue)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)
![Version](https://img.shields.io/badge/version-1.1.0-2E7D32)
![ACE Version](https://img.shields.io/badge/ACE-compatible-green)

A server mod for Asheron's Call Emulator (ACE) that disables encumbrance/burden mechanics for players below a configurable character level.

## Table of Contents

- [Changes in 1.1.0](#changes-in-110)
- [Overview](#overview)
- [Features](#features)
- [Configuration](#configuration)
- [Installation](#installation)
- [Usage](#usage)
- [Commands](#commands)
- [Building](#building)
- [Project Structure](#project-structure)
- [Technical Details](#technical-details)
- [License](#license)

## Changes in 1.1.0

- Updated for current ACE: .NET 10 and Harmony 2.4.3
- `ACE.Shared` is no longer needed; the mod uses ACE's built-in mod interface
- `/noburden reload` reports a file that cannot be read instead of reporting success
- A new level is applied only after it has been saved
- Settings changes need `/noburden reload`; the file is no longer watched
- ACRealms support removed
- Existing `Settings.json` files continue to work

## Overview

NoBurden is a Harmony-based mod that allows new or low-level players to carry items without encumbrance penalties. This is useful for servers that want to reduce the burden (pun intended) on new players during early progression.

**Use case:** A new player at level 5 can carry as many items as they want without being burdened. Once they reach level 10 (the default threshold), burden mechanics apply normally.

## Features

- ✅ **Dynamic burden prevention** - Players below the threshold carry unlimited items
- ✅ **Zero encumbrance value** - Burden indicator never shows for protected players
- ✅ **Level-up warning** - Red warning message when player crosses the threshold
- ✅ **Admin commands** - In-game and console commands to manage settings (status, reload, limit, default)
- ✅ **Helper extension** - Other code can check burden status via `.IsBurdenIgnored()`

## Configuration

### Settings.json

The mod configuration is stored in `Settings.json`:

```json
{
  "BurdenThresholdLevel": 10
}
```

| Setting | Type | Default | Description |
|---------|------|---------|-------------|
| `BurdenThresholdLevel` | Long | 10 | Character level at which burden starts applying. Players below this level ignore encumbrance penalties. Set to 0 to disable the mod (burden applies to all players). |

### Changing Settings at Runtime

Edit `Settings.json`, then reload it. Changes are not applied until you do.

**In-game (admin only):**
```
/noburden reload
```

**Console:**
```
noburden reload
```

Both commands will reload the settings and report what changed:
```
NoBurden settings reloaded. Burden threshold: 5 (was 10)
```

## Installation

### Prerequisites

- A current ACE Server built on .NET 10. Servers on .NET 8 need NoBurden 1.0.0
- Mod support enabled in your ACE configuration
- Write access to the MODS directory

### Deploy the Mod

1. Build the project (see [Building](#building) section)
2. Copy the compiled files to your server's mods directory:
   ```
   D:\YourServer\Mods\NoBurden\
   ```
3. Files needed:
   - `NoBurden.dll` - The compiled mod
   - `Meta.json` - Mod metadata
   - `Settings.json` - Configuration (created automatically if missing)

### Verify Installation

On server startup, you should see logs like:
```
NoBurden started. Burden is disabled for characters below level 10.
```

In-game, admins can verify the mod is working:
```
/noburden status
NoBurden - Current burden threshold: 10
```

## Usage

### For Players

Players below the configured level can carry unlimited items without encumbrance effects:
- No burden debuff
- Carry weight has no impact
- Items take up inventory slots normally

When leveling up and crossing the threshold, players see a red warning:
```
WARNING: Your level has reached 10 you now suffer from the effects of burden!
(This effect may not be applied until the next time you log in.)
```

### For Admins

#### Check Current Setting
```
/noburden status
```
Shows the current burden threshold level.

#### Change Threshold
1. Edit `Settings.json` in the mod directory
2. Change `BurdenThresholdLevel` to desired level
3. Save the file
4. Run `/noburden reload` or `noburden reload` (console) to apply immediately

**Example:** To disable burden for all players under level 20:
```json
{
  "BurdenThresholdLevel": 20
}
```

#### Disable the Mod Entirely
```json
{
  "BurdenThresholdLevel": 0
}
```

This sets the threshold to 0, making burden apply to all players (default ACE behavior).

## Commands

### `/noburden` (Admin Command)

Main command for NoBurden mod management. Works both in-game (with `/` prefix) and in console (without `/` prefix).

**Access Level:** Admin only

#### Subcommands

##### `status` - Show Current Threshold
**Usage:** `/noburden status` or `noburden status`
**Output:**
```
NoBurden - Current burden threshold: 10
```

##### `reload` - Reload from Settings.json
**Usage:** `/noburden reload` or `noburden reload`
**Description:** Reloads Settings.json from disk. If the file cannot be read, the current level is kept and the error is shown

**Output Examples:**
```
NoBurden settings reloaded. Burden threshold: 10
```

```
NoBurden settings reloaded. Burden threshold: 15 (was 10)
```

##### `limit <level>` - Set Threshold
**Usage:** `/noburden limit <level>` or `noburden limit <level>`
**Description:** Changes the burden threshold and saves to Settings.json immediately

**Examples:**
```
/noburden limit 15
NoBurden burden threshold updated: 15 (was 10)
```

```
/noburden limit 20
NoBurden burden threshold updated: 20 (was 15)
```

**Error Handling:**
```
NoBurden burden threshold updated: 0
```
(Level 0 disables the mod - burden applies to all players)

##### `default` - Reset to Default
**Usage:** `/noburden default` or `noburden default`
**Description:** Resets the threshold to the default value (10)

**Output:**
```
NoBurden threshold reset to default: 10 (was 20)
```

### Default Behavior
If no subcommand is provided, help and status are shown:
```
/noburden
=== NoBurden Commands ===
/noburden status - Show current threshold
/noburden reload - Reload from Settings.json
/noburden limit <level> - Set threshold level
/noburden default - Reset to default (10)
NoBurden - Current burden threshold: 10
```

## Building

### Requirements

- .NET 10 SDK or later
- Visual Studio 2022 or VS Code (optional)
- NuGet package: `Lib.Harmony 2.4.3`
- A .NET 10 build of the ACE server. Set `ACEPath` in `NoBurden.csproj` to its `ACE.Server` output folder

### Build Output

The output folder is set by `OutputPath` in `NoBurden.csproj`:
```
D:\DEV\ACE SERVER\ACHARD-TEST\MODS\NoBurden\
```

## Project Structure

```
NoBurden/
├── NoBurden.sln              # Solution file
├── NoBurden.csproj           # Project configuration
├── Mod.cs                    # Mod entry point
├── PatchClass.cs             # Harmony patches and commands
├── Settings.cs               # Settings and file handling
├── GlobalUsings.cs           # Global using statements
├── Meta.json                 # Mod metadata
├── Settings.json             # Configuration file
└── README.md                 # This file

NoBurden.dll                  # Compiled mod (output)
```

### File Descriptions

| File | Purpose |
|------|---------|
| `Mod.cs` | Entry point - loads settings and applies the patches |
| `PatchClass.cs` | All Harmony patches and admin commands |
| `Settings.cs` | Settings, defaults, loading and saving |
| `GlobalUsings.cs` | Global imports for ACE, Harmony, System namespaces |
| `Meta.json` | Metadata for server mod manager (name, version, description) |
| `Settings.json` | Runtime configuration, auto-created if missing |

## Technical Details

### .NET and Framework Versions

- **Target:** .NET 10.0
- **Harmony:** 2.4.3
- **Mod interface:** ACE built-in `IHarmonyMod`

### Dependencies

- ACE server assemblies - referenced from your server build
- `Lib.Harmony` - Runtime method patching library
- `.NET System libraries` - Standard .NET functionality

## License

This project is licensed under the **MIT License**.

See the [LICENSE](LICENSE) file for full details, or visit https://opensource.org/licenses/MIT

### Summary

- ✅ You can use, modify, and distribute this mod
- ✅ No restrictions on commercial use
- ✅ No warranty provided (use at your own risk)

## Contributing

Contributions welcome! For modifications:

1. Fork or clone this repository
2. Create a feature branch
3. Make your changes
4. Test thoroughly with an ACE server
5. Submit a pull request or share feedback

## Resources

- **Harmony Documentation:** https://harmony.pardeike.net/
- **ACE Server:** https://github.com/ACEmulator/ACE
- **ACE.BaseMod Reference:** Look at sample mods for best practices

## Support

For issues or questions:

1. Check server logs for error messages
2. Review the [Installation](#installation) section for setup issues
3. Check the [Configuration](#configuration) section for settings-related questions

---

**NoBurden v1.1.0** - Made for ACE Emulator
Last Updated: November 2026
