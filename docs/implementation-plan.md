# Implementation Plan: ObsAssistant Finalization

This document outlines the plan to move the ObsAssistant project from a functional prototype to a polished, production-ready tool. The focus is on verification, UI/UX refinement, and code quality.

## Phase 1: UDP Logic Verification
**Goal**: Verify the UDP listener correctly handles microphone state changes and respects the suppression window.
- **Requirements covered**: Microphone Event Handling (UDP Listener, State Machine, Suppression Window).
- **Files and projects involved**: 
    - `ObsAssistant.Core/Services/MicService.cs`
    - `ObsAssistant.WinForms/Form1.cs`
- **Implementation tasks**:
    - Create a standalone UDP mock sender (Python or C#) to simulate microphone state packets.
    - Implement a test suite to send test packets with different IDs.
    - Verify that scene switch commands are correctly generated for valid IDs.
    - Verify that the 2000ms suppression window prevents multiple scene switches for rapid state changes.
- **Unit tests**:
    - `MicServiceTests.Verify_Suppression_Window_Prevents_Rapid_Switching`
    - `MicServiceTests.Verify_ID_Parsing`
- **Acceptance criteria**:
    - Scene changes only occur on IDs defined in `SceneMappings`.
    - Rapid packets within the 2000ms window result in only one scene change.
    - Test script successfully triggers scene changes in a live OBS environment.

## Phase 2: Publication Logic Verification
**Goal**: Verify the output files are generated correctly for different content types and files are managed correctly.
- **Requirements covered**: Content Publication & Editor (File generation, Type-specific logic).
- **Files and projects involved**: 
    - `ObsAssistant.Core/Services/PublicationService.cs`
    - `ObsAssistant.Core/Services/ContentService.cs`
    - `ObsAssistant.WinForms/Form1.cs`
    - `ObsAssistant.WinForms/ContentEditorForm.cs`
- **Implementation tasks**:
    - Script a verification test to run publication for a "Track" item.
    - Script a verification test to run publication for a "Show" item.
    - Verify that `nowplaying.txt` contains correct track data (Artist/Track).
    - Verify that `show.txt` and `hosts.txt` contain correct show data (Show/Host).
    - Verify that files are deleted/cleared before being overwritten.
- **Unit tests**:
    - `PublicationServiceTests.Verify_Track_Publication_Content`
    - `PublicationServiceTests.Verify_Show_Publication_Content`
    - `PublicationServiceTests.Verify_Files_Are_Cleared_Before_Write`
- **Acceptance criteria**:
    - Output files contain the exact expected strings for each content type.
    - No leftover content from previous publications exists in the output files.

## Phase 3: UI Polish & Error Handling
**Goal**: Improve user feedback, visual cues, and robust error handling in the WinForms app.
- **Requirements covered**: UI Integration, Editor.
- **Files and projects involved**: 
    - `ObsAssistant.WinForms/Form1.cs`
    - `ObsAssistant.WinForms/ContentEditorForm.cs`
- **Implementation tasks**:
    - Add a visual connection status indicator (LED-style) to the main window.
    - Add a "Last Published" timestamp/status message to provide immediate feedback.
    - Implement descriptive error messages (e.g., "Permission Denied", "File Path Not Found") in the Content Editor.
    - Ensure all UI-bound async operations are correctly handled to avoid hanging the UI thread.
- **Unit tests**:
    - Integration tests for UI component interactions (using a mock service).
- **Acceptance criteria**:
    - User can see the current OBS connection status.
    - User receives a visual confirmation when an item is successfully published.
    - App handles file system permission errors gracefully without crashing.

## Phase 4: Code Quality & Build Optimization
**Goal**: Resolve build warnings and ensure the codebase follows best practices for production.
- **Requirements covered**: General.
- **Files and projects involved**: 
    - `ObsAssistant.Core`
    - `ObsAssistant.WinForms`
- **Implementation tasks**:
    - Resolve CS8632 (nullable) warnings by ensuring proper `#nullable` context or removing redundant annotations.
    - Resolve CS8602 and CS8604 warnings by providing proper null checks or null-forgiving operators.
    - Address CS4014 (unawaited task) in `Form1.cs` by properly awaiting the publication or handling the task.
    - Perform a final review of Dependency Injection registrations.
- **Unit tests**:
    - Static analysis check (Clean Build).
- **Acceptance criteria**:
    - `dotnet build` produces 0 errors and 0 warnings.
    - All async methods are properly awaited or handled as fire-and-forget with proper error handling.

## Phase 5: Final Documentation & Deployment
**Goal**: Provide clear instructions for end-users and finalize the project repository.
- **Requirements covered**: General.
- **Files and projects involved**: 
    - `docs/todo.md`
    - `docs/README.md`
- **Implementation tasks**:
    - Update `todo.md` to reflect a 100% completed status.
    - Create a comprehensive `README.md` including installation, configuration of `appsettings.json`, and usage instructions.
    - Document the `SceneMappings` and `EventSuppressionMs` parameters clearly.
- **Unit tests**: N/A.
- **Acceptance criteria**:
    - `README.md` is available and contains complete setup instructions.
    - Project repository is clean and well-documented.
