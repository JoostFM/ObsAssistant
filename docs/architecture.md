# Architecture

## Goal
Build a small, maintainable .NET ObsAssistantlication with reusable ObsAssistantlication logic. The first user interface is Windows Forms. A CLI or HTTP API may be added later without rewriting the core logic.

## Technology
- Target framework: .NET 10 (`net10.0`) for libraries and tests; Windows Forms uses `net10.0-windows`.
- Storage: local JSON files, implemented in `ObsAssistant.Persistence` using `System.Text.Json`.

## Projects
Under './Src':
- `ObsAssistant.Core` (class library): ObsAssistantlication logic, domain models, services, and interfaces for external dependencies. No dependency on WinForms, CLI, API, or storage implementations.
- `ObsAssistant.Persistence` (class library): JSON file storage implementations and repositories. References `ObsAssistant.Core`.
- `ObsAssistant.WinForms` (Windows Forms): initial UI, user interaction, and composition root. References `ObsAssistant.Core` and `ObsAssistant.Persistence` for startup wiring.
Under './Tests':
- `ObsAssistant.Core.Tests` (test project): unit tests for core logic, using xUnit, NSubstitute, and FluentAssertions.

Optional future entry points:
- `ObsAssistant.Cli`: command line interface.
- `ObsAssistant.Api`: HTTP API.

## Design principles
1. Keep business logic out of forms and event handlers.
2. UI entry points call services exposed by `ObsAssistant.Core`.
3. Define persistence interfaces in `ObsAssistant.Core` only when needed; implement them in `ObsAssistant.Persistence`.
4. Use constructor dependency injection; configure concrete implementations in each entry point.
5. Do not reference WinForms or a specific storage technology from `ObsAssistant.Core`.
6. Prefer straightforward code and minimal abstractions over unnecessary layers, frameworks, and patterns.
7. Keep operations that may block the UI asynchronous where ObsAssistantropriate.
8. Make core behavior independently testable.
9. Use async file I/O where ObsAssistantropriate; handle missing files, invalid JSON, and I/O failures explicitly.
10. Avoid concurrent writes corrupting files; use safe write/replace strategies for persisted data.
11. Keep storage paths configurable and separate from ObsAssistantlication binaries.

## Dependencies
- `ObsAssistant.Core` -> no other solution projects, allow internals visible to tests.
- `ObsAssistant.Persistence` -> `ObsAssistant.Core`, allow internals visible to tests.
- `ObsAssistant.WinForms` -> `ObsAssistant.Core`, `ObsAssistant.Persistence` (for composition), allow internals visible to tests.
- `ObsAssistant.Core.Tests` -> `ObsAssistant.Core`
- Future `ObsAssistant.Cli` / `ObsAssistant.Api` -> `ObsAssistant.Core`, `ObsAssistant.Persistence` (for composition)

## Logging
- Use Serilog as the logging provider.
- Use Microsoft.Extensions.Logging.ILogger<T> throughout the application.
- Configure Serilog in the application entry point (WinForms, CLI or API).
- Keep the Core and Persistence projects independent of Serilog.
- Configure logging through appsettings.json.

## Decisions to postpone
- JSON file schemas, file names, and storage location until functional requirements are known.
- CLI and API implementations until required.
- Additional projects/layers unless complexity justifies them.

## Implementation instructions
Start with the Windows Forms ObsAssistantlication, core library, JSON persistence library, and core unit tests. Keep the solution buildable and tests passing after each implementation phase. Refer to `docs/requirements.md` for expected behavior.
