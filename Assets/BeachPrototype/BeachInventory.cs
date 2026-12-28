using System;
using System.Collections.Generic;
using UnityEngine;

namespace BeachPrototype
{
    public enum BeachResource
    {
        PlasticWaste = 0,
        Glass = 1,
        MetalScrap = 2,
        PaperWaste = 3,
        RecycledPlastic = 4,
        Rope = 5,
        Planks = 6
    }

    [DisallowMultipleComponent]
    public sealed class BeachInventory : MonoBehaviour
    {
        private readonly Dictionary<BeachResource, int> quantities = new Dictionary<BeachResource, int>();

        public event Action<BeachResource, int> QuantityChanged;

        public int Count(BeachResource resource) => quantities.TryGetValue(resource, out int count) ? count : 0;

        internal static string DisplayName(BeachResource resource) => resource switch
        {
            BeachResource.PlasticWaste => "Пластиковый мусор",
            BeachResource.Glass => "Стеклобой",
            BeachResource.MetalScrap => "Металлолом",
            BeachResource.PaperWaste => "Макулатура",
            BeachResource.RecycledPlastic => "Переработанный пластик",
            BeachResource.Rope => "Верёвка",
            BeachResource.Planks => "Доски",
            _ => resource.ToString()
        };

        public int Add(BeachResource resource, int amount)
        {
            if (amount <= 0)
                throw new ArgumentOutOfRangeException(nameof(amount));
            int total = Count(resource) + amount;
            quantities[resource] = total;
            QuantityChanged?.Invoke(resource, total);
            return total;
        }
    }
}
