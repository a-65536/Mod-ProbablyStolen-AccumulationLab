using System;
using System.Collections.Generic;
using UnityEngine;

namespace AccumulationLab
{
    /// <summary>
    /// Helpers for the mod item sprites loaded by <see cref="ModLoader"/> from
    /// <c>Textures/Items/*.png</c> (key = file name without extension).
    /// </summary>
    internal static class ModSprites
    {
        /// <summary>
        /// Applies the mod sprite and derives the inventory footprint from its alpha.
        /// Falls back to a vanilla sprite when the Textures folder was not installed.
        /// </summary>
        internal static void ApplyAndShape(
            GameItem item,
            string spriteKey,
            string fallbackAtlas,
            string fallbackSprite)
        {
            item.SetSpriteAndShapeFromMod(ModConstants.ModId, spriteKey);
            if (!item.useSpriteFromMod)
            {
                Debug.LogWarning("[AccumulationLab] Mod sprite '" + spriteKey
                    + "' is missing (Textures/Items); using vanilla sprite '"
                    + fallbackAtlas + "/" + fallbackSprite + "' instead.");
                item.SetSpriteAndShape(fallbackAtlas, fallbackSprite);
            }
        }

        /// <summary>
        /// Re-points an already existing item at the mod sprite (or back at the vanilla
        /// sprite when the texture folder is missing). Only the sprite path changes;
        /// the saved shape is kept so the item cannot be ejected from a container.
        /// </summary>
        internal static void Refresh(GameItem item, string spriteKey, string fallbackAtlas, string fallbackSprite)
        {
            if (IsLoaded(spriteKey))
            {
                if (item.useSpriteFromMod
                    && string.Equals(item.spriteAtlasPath, ModConstants.ModId, StringComparison.Ordinal)
                    && string.Equals(item.spritePath, spriteKey, StringComparison.Ordinal))
                {
                    return;
                }

                item.SetSprite(ModConstants.ModId, spriteKey);
                item.useSpriteFromMod = true;
                return;
            }

            if (!string.Equals(item.spriteAtlasPath, fallbackAtlas, StringComparison.Ordinal)
                || !string.Equals(item.spritePath, fallbackSprite, StringComparison.Ordinal))
            {
                item.SetSprite(fallbackAtlas, fallbackSprite);
            }
            item.useSpriteFromMod = false;
        }

        internal static bool IsLoaded(string spriteKey)
        {
            List<LoadedMod> mods = ModLoader.Mods;
            if (mods == null)
            {
                return false;
            }

            for (int i = 0; i < mods.Count; i++)
            {
                LoadedMod mod = mods[i];
                if (mod == null || mod.Manifest == null || mod.Sprites == null)
                {
                    continue;
                }

                if (string.Equals(mod.Manifest.ID, ModConstants.ModId, StringComparison.Ordinal)
                    && mod.Sprites.ContainsKey(spriteKey))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
