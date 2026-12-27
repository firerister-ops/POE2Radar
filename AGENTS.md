# POE2Radar

Read [README](README.md), [project notes](CLAUDE.md) and the license. This repository owns the Windows overlay. Separate shared game and map data in `src/POE2Radar.Core` from presentation in `src/POE2Radar.Overlay` and experiments in `src/POE2Radar.Research`. The campaign guide is maintained separately.

Build with `dotnet build POE2Radar.slnx` using the .NET 10 Windows toolchain. Verify the affected view with representative data. Distinguish local rendering, live verification and [release automation](.github/workflows/release.yml). Keep upstream attribution and document the revision used for comparisons.
