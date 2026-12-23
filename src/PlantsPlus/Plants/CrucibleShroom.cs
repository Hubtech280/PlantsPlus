using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime.Attributes;
using PlantsPlus.Core;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace PlantsPlus.Plants;

internal static class CrucibleShroomBootstrap
{
    internal const int Id=6090;


    internal static PlantType Kind=>(PlantType)Id;
    internal static bool Registered { get; private set; }

    internal static void OnStart()
    {
        if(CustomCore.CustomPlants.ContainsKey(Kind))throw new InvalidOperationException("Crucible ID already in use.");
        var bundle=CustomCore.GetAssetBundle(Assembly.GetExecutingAssembly(),"PlantsPlus.Resources.AssetBundles.crucible_shroom");
        var prefab=bundle?.GetAsset<GameObject>("SwordshroomPrefab");
        var preview=bundle?.GetAsset<GameObject>("SwordshroomPreview");
        if(prefab==null||preview==null)throw new InvalidOperationException("Crucible prefab/preview absent");
        var animator=prefab.GetComponentInChildren<Animator>(true);
        if(animator==null||animator.runtimeAnimatorController==null)throw new InvalidOperationException("Crucible animation controller absent");
        // Verify the exact authored event, do not synthesize timing.
        bool special=false;
        foreach(var clip in animator.runtimeAnimatorController.animationClips)
            if(clip!=null&&clip.name=="attack2")foreach(var ev in clip.events)
                if(ev.functionName=="Shoot2"){special=true;Plugin.Logger.LogInfo($"Crucible attack2 event at {ev.time:F3}s");}
        if(!special)throw new InvalidOperationException("Crucible attack2/Shoot2 event absent");
        prefab.transform.localPosition=Vector3.zero;
        CustomCore.RegisterCustomPlant<Swordshroom,CrucibleShroom>(Id,prefab,preview,
            new List<(int,int)>{((int)PlantType.DoomShroom,(int)PlantType.Swordshroom),((int)PlantType.Swordshroom,(int)PlantType.DoomShroom)},
            1.5f,0f,40,300,30f,175);
        Registered=true;
        var entry=AlmanacContent.ForCurrentLanguage(AlmanacContent.CrucibleShroom);
        CustomCore.AddPlantAlmanacStrings(Kind,entry.Name,entry.Info,entry.Introduce,175);
        Plugin.Logger.LogInfo("Crucible bundle and recipe registered on the existing Fusion+ base.");
    }
    internal static void OnGameInit()
    {
        if(!Registered)return;
        CoreEnums.baiscPlants?.Remove(Kind);
        TypeData.SpecialCardPlants?.Remove(Kind);
        RefreshStats();
    }
    [HarmonyPatch(typeof(PlantDataManager), nameof(PlantDataManager.Init))]
    [HarmonyPostfix]
    static void RefreshStats()
    {
        if(!Registered)return;
        var native=PlantDataManager.GetPlantData(PlantType.Swordshroom);
        if(native!=null&&CustomCore.CustomPlants.ContainsKey(Kind)){
            var plant=CustomCore.CustomPlants[Kind];
            if(plant.PlantData!=null){
                plant.PlantData.attackInterval=native.attackInterval;plant.PlantData.attackDamage=native.attackDamage;
                plant.PlantData.maxHealth=native.maxHealth;plant.PlantData.cd=native.cd;plant.PlantData.cost=native.cost;
                CustomCore.CustomPlants[Kind]=plant;
            }
        }
    }
    [HarmonyPatch(typeof(CreatePlant), nameof(CreatePlant.CheckMix))]
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    static void Fused(Plant __result, PlantType theUsedType)
    {
        if(theUsedType!=PlantType.Swordshroom&&theUsedType!=PlantType.DoomShroom)return;
        if(__result!=null&&__result.thePlantType==Kind)__result.GetComponent<CrucibleShroom>()?.StartFusion();
    }
    [HarmonyPatch(typeof(CreatePlant), nameof(CreatePlant.MixEvent))]
    [HarmonyPostfix]
    static void OnMixEvent(PlantType __0, Plant __1)
    {
        if(__0!=PlantType.Swordshroom&&__0!=PlantType.DoomShroom)return;
        if(__1!=null&&__1.thePlantType==Kind)__1.GetComponent<CrucibleShroom>()?.StartFusion();
    }
    [HarmonyPatch(typeof(Swordshroom), nameof(Swordshroom.Shoot2))]
    [HarmonyPrefix]
    static bool FusionEvent(Swordshroom __instance)
    {
        if(__instance.thePlantType!=Kind)return true;
        var b=__instance.GetComponent<CrucibleShroom>();
        if(b==null||!b.FusionPlaying)return true;
        b.ExplodeOnEvent();
        return false;
    }
    [HarmonyPatch(typeof(Swordshroom), nameof(Swordshroom.Shoot1))]
    [HarmonyPrefix]
    static bool AllowNormal(Swordshroom __instance)
        =>__instance.thePlantType!=Kind||__instance.GetComponent<CrucibleShroom>()?.FusionPlaying!=true;
    [HarmonyPatch(typeof(Swordshroom), nameof(Swordshroom.BigAttackZombie))]
    [HarmonyPostfix]
    static void ApplySpecialIrradiation(Swordshroom __instance, Zombie __0)
        => ApplyIrradiation(__instance, __0);

    [HarmonyPatch(typeof(Swordshroom), nameof(Swordshroom.AttackZombie))]
    [HarmonyPostfix]
    static void ApplyIrradiation(Swordshroom __instance,Zombie __0)
    {
        if(__instance.thePlantType!=Kind||__0==null||!__0.Alive||__instance.GetComponent<CrucibleShroom>()?.FusionPlaying==true)return;
        EffectManager.SetEffect(__0,EffectType.Ember);
#if CRUCIBLE_QA
        Plugin.Logger.LogInfo($"CRUCIBLE_QA regular hit irradiated {__0.GetInstanceID()}");
#endif
    }
}

public sealed class CrucibleShroom:MonoBehaviour
{
    Swordshroom? sword;
    Animator? animator;
    bool started, exploded, pending, repaired;
    float start;
    public CrucibleShroom(IntPtr p):base(p){}
    internal bool FusionPlaying=>started&&Time.time-start<1.78f;
    public void Start(){sword=GetComponent<Swordshroom>();animator=GetComponentInChildren<Animator>(true);RepairParticles();}
    public void LateUpdate()
    {
        if(!repaired)RepairParticles();
        if(pending&&!started){
            sword??=GetComponent<Swordshroom>();animator??=GetComponentInChildren<Animator>(true);
            if(sword==null||animator==null||Board.Instance==null)return;
            pending=false;started=true;start=Time.time;
            animator.ResetTrigger("shoot");animator.ResetTrigger("shoot2");
            animator.Play("Base Layer.attack2",0,0f);
            Plugin.Logger.LogInfo("Crucible fusion animation attack2 started.");
        }
    }
    internal void StartFusion(){if(!started)pending=true;}
    internal void ExplodeOnEvent()
    {
        if(!started||exploded||sword==null)return;
        exploded=true;
        var board=Board.Instance;if(board==null||board.boardAction==null)return;
        var zombie=sword.SearchZombie()?.GetComponent<Zombie>();
        int row=zombie!=null&&zombie.Alive?zombie.theZombieRow:sword.thePlantRow;
        float x=zombie!=null&&zombie.Alive?zombie.transform.position.x:sword.transform.position.x;
        var pos=new Vector2(x,Lawnf.GetBoxYFromRow(row));
        board.boardAction.SetDoom(Lawnf.GetColumnFromX(x),row,false,pos,DoomFusionRules.Damage,null,true,CrucibleShroomBootstrap.Kind);
        Plugin.Logger.LogInfo($"Crucible fusion burst from Shoot2 event after {Time.time-start:F2}s at row {row}, x={x:F2}.");
    }
    [HideFromIl2Cpp]
    void RepairParticles()
    {
        var prefabs=GameAPP.resourcesManager?.plantPrefabs;
        if(prefabs==null||!prefabs.ContainsKey(PlantType.Swordshroom))return;
        var native=prefabs[PlantType.Swordshroom].GetComponentsInChildren<ParticleSystemRenderer>(true);
        var custom=GetComponentsInChildren<ParticleSystemRenderer>(true);
        if(native.Length==0||custom.Length==0)return;
        int fixedCount=0;
        foreach(var dest in custom){
            ParticleSystemRenderer? donor=null;
            foreach(var src in native)if(src!=null&&src.sharedMaterial!=null&&src.sharedMaterial.shader!=null&&src.sharedMaterial.shader.isSupported&&!src.sharedMaterial.shader.name.Contains("Error")){
                donor??=src;if(src.name==dest.name){donor=src;break;}
            }
            if(donor==null)continue;
            dest.sharedMaterial=donor.sharedMaterial;
            // The bundle has an empty sprite slot in both Fume emitters. A compatible
            // material alone does not give the existing animated particles their sprite.
            if(donor.name==dest.name)
                RestoreMissingParticleSprites(dest,donor);
            var trail=donor.trailMaterial;
            if(trail!=null)dest.trailMaterial=trail;
            fixedCount++;
        }
        repaired=fixedCount==custom.Length;
        if(repaired)Plugin.Logger.LogInfo($"Crucible particle renderer bindings restored from native Sword-shroom: {fixedCount}/{custom.Length}.");
    }

    [HideFromIl2Cpp]
    static void RestoreMissingParticleSprites(ParticleSystemRenderer target,ParticleSystemRenderer source)
    {
        var targetSystem=target.GetComponent<ParticleSystem>();
        var sourceSystem=source.GetComponent<ParticleSystem>();
        if(targetSystem==null||sourceSystem==null)return;
        var targetSheet=targetSystem.textureSheetAnimation;
        var sourceSheet=sourceSystem.textureSheetAnimation;
        for(int i=0;i<targetSheet.spriteCount&&i<sourceSheet.spriteCount;i++)
        {
            if(targetSheet.GetSprite(i)!=null)continue;
            var sprite=sourceSheet.GetSprite(i);
            if(sprite!=null)targetSheet.SetSprite(i,sprite);
        }
    }
}

