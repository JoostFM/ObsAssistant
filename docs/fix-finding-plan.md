# Fix-Finding Implementation Plan

## Purpose

This plan addresses the review findings without changing application code. Work should be performed in severity order, and each stage should remain independently buildable and testable.

## 1. Correct the microphone suppression state machine

**Goal**
- Make microphone scene switching implement the complete suppression-window behavior from the requirements.

**Requirements covered**
- REQ-MIC-003
- REQ-MIC-004
- REQ-MIC-005
- REQ-MIC-006
- REQ-MIC-007
- REQ-MIC-009
- REQ-OBS-008
- REQ-OBS-009

**Files and projects involved**
- `src/ObsAssistant.Core/Services/MicService.cs`
- `src/ObsAssistant.Core/Services/IMicService.cs`
- `Tests/ObsAssistant.IntegrationTests/Tests/MicServiceTests.cs`
- `Tests/ObsAssistant.IntegrationTests/ObsAssistant.IntegrationTests.csproj`

**Implementation tasks**
- Separate the observed physical microphone state, the last state applied to OBS, and the underlying operator-selected scene.
- Open a suppression task or timer after the first state change outside the suppression window.
- At suppression expiration, compare the latest observed state with the last applied state and issue at most one scene switch.
- Keep events received during the window from restarting or extending it.
- Make event enable/disable behavior update the physical state indicator without issuing scene commands.
- Validate the UDP message format, unknown messages, and exact suppression-boundary behavior before implementing message parsing.
- Await and inspect scene-switch operations or return a clearly logged failure.
- Add a deterministic boundary rule for events received exactly at suppression expiration.

**Unit tests**
- Test initial OFF-to-ON switch and suppression window opening.
- Test OFF arriving during suppression and ON being the latest state at expiration: no second switch.
- Test OFF arriving during suppression and remaining latest at expiration: exactly one OFF/default-scene switch.
- Test events received during the window do not extend it.
- Test disabled event switching updates observed state but does not call OBS.
- Test repeated ON/duplicate events do not issue redundant switches.
- Test unknown or malformed UDP messages.
- Test suppression boundary behavior.

**Acceptance criteria**
- The latest observed state is applied once at suppression expiration when it differs from the last applied state.
- The window starts only on an applied outside-window event and never restarts for later packets.
- Disabling microphone switching produces no OBS scene command.
- All microphone state transitions are deterministic and covered by passing tests.

## 2. Fix UDP listener lifecycle and thread safety

**Goal**
- Make starting, stopping, restarting, and packet processing the microphone listener safe and leak-free.

**Requirements covered**
- REQ-MIC-001
- REQ-MIC-002
- REQ-OPS-003

**Files and projects involved**
- `src/ObsAssistant.Core/Services/MicService.cs`
- `src/ObsAssistant.Core/Services/IMicService.cs`
- `src/ObsAssistant.WinForms/Form1.cs`
- `Tests/ObsAssistant.IntegrationTests/Tests/MicServiceTests.cs`

**Implementation tasks**
- Keep one `UdpClient` instance and dispose it in the listener's `finally` path.
- Store and expose the listener task so `StopAsync` can cancel and await it.
- Reset `_isRunning` safely after cancellation or unexpected termination.
- Serialize `StartAsync` and `StopAsync` to prevent overlapping transitions.
- Guard state fields with a lock or an immutable synchronized state model.
- Use monotonic timing instead of wall-clock `DateTime` for suppression windows.
- Replace `Console.WriteLine` failures with structured logging.
- Dispose cancellation sources after listener completion.

**Unit tests**
- Test double start starts one listener.
- Test stop cancels and closes the listener.
- Test restart opens a new listener and processes packets.
- Test stop waits for listener shutdown.
- Test listener socket bind failure is logged and leaves a stopped state.
- Test concurrent state reads and packet processing do not corrupt state.

**Acceptance criteria**
- Start and stop are idempotent and race-safe.
- No UDP socket or cancellation source remains after stop.
- Repeated restart cycles succeed on the configured listener port.
- Unexpected listener errors leave `_isRunning` in the correct state.

## 3. Add missing microphone and OBS controls to the UI

**Goal**
- Expose the required operator status and scene controls in the main WinForms window.

**Requirements covered**
- REQ-UI-001
- REQ-UI-002
- REQ-OBS-005
- REQ-OBS-006
- REQ-MIC-001
- REQ-MIC-002
- REQ-CONT-010

**Files and projects involved**
- `src/ObsAssistant.WinForms/Form1.cs`
- `src/ObsAssistant.WinForms/Form1.Designer.cs`
- `src/ObsAssistant.Core/Services/IMicService.cs`
- `src/ObsAssistant.Core/Models/AppConfiguration.cs`

**Implementation tasks**
- Add an OBS LED-style status indicator and microphone LED-style state indicator.
- Add microphone-trigger enable/disable control.
- Add default-scene and Now Playing visible/hidden controls.
- Add scene mapping/configuration access to all user-facing controls.
- Connect UI controls to existing OBS and microphone services.
- Update microphone and OBS indicators on the WinForms UI thread.
- Prevent UI callbacks from firing publication or scene actions repeatedly before the prior operation completes, if repeated clicks are possible.

**Unit tests**
- Test microphone enable/disable updates the effective event-switching behavior.
- Test default-scene selection requests the configured default scene.
- Test Now Playing visible/hidden selection does not alter track output files.
- Test disconnected OBS state is represented correctly.
- Test malformed or missing scene configuration produces a clear validation/UI result.

**Acceptance criteria**
- Required LED indicators and controls are visible in the main window.
- Microphone state changes are reflected in the UI.
- Event switching can be enabled and disabled during runtime.
- Scene controls remain independent of selected content.

## 4. Make application shutdown orderly

**Goal**
- Ensure background services stop and saved content persists before WinForms application exit.

**Requirements covered**
- REQ-DATA-001
- REQ-OPS-002
- REQ-OPS-003

**Files and projects involved**
- `src/ObsAssistant.WinForms/Form1.cs`
- `src/ObsAssistant.WinForms/Program.cs`
- `src/ObsAssistant.Core/Services/IMicService.cs`
- `src/ObsAssistant.Core/Services/IObsService.cs`

**Implementation tasks**
- Replace fire-and-forget or `async void` shutdown behavior with a cancellation-aware shutdown sequence.
- Stop the microphone listener before closing OBS.
- Disconnect the OBS WebSocket and dispose owned resources.
- Wait for content repository saves to finish before allowing exit.
- Cancel pending operations and close the host in a consistent sequence.
- Report shutdown failures through structured logging and a user-facing message only when meaningful.
- Stop the OBS status timer with the form.

**Unit tests**
- Test shutdown stops the microphone listener.
- Test shutdown disconnects OBS.
- Test shutdown saves loaded/edited content exactly once.
- Test shutdown when repository save or service stop fails does not silently drop state.

**Acceptance criteria**
- Closing the application does not return until required stop/save operations finish.
- No listener or WebSocket receive loop remains active after shutdown.
- Shutdown failures are visible and logged.

## 5. Stabilize the OBS WebSocket implementation

**Goal**
- Prevent stale sockets and stale receive loops from affecting connection state or pending requests.

**Requirements covered**
- REQ-OBS-001
- REQ-OBS-002
- REQ-OBS-003
- REQ-OPS-002
- REQ-OPS-003
- REQ-OPS-007

**Files and projects involved**
- `src/ObsAssistant.Core/Services/ObsWebSocketService.cs`
- `src/ObsAssistant.Core/Services/IObsService.cs`
- `Tests/ObsAssistant.Core.Tests/`
- `Tests/ObsAssistant.IntegrationTests/`

**Implementation tasks**
- Scope `_isConnected` updates to the socket receive loop that owns the current connection.
- Reject or expire stale receive-loop errors after reconnect.
- Atomically swap/dispose the current socket and ensure old receive loops cannot dispose a new socket.
- Add bounded reconnect behavior or a clearly defined no-reconnect policy.
- Complete all pending requests with an observable connection-lost error when receive processing ends.
- Replace broad silent exception catches and generic `Exception` instances with specific exceptions or structured results.
- Log send, receive, timeout, authentication, and close failures at appropriate levels.
- Dispose WebSocket and semaphore resources exactly once and safely.
- Verify authentication and malformed protocol responses without crashing the service.

**Unit tests**
- Test stale receive loop cannot mark a new connection disconnected.
- Test stale receive loop cannot dispose or abort a replacement socket.
- Test connection loss completes every pending request.
- Test send timeout removes and completes its pending request.
- Test reconnect reuses only one open socket.
- Test authentication-required, wrong password, malformed Hello, and malformed Identified responses.
- Test disconnect and dispose followed by no active receive loop.

**Acceptance criteria**
- `_isConnected` always describes the current socket.
- Pending requests resolve or fail rather than hanging.
- No stale loop can modify a replacement connection.
- Resource disposal and error reporting are deterministic.

## 6. Make publication output updates atomic and safe

**Goal**
- Prevent partial or interleaved content output and ensure invalid items do not destroy existing files.

**Requirements covered**
- REQ-CONT-002
- REQ-CONT-004
- REQ-CONT-005
- REQ-CONT-007
- REQ-DATA-004
- REQ-OPS-004

**Files and projects involved**
- `src/ObsAssistant.Core/Services/PublicationService.cs`
- `src/ObsAssistant.Core/Services/IPublicationService.cs`
- `src/ObsAssistant.Core/Services/ContentService.cs`
- `src/ObsAssistant.Core/Models/AppConfiguration.cs`
- `src/ObsAssistant.Core/Models/ContentItem.cs`
- `Tests/ObsAssistant.Core.Tests/PublicationServiceTests.cs`

**Implementation tasks**
- Validate item type and required fields before deleting or changing output.
- Serialize publication operations or use an atomic per-file replacement strategy.
- Write temporary files, flush them, and replace final filenames as a final step.
- Clear stale output files only after successful validation and preparation.
- Publish artwork via a stable output filename and use the configured placeholder for missing artwork.
- Publish additional track information and show/host fields in the required stable files.
- Remove fixed Windows-only test paths and make tests use per-test temporary directories.
- Add directory and file error handling that reports failures rather than silently succeeding.

**Unit tests**
- Test track publication writes now-playing text and stable artwork output.
- Test show publication writes show and hosts text.
- Test missing artwork publishes the placeholder.
- Test unknown item type leaves all existing output unchanged.
- Test concurrent publications do not leave mixed or partially deleted files.
- Test failed write leaves existing output unchanged where atomic replacement can guarantee that.
- Test clearing obsolete files only for the corresponding content type.

**Acceptance criteria**
- Existing output is not destroyed by invalid or failed publication.
- Concurrent/serial publications leave complete, consistent output files.
- Missing artwork is replaced by the configured placeholder.
- Track and show output paths are stable and independent of scene selection.

## 7. Complete content repository persistence

**Goal**
- Improve repository reliability and eliminate silent persistence loss.

**Requirements covered**
- REQ-DATA-001
- REQ-DATA-005
- REQ-CONT-001
- REQ-CONT-006

**Files and projects involved**
- `src/ObsAssistant.Core/Repositories/ContentRepository.cs`
- `src/ObsAssistant.Core/Repositories/IContentRepository.cs`
- `src/ObsAssistant.Persistence/JsonRepository.cs`
- `src/ObsAssistant.Persistence/IRepository.cs`
- `Tests/ObsAssistant.Core.Tests/`

**Implementation tasks**
- Replace broad load catch blocks with deserialization, IO, and encoding-specific error handling.
- Preserve or recover existing JSON atomically on save.
- Log persistence failures with repository context.
- Return an explicit empty-content result or an error result based on the repository contract.
- Add validation for null lists and malformed JSON data.
- Determine whether the two repository implementations are both needed and remove the unnecessary duplicate or consolidate their responsibilities.
- Add tests for missing file, malformed JSON, permission failure, and save/load round trips.

**Unit tests**
- Test missing content file returns an empty list.
- Test malformed JSON does not silently destroy previous data.
- Test valid JSON round-trips all content fields.
- Test write failure is observable to the caller.
- Test save does not leave a truncated JSON file.

**Acceptance criteria**
- Persistence failures are surfaced through logs or exceptions.
- Valid content survives save/load round trips.
- Malformed or unreadable persistence data cannot destroy the previous file.
- The active repository implementation has one clear responsibility.

## 8. Remove the placeholder test and close test gaps

**Goal**
- Establish focused regression coverage across microphone, OBS, publication, UI-independent state, and persistence behavior.

**Requirements covered**
- REQ-OPS-003
- All Must acceptance scenarios from the requirements document

**Files and projects involved**
- `Tests/ObsAssistant.IntegrationTests/UnitTest1.cs`
- `Tests/ObsAssistant.IntegrationTests/Tests/MicServiceTests.cs`
- `Tests/ObsAssistant.Core.Tests/PublicationServiceTests.cs`
- `Tests/ObsAssistant.Core.Tests/`
- `Tests/ObsAssistant.IntegrationTests/ObsAssistant.IntegrationTests.csproj`

**Implementation tasks**
- Remove or replace `UnitTest1`.
- Make UDP integration tests wait on observable state/completions instead of fixed delays where possible.
- Add a test fixture for temporary file cleanup and platform-independent paths.
- Separate fast unit tests from external UDP/OBS integration tests.
- Add OBS protocol test doubles for connection, requests, timeouts, and receive-loop loss.
- Add UI-independent tests for operator controls and scene-command decisions if WinForms test infrastructure is added later.
- Prevent test classes from sharing mutable static directories or listeners.
- Ensure tests do not depend on a real OBS instance or hard-coded `C:\Temp`.

**Unit tests**
- Replace the empty test with at least one concrete behavior test.
- Add the microphone, publication, persistence, and WebSocket tests listed in the preceding steps.
- Add acceptance tests for all core scenarios that can be executed without external hardware.

**Acceptance criteria**
- The test suite contains no placeholder test.
- Critical Must behaviors have direct passing regression tests.
- Tests are deterministic, isolated, and do not require fixed host paths or a running OBS server.

## 9. Configuration and startup validation pass

**Goal**
- Ensure startup and runtime configuration satisfy the documented requirements and fail clearly.

**Requirements covered**
- REQ-OBS-004
- REQ-DATA-002
- REQ-MIC-008
- REQ-OPS-007

**Files and projects involved**
- `src/ObsAssistant.WinForms/Program.cs`
- `src/ObsAssistant.Core/Models/AppConfiguration.cs`
- `src/ObsAssistant.Core/DependencyInjection.cs`
- `src/ObsAssistant.WinForms/appsettings.json`

**Implementation tasks**
- Validate output/source paths, default scene, scene mappings, suppression duration, and listener endpoint.
- Preserve manual scene mappings when OBS scene discovery is unavailable.
- Clarify password storage and authentication configuration.
- Separate binding for `AppConfiguration.Obs` and `Microphone` to avoid mismatched option registrations.
- Verify the host continues to start and permit content editing when OBS is unavailable.
- Add tests for missing, invalid, and unavailable configuration values.

**Unit tests**
- Test invalid UDP address/port and suppression duration.
- Test missing default scene or scene mappings.
- Test missing source/output directory.
- Test startup behavior when OBS cannot be reached.
- Test configuration round-trip for scene mappings and microphone settings.

**Acceptance criteria**
- Invalid configuration is reported at startup.
- Manual scene mappings remain usable without OBS discovery.
- OBS failure does not prevent content editing or file publication.

## Implementation sequence

1. Microphone state machine and tests
2. UDP lifecycle and thread safety
3. OBS WebSocket stale-socket/resource fixes
4. Atomic publication and persistence fixes
5. Application shutdown
6. Missing UI controls
7. Configuration validation
8. Placeholder test replacement and full critical-path coverage

## Cross-cutting verification

- Build `ObsAssistant.slnx`.
- Run `ObsAssistant.Core.Tests`.
- Run `ObsAssistant.IntegrationTests`.
- Run tests repeatedly for UDP timing and suppression-window stability.
- Review remaining findings after implementation to confirm no resource leaks or silent failures remain.
