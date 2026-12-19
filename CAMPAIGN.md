# Campaign directions for PoE2 1.0

## PoE2 Quest for Windows x64

Build with `dotnet build src/POE2Radar.Overlay/POE2Radar.Overlay.csproj -c Quest -p:Platform=x64`. Open `src/POE2Radar.Overlay/bin/x64/Quest/net10.0-windows/PoE2Quest.exe` from the build directory with its DLLs alongside it. This configuration uses the .NET 10 Desktop Runtime and has its own WPF entry point. No command-line arguments are needed.

Open the window to change settings even with the game closed. Once the character is in a zone, click **Старт** to connect to the running game. **Стоп** or closing the window ends the helper session and leaves the game running. Connection errors appear in the window. Before starting, open **Клиент** to refresh the running game list. **Авто** uses the first match as before. Selecting a PID binds the session to that process and its start time. If it exits or the PID is reused, select a new client. **Стоп** unlocks the selection. Reopening the panel restores **Авто**. The PID is never saved in character progress or settings.

The four switches start enabled and apply immediately. **Квесты** selects the local campaign objective. **Цель** lets you choose a zone landmark manually, including with quests disabled. Select **По квесту** to return to automatic selection. Changing zones clears the manual selection. **Линия маршрута** draws the selected route on the open map or on the ground while the map is closed. **Тайлы на карте** displays landmark markers and labels. **Раскрытие карты** overlays the full walkable terrain and wall edges on the open area map. Hiding terrain or markers leaves navigation available.

Settings live in `config/quest_settings.json` and per-character progress in `config/campaign`. By default each build uses its own directory next to its exe. To share progress with an existing radar installation, use the same absolute `POE2RADAR_CONFIG_DIR` for both. The Quest executable excludes the web dashboard, game input, pricing, loot, combat displays and Atlas UI.

### Local quest evidence in PoE2Quest

The helper can use the existing inventory reader with the tracker closed. A visible tracker can also supply three recorded English return objectives for Una, Renly and Kaimana. These save a direction separately from possession or completion. The replay reads the same `campaignQuests` records with `Quest` and `Objective` fields.

In automatic quest mode the helper reads new English lines in the selected client's `logs/Client.txt` for relevant areas. A grant requires both +2 passive and +2 weapon-set messages for that PID in the same second. To identify a source it looks for the corresponding item leaving the inventory within three seconds in either order, or the recorded Cedrus or Doryani dialogue within the preceding 30 seconds in the relevant town. Source attribution is an inference. The log proves the point grant only. Another book used at the same time could be misattributed.

The local progress file remembers the attributed reward across restarts. Partial matches and log contents stay out of the save. Starting the helper after a grant cannot recover that grant from past log lines. The Act V life vial has no verified effect signal in these captures. Neither a nearby NPC nor the Veronica book clears the life reminder.

The nine archived timelines contain no successful tracker rows and do not include Client.txt grants. Their 243-visit replay with cold profile reloads is unchanged. Dedicated fixtures exercise successful rows, paired messages, inventory changes, interrupted sessions and the distinction between the book and the vial.

### Quest items and encounter routing

The quest scan resolves the inner item metadata on an observed WorldItem and routes to its outer entity ID and grid. The [area list](src/POE2Radar.Core/Game/CampaignSignals.cs) limits this to recorded quest drops. Removal clears the target. An inventory observation takes precedence over a stale drop. The Barya uses the Sanctum path outside Gallows. Incomplete reads leave the previous inventory intact. The nine timelines contain 261 successful inventory observations out of 263 and no usable objective text in 186 recorded tracker changes. A visible tracker in PoeScope is not a permanent quest-state API.

- I and II keep Crowbell, Balbala and Kabala in focus during combat. After the Halani boss dies, use the unique observed transition near the tower. After Sekhemas, check the ascension altar before returning. Bring both clan relics to the actual altar and choose a reward.
- III keeps Silverfist in focus. A unique Machinarium entrance in the Venom Crypts indicates a possible search sector on the recorded layout. The chest takes precedence when observed. The Azak detour also works at the observed Matlan entrance. On return, only levers enter the channel sequence.
- IV tracks the shark through combat. The prison key redirects the descent to the chapel door. Once it leaves the bag in that instance, approach the observed statue. A historical key does not reopen the chapel.
- V keeps the life and Veronica reminders after walking past an NPC. VI follows the actual Countess through combat and prompts for the unverified reward at the exit. Neither the vial nor the Oriana reward has an identified item in these captures.

Across the nine December timelines, the comparison with `6ab58e0` covers 243 visits and 329,874 decisions. A separate guide reloaded the character file before each visit. All targets, hints and travel cues matched. Replay now fails on a profile read or write error.

| Act I–VI measurement | Before | After |
| --- | ---: | ---: |
| Visits with coordinates out of 219 | 211 | 214 |
| Decisions with coordinates out of 305,308 | 265,337 | 268,591 |
| Route starts | 324 | 393 |
| Exact movement mask, goal cell | 8 | 10 |
| Exact movement mask, approach | 25 | 67 |
| Visits with at least one line on the exact mask | 29 | 51 |

The starts include repeated drops and resumed directions. Visits 67 and 87 gained approaches. Visit 110 gained a search sector only. Visits 23 and 25 were already at a return portal, 83 followed the trial, 154 was stationary near a waypoint, and 232 returned after the epilogue. No original timeline contained terrain grids. The movement masks cannot establish full walkability.

### Recorded approaches and quest progress

- In the Hunting Grounds, the Freythorn landmark selects the branch. A unique nearby transition observed in this visit supplies its exact coordinates. Approaching a confirmed farm gate within 33 cells allows the detour to be skipped without marking the spirit reward complete.
- In the Ardura Caravan, several ExitTransition entities can occupy the same departure point. The line uses a unique position near the front tile. The map cue identifies the suggested destination separately. The recordings do not establish where the map control is.
- In Aggorat, the heart and dagger can appear in separate inventory snapshots. Once both have been seen, an inventory containing neither retires the direction. Seeing an item again reopens it. This does not confirm the allocation of two passive points.
- Dark Mists follows the observed boss through close combat. A missing observation cannot prove a kill. A death with known maximum life or the resulting book ends pursuit. Old proximity-only marks are ignored when loading progress.

The nine timelines compared with `60a8ba8` cover 329,874 decisions and 243 visits. Both builds selected a target in 211 of 219 act visits, with zero restart mismatches. Decisions with coordinates increased from 265,050 to 265,337 of 305,308. The exact movement mask supported 33 of 324 initial plans, previously 34 of 323. In visit 33 the old five-cell line pointed away from the gate. The character walked away and the closest connected cell to the corrected exit was the starting cell. These recordings contain no terrain snapshots, so they cannot verify the live route to that exit.

### Town travel and quest highlights

While **Квесты**, **Линия маршрута** and **По квесту** are active, the Quest overlay can frame the portal button in gold with **В город · [цель]**. On the open world map, **Сюда · [зона]** marks an available waypoint matching the selected campaign area code. Hidden, ambiguous or offscreen destinations have no frame. The element names, classes and geometry in `Poe2Live.TravelHighlight.cs` target the PoE2 1.0.0 layout. Both hints are visual only.

`CampaignTravel.cs` supplies short local legs when the main selector has no current or nearby objective. It uses observed exits, NPCs, tiles and waypoints. Examples include Renly → Una → Grelwood, the transition by the front of the caravan, Alva before the lower door, Verisium exchange before the separate Tujen book visit, and Doryani after the last Beast phase. Arrival advances local directions without confirming a quest hand-in. A suggested return portal requires a single observed portal at the arrival point and movement away from it. Check its destination before use. Captures contain no authoritative portal destination.

### Route verification on the December 15–17 recordings

The December 18 replay compared the previous build (`933acb1`) and these changes on nine timelines. The object stream carries deltas. Replay retains each handle until removal and uses current POI observations, clearing the cache on each visit. Of 305,308 decisions across 219 act visits, the guide selected coordinates on 256,210 before and 265,050 after. Visits with at least one target increased from 210 to 211. Interior gaps fell from 17 (701.7 s) to 10 (354.5 s), counting the interval between the first and last sample with no target between two targets. Gaps include two fights, two waits for new Rust King landmarks, five gaps between the estate stairs and busts and one short town exit gap in act VI. Including the initial wait, time without coordinates in the estate fell from 111.5 to 70.1 s.

The prior comparison treated each changed-object list as a full frame. Under that same convention gaps fell from 36 to 10 and matching direct paths rose from 18 to 51. With object state reconstructed for both versions, exact direct checks rose from 67 to 100. Each counted frame required a matching entity ID and location, a positive ground ray and a nonzero path to that exact point through the observed cells. Neither count measures complete routes across zones. The old timelines lack full terrain. Restarting the guide with the saved character at every visit matched the continuous run across all 329,874 samples, including visits outside the six acts.

- The Red Vale uses loaded quest objects, nearby checkpoints and then the Rust King. The Titan fallback retains his last observed location if the layout is missing.
- In act III the guide follows observed canal levers and trial rooms. The local sacrifice uses the [dagger location](https://www.poe2wiki.net/wiki/Sacrificial_Dagger). In Kingsmarch [Dannig exchanges Verisium](https://www.poe2wiki.net/wiki/Verisium_Spikes). Tujen's book is separate. A confirmed fin can reopen the Kaimana leg in town.
- The Den detour starts at the observed Undercroft transition. Estate stair transitions are local to the current floor. Late arrivals near the Pantheon and approaches to the lookout do not record a boss kill. Alternative dreams require an observed entrance near the approached tile and do not count as rescues.

The A* worker searches for a reachable approach to a blocked destination within the existing 32-cell window. Smoothing and cursor updates respect closed diagonal corners. Quest regression tests exercise synthetic walls, turns and disconnected targets. New PoeScope campaign recordings can provide `terrain/index.jsonl` and compressed clearance bytes. Match visit ID, scope and capture time before using a grid. Existing recordings cannot establish full connectivity, dynamic collisions or live rendering.

#### Earlier coverage comparison

The nine recorded timelines replayed against `a25aca8` and `933acb1` with the earlier frame convention cover 243 visits and 329,874 decisions. In the 219 act I–VI visits, at least one concrete target appeared in 211 visits, up from 145. This includes all 40 confirmed and 26 conditional cases from the 73 text-only visits. Five had no useful movement leg. That version did not resolve the relic drop in visit 87 or the poison chest in visit 110. Visit 232 remains empty on the post-epilogue return. A fresh guide loading the character file before each visit produced the same target, hint and highlight choice as continuous replay. These checks cover target selection. Terrain connectivity and alignment of the frames on a live client still need game-side verification.

### Replaying movement and PoeScope terrain offline

Run from the repository root. The Quest test configuration includes the movement, terrain and changed-grid fixtures in its usual test run. The replay command takes either a campaign telemetry root containing the nine runs named in `research/campaign/visits.csv`, or a single run folder containing `timeline.jsonl`. A standalone run starts with an empty character history. The command writes the specified CSV without opening the game or panel.

```powershell
dotnet run --project tests/CampaignGuide.Tests.csproj -c Quest -p:Platform=x64 -- --replay "<telemetry-root-or-run>" "<report.csv>"
```

The test reconstructs object deltas, quest items and tile clusters. It compares the continuous guide with one reloaded from disk before each visit. Each act I–VI target change, including resumption after a gap, generates a `start` row. For each start the same planner and route tracker run against two retrospective masks for that visit. Both connect consecutive living samples up to 250 ms and six cells apart. The `sampled` baseline uses eleven intermediate points. The `exact_mask` column uses every grid boundary crossing of the fractional segment. A corner touch alone never marks either side cell. Missing track cells have unknown walkability.

The separate `terrain` column uses the last matching `terrain/index.jsonl` snapshot by visit ID and area scope at or before observation time (timeline UTC when absent). A `grid` row checks the active target when terrain first becomes available or changes. The test verifies gzip length and SHA-256, converts nonzero clearance to walkable cells, then checks the line from the player's cell through all tracker waypoints. The test fails on corrupt input, restart discrepancies or an obstructed segment.

Only `exact` and `approach` count as lines. The former reaches the goal cell. The latter ends nearby. Mask offsets are in cells. Other results include `stationary`, `no-path`, `outside`, `blocked-start` and `dropped`. A missing snapshot stays `missing`, even when the track gives a route.

On the December corpus at `74c617f`, the 323 starts gave 8 baseline lines and 34 exact-mask lines, including 8 to the goal cell and 26 approaches. No original run contained terrain snapshots. These numbers measure the reconstruction method only.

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
* VI waits for a nearby dream-specific rescue NPC before recording a return. A selected cocoon cannot close a branch. Check the [Oriana reward](https://www.youtube.com/watch?v=jytxhuGcpqs&t=22s) before leaving. The journal does not confirm the grant. After the Beast, visit the Ziggurat Refuge for [Doryani's book](https://www.youtube.com/watch?v=jytxhuGcpqs&t=52s).

Fixed objectives such as bust dispensers and town NPCs can retain a last observed position within one visit. Loading, changing character or entering a new instance invalidates those coordinates. Recorded boss deaths require the exact matching form and a positive maximum life. A local exit in Aggorat, the temples, the estates or the overlook can take priority when approached without marking a skipped fight or reward complete. In act V a late start without the Cisterns and Grand Arena history gives a conditional reminder about the +5% life vial and Veronica on a town visit. The NPC lines require evidence of the corresponding visits.

Progress is provisional and scoped to character name and league. Saves distinguish visited areas, reached waypoints, observed quest items and route milestones. Legacy files can prompt a revisit of uncertain cemetery, core or dream branches. The main-inventory reader uses the repository's existing PoE2 offsets, which require live validation on the installed client. Presence is recorded independently of current possession. Disappearance cannot establish a hand-in or consumption. There are no reliable server quest flags in the [recording](research/campaign/README.md). These directions cannot reconstruct an unrecorded character history or confirm that a permanent modifier was applied.

Run the standalone checks from the repository root with `dotnet run --project tests/CampaignGuide.Tests.csproj -c Release -p:Platform=x64`. The VI replay uses measured cells and simulated progress signals. It does not attach to a game.

Offline regressions cover interrupted dreams (arena alone does not finish a branch), cemetery branches in either order with town detours, Red Vale interrupted before the Rust objective, and the Sanctum/core return to the waterways. These signals remain provisional traversal observations, not proof of quest completion or a hand-in.

A game logout/login or a full restart of both game and radar retains recorded progress. An empty loading snapshot hides the line while retaining the intended transition until the next real area is known. The guide resolves its saved logical objective against fresh landmarks and entity IDs, including after an instance change. Switching characters or leagues loads the corresponding history automatically; unreadable identity fields temporarily hide directions until the live identity is available. The radar still attaches once to one PID: after restarting the game process, start the radar again to attach and restore that character's saved route. None of these offline tests establish live quest recovery or live rendering.

With `--campaign`, progress saves automatically to `config/campaign/poe2-1.0-<identity-hash>.json` next to the executable, or the same `campaign` subdirectory of the existing `POE2RADAR_CONFIG_DIR` override. The hash is derived from the exact character name and league. Renaming a character or moving it to another league starts a separate history. Retain this config directory when replacing the executable. No extra controls are required. The save tracks completed local stages, the previous area, the pending rule key and the instance hash. Reached Chaos trial doors are recorded by ID within that instance only. A different instance clears the door list and arrival portal association. Navigation coordinates, target handles and F7 suppression stay in memory. A replacement within the same directory avoids a partially written final save. Read/write failures print `Campaign progress load failed:` or `Campaign progress save failed:` with the actual error and leave in-memory directions usable. A missing save starts a new history; an unreadable/corrupt save reports the error and starts from current observations. The next normal guide update attempts to save outstanding changes again.

Run the bundled corpus checks with `python -X utf8 research/tools/test_poe2_campaign.py -v`. They need no game, raw telemetry or adjacent checkout, and check the graph, +5% maximum-life reward ordering, recording gaps, measured VI route and exact CSV synchronization. Rebuilding the SQLite requires the original recordings and Client.txt; see the corpus README for arguments. The saved source evidence is from ResearchLab e1fbcde7; unrelated lab material and raw recordings are excluded.
