using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace AccumulationLab
{
    /// <summary>
    /// Makes the *vanilla* item factories attach our target-side drag callbacks.
    ///
    /// Vanilla items cannot be edited directly, but <see cref="Directory{T}.factoryDictionary"/>
    /// is a public dictionary: we store the original factory and install a wrapper that
    /// calls it and then <see cref="ItemCombinations.Attach"/>es the result. Every future
    /// creation path (save decoding, trader stock, loot, machines) therefore gets the
    /// callbacks automatically.
    ///
    /// The bookkeeping is idempotent:
    ///   * if the dictionary still holds our wrapper we skip (no wrapper-of-wrapper),
    ///   * if another mod replaced the factory afterwards we wrap its factory instead,
    ///   * OnDisable restores the original factory when ours is still installed.
    ///
    /// Directory instances are cached by reference (not by instance id) because the game
    /// keeps its directories in a static <see cref="DirectoryMaster"/> list for the whole
    /// application run; the scene components themselves may be destroyed when the player
    /// returns to the main menu, yet their managed factory dictionaries stay in use.
    /// </summary>
    internal static class VanillaItemHooks
    {
        private static readonly string[] VanillaHookItemIds =
        {
            // Target side: these two vanilla items must accept our drags.
            ModConstants.SelfRefillingNeuroactivePerfumeId,
            ModConstants.VanillaBioreactorId,

            // Source side: both carry UseCountHelper's "same identifier only" drag rule,
            // which would otherwise veto the perfume combinations.
            ModConstants.PheromonePerfumeId,
            ModConstants.NeuroactivePerfumeId
        };

        private sealed class ReferenceComparer<T> : IEqualityComparer<T> where T : class
        {
            internal static readonly ReferenceComparer<T> Instance = new ReferenceComparer<T>();

            public bool Equals(T x, T y)
            {
                return ReferenceEquals(x, y);
            }

            public int GetHashCode(T obj)
            {
                return RuntimeHelpers.GetHashCode(obj);
            }
        }

        private static readonly List<ItemDirectory> KnownDirectories = new List<ItemDirectory>();

        private static readonly Dictionary<ItemDirectory, Dictionary<string, Func<GameItem>>> Originals =
            new Dictionary<ItemDirectory, Dictionary<string, Func<GameItem>>>(
                ReferenceComparer<ItemDirectory>.Instance);

        private static readonly Dictionary<ItemDirectory, Dictionary<string, Func<GameItem>>> InstalledWrappers =
            new Dictionary<ItemDirectory, Dictionary<string, Func<GameItem>>>(
                ReferenceComparer<ItemDirectory>.Instance);

        private static GameObject _host;

        internal static void SetHost(ModItemDirectory directory)
        {
            if (directory != null)
            {
                _host = directory.gameObject;
            }

            // Try right away: harmless when the other directories have not finished
            // their Awake yet, the load/new-game hooks will retry.
            Install();
        }

        internal static void Install()
        {
            ItemDirectory[] directories = FindDirectories();
            for (int i = 0; i < directories.Length; i++)
            {
                ItemDirectory directory = directories[i];
                if (ReferenceEquals(directory, null) || directory.factoryDictionary == null)
                {
                    continue;
                }

                Dictionary<string, Func<GameItem>> installed;
                if (!InstalledWrappers.TryGetValue(directory, out installed))
                {
                    installed = new Dictionary<string, Func<GameItem>>(StringComparer.Ordinal);
                    InstalledWrappers[directory] = installed;
                }

                Dictionary<string, Func<GameItem>> originals;
                if (!Originals.TryGetValue(directory, out originals))
                {
                    originals = new Dictionary<string, Func<GameItem>>(StringComparer.Ordinal);
                    Originals[directory] = originals;
                }

                for (int j = 0; j < VanillaHookItemIds.Length; j++)
                {
                    string identifier = VanillaHookItemIds[j];

                    Func<GameItem> original;
                    if (!directory.factoryDictionary.TryGetValue(identifier, out original) || original == null)
                    {
                        continue;
                    }

                    Func<GameItem> wrapper;
                    if (installed.TryGetValue(identifier, out wrapper) && wrapper == original)
                    {
                        continue;
                    }

                    originals[identifier] = original;
                    Func<GameItem> replacement = () => ItemCombinations.Attach(original(), identifier);
                    directory.factoryDictionary[identifier] = replacement;
                    installed[identifier] = replacement;
                    Debug.Log("[AccumulationLab] Installed drag callbacks for vanilla item '" + identifier + "'.");
                }
            }
        }

        internal static void Uninstall()
        {
            foreach (KeyValuePair<ItemDirectory, Dictionary<string, Func<GameItem>>> pair in InstalledWrappers)
            {
                ItemDirectory directory = pair.Key;
                if (ReferenceEquals(directory, null) || directory.factoryDictionary == null)
                {
                    continue;
                }

                Dictionary<string, Func<GameItem>> originals;
                if (!Originals.TryGetValue(directory, out originals))
                {
                    continue;
                }

                foreach (KeyValuePair<string, Func<GameItem>> entry in pair.Value)
                {
                    Func<GameItem> current;
                    Func<GameItem> original;
                    if (directory.factoryDictionary.TryGetValue(entry.Key, out current)
                        && current == entry.Value
                        && originals.TryGetValue(entry.Key, out original))
                    {
                        directory.factoryDictionary[entry.Key] = original;
                    }
                }
            }

            Originals.Clear();
            InstalledWrappers.Clear();
            KnownDirectories.Clear();
            _host = null;
        }

        private static ItemDirectory[] FindDirectories()
        {
            List<ItemDirectory> found = new List<ItemDirectory>(KnownDirectories);

            // Every item directory (including ModItemDirectory) is attached to the
            // DirectoriesInit game object in the store scene.
            if (_host != null)
            {
                ItemDirectory[] components = _host.GetComponents<ItemDirectory>();
                if (components != null)
                {
                    for (int i = 0; i < components.Length; i++)
                    {
                        AddDistinct(found, components[i]);
                    }
                }
            }

            // Fallback / completeness: also pick up directories that live elsewhere
            // (e.g. when the mod was enabled after the scene had loaded).
            ItemDirectory[] all = Resources.FindObjectsOfTypeAll<ItemDirectory>();
            if (all != null)
            {
                for (int i = 0; i < all.Length; i++)
                {
                    AddDistinct(found, all[i]);
                }
            }

            for (int i = 0; i < found.Count; i++)
            {
                ItemDirectory directory = found[i];
                if (ReferenceEquals(directory, null) || directory.factoryDictionary == null)
                {
                    continue;
                }
                if (!ContainsReference(KnownDirectories, directory))
                {
                    KnownDirectories.Add(directory);
                }
            }

            return found.ToArray();
        }

        private static void AddDistinct(List<ItemDirectory> list, ItemDirectory candidate)
        {
            if (ReferenceEquals(candidate, null) || ContainsReference(list, candidate))
            {
                return;
            }
            list.Add(candidate);
        }

        private static bool ContainsReference(List<ItemDirectory> list, ItemDirectory candidate)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (ReferenceEquals(list[i], candidate))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
