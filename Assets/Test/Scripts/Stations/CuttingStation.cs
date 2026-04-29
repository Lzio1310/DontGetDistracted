// CuttingStation.cs
using UnityEngine;

namespace CookingSystem.Core
{
    public class CuttingStation : StationBase
    {
        protected override void Awake()
        {
            base.Awake();
            stationName = "Cutting Station";
        }

        public override void Interact(PlayerInteract player)
        {
            if (player.IsHoldingItem)
                TryPlaceItemFromPlayer(player);
            else if (HasItem)
                TryGiveItemToPlayer(player);
        }

        protected override bool CanAcceptItem(BaseItem item)
        {
            return item is Ingredient;
        }
    }
}
