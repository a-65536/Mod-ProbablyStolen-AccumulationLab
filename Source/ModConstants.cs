namespace AccumulationLab
{
    /// <summary>
    /// Single source of truth for every identifier, number and localization key used by
    /// the mod. The two item ids that are also mod-sprite keys are kept identical on
    /// purpose: the game stores mod sprites under their file name.
    /// </summary>
    internal static class ModConstants
    {
        internal const string ModId = "accumulation_lab";
        internal const string ModName = "\u81ea\u589e\u957f\u5b9e\u9a8c\u5ba4 / Accumulation Lab";
        internal const string ModVersion = "1.0.2";

        // ---------------------------------------------------------------- perfume
        internal const string PerfumeId = "self_refilling_pheromone_perfume";

        // Vanilla items involved in the drag combinations (ids confirmed from the
        // decompiled AmenitiesItemDirectory / WineDirectory).
        internal const string NeuroactivePerfumeId = "neuroactive_perfume";
        internal const string PheromonePerfumeId = "pheromone_perfume";
        internal const string SelfRefillingNeuroactivePerfumeId = "self_refilling_neuroactive_perfume";

        internal const int PerfumeInfluence = 2;       // 1 = neuroactive, 2 = pheromone
        internal const int PerfumeMaxUseCount = 5;
        internal const int PerfumeAutoRefillDays = 3;
        internal const int PerfumeContrabandLevel = 2;
        internal const long PerfumeValue = 1500L;     // fixed; spraying never lowers it
        internal const string PerfumeItemType = "LUXURY_ITEM";
        internal const string Manufacturer = "solana";
        internal const string ImportantTag = "IMPORTANT_TAG";
        internal const string PerfumeSpriteKey = "self_refilling_pheromone_perfume";
        internal const string PerfumeFallbackAtlas = "Items/items_misc";
        internal const string PerfumeFallbackSprite = "eleanor_perfume";

        // ---------------------------------------------------------------- yeast
        internal const string SuperYeastId = "wine_superyeast";       // "超级酵母"
        internal const string SyntheticYeastId = "wine_yeast_red";    // "合成酵母" (illegal yeast)
        internal const string NormalYeastId = "wine_yeast";           // "酵母"
        internal const string VanillaBioreactorId = "wine_yeast_infinite";

        // The requirement text listed the same id for both bioreactor variants; the
        // synthetic one therefore gets a distinct id derived from its display name.
        internal const string SuperBioreactorId = "wine_superyeast_infinite";
        internal const string SyntheticBioreactorId = "wine_yeast_red_infinite";

        internal const string SuperBioreactorSpriteKey = "wine_superyeast_infinite";
        internal const string SyntheticBioreactorSpriteKey = "wine_yeast_red_infinite";
        internal const string BioreactorFallbackAtlas = "Items/items_winemaking";
        internal const string BioreactorFallbackSprite = "yeast_gen";
        internal const string BioreactorItemType = "HOUSEHOLD_GOOD";

        internal const int SuperYeastPower = 4;        // same as wine_superyeast
        internal const int SyntheticYeastPower = 2;    // same as wine_yeast_red
        internal const long SuperBioreactorValue = 300L;
        internal const long SyntheticBioreactorValue = 140L;
        internal const int SyntheticBioreactorContrabandLevel = 2; // mid-level contraband (+70% -> 238)

        internal const string IllegalYeastTag = "WINE_YEAST_ILLEGAL_TAG";

        // ---------------------------------------------------------------- localization
        internal const string LocPerfumeName = "item_self_refilling_pheromone_perfume_name";
        internal const string LocPerfumeDesc = "item_self_refilling_pheromone_perfume_desc";
        internal const string LocPerfumeFlavor = "item_self_refilling_pheromone_perfume_flavor";
        internal const string LocSuperBioreactorName = "item_wine_superyeast_infinite_name";
        internal const string LocSuperBioreactorDesc = "item_wine_superyeast_infinite_desc";
        internal const string LocSuperBioreactorFlavor = "item_wine_superyeast_infinite_flavor";
        internal const string LocSyntheticBioreactorName = "item_wine_yeast_red_infinite_name";
        internal const string LocSyntheticBioreactorDesc = "item_wine_yeast_red_infinite_desc";
        internal const string LocSyntheticBioreactorFlavor = "item_wine_yeast_red_infinite_flavor";

        // Mod settings (ModConfig key + localization keys).
        internal const string OptionAutoStartCheckKey = "autostart_quality_check_enabled";
        internal const string LocAutoStartCheckLabel = "option_autostart_check_label";
        internal const string LocAutoStartCheckTooltip = "option_autostart_check_tooltip";
    }
}
