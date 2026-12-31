using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using PlantsPlus.Core;
using UnityEngine;

namespace PlantsPlus.Plants;

public static class Illuctronion
{
    public const int ID=6101;
    public const float HypnosisChance=.20f;
    public const float ChargedHypnosisChance=.35f;
    internal static bool RollHypnosis(float value,bool charged) => value < (charged?ChargedHypnosisChance:HypnosisChance);
}

internal static class IlluctronionBootstrap
{
    const string Label="Illuctronion";
    static PlantType Kind => (PlantType)Illuctronion.ID;
    static bool registered;
    static int diagnostics,loggedHits;
    [ThreadStatic] static Shot? current;
    sealed class Shot
    {
        internal readonly Prismflower Source;
        internal bool Charged;
        internal readonly HashSet<IntPtr> Resolved=new();
        internal Shot(Prismflower source) {Source=source;}
    }

    internal static void OnStart()
    {
        if(registered)return;
        if(Enum.IsDefined(typeof(PlantType),Illuctronion.ID))
            throw new InvalidOperationException("Illuctronion ID collides with native PlantType.");
        var bundle=CustomCore.GetAssetBundle(typeof(IlluctronionBootstrap).Assembly,"PlantsPlus.Resources.AssetBundles.illuctronion");
        var prefab=bundle?.GetAsset<GameObject>("IlluctronionPrefab");
        var preview=bundle?.GetAsset<GameObject>("IlluctronionPreview");
        if(bundle==null||prefab==null||preview==null)
            throw new InvalidOperationException("Illuctronion authored prefab or preview missing.");
        V11PlantsBootstrap.IsolateAnimationClips(bundle,prefab,Label,"idle","shoot","electric");
        prefab.tag="Plant"; preview.tag="Preview";
        int electron=(int)PlantType.ElectricOnion,hypno=(int)PlantType.HypnoShroom;
        NativePlantRegistration.Register(Illuctronion.ID,prefab,preview,
            new(){(electron,hypno),(hypno,electron)},1.5f,0f,100,300,15f,300,"Prismflower");
        registered=true;
    }
    internal static void OnGameInit() { RefreshStats(); NormalizeArtwork(); }

    // Match the native Electronion silhouette's full height, including its
    // permanently visible upper arc. Keep the designer's proportions and
    // exact animated transform paths; scale the prefab once, not every frame.
    static float ArtHeight(GameObject root)
    {
        float min=float.PositiveInfinity,max=float.NegativeInfinity;
        foreach(string path in new[]{"body","body/body2","body/Ball0","body/C1"})
        {
            var node=root.transform.Find(path);
            if(node==null)continue;
            var renderer=node.GetComponent<SpriteRenderer>();
            if(renderer==null||renderer.sprite==null)continue;
            var bounds=renderer.sprite.bounds;
            foreach(float x in new[]{bounds.min.x,bounds.max.x})
                foreach(float y in new[]{bounds.min.y,bounds.max.y})
                {
                    float value=root.transform.InverseTransformPoint(node.TransformPoint(new Vector3(x,y,0))).y;
                    min=Mathf.Min(min,value);max=Mathf.Max(max,value);
                }
        }
        return max>min?max-min:0f;
    }
    static void ResizePrefab(GameObject prefab,float targetHeight)
    {
        if(prefab==null)return;
        float actual=ArtHeight(prefab)*Mathf.Abs(prefab.transform.localScale.y);
        if(actual<.001f||targetHeight<.001f)return;
        float ratio=targetHeight/actual;
        if(Mathf.Abs(ratio-1f)<.001f)return;
        // The native donor-sized collider already covers the intended plant.
        // Leave its existing world-space interaction footprint unchanged.
        var box=prefab.GetComponent<BoxCollider2D>();
        if(box!=null){box.size/=ratio;box.offset/=ratio;}
        var shadow=prefab.transform.Find("Shadow");
        if(shadow!=null)
        {
            // The authored ground shadow was already correctly positioned;
            // it should not grow or move merely because the artwork grows.
            shadow.localScale/=ratio;shadow.localPosition/=ratio;
        }
        prefab.transform.localScale*=ratio;
        Plugin.Logger.LogInfo($"[Illuctronion] art height {actual:F3} -> {targetHeight:F3} scale={ratio:F3}; collider and shadow preserved.");
    }
    static void ResizePreview(GameObject preview,float targetHeight)
    {
        if(preview==null)return;
        var renderer=preview.GetComponentInChildren<SpriteRenderer>(true);
        if(renderer==null||renderer.sprite==null)return;
        var b=renderer.sprite.bounds;
        var top=preview.transform.InverseTransformPoint(renderer.transform.TransformPoint(new Vector3(0,b.max.y,0))).y;
        var bottom=preview.transform.InverseTransformPoint(renderer.transform.TransformPoint(new Vector3(0,b.min.y,0))).y;
        float actual=Mathf.Abs(top-bottom)*Mathf.Abs(preview.transform.localScale.y);
        if(actual<.001f)return;
        float ratio=targetHeight/actual;
        if(Mathf.Abs(ratio-1f)>.001f)preview.transform.localScale*=ratio;
    }
    static void NormalizeArtwork()
    {
        if(!registered||!CustomCore.CustomPlants.TryGetValue(Kind,out var custom))return;
        var resources=GameAPP.resourcesManager;
        if(resources==null||resources.plantPrefabs==null||!resources.plantPrefabs.ContainsKey(PlantType.ElectricOnion))return;
        var donor=resources.plantPrefabs[PlantType.ElectricOnion];
        if(donor==null)return;
        float targetHeight=ArtHeight(donor)*Mathf.Abs(donor.transform.localScale.y);
        if(targetHeight<.001f)return;
        ResizePrefab(custom.Prefab,targetHeight);
        if(resources.plantPrefabs.ContainsKey(Kind))ResizePrefab(resources.plantPrefabs[Kind],targetHeight);
        ResizePreview(custom.Preview,targetHeight);
        if(resources.plantPreviews!=null&&resources.plantPreviews.ContainsKey(Kind))
            ResizePreview(resources.plantPreviews[Kind],targetHeight);
    }
    static void RefreshStats()
    {
        if(!registered||!CustomCore.CustomPlants.TryGetValue(Kind,out var custom))return;
        var stock=PlantDataManager.GetPlantData(PlantType.ElectricOnion); if(stock==null)return;
        void Copy(PlantDataManager.PlantData data)
        {
            data.maxHealth=stock.maxHealth; data.attackDamage=stock.attackDamage; data.attackInterval=stock.attackInterval;
            data.produceInterval=stock.produceInterval;data.cd=stock.cd;data.cost=stock.cost;
        }
        Copy(custom.PlantData);CustomCore.CustomPlants[Kind]=custom;
        var live=PlantDataManager.PlantData_Modified;if(live!=null&&live.ContainsKey(Kind))Copy(live[Kind]);
    }
    [HarmonyPatch(typeof(PlantDataManager),nameof(PlantDataManager.Init))]
    sealed class NativeStats
    {
        [HarmonyPostfix,HarmonyPriority(Priority.Last)] static void Postfix()=>RefreshStats();
    }
    static void Bind(Plant plant)
    {
        if(plant.axis==null)plant.axis=plant.transform;
        if(plant.board==null&&Board.Instance!=null)plant.board=Board.Instance;
        if(plant.rb==null)plant.rb=plant.GetComponent<Rigidbody2D>();
        if(plant.anim==null)plant.anim=plant.GetComponentInChildren<Animator>(true);
        if(plant.zombieLayer.value==0)plant.zombieLayer=LayerMask.GetMask("Zombie");
        if(plant.shoot==null)plant.shoot=plant.transform.Find("body/Ball0");
    }
    [HarmonyPatch(typeof(Plant),nameof(Plant.Start))]
    sealed class PlantStart
    {
        [HarmonyPrefix] static void Prefix(Plant __instance)
        {
            if(__instance.thePlantType!=Kind)return;
            var prefabs=GameAPP.resourcesManager?.plantPrefabs;
            var stock=prefabs!=null&&prefabs.ContainsKey(PlantType.ElectricOnion)
                ? prefabs[PlantType.ElectricOnion].GetComponent<Prismflower>():null;
            V11PlantsBootstrap.ApplyNativeShooterControllerWithLocalClips(__instance.gameObject,Label,PlantType.ElectricOnion);
            __instance.anim=__instance.GetComponentInChildren<Animator>(true);
            Bind(__instance);
            if(stock!=null)
            {
                __instance.plantTag=stock.plantTag;
                if(__instance.bulletLayer.value==0)__instance.bulletLayer=stock.bulletLayer;
                var prism=__instance.TryCast<Prismflower>();if(prism!=null)prism.prism=stock.prism;
            }
        }
    }
    [HarmonyPatch(typeof(Prismflower),"SearchZombieUpdate")]
    sealed class NativeSearch
    {
        [HarmonyPrefix,HarmonyPriority(Priority.First)] static void Prefix(Prismflower __instance)
        {if(__instance.thePlantType==Kind)Bind(__instance);}
    }
    [HarmonyPatch(typeof(Lawnf),nameof(Lawnf.CheckPlantClass))]
    sealed class PlantClass
    {
        [HarmonyPostfix,HarmonyPriority(Priority.Last)] static void Postfix(PlantType thePlantType,ref int __result)
        {if(thePlantType==Kind)__result=Lawnf.CheckPlantClass(PlantType.ElectricOnion);}
    }
    static bool HasActualElectronion(Prismflower source,Il2CppSystem.Collections.Generic.List<Plant>? supports)
    {
        if(supports==null)return false;
        for(int i=0;i<supports.Count;i++)
        {
            var support=supports[i];
            if(support!=null&&support.Pointer!=source.Pointer&&support.thePlantType==PlantType.ElectricOnion&&
               support.Active&&!support.dying&&!support.waitingDestory&&support.thePlantHealth>0&&
               support.Team==source.Team&&ElectronionTargeting.CanSupport(support,source))return true;
        }
        return false;
    }

    // Only the native charge/network result for the receiving Illuctronion
    // determines the enhanced chance. The donor itself never receives hypnosis.
    [HarmonyPatch(typeof(Prismflower),"GetOtherPrismflowers")]
    sealed class NativeSupportQuery
    {
        [HarmonyPostfix,HarmonyPriority(Priority.Last)]
        static void Postfix(Prismflower __instance,Il2CppSystem.Collections.Generic.List<Plant> __result)
        {
            if(current!=null&&__instance!=null&&current.Source.Pointer==__instance.Pointer)
                current.Charged |= HasActualElectronion(__instance,__result);
        }
    }
    static MethodInfo? supportMethod;
    static void CaptureNetwork(Shot shot)
    {
        try
        {
            supportMethod??=AccessTools.Method(typeof(Prismflower),"GetOtherPrismflowers");
            var list=supportMethod?.Invoke(shot.Source,null) as Il2CppSystem.Collections.Generic.List<Plant>;
            shot.Charged=HasActualElectronion(shot.Source,list);
        }
        catch(Exception e)
        {if(diagnostics++<3)Plugin.Logger.LogWarning("[Illuctronion] Native network query: "+e.Message);}
    }
    [HarmonyPatch(typeof(Prismflower),nameof(Prismflower.AnimShoot))]
    sealed class NativeShot
    {
        [HarmonyPrefix,HarmonyPriority(Priority.First)]
        static void Prefix(Prismflower __instance,out Shot? __state)
        {
            __state=current;
            if(__instance==null||__instance.thePlantType!=Kind){current=null;return;}
            current=new Shot(__instance);
            // Snapshot native support at this attack, not when a zombie happens
            // to take damage. Native targeted assignments are already incorporated.
            CaptureNetwork(current);
        }
        [HarmonyFinalizer] static Exception? Finalizer(Exception? __exception,Shot? __state)
        {current=__state;return __exception;}
    }
    static Plant? Source(IDamageMaker? maker,PlantType report)
    {
        if(maker!=null)
        {
            if(maker.IsPlant(out Plant plant)&&plant!=null)return plant;
            if(maker.IsBullet(out Bullet bullet)&&bullet!=null)return bullet.from;
            return null;
        }
        if(current!=null&&(report==Kind||report==PlantType.ElectricOnion||report==PlantType.Nothing))return current.Source;
        return null;
    }
    static long Health(Zombie z)=>z.theHealth+(long)Math.Max(0,z.theFirstArmorHealth)+Math.Max(0,z.theSecondArmorHealth);
    sealed class Hit
    {
        internal readonly Board Board;
        internal readonly Plant Source;
        internal readonly long Health;
        internal readonly Shot? Shot;
        internal readonly bool Charged;
        internal Hit(Board board,Plant source,long health,Shot? shot,bool charged)
        {Board=board;Source=source;Health=health;Shot=shot;Charged=charged;}
    }
    [HarmonyPatch(typeof(Zombie),nameof(Zombie.TakeDamage),new[]{typeof(int),typeof(IDamageMaker),typeof(DamageType),typeof(PlantType),typeof(bool)})]
    sealed class NativeImpact
    {
        [HarmonyPrefix]
        static void Prefix(Zombie __instance,int __0,IDamageMaker __1,ref PlantType __3,out Hit? __state)
        {
            __state=null;
            if(__0<=0||Board.Instance==null||__instance==null||!__instance.Alive||__instance.theHealth<=0||__instance.isMindControlled)return;
            var source=Source(__1,__3);
            if(source==null||source.thePlantType!=Kind||source.dying||source.waitingDestory)return;
            __3=Kind;
            var shot=current!=null&&current.Source.Pointer==source.Pointer?current:null;
            // Direct native strike is scoped to AnimShoot. Explicit maker is
            // still authoritative if a native chain strike resolves later.
            var charged=shot?.Charged??false;
            if(shot==null)
            {
                var prism=source.TryCast<Prismflower>();
                if(prism!=null){var local=new Shot(prism);CaptureNetwork(local);charged=local.Charged;}
            }
            __state=new Hit(Board.Instance,source,Health(__instance),shot,charged);
        }
        [HarmonyPostfix,HarmonyPriority(Priority.Last)]
        static void Postfix(Zombie __instance,Hit? __state,bool __runOriginal)
        {
            if(__state==null||!__runOriginal||Board.Instance!=__state.Board||__instance==null||
                !__instance.Alive||__instance.theHealth<=0||__instance.isMindControlled||Health(__instance)>=__state.Health)return;
            // Existing native hit may call nested damage overloads. One roll
            // per target of the same actual attack, not per nested method.
            if(__state.Shot!=null&&!__state.Shot.Resolved.Add(__instance.Pointer))return;
            float roll=UnityEngine.Random.value;
            bool charged=__state.Shot?.Charged??__state.Charged;
            bool attempt=Illuctronion.RollHypnosis(roll,charged);
            if(attempt)
                try{NativeTurnaboutHypnosis.Apply(__instance);}
                catch(Exception e){if(diagnostics++<3)Plugin.Logger.LogWarning("[Illuctronion] Native hypnosis: "+e.Message);}
            if(loggedHits++<150)
                Plugin.Logger.LogInfo($"[Illuctronion] hit target={__instance.Pointer} charged={charged} chance={(charged?35:20)} roll={roll:F3} attempted={attempt} hypnotized={__instance.isMindControlled}");
        }
    }

    // Native line renderer/gradient/length remain untouched. Reorient the
    // supplied vertical biu without recoloring. Native repeat is a square
    // straight-line tile, so use the uniform center of the very same biu.
    static Texture2D? stretch,repeat;
    const string BeamResource="PlantsPlus.Resources.Sprites.illuctronion_biu.png";
    static Texture2D Beam(bool tiled)
    {
        if(tiled&&repeat!=null)return repeat;
        if(!tiled&&stretch!=null)return stretch;
        using var stream=typeof(IlluctronionBootstrap).Assembly.GetManifestResourceStream(BeamResource)
            ??throw new InvalidOperationException("Missing "+BeamResource);
        using var bytes=new MemoryStream();stream.CopyTo(bytes);
        var source=new Texture2D(2,2,TextureFormat.RGBA32,false);
        try
        {
            if(!ImageConversion.LoadImage(source,bytes.ToArray(),false))throw new InvalidOperationException("Invalid supplied Illuctronion beam");
            int width=source.width,height=source.height;
            if(width>=height)throw new InvalidOperationException("Expected supplied vertical biu");
            var input=source.GetPixels32();int outW=tiled?width:height,outH=width;
            var rotated=new Il2CppStructArray<Color32>(outW*outH);
            for(int y=0;y<outH;y++)for(int x=0;x<outW;x++)
            {
                int along=tiled?(height-width)/2+x:x;
                rotated[y*outW+x]=input[along*width+(width-1-y)];
            }
            var output=new Texture2D(outW,outH,TextureFormat.RGBA32,false);
            output.SetPixels32(rotated);output.Apply(false,true);
            output.name="Illuctronion supplied beam "+(tiled?"repeat":"stretch");
            output.filterMode=FilterMode.Bilinear;
            output.wrapMode=tiled?TextureWrapMode.Repeat:TextureWrapMode.Clamp;
            output.hideFlags=HideFlags.DontUnloadUnusedAsset;
            if(tiled)repeat=output;else stretch=output;
            return output;
        }
        finally{UnityEngine.Object.Destroy(source);}
    }
    [HarmonyPatch(typeof(Prismflower),nameof(Prismflower.CreateLine),new[]{typeof(Vector2),typeof(Vector2),typeof(float),typeof(int)})]
    sealed class BeamVisual
    {
        [HarmonyPostfix] static void Postfix(Prismflower __instance,GameObject __result)
        {
            if(__instance==null||__result==null)return;
            bool owned=__instance.thePlantType==Kind;
            if(!owned&&stretch==null&&repeat==null)return;
            try
            {
                foreach(var line in __result.GetComponentsInChildren<LineRenderer>(true))
                {
                    if(line==null||line.sharedMaterial==null)continue;
                    var native=line.sharedMaterial.mainTexture;var block=new MaterialPropertyBlock();line.GetPropertyBlock(block);
                    if(!owned)
                    {
                        var applied=block.GetTexture("_MainTex");
                        if(applied!=null&&(applied==stretch||applied==repeat)&&native!=null)
                        {block.SetTexture("_MainTex",native);line.SetPropertyBlock(block);}
                        continue;
                    }
                    bool tiled=native!=null&&native.width==native.height;
                    block.SetTexture("_MainTex",Beam(tiled));line.SetPropertyBlock(block);
                }
            }
            catch(Exception e){if(diagnostics++<3)Plugin.Logger.LogWarning("[Illuctronion] Beam visual: "+e.Message);}
        }
    }
}


