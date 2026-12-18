# Campaign directions for PoE2 1.0

Build the Overlay project in Release, x64, then pass `--campaign` to the overlay. Use `--no-input` as well for a display-only session. Without the campaign argument the existing path selection is unchanged. No new hotkeys or windows.

The guide offers one route to the current zone's objective. F7 clears it for the current zone. A manual selection takes precedence. Navigation uses the existing RouteTracker and BackgroundReplanner. The optional helper does not interact with the game. It uses the current instance's landmarks and entity positions. Tiles added to the scan are keyed by area and exact filename. No coordinates from a replay are consulted at runtime.

The embedded seven-column `Game/campaign.csv` mirrors ResearchLab's `research/campaign/routes.csv`. Keep both synchronized. Selectors are the area-specific curated label, exact tile stem, or entity metadata basename. Stages require all space-separated local keys. For a small fully visible set, the guide minimizes the sum of straight-line grid distances through the alternatives and the next exit, with nearest-first ties. It keeps the chosen cluster stable and plans only the current leg on the walkable grid. Missing or duplicate goals and disconnected floors can still make the estimate suboptimal.

Progress is provisional for this overlay session. Reaching an arena, leaving a zone or observing a completed icon does not establish server quest state. The guide cannot reliably recover an arbitrary character mid-story, prove a reward was consumed or navigate every multi-floor encounter. It has no persistent per-character quest flags, NPC hand-in policy or Cisterns wheel anchor. Restart between characters. See the accompanying ResearchLab evidence for gaps. Nothing here changes the Atlas.

Run the standalone checks from the repository root with `dotnet run --project tests/CampaignGuide.Tests.csproj -c Release -p:Platform=x64`. The VI replay uses measured cells and simulated progress signals. It does not attach to a game.
