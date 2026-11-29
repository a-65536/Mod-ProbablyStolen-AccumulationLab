using System;
using System.Collections.Generic;
using UnityEngine;

namespace AccumulationLab
{
    /// <summary>
    /// Auto-brewing behaviour for the two mod bioreactors. The vanilla
    /// wine_yeast_infinite is deliberately left untouched.
    ///
    /// Both items fire when they are placed into a wine bottle (GameItem.onSlotAddItemFunc
    /// runs after the item has been parented to the bottle's ingredient grid). One frame
    /// later the bottle is evaluated:
    ///   * wine_superyeast_infinite -> start only if the prospective wine score is >= 6
    ///                                 (the "master vintage" threshold);
    ///   * wine_yeast_red_infinite  -> start only if the prospective score is <= 0 or the
    ///                                 bottle has no berries at all (water only).
    /// The quality/empty check can be disabled in the mod settings (ModConfig), in which
    /// case placing either bioreactor starts fermentation unconditionally (water and
    /// container state still have to be valid).
    /// </summary>
    internal static class WineAutoStart
    {
        private const int MasterVintageScore = 6;

        private static bool _loading;

        private static bool _enabled = true;

        internal static void SetEnabled(bool value)
        {
            _enabled = value;
        }

        /// <summary>
        /// Set between OnGameLoadedInit and OnGameLoadedLate. Save decoding can place items
        /// into their real inventories after SaveManager.IsDecoding has already gone back
        /// to false (PlayerStore.DecodeSaveItem moves the decoded children), so a dedicated
        /// load window is required to avoid auto-starting during a load.
        /// </summary>
        internal static void BeginLoad()
        {
            _loading = true;
        }

        internal static void EndLoad()
        {
            _loading = false;
        }

        internal static bool IsAutoStartItem(string identifier)
        {
            return string.Equals(identifier, ModConstants.SuperBioreactorId, StringComparison.Ordinal)
                || string.Equals(identifier, ModConstants.SyntheticBioreactorId, StringComparison.Ordinal);
        }

        /// <summary>
        /// Adds the placement listener to a bioreactor item. Idempotent; safe to call from
        /// every factory/refresh path.
        /// </summary>
        internal static GameItem Attach(GameItem item, string identifier)
        {
            if (item == null || !IsAutoStartItem(identifier))
            {
                return item;
            }

            item.onSlotAddItemFunc = Combine(item.onSlotAddItemFunc, OnSlotAddItem);
            return item;
        }

        private static Action<GameItem, GameInventory, SlotMarker> Combine(
            Action<GameItem, GameInventory, SlotMarker> current,
            Action<GameItem, GameInventory, SlotMarker> handler)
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

            return (Action<GameItem, GameInventory, SlotMarker>)Delegate.Combine(current, handler);
        }

        private static void OnSlotAddItem(GameItem item, GameInventory inventory, SlotMarker slot)
        {
            // Save decoding places every item into its inventory again; never start a
            // fermentation while a save is being reconstructed.
            if (!_enabled || _loading || SaveManager.IsDecoding || item == null || inventory == null)
            {
                return;
            }

            if (PlayerStore.Instance == null)
            {
                return;
            }

            string identifier = item.identifier;
            if (!IsAutoStartItem(identifier))
            {
                return;
            }

            GameItem bottle = GraphUtils.FindParentType<GameItem>(
                inventory,
                candidate => candidate != null && candidate.IsTag("WINE_CONTAINER_TAG"));
            if (bottle == null)
            {
                return;
            }

            // Defer one update: UncheckedAccept() is still running and the bottle's own
            // content bookkeeping should settle before StartFermentation() moves items.
            LetterboxManager.RunNextUpdate(() => TryAutoStart(bottle, identifier));
        }

        private static void TryAutoStart(GameItem bottle, string bioreactorId)
        {
            if (!_enabled || _loading || SaveManager.IsDecoding)
            {
                return;
            }

            if (bottle == null || (bottle is GameItemElement element && element.IsDestroyed()))
            {
                return;
            }

            if (!bottle.IsTag("WINE_CONTAINER_TAG")
                || bottle.GetTagReadonly("WINE_CONTAINER_STATE").GetInt() != 0)
            {
                return;
            }

            if (WaterHelper.GetCurrentCapacityML(bottle) < WineHelper.FERMENTATION_MIN_ML)
            {
                return;
            }

            List<GameItem> children = GraphUtils.FindAllChildrenType<GameItem>(bottle);
            bool bioreactorPresent = false;
            int ingredientCount = 0;
            bool yeastPresent = false;
            int score = bottle.GetTagReadonly("WINE_SCORE_INT").GetInt();

            for (int i = 0; i < children.Count; i++)
            {
                GameItem child = children[i];
                if (child == null)
                {
                    continue;
                }

                if (string.Equals(child.identifier, bioreactorId, StringComparison.Ordinal))
                {
                    bioreactorPresent = true;
                }

                if (child.IsTag("WINE_INGREDIENT_TAG"))
                {
                    int condition = child.GetTagReadonly("BERRY_CONDITION_INT").GetInt();
                    if (condition < 0)
                    {
                        condition++;
                    }
                    score += condition;
                    ingredientCount++;
                }

                if (child.IsTag("WINE_YEAST_TAG"))
                {
                    // StartFermentation() adds +1 for any yeast, not just illegal yeast.
                    yeastPresent = true;
                }
            }

            // The triggering bioreactor might have been removed before the deferred call.
            if (!bioreactorPresent)
            {
                return;
            }

            if (ingredientCount >= 2)
            {
                score++;
            }
            if (yeastPresent)
            {
                score++;
            }
            score += WineHelper.GetWaterQualityScore(bottle);

            bool passes;
            if (!ModSettings.AutoStartCheckEnabled)
            {
                passes = true;
            }
            else if (string.Equals(bioreactorId, ModConstants.SuperBioreactorId, StringComparison.Ordinal))
            {
                passes = score >= MasterVintageScore;
            }
            else
            {
                // Synthetic bioreactor: bad/undrinkable must, or an empty (water-only) bottle.
                passes = score <= 0 || ingredientCount == 0;
            }

            if (!passes)
            {
                return;
            }

            WineHelper.StartFermentation(bottle);
            Debug.Log("[AccumulationLab] Auto-started fermentation in '" + bottle.name
                + "' with '" + bioreactorId + "' (score " + score + ", berries " + ingredientCount + ").");
        }
    }
}
