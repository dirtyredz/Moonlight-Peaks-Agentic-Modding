using Chicken.Utilities;
using UnityEngine;

namespace FormGrant
{
    /// <summary>
    /// Places a world object next to the player so that collecting it runs the game's own player
    /// states: a forageable (PlayerPickupState) or a bare-hand harvest node (PlayerHarvestState).
    /// Loose drops are not used: walking over one enters neither state.
    /// </summary>
    internal static class Spawns
    {
        private const float Ahead = 0.8f;
        private const int SearchCells = 10;

        internal static string Place(ItemAsset item)
        {
            var character = MonoBehaviourSingleton<PlayerView>.Instance.Character;
            var target = character.transform.position + character.Rotator.CurrentBodyDirection.normalized * Ahead;
            var grid = MonoBehaviourSingleton<GridSurface>.Instance;
            if (!grid.TryWorldToGridCell(target, out Vector3Int cell))
                return "Spawn FAILED (no grid cell ahead)";

            var addon = item.GridObjectAddon;
            var footprint = GridFootprintPool.Get(addon.GridCells3D, Vector3Int.zero, isMirrored: false, addon.DefaultPlacementRotation);
            Vector2Int position;
            try
            {
                if (!grid.TryFindAvailableTileInSpiral(cell, SearchCells, SearchCells, footprint.Cells, out position,
                        addon.IsPlaceableOnLockedCells, isPlacementOnGridObjectBlockedCellsAllowed: false))
                    return "Spawn FAILED (no free tile)";
            }
            finally
            {
                GridFootprintPool.Release(footprint);
            }

            var view = IGridObjectView.InstantiateNew(new ItemEntry(item), position, addon.DefaultPlacementRotation);
            MonoBehaviourSingleton<NavigationGraph>.Instance.UpdateNavGraph(view.GetWorldBounds());

            var world = GridSurface.TransformCellToWorld(new Vector3(position.x, cell.y, position.y));
            return $"Spawned {item.name}, {Vector3.Distance(character.transform.position, world):F1} units away";
        }
    }
}
