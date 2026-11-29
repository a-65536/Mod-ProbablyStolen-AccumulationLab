using System;
using UnityEngine;

namespace AccumulationLab
{
    /// <summary>
    /// Thin wrapper around <see cref="ModHelper.GetLocalized"/> that falls back to the
    /// copy compiled into the assembly when the mod's Localization folder is missing.
    /// </summary>
    internal static class Localization
    {
        internal static string Get(string key, string fallback)
        {
            try
            {
                string value = ModHelper.GetLocalized(ModConstants.ModId, key);
                if (!string.IsNullOrEmpty(value) && !string.Equals(value, key, StringComparison.Ordinal))
                {
                    return value;
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[AccumulationLab] Localization lookup failed for '" + key + "': " + exception.Message);
            }

            return fallback;
        }
    }
}
