using System;
using System.Collections.Generic;
using System.Reflection;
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
    internal static class FrostriwoodBootstrap
    {
        internal const int ID=6096, Health=300, Cost=500;
        internal const float Recharge=25f;
        internal static PlantType Kind=>(PlantType)ID;
        private static bool registered;
        private static Dictionary<BulletType,(Sprite Art,string[] NativeSprites)> art=new();private static Sprite? specialArt;
        // A separate sprite sharing the supplied texture preserves the native
        // projectile's world dimensions. No transform/collider scaling.
        private static readonly Dictionary<(int,int),Sprite> fitted=new();
        internal static void ConfigureFrostSprites(Dictionary<BulletType,(Sprite Art,string[] NativeSprites)> sprites){art=sprites;}
        private sealed class FrostTag
        {
            internal bool Ice,Special,Ignited;
            internal readonly HashSet<IntPtr> Passed=new();
            internal SpriteRenderer? Renderer;
            internal Sprite? Original, Replacement;
            internal Color OriginalColor;internal bool NeutralTint;
            internal FrostTag Copy(){var c=new FrostTag {Ice=Ice,Special=Special,Ignited=Ignited};foreach(var p in Passed)c.Passed.Add(p);return c;}
        }
        private static readonly Dictionary<IntPtr,FrostTag> tags=new();
        private static FrostTag Tag(Bullet b){if(!tags.TryGetValue(b.Pointer,out var tag))tags[b.Pointer]=tag=new FrostTag();return tag;}
        private static void Restore(Bullet b)
        {
            if(!tags.TryGetValue(b.Pointer,out var s))return;
            if(s.Renderer!=null){if(s.Replacement!=null&&s.Renderer.sprite==s.Replacement)s.Renderer.sprite=s.Original;if(s.NeutralTint)s.Renderer.color=s.OriginalColor;}
            tags.Remove(b.Pointer);
        }
        private static Sprite? Fitted(Sprite source,Sprite donor)
        {
            var key=(source.GetInstanceID(),donor.GetInstanceID());if(fitted.TryGetValue(key,out var old))return old;
            var size=donor.bounds.size;if(size.x<=.001f||size.y<=.001f)return source;
            var p=donor.pivot;var donorRect=donor.rect;var r=source.rect;var pivot=new Vector2(p.x/donorRect.width,p.y/donorRect.height);
            var made=Sprite.Create(source.texture,r,pivot,Mathf.Max(r.width/size.x,r.height/size.y));made.name=source.name+" (native size)";UnityEngine.Object.DontDestroyOnLoad(made);fitted[key]=made;return made;
        }
        internal static void ApplyVisual(Bullet b,bool special=false)
        {
            if(b==null)return;var state=Tag(b);
            if(special)state.Special=true;
            Sprite? source;string[] names;
            if(state.Special&&specialArt!=null){source=specialArt;names=new[]{"ExtremeSnowPea"};}
            else if(art.TryGetValue(b.theBulletType,out var match)){source=match.Art;names=match.NativeSprites;}
            else return;
            if(source==null)return;
            bool Matches(Sprite sprite)
            {
                foreach(var name in names)if(string.Equals(sprite.name,name,StringComparison.OrdinalIgnoreCase))return true;
                return false;
            }
            if(state.Renderer==null)
            {
                SpriteRenderer? best=null;float area=0;
                foreach(var sr in b.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if(sr==null||sr.sprite==null||!sr.enabled||sr.name.IndexOf("shadow",StringComparison.OrdinalIgnoreCase)>=0||sr.name.IndexOf("tail",StringComparison.OrdinalIgnoreCase)>=0)continue;
                    if(!Matches(sr.sprite))continue;
                    float a=sr.sprite.bounds.size.x*sr.sprite.bounds.size.y;if(a>area){area=a;best=sr;}
                }
                if(best==null)return;state.Renderer=best;state.Original=best.sprite;state.OriginalColor=best.color;
            }
            if(state.Original==null||!Matches(state.Original))return;state.Replacement=Fitted(source,state.Original);state.Renderer.sprite=state.Replacement;
            // Native Super Cherry uses a yellow vertex tint (1,.930426,0,1).
            // It turns the authored blue frost sprite green; neutralize RGB only
            // for the active frost variant, preserving alpha and restoring on reuse.
            if(b.theBulletType==BulletType.Bullet_superCherry){state.NeutralTint=true;var c=state.Renderer.color;state.Renderer.color=new Color(1f,1f,1f,c.a);}
        }
        // Explicit projectile identities: the iceTrack/spike, heart, coins,
        // melon/cabbage and other Odyssey shots are NOT pea projectiles.
        private static bool PeaFamily(Bullet b)
        {
            switch(b.theBulletType)
            {
                case BulletType.Bullet_pea: case BulletType.Bullet_pea2:
                case BulletType.Bullet_snowPea: case BulletType.Bullet_extremeSnowPea:
                case BulletType.Bullet_ironPea: case BulletType.Bullet_ironPea_air: case BulletType.Bullet_ironPea_curse:
                case BulletType.Bullet_steelPea: case BulletType.Bullet_steelPea_fire: case BulletType.Bullet_redIronPea:
                case BulletType.Bullet_firePea_yellow: case BulletType.Bullet_firePea_orange: case BulletType.Bullet_firePea_red:
                case BulletType.Bullet_firePea_small: case BulletType.Bullet_firePea_super: case BulletType.Bullet_firePea_purple:
                case BulletType.Bullet_firePea_ultimate: case BulletType.Bullet_firePea_garlic: case BulletType.Bullet_ultimateJalaPea:
                case BulletType.Bullet_puffPea: case BulletType.Bullet_puffIronPea: case BulletType.Bullet_snowPuffPea:
                case BulletType.Bullet_pea_doom: case BulletType.Bullet_pea_doom_fire: case BulletType.Bullet_pea_curse:
                case BulletType.Bullet_hypnoPea: case BulletType.Bullet_hypnoPea_fire: case BulletType.Bullet_portalPea:
                case BulletType.Bullet_helmetPea: case BulletType.Bullet_helmetPea_black: case BulletType.Bullet_helmetPea_black_fire: case BulletType.Bullet_helmetPea_black_big:
                case BulletType.Bullet_pea_jala: case BulletType.Bullet_pea_garlic:
                case BulletType.Bullet_pea_star:
                    return true;
                default:
                    return b.TryCast<Bullet_pea>()!=null || b.TryCast<Bullet_firePea>()!=null || b.TryCast<Bullet_ironPea>()!=null || b.TryCast<Bullet_steelPea>()!=null;
            }
        }
        private static bool Odyssey(Bullet b)=>CustomCore.CustomUltimatePlants.Contains(b.fromType)||Lawnf.IsUltiPlant(b.fromType)||TravelDictionary.allStrongUltimtePlant.Contains(b.fromType);
        private static bool CommandoUlt(Bullet b)=>b.theBulletType==BulletType.Bullet_firePea_ultimate||b.theBulletType==BulletType.Bullet_ultimateJalaPea||
            (b.theStatus==BulletStatus.Ulti&&(b.fromType==PlantType.UltimateGatling||b.fromType==(PlantType)NotAStormCommando.NotAStormCommandoID));
        internal static void OnStart()
        {
            if(registered)return;
            GatlingTricepeaterBootstrap.RegisterModifiers();
            var bundle=CustomCore.GetAssetBundle(typeof(FrostriwoodBootstrap).Assembly,"PlantsPlus.Resources.AssetBundles.frostriwood");
            var model=bundle?.GetAsset<GameObject>("FrostriwoodPrefab");var preview=bundle?.GetAsset<GameObject>("FrostriwoodPreview");
            if(bundle==null||model==null||preview==null)throw new InvalidOperationException("Frostriwood exported bundle missing");
            var spiral=bundle.GetAsset<GameObject>("FrostriwoodProjectile")?.GetComponentInChildren<SpriteRenderer>(true)?.sprite;if(spiral!=null)specialArt=spiral;else Plugin.Logger.LogWarning("[Frostriwood] Missing dedicated spiral sprite; special projectile keeps its native artwork.");
            model.tag="Plant";preview.tag="Preview"; model.transform.localPosition=Vector3.zero;
            V11PlantsBootstrap.IsolateAnimationClips(bundle,model,"Frostriwood","idle");
            // Alt obtains via conversion, not an independent ingredients card.
            NativePlantRegistration.Register(ID,model,preview,new(){(GatlingTricepeaterBootstrap.ID,(int)PlantType.TorchWood),((int)PlantType.TorchWood,GatlingTricepeaterBootstrap.ID)},0f,0f,0,Health,Recharge,Cost,"IceTorch",Il2CppType.Of<Frostriwood>());
            CustomCore.AddFusion(GatlingTricepeaterBootstrap.ID,ID,(int)PlantType.Peashooter);
            CustomCore.AddFusion(GatlingTricepeaterBootstrap.ID,(int)PlantType.Peashooter,ID);
            CustomCore.RegisterCustomBanMix(Kind,()=>GatlingTricepeaterBootstrap.HasOverdrive(),null!,null!);
            if(!CustomCore.TypeMgrExtra.IsIcePlant.Contains(Kind))CustomCore.TypeMgrExtra.IsIcePlant.Add(Kind);
            registered=true;PublishAlt();
        }
        private static void PublishAlt()
        {
            GatlingTricepeaterBootstrap.PublishStrong(Kind,GatlingTricepeaterBootstrap.Kind,TravelUnlocks.UltimateGatling);
            GatlingTricepeaterBootstrap.PublishStrong(GatlingTricepeaterBootstrap.Kind,Kind,TravelUnlocks.UltimateGatling);
        }
        internal static void OnGameInit()
        {
            if(!registered)return;PublishAlt();
            var prefabs=GameAPP.resourcesManager?.plantPrefabs;if(prefabs!=null&&prefabs.ContainsKey(Kind))Configure(prefabs[Kind]);
        }
        internal static void Configure(GameObject go)
        {
            var torch=go.GetComponent<IceTorch>();if(torch==null)return;
            torch.anim=V11PlantsBootstrap.ApplyExactLocalAnimationController(go,"Frostriwood")??go.GetComponentInChildren<Animator>(true);
            torch.axis=go.transform.Find("Shadow")??go.transform;
            if(torch.rb==null)torch.rb=go.GetComponent<Rigidbody2D>();
            var prefabs=GameAPP.resourcesManager?.plantPrefabs;
            var donor=prefabs!=null&&prefabs.ContainsKey(PlantType.IceTorch)?prefabs[PlantType.IceTorch].GetComponent<Plant>():null;
            if(donor!=null){torch.plantTag=donor.plantTag;torch.bulletLayer=donor.bulletLayer;torch.zombieLayer=donor.zombieLayer;torch.plantLayer=donor.plantLayer;torch.potLayer=donor.potLayer;
                // IceTorch uses a different physics layer from ordinary plants.
                foreach(var t in go.GetComponentsInChildren<Transform>(true))t.gameObject.layer=donor.gameObject.layer;
                var ground=go.transform.Find("Shadow");var nativeGround=donor.transform.Find("Shadow");
                if(ground!=null&&nativeGround!=null){var pos=ground.localPosition;pos.y=nativeGround.localPosition.y;ground.localPosition=pos;}
            }
            NightRoofNewPlants.PrepareShadow(torch);
        }
        [HarmonyPatch(typeof(TypeMgr),nameof(TypeMgr.IsTorch))]
        private static class TorchFamily{[HarmonyPostfix]private static void Postfix(PlantType __0,ref bool __result){if(__0==Kind)__result=true;}}

        // Capture the ACTUAL native IceTorch output for pea/snowpea, so its
        // conversions and damage are preserved without a guessed damage table.
        [ThreadStatic]private static Conversion? nativeConversion;
        private sealed class Conversion
        {
            internal IceTorch Torch=null!; internal Frostriwood State=null!;
            internal Bullet Original=null!; internal Snapshot Data=null!;
            internal FrostTag Inherited=null!; internal bool Duplicate,Special;
            internal Conversion? Prior;internal readonly List<Bullet> Created=new();
        }
        private sealed class Snapshot
        {
            internal BulletType Type;internal Vector3 Position;internal Quaternion Rotation;internal int Row,Damage,ShootingLevel;internal Team Team;
            internal Plant? From;internal PlantType FromType;internal BulletMoveWay Way;internal BulletStatus Status;
            internal Vector2 Velocity,Acceleration;internal Zombie? Target;internal Plant? TargetPlant;
            internal int HitCount,MaxHitCount,AttributeCount,RogueStatus;
            internal float Speed,TrackSpeed,NormalSpeed,ShootingFloat,Height,AngularVelocity,ExistTime;
            internal bool MelonSputter,Accelerate;
            internal Snapshot(Bullet b){Type=b.theBulletType;Position=b.transform.position;Rotation=b.transform.rotation;Row=b.theBulletRow;Damage=b.Damage;ShootingLevel=b.shootingLevel;Team=b.Team;From=b.from;FromType=b.fromType;Way=b.MoveWay;Status=b.theStatus;Velocity=b.velocity;Acceleration=b.acceleration;Target=b.targetZombie;TargetPlant=b.targetPlant;HitCount=b.hitCount;MaxHitCount=b.maxHitCount;AttributeCount=b.attributeCount;RogueStatus=b.rogueStatus;Speed=b.moveSpeed;TrackSpeed=b.trackSpeed;NormalSpeed=b.normalSpeed;ShootingFloat=b.shootingfloat;Height=b.height;AngularVelocity=b.angularVelocity;ExistTime=b.theExistTime;MelonSputter=b.melonSputter;Accelerate=b.accelerate;}
        }
        private static Bullet? CopyShot(Snapshot s,IceTorch torch,BulletType type,float xOffset=0f,int? lane=null,BulletMoveWay? way=null)
        {
            var factory=CreateBullet.Instance;if(factory==null)return null;
            var b=factory.SetBullet(s.Position.x+xOffset,s.Position.y,lane??s.Row,type,way??s.Way,false);if(b==null)return null;
            b.Damage=s.Damage;b.shootingLevel=s.ShootingLevel;b.Team=s.Team;b.from=s.From;b.fromType=s.FromType;b.theStatus=s.Status;b.torchWood=torch;
            b.targetZombie=lane.HasValue?null!:s.Target;b.targetPlant=s.TargetPlant;b.transform.rotation=s.Rotation;
            // Preserve the current path, not a new aim or a new projectile's
            // default speed. A special-ice conversion retains its new class defaults.
            if(!lane.HasValue||lane.Value==s.Row){b.velocity=s.Velocity;if(b.rb!=null)b.rb.velocity=s.Velocity;}
            if(type==s.Type){b.acceleration=s.Acceleration;b.moveSpeed=s.Speed;b.trackSpeed=s.TrackSpeed;b.normalSpeed=s.NormalSpeed;b.shootingfloat=s.ShootingFloat;b.height=s.Height;b.angularVelocity=s.AngularVelocity;b.hitCount=s.HitCount;b.maxHitCount=s.MaxHitCount;b.attributeCount=s.AttributeCount;b.rogueStatus=s.RogueStatus;b.theExistTime=s.ExistTime;b.melonSputter=s.MelonSputter;b.accelerate=s.Accelerate;}
            return b;
        }
        private static void Ignite(Bullet b,IceTorch torch,FrostTag inherited,bool special)
        {
            var state=Tag(b);foreach(var key in inherited.Passed)state.Passed.Add(key);state.Passed.Add(torch.Pointer);
            state.Ignited=true;state.Special|=special||inherited.Special;state.Ice|=b.theBulletType==BulletType.Bullet_extremeSnowPea||state.Special;
            b.torchWood=torch;ApplyVisual(b,state.Special);
        }
        // Triwood-style fan: one forward shot and one to each adjacent lane.
        // Do not collapse the fan because a neighbouring lane is empty.
        // At the outer edge keep the third pea on the centre lane rather than
        // emitting outside the board. Preserve specialised non-forward paths.
        private static void Duplicate(IceTorch torch,Bullet original,FrostTag inherited,bool special,bool fan)
        {
            var data=new Snapshot(original);float spacing=CloneSpacing(original);
            int center=torch.thePlantRow;
            int rows=Board.Instance?.rowNum??5;
            if(fan)
            {
                original.targetZombie=null!;
                original.theBulletRow=center;
                original.MoveWay=BulletMoveWay.MoveRight;
                var v=original.velocity;original.velocity=new Vector2(v.x,0f);if(original.rb!=null)original.rb.velocity=original.velocity;
                data=new Snapshot(original);
            }
            for(int i=0;i<2;i++)
            {
                int row=fan?Mathf.Clamp(center+(i==0?-1:1),0,rows-1):data.Row;
                float offset=fan&&row!=center?0f:-spacing*(i+1);
                var clone=CopyShot(data,torch,data.Type,offset,fan?row:(int?)null,
                    fan?(row==center?BulletMoveWay.MoveRight:BulletMoveWay.MoveRight_threePeater):(BulletMoveWay?)null);
                if(clone!=null)Ignite(clone,torch,inherited,special);
            }
        }
        private static bool IsForward(Bullet b)=>b.MoveWay==BulletMoveWay.MoveRight||b.MoveWay==BulletMoveWay.MoveRight_threePeater;
        private static float CloneSpacing(Bullet b)
        {
            if(tags.TryGetValue(b.Pointer,out var state)&&state.Renderer!=null)
                return Mathf.Clamp(state.Renderer.bounds.size.x*1.1f,.32f,.85f);
            return b.theBulletType==BulletType.Bullet_extremeSnowPea?.7f:.42f;
        }
        private static bool SpecialChance(BulletType original)=>GatlingTricepeaterBootstrap.HasAbsoluteZero() &&
            (original==BulletType.Bullet_snowPea?UnityEngine.Random.value<.1f:original==BulletType.Bullet_extremeSnowPea&&UnityEngine.Random.value<.2f);
        [HarmonyPatch(typeof(IceTorch),"OnTriggerEnter2D")]
        private static class TorchCrossing
        {
            [HarmonyPrefix]
            [MethodImpl(MethodImplOptions.NoInlining|MethodImplOptions.NoOptimization)]
            private static bool Prefix(IceTorch __instance,Collider2D __0,out Conversion? __state)
            {
                __state=null;if(__instance==null||__instance.thePlantType!=Kind)return true;
                if(!NightRoofNewPlants.Live(__instance))return false;
                var b=__0==null?null:__0.GetComponentInParent<Bullet>();if(b==null||b.dying||b.shootByZombie||b.Team!=__instance.Team||b.torchWood==__instance)return false;
                if(tags.TryGetValue(b.Pointer,out var prior)&&prior.Passed.Contains(__instance.Pointer))return false;
                var state=__instance.GetComponent<Frostriwood>();if(state==null)return false;
                var type=b.theBulletType;bool odyssey=Odyssey(b),commando=CommandoUlt(b),pea=PeaFamily(b);
                bool basic=!odyssey&&!commando&&(type==BulletType.Bullet_pea||type==BulletType.Bullet_snowPea);
                bool special=SpecialChance(type);
                bool superCherry=type==BulletType.Bullet_superCherry;
                bool alternate=superCherry||commando||(odyssey&&(pea||GatlingTricepeaterBootstrap.HasAbsoluteZero()))||type==BulletType.Bullet_extremeSnowPea;
                if(!basic&&!alternate)return true; // all unrelated Frostwood behavior remains native
                if(basic&&!__instance.CheckFire(b))return false;
                var inherited=prior?.Copy()??new FrostTag();inherited.Passed.Add(__instance.Pointer);
                bool triple=state.Ignition();
                if(basic)
                {
                    // Native Frostwood conversion is allowed to execute once.
                    __state=new Conversion{Torch=__instance,State=state,Original=b,Data=new Snapshot(b),Inherited=inherited,Duplicate=true,Special=special,Prior=nativeConversion};
                    nativeConversion=__state;return true;
                }
                // Odyssey/Commando retain their native class, damage and path,
                // except the explicitly requested special-ice conversion.
                if(special&&type!=BulletType.Bullet_extremeSnowPea)
                {
                    var converted=CopyShot(new Snapshot(b),__instance,BulletType.Bullet_extremeSnowPea);
                    if(converted!=null){b.Die();b=converted;}
                }
                Ignite(b,__instance,inherited,special);
                // Only pea-family/Commando shots gain the Overdrive duplication.
                // Other Odyssey shots ignited by Absolute Zero keep one shot.
                if(triple && !superCherry && (pea||commando))
                {
                    Duplicate(__instance,b,inherited,special,IsForward(b));
                }
                return false;
            }
            [HarmonyPostfix]private static void Postfix(Conversion? __state)
            {
                if(__state==null)return;
                nativeConversion=__state.Prior;var torch=__state.Torch;var inherited=__state.Inherited;
                Bullet? output=null;
                foreach(var b in __state.Created)if(b!=null&&!b.dying&&b.theBulletType!=__state.Data.Type){output=b;break;}
                if(output==null&&__state.Original!=null&&!__state.Original.dying)output=__state.Original;
                // If native Frostwood declined a new source in a custom
                // context, still perform the requested three ordinary shots.
                if(output==null){output=CopyShot(__state.Data,torch,__state.Data.Type==BulletType.Bullet_pea?BulletType.Bullet_snowPea:BulletType.Bullet_extremeSnowPea);}
                if(output==null)return;
                if(__state.Special&&output.theBulletType!=BulletType.Bullet_extremeSnowPea)
                {
                    var replacement=CopyShot(new Snapshot(output),torch,BulletType.Bullet_extremeSnowPea);
                    if(replacement!=null){output.Die();output=replacement;}
                }
                output.from=__state.Data.From;output.fromType=__state.Data.FromType;output.Team=__state.Data.Team;output.shootingLevel=__state.Data.ShootingLevel;
                Ignite(output,torch,inherited,__state.Special);
                if(__state.Duplicate)Duplicate(torch,output,inherited,__state.Special,true);
            }
            [HarmonyFinalizer]private static void Finalizer(Conversion? __state){if(__state!=null&&nativeConversion==__state)nativeConversion=__state.Prior;}
        }
        [HarmonyPatch(typeof(CreateBullet),nameof(CreateBullet.SetBullet),new[]{typeof(float),typeof(float),typeof(int),typeof(BulletType),typeof(BulletMoveWay),typeof(bool)})]
        private static class Creation
        {
            [HarmonyPostfix]private static void Postfix(Bullet __result){if(__result==null)return;Restore(__result);nativeConversion?.Created.Add(__result);}
        }
        [HarmonyPatch(typeof(Bullet),nameof(Bullet.Die))]
        private static class Dispose{[HarmonyPrefix]private static void Prefix(Bullet __instance){if(__instance!=null)Restore(__instance);}}
        [HarmonyPatch(typeof(Bullet),nameof(Bullet.Tick))]
        private static class VisualPersistence{[HarmonyPostfix]private static void Postfix(Bullet __instance){if(__instance!=null&&tags.TryGetValue(__instance.Pointer,out var t)&&t.Renderer!=null&&t.Replacement!=null){t.Renderer.sprite=t.Replacement;if(t.NeutralTint){var c=t.Renderer.color;t.Renderer.color=new Color(1f,1f,1f,c.a);}}}}

        private sealed class HitScope { internal Bullet Shot=null!;internal Zombie Zombie=null!;internal int Original;internal bool Frost,Special,Boost;internal (IntPtr,IntPtr) Key; }
        [ThreadStatic]private static HashSet<(IntPtr,IntPtr)>? inHits;
        [ThreadStatic]private static HashSet<(IntPtr,IntPtr)>? boostedHits;
        // The native Hit dispatch and common pea overrides can nest each other.
        // The contact guard ensures a single chill/freeze and x5 damage, never x25.
        private static class IceHit
        {
            internal static void Prefix(Bullet __instance,Zombie __0,out HitScope? __state)
            {
                __state=null;if(__instance==null||__0==null||!__0.Alive)return;
                tags.TryGetValue(__instance.Pointer,out var tag);
                bool boost=__instance.theBulletType==BulletType.Bullet_extremeSnowPea&&(__instance.fromType==GatlingTricepeaterBootstrap.Kind||tag?.Ignited==true)&&GatlingTricepeaterBootstrap.HasAbsoluteZero()&&__0.HasBuff(EffectType.Freeze);
                if(tag==null&&!boost)return;
                if(tag!=null&&!tag.Ignited&&!tag.Special&&!boost)return;
                var key=(__instance.Pointer,__0.Pointer);inHits??=new();if(!inHits.Add(key))return;
                __state=new HitScope{Shot=__instance,Zombie=__0,Original=__instance.Damage,Frost=tag?.Ignited==true,Special=tag?.Special==true,Boost=boost,Key=key};
                if(boost){boostedHits??=new();boostedHits.Add(key);}
            }
            internal static void Postfix(HitScope? __state)
            {
                if(__state==null)return;var z=__state.Zombie;
                if(z!=null&&z.Alive&&!z.isMindControlled)
                {
                    if(__state.Special)z.SetFreeze(4f,0);
                    else if(__state.Frost)ColdestNativeContact.Chill(z);
                }
            }
            internal static void Finalizer(HitScope? __state)
            {
                if(__state==null)return;if(__state.Boost)boostedHits?.Remove(__state.Key);
                inHits?.Remove(__state.Key);
            }
        }
        // Fusion 4.2 applies its own x4 frozen-target multiplier to both native
        // snow and extreme snow peas before calling TakeDamage. Replace that
        // multiplier with x5 (not x4 * x5). Scope to a real extreme-pea contact
        // with a target already frozen at the start of the hit.
        [HarmonyPatch(typeof(Zombie),nameof(Zombie.TakeDamage),new[]{typeof(int),typeof(IDamageMaker),typeof(DamageType),typeof(PlantType),typeof(bool)})]
        private static class ExactFrozenIceDamage
        {
            [HarmonyPrefix,HarmonyPriority(Priority.First)]
            private static void Prefix(Zombie __instance,ref int __0,IDamageMaker __1)
            {
                if(__0<=0||__instance==null||__1==null||boostedHits==null||boostedHits.Count==0)return;
                var bullet=__1.TryCast<Bullet>();
                if(bullet==null||!boostedHits.Contains((bullet.Pointer,__instance.Pointer)))return;
                __0=(int)Math.Min(int.MaxValue,(long)__0*5L/4L);
            }
            // Some Odyssey classes deal native damage through specialized hit
            // overrides or splash events. If the source really is an ignited
            // projectile, apply its cold without replacing its native class.
            // The ordinary direct-contact wrapper already handles its own hit.
            [HarmonyPostfix]
            private static void Postfix(Zombie __instance,IDamageMaker __1)
            {
                if(tags.Count==0||__instance==null||__1==null||!__instance.Alive||__instance.isMindControlled)return;
                var bullet=__1.TryCast<Bullet>();
                if(bullet==null||!tags.TryGetValue(bullet.Pointer,out var state)||!state.Ignited)return;
                if(inHits?.Contains((bullet.Pointer,__instance.Pointer))==true)return;
                if(state.Special)__instance.SetFreeze(4f,0);else ColdestNativeContact.Chill(__instance);
            }
        }
        [HarmonyPatch(typeof(Bullet),"Hit",new[]{typeof(Zombie)})]
        private static class Contact_Bullet_Hit {
            [HarmonyPrefix]private static void Prefix(Bullet __instance,Zombie __0,out HitScope? __state)=>IceHit.Prefix(__instance,__0,out __state);
            [HarmonyPostfix]private static void Postfix(HitScope? __state)=>IceHit.Postfix(__state);
            [HarmonyFinalizer]private static void Finalizer(HitScope? __state)=>IceHit.Finalizer(__state);
        }
        [HarmonyPatch(typeof(Bullet),"HitZombie",new[]{typeof(Zombie)})]
        private static class Contact_Bullet_HitZombie {
            [HarmonyPrefix]private static void Prefix(Bullet __instance,Zombie __0,out HitScope? __state)=>IceHit.Prefix(__instance,__0,out __state);
            [HarmonyPostfix]private static void Postfix(HitScope? __state)=>IceHit.Postfix(__state);
            [HarmonyFinalizer]private static void Finalizer(HitScope? __state)=>IceHit.Finalizer(__state);
        }
        [HarmonyPatch(typeof(Bullet_pea),"HitZombie",new[]{typeof(Zombie)})]
        private static class Contact_Bullet_pea_HitZombie {
            [HarmonyPrefix]private static void Prefix(Bullet __instance,Zombie __0,out HitScope? __state)=>IceHit.Prefix(__instance,__0,out __state);
            [HarmonyPostfix]private static void Postfix(HitScope? __state)=>IceHit.Postfix(__state);
            [HarmonyFinalizer]private static void Finalizer(HitScope? __state)=>IceHit.Finalizer(__state);
        }
        [HarmonyPatch(typeof(Bullet_snowPea),"HitZombie",new[]{typeof(Zombie)})]
        private static class Contact_Bullet_snowPea_HitZombie {
            [HarmonyPrefix]private static void Prefix(Bullet __instance,Zombie __0,out HitScope? __state)=>IceHit.Prefix(__instance,__0,out __state);
            [HarmonyPostfix]private static void Postfix(HitScope? __state)=>IceHit.Postfix(__state);
            [HarmonyFinalizer]private static void Finalizer(HitScope? __state)=>IceHit.Finalizer(__state);
        }
        [HarmonyPatch(typeof(Bullet_extremeSnowPea),"HitZombie",new[]{typeof(Zombie)})]
        private static class Contact_Bullet_extremeSnowPea_HitZombie {
            [HarmonyPrefix]private static void Prefix(Bullet __instance,Zombie __0,out HitScope? __state)=>IceHit.Prefix(__instance,__0,out __state);
            [HarmonyPostfix]private static void Postfix(HitScope? __state)=>IceHit.Postfix(__state);
            [HarmonyFinalizer]private static void Finalizer(HitScope? __state)=>IceHit.Finalizer(__state);
        }
        [HarmonyPatch(typeof(Bullet_ironPea),"HitZombie",new[]{typeof(Zombie)})]
        private static class Contact_Bullet_ironPea_HitZombie {
            [HarmonyPrefix]private static void Prefix(Bullet __instance,Zombie __0,out HitScope? __state)=>IceHit.Prefix(__instance,__0,out __state);
            [HarmonyPostfix]private static void Postfix(HitScope? __state)=>IceHit.Postfix(__state);
            [HarmonyFinalizer]private static void Finalizer(HitScope? __state)=>IceHit.Finalizer(__state);
        }
        [HarmonyPatch(typeof(Bullet_steelPea),"HitZombie",new[]{typeof(Zombie)})]
        private static class Contact_Bullet_steelPea_HitZombie {
            [HarmonyPrefix]private static void Prefix(Bullet __instance,Zombie __0,out HitScope? __state)=>IceHit.Prefix(__instance,__0,out __state);
            [HarmonyPostfix]private static void Postfix(HitScope? __state)=>IceHit.Postfix(__state);
            [HarmonyFinalizer]private static void Finalizer(HitScope? __state)=>IceHit.Finalizer(__state);
        }
        [HarmonyPatch(typeof(Bullet_firePea),"HitZombie",new[]{typeof(Zombie)})]
        private static class Contact_Bullet_firePea_HitZombie {
            [HarmonyPrefix]private static void Prefix(Bullet __instance,Zombie __0,out HitScope? __state)=>IceHit.Prefix(__instance,__0,out __state);
            [HarmonyPostfix]private static void Postfix(HitScope? __state)=>IceHit.Postfix(__state);
            [HarmonyFinalizer]private static void Finalizer(HitScope? __state)=>IceHit.Finalizer(__state);
        }
        [HarmonyPatch(typeof(Bullet_firePea_super),"HitZombie",new[]{typeof(Zombie)})]
        private static class Contact_Bullet_firePea_super_HitZombie {
            [HarmonyPrefix]private static void Prefix(Bullet __instance,Zombie __0,out HitScope? __state)=>IceHit.Prefix(__instance,__0,out __state);
            [HarmonyPostfix]private static void Postfix(HitScope? __state)=>IceHit.Postfix(__state);
            [HarmonyFinalizer]private static void Finalizer(HitScope? __state)=>IceHit.Finalizer(__state);
        }
        [HarmonyPatch(typeof(Bullet_hypnoPea),"HitZombie",new[]{typeof(Zombie)})]
        private static class Contact_Bullet_hypnoPea_HitZombie {
            [HarmonyPrefix]private static void Prefix(Bullet __instance,Zombie __0,out HitScope? __state)=>IceHit.Prefix(__instance,__0,out __state);
            [HarmonyPostfix]private static void Postfix(HitScope? __state)=>IceHit.Postfix(__state);
            [HarmonyFinalizer]private static void Finalizer(HitScope? __state)=>IceHit.Finalizer(__state);
        }
        [HarmonyPatch(typeof(Bullet_helmetPea),"HitZombie",new[]{typeof(Zombie)})]
        private static class Contact_Bullet_helmetPea_HitZombie {
            [HarmonyPrefix]private static void Prefix(Bullet __instance,Zombie __0,out HitScope? __state)=>IceHit.Prefix(__instance,__0,out __state);
            [HarmonyPostfix]private static void Postfix(HitScope? __state)=>IceHit.Postfix(__state);
            [HarmonyFinalizer]private static void Finalizer(HitScope? __state)=>IceHit.Finalizer(__state);
        }
        [HarmonyPatch(typeof(Bullet_ultimateJalaPea),"HitZombie",new[]{typeof(Zombie)})]
        private static class Contact_Bullet_ultimateJalaPea_HitZombie {
            [HarmonyPrefix]private static void Prefix(Bullet __instance,Zombie __0,out HitScope? __state)=>IceHit.Prefix(__instance,__0,out __state);
            [HarmonyPostfix]private static void Postfix(HitScope? __state)=>IceHit.Postfix(__state);
            [HarmonyFinalizer]private static void Finalizer(HitScope? __state)=>IceHit.Finalizer(__state);
        }
        [HarmonyPatch(typeof(Bullet_ultimateCactus),"HitZombie",new[]{typeof(Zombie)})]
        private static class Contact_Bullet_ultimateCactus_HitZombie {
            [HarmonyPrefix]private static void Prefix(Bullet __instance,Zombie __0,out HitScope? __state)=>IceHit.Prefix(__instance,__0,out __state);
            [HarmonyPostfix]private static void Postfix(HitScope? __state)=>IceHit.Postfix(__state);
            [HarmonyFinalizer]private static void Finalizer(HitScope? __state)=>IceHit.Finalizer(__state);
        }
        [HarmonyPatch(typeof(Bullet_iceTrack),"HitZombie",new[]{typeof(Zombie)})]
        private static class Contact_Bullet_iceTrack_HitZombie {
            [HarmonyPrefix]private static void Prefix(Bullet __instance,Zombie __0,out HitScope? __state)=>IceHit.Prefix(__instance,__0,out __state);
            [HarmonyPostfix]private static void Postfix(HitScope? __state)=>IceHit.Postfix(__state);
            [HarmonyFinalizer]private static void Finalizer(HitScope? __state)=>IceHit.Finalizer(__state);
        }
        [HarmonyPatch(typeof(Bullet_magicTrack),"HitZombie",new[]{typeof(Zombie)})]
        private static class Contact_Bullet_magicTrack_HitZombie {
            [HarmonyPrefix]private static void Prefix(Bullet __instance,Zombie __0,out HitScope? __state)=>IceHit.Prefix(__instance,__0,out __state);
            [HarmonyPostfix]private static void Postfix(HitScope? __state)=>IceHit.Postfix(__state);
            [HarmonyFinalizer]private static void Finalizer(HitScope? __state)=>IceHit.Finalizer(__state);
        }
        [HarmonyPatch(typeof(Bullet_silverCoin),"HitZombie",new[]{typeof(Zombie)})]
        private static class Contact_Bullet_silverCoin_HitZombie {
            [HarmonyPrefix]private static void Prefix(Bullet __instance,Zombie __0,out HitScope? __state)=>IceHit.Prefix(__instance,__0,out __state);
            [HarmonyPostfix]private static void Postfix(HitScope? __state)=>IceHit.Postfix(__state);
            [HarmonyFinalizer]private static void Finalizer(HitScope? __state)=>IceHit.Finalizer(__state);
        }
        [HarmonyPatch(typeof(Bullet_doom_ulti),"HitZombie",new[]{typeof(Zombie)})]
        private static class Contact_Bullet_doom_ulti_HitZombie {
            [HarmonyPrefix]private static void Prefix(Bullet __instance,Zombie __0,out HitScope? __state)=>IceHit.Prefix(__instance,__0,out __state);
            [HarmonyPostfix]private static void Postfix(HitScope? __state)=>IceHit.Postfix(__state);
            [HarmonyFinalizer]private static void Finalizer(HitScope? __state)=>IceHit.Finalizer(__state);
        }
        [HarmonyPatch(typeof(Bullet_squashKelp),"HitZombie",new[]{typeof(Zombie)})]
        private static class Contact_Bullet_squashKelp_HitZombie {
            [HarmonyPrefix]private static void Prefix(Bullet __instance,Zombie __0,out HitScope? __state)=>IceHit.Prefix(__instance,__0,out __state);
            [HarmonyPostfix]private static void Postfix(HitScope? __state)=>IceHit.Postfix(__state);
            [HarmonyFinalizer]private static void Finalizer(HitScope? __state)=>IceHit.Finalizer(__state);
        }
        [HarmonyPatch(typeof(Bullet_garlicBomb),"HitZombie",new[]{typeof(Zombie)})]
        private static class Contact_Bullet_garlicBomb_HitZombie {
            [HarmonyPrefix]private static void Prefix(Bullet __instance,Zombie __0,out HitScope? __state)=>IceHit.Prefix(__instance,__0,out __state);
            [HarmonyPostfix]private static void Postfix(HitScope? __state)=>IceHit.Postfix(__state);
            [HarmonyFinalizer]private static void Finalizer(HitScope? __state)=>IceHit.Finalizer(__state);
        }

        [HarmonyPatch(typeof(TravelHelper),nameof(TravelHelper.GetAllUltimatePlantTypes),new[]{typeof(bool),typeof(bool)})]
        private static class OdysseyAltSelection
        {
            [HarmonyPostfix,HarmonyPriority(Priority.Last)]private static void Postfix(bool __0,bool __1,Il2CppSystem.Collections.Generic.List<PlantType> __result)
            {
                if(!registered||__result==null)return;
                // The native travel dictionaries rebuild during GameAPP.Awake.
                // Publish our three records again at the actual selection API,
                // and normalize the returned list without disturbing other mods.
                SubzeroStarBootstrap.RegisterCategory();PublishAlt();
                var subzero=SubzeroStarBootstrap.Kind;var gatling=GatlingTricepeaterBootstrap.Kind;
                foreach(var type in new[]{subzero,gatling,Kind})
                {
                    while(__result.Remove(type)){}
                    if(__0&&(type!=Kind||__1)&&CustomCore.CustomPlants.ContainsKey(type))__result.Add(type);
                }
            }
        }
    }
}
namespace PlantsPlus.Plants
{
    public sealed class Frostriwood:MonoBehaviour
    {
        public const int ID=FrostriwoodBootstrap.ID;
        public Frostriwood(IntPtr p):base(p){}
        private Plant? owner;private int count;private float tripleTime;private bool shadowSeparated;
        public void Start(){owner=GetComponent<Plant>();FrostriwoodBootstrap.Configure(gameObject);}
        public void OnEnable(){count=0;tripleTime=0;}
        public void Update(){if(!NightRoofNewPlants.Live(owner))return;MetadataPatchBootstrap.EnsureIceOdysseyGameplay();if(!shadowSeparated)SeparateShadow();if(tripleTime>0)tripleTime=Mathf.Max(0,tripleTime-Time.deltaTime);}
        // Plant placement uses axis, so changing the shadow position also displaced the plant.
        // Preserve the verified axis and lower only the visible shadow to the authored feet.
        private void SeparateShadow()
        {
            var ground=transform.Find("Shadow");if(ground==null||owner==null)return;
            var anchor=transform.Find("FrostriwoodGroundAxis");
            if(anchor==null){var node=new GameObject("FrostriwoodGroundAxis");anchor=node.transform;anchor.SetParent(transform,false);anchor.localPosition=ground.localPosition;}
            owner.axis=anchor;var pos=ground.localPosition;pos.y=-.17f;ground.localPosition=pos;
            NightRoofNewPlants.PrepareShadow(owner);shadowSeparated=true;
        }
        internal bool Ignition()
        {
            if(!GatlingTricepeaterBootstrap.HasOverdrive()){count=0;tripleTime=0;return false;}
            if(++count>=30){count=0;tripleTime=5f;}return tripleTime>0;
        }
    }
}





