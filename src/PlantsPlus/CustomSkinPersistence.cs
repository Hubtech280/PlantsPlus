using System;
using System.Collections.Generic;
using System.IO;
using CustomizeLib.MelonLoader;
using Il2Cpp;
using UnityEngine;

namespace PlantsPlus.Core
{
    // RegisterSkin reads its save as part of GameAPP.LoadResources; our manual
    // templates appear later in NoticeMenu/OnGameInit. Replay only the saved
    // index of a now-published, exact prefab/preview pair, once per plant.
    internal static class CustomSkinPersistence
    {
        private static readonly HashSet<PlantType> checkedKinds = new();

        internal static void RestorePublished(PlantType kind, int index, GameObject prefab, GameObject preview)
        {
            try
            {
                var res = GameAPP.resourcesManager;
                if (res == null || prefab == null || preview == null || index <= 0 ||
                    !res._plantPrefabs.ContainsKey(kind) || !res._plantPreviews.ContainsKey(kind) ||
                    !res.plantSkinDic.ContainsKey(kind)) return;
                var prefabs = res._plantPrefabs[kind];
                var previews = res._plantPreviews[kind];
                if (prefabs.Count != previews.Count || index >= prefabs.Count ||
                    prefabs[index] != prefab || previews[index] != preview) return;
                if (!checkedKinds.Add(kind)) return;
                string path = Path.Combine(Application.persistentDataPath, "Skin", "skin.json");
                if (!SkinChoiceFile.MatchesPublished(path, kind.ToString(), (int)kind, index,
                        prefabs.Count, previews.Count)) return;
                // Match CustomizeLib's own restore transaction: selected prefab,
                // preview and index must agree. Update its custom-active flag
                // because its original SetEnableSkin ran before publication.
                res.SetSkin(kind, index);
                res.plantSkinDic[kind] = index;
                CustomCore.EnableSkin[kind] = true;
                Plugin.Logger.LogInfo("[Skin persistence] Restored " + kind + " slot=" + index +
                    " prefab=" + prefab.name + " preview=" + preview.name);
            }
            catch (Exception ex)
            {
                // Do not change the save file or prevent the ordinary plant
                // system from loading if a choice is stale or malformed.
                Plugin.Logger.LogWarning("[Skin persistence] Could not restore " + kind + ": " + ex.Message);
            }
        }
    }
}
