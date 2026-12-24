# In-game check list (build-host, computer use)

One 30 min desk lease for ModNook, FormLock (release gate) and the two palettes. Everything else is
lease 2. Test only in a **new** save whose farm name starts with `ZZTEST` (e.g. `ZZTEST1`).

## Rules
- The `dirtyredz` Steam account needs the owner's yes first. Steam Cloud is on for it: turn Cloud
  **off** and back up the saves before launching; at the end restore, hash-verify, then turn Cloud on.
- Launch through the Explorer address bar (Windows Search takes no input):
  `steam://gameproperties/2209900` (Cloud), `steam://rungameid/2209900`, `steam://exit`.
- After closing a Defender toast, click the game window to give it focus.
- Each mod: check `BepInEx\LogOutput.log` for its errors first. Hotkeys below are the build-host `.cfg`
  values on 12-24; re-read the cfg if a key does nothing.

## Before the lease (not counted)
1. Build (game DLLs copied to a gitignored folder):
   `dotnet build tools/test/FormGrant -c Release -p:MoonlightPeaksGamePath=<copy of the game>`
2. Copy `tools/test/FormGrant/bin/Release/netstandard2.1/FormGrant.dll` to
   `G:\SteamLibrary\steamapps\common\Moonlight Peaks\BepInEx\plugins\FormGrant\`.
3. Copy `BepInEx\config` aside. Set FormLock `VerboseLogging = true`, FangtasticPalette `VerboseLogging
   = true`, PurrtasticPalette `VerboseLogging = true`.

## Lease 1 (30 min)

| # | Min | Steps | Pass |
|---|---|---|---|
| Launch | 8 | Back up saves, Cloud off, launch, main menu | LogOutput lists 11 mods + `TEST-ONLY plugin loaded`, no errors |
| New game | 5 | New game, farm name `ZZTEST1`, get through the intro until you can walk and open the pause menu | Player controllable |
| ModNook | 3 | Pause > Mod Nook. Open PurrtasticPalette, set `FurColor = #00C000`. Open Mod Nook's page, change a value, Reset, confirm. Esc back to pause, close | Panel opens, value saves, Reset restores, Esc does not also close pause |
| Grant | 1 | Outdoors, press **F10** | On-screen `Cat granted, Bat granted`; the game's form wheel then offers both |
| FormLock | 5 | Equip Cat (form wheel, game binding). Open inventory, **Drop** a stackable item, walk onto it. Then harvest a bare-hand bush/forageable if one is in reach | **Release gate:** item picked up AND cat form kept AND no stop/snap while walking through it; harvest keeps form. LogOutput shows `Suppressed CharacterMover.StopMove during form pickup` |
| Palettes | 1 | While cat: screenshot fur. Switch to Bat outdoors: screenshot | Cat fur green; bat face orange, white fangs |
| Cleanup | 7 | Exit game and Steam; delete `plugins\FormGrant`; restore the config copy; restore saves, hash-verify; Cloud on; switch Steam back to `seven_goblins`; release the desk | All restored |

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
- **Movement:** the desk `key` tool only taps; there is no click-to-move in the game code. If taps do
  not move the player far enough, FormLock cannot be checked by computer use (needs key hold).
- **Stutter:** screenshots cannot show a brief stop; the log line is the evidence, so a human look is
  still the sure test.
- F10 grant: items go through `GameInventory.AddItem`, but the intro may still block the form wheel.
- Intro length, when the player is first outdoors (Bat needs it), farm-name length limit.
- Whether forageables, a crop, a tree, a chest or tools are reachable right after the intro. Dropping
  an inventory item is the only pickup target that does not depend on the map.
- **Blocked (run of 12-24):** Start Game is hold-to-confirm (F or mouse held 0.6 s) and walking needs
  held keys. Do not take a lease until the desk tools can hold (computer-use `dk-9cb7a34a`).
