using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.Injection;
using Il2CppSystem.Collections.Generic;
using UnityEngine;

namespace PlantsPlus.Core;

internal static class SquashMeNot
{
	[HarmonyPatch(typeof(Squash), "Start")]
	private static class Start
	{
		[HarmonyPrefix]
		private static void Prefix(Squash __instance)
		{
			if (__instance == null || __instance.thePlantType != (PlantType)6075)
			{
				return;
			}
			__instance.anim = V11PlantsBootstrap.ApplyExactLocalAnimationController(__instance.gameObject, "Squash-me-not") ?? __instance.GetComponentInChildren<Animator>(includeInactive: true);
			if (__instance.axis == null)
			{
				__instance.axis = __instance.transform;
			}
			Il2CppSystem.Collections.Generic.Dictionary<PlantType, GameObject>? dictionary = GameAPP.resourcesManager?.plantPrefabs;
			if (dictionary != null && dictionary.ContainsKey(PlantType.Squash))
			{
				Plant component = dictionary[PlantType.Squash].GetComponent<Plant>();
				if (component != null)
				{
					__instance.zombieLayer = 1 << LayerMask.NameToLayer("Zombie");
				}
			}
		}
	}

	[HarmonyPatch(typeof(Squash), "AttackZombie")]
	private static class Impact
	{
		[HarmonyPrefix]
		private static void Prefix(Squash __instance)
		{
			if (__instance != null && __instance.thePlantType == (PlantType)6075 && Board.Instance != null && GameAPP.theGameStatus == GameStatus.InGame)
			{
				__instance.GetComponent<SquashMeNotImpact>()?.Begin(__instance);
			}
		}
	}

	[HarmonyPatch(typeof(Plant), "Die")]
	private static class Hold
	{
		[HarmonyPrefix]
		private static bool Prefix(Plant __instance, Plant.DieReason __0)
		{
			if (__instance == null || __instance.thePlantType != (PlantType)6075 ||
				__0 != Plant.DieReason.Default || __instance.thePlantHealth <= 0)
				return true;
			return !(__instance.GetComponent<SquashMeNotImpact>()?.Holding ?? false);
		}
	}

	internal const int ID = 6075;

	internal const float Duration = 2f;

	internal const float Interval = 0.2f;

	internal const int Damage = 20;

	[MethodImpl(MethodImplOptions.NoInlining)]
	internal static void OnStart()
	{
		if (Enum.IsDefined(typeof(PlantType), 6075))
		{
			throw new InvalidOperationException("Squash-me-not ID collision.");
		}
		AssetBundle? assetBundle = CustomCore.GetAssetBundle(typeof(SquashMeNot).Assembly, "PlantsPlus.Resources.AssetBundles.squash-me-not");
		GameObject? gameObject = assetBundle?.GetAsset<GameObject>("SquashPrefab");
		GameObject? gameObject2 = assetBundle?.GetAsset<GameObject>("SquashPreview");
		if (assetBundle == null || gameObject == null || gameObject2 == null)
		{
			throw new InvalidOperationException("Missing Squash-me-not prefabs.");
		}
		gameObject.tag = "Plant";
		gameObject2.tag = "Preview";
		V11PlantsBootstrap.IsolateAnimationClips(assetBundle, gameObject, "Squash-me-not", "idle", "jump", "jumppop", "lookleft", "lookright");
		if (!ClassInjector.IsTypeRegisteredInIl2Cpp<SquashMeNotImpact>())
		{
			ClassInjector.RegisterTypeInIl2Cpp<SquashMeNotImpact>();
		}
		int num = 13;
		int num2 = 33;
		NativePlantRegistration.Register(6075, gameObject, gameObject2, new System.Collections.Generic.List<(int, int)>
		{
			(num, num2),
			(num2, num)
		}, 0f, 0f, 1800, 300, 30f, 125, "Squash", Il2CppType.Of<SquashMeNotImpact>());
		AlmanacEntry almanacEntry = AlmanacContent.ForCurrentLanguage(AlmanacContent.SquashMeNot);
		CustomCore.AddPlantAlmanacStrings((PlantType)6075, almanacEntry.Name, almanacEntry.Info, almanacEntry.Introduce, 125);
	}
}
