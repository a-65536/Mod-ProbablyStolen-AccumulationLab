using System;
using System.Collections.Generic;
using UnityEngine;

namespace AccumulationLab
{
    /// <summary>
    /// Factories for the two infinite-yeast bioreactor variants.
    ///
    /// They reuse the vanilla "infinite yeast" model: WINE_YEAST_TAG with a power value
    /// plus WINE_YEAST_REUSABLE_TAG, which StartFermentation() sends back to the store
    /// inventory instead of destroying. The synthetic variant additionally carries
    /// WINE_YEAST_ILLEGAL_TAG so fermentation produces counterfeit wine, exactly like
    /// the vanilla "合成酵母" (wine_yeast_red).
    /// </summary>
    internal static class BioreactorItems
    {
        private const string SuperFallbackName = "超级酵母生物反应器";
        private const string SuperFallbackDescription = "超级酵母的无限来源。发酵开始时将返回物品栏，而不会被消耗。";
        private const string SuperFallbackFlavor = "一个能够自我维持并不断重新生长出超级酵母的培养缸。";

        private const string SyntheticFallbackName = "合成酵母生物反应器";
        private const string SyntheticFallbackDescription = "合成酵母的无限来源。发酵开始时将返回物品栏，而不会被消耗。";
        private const string SyntheticFallbackFlavor = "一个能够自我维持并不断合成出类酵母物质的“培养缸”。";

        internal static GameItem CreateSuper()
        {
            return Create(
                ModConstants.SuperBioreactorId,
                ModConstants.SuperBioreactorSpriteKey,
                ModConstants.LocSuperBioreactorName,
                SuperFallbackName,
                ModConstants.LocSuperBioreactorDesc,
                SuperFallbackDescription,
                ModConstants.LocSuperBioreactorFlavor,
                SuperFallbackFlavor,
                ModConstants.SuperBioreactorValue,
                ModConstants.SuperYeastPower,
                illegal: false,
                contrabandLevel: 0);
        }

        internal static GameItem CreateSynthetic()
        {
            return Create(
                ModConstants.SyntheticBioreactorId,
                ModConstants.SyntheticBioreactorSpriteKey,
                ModConstants.LocSyntheticBioreactorName,
                SyntheticFallbackName,
                ModConstants.LocSyntheticBioreactorDesc,
                SyntheticFallbackDescription,
                ModConstants.LocSyntheticBioreactorFlavor,
                SyntheticFallbackFlavor,
                ModConstants.SyntheticBioreactorValue,
                ModConstants.SyntheticYeastPower,
                illegal: true,
                contrabandLevel: ModConstants.SyntheticBioreactorContrabandLevel);
        }

        private static GameItem Create(
            string identifier,
            string spriteKey,
            string nameKey,
            string nameFallback,
            string descriptionKey,
            string descriptionFallback,
            string flavorKey,
            string flavorFallback,
            long value,
            int yeastPower,
            bool illegal,
            int contrabandLevel)
        {
            GameItem item = ItemDirectory.CreateEmptyItem(identifier);

            item.name = Localization.Get(nameKey, nameFallback);
            ModSprites.ApplyAndShape(
                item,
                spriteKey,
                ModConstants.BioreactorFallbackAtlas,
                ModConstants.BioreactorFallbackSprite);

            item.unitValue = value;
            item.shortDescription = Localization.Get(descriptionKey, descriptionFallback);
            item.flavorText = Localization.Get(flavorKey, flavorFallback);

            WineHelper.InitInfiniteYeast(item, yeastPower);
            if (illegal)
            {
                // Vanilla InitIllegalYeast() only adds the tag on top of InitYeast();
                // InitInfiniteYeast() already added the reusable tag, so just add this one.
                item.EnableTag(ModConstants.IllegalYeastTag);
            }
            if (contrabandLevel > 0)
            {
                ContrabandHelper.InitContrabandItem(item, contrabandLevel);
            }
            item.SetGameItemType(ModConstants.BioreactorItemType);

            ItemCombinations.Attach(item, identifier);
            return item;
        }

        /// <summary>
        /// Normalises one of the two bioreactors: localized text, sprite and value.
        /// Used for items loaded from a save and for items produced by a foreign factory.
        /// </summary>
        internal static void Decorate(GameItem item, string identifier)
        {
            if (item == null)
            {
                return;
            }

            if (string.Equals(identifier, ModConstants.SuperBioreactorId, StringComparison.Ordinal))
            {
                ModSprites.Refresh(
                    item,
                    ModConstants.SuperBioreactorSpriteKey,
                    ModConstants.BioreactorFallbackAtlas,
                    ModConstants.BioreactorFallbackSprite);
                item.name = Localization.Get(ModConstants.LocSuperBioreactorName, SuperFallbackName);
                item.shortDescription = Localization.Get(ModConstants.LocSuperBioreactorDesc, SuperFallbackDescription);
                item.flavorText = Localization.Get(ModConstants.LocSuperBioreactorFlavor, SuperFallbackFlavor);
                if (item.unitValue != ModConstants.SuperBioreactorValue)
                {
                    item.unitValue = ModConstants.SuperBioreactorValue;
                }
                WineHelper.InitInfiniteYeast(item, ModConstants.SuperYeastPower);
                ContrabandHelper.RemoveContrabandStatus(item);
                item.SetGameItemType(ModConstants.BioreactorItemType);
            }
            else if (string.Equals(identifier, ModConstants.SyntheticBioreactorId, StringComparison.Ordinal))
            {
                ModSprites.Refresh(
                    item,
                    ModConstants.SyntheticBioreactorSpriteKey,
                    ModConstants.BioreactorFallbackAtlas,
                    ModConstants.BioreactorFallbackSprite);
                item.name = Localization.Get(ModConstants.LocSyntheticBioreactorName, SyntheticFallbackName);
                item.shortDescription = Localization.Get(ModConstants.LocSyntheticBioreactorDesc, SyntheticFallbackDescription);
                item.flavorText = Localization.Get(ModConstants.LocSyntheticBioreactorFlavor, SyntheticFallbackFlavor);
                if (item.unitValue != ModConstants.SyntheticBioreactorValue)
                {
                    item.unitValue = ModConstants.SyntheticBioreactorValue;
                }
                WineHelper.InitInfiniteYeast(item, ModConstants.SyntheticYeastPower);
                item.EnableTag(ModConstants.IllegalYeastTag);
                ContrabandHelper.InitContrabandItem(item, ModConstants.SyntheticBioreactorContrabandLevel);
                item.SetGameItemType(ModConstants.BioreactorItemType);
            }
        }

        internal static void RefreshOnLoad(List<GameItem> items)
        {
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

                if (string.Equals(item.identifier, ModConstants.SuperBioreactorId, StringComparison.Ordinal)
                    || string.Equals(item.identifier, ModConstants.SyntheticBioreactorId, StringComparison.Ordinal))
                {
                    Decorate(item, item.identifier);
                }
            }
        }
    }
}
