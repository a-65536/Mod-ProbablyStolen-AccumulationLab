using System;
using System.Collections.Generic;
using UnityEngine;

namespace AccumulationLab
{
    /// <summary>
    /// Compatibility layer for the reference "Vanilla Brewing Expansion" mod (3842506016).
    ///
    /// When that mod is enabled and the high-priority option is off, its bioreactor items
    /// (vbe_super_bioreactor / vbe_synth_bioreactor) are preferred: existing items with
    /// this mod's bioreactor ids are replaced with the VBE ones, and this mod's
    /// bioreactor upgrade recipes defer to VBE's own 3-step upgrade.
    ///
    /// When high priority is on, this mod keeps its own items and one-step recipes; the
    /// source-side callbacks are then prepended so they win over VBE's callbacks.
    /// </summary>
    internal static class ModCompatibility
    {
        internal const string VbeModId = "vanilla.brewing.expansion";

        internal const string VbeSuperBioreactorId = "vbe_super_bioreactor";

        internal const string VbeSyntheticBioreactorId = "vbe_synth_bioreactor";

        private static readonly string[] VbeBioreactorIds =
        {
            VbeSuperBioreactorId,
            VbeSyntheticBioreactorId
        };

        internal static bool IsVbeLoaded()
        {
            List<LoadedMod> mods = ModLoader.Mods;
            if (mods == null)
            {
                return false;
            }

            for (int i = 0; i < mods.Count; i++)
            {
                LoadedMod mod = mods[i];
                if (mod == null || mod.Manifest == null)
                {
                    continue;
                }

                if (string.Equals(mod.Manifest.ID, VbeModId, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// True when VBE is installed, the bioreactor feature is enabled and the player
        /// did not opt into this mod's higher-priority implementation.
        /// </summary>
        internal static bool UseVbeBioreactors
        {
            get
            {
                return ModSettings.BioreactorEnabled
                    && !ModSettings.HighPriority
                    && IsVbeLoaded()
                    && DirectoryMaster.Has<GameItem>(VbeSuperBioreactorId);
            }
        }

        internal static bool OwnBioreactorsActive
        {
            get { return ModSettings.BioreactorEnabled && !UseVbeBioreactors; }
        }

        internal static bool IsVbeBioreactor(string identifier)
        {
            if (string.IsNullOrEmpty(identifier))
            {
                return false;
            }

            for (int i = 0; i < VbeBioreactorIds.Length; i++)
            {
                if (string.Equals(identifier, VbeBioreactorIds[i], StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        internal static bool IsOwnBioreactor(string identifier)
        {
            return string.Equals(identifier, ModConstants.SuperBioreactorId, StringComparison.Ordinal)
                || string.Equals(identifier, ModConstants.SyntheticBioreactorId, StringComparison.Ordinal);
        }

        internal static bool IsBioreactorUpgradeOutput(string identifier)
        {
            return string.Equals(identifier, ModConstants.SuperBioreactorId, StringComparison.Ordinal)
                || string.Equals(identifier, ModConstants.SyntheticBioreactorId, StringComparison.Ordinal);
        }

        /// <summary>
        /// A VBE-native update: super/synthetic yeast dropped on the vanilla bioreactor.
        /// In VBE-preferred mode the AL target callback must not veto this pair.
        /// </summary>
        internal static bool IsVbeUpgradePair(GameItem source, GameItem target)
        {
            if (!UseVbeBioreactors || source == null || target == null)
            {
                return false;
            }

            if (!string.Equals(target.identifier, ModConstants.VanillaBioreactorId, StringComparison.Ordinal))
            {
                return false;
            }

            return string.Equals(source.identifier, ModConstants.SuperYeastId, StringComparison.Ordinal)
                || string.Equals(source.identifier, ModConstants.SyntheticYeastId, StringComparison.Ordinal);
        }

        internal static string GetVbeText(string key, string fallback)
        {
            try
            {
                string value = ModHelper.GetLocalized(VbeModId, key);
                if (!string.IsNullOrEmpty(value) && !string.Equals(value, key, StringComparison.Ordinal))
                {
                    return value;
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[AccumulationLab] VBE localization lookup failed for '" + key + "': "
                    + exception.Message);
            }

            return fallback;
        }

        /// <summary>
        /// Applies a VBE item sprite (32x32, explicit 2x2 shape) with a vanilla fallback.
        /// </summary>
        internal static void ApplyVbeSprite(
            GameItem item,
            string spriteKey,
            string fallbackAtlas,
            string fallbackSprite)
        {
            if (item == null)
            {
                return;
            }

            item.useSpriteFromMod = false;
            item.SetSpriteAndShapeFromMod(VbeModId, spriteKey);
            if (!item.useSpriteFromMod)
            {
                Debug.LogWarning("[AccumulationLab] VBE sprite '" + spriteKey
                    + "' is missing; using vanilla sprite '" + fallbackAtlas + "/" + fallbackSprite + "'.");
                item.useSpriteFromMod = false;
                item.SetSpriteAndShape(fallbackAtlas, fallbackSprite);
            }

            // VBE always gives its bioreactors a 2x2 footprint, even if the texture
            // alpha would compute something else.
            item.SetShape(new GridShapeBuilder(2, 2).SetDataFill(1));
        }
    }
}
