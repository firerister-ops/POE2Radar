# Campaign directions for PoE2 1.0

## PoE2 Quest for Windows x64

Build with `dotnet build src/POE2Radar.Overlay/POE2Radar.Overlay.csproj -c Quest -p:Platform=x64`. Open `src/POE2Radar.Overlay/bin/x64/Quest/net10.0-windows/PoE2Quest.exe` from the build directory with its DLLs alongside it. This configuration uses the .NET 10 Desktop Runtime and has its own WPF entry point. No command-line arguments are needed.

Open the window to change settings even with the game closed. Once the character is in a zone, click **Старт** to connect to the running game. **Стоп** or closing the window ends the helper session and leaves the game running. Connection errors appear in the window. After restarting the game, start a new session. The helper uses the radar's existing client selection, which chooses the first matching process.

The four switches start enabled and apply immediately. **Квесты** selects the local campaign objective. **Цель** lets you choose a zone landmark manually, including with quests disabled. Select **По квесту** to return to automatic selection. Changing zones clears the manual selection. **Линия маршрута** draws the selected route on the open map or on the ground while the map is closed. **Тайлы на карте** displays landmark markers and labels. **Раскрытие карты** overlays the full walkable terrain and wall edges on the open area map. Hiding terrain or markers leaves navigation available.

Settings live in `config/quest_settings.json` and per-character progress in `config/campaign`. By default each build uses its own directory next to its exe. To share progress with an existing radar installation, use the same absolute `POE2RADAR_CONFIG_DIR` for both. The Quest executable excludes the web dashboard, game input, pricing, loot, combat displays and Atlas UI.

### Session diagnostics and manual reports

Each **Старт** starts a fresh `config/quest-summary.json`, including failed starts. The file is updated on zone, goal and error changes and on stop. It records the build version, UTC times, counts, area codes, objective keys and error types with HRESULTs. Manual selections are recorded as `manual`. Inspect or submit the summary before starting the next session. Character progress, chat, exception messages and dumps are excluded.

To submit the current file, use PowerShell 7 from the directory containing PoE2Quest.exe with your ABF access token supplied in the process environment as `ABF_ACCESS_TOKEN`. The sender honors the same absolute `POE2RADAR_CONFIG_DIR` as the application.

```powershell
pwsh -NoProfile -File .\Send-QuestBugReport.ps1
```

Only this command uploads the ZIP to the primary AuthServer (`POST /api/controlpanel/bug-reports`, manual mode). The token authenticates the request and identifies the submitting ABF account to the server. It is not part of the archive. The command displays the receipt or the server error. Run `pwsh -NoProfile -File tests/QuestReportChecks.ps1` from the repository after a Quest build to test the packaged script against an in-process stub.

Run `dotnet run --project tests/CampaignGuide.Tests.csproj -c Quest -p:Platform=x64` for offline WPF and synthetic overlay checks. An optional output directory after `--` saves window captures. These tests use a simulated session and exercise the real Direct2D window without a game client.

## Full overlay

Build the Overlay project in Release, x64, then pass `--campaign` to the overlay. Use `--no-input` as well for a display-only session. Without the campaign argument the existing path selection is unchanged. No new hotkeys or windows.

The guide offers one route to the current zone's objective. F7 clears it for the current zone. A manual selection takes precedence. Navigation uses the existing RouteTracker and BackgroundReplanner. The optional helper does not interact with the game. It uses the current instance's landmarks and entity positions. Tiles added to the scan are keyed by area and exact filename. No coordinates from a replay are consulted at runtime.

The embedded seven-column `Game/campaign.csv` mirrors this repository's `research/campaign/routes.csv`. Keep both synchronized. Selectors are the area-specific curated label, exact tile stem, or entity metadata basename. Stages require all space-separated local keys. For a small fully visible set, the guide minimizes the sum of straight-line grid distances through the alternatives and the next exit, with nearest-first ties. It keeps the chosen cluster stable and plans only the current leg on the walkable grid. Missing or duplicate goals and disconnected floors can still make the estimate suboptimal.

The supplementary [objective table](src/POE2Radar.Core/Game/objectives.csv) covers acts I–VI and the campaign epilogue. Its columns are area, destination, logical key, requirements, selector, match and hint. Requirements can reference observed items, visited areas or earlier objectives. A leading `!` excludes a previously observed key. An absent optional marker leaves the story route available. The Quest panel shows short instructions in the existing objective field. A text-only reminder has no synthetic map coordinates.

The December capture contains matching objects or layouts for 42 of the 47 additional rules. Five use the existing radar labels only if present in the current layout (Renly's tools, the letter, Sisters, the Azak Bog entrance and the second prison chapel variant). The [replay checks](research/tools/test_poe2_campaign.py) verify this distinction against the original SQLite. The archived graph and database remain an unchanged snapshot.

* I–III include the side bosses, lute, relics, letter, dagger and return paths. After either cemetery arena, approach the actual exit. The large core item or observed entrance to the Waterways unlocks the route from the ruins. If the inventory read misses the core, the guide can continue pointing back to Sanctum until Waterways is visited.
* IV includes Dark Mists, Navali, three separate Halls entrances, Yama, the chapel and [the shark fin exchange](https://www.poe2wiki.net/wiki/Shark_Fin). The old Isle of Kin passive caption was removed. The three entrance ordinals are local to the same instance.
* V shows [the waterwheel reminder](https://www.youtube.com/watch?v=5Gameh3fpdc&t=28s) without guessing a tile. The next Hideaway visit can combine Elwynian and Cedrus. A Cisterns or Arena visit only triggers a reminder. Destroy the nests and drink the vial for 5% increased maximum life. The Crypt skull and Armando book also require use.
* VI waits for a nearby dream-specific rescue NPC before recording a return. A selected cocoon cannot close a branch. The [first book](https://www.youtube.com/watch?v=jytxhuGcpqs&t=22s) comes from Oriana. After the Beast, visit the Ziggurat Refuge for [Doryani's book](https://www.youtube.com/watch?v=jytxhuGcpqs&t=52s).

Fixed objectives such as bust dispensers and town NPCs can retain a last observed position within one visit. Loading, changing character or entering a new instance invalidates those coordinates. Recorded boss deaths require the exact matching form and a positive maximum life. A local exit in Aggorat, the temples, the estates or the overlook can take priority when approached without marking a skipped fight or reward complete. In act V a late start without the Cisterns and Grand Arena history gives a conditional reminder about the +5% life vial and Veronica on a town visit. The NPC lines require evidence of the corresponding visits.

Progress is provisional and scoped to character name and league. Saves distinguish visited areas, reached waypoints, observed quest items and route milestones. Legacy files can prompt a revisit of uncertain cemetery, core or dream branches. The main-inventory reader uses the repository's existing PoE2 offsets, which require live validation on the installed client. Presence is recorded independently of current possession. Disappearance cannot establish a hand-in or consumption. There are no reliable server quest flags in the [recording](research/campaign/README.md). These directions cannot reconstruct an unrecorded character history or confirm that a permanent modifier was applied.

Run the standalone checks from the repository root with `dotnet run --project tests/CampaignGuide.Tests.csproj -c Release -p:Platform=x64`. The VI replay uses measured cells and simulated progress signals. It does not attach to a game.

Offline regressions cover interrupted dreams (arena alone does not finish a branch), cemetery branches in either order with town detours, Red Vale interrupted before the Rust objective, and the Sanctum/core return to the waterways. These signals remain provisional traversal observations, not proof of quest completion or a hand-in.

A game logout/login or a full restart of both game and radar retains recorded progress. An empty loading snapshot hides the line while retaining the intended transition until the next real area is known. The guide resolves its saved logical objective against fresh landmarks and entity IDs, including after an instance change. Switching characters or leagues loads the corresponding history automatically; unreadable identity fields temporarily hide directions until the live identity is available. The radar still attaches once to one PID: after restarting the game process, start the radar again to attach and restore that character's saved route. None of these offline tests establish live quest recovery or live rendering.

With `--campaign`, progress saves automatically to `config/campaign/poe2-1.0-<identity-hash>.json` next to the executable, or the same `campaign` subdirectory of the existing `POE2RADAR_CONFIG_DIR` override. The hash is derived from the exact character name and league. Renaming a character or moving it to another league starts a separate history. Retain this config directory when replacing the executable. No extra controls are required. Completed local stages, the previous area and the pending rule key are saved when they change; coordinates, entity IDs and F7 suppression are not persisted. A replacement within the same directory avoids a partially written final save. Read/write failures print `Campaign progress load failed:` or `Campaign progress save failed:` with the actual error and leave in-memory directions usable. A missing save starts a new history; an unreadable/corrupt save reports the error and starts from current observations. The next normal guide update attempts to save outstanding changes again.

Run the bundled corpus checks with `python -X utf8 research/tools/test_poe2_campaign.py -v`. They need no game, raw telemetry or adjacent checkout, and check the graph, +5% maximum-life reward ordering, recording gaps, measured VI route and exact CSV synchronization. Rebuilding the SQLite requires the original recordings and Client.txt; see the corpus README for arguments. The saved source evidence is from ResearchLab e1fbcde7; unrelated lab material and raw recordings are excluded.
