# In-game check list (build-host, computer use)

One 30 min desk lease for ModNook, FormLock (release gate) and the two palettes. Everything else is
lease 2. Test only in a **new** save whose farm name starts with `ZZTEST` (e.g. `ZZTEST1`).

## Rules
- The `dirtyredz` Steam account needs the owner's yes first. Steam Cloud is on for it: turn Cloud
  **off** and back up the saves and `remotecache.vdf` before launching. At the end, in this order:
  kill Steam, restore the saves and `remotecache.vdf` (hash-verify), and only then turn Cloud on.
- Launch through the Explorer address bar (Windows Search takes no input):
  `steam://gameproperties/2209900` (Cloud), `steam://rungameid/2209900`, `steam://exit`.
- After closing a Defender toast, click the game window to give it focus.
- Each mod: check `BepInEx\LogOutput.log` for its errors first. Hotkeys below are the build-host `.cfg`
  values on 12-24; re-read the cfg if a key does nothing.

## FormGrant keys
Single taps, only on a `ZZTEST` farm, only while the player is free (no menu or dialogue; otherwise
LogOutput says `Refused: ...`). Every action logs `Farm '<name>': <result>`.

| Key | Does |
|---|---|
| F10 | Grant Cat and Bat form items |
| F1 / F2 / End | Cat form / Bat form / human (the calls the form wheel makes) |
| Home | Forageable just ahead: interact to collect (`PlayerPickupState`) |
| PageUp | Bare-hand harvest node just ahead: interact to collect (`PlayerHarvestState`) |

Interact is **Space**. F opens the inventory, and clicking uses the held form item and can drop the
form.

The first Home or PageUp searches the game's items and can take a while: wait for `Spawned`.
Walking over a loose or dropped item does **not** test FormLock: that pickup never leaves the default
state.

## Before the lease (not counted)
0. To skip the intro, copy the kept `ZZTEST` save (`G:\moonlight-peaks-ci\zztest-save`) into `Saves`
   before launch, and load it instead of starting a new game.
1. Build (game DLLs copied to a gitignored folder):
   `dotnet build tools/test/FormGrant -c Release -p:MoonlightPeaksGamePath=<copy of the game>`
2. Copy `tools/test/FormGrant/bin/Release/netstandard2.1/FormGrant.dll` to
   `G:\SteamLibrary\steamapps\common\Moonlight Peaks\BepInEx\plugins\FormGrant\`.
3. Copy `BepInEx\config` aside. Set FormLock `VerboseLogging = true`, FangtasticPalette `VerboseLogging
   = true`, PurrtasticPalette `VerboseLogging = true`.

## Lease 1 (30 min)

| # | Min | Steps | Pass |
|---|---|---|---|
| Launch | 8 | Back up saves and `remotecache.vdf`, Cloud off, launch, main menu | LogOutput lists 11 mods + `TEST-ONLY plugin loaded`, no errors |
| Load | 5 | Load the copied `ZZTEST` save. Without it: new game, farm name `ZZTEST1`, get through the intro until you can walk and open the pause menu | Player controllable |
| ModNook | 3 | Pause > Mod Nook. Open PurrtasticPalette, set `FurColor` to `#00C000` (colour fields open a picker with RGB sliders). Open Mod Nook's page, change a value, Reset, confirm. Esc back to pause, close | Panel opens, value saves, Reset restores, Esc does not also close pause |
| Grant | 1 | Indoors or out, press **F10**, then **F1** | `Cat granted, Bat granted`, then `Cat form on` (shout and LogOutput) |
| FormLock | 5 | In cat form (F1): **Home**, wait for `Spawned <item>`, face it and tap **Space**. Then **PageUp**, same with the harvest node. Walking case: **Home** again, then hold a movement key and tap **Space** | **Release gate:** both collected, cat form kept (screenshot). LogOutput, after each `Spawned`: forageable shows `Keeping <Cat item> equipped through PlayerPickupState.`; the walking case also shows `Suppressed CharacterMover.StopMove during form pickup.` (a standing pickup does not log it); harvest shows `Keeping <Cat item> equipped through PlayerHarvestState.` Human form, a missing line or a `patch failed` error = FAIL |
| Palettes | 1 | While cat: screenshot fur. **F2**, screenshot. **End** returns to human | Cat fur green; bat face orange, white fangs |
| Cleanup | 7 | Exit game and Steam; delete `plugins\FormGrant`; restore the config copy; kill Steam; restore saves and `remotecache.vdf`, hash-verify; only then Cloud on; switch Steam back to `seven_goblins`; release the desk | All restored |

Total 30. CoffinBreak's pause badge may show while waiting (idle 60 s): note it if seen.

## Lease 2 (not in lease 1), priority order

| Mod | Min | Steps | Pass |
|---|---|---|---|
| PlantPeek | 3 | Needs a planted crop. Set `ExpandKey = F11`, `ExpandTrigger = Toggle`; hover, press F11 | Name, watered state, days left |
| Transplant | 3 | Needs a planted crop. Decorate mode, move it, cancel once; try unwatered ground | Growth kept; soil message |
| ChestLabels | 3 | Needs a chest. Open, pencil button, rename, reopen, hover in world | Header and hover label show the name |
| LastSwing | 3 | Needs a tool and a tree/stump/rock. Hit until it falls | Bar empties on the last hit |
| DeadReckoning | 3 | **F6** pick an NPC; skull follows; open map and Relationships. Then save, reload | Skull, HUD, highlight; no load crash (dk-b1b79905) |
| CoffinBreak | 2 | Set `IdleSeconds = 10`, wait | Badge; clock stops, resumes on input. Pass-out veto not tested |
| Vampscape | - | **Not possible** with the desk tools: needs Left Alt held while scrolling | Load/log only |

Plus launch and cleanup (15 min), so 17 min of checks does not fit: skip to a third lease or drop
the mods whose targets the new game does not have yet. MoonlightTogether: not tested (unpublished).
PlantPeek's Left Alt complaint cannot be reproduced by key taps.

## Not verified without a game run
- Whether F1, F2, End, Home or PageUp also trigger something in the game.
- **Stutter:** screenshots cannot show a brief stop; the log line is the evidence.
- Intro length and farm-name length limit. Start Game needs a held F or mouse; walking needs held keys.
