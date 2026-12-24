using System;
using System.Collections;
using BepInEx;
using BepInEx.Logging;
using Chicken.Utilities;
using UnityEngine;

namespace FormGrant
{
    /// <summary>
    /// Test-only tap keys for the in-game checks, working only on a save whose farm name starts with
    /// "ZZTEST". Writes no files itself; what it changes persists only if the game saves that slot.
    /// </summary>
    [BepInPlugin("com.dirtyredz.moonlightpeaks.test.formgrant", "Form Grant (TEST ONLY)", ModBuildInfo.Version)]
    [BepInProcess("Moonlight Peaks.exe")]
    public sealed class FormGrantPlugin : BaseUnityPlugin
    {
        private const string FarmMarker = "ZZTEST";

        internal static ManualLogSource Log;

        private bool searching;

        private void Awake()
        {
            Log = Logger;
            Logger.LogWarning($"TEST-ONLY plugin loaded, '{FarmMarker}' farms only: F10 grant forms, F1 cat, F2 bat, " +
                "End human, Home spawn forageable, PageUp spawn harvestable, PageDown go to farm. Remove after testing.");
        }

        private void Update()
        {
            if (UnityEngine.Input.GetKeyDown(KeyCode.F10))
                Run(Forms.Grant);
            else if (UnityEngine.Input.GetKeyDown(KeyCode.F1))
                Run(Forms.Cat);
            else if (UnityEngine.Input.GetKeyDown(KeyCode.F2))
                Run(Forms.Bat);
            else if (UnityEngine.Input.GetKeyDown(KeyCode.End))
                Run(Forms.Human);
            else if (UnityEngine.Input.GetKeyDown(KeyCode.Home))
                Spawn<PickupInteractable>();
            else if (UnityEngine.Input.GetKeyDown(KeyCode.PageUp))
                Spawn<SingleHarvestInteractable>();
            else if (UnityEngine.Input.GetKeyDown(KeyCode.PageDown))
                Run(FarmTeleport.Go);
        }

        private void Spawn<T>() where T : Component
        {
            if (searching)
                return;

            // The guards run before the search starts and again before placing.
            Run(() =>
            {
                searching = true;
                StartCoroutine(SpawnableSearch.Find<T>(item =>
                {
                    searching = false;
                    Run(() => item == null
                        ? $"Spawn FAILED (no item with {typeof(T).Name})"
                        : Spawns.Place(item));
                }));
                return $"Looking for a {typeof(T).Name} item...";
            });
        }

        /// <summary>Runs an action behind the guards and reports its result in the log and on screen.</summary>
        private void Run(Func<string> action)
        {
            if (GamePersistence.Instance == null
                || !MonoBehaviourSingleton<PlayerView>.Exists
                || !MonoBehaviourSingleton<GameInventory>.Exists)
            {
                Logger.LogWarning("Refused: no save is loaded in a room.");
                return;
            }

            var farm = AddressableLibrary<VariableLibrary>.Instance.PlayerFarmName.GetStringValue();
            if (farm == null || !farm.StartsWith(FarmMarker, StringComparison.OrdinalIgnoreCase))
            {
                Logger.LogWarning($"Refused: farm '{farm}' does not start with '{FarmMarker}'.");
                return;
            }

            var player = MonoBehaviourSingleton<PlayerView>.Instance;
            var state = player.StateMachine.CurrentState;
            if (!(state is PlayerDefaultState))
            {
                Logger.LogWarning($"Refused: player is busy ({state?.GetType().Name}); close menus and dialogue first.");
                return;
            }

            var result = action();
            Logger.LogWarning($"Farm '{farm}': {result}");
            player.Shouter.Shout(result);
        }
    }
}
