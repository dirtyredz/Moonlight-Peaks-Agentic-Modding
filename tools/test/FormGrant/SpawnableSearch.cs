using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Chicken.Utilities;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace FormGrant
{
    /// <summary>
    /// Finds an item whose world object carries a given interactable. The component sits on the view
    /// prefab or on the addressable visual, so visuals are loaded in batches until one matches.
    /// </summary>
    internal static class SpawnableSearch
    {
        private const int BatchSize = 16;

        private static readonly Dictionary<Type, ItemAsset> Found = new Dictionary<Type, ItemAsset>();

        internal static IEnumerator Find<T>(Action<ItemAsset> done) where T : Component
        {
            if (Found.TryGetValue(typeof(T), out var cached))
            {
                done(cached);
                yield break;
            }

            var candidates = Candidates();
            FormGrantPlugin.Log.LogWarning($"Searching {candidates.Count} world items for {typeof(T).Name}...");

            for (var start = 0; start < candidates.Count; start += BatchSize)
            {
                var batch = candidates.Skip(start).Take(BatchSize).ToList();
                var handles = batch
                    .Select(item => Addressables.LoadAssetAsync<GameObject>(item.GridObjectAddon.VisualAssetReference.RuntimeKey))
                    .ToList();
                foreach (var handle in handles)
                    yield return handle;

                ItemAsset match = null;
                for (var i = 0; i < batch.Count; i++)
                {
                    if (match == null && (Has<T>(batch[i].GetGridObjectViewPrefab()?.gameObject) || Has<T>(handles[i].Result)))
                        match = batch[i];
                    Addressables.Release(handles[i]);
                }

                if (match != null)
                {
                    Found[typeof(T)] = match;
                    done(match);
                    yield break;
                }
            }

            done(null);
        }

        private static bool Has<T>(GameObject root) where T : Component =>
            root != null && root.GetComponentInChildren<T>(true) != null;

        // Foraging-bundle items first, then things that are not crafted (furniture), then the rest.
        private static List<ItemAsset> Candidates()
        {
            var forage = new HashSet<ItemAsset>(Asset.GetAll<ItemBundleAsset>()
                .Where(bundle => bundle.name.IndexOf("forag", StringComparison.OrdinalIgnoreCase) >= 0)
                .SelectMany(bundle => bundle.Items));

            return Asset.GetAll<ItemAsset>()
                .Where(item => item.GridObjectAddon != null
                    && item.GridObjectAddon.VisualAssetReference != null
                    && item.GridObjectAddon.VisualAssetReference.RuntimeKeyIsValid()
                    && item.VegetationAddon == null
                    && item.PathAddon == null
                    && item.GrowableAddon == null)
                .OrderBy(item => forage.Contains(item) ? 0 : item.CraftableAddon == null ? 1 : 2)
                .ThenBy(item => item.name, StringComparer.Ordinal)
                .ToList();
        }
    }
}
