using System;
using System.Collections.Generic;
using UnityEngine;

namespace AccumulationLab
{
    /// <summary>
    /// One "drag source onto target" recipe.
    ///
    /// The game resolves item-on-item drops through <see cref="GameItem.Target"/>:
    /// the *target* item's mayItemTargetThisFunc / canItemTargetThisFunc decide whether
    /// the drop is allowed and its onItemTargetThisFunc performs it (last in the chain).
    /// Therefore every recipe is implemented as target-side callbacks keyed by the two
    /// identifiers.
    /// </summary>
    internal sealed class ItemCombination
    {
        internal readonly string SourceItemId;
        internal readonly string TargetItemId;
        internal readonly string OutputItemId;
        internal readonly bool IsPerfume;

        internal ItemCombination(string sourceItemId, string targetItemId, string outputItemId, bool isPerfume)
        {
            SourceItemId = sourceItemId;
            TargetItemId = targetItemId;
            OutputItemId = outputItemId;
            IsPerfume = isPerfume;
        }
    }

    /// <summary>
    /// The eight drag recipes, the target-side callbacks and the attach/detach plumbing
    /// that lets vanilla items participate without a Harmony patch.
    /// </summary>
    internal static class ItemCombinations
    {
        private static readonly ItemCombination[] Combinations =
        {
            // A1: "Source" pheromone perfume -> "Sync" self-refilling neuroactive perfume
            new ItemCombination(
                ModConstants.PheromonePerfumeId,
                ModConstants.SelfRefillingNeuroactivePerfumeId,
                ModConstants.PerfumeId,
                isPerfume: true),

            // A2: "Sync" neuroactive perfume -> "Source" auto-refill perfume
            new ItemCombination(
                ModConstants.NeuroactivePerfumeId,
                ModConstants.PerfumeId,
                ModConstants.SelfRefillingNeuroactivePerfumeId,
                isPerfume: true),

            // B1-a: super yeast -> vanilla bioreactor
            new ItemCombination(
                ModConstants.SuperYeastId,
                ModConstants.VanillaBioreactorId,
                ModConstants.SuperBioreactorId,
                isPerfume: false),

            // B1-b: super yeast -> synthetic bioreactor
            new ItemCombination(
                ModConstants.SuperYeastId,
                ModConstants.SyntheticBioreactorId,
                ModConstants.SuperBioreactorId,
                isPerfume: false),

            // B2-a: synthetic yeast -> vanilla bioreactor
            new ItemCombination(
                ModConstants.SyntheticYeastId,
                ModConstants.VanillaBioreactorId,
                ModConstants.SyntheticBioreactorId,
                isPerfume: false),

            // B2-b: synthetic yeast -> super bioreactor
            new ItemCombination(
                ModConstants.SyntheticYeastId,
                ModConstants.SuperBioreactorId,
                ModConstants.SyntheticBioreactorId,
                isPerfume: false),

            // B3-a: normal yeast -> super bioreactor (downgrade back to the vanilla one)
            new ItemCombination(
                ModConstants.NormalYeastId,
                ModConstants.SuperBioreactorId,
                ModConstants.VanillaBioreactorId,
                isPerfume: false),

            // B3-b: normal yeast -> synthetic bioreactor (downgrade back to the vanilla one)
            new ItemCombination(
                ModConstants.NormalYeastId,
                ModConstants.SyntheticBioreactorId,
                ModConstants.VanillaBioreactorId,
                isPerfume: false)
        };

        private static readonly HashSet<string> TargetItemIds = BuildTargetIds();

        private static readonly HashSet<string> SourceItemIds = BuildSourceIds();

        /// <summary>
        /// Vanilla source items that already carry a "same identifier only" drag rule from
        /// <see cref="UseCountHelper.InitUseCountItem"/>. That rule is consulted by
        /// GameItem.MayTarget/CanTarget and a false there vetoes the whole drop, so these
        /// items need a source-side callback that ORs in our combinations.
        /// </summary>
        private static readonly HashSet<string> SourceHookItemIds = new HashSet<string>(StringComparer.Ordinal)
        {
            ModConstants.PheromonePerfumeId,
            ModConstants.NeuroactivePerfumeId
        };

        private static HashSet<string> BuildTargetIds()
        {
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < Combinations.Length; i++)
            {
                ids.Add(Combinations[i].TargetItemId);
            }
            return ids;
        }

        private static HashSet<string> BuildSourceIds()
        {
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < Combinations.Length; i++)
            {
                ids.Add(Combinations[i].SourceItemId);
            }
            return ids;
        }

        internal static bool IsTargetItem(string identifier)
        {
            return !string.IsNullOrEmpty(identifier) && TargetItemIds.Contains(identifier);
        }

        internal static bool IsSourceItem(string identifier)
        {
            return !string.IsNullOrEmpty(identifier) && SourceItemIds.Contains(identifier);
        }

        internal static bool IsSourceHookItem(string identifier)
        {
            return !string.IsNullOrEmpty(identifier) && SourceHookItemIds.Contains(identifier);
        }

        /// <summary>
        /// Appends the needed callbacks to an item, unless they are already present.
        /// Target items get the "I can be targeted" trio; the two vanilla perfume
        /// sources get the "I may target this" pair so their built-in same-id-only rule
        /// no longer vetoes our recipes. Safe to call more than once for the same item.
        /// </summary>
        internal static GameItem Attach(GameItem item, string identifier)
        {
            if (item == null)
            {
                return item;
            }

            if (IsTargetItem(identifier))
            {
                item.mayItemTargetThisFunc = Combine(item.mayItemTargetThisFunc, MayItemTargetThis);
                item.canItemTargetThisFunc = Combine(item.canItemTargetThisFunc, CanItemTargetThis);
                item.onItemTargetThisFunc = Combine(item.onItemTargetThisFunc, OnItemTargetThis);
            }

            if (IsSourceHookItem(identifier))
            {
                item.mayThisTargetItemFunc = Combine(item.mayThisTargetItemFunc, MayThisTargetItem);
                item.canThisTargetItemFunc = Combine(item.canThisTargetItemFunc, CanThisTargetItem);
            }

            // Auto-brewing is attached here so every factory/refresh path that already
            // calls Attach() (vanilla wrappers, foreign factories, load sweep) gets it.
            WineAutoStart.Attach(item, identifier);
            return item;
        }

        private static bool MayThisTargetItem(GameItem source, GameItem target)
        {
            return Find(source, target) != null;
        }

        private static bool CanThisTargetItem(GameItem source, GameItem target)
        {
            return FindsOwnedPair(source, target);
        }

        private static bool MayItemTargetThis(GameItem source, GameItem target)
        {
            return Find(source, target) != null;
        }

        private static bool CanItemTargetThis(GameItem source, GameItem target)
        {
            return FindsOwnedPair(source, target);
        }

        /// <summary>
        /// Runs last in <see cref="GameItem.Target"/> (all vanilla callbacks already ran),
        /// so consuming both items here cannot starve another behaviour.
        /// </summary>
        private static void OnItemTargetThis(GameItem source, GameItem target)
        {
            try
            {
                Execute(source, target);
            }
            catch (Exception exception)
            {
                Debug.LogError("[AccumulationLab] Drag combination failed: " + exception);
            }
        }

        private static void Execute(GameItem source, GameItem target)
        {
            ItemCombination combination = Find(source, target);
            if (combination == null)
            {
                return;
            }

            if (!FindsOwnedPair(source, target))
            {
                return;
            }

            // Capture the slot's owner before the target is expelled from it.
            GameInventory destination = target.parentInventory;

            GameItem output = DirectoryMaster.Item(combination.OutputItemId);
            if (output == null)
            {
                Debug.LogError("[AccumulationLab] Could not create '" + combination.OutputItemId + "'; the ingredients are kept.");
                return;
            }

            source.Destroy();
            target.Destroy();

            // Prefer the target's own slot; falls back through the store inventories
            // (and never silently deletes the reward unless every inventory is full).
            GraphUtils.EmporiumTryAdd(destination, output);

            if (combination.IsPerfume)
            {
                AudioManager.Instance.Play2("perfume_spray");
            }
            else
            {
                AudioManager.Instance.TryPlayOne("glass_drop", "light_click");
            }

            Debug.Log("[AccumulationLab] Combined '" + combination.SourceItemId + "' + '"
                + combination.TargetItemId + "' -> '" + combination.OutputItemId + "'.");
        }

        private static bool FindsOwnedPair(GameItem source, GameItem target)
        {
            if (Find(source, target) == null)
            {
                return false;
            }
            if (source == null || target == null || ReferenceEquals(source, target))
            {
                return false;
            }
            if (IsDestroyed(source) || IsDestroyed(target))
            {
                return false;
            }
            return GeneralHelper.IsItemOwned(source) && GeneralHelper.IsItemOwned(target);
        }

        private static bool IsDestroyed(GameItem item)
        {
            return item is GameItemElement element && element.IsDestroyed();
        }

        private static ItemCombination Find(GameItem source, GameItem target)
        {
            if (source == null || target == null)
            {
                return null;
            }

            string sourceId = source.identifier;
            string targetId = target.identifier;
            if (string.IsNullOrEmpty(sourceId) || string.IsNullOrEmpty(targetId))
            {
                return null;
            }

            for (int i = 0; i < Combinations.Length; i++)
            {
                ItemCombination combination = Combinations[i];
                if (string.Equals(combination.SourceItemId, sourceId, StringComparison.Ordinal)
                    && string.Equals(combination.TargetItemId, targetId, StringComparison.Ordinal))
                {
                    return combination;
                }
            }
            return null;
        }

        private static Func<GameItem, GameItem, bool> Combine(
            Func<GameItem, GameItem, bool> current,
            Func<GameItem, GameItem, bool> handler)
        {
            if (current != null)
            {
                Delegate[] invocationList = current.GetInvocationList();
                for (int i = 0; i < invocationList.Length; i++)
                {
                    // Delegate.Equals compares target + method without touching
                    // System.Reflection, which keeps the IL free of reflection APIs.
                    if (invocationList[i].Equals(handler))
                    {
                        return current;
                    }
                }
            }

            return (Func<GameItem, GameItem, bool>)Delegate.Combine(current, handler);
        }

        private static Action<GameItem, GameItem> Combine(
            Action<GameItem, GameItem> current,
            Action<GameItem, GameItem> handler)
        {
            if (current != null)
            {
                Delegate[] invocationList = current.GetInvocationList();
                for (int i = 0; i < invocationList.Length; i++)
                {
                    if (invocationList[i].Equals(handler))
                    {
                        return current;
                    }
                }
            }

            return (Action<GameItem, GameItem>)Delegate.Combine(current, handler);
        }

        /// <summary>
        /// Fallback for items created before the factory wrappers were installed
        /// (new-game starting items in particular).
        /// </summary>
        internal static void AttachToExistingItems()
        {
            EmporiumEntry emporium = EmporiumEntry.Instance;
            if (emporium == null)
            {
                return;
            }

            List<GameItem> items = emporium.GetAllItems();
            if (items == null)
            {
                return;
            }

            for (int i = 0; i < items.Count; i++)
            {
                GameItem item = items[i];
                if (item != null)
                {
                    Attach(item, item.identifier);
                }
            }
        }

        /// <summary>
        /// Removes our callbacks from every live store item (used when the mod is disabled).
        /// </summary>
        internal static void DetachAll()
        {
            EmporiumEntry emporium = EmporiumEntry.Instance;
            if (emporium == null)
            {
                return;
            }

            List<GameItem> items = emporium.GetAllItems();
            if (items == null)
            {
                return;
            }

            for (int i = 0; i < items.Count; i++)
            {
                GameItem item = items[i];
                if (item == null)
                {
                    continue;
                }

                item.mayItemTargetThisFunc = Remove(item.mayItemTargetThisFunc, MayItemTargetThis);
                item.canItemTargetThisFunc = Remove(item.canItemTargetThisFunc, CanItemTargetThis);
                item.onItemTargetThisFunc = Remove(item.onItemTargetThisFunc, OnItemTargetThis);
                item.mayThisTargetItemFunc = Remove(item.mayThisTargetItemFunc, MayThisTargetItem);
                item.canThisTargetItemFunc = Remove(item.canThisTargetItemFunc, CanThisTargetItem);
            }
        }

        private static Func<GameItem, GameItem, bool> Remove(
            Func<GameItem, GameItem, bool> current,
            Func<GameItem, GameItem, bool> handler)
        {
            return current == null
                ? null
                : (Func<GameItem, GameItem, bool>)Delegate.Remove(current, handler);
        }

        private static Action<GameItem, GameItem> Remove(
            Action<GameItem, GameItem> current,
            Action<GameItem, GameItem> handler)
        {
            return current == null
                ? null
                : (Action<GameItem, GameItem>)Delegate.Remove(current, handler);
        }
    }
}
