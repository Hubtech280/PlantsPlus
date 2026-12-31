using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using PlantsPlus.Core;
using UnityEngine;

namespace PlantsPlus.Plants;

internal static class NightRoofNewPlants
{
    internal static PlantType Reel => (PlantType)NightRoofPlantRules.ReelsnareId;
    internal static PlantType Balloon => (PlantType)NightRoofPlantRules.BalloonId;
    internal static PlantType Shadow => (PlantType)ShadowShroomRules.Id;
    internal static PlantType Hydrogen => (PlantType)NightRoofPlantRules.HydrogenId;
    internal static bool IsStarter(PlantType kind) => kind == Reel || kind == Balloon || kind == Shadow;
    internal static bool IsBalloon(PlantType kind) => kind == Balloon || kind == Hydrogen;
    private static bool IsNew(PlantType kind) => kind == Reel || kind == Shadow || IsBalloon(kind);
    internal static string Label(PlantType kind) => kind == Reel ? "Reelsnare" : kind == Balloon ? "Balloon-shroom" : kind == Shadow ? "Shadow-shroom" : "Hydrogen-shroom";

    internal static void Register()
    {
        RegisterOne(Reel,"reelsnare","Reelsnare",new(),0,NightRoofPlantRules.ReelsnareCost,NightRoofPlantRules.ReelsnareRecharge,
            new[]{"idle","attract","bite","digest","recover"},Il2CppType.Of<ReelsnareRuntime>(),AlmanacContent.Reelsnare);
        RegisterOne(Balloon,"balloonshroom","BalloonShroom",new(),NightRoofPlantRules.PopDamage(false),NightRoofPlantRules.BalloonCost,NightRoofPlantRules.BalloonRecharge,
            new[]{"idle","inflate","fly","pop","spent"},Il2CppType.Of<BalloonShroomRuntime>(),AlmanacContent.BalloonShroom);
        RegisterOne(Hydrogen,"hydrogenshroom","HydrogenShroom",
            new(){((int)Balloon,(int)PlantType.IceShroom),((int)PlantType.IceShroom,(int)Balloon)},NightRoofPlantRules.PopDamage(false),NightRoofPlantRules.BalloonCost,NightRoofPlantRules.BalloonRecharge,
            new[]{"idle","inflate","fly","pop","spent"},Il2CppType.Of<BalloonShroomRuntime>(),AlmanacContent.HydrogenShroom);
        RegisterOne(Shadow,"shadowshroom","ShadowShroom",new(),0,ShadowShroomRules.Cost,ShadowShroomRules.Recharge,
            new[]{"idle","shadow_idle","aura_rest","aura_expanded"},Il2CppType.Of<ShadowShroomRuntime>(),AlmanacContent.ShadowShroom);
        Classify();
    }
    private static void RegisterOne(PlantType kind,string resource,string prefabName,List<(int,int)> recipes,int damage,int cost,float recharge,
        string[] clips,Il2CppSystem.Type companion,AlmanacEntry definition)
    {
        if(Enum.IsDefined(typeof(PlantType),kind) || CustomCore.CustomPlantTypes.Contains(kind))
            throw new InvalidOperationException("Night Roof ID collision: "+(int)kind);
        var bundle=CustomCore.GetAssetBundle(typeof(NightRoofNewPlants).Assembly,"PlantsPlus.Resources.AssetBundles."+resource);
        var prefab=bundle?.GetAsset<GameObject>(prefabName+"Prefab");
        var preview=bundle?.GetAsset<GameObject>(prefabName+"Preview");
        if(bundle==null || prefab==null || preview==null)throw new InvalidOperationException(Label(kind)+" bundle missing prefab/preview.");
        prefab.tag="Plant"; preview.tag="Preview"; prefab.transform.localPosition=Vector3.zero;
        if(kind==Reel) NormalizeReelsnarePreview(preview);
        V11PlantsBootstrap.IsolateAnimationClips(bundle,prefab,Label(kind),clips);
        NativePlantRegistration.Register((int)kind,prefab,preview,recipes,0,0,damage,300,recharge,cost,"Plant",companion);
        AlmanacEntry text=AlmanacContent.ForCurrentLanguage(definition);
        CustomCore.AddPlantAlmanacStrings(kind,text.Name,text.Info,text.Introduce,cost);
        Plugin.Logger.LogInfo("[Night Roof] Registered "+Label(kind)+" | "+(int)kind+" | "+cost+" Sun | "+recharge+"s");
    }
    // Native card and mouse preview consumers read the SpriteRenderer on
    // the preview root. Reelsnare's authored portrait was on a child only.
    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    private static void NormalizeReelsnarePreview(GameObject preview)
    {
        var root=preview.GetComponent<SpriteRenderer>();
        if(root!=null && root.sprite!=null) return;
        var child=preview.transform.Find("Visual")?.GetComponent<SpriteRenderer>();
        if(child==null || child.sprite==null)
            throw new InvalidOperationException("Reelsnare preview portrait missing.");
        root ??= preview.AddComponent<SpriteRenderer>();
        root.sprite=child.sprite;
        root.sharedMaterial=child.sharedMaterial;
        root.color=child.color;
        root.sortingLayerID=child.sortingLayerID;
        root.sortingOrder=child.sortingOrder;
        root.enabled=true;
        child.enabled=false;
        Plugin.Logger.LogInfo("[Reelsnare] Native root preview sprite assigned: "+root.sprite.name);
    }
    private static Sprite? supportSprite;
    // The supplied bundle predates the separate SupportStem piece. Restore
    // the exact artwork and fitted pose from the existing reference rig.
    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    private static void RestoreReelsnareSupport(GameObject prefab)
    {
        var body=prefab.transform.Find("Body");
        if(body==null || body.Find("SupportStem")!=null)return;
        if(supportSprite==null)
        {
        using var stream=typeof(NightRoofNewPlants).Assembly.GetManifestResourceStream("PlantsPlus.Resources.Sprites.reelsnare_support.png")
            ??throw new InvalidOperationException("Reelsnare support art missing.");
        using var bytes=new MemoryStream();stream.CopyTo(bytes);
        var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
        if(!ImageConversion.LoadImage(texture,bytes.ToArray(),true))throw new InvalidOperationException("Reelsnare support art invalid.");
        texture.name="Reelsnare SupportStem";texture.filterMode=FilterMode.Bilinear;texture.wrapMode=TextureWrapMode.Clamp;
        supportSprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),150f);
        supportSprite.name="VineRetracted";UnityEngine.Object.DontDestroyOnLoad(texture);UnityEngine.Object.DontDestroyOnLoad(supportSprite);
        }
        var support=new GameObject("SupportStem");support.layer=body.gameObject.layer;support.transform.SetParent(body,false);
        support.transform.localPosition=new Vector3(.19783325f,1.5885f,0);support.transform.localScale=Vector3.one*1.61f;
        var ground=body.Find("Ground/GroundLeaves")?.GetComponent<SpriteRenderer>();
        var accent=body.Find("Ground/AccentHinge/GroundAccent")?.GetComponent<SpriteRenderer>();
        var sr=support.AddComponent<SpriteRenderer>();sr.sprite=supportSprite;sr.sortingOrder=1;
        if(ground!=null){sr.sortingLayerID=ground.sortingLayerID;sr.sharedMaterial=ground.sharedMaterial;}
        if(accent!=null)accent.sortingOrder=2;
        Plugin.Logger.LogInfo("[Reelsnare] Restored authored SupportStem.");
    }
    internal static void Classify()
    {
        foreach(var kind in new[]{Reel,Balloon,Shadow}) 
        {
            if(CoreEnums.baiscPlants!=null&&!CoreEnums.baiscPlants.Contains(kind))CoreEnums.baiscPlants.Add(kind);
            TypeData.SpecialCardPlants?.Remove(kind);
        }
        CoreEnums.baiscPlants?.Remove(Hydrogen);
        TypeData.SpecialCardPlants?.Remove(Hydrogen);
        // Night pricing is separate from the transient Puff-shroom family.
        foreach(var kind in new[]{Balloon,Hydrogen,Shadow})
        {
            CustomCore.TypeMgrExtra.IsPuff?.Remove(kind);
            TypeData.PuffPlants?.Remove(kind);
        }
    }
    // Native Chomper, Peashooter, Blover and Ice-shroom use order zero,
    // a black tint and the same shadow art. The supplied sprites had -10,
    // placing them behind the lawn rather than beneath their plant.
    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    internal static SpriteRenderer? PrepareShadow(Plant plant)
    {
        var node=plant.transform.Find("Shadow");
        var shadow=node==null?null:node.GetComponent<SpriteRenderer>();
        if(shadow==null)return null;
        var native=GameAPP.resourcesManager?.plantPrefabs;
        if(native!=null&&native.ContainsKey(PlantType.Chomper))
        {
            var donor=native[PlantType.Chomper]?.transform.Find("Shadow")?.GetComponent<SpriteRenderer>();
            if(donor!=null)
            {
                shadow.sortingLayerID=donor.sortingLayerID;
                if(shadow.sprite==null)shadow.sprite=donor.sprite;
                if(donor.sharedMaterial!=null)shadow.sharedMaterial=donor.sharedMaterial;
            }
        }
        shadow.sortingOrder=NightRoofShadowRules.NativeOrder;
        shadow.color=new Color(0,0,0,1);
        return shadow;
    }
    [HarmonyPatch(typeof(Plant),nameof(Plant.Start))]
    private static class StartPatch
    {
        [HarmonyPrefix]
        private static void Prefix(Plant __instance)
        {
            if(!IsNew(__instance.thePlantType))return;
            if(__instance.thePlantType==Reel)RestoreReelsnareSupport(__instance.gameObject);
            __instance.anim=V11PlantsBootstrap.ApplyExactLocalAnimationController(__instance.gameObject,Label(__instance.thePlantType))
                ??__instance.GetComponentInChildren<Animator>(true);
            if(__instance.axis==null)__instance.axis=__instance.thePlantType==Shadow?__instance.transform:__instance.transform.Find("Shadow")??__instance.transform;
            if(__instance.thePlantType!=Shadow)PrepareShadow(__instance);
            else {var aura=__instance.transform.Find("Shadow")?.GetComponent<SpriteRenderer>();if(aura!=null)aura.sortingOrder=0;}
        }
    }
    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    internal static bool Live(Plant? p)=>p!=null&&!p.dying&&p.Active&&GameAPP.theGameStatus==GameStatus.InGame&&Board.Instance!=null&&Bamboom.IsOnBoard(p);
    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    internal static List<Zombie> Enemies()
    {
        var list=new List<Zombie>();
        var source=Board.Instance?.zombieArray;
        if(source==null)return list;
        for(int i=0;i<source.Count;i++)
        {
            var z=source[i];
            if(ColdestNativeContact.IsEnemy(z))list.Add(z);
        }
        return list;
    }
    // The authored pop animation is the visual effect (purple bubbles or
    // blue ice fragments). Do not spawn a Cherry Bomb object or cloud.
    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    internal static void Pop(Plant plant,Vector2 point,int row)
    {
        float tile=Mathf.Abs(Lawnf.GetBoxXFromColumn(1)-Lawnf.GetBoxXFromColumn(0));
        foreach(var z in Enemies())
        {
            if(Math.Abs(z.theZombieRow-row)>1 || Mathf.Abs(z.ColliderCenter.x-point.x)>tile*1.5f)continue;
            bool airborne=IceLordCactusBootstrap.IsFlying(z);
            int damage=NightRoofPlantRules.PopDamage(airborne);
            long before=z.theHealth;
            z.ApplyDamage(DamageType.NormalAll,damage,plant.thePlantType);
            // A native hit can deflate Balloon Zombie while leaving body HP
            // unchanged. Count that first hit, then apply only the missing HP.
            if(airborne && z.theZombieType==ZombieType.BalloonZombie && ColdestNativeContact.IsEnemy(z))
            {
                long lost=Math.Max(0,before-z.theHealth);
                int missing=(int)Math.Max(0,damage-lost);
                if(missing>0)z.ApplyDamage(DamageType.NormalAll,missing,plant.thePlantType);
            }
            if(plant.thePlantType==Hydrogen&&ColdestNativeContact.IsEnemy(z))ColdestNativeContact.Chill(z);
        }
        GameAPP.PlaySound(SoundType.BalloonPop,.2f,1f);
    }
}
public sealed class ReelsnareRuntime:MonoBehaviour
{
    public ReelsnareRuntime(IntPtr p):base(p){}
    private Plant? plant;
    private Animator? animator;
    private int phase;
    private float elapsed;
    private float scan;

    private readonly List<Zombie> chosen=new();
    private sealed class PullState {internal float TargetY,CurrentY;internal int TargetRow;internal bool Done; internal PullState(float y,float target,int row){CurrentY=y;TargetY=target;TargetRow=row;}}
    private readonly Dictionary<IntPtr,PullState> targetRows=new();
    public void OnEnable(){phase=0;elapsed=0;scan=0;chosen.Clear();targetRows.Clear();}
    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    public void Start(){Plugin.Logger.LogInfo("[Night Roof runtime] "+GetType().Name+" start");plant=GetComponent<Plant>();animator=plant?.anim??GetComponentInChildren<Animator>(true);Plugin.Logger.LogInfo("[Night Roof runtime] plant bound="+(plant!=null)+" anim="+(animator!=null));}
    private void Play(string state){animator?.Play("Base Layer."+state,0,0);}
    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    private bool Eligible(Zombie z)=>ColdestNativeContact.IsEnemy(z)&&!IceLordCactusBootstrap.IsFlying(z)&&
        z.theStatus!=ZombieStatus.Boss&&z.theStatus!=ZombieStatus.Miner_digging&&z.theStatus!=ZombieStatus.Bungi_down&&z.theStatus!=ZombieStatus.Bungi_up;
    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    private bool InArea(Zombie z)=>plant!=null&&Eligible(z)&&NightRoofPlantRules.InLureArea(plant.thePlantColumn,plant.thePlantRow,
        Lawnf.GetColumnFromX(z.ColliderCenter.x),z.theZombieRow);
    private bool CanBite(Zombie z,Plant p)
    {
        float tile=Mathf.Abs(Lawnf.GetBoxXFromColumn(1)-Lawnf.GetBoxXFromColumn(0));
        return Eligible(z)&&z.theZombieRow==p.thePlantRow&&!z.isChangingRow&&
            Mathf.Abs(z.ColliderCenter.x-p.transform.position.x)<tile*1.1f;
    }
    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    public void LateUpdate()
    {
        if(!NightRoofNewPlants.Live(plant))return;
        var p=plant!;
        float dt=Time.deltaTime;
        elapsed+=dt;
        if(phase==0)
        {
            scan-=dt;if(scan>0)return;scan=.15f;
            foreach(var z in NightRoofNewPlants.Enemies())
                if(InArea(z)&&(z.theZombieRow!=p.thePlantRow || CanBite(z,p))){phase=1;elapsed=0;animator?.SetBool("attract",true);Play("attract");break;}
            return;
        }
        if(phase==1)
        {
            var candidates=NightRoofNewPlants.Enemies();
            foreach(var z in candidates)
            {
                if(!Eligible(z))continue;
                if(!targetRows.TryGetValue(z.Pointer,out PullState? pull))
                {
                    // Each lure action changes a zombie's lane by one row.
                    // Same-lane enemies walk normally, regardless of range.
                    if(!InArea(z)||z.theZombieRow==p.thePlantRow||z.isChangingRow)continue;
                    int nextRow=z.theZombieRow+Math.Sign(p.thePlantRow-z.theZombieRow);
                    float y=z.transform.position.y;
                    pull=new PullState(y,y+Lawnf.GetBoxYFromRow(nextRow)-Lawnf.GetBoxYFromRow(z.theZombieRow),nextRow);
                    targetRows[z.Pointer]=pull;
                }
                if(pull.Done)continue;
                Vector3 pos=z.transform.position;
                float rowStep=Mathf.Abs(Lawnf.GetBoxYFromRow(1)-Lawnf.GetBoxYFromRow(0));
                pull.CurrentY=Mathf.MoveTowards(pull.CurrentY,pull.TargetY,rowStep*1.8f*dt);
                pos.y=pull.CurrentY; // Never alter horizontal travel.
                if(Mathf.Abs(pull.CurrentY-pull.TargetY)<.025f&&!z.isChangingRow)
                {
                    z.transform.position=pos;
                    if(z.rb!=null)z.rb.position=new Vector2(pos.x,pos.y);
                    if(z.theZombieRow!=pull.TargetRow)z.ChangeRow(pull.TargetRow,true);
                    pull.Done=true;
                }
                z.transform.position=pos;
                if(z.rb!=null)z.rb.position=new Vector2(pos.x,pos.y);
                z.CancelAttack();
            }
            chosen.Clear();
            foreach(var z in candidates)if(CanBite(z,p))chosen.Add(z);
            chosen.Sort((a,b)=>Mathf.Abs(a.ColliderCenter.x-p.transform.position.x).CompareTo(Mathf.Abs(b.ColliderCenter.x-p.transform.position.x)));
            bool moved=true;foreach(var state in targetRows.Values)if(!state.Done){moved=false;break;}
            if(chosen.Count>NightRoofPlantRules.MaxMeals)chosen.RemoveRange(NightRoofPlantRules.MaxMeals,chosen.Count-NightRoofPlantRules.MaxMeals);
            if(chosen.Count>0 && elapsed>=.65f && (moved || elapsed>=1.8f)){phase=2;elapsed=0;targetRows.Clear();animator?.SetBool("attract",false);animator?.SetBool("digest",true);Play("bite");}
            else if((moved && elapsed>=.85f)||elapsed>=3.0f){phase=0;elapsed=0;targetRows.Clear();animator?.SetBool("attract",false);Play("idle");}
            return;
        }
        if(phase==2 && elapsed>=.65f)
        {
            int consumed=0;
            foreach(var z in chosen)
            {
                if(!Eligible(z)||z.theZombieRow!=p.thePlantRow)continue;
                z.TakeDamage(int.MaxValue,p.ToIDamageMaker(),DamageType.MaxDamage,NightRoofNewPlants.Reel,true);
                if(z==null||!z.Alive||z.theHealth<=0)consumed++;
            }
            chosen.Clear();phase=3;elapsed=0;
            Plugin.Logger.LogInfo("[Reelsnare] Bite consumed "+consumed+" zombies.");
            return;
        }
        if(phase==3 && elapsed>=.45f){phase=4;elapsed=0;Play("digest");return;}
        if(phase==4 && elapsed>=NightRoofPlantRules.DigestSeconds){phase=5;elapsed=0;animator?.SetBool("digest",false);Play("recover");return;}
        if(phase==5 && elapsed>=.92f){phase=0;elapsed=0;targetRows.Clear();animator?.SetBool("attract",false);Play("idle");}
    }
}

public sealed class BalloonShroomRuntime:MonoBehaviour
{
    public BalloonShroomRuntime(IntPtr p):base(p){}
    private Plant? plant;
    private Animator? animator;
    private Zombie? target;
    private int phase;
    private float elapsed;
    private Vector3 flightPosition;
    private Board? owningBoard;
    private bool loggedEntry;
    private SpriteRenderer? shadow;
    private float groundY,groundRowOffset,shadowXOffset;
    public void OnEnable(){phase=0;elapsed=0;target=null;owningBoard=null;loggedEntry=false;}
    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    public void Start(){plant=GetComponent<Plant>();animator=plant?.anim??GetComponentInChildren<Animator>(true);if(plant!=null)shadow=NightRoofNewPlants.PrepareShadow(plant);Plugin.Logger.LogInfo("[Balloon family] plant bound="+(plant!=null)+" anim="+(animator!=null));}
    private void Play(string state){animator?.Play("Base Layer."+state,0,0);}
    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    private Zombie? Nearest()
    {
        Zombie? best=null;float nearest=float.MaxValue;
        foreach(var z in NightRoofNewPlants.Enemies())
        {
            float d=((Vector2)z.ColliderCenter-(Vector2)transform.position).sqrMagnitude;
            if(d<nearest){nearest=d;best=z;}
        }
        return best;
    }
    // Flight is a one-shot authored action, not the native periodic shooter
    // loop. After takeoff the board may no longer list it as a static tile plant.
    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    public void LateUpdate()
    {
        if(plant==null||plant.dying||plant.thePlantHealth<=0||GameAPP.theGameStatus!=GameStatus.InGame||Board.Instance==null)return;
        var p=plant!;
        if(!loggedEntry)
        {
            loggedEntry=true;
            Plugin.Logger.LogInfo("[Balloon family] entry active="+p.Active+" listed="+Bamboom.IsOnBoard(p)+" type="+(int)p.thePlantType);
        }
        if(phase<2&&!Bamboom.IsOnBoard(p)&&p.board!=Board.Instance)return;
        if(phase>=2&&owningBoard!=Board.Instance)return;
        float dt=Time.deltaTime;elapsed+=dt;
        if(shadow!=null&&phase<2){shadow.sortingOrder=NightRoofShadowRules.NativeOrder;shadow.color=new Color(0,0,0,1);}
        if(phase==0)
        {
            if(elapsed<1f)return;
            elapsed=0;target=Nearest();if(target==null)return;
            phase=1;Play("inflate"); GameAPP.PlaySound(SoundType.BalloonInflate,.2f,1f);
            Plugin.Logger.LogInfo("[Balloon family] Inflate; target row="+target.theZombieRow);
            return;
        }
        if(phase==1 && elapsed>=1f)
        {
            phase=2;elapsed=0;
            owningBoard=Board.Instance;flightPosition=transform.position;
            if(shadow!=null){groundY=shadow.transform.position.y; groundRowOffset=groundY-Lawnf.GetBoxYFromRow(p.thePlantRow);shadowXOffset=shadow.transform.position.x-flightPosition.x;}
            p.freeMoving=true;Play("fly");
            Plugin.Logger.LogInfo("[Balloon family] takeoff "+flightPosition);
            return;
        }
        if(phase==2)
        {
            if(!ColdestNativeContact.IsEnemy(target))target=Nearest();
            if(target==null)return;
            var point=target.ColliderCenter;
            float tile=Mathf.Abs(Lawnf.GetBoxXFromColumn(1)-Lawnf.GetBoxXFromColumn(0));
            var dest=new Vector3(point.x,point.y,flightPosition.z);
            float distanceBefore=Vector3.Distance(flightPosition,dest);
            var next=Vector3.MoveTowards(flightPosition,dest,tile*2.7f*dt);
            groundY=NightRoofShadowRules.GroundY(groundY,Lawnf.GetBoxYFromRow(target.theZombieRow)+groundRowOffset,Vector3.Distance(flightPosition,next),distanceBefore);
            flightPosition=next;
            // Maintain an independent world position rather than letting
            // static tile anchoring undo the displacement each tick.
            transform.position=flightPosition;
            if(shadow!=null)
            {
                var ground=shadow.transform.position;ground.x=flightPosition.x+shadowXOffset;ground.y=groundY;shadow.transform.position=ground;
                shadow.sortingOrder=NightRoofShadowRules.NativeOrder;shadow.color=new Color(0,0,0,.65f);
            }
            if(Vector2.Distance(flightPosition,dest)>tile*.28f)return;
            phase=3;elapsed=0;Play("pop");
            var row=target.theZombieRow;
            NightRoofNewPlants.Pop(p,point,row);
            Plugin.Logger.LogInfo("["+NightRoofNewPlants.Label(p.thePlantType)+"] Popped at row "+row);
            return;
        }
        if(phase==3&&elapsed>=.50f){phase=4;Play("spent");p.Die(Plant.DieReason.BySelf);}
    }
}