using UnityEngine;

namespace AccumulationLab
{
    /// <summary>
    /// Mod entry point. Stateless on purpose: it only subscribes/unsubscribes game hooks.
    /// No Harmony patches, no file or network access.
    /// </summary>
    public sealed class AccumulationLabMod : IMod
    {
        private bool _hooked;

        public void Init(ModManifest manifest)
        {
            ModSettings.Initialize();
            Hook();
        }

        public void OnEnable()
        {
            Hook();
        }

        public void OnDisable()
        {
            Unhook();
            WineAutoStart.SetEnabled(false);
            WineAutoStart.EndLoad();
            ItemCombinations.DetachAll();
            VanillaItemHooks.Uninstall();
            ItemRegistry.UnregisterAll();
            Debug.Log("[AccumulationLab] Disabled.");
        }

        private void Hook()
        {
            if (_hooked)
            {
                return;
            }

            ModHook.OnModItemDirectoryInit += ItemRegistry.Register;
            ModHook.OnModItemDirectoryInit += VanillaItemHooks.SetHost;
            ModHook.OnGameLoadedInit += OnGameLoadedInit;
            ModHook.OnGameLoadedLate += OnGameLoadedLate;
            ModHook.OnNewGameStarted += OnNewGameStarted;
            _hooked = true;
            WineAutoStart.SetEnabled(true);

            Debug.Log("[AccumulationLab] v" + ModConstants.ModVersion
                + " enabled (waiting for the game scene).");
        }

        private void Unhook()
        {
            if (!_hooked)
            {
                return;
            }

            ModHook.OnModItemDirectoryInit -= ItemRegistry.Register;
            ModHook.OnModItemDirectoryInit -= VanillaItemHooks.SetHost;
            ModHook.OnGameLoadedInit -= OnGameLoadedInit;
            ModHook.OnGameLoadedLate -= OnGameLoadedLate;
            ModHook.OnNewGameStarted -= OnNewGameStarted;
            _hooked = false;
        }

        /// <summary>
        /// Runs before ES3 loads the save, i.e. before the item graph is decoded.
        /// The directories are already awake at this point (LoadGame is called from
        /// EmporiumEntry.Start), so the vanilla factories can be wrapped safely.
        /// </summary>
        private void OnGameLoadedInit()
        {
            WineAutoStart.BeginLoad();
            ItemRegistry.Reassert();
            VanillaItemHooks.Install();
        }

        /// <summary>
        /// Runs after every saved item has been rebuilt. Handles items that were created
        /// before the wrapper existed and normalises older saves.
        /// </summary>
        private void OnGameLoadedLate()
        {
            WineAutoStart.EndLoad();
            ItemRegistry.Reassert();
            VanillaItemHooks.Install();
            ItemCombinations.AttachToExistingItems();
            ItemRegistry.RefreshOnLoad();
        }

        private void OnNewGameStarted(string scenarioId)
        {
            WineAutoStart.EndLoad();
            // Starting items are created before this hook fires, hence the extra sweep.
            ItemRegistry.Reassert();
            VanillaItemHooks.Install();
            ItemCombinations.AttachToExistingItems();
            ItemRegistry.RefreshOnLoad();
        }
    }
}
