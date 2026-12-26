# Todo

1. Establish OBS Connectivity & Scene Management:
   - Implement the OBS connection indicator (LED-style) and the ability to discover the available scene list from OBS via WebSocket.
   - Enable manual scene selection from the UI, ensuring it can be performed independently of any track or playlist selection.
2. Implement Content Publication & Editor:
   - Build the logic to generate and update the output files (e.g., nowplaying.txt, show.txt, hosts.txt) based on the currently selected content.
   - Create a separate editor window where the operator can manually update these texts and select artwork (including the fallback placeholder logic).
3. Integrate Microphone Event Handling:
   - Implement the UDP listener to receive microphone state changes.
   - Build the state-machine logic for microphone-triggered scene switching, including the immediate switch and the required suppression window (default 2000ms) to prevent rapid "fluttering" of scenes.

