using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using UnityEngine;
using PlantsPlus.Plants;
using PlantsPlus.Core;

namespace PlantsPlus.Core
{
    // Integer tenths avoid a float comparison missing the 0.5-second burst.
    internal sealed class GlacialSalvoCycle
    {
        internal int Tenths { get; private set; } = 10;
        internal int Completed { get; private set; }
        internal bool IsBurst(bool overdrive) => overdrive ? (Completed + 1) % 5 == 0 : Tenths == 5;
        internal float Interval => Tenths * .1f;
        internal void Complete(bool overdrive, bool burst)
        {
            if (overdrive)
            {
                Completed = (Completed + 1) % 5;
                Tenths = Math.Max(5, Tenths - 1);
            }
            else
            {
                Completed = 0;
                Tenths = burst ? 15 : Math.Max(5, Tenths - 1);
            }
        }
    }

    internal static class GatlingTricepeaterBootstrap
    {
        internal const int ID=6095, Damage=20, Health=300, Cost=500;
        internal const float Recharge=25f;
        internal static PlantType Kind => (PlantType)ID;
        private static bool registered;
        internal static int OverdriveID {get; private set;} = -1;
        internal static int AbsoluteZeroID {get; private set;} = -1;
        internal static bool HasOverdrive()=>OverdriveID>=0 && Lawnf.TravelUltimate((UltiBuff)OverdriveID);
        internal static bool HasAbsoluteZero()=>AbsoluteZeroID>=0 && Lawnf.TravelUltimate((UltiBuff)AbsoluteZeroID);
        private static string Description(bool overdrive)
        {
            string title=overdrive?LocalizationBridge.Select("冰川超频","Glacial Overdrive","Surcadence glaciaire"):LocalizationBridge.Select("绝对零度","Absolute Zero","Zéro absolu");
            string text=overdrive?LocalizationBridge.Select(
                "三线加特林不再重置射速，每五轮进行三倍齐射。解锁寒冰三线火炬：每点燃30枚子弹，接下来5秒内三倍复制。",
                "Gatling Tricepeater keeps its fire rate and triples every fifth salvo. Unlocks Frostriwood: every 30 ignitions trigger triple duplication for 5 seconds.",
                "Gatling Tricepeater conserve sa cadence et triple chaque cinquième salve. Débloque Frostriwood : toutes les 30 ignitions, duplication triple pendant 5 secondes."):
                LocalizationBridge.Select(
                "50%概率发射冰豌豆，终极齐射必定发射冰豌豆；冰豌豆对冻结僵尸造成5倍伤害。寒冰三线火炬可冰焰点燃其他远征弹药；寒冰豌豆和冰豌豆分别有10%和20%概率变成瞬间冻住目标的特殊冰豌豆。",
                "50% ice peas, guaranteed during the ultimate salvo. Ice peas deal 5× damage to frozen zombies. Frostriwood frost-ignites other Odyssey projectiles; snow and ice peas have a 10% or 20% chance to become instantly freezing special ice peas.",
                "50 % de pois glacés, garantis durant la salve ultime. Ils infligent 5× les dégâts aux zombies gelés. Frostriwood enflamme par le givre les autres projectiles Odyssey ; les pois de neige et glacés ont respectivement 10 % et 20 % de chance de devenir des pois spéciaux gelant instantanément.");
            return "<align=center><size=24>["+title+"]</size></align>\n<align=left><size=20>"+text+"</size></align>";
        }
        internal static void RegisterModifiers()
        {
            if(OverdriveID<0)
            {
                OverdriveID=CustomCore.RegisterCustomBuff(Description(true),BuffType.UltimateBuff,()=>true,0,Kind,true,Kind,1,default);
                CustomCore.SetCustomBuffAlmanacType(BuffType.UltimateBuff,OverdriveID,AlmanacBuffType.StrongUltimate,Kind);
            }
            if(AbsoluteZeroID<0)
            {
                AbsoluteZeroID=CustomCore.RegisterCustomBuff(Description(false),BuffType.UltimateBuff,()=>true,0,Kind,true,Kind,1,default);
                CustomCore.SetCustomBuffAlmanacType(BuffType.UltimateBuff,AbsoluteZeroID,AlmanacBuffType.StrongUltimate,Kind);
            }
            // Exactly two shared buff IDs. The alternate uses the same unlocks, not a second roll.
            var alt=(PlantType)FrostriwoodBootstrap.ID;
            if(!CustomCore.CustomPlantInfo.ContainsKey(alt))CustomCore.CustomPlantInfo[alt]=new List<(BuffType,int)>();
            foreach(int id in new[]{OverdriveID,AbsoluteZeroID})
                if(!CustomCore.CustomPlantInfo[alt].Contains((BuffType.UltimateBuff,id)))
                    CustomCore.CustomPlantInfo[alt].Add((BuffType.UltimateBuff,id));
        }
        internal static void RefreshModifierTexts()
        {
            foreach(var pair in new[]{(OverdriveID,true),(AbsoluteZeroID,false)})
            {
                int id=pair.Item1;if(id<0)continue;string text=Description(pair.Item2);
                if(CustomCore.CustomUltimateBuffs.TryGetValue(id,out var old))CustomCore.CustomUltimateBuffs[id]=(old.Item1,text,old.Item3);
                var key=(BuffType.UltimateBuff,id);
                if(CustomCore.CustomBuffText.ContainsKey(key))CustomCore.CustomBuffText[key]=text;
                if(CustomCore.CustomBuffs.TryGetValue(key,out var def))CustomCore.CustomBuffs[key]=(text,def.Item2,def.Item3);
                if(TravelDictionary.ultimateBuffsText.ContainsKey((UltiBuff)id))TravelDictionary.ultimateBuffsText[(UltiBuff)id]=text;
            }
        }
        internal static void PublishStrong(PlantType kind,PlantType alt,TravelUnlocks unlock)
        {
            if(!CustomCore.CustomPlants.ContainsKey(kind))return;
            if(!CustomCore.CustomUltimatePlants.Contains(kind))CustomCore.AddUltimatePlant(kind);
            if(!CustomCore.CustomStrongUltimatePlants.ContainsKey(kind))CustomCore.RegisterCustomStrongUltimatePlant(kind,(int)unlock);
            if(!TravelDictionary.PlantInfo.ContainsKey(kind))TravelDictionary.PlantInfo.Add(kind,new Il2CppSystem.ValueTuple<
                Il2CppSystem.Nullable<PlantType>,Il2CppSystem.Object,Il2CppSystem.Object,bool>(new Il2CppSystem.Nullable<PlantType>(alt),null!,null!,true));
            else {var entry=TravelDictionary.PlantInfo[kind];entry.Item1=new Il2CppSystem.Nullable<PlantType>(alt);entry.Item4=true;TravelDictionary.PlantInfo[kind]=entry;}
            if(!TravelDictionary.allStrongUltimtePlant.Contains(kind))TravelDictionary.allStrongUltimtePlant.Add(kind);
        }
        internal static void OnStart()
        {
            if(registered)return;
            var bundle=CustomCore.GetAssetBundle(typeof(GatlingTricepeaterBootstrap).Assembly,"PlantsPlus.Resources.AssetBundles.gatlingtricepeater");
            var model=bundle?.GetAsset<GameObject>("GatlingTricepeaterPrefab");var preview=bundle?.GetAsset<GameObject>("GatlingTricepeaterPreview");
            if(bundle==null || model==null || preview==null)throw new InvalidOperationException("Gatling Tricepeater exported bundle missing");
            model.tag="Plant";preview.tag="Preview"; model.transform.localPosition=Vector3.zero;
            V11PlantsBootstrap.IsolateAnimationClips(bundle,model,"Gatling Tricepeater","idle_attached","head1","head2","head3","shoot1_fitted","shoot2_fitted","shoot2_s_fitted","shoot3_fitted");
            NativePlantRegistration.Register(ID,model,preview,new(){((int)PlantType.IceThreePeater,(int)PlantType.SnowGatling),((int)PlantType.SnowGatling,(int)PlantType.IceThreePeater)},1f,0f,Damage,Health,Recharge,Cost,"Shooter",Il2CppType.Of<GatlingTricepeater>());
            registered=true;PublishStrong(Kind,(PlantType)FrostriwoodBootstrap.ID,TravelUnlocks.UltimateGatling);RegisterModifiers();
            if(!CustomCore.TypeMgrExtra.IsIcePlant.Contains(Kind))CustomCore.TypeMgrExtra.IsIcePlant.Add(Kind);
        }
        internal static void OnGameInit()
        {
            if(!registered)return;
            PublishStrong(Kind,(PlantType)FrostriwoodBootstrap.ID,TravelUnlocks.UltimateGatling);RefreshModifierTexts();
            var prefabs=GameAPP.resourcesManager?.plantPrefabs;if(prefabs!=null&&prefabs.ContainsKey(Kind))Configure(prefabs[Kind]);
        }
        internal static void Configure(GameObject go)
        {
            var shooter=go.GetComponent<Shooter>();if(shooter==null)return;
            shooter.anim=V11PlantsBootstrap.ApplyExactLocalAnimationController(go,"Gatling Tricepeater")??go.GetComponentInChildren<Animator>(true);
            shooter.axis=go.transform.Find("Shadow")??go.transform;
            if(shooter.rb==null)shooter.rb=go.GetComponent<Rigidbody2D>();
            if(shooter.shoot==null)shooter.shoot=Marker(go,2)??go.transform;
            var prefabs=GameAPP.resourcesManager?.plantPrefabs;
            var donor=prefabs!=null&&prefabs.ContainsKey(PlantType.IceThreePeater)?prefabs[PlantType.IceThreePeater].GetComponent<Plant>():null;
            if(donor!=null){shooter.plantTag=donor.plantTag;shooter.bulletLayer=donor.bulletLayer;shooter.zombieLayer=donor.zombieLayer;shooter.plantLayer=donor.plantLayer;shooter.potLayer=donor.potLayer;}
            NightRoofNewPlants.PrepareShadow(shooter);
        }
        internal static Transform? Marker(GameObject root,int n)
        {
            foreach(var t in root.GetComponentsInChildren<Transform>(true))if(t!=null&&t.name=="ShootMarker"+n)return t;
            return null;
        }
        // Return each adjacent lane's nearest valid forward target; unused heads
        // are reassigned to the closest occupied lane, never an empty lane.
        internal static Zombie?[] Targets(int row,Vector3 origin,Team team)
        {
            var nearest=new Zombie?[3];var distances=new[]{float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity};
            var candidates=Board.Instance?.zombieArray;if(candidates==null)return nearest;
            for(int i=0;i<candidates.Count;i++)
            {
                var z=candidates[i];if(!ColdestNativeContact.IsEnemy(z)||z.Team==team||IceLordCactusBootstrap.IsFlying(z))continue;
                int slot=z.theZombieRow-row+1;if(slot<0||slot>2)continue;
                var point=z.ColliderCenter;if(point.x<origin.x-.15f)continue;
                float d=(new Vector2(origin.x,origin.y)-point).sqrMagnitude;
                if(d<distances[slot]){nearest[slot]=z;distances[slot]=d;}
            }
            for(int i=0;i<3;i++)if(nearest[i]==null)
            {
                int best=-1;
                for(int j=0;j<3;j++)if(nearest[j]!=null&&!float.IsPositiveInfinity(distances[j]) && (best<0||Math.Abs(i-j)<Math.Abs(i-best)||Math.Abs(i-j)==Math.Abs(i-best)&&distances[j]<distances[best]))best=j;
                if(best>=0)nearest[i]=nearest[best];
            }
            return nearest;
        }
        // Aim at the selected lane, not at a moving zombie. Native Threepeater
        // movement enters that row and then travels along it; no tracking target.
        internal static Bullet? Launch(Plant owner, Vector3 origin,Zombie z,bool ice,int head)
        {
            var creator=CreateBullet.Instance;if(creator==null)return null;
            var way=head==1&&z.theZombieRow==owner.thePlantRow?BulletMoveWay.MoveRight:BulletMoveWay.MoveRight_threePeater;
            var b=creator.SetBullet(origin.x,origin.y,z.theZombieRow,ice?BulletType.Bullet_extremeSnowPea:BulletType.Bullet_snowPea,way,false);
            if(b==null)return null;
            b.Damage=owner.attackDamage>0?owner.attackDamage:Damage;b.from=owner;b.fromType=owner.thePlantType;b.Team=owner.Team;b.shootingLevel=owner.shootingLevel;
            b.targetZombie=null!;return b;
        }
        [HarmonyPatch(typeof(Plant),"PlantShootUpdate")]
        private static class StopNativePlantShoot{[HarmonyPrefix] private static bool Prefix(Plant __instance)=>__instance==null||__instance.thePlantType!=Kind;}
        [HarmonyPatch(typeof(Shooter),nameof(Shooter.AnimShoot))]
        private static class StopNativeAnimShot{[HarmonyPrefix] private static bool Prefix(Shooter __instance,ref Bullet __result){if(__instance==null||__instance.thePlantType!=Kind)return true;__result=null!;return false;}}
        [HarmonyPatch(typeof(Shooter),"Shoot1")]
        private static class StopNativeShot{[HarmonyPrefix] private static bool Prefix(Shooter __instance,ref Bullet __result){if(__instance==null||__instance.thePlantType!=Kind)return true;__result=null!;return false;}}
    }
}

namespace PlantsPlus.Plants
{
    public sealed class GatlingTricepeater : MonoBehaviour
    {
        public const int ID=GatlingTricepeaterBootstrap.ID;
        public GatlingTricepeater(IntPtr ptr):base(ptr){}
        private Shooter? owner;private Animator? animator;private Transform?[] muzzles=new Transform?[3];
        private GlacialSalvoCycle cycle=new();private float elapsed,shotClipDuration=1.8f,scan;private int wave;private bool firing,burst,overdrive,absolute,emitted;
        // Original shoot2_fitted clip event indices 1,3,5. Those are the
        // visible recoil beats; each releases one shot/head (three in burst).
        private static readonly float[] ShotTimes={.6666667f,1.0666667f,1.4666667f};
        public void Start()
        {
            GatlingTricepeaterBootstrap.Configure(gameObject);owner=GetComponent<Shooter>();animator=owner?.anim;
            for(int i=0;i<3;i++)muzzles[i]=GatlingTricepeaterBootstrap.Marker(gameObject,i+1);
            // Row numbers increase downwards. Match muzzle height to lane order,
            // independent of the authored marker numbering.
            if(muzzles[0]!=null&&muzzles[1]!=null&&muzzles[2]!=null)
                Array.Sort(muzzles,(a,b)=>b!.position.y.CompareTo(a!.position.y));
            if(animator?.runtimeAnimatorController!=null)foreach(var clip in animator.runtimeAnimatorController.animationClips)
                if(clip!=null&&clip.name=="shoot2_fitted")shotClipDuration=clip.length;
        }
        public void OnEnable(){cycle=new();elapsed=0;scan=0;wave=0;firing=false;}
        [MethodImpl(MethodImplOptions.NoInlining|MethodImplOptions.NoOptimization)]
        public void Update()
        {
            if(!NightRoofNewPlants.Live(owner))return;
            MetadataPatchBootstrap.EnsureIceOdysseyGameplay();
            var p=owner!;float dt=Time.deltaTime;if(dt<=0)return;
            if(!firing)
            {
                scan-=dt;if(scan>0)return;scan=.05f;
                var targets=GatlingTricepeaterBootstrap.Targets(p.thePlantRow,p.transform.position,p.Team);
                if(targets[0]==null&&targets[1]==null&&targets[2]==null)return;
                overdrive=GatlingTricepeaterBootstrap.HasOverdrive();absolute=GatlingTricepeaterBootstrap.HasAbsoluteZero();burst=cycle.IsBurst(overdrive);
                elapsed=0;wave=0;firing=true;emitted=false;
                if(animator!=null)
                {
                    animator.SetFloat("Speed",shotClipDuration/cycle.Interval);animator.SetBool("shooting",false);animator.SetTrigger("shoot");
                    for(int i=1;i<=3;i++)if(animator.layerCount>i)animator.Play("head"+i+".shoot",i,0f);
                }
            }
            elapsed+=dt;
            while(wave<3 && elapsed>=ShotTimes[wave]/shotClipDuration*cycle.Interval)
            {
                var targets=GatlingTricepeaterBootstrap.Targets(p.thePlantRow,p.transform.position,p.Team);
                for(int h=0;h<3;h++)if(targets[h]!=null)
                {
                    var pos=muzzles[h]!=null?muzzles[h]!.position:p.transform.position;
                    for(int shot=0;shot<(burst?3:1);shot++)
                    {
                        bool ice=absolute&&(burst||UnityEngine.Random.value<.5f);
                        if(GatlingTricepeaterBootstrap.Launch(p,pos,targets[h]!,ice,h)!=null)emitted=true;
                    }
                }
                if(emitted)GameAPP.PlaySound(UnityEngine.Random.Range(3,5),.5f,1f);wave++;
            }
            if(elapsed>=cycle.Interval)
            {
                if(emitted)cycle.Complete(overdrive,burst);firing=false;scan=0;
                if(animator!=null){animator.ResetTrigger("shoot");animator.SetBool("shooting",false);animator.SetFloat("Speed",1f);}
            }
        }
    }
}

