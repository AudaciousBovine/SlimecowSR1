using System.Collections;
using System.Collections.Generic;
using DLCPackage;
using UnityEngine;

namespace Slimecow.Core.Foundation
{
    // The game's DLC, for our Manage DLC window: one item per content of each pack (as the game lists them), with its
    // translated name / description, icon and picture, whether its pack is owned and installed, and the pack's store
    // page. Wraps the game's DLCDirector, so the window never touches it directly.
    // [CHANGED] 2026-11-29: new (Mistress: remake the Manage DLC window, same functions).
    // [SOURCE] DLCManageUI decompile (Refresh_Coroutine: RegisterPackagesAsync, LoadPackageMetadatas, keys
    //          "m.dlc.<pack>.contents.<item>[.desc]" in the pedia bundle, buttons "b.dlc.installed" / "b.dlc.view_in_store",
    //          "m.dlc.included_in" with the pack's name "m.dlc.<pack>"; OnPackageSelected); PurchaseUI (pedia bundle Xlate).
    // [PERFORMANCE] Items are built once per refresh (a handful). Nothing per frame.

    /// <summary>One DLC item (a content of a pack), as the game's window lists it.</summary>
    public sealed class VanillaDlcItem
    {
        public Id Package;
        public string Name, Description;
        public Sprite Icon, Picture;
        /// <summary>The pack is owned (selectable).</summary>
        public bool Owned;
        /// <summary>The pack is installed ("Installed" instead of "View in Store").</summary>
        public bool Installed;
        /// <summary>"Included in &lt;pack&gt;" when the pack has more than one item, else null.</summary>
        public string IncludedIn;
        /// <summary>The pack's icon (with <see cref="IncludedIn"/>).</summary>
        public Sprite PackageIcon;
    }

    /// <summary>The game's DLC packs.</summary>
    public static class VanillaDlc
    {
        private const string PediaBundle = "pedia";
        private const string ItemKey = "m.dlc.{0}.contents.{1}";
        private const string ItemDescKey = "m.dlc.{0}.contents.{1}.desc";
        private const string PackageKey = "m.dlc.{0}";
        private const string IncludedInKey = "m.dlc.included_in";
        private const string TitleKey = "t.dlc";
        private const string IncludedInFallback = "Included in {0}";
        /// <summary>The "Installed" button text key (ui bundle).</summary>
        public const string InstalledKey = "b.dlc.installed";
        /// <summary>The "View in Store" button text key (ui bundle).</summary>
        public const string ViewInStoreKey = "b.dlc.view_in_store";

        private static DLCDirector Director => SRSingleton<GameContext>.Instance.DLCDirector;

        /// <summary>Asks the platform for the packs' current state (run as a coroutine before <see cref="Items"/>).</summary>
        public static IEnumerator Refresh() => Director.RegisterPackagesAsync();

        /// <summary>The window's title ("Manage DLC"), translated; <paramref name="fallback"/> if missing.</summary>
        public static string Title(string fallback) => Pedia(TitleKey, fallback);

        /// <summary>The window's icon (the game's Manage DLC window), or null.</summary>
        public static Sprite WindowIcon()
        {
            var menu = VanillaMainMenu.Menu();
            var ui = menu != null && menu.manageDLCUI != null ? menu.manageDLCUI.GetComponent<DLCManageUI>() : null;
            return ui != null ? ui.icon : null;
        }

        /// <summary>Every item of every supported pack, in the game's order. Empty if none (never null).</summary>
        public static List<VanillaDlcItem> Items()
        {
            var items = new List<VanillaDlcItem>();
            var director = Director;
            foreach (var package in director.LoadPackageMetadatas())
            {
                if (package == null) continue;
                string id = package.id.ToString().ToLowerInvariant();
                string included = package.contents.Count > 1
                    ? VanillaText.Format(IncludedInKey, IncludedInFallback, Pedia(string.Format(PackageKey, id), package.id.ToString()))
                    : null;
                foreach (var content in package.contents)
                    items.Add(new VanillaDlcItem
                    {
                        Package = package.id,
                        Name = Pedia(string.Format(ItemKey, id, content.id), content.id),
                        Description = Pedia(string.Format(ItemDescKey, id, content.id), ""),
                        Icon = content.image,
                        Picture = content.imageLarge,
                        Owned = director.HasReached(package.id, State.AVAILABLE),
                        Installed = director.HasReached(package.id, State.INSTALLED),
                        IncludedIn = included,
                        PackageIcon = package.icon,
                    });
            }
            return items;
        }

        /// <summary>Opens the pack's store page (the platform's store).</summary>
        public static void ShowInStore(Id package) => Director.ShowPackageInStore(package);

        private static string Pedia(string key, string fallback) => VanillaText.Get(PediaBundle, key, fallback);
    }
}
