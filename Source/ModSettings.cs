using System;
using UnityEngine;

namespace AccumulationLab
{
    /// <summary>
    /// The mod's own settings page (mod menu -> this mod -> settings), built on the
    /// game's ModConfig system. The single toggle controls the auto-brewing quality
    /// check; values are stored in ModConfigs/accumulation_lab.json by the game.
    /// </summary>
    internal static class ModSettings
    {
        private const string SettingsSection = "自动酿造 / Auto brewing";

        private const string FallbackAutoStartLabel = "启用自动酿造质量检查";

        private const string FallbackAutoStartTooltip =
            "开启时：超级酵母生物反应器只在目标酒质量≥6 时自动开始发酵；合成酵母生物反应器只在质量≤0 或瓶内只有水时自动开始。"
            + "关闭后：放入这两种生物反应器即无条件开始发酵（仍需至少 749ml 水且瓶子未在发酵）。";

        private static ConfigEntry<bool> _autoStartCheck;

        internal static bool AutoStartCheckEnabled
        {
            get { return _autoStartCheck == null || _autoStartCheck.Value; }
        }

        internal static void Initialize()
        {
            if (_autoStartCheck != null)
            {
                return;
            }

            try
            {
                ModConfig config = ModHelper.GetConfig(ModConstants.ModId);
                _autoStartCheck = config.Define(
                    ModConstants.OptionAutoStartCheckKey,
                    true,
                    SettingsSection,
                    () => Localization.Get(ModConstants.LocAutoStartCheckLabel, FallbackAutoStartLabel),
                    () => Localization.Get(ModConstants.LocAutoStartCheckTooltip, FallbackAutoStartTooltip));

                Debug.Log("[AccumulationLab] Auto-brewing check setting registered (enabled="
                    + _autoStartCheck.Value + ").");
            }
            catch (Exception exception)
            {
                Debug.LogError("[AccumulationLab] Could not create the auto-brewing setting; the check stays enabled. "
                    + exception);
            }
        }
    }
}
