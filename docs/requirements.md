# ObsAssistant Requirements

**Status:** Draft v0.2  
**Scope:** Core content management and OBS control; playlist support is optional.  
**Language:** English

## 1. Purpose and scope

ObsAssistant is a .NET Windows Forms desktop application that supports live radio broadcasts with webcam video using OBS Studio. It supplies text and image files to OBS and controls OBS scenes using the OBS WebSocket API.

Three functional areas:

1. **Content management:** prepare and publish now-playing, show, host, artwork, and billboard content.
2. **OBS control:** select scenes manually, from external events, or from scheduled events.
3. **Optional playlist support:** display and manually follow a broadcast plan; a playlist is **not** needed to operate the application.

**Core principle:** content changes and OBS scene changes are independent operations unless a specific action explicitly requires both.

## 2. Functional requirements

### 2.1 Content management

- **REQ-CONT-001 (Must):** Maintain current now-playing information: artist, title, optional chart/ranking position, and additional information.
- **REQ-CONT-002 (Must):** Publish the currently selected track information through output text files that OBS can read.
- **REQ-CONT-003 (Must):** Store additional track information in **one** output text file.
- **REQ-CONT-004 (Must):** Publish artwork for the selected track to a stable filename in the output directory.
- **REQ-CONT-005 (Must):** If an artwork file is missing, publish a configured placeholder instead.
- **REQ-CONT-006 (Must):** Provide a separate editor window where the operator can edit texts, select an artwork image, and update the output content, independently of any playlist.
- **REQ-CONT-007 (Must):** Maintain show name and host name information in output text files.
- **REQ-CONT-008 (Should):** Generate a text overview of the last 10 to 15 tracks played, including ranking where applicable.
- **REQ-CONT-009 (Must):** When no track is selected, the operator can select a scene designed to show no track information. Scene selection must not require a selected track.
- **REQ-CONT-010 (Must):** Provide a **Now Playing Visible** on/off control. This control selects a configured OBS scene with or without now-playing information; it does **not** clear or alter the underlying track-content files.
- **REQ-CONT-011 (Must):** Switching OBS scenes must not automatically clear or replace current track information, artwork, or additional information.

### 2.2 Billboards and visuals

- **REQ-VIS-001 (Must):** Allow the operator to select a predefined billboard or visual from configured source folders.
- **REQ-VIS-002 (Must):** To show a **fullscreen billboard**, replace the output billboard image **and** request the configured fullscreen-billboard OBS scene.
- **REQ-VIS-003 (Must):** To update a billboard embedded in a **combined scene**, replace only the output billboard image, without changing the OBS scene.
- **REQ-VIS-004 (Should):** Support timer-triggered fullscreen billboards, such as a billboard displayed when a commercial break begins at the top of the hour.
- **REQ-VIS-005 (Must):** Support manual billboard selection, without requiring any playlist.

### 2.3 OBS connection and scene control

- **REQ-OBS-001 (Must):** Communicate with OBS over its WebSocket API.
- **REQ-OBS-002 (Must):** Display OBS connection status using an LED-style indicator.
- **REQ-OBS-003 (Must):** Retrieve the available scene list from OBS when connected (OBS WebSocket 5.x supports `GetSceneList`).
- **REQ-OBS-004 (Must):** Allow manually configured scene names and event-to-scene mappings in JSON, including when scene retrieval is unavailable.
- **REQ-OBS-005 (Must):** Allow manual selection of configured OBS scenes at all times, including without a playlist.
- **REQ-OBS-006 (Must):** Support manually activating a configured default scene.
- **REQ-OBS-007 (Must):** Support events that request configured OBS scenes: manual UI actions, microphone events, scheduled events, and optional playlist events.
- **REQ-OBS-008 (Must):** Scene event priority is **microphone event > user action > scheduled event** when competing actions are processed. This priority applies to event handling, not to a permanent lock on manual scene selection while the microphone remains on.
- **REQ-OBS-009 (Must):** Remember the scene displaced by a microphone-triggered switch so that it can be restored when the microphone is switched off, subject to the open interaction rule in section 7.
- **REQ-OBS-010 (Must):** Selecting an OBS scene alone must not alter the current playlist item or now-playing content.

### 2.4 External microphone event handling

The original input described for microphone state is a UDP listener on `192.168.178.4:7250`, receiving short messages such as `LED1_ON` and `LED1_OFF`. Make endpoint configuration editable; confirm the final accepted message format before implementation.

- **REQ-MIC-001 (Must):** Show microphone on/off state with an LED-style indicator.
- **REQ-MIC-002 (Must):** Allow the operator to enable or disable **microphone-triggered OBS scene switching**.
- **REQ-MIC-003 (Must):** When enabled, the first microphone state change outside a suppression window switches immediately to the OBS scene mapped to that microphone state.
- **REQ-MIC-004 (Must):** Immediately after handling that event, open a suppression window of configured duration, default **2000 ms**.
- **REQ-MIC-005 (Must):** Events received during the suppression window update the latest observed microphone state but do **not** immediately issue OBS scene commands.
- **REQ-MIC-006 (Must):** When the suppression window ends, compare the latest observed microphone state with the last state applied to OBS. If different, switch to the scene corresponding to the latest state; otherwise take no action.
- **REQ-MIC-007 (Must):** Events within an open suppression window do **not** restart or extend that window.
- **REQ-MIC-008 (Must):** Make suppression duration configurable (e.g. `MicrophoneEventSuppressionMs`).
- **REQ-MIC-009 (Must):** When microphone-triggered switching is disabled, microphone events must not request scene switches. The UI may still reflect the physical microphone state.

**Example timing (2000 ms suppression):**

1. At 0 ms: microphone ON arrives. Switch to the configured mic-on scene immediately; open a window until 2000 ms.
2. At 500 ms: microphone OFF arrives. Record OFF; issue no command yet.
3. At 1000 ms: microphone ON arrives. Record ON; issue no command yet.
4. At 2000 ms: last observed state is ON, matching the applied ON state; no further scene change.

If OFF were the latest state at 2000 ms, the application would issue the mic-off scene action then.

### 2.5 Optional playlist support

- **REQ-PLAY-001 (Must):** All core OBS controls, content editing, artwork selection, billboard selection, and microphone/timer event handling must work **without** a playlist.
- **REQ-PLAY-002 (Should):** When playlist data exists, display planned items for the current broadcast hour; highlight the selected item.
- **REQ-PLAY-003 (Should):** Advance through the playlist **manually**, not automatically based on estimated track durations.
- **REQ-PLAY-004 (Should):** Allow operator selection, reordering, and editing of playlist items.
- **REQ-PLAY-005 (Should):** Selecting a **track** updates now-playing text, artwork, and any additional information, but does **not** send an OBS scene-change command.
- **REQ-PLAY-006 (Should):** Selecting an **event** (e.g. overview, news, commercial, billboard) may send a scene-change command to its configured OBS scene.
- **REQ-PLAY-007 (Should):** Deviations from planned track durations or order must not prevent manual scene selection or content editing.

**Out of immediate core scope:** advanced playlist scheduling and the Top 100 playlist generator from the initial concept. These can be specified in separate sections or follow-on milestones.

### 2.6 User interface

- **REQ-UI-001 (Must):** Main window includes LED-style OBS connection and microphone state indicators.
- **REQ-UI-002 (Must):** Main window includes scene selection, default scene, Now Playing Visible, billboard selection, and microphone-trigger enable/disable.
- **REQ-UI-003 (Must):** Provide access to a separate content editor for texts and artwork.
- **REQ-UI-004 (Should):** Provide a current-hour playlist list, with selected item highlighting, if a playlist is loaded.
- **REQ-UI-005 (Should):** Display a clock and current show/host information as available.

## 3. Files and persistence

- **REQ-DATA-001 (Must):** Use JSON files for persistent application data and configuration.
- **REQ-DATA-002 (Must):** Configure source and output directory locations.
- **REQ-DATA-003 (Must):** Keep source artwork, billboards, and other visuals separate from files generated for OBS.
- **REQ-DATA-004 (Must):** Use stable output filenames so OBS sources can point to fixed files.
- **REQ-DATA-005 (Should):** Store lists of shows/hosts, tracks, available visuals, scene mappings, and optional playlists in JSON.

### 3.1 Proposed default directory layout

```text
data/
  source/
    artwork/
    billboards/
    visuals/
  output/
    artwork.jpg
    billboard.jpg
    nowplaying.txt
    additionalinfo.txt
    show.txt
    hosts.txt
    overview.txt
```

This is the agreed **initial layout**; paths are configurable. Exact content formatting and image normalization are not yet specified.

### 3.2 Suggested settings (illustrative)

```json
{
  "Obs": {
    "Host": "localhost",
    "Port": 4455,
    "Scenes": {
      "Default": "Default",
      "MicOn": "Webcam",
      "MicOff": "Default",
      "Billboard": "Billboard",
      "NowPlayingVisible": "NowPlaying",
      "NowPlayingHidden": "NoNowPlaying"
    }
  },
  "Microphone": {
    "EventEnabled": true,
    "ListenerAddress": "192.168.178.4",
    "ListenerPort": 7250,
    "EventSuppressionMs": 2000
  },
  "Data": {
    "SourceDirectory": "data/source",
    "OutputDirectory": "data/output"
  }
}
```

Scene names above are **examples**, not required existing OBS scene names. OBS authentication settings and secure storage are still to be designed.

## 4. Operational priorities and resilience

- **REQ-OPS-001 (Must):** Manual scene and content control remain available in a playlist-free session.
- **REQ-OPS-002 (Should):** Report OBS communication failures without terminating the application; continue permitting content editing and output-file updates.
- **REQ-OPS-003 (Should):** Log significant scene commands, microphone events, scheduled actions, and errors.
- **REQ-OPS-004 (Should):** Validate source files and use the artwork placeholder if a track image is unavailable.

## 5. Core acceptance scenarios

1. **No playlist:** start the application without playlist data; manually select a scene, edit track text, select artwork, and choose a billboard.
2. **Track content only:** select a playlist track; its text/artwork files change and no OBS scene command is sent.
3. **Playlist event:** select a configured news event; its associated scene is requested.
4. **Fullscreen billboard:** select a billboard in fullscreen mode; the shared image updates and OBS is instructed to activate the billboard scene.
5. **Combined billboard:** select a billboard in combined mode; the shared image updates without an OBS scene command.
6. **Missing artwork:** select a track with no matching artwork; the placeholder is published.
7. **Now Playing Visible:** toggle the control; the configured visible/hidden scene is selected but the current track files are unchanged.
8. **Mic immediate:** with event control enabled and no active suppression window, an incoming mic event causes an immediate scene command.
9. **Mic burst:** after an immediate event, several changes occur within the suppression interval; no intermediate scene changes occur, and at expiration only the latest state matters.
10. **Mic disabled:** incoming microphone events do not change OBS scenes.
11. **Independent scene selection:** manually switch scenes while track content is selected; track content stays unchanged.

## 6. Implementation notes (non-binding)

- Keep the content publication logic independent from the OBS scene controller.
- Treat microphone input state, last microphone state applied to OBS, and the last underlying operator-selected scene as distinct state variables.
- OBS WebSocket 5.x provides scene-list retrieval (`GetSceneList`), so auto-discovery should be preferred to manual JSON entry when connected.

## 7. Remaining open questions

These are deliberately **not** silently turned into requirements:

- **OQ-001: Mic-off restoration vs. operator changes.** If the operator manually changes scenes *while the microphone is ON*, should mic-off return to (a) the scene that was active before mic-on, or (b) the latest manually selected scene? The priority rule permits manual changes while mic is on, but this restore-target detail remains unresolved.
- **OQ-002: Mic changes exactly at interval expiration.** Decide how to order an event arriving at the precise suppression-window boundary; use one deterministic rule in implementation.
- **OQ-003: Mic state vs scene state.** When a manual or scheduled scene change occurs during microphone ON, should the next mic-OFF event always restore a scene, or only if the current scene is still the mic-on scene?
- **OQ-004: Content file formats.** Define exact contents of `nowplaying.txt`, `show.txt`, `hosts.txt`, and `overview.txt` (line breaks, encoding, empty values, ranking syntax).
- **OQ-005: Artwork lookup.** Confirm filename convention (previously proposed `Artist - Title.jpg`), supported extensions, and how a manually chosen image is linked to a track.
- **OQ-006: Schedule configuration.** Define how top-of-hour timers, time zone, active days, and billboard durations are configured and how the application returns from a scheduled fullscreen billboard.
- **OQ-007: OBS connection lifecycle.** Define reconnect, start-up behavior, authentication handling, and behavior when configured scene names are missing.
- **OQ-008: Mic signal format.** Confirm whether `LED1_ON` / `LED1_OFF` are the actual messages and whether the existing IP indicates a local bind address or a remote sender to filter.
- **OQ-009: Playlist storage and played-history rules.** Specify only when optional playlist/overview features are implemented.

## 8. Prioritization

**Must (core):** independent content and OBS control, scene discovery/selection, artwork placeholder, content editor, billboards, microphone events with immediate switching and suppression, scene priorities, playlist-free operation, JSON settings, status indicators.

**Should (next milestone):** scheduled billboards, optional manually operated playlist display/editing, played-track overview, logging and robust reconnect handling.

**Could (future):** advanced playlist scheduling and Top 100 import/generation.
