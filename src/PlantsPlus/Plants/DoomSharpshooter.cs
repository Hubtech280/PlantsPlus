using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using PlantsPlus.Core;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace PlantsPlus.Plants;

internal static class DoomSharpshooterBootstrap
{
    internal const int Id = 72104;
    internal static PlantType Kind => (PlantType)Id;
    internal static bool Registered { get; private set; }

    private static Sprite? projectile;
    private static bool loggedShot, loggedIrradiation, loggedBlast;
    private static readonly Queue<Impact> blasts = new();
    private readonly record struct Impact(Board Board, int Row, float X);

    internal static void OnStart()
    {
        if (Enum.IsDefined(typeof(PlantType), Id) || CustomCore.CustomPlantTypes.Contains(Kind))
            throw new InvalidOperationException("Doom Sharpshooter ID collision.");
        var assembly = Assembly.GetExecutingAssembly();
        var bundle = CustomCore.GetAssetBundle(assembly, "PlantsPlus.Resources.AssetBundles.doom_sharpshooter");
        var prefab = bundle?.GetAsset<GameObject>("SpruceShooterPrefab");
        var preview = bundle?.GetAsset<GameObject>("SpruceShooterPreview");
        if (prefab == null || preview == null) throw new InvalidOperationException("Doom prefab/preview absent.");

        using var stream = assembly.GetManifestResourceStream("PlantsPlus.Resources.Sprites.doom_sharpshooter_projectile.png")
            ?? throw new InvalidOperationException("Doom projectile sprite absent.");
        using var bytes = new MemoryStream();
        stream.CopyTo(bytes);
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!ImageConversion.LoadImage(tex, bytes.ToArray(), false))
            throw new InvalidOperationException("Doom projectile sprite could not be decoded.");
        tex.name = "Doom Sharpshooter projectile";
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        projectile = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f), 100f);
        projectile.name = "doom_zi_dan";

        prefab.transform.localPosition = Vector3.zero;
        prefab.transform.localRotation = Quaternion.identity;
        V11PlantsBootstrap.IsolateAnimationClips(bundle!, prefab, "Doom Sharpshooter", "idle", "shoot");
        CustomCore.RegisterCustomPlant<SpruceShooter, DoomSharpshooter>(
            Id, prefab, preview, new List<(int, int)>
            {
                ((int)PlantType.DoomShroom, (int)PlantType.SpruceShooter),
                ((int)PlantType.SpruceShooter, (int)PlantType.DoomShroom)
            }, 1.5f, 0f, 20, 300, 7.5f, 125);
        var entry = AlmanacContent.ForCurrentLanguage(AlmanacContent.DoomSharpshooter);
        CustomCore.AddPlantAlmanacStrings(Kind, entry.Name, entry.Info, entry.Introduce, 125);
        Registered = true;
        Plugin.Logger.LogInfo("[Doom Sharpshooter] Authored prefab and native-resolution projectile registered.");
    }

    internal static void OnGameInit()
    {
        if (!Registered) return;
        CoreEnums.baiscPlants?.Remove(Kind);
        TypeData.SpecialCardPlants?.Remove(Kind);
        var prefabs = GameAPP.resourcesManager?.plantPrefabs;
        if (prefabs == null || !prefabs.ContainsKey(Kind)) return;
        var prefab = prefabs[Kind];
        var shooter = prefab.GetComponent<SpruceShooter>();
        if (shooter != null) V11PlantsBootstrap.EnsureShooterRuntimeReferences(shooter, "Doom Sharpshooter");
        V11PlantsBootstrap.ApplyNativeShooterControllerWithLocalClips(prefab, "Doom Sharpshooter", PlantType.SpruceShooter);
    }

    [HarmonyPatch(typeof(SpruceShooter), nameof(SpruceShooter.Shoot1))]
    [HarmonyPostfix]
    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    private static void ConfigureShot(SpruceShooter __instance, Bullet __result)
    {
        if (__instance == null || __instance.thePlantType != Kind || __result == null || projectile == null)
            return;
        __result.from = __instance;
        __result.fromType = Kind;
        foreach (var renderer in __result.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (renderer == null || renderer.gameObject.name != "Sprite") continue;
            renderer.sprite = projectile;
            if (!loggedShot)
            {
                loggedShot = true;
                Plugin.Logger.LogInfo("[Doom Sharpshooter] Native Spruce shot with authored Doom sprite; Shadow untouched.");
            }
            break;
        }
    }

    [HarmonyPatch(typeof(Bullet_spruce), nameof(Bullet_spruce.HitZombie))]
    [HarmonyPrefix]
    private static void BeforeHit(Bullet_spruce __instance, Zombie __0, out Impact? __state)
    {
        __state = null;
        if (__instance == null || __0 == null || !__0.Alive ||
            (__instance.fromType != Kind && (__instance.from == null || __instance.from.thePlantType != Kind)))
            return;
        var board = Board.Instance;
        if (board != null) __state = new(board, __0.theZombieRow, __0.transform.position.x);
    }

    [HarmonyPatch(typeof(Bullet_spruce), nameof(Bullet_spruce.HitZombie))]
    [HarmonyPostfix]
    private static void AfterHit(Zombie __0, Impact? __state)
    {
        if (__state is not Impact impact) return;
        if (__0 != null && __0.Alive)
        {
            // Native Ember has no caller-controlled duration.
            bool applied = EffectManager.SetEffect(__0, EffectType.Ember);
            if (applied && !loggedIrradiation)
            {
                loggedIrradiation = true;
                Plugin.Logger.LogInfo("[Doom Sharpshooter] Piercing hit irradiated the struck zombie.");
            }
        }
        // Capture at contact so a lethal shot still has its 15% chance,
        // and a moving zombie cannot shift the explosion to another lane.
        if (DoomSharpshooterRules.ShouldExplode(UnityEngine.Random.value)) blasts.Enqueue(impact);
    }

    [HarmonyPatch(typeof(Board), "Update")]
    [HarmonyPostfix]
    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    private static void FlushBlasts(Board __instance)
    {
        if (blasts.Count == 0) return;
        var action = __instance.boardAction;
        for (int n = blasts.Count; n > 0; n--)
        {
            var hit = blasts.Dequeue();
            if (hit.Board == null || hit.Board != __instance || action == null ||
                hit.Row < 0 || hit.Row >= __instance.rowNum)
                continue;
            var point = new Vector2(hit.X, Lawnf.GetBoxYFromRow(hit.Row));
            int column = Mathf.Clamp(Lawnf.GetColumnFromX(hit.X), 0, __instance.columnNum - 1);
            action.SetDoom(column, hit.Row, false, point, DoomSharpshooterRules.DoomDamage, null, true, Kind);
            if (!loggedBlast)
            {
                loggedBlast = true;
                Plugin.Logger.LogInfo($"[Doom Sharpshooter] Native Doom burst at zombie contact: row {hit.Row}, x {hit.X:F2}; no crater.");
            }
        }
    }
}

public sealed class DoomSharpshooter : MonoBehaviour
{
    public DoomSharpshooter(IntPtr ptr) : base(ptr) { }
}

