Hangar Queue 1.1.0 for Nuclear Option
=====================================

Requires BepInEx 5. Tested offline on Nuclear Option 0.35.
Works independently of Loadout Camera and F15-EX.

Installation
------------
1. Close Nuclear Option.
2. Extract the BepInEx folder into the folder containing NuclearOption.exe.
   Merge the folders. The plugin file should be at
   BepInEx\plugins\HangarQueue\HangarQueue.dll
3. Start the game.

Using the waitlist
------------------
When the game allows a reserve request, select your aircraft and loadout and click
"Requisition & Auto Spawn". Keep the selection open. Hangar Queue submits one
normal request, waits for the server to assign the aircraft, then tries to spawn
when your selected base has a suitable hangar. Cancelling stops automatic spawn.
It does not withdraw a request already sent to the server.

This works with normal faction reserves. Aircraft Requisition Plus is optional
on the host for adding missing modded aircraft reserves. Each player who wants
the button needs Hangar Queue locally.

Select your aircraft and loadout, then press Fly as usual. If all suitable
hangars are busy, choose "Join waitlist" below OK. Leave the menu open.
When a compatible hangar becomes available at the selected base, the mod
uses the game's Fly action with your current loadout and fuel level.

Use "Cancel wait" to go back to your loadout before a request is sent.
Leaving the selection also ends the wait. OK still dismisses the original
dialog without joining.

This is a local helper. It checks the availability reported by the game.
In multiplayer, the server decides who can spawn. Multiple players may
see the same opening, and joining grants no reservation or priority.

Uninstall
---------
With the game closed, remove only BepInEx\plugins\HangarQueue.

AI assistance disclosure
------------------------
OpenAI Codex generated the C# code, including the user interface and
Harmony patches, and helped write this README.
