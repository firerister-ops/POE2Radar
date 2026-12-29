# POE2Radar

## Обязательное делегирование

Рабочий чат может вести работу без сабагентов только при одной текущей задаче. При появлении двух или более текущих задач ведущий обязан сразу вызвать сабагентов и делегировать им конкретную работу, даже если задачи короткие. Отдельные шаги и уточнения одной задачи, завершённые, отменённые и явно поставленные на паузу задачи в порог не входят. Если инструмент запуска недоступен, сообщи точный блокер и веди самостоятельно не более одной текущей задачи. Ведущий отвечает за проверку и интеграцию. Правило не даёт разрешения на переписку с другими рабочими чатами.

Read [README](README.md), [project notes](CLAUDE.md) and the license. This repository owns the Windows overlay. Separate shared game and map data in `src/POE2Radar.Core` from presentation in `src/POE2Radar.Overlay` and experiments in `src/POE2Radar.Research`. The campaign guide is maintained separately.

Build with `dotnet build POE2Radar.slnx` using the .NET 10 Windows toolchain. Verify the affected view with representative data. Distinguish local rendering, live verification and [release automation](.github/workflows/release.yml). Keep upstream attribution and document the revision used for comparisons.
