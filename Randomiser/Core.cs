using Il2CppSLZ.Marrow.Warehouse;
using MelonLoader;
using HarmonyLib;
using BoneLib.BoneMenu;
using UnityEngine;
using Random = UnityEngine.Random;
using Il2CppSLZ.Marrow.Pool;
using BoneLib;
using System.Collections;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

[assembly: MelonInfo(typeof(Randomiser.Core), "Randomiser", "1.0.0", "freakycheesy", null)]
[assembly: MelonGame("Stress Level Zero", "BONELAB")]

namespace Randomiser {
    public class Core : MelonMod {
        public static MelonPreferences_Entry<bool> Enabled;
        public static List<CrateSpawner> CrateSpawnerList = new();

        public override void OnInitializeMelon() {
            LoggerInstance.Msg($"Initialized and Patched {GetType().FullName}.");
            CreateBoneMenu();
            Hooking.OnLevelLoading += Hooking_OnLevelLoading;
        }

        private void Hooking_OnLevelLoading(LevelInfo obj) {
            CrateSpawnerLists();
        }
        public override void OnSceneWasLoaded(int buildIndex, string sceneName) {
            base.OnSceneWasLoaded(buildIndex, sceneName);
            CrateSpawnerLists();
        }
        private void CrateSpawnerLists() {
            CrateSpawnerList = Resources.FindObjectsOfTypeAll<CrateSpawner>().ToList();
            EditAllCrateSpawners();
        }

        AssetWarehouse warehouse => AssetWarehouse.Instance;
        public void EditAllCrateSpawners() {
            if (!Enabled.Value)
                return;
            if (CrateSpawnerList.Count <= 0)
                return;
            if (!AssetWarehouse.ready)
                return;
            MelonLogger.Msg("Editing All Crates");
            warehouse.GetCrates<SpawnableCrate>();
            foreach (var key in CrateSpawnerList) {
                if (!warehouse.TryGetPallet(new Barcode("SLZ.BONELAB.Content"), out var pallet))
                    return;
                LoggerInstance.Msg(pallet.Barcode.ID);
                var crates = new List<Crate>();

                //var crates = warehouse.GetCrates<SpawnableCrate>()
                for (int i = 0; i < pallet.Crates.Count; i++) {
                    if (pallet.Crates[i].TryCast<SpawnableCrate>())
                        crates.Add(pallet.Crates[i]);
                }
                Crate crate = GenerateCrate(crates);
                MelonLogger.Msg(crate.Barcode.ID);
                key.spawnableCrateReference = new() {
                    _barcode = crate._barcode,
                    Barcode = crate.Barcode,
                };
                key._spawnable.crateRef = new() {
                    _barcode = crate._barcode,
                    Barcode = crate.Barcode,
                };
                key.crateQuery = new() {
                    _barcode = crate.Barcode,
                    Barcode = crate.Barcode,
                };
                key.SetSpawnable();
            }
        }

        private static Crate GenerateCrate(List<Crate> crates) {
            Crate crate = crates[Random.Range(0, crates.Count - 1)];
            if (CheckForBannedKeywords(crate))
                return GenerateCrate(crates);
            return crate;
        }
        public static string[] BANNEDITEMS = ["vfx", "fragment", "cardboard", "-", "avatar", "level"];
        private static bool CheckForBannedKeywords(Crate crate) {
            bool banned = false;
            foreach (var item in BANNEDITEMS) {
                if (crate.Barcode.ID.Contains(item, StringComparison.CurrentCultureIgnoreCase))
                    banned = true;
            }
            return banned;
        }

        private void CreateBoneMenu() {
            HarmonyInstance.PatchAll();
            Enabled = MelonPreferences.CreateCategory("Randomiser").CreateEntry("Enabled", true);
            Page page = Page.Root.CreatePage("Randomiser", Color.green);
            page.CreateBool("Enabled", Color.green, Enabled.Value, (a) => {
                Enabled.Value = a;
                MelonPreferences.Save();
            });
        }
    }
}