# POE2Radar

A Path of Exile 2 overlay that marks walkable terrain, enemies and points of interest on the map. On the Atlas, it highlights tracked nodes and draws routes to them.

**[Original project by Sikaka](https://github.com/Sikaka/POE2Radar)** · [MIT license](LICENSE) · [AI Bot Forge Discord](https://discord.gg/TaUVDVVXDK)

![Illustrated sample map with a player marker, walkable terrain, enemies and points of interest](images/radar.png)

*Illustrated map key. The layout and markers are examples.*

This repository is the AI Bot Forge fork of **Sikaka/POE2Radar**. For the separate campaign guide, see [PoE2 Quest](https://github.com/firerister-ops/PoE2Quest).

> ⚠️ **Use at your own risk.** This reads another process's memory and can send keystrokes to the
> game. Automating input may violate Path of Exile's Terms of Service and could put your account at
> risk. This is a personal/educational tool — you are responsible for how you use it.

## Features

- **Map overlay** — when the in-game map is open, draws the walkable-terrain mask + entity dots,
  projected player-centered onto the game's map.
- **Entity radar** — alive enemies (red), NPCs, chests, area transitions, other players, and
  **POIs** (anything the game flags with a minimap icon) shown with a ring. Optional world-space
  **HP bars** over monsters.
- **Tile landmarks** — static features pulled from terrain tile data (boss arenas, area
  transitions, …), shown the moment you enter an area, with community-curated friendly names.
- **Atlas overlay** — on the open Atlas, highlights and labels nodes by content/map type, draws
  off-screen arrows to tracked maps, and auto-routes: shortest-hop route lines from where you are
  to every tracked tile, with hop counts. Track boss tiers (Deadly, Twinned, …), special maps
  (Citadels, Towers, Unique maps), and any content type; biome-coloured borders on tracked labels.
- **Loot values** — prices dropped items from poe.ninja and draws the value on the drop / its loot
  tag, including revealing what **unidentified uniques** are. Filter by category and value floor.
- **League reward values** — see what a reward is worth before you commit: value chips on every
  **Ritual** tribute-shop tile, a **Runeshape monolith's** best reward and rune count shown on the
  map *before* you open it, and prices on the **Runeforge** (Runeshape Combinations) panel.
- **Monster threat detection** — flags dangerous rare/magic monster mods and auras.
- **Navigation** — pick any landmark, POI, or entity as a destination and the overlay draws a
  smoothed A* route to it: on the in-game map when it's open, or as waypoints on the world ground
  when it's closed. Multi-select (each route its own color). Auto-nav patterns (e.g. the expedition
  encounter) re-acquire their target automatically in each new zone.
- **Customizable icons & display rules** — per-rule icon shape/color/size/opacity, editable live in
  the dashboard; drop your own `*.svg` into the `icons/` folder next to the exe to add or override
  any icon.
- **Auto-flask** (opt-in input) — presses the life/mana flask key below a Life, Energy Shield, or
  mana threshold (selectable). Hard-gated: only when PoE2 is the foreground window, with cooldowns
  and an **F8 kill-switch**.
- **Web dashboard** (`http://localhost:7777`, or **F12** in-game) — a local control panel: a
  searchable list of every entity/landmark you can click to navigate to, plus settings tabs (radar
  display + icon styling, monster HP bars, atlas tracking, loot-value pricing/league, monster-mod
  rules, auto-flask tuning). Served same-origin only; setting/navigation writes are loopback-gated.
  Read endpoints: `GET /state`, `/entities`, `/landmarks`, `/api/icons`.

## Upstream releases

[Sikaka’s releases](https://github.com/Sikaka/POE2Radar/releases) contain builds of the original project. The code in this fork may differ. Check the source and version before choosing a build.

## Build from source

Requires the **.NET 10 SDK**, Windows x64.

```
dotnet build POE2Radar.slnx
# launch with PoE2 already running and you in a zone:
src\POE2Radar.Overlay\bin\Debug\net10.0-windows\POE2Radar.Overlay.exe
```

Reading another process generally requires running the overlay **as Administrator**.

To **exit**: right-click the **POE2Radar system-tray icon → Exit**, or press **F9** (or close the
console window).

Hotkeys: **F8** toggles auto-flask; **F9** quits; **F12** opens the web dashboard; **F6** routes to
the nearest landmark/POI and **F7** clears routes; **F10** (with the Atlas open) inspects the
hovered tile and sets a route start/end. All other settings live in the dashboard (no calibration
hotkeys, to avoid accidental presses).

## Architecture

Three projects:

- `src/POE2Radar.Core` — memory plumbing (`OpenProcess` + `ReadProcessMemory`), the PoE2 offset
  table (`Game/Poe2Offsets.cs`), and the live read layer (`Game/Poe2Live.cs`).
- `src/POE2Radar.Overlay` — the radar `.exe`: attaches, AOB-resolves the game roots, runs the tick
  loop, renders the Direct2D overlay, serves the API, and (opt-in) drives auto-flask input.
- `src/POE2Radar.Research` — dev-time offset discovery/validation tools (AOB scan, HP value-scan,
  entity/tile/UI probes, an area-change watcher). Never linked into the overlay binary.

## Offsets & patches

PoE2 memory offsets drift with game patches. Validated offsets live in `Game/Poe2Offsets.cs`
(each marked `✓` when confirmed live). After a patch that breaks reads, use the `POE2Radar.Research`
probes to re-discover them. There is no live oracle for PoE2, so validation is value-scan / manual.

## Credits

Memory-layout research and the AOB approach draw heavily on the open-source **GameHelper2** project
(its `GameOffsets` were the starting reference for PoE2's struct shapes). GameHelper2 is not
redistributed here; only independently re-validated offset values are recorded in this repo.

## License

MIT — see [LICENSE](LICENSE).
