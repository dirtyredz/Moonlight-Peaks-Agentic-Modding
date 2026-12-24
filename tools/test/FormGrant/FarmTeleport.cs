using Chicken.Utilities;

namespace FormGrant
{
    /// <summary>Moves the player to an outdoor farm plot the way the game's debug map teleport does.</summary>
    internal static class FarmTeleport
    {
        internal static string Go()
        {
            foreach (var room in AddressableLibrary<AssetLibrary>.Instance.PlayerPlots)
            {
                if (!room.RoomType.HasFlag(RoomType.Outside) || !room.FeatureType.HasFlag(RoomFeatureType.AllowBatForm))
                    continue;

                var data = AddressableLibrary<NavigationLibrary>.Instance.GetRoomData(room);
                if (data == null || data.Locations.Count == 0)
                    continue;

                // No room-enter event, so arriving does not start the story scenes tied to it.
                var config = new GameSwitchRoomState.Config(room, fadeToBlack: false, fadeFromBlack: true,
                    dispatchRoomEnterEvent: false, blockDayTimeProgression: true)
                {
                    TeleportPlayer = true,
                    PlayerTargetRoomPosition = data.Locations[0].RoomPosition
                };
                AppGameStateMachine.Instance.GotoState<GameSwitchRoomState>(new object[1] { config });
                return $"Teleporting to {room.name}";
            }

            return "Teleport FAILED (no outdoor farm plot)";
        }
    }
}
