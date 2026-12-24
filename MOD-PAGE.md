<!--
  The Forge description (https://sp-mod.com/mod/3634/menu-bypass). Paste everything below this
  comment into the listing. When a release changes what a player sees, update this and the README.
-->

# Menu Bypass

**For SPT 5.0.** SPT only has the PvE Zone, so you shouldn't have to pick it every time you start the game.

## What it does

- **Skips the Select Profile and Mode screen.** The game loads straight into your PvE profile. If the profile has no character yet, the screen shows as normal so you can create one.
- **Removes the PvE Zone button** from the main menu, because all it does is reopen that screen.

> If the server doesn't send a usable PvE profile, the mode screen shows up as normal, so you are never locked out.

{.is-info}

## Install

1. Download the zip.
2. Extract it into your SPT 5 folder.
3. Check that you have `BepInEx/plugins/MenuBypass.dll`.

## Settings

You can turn off either feature in the F12 menu or in `BepInEx/config/com.mybutthasarash.menubypass.cfg`.

| Setting | Default |
|---|---|
| Skip the profile and mode screen | On |
| Hide the PvE Zone button | On |

## Uninstall

Delete `BepInEx/plugins/MenuBypass.dll`. The mode screen and the PvE Zone button come back.

## Compatibility

- SPT 5.0 only. It does not work on SPT 4.x.
- **SPT Leaderboard:** Menu Bypass detects it and turns itself off, because you pick your PvP Season profile on the mode screen.
- It is client-only and doesn't touch your profile.
