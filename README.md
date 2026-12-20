# Hangar Queue

**Nuclear Option · Version 1.1.0 · BepInEx 5**

When every suitable hangar is occupied, choose **Join waitlist** under **OK**. You can leave the loadout screen open. As soon as the game reports a suitable opening at your selected base, the plugin tries to spawn with the aircraft, weapons, livery and fuel level you chose.

[**Download HangarQueue.dll**](https://github.com/hangarworkshopmods-maker/Nuclear-Option-HangarQueue/releases/latest/download/HangarQueue.dll) · [Latest published release and ZIP](https://github.com/hangarworkshopmods-maker/Nuclear-Option-HangarQueue/releases/latest) · [All releases](https://github.com/hangarworkshopmods-maker/Nuclear-Option-HangarQueue/releases)

## Requisition & Auto Spawn

When the game allows a reserve request, select your aircraft and loadout and click
"Requisition & Auto Spawn". Keep the selection open. Hangar Queue submits one
normal request, waits for the server to assign the aircraft, then tries to spawn
when your selected base has a suitable hangar. Cancelling stops automatic spawn.
It does not withdraw a request already sent to the server.

This works with normal faction reserves. Aircraft Requisition Plus is optional
on the host for adding missing modded aircraft reserves. Each player who wants
the button needs Hangar Queue locally.

## Join waitlist

1. Choose a base, an aircraft and a loadout. Press **Fly** as usual.
2. If the game reports that all suitable hangars are in use, press **Join waitlist**. **OK** still dismisses the message without joining.
3. Keep the selection screen open. The message changes to **Waiting for a free hangar…** and the loadout behind the dialog is protected against clicks.
4. To change the loadout, select **Cancel wait** before the spawn request goes out. Leaving the selection or switching aircraft or bases also ends the wait.

### What happens when a hangar opens?

The plugin checks the game's local availability information every 0.2 seconds while you wait. It sends no spawn requests as long as all suitable hangars are occupied. Once a bay opens, the plugin invokes the game's normal **Fly** action. The button is disabled while that request is in progress.

### Multiplayer

The server still decides who gets the hangar. There is no reservation, queue position or priority over other players. If another player takes the last bay and the game reports it occupied again, the plugin can resume waiting. If the request is declined while a bay still looks free, check the selection and try again manually.

Once the request has been submitted, it cannot be cancelled from the waitlist.

## Installation

Tested on Windows with Nuclear Option 0.35 and BepInEx 5.4.23.6. This plugin works on its own.

1. Close Nuclear Option. In Steam, right-click the game and choose **Manage → Browse local files** to open the folder containing `NuclearOption.exe`.
2. If you already have BepInEx 5, skip this step. Otherwise install the Windows x64 build of [BepInEx 5](https://github.com/BepInEx/BepInEx/releases) in the game folder, launch the game once and close it.
3. Choose **one** download below.

| Download | Where to put it |
| --- | --- |
| [**Download HangarQueue.dll**](https://github.com/hangarworkshopmods-maker/Nuclear-Option-HangarQueue/releases/latest/download/HangarQueue.dll) | Drop the file directly into `BepInEx\plugins`. |
| [Latest published release and ZIP](https://github.com/hangarworkshopmods-maker/Nuclear-Option-HangarQueue/releases/latest) | Extract the included `BepInEx` folder next to `NuclearOption.exe` and merge the folders. |

**Updating?** Replace the existing `HangarQueue.dll` wherever you installed it. Keep only one copy under `plugins`, including subfolders.

**Restart required.** BepInEx loads this plugin when the game starts. If you copied the DLL while Nuclear Option was running, fully exit the game and launch it again. Check `BepInEx\LogOutput.log` for `Loading [Hangar Queue 1.1.0]` to confirm that the plugin loaded.

### Uninstall

Close the game and remove `HangarQueue.dll` from `BepInEx\plugins` or its `HangarQueue` subfolder.

## Quick check

The new button appears in the **all hangars in use** dialog. A normal spawn with space available follows the usual flow. If the button is missing during a shortage, check the log for **Hangar Queue**.

A wait can end if the base changes hands or the game disables **Fly**. Confirm that you still have access to the aircraft and that your loadout is available and affordable.

The offline test simulated six occupied hangars with an F15-EX. It checked the two dialog buttons, cancellation, switching aircraft and a single automatic spawn with the same base, aircraft, weapons and 68% fuel. A separate local UDP test used two game processes with Hangar Queue on the client and Aircraft Requisition Plus on the host. It simulated occupied hangars and checked the networked spawn after a reserve refill and hangar release. A second test with mission-defined stock and no Aircraft Requisition Plus checked cancellation and the original waitlist. Steam matchmaking was not tested.

## Build from source

Use a Windows PC with PowerShell 7, the 64-bit .NET Framework C# compiler, a local Nuclear Option installation and BepInEx 5. The script references the installed game and BepInEx assemblies directly. It packages only the plugin DLL and the player instructions.

1. Clone this repository. Open PowerShell 7 in the folder containing `build.ps1`.
2. Run the following command, replacing the example path with the folder containing your `NuclearOption.exe`.

```powershell
.\build.ps1 -GamePath 'C:\Program Files (x86)\Steam\steamapps\common\Nuclear Option'
```

3. Find the compiled DLL at `build\HangarQueue.dll` and the installable ZIP at `build\Nuclear-Option-HangarQueue-1.1.0.zip`. The script checks the ZIP contents and compares the packaged DLL with the compiled one. To install your build, follow the installation steps above.

The source is in [src/HangarQueue.cs](src/HangarQueue.cs). The [build script](build.ps1) reads the [player instructions](package/README.txt) from this repository. A missing assembly error usually means the game path or BepInEx installation needs checking.

## Reporting problems

Include the mod version, game version, steps to reproduce the issue and the relevant BepInEx log lines in an issue. Remove personal information from logs before posting.

## AI assistance disclosure

OpenAI Codex generated the C# plugin code, including the waitlist UI, spawn handling and Harmony patches, and helped prepare the build script and documentation.
