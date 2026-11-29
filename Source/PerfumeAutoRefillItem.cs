using System.Collections.Generic;
using UnityEngine;

namespace AccumulationLab
{
    /// <summary>
    /// Factory for "本源"自动补充费洛蒙香水 — the item carried over from the reference
    /// PheromoneAutoRefill mod, with the flavour text requested for this version.
    /// </summary>
    internal static class PerfumeAutoRefillItem
    {
        private const string FallbackName = "“本源”自动补充费洛蒙香水";

        private const string FallbackDescription =
            "使用后，与当前顾客的交易收益将提升25%。你同时只能获得一种香水效果的增益。会自动补充。";

        private const string FallbackFlavor =
            "“本源”香水的高端版本。瓶盖里的“同步”香水储液仓会自发地嬗变为调制信息素。";

        internal static GameItem Create()
        {
            GameItem item = ItemDirectory.CreateEmptyItem(ModConstants.PerfumeId);

            item.name = Localization.Get(ModConstants.LocPerfumeName, FallbackName);
            ModSprites.ApplyAndShape(
                item,
                ModConstants.PerfumeSpriteKey,
                ModConstants.PerfumeFallbackAtlas,
                ModConstants.PerfumeFallbackSprite);

            // Same order as the vanilla PheromonePerfume(): contraband first, then the
            // value / type / manufacturer, so the contraband tooltip lines up.
            ContrabandHelper.InitContrabandItem(item, ModConstants.PerfumeContrabandLevel);
            item.SetValue(ModConstants.PerfumeValue);
            item.SetGameItemType(ModConstants.PerfumeItemType);
            item.EnableManufacturer(ModConstants.Manufacturer);
            item.shortDescription = Localization.Get(ModConstants.LocPerfumeDesc, FallbackDescription);
            item.flavorText = Localization.Get(ModConstants.LocPerfumeFlavor, FallbackFlavor);

            AudioHelper.InitGlass(item);
            InitPheromoneSpray(item);

            // Story-item protection requested for this version: the item can no longer
            // be picked by random theft / repo events (GeneralHelper.IsEligibleForRepo).
            item.EnableTag(ModConstants.ImportantTag);

            // No useAutoValue: the price stays fixed at 1500 and only the remaining use
            // count changes. destroyOnEmpty must be false so the refill can work.
            UseCountHelper.InitUseCountItem(
                item,
                ModConstants.PerfumeMaxUseCount,
                transferable: true,
                destroyOnEmpty: false);
            UseCountHelper.InitAutoRefill(item, ModConstants.PerfumeAutoRefillDays);

            ItemCombinations.Attach(item, ModConstants.PerfumeId);
            return item;
        }

        /// <summary>
        /// Same activation rules as the vanilla pheromone perfume, with the additional
        /// UseCountHelper.CanUse guard required by non-destructive use-count items.
        /// </summary>
        private static void InitPheromoneSpray(GameItem item)
        {
            item.canActivateSlotItemFunc = delegate (GameItem source, GameInventory inventory, SlotMarker marker)
            {
                if (!GeneralHelper.IsItemOwned(source))
                {
                    return false;
                }

                if (PlayerStore.Instance == null || PlayerStore.Instance.currentClientInstance == null)
                {
                    return false;
                }

                return PlayerStore.Instance.currentClientInstance.GetClientBlueprint().perfumeInfluence
                        != ModConstants.PerfumeInfluence
                    && UseCountHelper.CanUse(source);
            };

            item.mayActivateSlotItemFunc = delegate (GameItem source, GameInventory inventory, SlotMarker marker)
            {
                if (!GeneralHelper.IsItemOwned(source))
                {
                    return false;
                }

                if (PlayerStore.Instance == null || PlayerStore.Instance.currentClientInstance == null)
                {
                    return false;
                }

                return PlayerStore.Instance.currentClientInstance.GetClientBlueprint().perfumeInfluence
                    != ModConstants.PerfumeInfluence;
            };

            item.onActivateSlotItemFunc = delegate (GameItem current, GameInventory inventory, SlotMarker marker)
            {
                if (PlayerStore.Instance == null || PlayerStore.Instance.currentClientInstance == null)
                {
                    return;
                }

                if (!UseCountHelper.CanUse(current))
                {
                    return;
                }

                UseCountHelper.Use(current);
                PlayerStore.Instance.currentClientInstance.GetClientBlueprint().perfumeInfluence =
                    ModConstants.PerfumeInfluence;
                PlayerStore.Instance.RefreshCounterItem();
                AudioManager.Instance.Play2("perfume_spray");
            };
        }

        /// <summary>
        /// Normalises an item: current flavour text, fixed price, important tag and
        /// (when the Textures folder is installed) the mod sprite. Used for items that
        /// already exist in a save and for items produced by a foreign factory.
        /// </summary>
        internal static void Decorate(GameItem item)
        {
            if (item == null)
            {
                return;
            }

            ModSprites.Refresh(
                item,
                ModConstants.PerfumeSpriteKey,
                ModConstants.PerfumeFallbackAtlas,
                ModConstants.PerfumeFallbackSprite);

            item.name = Localization.Get(ModConstants.LocPerfumeName, FallbackName);
            item.shortDescription = Localization.Get(ModConstants.LocPerfumeDesc, FallbackDescription);
            item.flavorText = Localization.Get(ModConstants.LocPerfumeFlavor, FallbackFlavor);

            if (!item.IsTag(ModConstants.ImportantTag))
            {
                item.EnableTag(ModConstants.ImportantTag);
            }

            if (item.unitValue != ModConstants.PerfumeValue)
            {
                item.unitValue = ModConstants.PerfumeValue;
            }

            if (item.IsTag("USE_COUNT_AUTO_VALUE_BOOL"))
            {
                item.DisableTag("USE_COUNT_AUTO_VALUE_BOOL");
            }
        }

        /// <summary>
        /// Applies <see cref="Decorate"/> to every existing instance of the item.
        /// </summary>
        internal static void RefreshOnLoad(List<GameItem> items)
        {
            if (items == null)
            {
                return;
            }

            for (int i = 0; i < items.Count; i++)
            {
                GameItem item = items[i];
                if (item != null
                    && string.Equals(item.identifier, ModConstants.PerfumeId, System.StringComparison.Ordinal))
                {
                    Decorate(item);
                }
            }
        }
    }
}
