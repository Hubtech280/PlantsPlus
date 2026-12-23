using System;
using System.Collections.Generic;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace PlantsPlus.Core
{
    internal static class DeluxMortarRules
    {
        internal static bool Diamond(int index, bool targeting) =>
            targeting ? index % 3 != 0 : index % 3 == 2;
        internal static int ShellDamage(int golden, bool diamond) =>
            diamond ? (int)Math.Min(int.MaxValue, (long)golden * 2) : golden;
    }

    internal static class DeluxMortarBootstrap
    {
        internal const int ID=790, FallbackDamage=300, Health=1000, SunCost=1000;
        internal const float Reload=35f, CardRecharge=50f, ColdDuration=10f;
        internal const int CoffeeExtraShells=2;
        private const string Label="Delux Mortar";
        private static PlantType Kind => (PlantType)ID;
        private static bool registered;
        internal static int GildedBarrageBuffID {get; private set;}=-1;
        internal static int DiamondTargetingBuffID {get; private set;}=-1;
        private static Sprite? diamondSprite;
        private static readonly Dictionary<IntPtr, MortarState> plants=new();
        private static readonly Dictionary<IntPtr, Shell> shells=new();

        [ThreadStatic] private static ShotScope? shotScope;
        [ThreadStatic] private static DispersionScope? dispersionScope;
        [ThreadStatic] private static Impact? impact;
        private sealed class MortarState
        {
            internal int Index, Pending;
            internal bool RechargeAfterShot;
            internal bool HasCurrentTarget;
            internal Vector2 LastTarget;
        }
        private sealed class ShotScope
        {
            internal MelonCannon Plant=null!;
            internal MortarState State=null!;
            internal bool Global, Guided;
            internal Vector3 OriginalTarget;
            internal ShotScope? Prior;
            internal readonly List<Shell> Created=new();
        }
        // The animation launches four carriers, each with native
        // BulletStatus.Melon_cannon. Later CannonBulletUpdate creates ten
        // independently falling melons per carrier. Only those children
        // and Coffee Bean extras count toward the gold/diamond ratio.
        private sealed class DispersionScope
        {
            internal Shell Carrier=null!;
            internal DispersionScope? Prior;
            internal readonly List<Shell> Children=new();
        }
        private sealed class Shell
        {
            internal Bullet Bullet=null!;
            internal Plant Source=null!;
            internal bool Diamond,Global,Guided,Impacted,Carrier,Dispersed;
            internal MortarState State=null!;
            internal Board? Board;
            internal int BaseDamage;
            internal SpriteRenderer? Renderer;
            internal Sprite? OriginalSprite;
            internal Vector3 OriginalScale;
            internal Color OriginalColor;
        }
        private sealed class Impact
        {
            internal Shell Shell=null!;
            internal Board? Board;
            internal int Damage;
            internal Vector2 Position;
            internal Impact? Prior;
            internal readonly HashSet<IntPtr> Damaged=new();
        }

        internal static void OnStart()
        {
            if(registered)return;
            if(Enum.IsDefined(typeof(PlantType),ID)||CustomCore.CustomPlantTypes.Contains(Kind)||CustomCore.CustomPlants.ContainsKey(Kind))
                throw new InvalidOperationException("Delux Mortar ID collision: "+ID);
            var bundle=CustomCore.GetAssetBundle(typeof(DeluxMortarBootstrap).Assembly,"PlantsPlus.Resources.AssetBundles.delux_mortar");
            var model=bundle?.GetAsset<GameObject>("DeluxMortarPrefab");
            var preview=bundle?.GetAsset<GameObject>("DeluxMortarPreview");
            if(model==null||preview==null)throw new InvalidOperationException("Delux Mortar authored prefabs missing.");
            V11PlantsBootstrap.IsolateAnimationClips(bundle!,model,Label,"idle","idle2","shooting");
            model.tag="Plant"; preview.tag="Preview";
            model.transform.localPosition=Vector3.zero;
            NativePlantRegistration.Register(ID,model,preview,new List<(int,int)>{
                ((int)PlantType.MelonCannon,(int)PlantType.GoldIceShroom),
                ((int)PlantType.GoldIceShroom,(int)PlantType.MelonCannon)
            },Reload,0f,FallbackDamage,Health,CardRecharge,SunCost,"MelonCannon",Il2CppType.Of<Plants.DeluxMortarModel>());
            registered=true;
            Flags();
            RegisterModifiers();
            RegisterOdyssey();
            Plugin.Logger.LogInfo("[Delux Mortar] Registered authored rig + native MelonCannon | ID=790");
        }
        private static void Flags()
        {
            if(!CustomCore.TypeMgrExtra.DoubleBoxPlants.Contains(Kind))CustomCore.TypeMgrExtra.DoubleBoxPlants.Add(Kind);
            TypeData.DoubleBoxPlants?.Add(Kind);
            if(!CustomCore.TypeMgrExtra.UncrashablePlants.Contains(Kind))CustomCore.TypeMgrExtra.UncrashablePlants.Add(Kind);
        }
        private static void RegisterOdyssey()
        {
            if(!CustomCore.CustomUltimatePlants.Contains(Kind))CustomCore.AddUltimatePlant(Kind);
            if(!CustomCore.CustomStrongUltimatePlants.ContainsKey(Kind))
                CustomCore.RegisterCustomStrongUltimatePlant(Kind,(int)TravelUnlocks.UltimateCannon);
            if(!TravelDictionary.allStrongUltimtePlant.Contains(Kind))TravelDictionary.allStrongUltimtePlant.Add(Kind);
            if(!TravelDictionary.PlantInfo.ContainsKey(Kind))TravelDictionary.PlantInfo.Add(Kind,new Il2CppSystem.ValueTuple<
                Il2CppSystem.Nullable<PlantType>,Il2CppSystem.Object,Il2CppSystem.Object,bool>(
                new Il2CppSystem.Nullable<PlantType>(Kind),null!,null!,true));
            else TravelDictionary.PlantInfo[Kind].Item4=true;
        }
        private static void RegisterModifiers()
        {
            if(GildedBarrageBuffID<0)
            {
                GildedBarrageBuffID=CustomCore.RegisterCustomBuff(
                    "<align=center><size=24>[Gilded Barrage]</size></align>\n"+
                    "<align=left><size=20>Melon impacts damage every zombie on the lawn. Feeding a Coffee Bean to a ready or firing Delux Mortar adds 2 melons to its barrage.</size></align>",
                    BuffType.UltimateBuff,()=>true,0,Kind,true,Kind,1,default);
                CustomCore.SetCustomBuffAlmanacType(BuffType.UltimateBuff,GildedBarrageBuffID,AlmanacBuffType.StrongUltimate,Kind);
            }
            if(DiamondTargetingBuffID<0)
            {
                DiamondTargetingBuffID=CustomCore.RegisterCustomBuff(
                    "<align=center><size=24>[Diamond Targeting]</size></align>\n"+
                    "<align=left><size=20>Two thirds of the melons become diamond melons. The barrage aims at the zombie with the highest current health, including armor.</size></align>",
                    BuffType.UltimateBuff,()=>true,0,Kind,true,Kind,1,default);
                CustomCore.SetCustomBuffAlmanacType(BuffType.UltimateBuff,DiamondTargetingBuffID,AlmanacBuffType.StrongUltimate,Kind);
            }
        }
        internal static bool HasGildedBarrage()=>GildedBarrageBuffID>=0&&Lawnf.TravelUltimate((UltiBuff)GildedBarrageBuffID);
        internal static bool HasDiamondTargeting()=>DiamondTargetingBuffID>=0&&Lawnf.TravelUltimate((UltiBuff)DiamondTargetingBuffID);
        internal static void OnGameInit()
        {
            if(!registered)return;
            Flags(); RegisterOdyssey();
            var prefabs=GameAPP.resourcesManager?.plantPrefabs;
            if(prefabs!=null&&prefabs.ContainsKey(Kind))
            {
                Configure(prefabs[Kind]);
                if(prefabs.ContainsKey(PlantType.MelonCannon))
                {
                    var donor=prefabs[PlantType.MelonCannon].GetComponent<CobCannon>();
                    var cannon=prefabs[Kind].GetComponent<CobCannon>();
                    if(donor!=null&&cannon!=null)cannon.firstLoad=donor.firstLoad;
                }
            }
            var bulletPrefabs=GameAPP.resourcesManager?.bulletPrefabs;
            if(bulletPrefabs!=null&&bulletPrefabs.ContainsKey(BulletType.Bullet_winterMelon))
                diamondSprite=MainRenderer(bulletPrefabs[BulletType.Bullet_winterMelon])?.sprite;
        }
        internal static void Configure(GameObject obj)
        {
            var p=obj.GetComponent<Plant>();if(p==null)return;
            p.anim=obj.GetComponentInChildren<Animator>(true);p.rb=obj.GetComponent<Rigidbody2D>();
            var anchor=obj.transform.Find("Shoot");if(anchor!=null)p.shoot=anchor;
            var ground=obj.transform.Find("Shadow");if(ground!=null)p.axis=ground;
            var prefabs=GameAPP.resourcesManager?.plantPrefabs;
            if(prefabs!=null&&prefabs.ContainsKey(PlantType.MelonCannon))
            {
                var native=prefabs[PlantType.MelonCannon].GetComponent<Plant>();
                if(native!=null)
                {
                    var tag=native.plantTag;tag.doubleBoxPlant=true;p.plantTag=tag;p.size=native.size;
                    var nativeAxis=native.axis??native.transform.Find("Shadow")??native.transform;
                    if(ground!=null)ground.localPosition=native.transform.InverseTransformPoint(nativeAxis.position);
                    p.zombieLayer=Plants.SpeedyVariantMath.RuntimeMask(p.zombieLayer.value,native.zombieLayer.value,LayerMask.GetMask("Zombie"));
                    p.bulletLayer=native.bulletLayer;p.plantLayer=native.plantLayer;p.potLayer=native.potLayer;
                }
            }
            if(p.board==null&&Board.Instance!=null)p.board=Board.Instance;
            V11PlantsBootstrap.ApplyLocalAnimationController(obj,Label);
        }
        private static MortarState State(Plant p)
        {
            if(!plants.TryGetValue(p.Pointer,out var state)){state=new MortarState();plants[p.Pointer]=state;}
            return state;
        }
        internal static void Forget(GameObject obj)
        {
            var p=obj.GetComponent<Plant>();if(p!=null)plants.Remove(p.Pointer);
        }
        internal static void Update(GameObject obj)
        {
            var cannon=obj.GetComponent<MelonCannon>();
            if(cannon==null||!plants.TryGetValue(cannon.Pointer,out var state)||!state.RechargeAfterShot)return;
            if(!IsShooting(cannon))
            {state.RechargeAfterShot=false;ReloadNow(cannon);}
        }
        private static bool IsShooting(Plant p)
        {
            return p.anim!=null&&
                (p.anim.GetCurrentAnimatorStateInfo(0).IsName("shooting")||
                 (p.anim.IsInTransition(0)&&p.anim.GetNextAnimatorStateInfo(0).IsName("shooting")));
        }
        private static void ReloadNow(CobCannon p)
        {
            p.avaliable=true;
            p.thePlantAttackCountDown=0f;
            p.SetAttributeCountdown(0f);
            if(p.anim!=null){p.anim.ResetTrigger("shoot");p.anim.SetTrigger("charge");}
        }
        private static int GoldBeanPrice()
        {
            // Use the existing Golden Ice-shroom Gold Bean tariff if the game
            // exposes it. Unsupported donor tariff falls back to native minimum.
            var priceMethod=AccessTools.Method(typeof(Money),"GetSuperSkillCost",new[]{typeof(PlantType)});
            try{
                if(priceMethod?.Invoke(null,new object[]{PlantType.GoldIceShroom}) is int p&&p>=500)return p;
            }catch(Exception e){Plugin.Logger.LogWarning("[Delux Mortar] Native bean tariff unavailable: "+e.Message);}
            return 500;
        }
        private static bool TryUseGoldBean(Mouse mouse)
        {
            if(mouse==null||mouse.mouseItemType!=MouseItemType.Bean)return false;
            var board=Board.Instance;if(board==null||GameAPP.theGameStatus!=GameStatus.InGame)return false;
            var all=mouse.GetPlantsOnMouse();if(all==null)return false;
            foreach(var p in all)
            {
                if(p==null||p.thePlantType!=Kind||p.dying)continue;
                var cannon=p.TryCast<MelonCannon>();if(cannon==null)return false;
                var state=State(cannon);
                if(cannon.avaliable||state.RechargeAfterShot)return true;
                int price=GoldBeanPrice();if(board.theMoney<price)return true;
                board.UseMoney(price);
                if(IsShooting(cannon))state.RechargeAfterShot=true;else ReloadNow(cannon);
                mouse.ClearItemOnMouse(true);
                Plugin.Logger.LogInfo("[Delux Mortar] Gold Bean instant reload | cost="+price);
                return true;
            }
            return false;
        }
        private static Zombie? Strongest(Board? board)
        {
            Zombie? best=null;long score=-1;
            var all=Lawnf.GetAllZombies(false);if(all==null)return null;
            foreach(var z in all)
            {
                if(z==null||!z.Alive||z.theHealth<=0||z.isMindControlled||z.board!=board)continue;
                long health=z.theHealth+Math.Max(0,z.theFirstArmorHealth)+(long)Math.Max(0,z.theSecondArmorHealth);
                if(health>score){score=health;best=z;}
            }
            return best;
        }
        private static SpriteRenderer? MainRenderer(GameObject obj)
        {
            foreach(var renderer in obj.GetComponentsInChildren<SpriteRenderer>(true))
                if(renderer!=null&&renderer.sprite!=null&&!renderer.name.Equals("Shadow",StringComparison.OrdinalIgnoreCase))
                    return renderer;
            return null;
        }
        private static void RestoreVisual(Shell shell)
        {
            if(shell.Renderer!=null)
            {
                shell.Renderer.sprite=shell.OriginalSprite;
                shell.Renderer.transform.localScale=shell.OriginalScale;
                shell.Renderer.color=shell.OriginalColor;
                shell.Renderer=null;
            }
        }
        private static void FinishShell(Shell shot)
        {
            var b=shot.Bullet;if(b==null)return;
            b.from=shot.Source!=null?shot.Source:null;
            b.fromType=Kind;
            b.Damage=DeluxMortarRules.ShellDamage(shot.BaseDamage,shot.Diamond);
            if(shot.Carrier)
            {
                Plugin.Logger.LogInfo("[Delux Mortar] Carrier launched | native status="+b.theStatus+" | target="+b.cannonPos);
                return;
            }
            if(shot.Guided)
            {
                var target=Strongest(shot.Board);
                if(target!=null)
                {
                    b.cannonPos=target.centerPosition;
                    b.theBulletRow=target.theZombieRow;
                    CreateBullet.Instance?.SetLayer(b,b.theBulletRow);
                }
            }
            if(shot.Diamond)
            {
                var renderer=MainRenderer(b.gameObject);
                if(renderer!=null)
                {
                    shot.Renderer=renderer;shot.OriginalSprite=renderer.sprite;
                    shot.OriginalScale=renderer.transform.localScale;shot.OriginalColor=renderer.color;
                    if(diamondSprite!=null)
                    {
                        var oldBounds=renderer.sprite.bounds.size;
                        var newBounds=diamondSprite.bounds.size;
                        renderer.sprite=diamondSprite;
                        if(newBounds.x>.001f&&oldBounds.x>.001f)
                            renderer.transform.localScale=shot.OriginalScale*(oldBounds.x/newBounds.x);
                    }
                    renderer.color=new Color(.8f,1f,1.15f,shot.OriginalColor.a);
                }
            }
            Plugin.Logger.LogInfo("[Delux Mortar] Shell="+(shot.Diamond?"diamond":"gold")+" | damage="+b.Damage+" | global="+shot.Global+" | target="+b.cannonPos);
        }
        private static Shell NewShell(Bullet bullet,Plant source,MortarState state,Board? board,
            bool global,bool guided,int baseDamage,bool carrier)
        {
            if(shells.TryGetValue(bullet.Pointer,out var previous))RestoreVisual(previous);
            bool diamond=!carrier&&DeluxMortarRules.Diamond(state.Index,guided);
            if(!carrier)state.Index=(state.Index+1)%3;
            var result=new Shell{Bullet=bullet,Source=source,State=state,Board=board,
                BaseDamage=baseDamage,Carrier=carrier,Diamond=diamond,Global=global,Guided=guided};
            shells[bullet.Pointer]=result;
            return result;
        }
        private static Shell NewShell(Bullet bullet,ShotScope scope,bool carrier)
        {
            int damage=scope.Plant.attackDamage>0?scope.Plant.attackDamage:FallbackDamage;
            return NewShell(bullet,scope.Plant,scope.State,scope.Plant.board,
                scope.Global,scope.Guided,damage,carrier);
        }
        private static void FireCoffeeExtras(ShotScope scope,Vector2 target)
        {
            int count=scope.State.Pending;
            if(count<=0)return;
            var source=scope.Plant;
            if(source==null||source.dying||source.shoot==null)return;
            for(int i=0;i<count;i++)
            {
                var origin=source.shoot.position;
                var shot=CreateBullet.Instance.SetBullet(origin.x,origin.y,source.thePlantRow,
                    BulletType.Bullet_goldMelonCannon,BulletMoveWay.Cannon,false);
                if(shot==null)break;
                shot.from=source;shot.fromType=Kind;shot.shootingLevel=source.shootingLevel;
                shot.cannonPos=target;
                // Extras are already individual falling melons, not another
                // Melon_cannon carrier (which would incorrectly add ten).
                shot.theStatus=BulletStatus.Default;
                var extra=NewShell(shot,scope,false);FinishShell(extra);
                scope.State.Pending--;
            }
        }
        [HarmonyPatch(typeof(Lawnf),nameof(Lawnf.GetPlantPosition))]
        private static class NativePosition
        {
            [HarmonyPrefix,HarmonyPriority(Priority.Last)]private static void Prefix(ref PlantType __3)
            {if(__3==Kind)__3=PlantType.MelonCannon;}
        }
        [HarmonyPatch(typeof(CobCannon),"Start")]
        private static class NativeStart
        {
            [HarmonyPrefix]private static void Prefix(Plant __instance){if(__instance.thePlantType==Kind)Configure(__instance.gameObject);}
        }
        [HarmonyPatch(typeof(CobCannon),"FirstLoad")]
        private static class NativeFirstLoad
        {
            [HarmonyPrefix]private static void Prefix(Plant __instance,out bool __state)
            {__state=__instance.thePlantType==Kind;if(__state)__instance.thePlantType=PlantType.MelonCannon;}
            [HarmonyFinalizer]private static void Finalizer(Plant __instance,bool __state){if(__state&&__instance!=null)__instance.thePlantType=Kind;}
        }
        [HarmonyPatch(typeof(CobCannon),nameof(CobCannon.StartShoot))]
        private static class StartSalvo
        {
            [HarmonyPrefix]private static void Prefix(CobCannon __instance)
            {if(__instance.thePlantType==Kind&&__instance.avaliable)State(__instance).HasCurrentTarget=false;}
        }
        [HarmonyPatch(typeof(MelonCannon),"GetBulletType")]
        private static class GoldProjectile
        {
            [HarmonyPostfix]private static void Postfix(MelonCannon __instance,ref BulletType __result)
            {if(__instance.thePlantType==Kind)__result=BulletType.Bullet_goldMelonCannon;}
        }
        [HarmonyPatch(typeof(MelonCannon),"AnimShoot")]
        private static class NativeShot
        {
            [HarmonyPrefix]private static void Prefix(MelonCannon __instance,out ShotScope? __state)
            {
                __state=null;if(__instance.thePlantType!=Kind)return;
                var scope=new ShotScope{Plant=__instance,State=State(__instance),Prior=shotScope,
                    Global=HasGildedBarrage(),Guided=HasDiamondTargeting(),OriginalTarget=__instance.cannonTarget};
                __state=scope;shotScope=scope;
                if(scope.Guided)
                {
                    var target=Strongest(__instance.board);
                    if(target!=null)__instance.cannonTarget=target.centerPosition;
                }
            }
            [HarmonyPostfix]private static void Postfix(ShotScope? __state)
            {
                if(__state==null)return;
                foreach(var created in __state.Created)FinishShell(created);
                // Additional shots are emitted through the real cannon pool;
                // do not recursively count them as standard animation shells.
                shotScope=__state.Prior;
                if(__state.Created.Count!=0){__state.State.LastTarget=__state.Created[__state.Created.Count-1].Bullet.cannonPos;__state.State.HasCurrentTarget=true;FireCoffeeExtras(__state,__state.State.LastTarget);}
            }
            [HarmonyFinalizer]private static void Finalizer(ShotScope? __state)
            {
                if(__state==null)return;
                shotScope=__state.Prior;
                if(__state.Plant!=null)__state.Plant.cannonTarget=__state.OriginalTarget;
            }
        }
        [HarmonyPatch(typeof(Bullet),nameof(Bullet.CannonBulletUpdate))]
        private static class NativeDispersion
        {
            [HarmonyPrefix]private static void Prefix(Bullet __instance,out DispersionScope? __state)
            {
                __state=null;
                if(__instance.theStatus!=BulletStatus.Melon_cannon||
                    !shells.TryGetValue(__instance.Pointer,out var carrier)||
                    !carrier.Carrier||carrier.Dispersed)return;
                __state=new DispersionScope{Carrier=carrier,Prior=dispersionScope};
                dispersionScope=__state;
            }
            [HarmonyPostfix]private static void Postfix(DispersionScope? __state)
            {
                if(__state==null||__state.Children.Count==0)return;
                __state.Carrier.Dispersed=true;
                // Native code sets child row, target, speed, raw damage and
                // source type AFTER SetBullet returns. Apply custom status at
                // completion of the outer actual dispersion, not before.
                foreach(var child in __state.Children)FinishShell(child);
                Plugin.Logger.LogInfo("[Delux Mortar] Carrier dispersed into "+__state.Children.Count+" native falling melons");
            }
            [HarmonyFinalizer]private static void Finalizer(DispersionScope? __state)
            {if(__state!=null)dispersionScope=__state.Prior;}
        }
        [HarmonyPatch(typeof(CreateBullet),nameof(CreateBullet.SetBullet),new[]{typeof(float),typeof(float),typeof(int),typeof(BulletType),typeof(BulletMoveWay),typeof(bool)})]
        private static class NativeProjectileCreation
        {
            [HarmonyPrefix]private static void Prefix(ref BulletType __3,BulletMoveWay __4)
            {
                if((dispersionScope!=null||shotScope!=null)&&__4==BulletMoveWay.Cannon&&
                    (__3==BulletType.Bullet_melonCannon||__3==BulletType.Bullet_goldMelonCannon||__3==BulletType.Bullet_melonCannon2))
                    __3=BulletType.Bullet_goldMelonCannon;
            }
            [HarmonyPostfix]private static void Postfix(Bullet __result)
            {
                if(__result==null||__result.theBulletType!=BulletType.Bullet_goldMelonCannon)return;
                var dispersion=dispersionScope;
                if(dispersion!=null)
                {
                    var carrier=dispersion.Carrier;
                    __result.from=carrier.Source!=null?carrier.Source:null;
                    __result.fromType=Kind;
                    dispersion.Children.Add(NewShell(__result,carrier.Source,carrier.State,
                        carrier.Board,carrier.Global,carrier.Guided,carrier.BaseDamage,false));
                    return;
                }
                if(shotScope!=null)
                {
                    __result.from=shotScope.Plant;__result.fromType=Kind;
                    shotScope.Created.Add(NewShell(__result,shotScope,true));
                }
            }
        }
        [HarmonyPatch(typeof(Plant),"TryUseCard")]
        private static class CoffeeCard
        {
            [HarmonyPrefix]private static bool Prefix(Plant __instance,PlantType __0,ref Plant __1,ref bool __result)
            {
                if(__instance.thePlantType!=Kind||__0!=PlantType.CoffeeBean||!HasGildedBarrage())return true;
                var cannon=__instance.TryCast<MelonCannon>();if(cannon==null)return true;
                if(!cannon.avaliable&&!IsShooting(cannon))return true;
                var state=State(cannon);
                state.Pending+=CoffeeExtraShells;
                // If the current attack already emitted its last animation event,
                // immediately add the shells using the latest native target.
                if(IsShooting(cannon)&&state.HasCurrentTarget)FireCoffeeExtras(new ShotScope{Plant=cannon,State=state,Global=true,Guided=HasDiamondTargeting()},state.LastTarget);
                __1=__instance;__result=true;
                Plugin.Logger.LogInfo("[Delux Mortar] Coffee Bean accepted | +2 melons");
                return false;
            }
        }
        [HarmonyPatch(typeof(Mouse),"LeftClickWithSomeThing")]
        private static class GoldBeanClick
        {
            [HarmonyPrefix,HarmonyPriority(Priority.First)]private static bool Prefix(Mouse __instance)=>!TryUseGoldBean(__instance);
        }
        [HarmonyPatch(typeof(Bullet_cannon),nameof(Bullet_cannon.HitLand))]
        private static class NativeImpact
        {
            [HarmonyPrefix]private static bool Prefix(Bullet __instance,out Impact? __state)
            {
                __state=null;if(!shells.TryGetValue(__instance.Pointer,out var shell))return true;
                if(shell.Impacted)return false;shell.Impacted=true;
                __state=new Impact{Shell=shell,Damage=__instance.Damage,Position=__instance.cannonPos,Board=Board.Instance,Prior=impact};
                impact=__state;
                // Gold shell art and identity remain in its own pool. At impact,
                // use the stock regular Mortar damage and visual sequence, then
                // extend it only when the respective custom modifier is owned.
                __instance.theBulletType=BulletType.Bullet_melonCannon;
                return true;
            }
            [HarmonyPostfix]private static void Postfix(Impact? __state)
            {
                if(__state==null||Board.Instance==null||Board.Instance!=__state.Board)return;
                var scope=__state;
                // A native carrier is not a separately advertised gold or
                // diamond falling melon. Keep its stock impact but issue no
                // additional screen damage, cold or coin for that carrier.
                if(scope.Shell.Carrier)
                {
                    Plugin.Logger.LogInfo("[Delux Mortar] Carrier native ground event (no bonus coin)");
                    return;
                }
                var victims=new List<Zombie>();
                var all=Lawnf.GetAllZombies(false);if(all!=null)foreach(var z in all)if(z!=null&&z.Alive&&z.theHealth>0&&!z.isMindControlled)victims.Add(z);
                foreach(var z in victims)
                {
                    if(scope.Shell.Global&&!scope.Damaged.Contains(z.Pointer)&&z.Alive)
                    {
                        ((Entity)z).TakeDamage(scope.Damage,scope.Shell.Source!=null?scope.Shell.Source.ToIDamageMaker():null,
                            DamageType.Explode,Kind,false);
                        scope.Damaged.Add(z.Pointer);
                    }
                    if(scope.Shell.Diamond&&scope.Damaged.Contains(z.Pointer)&&z.Alive)
                        z.SetCold(ColdDuration,0,false);
                }
                var board=scope.Board!;
                int col=Mathf.Clamp(Lawnf.GetColumnFromX(scope.Position.x),0,board.columnNum-1);
                int row=Mathf.Clamp(Lawnf.GetRowFromY(scope.Position.y),0,board.rowNum-1);
                CreateItem.Instance?.SetCoin(col,row,(int)ItemType.GoldCoin,0,new Vector3(scope.Position.x,scope.Position.y,0));
                Plugin.Logger.LogInfo("[Delux Mortar] Ground impact | diamond="+scope.Shell.Diamond+" | victims="+scope.Damaged.Count+" | gold coin");
            }
            [HarmonyFinalizer]private static void Finalizer(Impact? __state)
            {
                if(__state==null)return;
                var bullet=__state.Shell.Bullet;
                if(bullet!=null)bullet.theBulletType=BulletType.Bullet_goldMelonCannon;
                impact=__state.Prior;
            }
        }
        [HarmonyPatch(typeof(Zombie),nameof(Zombie.TakeDamage),new[]{typeof(int),typeof(IDamageMaker),typeof(DamageType),typeof(PlantType),typeof(bool)})]
        private static class DamageTrace
        {
            [HarmonyPrefix]private static void Prefix(Zombie __instance)
            {if(impact!=null&&__instance!=null)impact.Damaged.Add(__instance.Pointer);}
        }
        [HarmonyPatch(typeof(Bullet),nameof(Bullet.Die))]
        private static class PoolRestore
        {
            [HarmonyPrefix,HarmonyPriority(Priority.First)]private static void Prefix(Bullet __instance)
            {
                if(!shells.TryGetValue(__instance.Pointer,out var shell))return;
                __instance.theBulletType=BulletType.Bullet_goldMelonCannon;
                RestoreVisual(shell);shells.Remove(__instance.Pointer);
            }
        }
    }
}

namespace PlantsPlus.Plants
{
    public sealed class DeluxMortarModel:MonoBehaviour
    {
        public const int ID=Core.DeluxMortarBootstrap.ID;
        public DeluxMortarModel(IntPtr pointer):base(pointer){}
        public void Start()=>Core.DeluxMortarBootstrap.Configure(gameObject);
        public void Update()=>Core.DeluxMortarBootstrap.Update(gameObject);
        public void OnDestroy()=>Core.DeluxMortarBootstrap.Forget(gameObject);
    }
}

