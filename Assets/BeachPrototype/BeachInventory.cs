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

        internal bool TrySpendBench()
        {
            int boards = Count(BeachResource.Planks);
            int rope = Count(BeachResource.Rope);
            if (boards < 3 || rope < 1) return false;
            quantities[BeachResource.Planks] = boards - 3;
            quantities[BeachResource.Rope] = rope - 1;
            QuantityChanged?.Invoke(BeachResource.Planks, boards - 3);
            QuantityChanged?.Invoke(BeachResource.Rope, rope - 1);
            return true;
        }

        internal bool TryRecycle(BeachResource source)
        {
            if (source != BeachResource.PlasticWaste && source != BeachResource.RecycledPlastic
                && source != BeachResource.Glass) return false;
            bool plastic = source == BeachResource.PlasticWaste;
            int remaining = Count(source) - (plastic ? 3 : 2);
            if (remaining < 0) return false;
            quantities[source] = remaining;
            Add(plastic ? BeachResource.RecycledPlastic : BeachResource.Rope, 1);
            QuantityChanged?.Invoke(source, remaining);
            return true;
        }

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
