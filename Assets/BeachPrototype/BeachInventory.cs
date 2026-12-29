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
        Planks = 6,
        Stone = 7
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
            BeachResource.Stone => "Камни",
            _ => resource.ToString()
        };

        public bool HasAxe { get; private set; }

        internal bool TryCraftAxe()
        {
            if (HasAxe || !TrySpend(BeachResource.Stone, 3, BeachResource.Rope, 1)) return false;
            HasAxe = true;
            return true;
        }

        internal bool TrySpend(BeachResource first, int amount, BeachResource second, int extra)
        {
            if (amount < 0 || extra < 0 || first == second) return false;
            int left = Count(first) - amount;
            int rest = Count(second) - extra;
            if (left < 0 || rest < 0) return false;
            quantities[first] = left;
            quantities[second] = rest;
            if (amount > 0) QuantityChanged?.Invoke(first, left);
            if (extra > 0) QuantityChanged?.Invoke(second, rest);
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
