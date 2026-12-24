using Chicken.Utilities;

namespace FormGrant
{
    /// <summary>Grants the Cat and Bat form items and switches form the way the game's form wheel does.</summary>
    internal static class Forms
    {
        internal static string Grant() => Grant<CatToolAsset>("Cat") + ", " + Grant<BatToolAsset>("Bat");

        internal static string Cat() => Switch<CatToolAsset>("Cat");

        internal static string Bat() => Switch<BatToolAsset>("Bat");

        internal static string Human()
        {
            MonoBehaviourSingleton<GameInventory>.Instance.TryGrabNone();
            var held = GameInventory.GrabbedItemAsset;
            return held == null ? "Human form" : $"Human FAILED (still holding {held.name})";
        }

        private static string Switch<T>(string form) where T : FormToolAsset
        {
            var item = Find<T>();
            var inventory = MonoBehaviourSingleton<GameInventory>.Instance;
            if (item == null || !inventory.Forms.ContainsItem(entry => entry.ToolAddon is T))
                return $"{form} FAILED (not owned, press F10)";
            if (GameInventory.GrabbedItemAsset == item)
                return $"{form} form already on";

            // Same two steps as PlayerSelectToolState.ConfirmTool.
            GamePersistence.Instance.Player.PreviousGrabbedItemEntry = default(ItemEntry);
            return inventory.TryGrabItem(item) ? $"{form} form on" : $"{form} FAILED (game refused it here)";
        }

        private static string Grant<T>(string form) where T : FormToolAsset
        {
            var inventory = MonoBehaviourSingleton<GameInventory>.Instance;
            if (inventory.Forms.ContainsItem(entry => entry.ToolAddon is T))
                return $"{form} already owned";

            var item = Find<T>();
            if (item == null)
                return $"{form} FAILED (no item asset)";

            return inventory.AddItem(new ItemEntry(item, 1, ItemQualityLevel.Regular))
                ? $"{form} granted"
                : $"{form} FAILED";
        }

        private static ItemAsset Find<T>() where T : FormToolAsset
        {
            foreach (var item in Asset.GetAll<ItemAsset>())
            {
                if (item.ToolAddon is T)
                    return item;
            }

            return null;
        }
    }
}
