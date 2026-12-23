using System;
using UnityEngine;

namespace AccumulationLab
{
    /// <summary>
    /// In-place identity change used by the drag recipes since 1.0.3.
    ///
    /// Instead of destroying source + target and spawning a new item, the target keeps
    /// its object identity (uniqueId, parent inventory, slot) and is rewritten into the
    /// output item. The old identity's tags/features are cleared first, then the output's
    /// factory logic is re-applied on the same item. The source item is destroyed by the
    /// caller afterwards.
    /// </summary>
    internal static class ItemTransforms
    {
        internal static bool Apply(GameItem target, string outputId)
        {
            if (target == null || string.IsNullOrEmpty(outputId))
            {
                return false;
            }

            if (!IsSupported(outputId))
            {
                Debug.LogError("[AccumulationLab] No in-place transform for item '" + outputId + "'.");
                return false;
            }

            ResetIdentity(target, outputId);

            if (string.Equals(outputId, ModConstants.PerfumeId, StringComparison.Ordinal))
            {
                PerfumeAutoRefillItem.Apply(target);
                PerfumeAutoRefillItem.ApplyUseCountState(target);
            }
            else if (string.Equals(outputId, ModConstants.SelfRefillingNeuroactivePerfumeId, StringComparison.Ordinal))
            {
                PerfumeAutoRefillItem.ApplyVanillaSelfRefilling(target);
            }
            else if (string.Equals(outputId, ModConstants.SuperBioreactorId, StringComparison.Ordinal))
            {
                BioreactorItems.ApplySuper(target);
            }
            else if (string.Equals(outputId, ModConstants.SyntheticBioreactorId, StringComparison.Ordinal))
            {
                BioreactorItems.ApplySynthetic(target);
            }
            else if (string.Equals(outputId, ModCompatibility.VbeSuperBioreactorId, StringComparison.Ordinal))
            {
                BioreactorItems.ApplyVbeSuper(target);
            }
            else if (string.Equals(outputId, ModCompatibility.VbeSyntheticBioreactorId, StringComparison.Ordinal))
            {
                BioreactorItems.ApplyVbeSynthetic(target);
            }
            else
            {
                BioreactorItems.ApplyVanilla(target);
            }

            // Re-attach so the transformed target is immediately usable by the next
            // recipe (A2 / B1-b / B2-b / B3) and, for a bioreactor, by auto-brewing.
            ItemCombinations.Attach(target, outputId);

            target.SyncModifiedState();
            target.Validate();
            return true;
        }

        private static bool IsSupported(string outputId)
        {
            return string.Equals(outputId, ModConstants.PerfumeId, StringComparison.Ordinal)
                || string.Equals(outputId, ModConstants.SelfRefillingNeuroactivePerfumeId, StringComparison.Ordinal)
                || string.Equals(outputId, ModConstants.SuperBioreactorId, StringComparison.Ordinal)
                || string.Equals(outputId, ModConstants.SyntheticBioreactorId, StringComparison.Ordinal)
                || string.Equals(outputId, ModConstants.VanillaBioreactorId, StringComparison.Ordinal)
                || string.Equals(outputId, ModCompatibility.VbeSuperBioreactorId, StringComparison.Ordinal)
                || string.Equals(outputId, ModCompatibility.VbeSyntheticBioreactorId, StringComparison.Ordinal);
        }

        /// <summary>
        /// Clears everything that describes the old identity while keeping the parts that
        /// belong to the object itself: uniqueId, parent inventory/slot, unitCount and the
        /// drag callbacks already attached to the target.
        /// </summary>
        private static void ResetIdentity(GameItem item, string outputId)
        {
            // GameItem.IsTag reads modifiedState; also look at state so a target whose
            // modifiedState was not refreshed yet keeps its ownership.
            bool owned = item.IsTag("IS_OWNED_TAG")
                || (item.state != null && item.state.IsTag("IS_OWNED_TAG"));

            if (item.state != null)
            {
                item.state.Clear();
            }
            else
            {
                item.state = new TagSystem();
            }

            if (item.modifiedState != null)
            {
                item.modifiedState.Clear();
            }
            else
            {
                item.modifiedState = new TagSystem();
            }

            if (item.itemTypes != null)
            {
                item.itemTypes.Clear();
            }

            if (item.itemFeatures != null)
            {
                item.itemFeatures.Clear();
            }

            // Match a freshly created item: these are filled by trading/valuation, not
            // by the item definition itself.
            item.unitBaseValue = 0L;
            item.lateUnitValue = 0L;
            item.backupUnitValue = 0L;
            item.longDescription = string.Empty;
            item.customText = string.Empty;

            item.identifier = outputId;
            item.identifierName = TagSystem.StringToDisplayString(outputId);

            // Add the key tag before any validating helper runs. If the target is
            // currently inside a restrictive container (e.g. a wine bottle's ingredient
            // grid), clearing all tags and validating in between could eject it.
            item.state.EnableTag("IS_OWNED_TAG");
            if (!owned)
            {
                item.state.DisableTag("IS_OWNED_TAG");
            }

            if (IsPerfumeOutput(outputId))
            {
                item.state.EnableTag("LUXURY_ITEM");
            }
            else
            {
                item.state.EnableTag("WINE_YEAST_TAG");
            }

            // A stale auto-brew listener would remain active if a mod bioreactor is
            // turned back into the vanilla one; the new identity re-adds it if needed.
            WineAutoStart.Detach(item);
        }

        private static bool IsPerfumeOutput(string outputId)
        {
            return string.Equals(outputId, ModConstants.PerfumeId, StringComparison.Ordinal)
                || string.Equals(outputId, ModConstants.SelfRefillingNeuroactivePerfumeId, StringComparison.Ordinal);
        }
    }
}
