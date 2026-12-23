using System.Runtime.CompilerServices;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using PlantsPlus.Core;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace PlantsPlus.Plants;

internal static class MoonBloomBootstrap
{
    internal const int Id = 72103;
    internal const int Cost = 100;
    internal const int Cooldown = 90;
    internal static PlantType Kind => (PlantType)Id;
    internal static bool Registered { get; private set; }
    internal static float CallDuration, FadeDuration;

    internal static void OnStart()
    {
        if (Enum.IsDefined(typeof(PlantType), Id) || CustomCore.CustomPlantTypes.Contains(Kind))
            throw new InvalidOperationException("Moon Bloom ID collision.");
        var bundle = CustomCore.GetAssetBundle(Assembly.GetExecutingAssembly(), "PlantsPlus.Resources.AssetBundles.moonbloom");
        var prefab = bundle?.GetAsset<GameObject>("SunflowerPrefab");
        var preview = bundle?.GetAsset<GameObject>("SunflowerPreview");
        if (prefab == null || preview == null) throw new InvalidOperationException("Moon Bloom prefab or preview missing.");
        var anim = prefab.GetComponentInChildren<Animator>(true);
        var controller = anim == null ? null : anim.runtimeAnimatorController;
        CallDuration = FadeDuration = 0f;
        if (controller != null)
            foreach (var clip in controller.animationClips)
            {
                if (clip == null) continue;
                if (clip.name == "mooncall") CallDuration = clip.length;
                if (clip.name == "disappearing") FadeDuration = clip.length;
            }
        if (CallDuration <= 0f || FadeDuration <= 0f) throw new InvalidOperationException("Moon Bloom authored clips missing.");
        NativePlantRegistration.Register(Id, prefab, preview, new List<(int, int)>(),
            1.5f, 0f, 0, 300, Cooldown, Cost, "SunFlower", Il2CppType.Of<MoonBloom>());
        CustomCore.RegisterCustomNormalCard(Kind, 0);
        var entry = AlmanacContent.MoonBloom;
        CustomCore.AddPlantAlmanacStrings(Kind, entry.Name, entry.Info, entry.Introduce, Cost);
        Registered = true;
        Plugin.Logger.LogInfo("[Moon Bloom] White card and authored animator registered.");
    }

    // Keep the native prefab's SunFlower host but not its sunlight loop.
    [HarmonyPatch(typeof(Producer), nameof(Producer.ProducerUpdate))]
    [HarmonyPrefix]
    private static bool UpdateSun(Producer __instance) => __instance.thePlantType != Kind;

    internal static void OnGameInit()
    {
        if (!Registered) return;
        if (!CoreEnums.baiscPlants.Contains(Kind)) CoreEnums.baiscPlants.Add(Kind);
        TypeData.WhiteCardPlants?.Add(Kind);
        TypeData.SpecialCardPlants?.Remove(Kind);
    }
}

public sealed class MoonBloom : MonoBehaviour
{
    private static readonly int CallState = Animator.StringToHash("Base Layer.mooncall");
    private static readonly int FadeState = Animator.StringToHash("Base Layer.disappearing");
    private Plant? plant;
    private Animator? animator;
    private int phase;
    private float remaining;

    public MoonBloom(IntPtr ptr) : base(ptr) { }

    // The .NET 6 JIT in the MelonLoader host faults optimizing these IL2CPP calls.
    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    public void LateUpdate()
    {
        if (phase == 3 || GameAPP.theGameStatus != GameStatus.InGame || Time.timeScale <= 0f) return;
        plant ??= GetComponent<Plant>();
        if (plant == null || plant.dying || plant.waitingDestory || !SuperaquaShroom.IsLiveBoardPlant(plant)) return;
        var board = Board.Instance;
        if (board == null) return;
        animator ??= GetComponentInChildren<Animator>(true);
        if (animator == null) return;
        if (phase == 0)
        {

            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            remaining = MoonBloomBootstrap.CallDuration;
            phase = 1;
            animator.Play(CallState, 0, 0f);
            Plugin.Logger.LogInfo("[Moon Bloom] Authored mooncall started.");
            return;
        }
        // Both authored one-shot states run at speed 1. Use their exact lengths.
        remaining -= Time.deltaTime;
        if (remaining > 0f) return;
        if (phase == 1)
        {
            phase = 2;
            remaining = MoonBloomBootstrap.FadeDuration;
            if (NightRoofMoon.IsOurLevel(board)) board.GetComponent<NightRoofMoon>().CallFromPlant();
            else MoonBloomBoardCall.Cast(board);
            animator.Play(FadeState, 0, 0f);
            Plugin.Logger.LogInfo("[Moon Bloom] Summon completed; authored disappearing started.");
        }
        else if (phase == 2)
        {
            phase = 3;
            plant.Die(Plant.DieReason.ByShovel);
        }
    }
}

// Scoped to the current board. Never attach the Night Roof stage controller
// to other maps: that would also change music, zombie rage and plant stats.
public sealed class MoonBloomBoardCall : MonoBehaviour
{
    private Board? board;
    private NightRoofMoonLight? light;
    private float remaining;
    public MoonBloomBoardCall(IntPtr ptr) : base(ptr) { }

    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    internal static void Cast(Board board)
    {
        var call = board.GetComponent<MoonBloomBoardCall>() ?? board.gameObject.AddComponent<MoonBloomBoardCall>();
        call.board = board;
        call.remaining = NightRoofMoon.MoonLifetime;
        NightRoofMoon.HealAllPlants();
        call.light ??= new NightRoofMoonLight(board);
        call.light.SetState(MoonLightKind.Summoned);
    }

    // The .NET 6 JIT in the MelonLoader host faults optimizing these IL2CPP calls.
    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    public void LateUpdate()
    {
        if (remaining <= 0f || board == null || Board.Instance != board ||
            GameAPP.theGameStatus != GameStatus.InGame || Time.timeScale <= 0f) return;
        if (remaining == MoonBloomBootstrap.CallDuration) Plugin.Logger.LogInfo("[Moon Bloom] first tick after call.");
        remaining -= Time.deltaTime;
        light?.SetState(remaining > 0f ? MoonLightKind.Summoned : MoonLightKind.None);
    }

    public void OnDestroy() => light?.Dispose();
}
