# POE2Radar · overlay and map rendering

[Project overview](README.md) · [Project notes](CLAUDE.md) · [Upstream](https://github.com/Sikaka/POE2Radar) · [License](LICENSE)

- Core game data and interpretation: [`src/POE2Radar.Core/Game/`](src/POE2Radar.Core/Game/) — `Poe2Live.cs`, `Poe2Offsets.cs`, `ZoneGuide.cs`, `Poe2Atlas.cs`, and adjacent JSON catalogs.
- Routing and map projection: [`src/POE2Radar.Core/Pathfinding/`](src/POE2Radar.Core/Pathfinding/) — `PathPlanner.cs`, `AStar.cs`, `MapProjection.cs`, `PathSmoother.cs`.
- Overlay and route presentation: [`src/POE2Radar.Overlay/Overlay/`](src/POE2Radar.Overlay/Overlay/) — `OverlayRenderer.cs`, `TerrainBitmap.cs`, `Navigation/RouteTracker.cs`.
- Dashboard and local API: [`src/POE2Radar.Overlay/Web/`](src/POE2Radar.Overlay/Web/) — `ApiServer.cs`, `DashboardHtml.cs`, `DisplayRules.cs`, `LandmarkStore.cs`.
- Research utilities: [`src/POE2Radar.Research/`](src/POE2Radar.Research/) — focused probes and recovery/atlas research tools; this is a separate project from the overlay.

## Ownership and verification

[PoE2Quest](https://github.com/firerister-ops/PoE2Quest) maintains the campaign guide separately. The projects share some assembly names. Use this repository for the radar, Atlas display and routing.

Local rendering, live verification on a particular patch and [release automation](.github/workflows/release.yml) are separate checks. The README describes manual validation. Check the game version and the tested revision before reusing a result.
