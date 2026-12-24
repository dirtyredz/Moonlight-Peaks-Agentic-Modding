using System;
using BepInEx;
using Chicken.Utilities;
using UnityEngine;

namespace FormGrant
{
    /// <summary>
    /// Test-only: F10 puts the Cat and Bat form items into the Forms inventory, but only on a save
    /// whose farm name starts with "ZZTEST". Writes no files; the grant persists only if the game
    /// saves that same slot.
    /// </summary>
    [BepInPlugin("com.dirtyredz.moonlightpeaks.test.formgrant", "Form Grant (TEST ONLY)", ModBuildInfo.Version)]
    [BepInProcess("Moonlight Peaks.exe")]
    public sealed class FormGrantPlugin : BaseUnityPlugin
    {
        private const string FarmMarker = "ZZTEST";
        private const KeyCode GrantKey = KeyCode.F10;

        private void Awake() =>
            Logger.LogWarning($"TEST-ONLY plugin loaded: {GrantKey} grants Cat and Bat forms on a '{FarmMarker}' farm. Remove after testing.");

        private void Update()
        {
            if (!UnityEngine.Input.GetKeyDown(GrantKey))
                return;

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

            var summary = Grant<CatToolAsset>("Cat") + ", " + Grant<BatToolAsset>("Bat");
            Logger.LogWarning($"Farm '{farm}': {summary}");
            MonoBehaviourSingleton<PlayerView>.Instance.Shouter.Shout(summary);
        }

        private string Grant<T>(string form) where T : FormToolAsset
        {
            var inventory = MonoBehaviourSingleton<GameInventory>.Instance;
            if (inventory.Forms.ContainsItem(item => item.ToolAddon is T))
                return $"{form} already owned";

            foreach (var item in Asset.GetAll<ItemAsset>())
            {
                if (!(item.ToolAddon is T))
                    continue;

                var added = inventory.AddItem(new ItemEntry(item, 1, ItemQualityLevel.Regular));
                Logger.LogWarning($"AddItem({item.name}) for {form}: {added}");
                return added ? $"{form} granted" : $"{form} FAILED";
            }

            return $"{form} FAILED (no item asset)";
        }
    }
}
