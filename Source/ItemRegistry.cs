using System;
using System.Collections.Generic;
using UnityEngine;

namespace AccumulationLab
{
    /// <summary>
    /// Registers the three new items in the game's <see cref="ModItemDirectory"/>.
    ///
    /// If an id is already registered (the reference PheromoneAutoRefill mod registers
    /// the perfume id too, and another mod could replace a factory later) we keep the
    /// existing factory and wrap it with <see cref="Decorate"/> so the produced item
    /// always carries this mod's drag callbacks, text and value. All operations are
    /// idempotent and are re-asserted on load / new game.
    /// </summary>
    internal static class ItemRegistry
    {
        private static readonly Dictionary<string, Func<GameItem>> Installed =
            new Dictionary<string, Func<GameItem>>(StringComparer.Ordinal);

        private static ModItemDirectory _directory;

        internal static void Register(ModItemDirectory directory)
        {
            if (directory == null)
            {
                Debug.LogError("[AccumulationLab] Mod item directory is null; the new items cannot be registered.");
                return;
            }

            _directory = directory;
            EnsureAll();
        }

        /// <summary>
        /// Re-applies registration after other mods had a chance to replace a factory.
        /// Safe to call at every load / new-game hook.
        /// </summary>
        internal static void Reassert()
        {
            if (ReferenceEquals(_directory, null))
            {
                return;
            }

            EnsureAll();
        }

        private static void EnsureAll()
        {
            Ensure(ModConstants.PerfumeId, PerfumeAutoRefillItem.Create);
            Ensure(ModConstants.SuperBioreactorId, BioreactorItems.CreateSuper);
            Ensure(ModConstants.SyntheticBioreactorId, BioreactorItems.CreateSynthetic);
        }

        private static void Ensure(string identifier, Func<GameItem> ownFactory)
        {
            if (ReferenceEquals(_directory, null) || _directory.factoryDictionary == null)
            {
                return;
            }

            Func<GameItem> current;
            _directory.factoryDictionary.TryGetValue(identifier, out current);

            Func<GameItem> installed;
            if (Installed.TryGetValue(identifier, out installed) && installed == current)
            {
                return;
            }

            if (current == null)
            {
                if (_directory.Add(identifier, ownFactory))
                {
                    Installed[identifier] = ownFactory;
                    Debug.Log("[AccumulationLab] Registered item '" + identifier + "'.");
                }
                else
                {
                    _directory.Set(identifier, ownFactory);
                    Installed[identifier] = ownFactory;
                    Debug.LogWarning("[AccumulationLab] Registered item '" + identifier
                        + "' via directory.Set (directory.Add was refused).");
                }
                return;
            }

            if (current == ownFactory)
            {
                Installed[identifier] = ownFactory;
                return;
            }

            Func<GameItem> wrapper = () => Decorate(current(), identifier);
            _directory.Set(identifier, wrapper);
            Installed[identifier] = wrapper;
            Debug.LogWarning("[AccumulationLab] Item '" + identifier
                + "' was registered by another mod; kept its factory and wrapped it with this mod's decoration.");
        }

        private static GameItem Decorate(GameItem item, string identifier)
        {
            if (item == null)
            {
                return null;
            }

            ItemCombinations.Attach(item, identifier);
            if (string.Equals(identifier, ModConstants.PerfumeId, StringComparison.Ordinal))
            {
                PerfumeAutoRefillItem.Decorate(item);
            }
            else
            {
                BioreactorItems.Decorate(item, identifier);
            }
            return item;
        }

        internal static void UnregisterAll()
        {
            if (ReferenceEquals(_directory, null))
            {
                return;
            }

            _directory.Remove(ModConstants.PerfumeId);
            _directory.Remove(ModConstants.SuperBioreactorId);
            _directory.Remove(ModConstants.SyntheticBioreactorId);
            Installed.Clear();
            _directory = null;
            Debug.Log("[AccumulationLab] Unregistered the mod items.");
        }

        /// <summary>
        /// Re-applies localized text, sprites and normalised values to items that were
        /// just loaded or just created at the start of a new game.
        /// </summary>
        internal static void RefreshOnLoad()
        {
            EmporiumEntry emporium = EmporiumEntry.Instance;
            if (emporium != null)
            {
                List<GameItem> items = emporium.GetAllItems();
                PerfumeAutoRefillItem.RefreshOnLoad(items);
                BioreactorItems.RefreshOnLoad(items);
            }

            RefreshAllLoadedInstances();
        }

        /// <summary>
        /// The store inventory list does not cover every place an item can live (ship
        /// cargo, expedition bags, windows from another scene). Sweep every live
        /// GameItemElement so mod-sprite items never fall back to the dummy sprite after
        /// a load. The operation is idempotent.
        /// </summary>
        private static void RefreshAllLoadedInstances()
        {
            // GameItemElement is a plain class, so it cannot be enumerated with
            // Resources.FindObjectsOfTypeAll. Every item does own a TreeNodeRender
            // component though (its UI node), and that node points back at the element.
            TreeNodeRender[] nodes = Resources.FindObjectsOfTypeAll<TreeNodeRender>();
            if (nodes == null)
            {
                return;
            }

            for (int i = 0; i < nodes.Length; i++)
            {
                TreeNodeRender node = nodes[i];
                // Unity's overloaded == also treats a destroyed component as null.
                if (node == null)
                {
                    continue;
                }

                GameItemElement element = node.element as GameItemElement;
                if (ReferenceEquals(element, null) || element.IsDestroyed())
                {
                    continue;
                }

                string identifier = element.identifier;
                if (string.Equals(identifier, ModConstants.PerfumeId, StringComparison.Ordinal))
                {
                    PerfumeAutoRefillItem.Decorate(element);
                }
                else if (string.Equals(identifier, ModConstants.SuperBioreactorId, StringComparison.Ordinal)
                    || string.Equals(identifier, ModConstants.SyntheticBioreactorId, StringComparison.Ordinal))
                {
                    BioreactorItems.Decorate(element, identifier);
                }
            }
        }
    }
}
