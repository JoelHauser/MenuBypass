# Menu Bypass

**For SPT 5.0.** SPT only has the PvE Zone, so why pick it every time?

- **Skips the Select Profile and Mode screen.** The game goes straight to your PvE profile at startup. If the profile has no character yet, the screen is shown as normal so you can create one.
- **Removes the PvE Zone button** from the main menu, since it only reopens that screen.

If the server ever sends no usable PvE profile, the mode screen is shown as normal.

**Using SPT Leaderboard?** Menu Bypass detects it and turns itself off, because you pick your PvP Season profile on that screen.

## Install

Extract the zip into your SPT 5 folder. You should end up with `BepInEx/plugins/MenuBypass.dll`.

## Settings

Both parts can be turned off in the F12 menu, or in `BepInEx/config/com.mybutthasarash.menubypass.cfg`:

| Setting | Default |
|---|---|
| Skip the profile and mode screen | On |
| Hide the PvE Zone button | On |

## Building

Needs the .NET 10 SDK and an SPT 5 install that has been launched once.

```powershell
scripts\pack.ps1 -SPTPath H:\SPT5.X
```

The zip lands in `releases/`.
