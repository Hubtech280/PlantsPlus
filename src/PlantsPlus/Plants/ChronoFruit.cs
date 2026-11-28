using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using Il2CppPlaceRule;
using PlantsPlus.Plants;
using UnityEngine;

namespace PlantsPlus.Core
{
    internal static class ChronoFruitBootstrap
    {
        internal const int BulletID=8059;
        private static bool registered;
        private static readonly HashSet<int> usedItems=new();
        internal static bool IsFruit(Plant? p)=>p!=null&&((int)p.thePlantType==ChronoFruit.ID||(int)p.thePlantType==ShadowFruit.ID);
        internal static void OnStart()
        {
            if(registered)return;
            foreach(int id in new[]{ChronoFruit.ID,ShadowFruit.ID})
                if(Enum.IsDefined(typeof(PlantType),id))throw new InvalidOperationException("Chrono ID collision "+id);
            if(Enum.IsDefined(typeof(BulletType),BulletID)||CustomCore.CustomBullets.ContainsKey((BulletType)BulletID))throw new InvalidOperationException("Chrono bullet ID collision");
            var assembly=typeof(ChronoFruitBootstrap).Assembly;
            var bundle=CustomCore.GetAssetBundle(assembly,"PlantsPlus.Resources.AssetBundles.chrono_fruit");
            var bullets=CustomCore.GetAssetBundle(assembly,"PlantsPlus.Resources.AssetBundles.chrono_fruit_bullet");
            var prefab=bundle?.GetAsset<GameObject>("StarfruitPrefab");
            var preview=bundle?.GetAsset<GameObject>("StarfruitPreview");
            var shadow=bundle?.GetAsset<GameObject>("StarfruitPrefab 1");
            var shadowPreview=bundle?.GetAsset<GameObject>("StarfruitPreview 1");
            var bullet=bullets?.GetAsset<GameObject>("Bullet_star");
            if(prefab==null||preview==null||shadow==null||shadowPreview==null||bullet==null)throw new InvalidOperationException("Chrono/Shadow models, both previews or bullet missing");
            V11PlantsBootstrap.IsolateAnimationClips(bundle!,prefab,"Chrono Fruit","idle","shoot");
            V11PlantsBootstrap.IsolateAnimationClips(bundle!,shadow,"Shadow Fruit","idle","shoot");
            var klass=IL2CPP.GetIl2CppClass("Assembly-CSharp.dll","","Bullet_magnetStar");
            if(klass==IntPtr.Zero)throw new InvalidOperationException("Native magnetic star unavailable");
            foreach(var stale in bullet.GetComponents<Bullet>())UnityEngine.Object.DestroyImmediate(stale);
            var component=bullet.AddComponent(Il2CppType.TypeFromPointer(klass,"Bullet_magnetStar"));
            if(component==null)throw new InvalidOperationException("Chrono bullet attachment failed");
            new Bullet(component.Pointer).theBulletType=(BulletType)BulletID;
            // Enlarge only the sprite child once on the template. The root
            // BoxCollider2D and pooled instances' physics scale stay unchanged.
            var starVisual=bullet.transform.Find("ProjectileStar");
            if(starVisual==null)throw new InvalidOperationException("Chrono star visual missing");
            var authoredSize=starVisual.localScale;
            starVisual.localScale=new Vector3(ChronoFruitRules.ProjectileSize(authoredSize.x),ChronoFruitRules.ProjectileSize(authoredSize.y),authoredSize.z);
            CustomCore.CustomBullets.Add((BulletType)BulletID,bullet);
            prefab.transform.localPosition=Vector3.zero;shadow.transform.localPosition=Vector3.zero;
            NativePlantRegistration.Register(ChronoFruit.ID,prefab,preview,new List<(int,int)>{
                ((int)PlantType.MagnetStar,(int)PlantType.PortalPlant),((int)PlantType.PortalPlant,(int)PlantType.MagnetStar)
            },1.5f,0,ChronoFruitRules.BaseDamage,300,7.5f,0,"StarfruitMagnet",Il2CppType.Of<ChronoFruit>());
            NativePlantRegistration.Register(ShadowFruit.ID,shadow,shadowPreview,new List<(int,int)>(),
                1.5f,0,ChronoFruitRules.BaseDamage,300,10,0,"StarfruitMagnet",Il2CppType.Of<ShadowFruit>());
            foreach(var pair in new[]{(ChronoFruit.ID,AlmanacContent.ChronoFruit),(ShadowFruit.ID,AlmanacContent.ShadowFruit)})
                CustomCore.AddPlantAlmanacStrings((PlantType)pair.Item1,pair.Item2.Name,pair.Item2.Info,pair.Item2.Introduce,0);
            Flags();registered=true;
            Plugin.Logger.LogInfo("[Chrono Fruit] Registered 6059 + separate Shadow Fruit 6060 | two previews | bullet=8059 | damage=40");
        }
        private static void Flags()
        {
            var type=(PlantType)ChronoFruit.ID;
            if(!CustomCore.TypeMgrExtra.IsMagnetPlants.Contains(type))CustomCore.TypeMgrExtra.IsMagnetPlants.Add(type);
            TypeData.MagnetPlants?.Add(type);
        }
        internal static void OnGameInit()
        {
            ChronoFruitWork.Clear();usedItems.Clear();Flags();
            var source=PlantDataManager.GetPlantData(PlantType.MagnetStar);
            foreach(int id in new[]{ChronoFruit.ID,ShadowFruit.ID})
            {
                var type=(PlantType)id;
                if(source!=null&&CustomCore.CustomPlants.TryGetValue(type,out var custom))
                {
                    var data=custom.PlantData;
                    data.maxHealth=source.maxHealth>0?source.maxHealth:300;
                    data.attackInterval=source.attackInterval>.45f?source.attackInterval:1.5f;
                    data.attackDamage=ChronoFruitRules.BaseDamage;
                    if(id==ChronoFruit.ID){data.cost=source.cost;data.cd=source.cd;}
                    custom.PlantData=data;CustomCore.CustomPlants[type]=custom;
                    var live=PlantDataManager.GetPlantData(type);
                    if(live!=null){live.cost=data.cost;live.cd=data.cd;live.maxHealth=data.maxHealth;live.attackInterval=data.attackInterval;live.attackDamage=data.attackDamage;}
                }
                var prefabs=GameAPP.resourcesManager?.plantPrefabs;
                if(prefabs!=null&&prefabs.ContainsKey(type))Configure(prefabs[type]);
            }
            Plugin.Logger.LogInfo("[Chrono Fruit] Native source stats | damage="+source?.attackDamage+" | interval="+source?.attackInterval+" | custom damage="+ChronoFruitRules.BaseDamage);
        }
        internal static void Configure(GameObject obj)
        {
            var p=obj.GetComponent<Plant>();if(!IsFruit(p))return;
            bool shadow=(int)p.thePlantType==ShadowFruit.ID;
            var prefabs=GameAPP.resourcesManager?.plantPrefabs;
            if(prefabs!=null&&prefabs.ContainsKey(PlantType.MagnetStar))
            {
                var source=prefabs[PlantType.MagnetStar].GetComponent<Plant>();
                if(source!=null)
                {
                    p.plantTag=source.plantTag;
                    p.zombieLayer=ChronoFruitRules.DetectionMask(p.zombieLayer.value,source.zombieLayer.value,LayerMask.GetMask(new[]{"Zombie"}));
                    if(source.plantLayer.value!=0)p.plantLayer=source.plantLayer;
                    if(source.bulletLayer.value!=0)p.bulletLayer=source.bulletLayer;
                    if(source.potLayer.value!=0)p.potLayer=source.potLayer;
                }
            }
            if(p.zombieLayer.value==0)p.zombieLayer=LayerMask.GetMask(new[]{"Zombie"});
            var tag=p.plantTag;tag.magnetPlant=!shadow;p.plantTag=tag;
            string name=shadow?"Shadow Fruit":"Chrono Fruit";
            V11PlantsBootstrap.EnsureShooterRuntimeReferences(new Shooter(p.Pointer),name);
            V11PlantsBootstrap.ApplyLocalAnimationController(obj,name);
            ChronoFruitWork.Lights(obj,shadow);
        }
        [HarmonyPatch(typeof(PlantDataManager),nameof(PlantDataManager.Init))]
        private static class Stats{[HarmonyPostfix,HarmonyPriority(Priority.Last)]private static void Postfix(){if(registered)OnGameInit();}}
        // Managed animation event + timer share a single emission gate. Do not
        // rely on the inherited custom-ID SetBullet dispatch to produce shots.
        [HarmonyPatch(typeof(StarfruitMagnet),"SetBullet")]
        private static class Shot{[HarmonyPrefix]private static bool Prefix(StarfruitMagnet __instance)=>!IsFruit(__instance);}
        [HarmonyPatch(typeof(Plant),"PlantShootUpdate")]
        private static class NativeAttack{[HarmonyPrefix]private static bool Prefix(Plant __instance)=>!IsFruit(__instance);}
        [HarmonyPatch(typeof(Bullet_magnetStar),"HitZombie")]
        private static class Impact
        {
            [HarmonyPrefix]private static void Prefix(Bullet_magnetStar __instance,Zombie __0)
            {
                if(__instance!=null&&(int)__instance.theBulletType==BulletID&&__0!=null&&__0.Alive)
                    try{NativeChronoshift.Apply(__0);}catch(Exception e){ChronoFruitWork.Report(e);}
            }
        }
        [HarmonyPatch(typeof(PlaceManager),nameof(PlaceManager.GetLayer))]
        private static class ShadowLayer
        {
            // Native 4.1 keeps per-layer dictionaries: register the overlay
            // storage as well as returning its layer number.
            [HarmonyPostfix,HarmonyPriority(-1000)]private static void Postfix(PlantType __0,ref Layer __result)
            {if((int)__0==ShadowFruit.ID)__result=(Layer)5;}
        }
        internal static void EnsureOverlay(BoardGrid grid)
        {
            if(grid==null)throw new InvalidOperationException("Shadow target grid missing");
            grid.EnsurePlantLayers();
            var layers=grid.plantsByLayer;
            if(layers==null)throw new InvalidOperationException("Native layer storage missing");
            if(!layers.ContainsKey((Layer)5))layers.Add((Layer)5,new Il2CppSystem.Collections.Generic.List<Plant>());
        }
        [HarmonyPatch(typeof(BoardGrid),nameof(BoardGrid.AddPlant))]
        private static class ShadowGridAdd
        {
            [HarmonyPrefix]private static void Prefix(BoardGrid __instance,Plant __0)
            {if(__0!=null&&(int)__0.thePlantType==ShadowFruit.ID)EnsureOverlay(__instance);}
        }
        [HarmonyPatch(typeof(BoardGrid),nameof(BoardGrid.GetPlantsOnLayer))]
        private static class ShadowGridRead
        {
            [HarmonyPrefix]private static bool Prefix(BoardGrid __instance,Layer __0,ref Il2CppSystem.Collections.Generic.IReadOnlyList<Plant> __result)
            {
                if((int)__0!=5)return true;
                EnsureOverlay(__instance);
                __result=__instance.plantsByLayer[__0].Cast<Il2CppSystem.Collections.Generic.IReadOnlyList<Plant>>();return false;
            }
        }
        [HarmonyPatch(typeof(BoardGrid),nameof(BoardGrid.HasPlantOnLayer))]
        private static class ShadowGridHas
        {
            [HarmonyPrefix]private static bool Prefix(BoardGrid __instance,Layer __0,ref bool __result)
            {
                if((int)__0!=5)return true;
                EnsureOverlay(__instance);__result=__instance.plantsByLayer[__0].Count>0;return false;
            }
        }
        [HarmonyPatch(typeof(Mouse),nameof(Mouse.ClearItemOnMouse))]
        private static class ClearTarget{[HarmonyPostfix]private static void Postfix()=>ChronoFruitWork.ClearAim();}
        [HarmonyPatch(typeof(Mouse),"LeftClickWithNothing")]
        private static class SelectShadow
        {
            [HarmonyPrefix]private static bool Prefix(Mouse __instance)
            {
                if(__instance==null||__instance.mouseItemType!=MouseItemType.Nothing||GameAPP.theGameStatus!=GameStatus.InGame)return true;
                try
                {
                    var plants=__instance.GetPlantsOnMouse();
                    for(int i=0;plants!=null&&i<plants.Count;i++)
                        if(plants[i]!=null&&(int)plants[i].thePlantType==ChronoFruit.ID&&ChronoFruitWork.Select(plants[i],__instance))return false;
                }
                catch(Exception e){ChronoFruitWork.Report(e);}
                return true;
            }
        }
        [HarmonyPatch(typeof(Mouse),"LeftClickWithSomeThing")]
        private static class PlaceShadow{[HarmonyPrefix]private static bool Prefix(Mouse __instance)=>!ChronoFruitWork.Place(__instance);}
        [HarmonyPatch(typeof(Plant),nameof(Plant.UseItem))]
        private static class DroppedDevice
        {
            [HarmonyPrefix,HarmonyPriority(Priority.First)]
            private static bool Prefix(Plant __instance,BucketType type,Bucket bucket,ref bool __result)
            {
                if(__instance==null||ChronoFruitRules.FusionResult((int)__instance.thePlantType,(int)type,true)<0)return true;
                __result=false;
                if(bucket==null||!SuperaquaShroom.IsLiveBoardPlant(__instance)||GameAPP.theGameStatus!=GameStatus.InGame)return false;
                if(!usedItems.Add(bucket.GetInstanceID()))return false;
                RoofFusionWork.Queue(Board.Instance,__instance,ChronoFruit.ID,__instance.thePlantColumn,__instance.thePlantRow);
                UnityEngine.Object.Destroy(bucket.gameObject);__result=true;
                Plugin.Logger.LogInfo("[Chrono Fruit] Zombie-dropped device accepted; fusion deferred");
                return false;
            }
        }
    }
    internal static class ChronoFruitWork
    {
        private sealed class State
        {
            internal readonly Plant Host;
            internal readonly ChronoFruitClock Clock=new();
            internal readonly ChronoAttackCycle Attack=new();
            internal readonly List<Shot> Shots=new();
            internal Plant? Shadow,Owner;
            internal GameObject? Reticle;
            internal Transform? Indicator;
            internal Vector3 IndicatorScale;
            internal int Others,BoardID;
            internal bool Pumpkin,IsShadow;
            internal float NetworkTimer,Elapsed,Life=10;
            internal State(Plant host)
            {
                Host=host;BoardID=Board.Instance.GetInstanceID();IsShadow=(int)host.thePlantType==ShadowFruit.ID;
                Indicator=host.transform.Find(IsShadow?"Starfruit_body/sphere":"Starfruit_body/mechanical_leaf");
                if(Indicator!=null)IndicatorScale=Indicator.localScale;
            }
        }
        private sealed record Shot(float Due,Plant Emitter,Vector3 Origin,Quaternion Rotation,int Row,BulletMoveWay Way,int Damage);
        private static readonly Dictionary<int,State> states=new();
        private static State? aiming;
        private static Sprite? blueTarget;
        private static int reports,casts,volleys,lives;
        internal static void Report(Exception e){if(reports++<6)Plugin.Logger.LogWarning("[Chrono Fruit] "+e);}
        internal static void Clear()
        {
            ClearAim();
            var snapshot=new List<State>(states.Values);states.Clear();
            foreach(var state in snapshot)Retire(state);
        }
        internal static void Forget(GameObject root)
        {
            int key=root.GetInstanceID();if(!states.TryGetValue(key,out var state))return;
            states.Remove(key);Retire(state);
        }
        private static void Retire(State state)
        {
            if(state.Shadow!=null&&!state.Shadow.dying)BumpingIngredientRemoval.ByMix(state.Shadow);
            state.Shadow=null;state.Shots.Clear();state.Clock.Cancel();
            if(state.Indicator!=null)state.Indicator.localScale=state.IndicatorScale;
            var mouse=Mouse.Instance;
            if(aiming==state)ClearAim();
            if(mouse!=null&&mouse.mouseItemType==MouseItemType.Cannon&&mouse.cannonPlant!=null&&mouse.cannonPlant.Pointer==state.Host.Pointer)mouse.ClearItemOnMouse();
        }
        private static State Get(Plant host)
        {
            int key=host.gameObject.GetInstanceID();
            if(!states.TryGetValue(key,out var state))
            {
                states[key]=state=new State(host);if(!state.IsShadow)RefreshNetwork(state);
                if(lives++<8)Plugin.Logger.LogInfo("[Chrono Fruit] Live entity | id="+(int)host.thePlantType+" | interval="+host.thePlantAttackInterval+" | damage="+host.attackDamage+" | active="+host.Active+" | mask="+host.zombieLayer.value);
            }
            return state;
        }
        internal static void Lights(GameObject root,bool active)
        {
            foreach(string name in new[]{"light_slash1","light_slash2"})
            {var child=root.transform.Find("Starfruit_body/"+name);if(child!=null)child.gameObject.SetActive(active);}
        }
        private static void RefreshNetwork(State s)
        {
            int others=0;var seen=new HashSet<IntPtr>();var group=MagnetSystem.GetPlants(s.Host);
            for(int i=0;group!=null&&i<group.Count;i++)
            {
                var p=group[i];
                if(p!=null&&seen.Add(p.Pointer)&&ChronoFruitRules.IsNeighbor(s.Host.Pointer.ToInt64(),p.Pointer.ToInt64(),(int)p.thePlantType,!p.dying&&p.thePlantHealth>0&&p.gameObject.activeInHierarchy))others++;
            }
            bool pumpkin=false;var occupants=Lawnf.Get1x1Plants(s.Host.thePlantColumn,s.Host.thePlantRow);
            for(int i=0;occupants!=null&&i<occupants.Count;i++)
                if(occupants[i]!=null&&!occupants[i].dying&&occupants[i].thePlantType==PlantType.StarPumpkin){pumpkin=true;break;}
            s.Others=others;s.Pumpkin=pumpkin;s.NetworkTimer=.2f;
            Lights(s.Host.gameObject,others>0);if(s.Shadow!=null)Lights(s.Shadow.gameObject,true);
        }
        internal static void Tick(GameObject root)
        {
            try
            {
                var p=root.GetComponent<Plant>();
                if(p==null||!SuperaquaShroom.IsLiveBoardPlant(p)||GameAPP.theGameStatus==GameStatus.OutGame){Forget(root);return;}
                if(GameAPP.theGameStatus!=GameStatus.InGame||Time.deltaTime<=0)return;
                var s=Get(p);if(s.BoardID!=Board.Instance.GetInstanceID()){Forget(root);return;}
                float delta=Time.deltaTime;s.Elapsed+=delta;
                if(s.IsShadow)
                {
                    s.Life-=delta;
                    if(s.Life<=0||(s.Owner!=null&&s.Owner.dying)){BumpingIngredientRemoval.ByMix(p);Forget(root);return;}
                }
                else
                {
                    s.Clock.Tick(delta);s.NetworkTimer-=delta;if(s.NetworkTimer<=0)RefreshNetwork(s);
                    if(s.Shadow!=null&&!s.Clock.Active){BumpingIngredientRemoval.ByMix(s.Shadow);s.Shadow=null;}
                    if(s.Indicator!=null)s.Indicator.localScale=s.IndicatorScale*(s.Clock.Ready?1f:Mathf.Lerp(.35f,1f,1-s.Clock.Remaining/10f));
                }
                if((!s.IsShadow||s.Owner==null)&&p.Active)
                {
                    int action=s.Attack.Tick(delta,s.Attack.Ready&&NativeChronoTarget.HasTarget(p),p.thePlantAttackInterval,p.attackSpeedAdder);
                    if(action==1&&p.anim!=null){p.anim.speed=Mathf.Max(.05f,1+p.attackSpeedAdder);p.anim.Play("shoot",0,0);}
                    else if(action==2)Emit(s);
                }
                for(int i=s.Shots.Count-1;i>=0;i--)
                {
                    var shot=s.Shots[i];if(shot.Due>s.Elapsed)continue;s.Shots.RemoveAt(i);
                    if(shot.Emitter!=null&&!shot.Emitter.dying)Fire(shot);
                }
            }
            catch(Exception e){Report(e);}
        }
        internal static void AnimationEvent(GameObject root)
        {
            var p=root.GetComponent<Plant>();if(p==null||!SuperaquaShroom.IsLiveBoardPlant(p))return;
            try{var s=Get(p);if(s.Attack.Signal())Emit(s);}catch(Exception e){Report(e);}
        }
        private static void Emit(State s)
        {
            int count=s.IsShadow?1:ChronoFruitRules.PerDirection(s.Others,s.Pumpkin);
            QueueVolley(s,s.Host,count,s.Host.attackDamage);
            if(s.Shadow!=null&&!s.Shadow.dying)
            {
                QueueVolley(s,s.Shadow,count,s.Host.attackDamage);
                if(s.Shadow.anim!=null)s.Shadow.anim.Play("shoot",0,.42f);
            }
            GameAPP.PlaySound(UnityEngine.Random.Range(3,5),.5f,1);
            if(volleys++<8)Plugin.Logger.LogInfo("[Chrono Fruit] Volley emitted | per direction="+count+" | shadow="+(s.Shadow!=null));
        }
        private static void QueueVolley(State s,Plant emitter,int count,int damage)
        {
            for(int direction=1;direction<=5;direction++)
            {
                var muzzle=emitter.transform.Find("Shoot"+direction);
                if(muzzle==null)throw new InvalidOperationException("Missing authored muzzle Shoot"+direction);
                var way=direction==3?BulletMoveWay.Left:BulletMoveWay.Free;
                for(int i=0;i<count;i++)s.Shots.Add(new Shot(s.Elapsed+i*.08f,emitter,muzzle.position,muzzle.rotation,emitter.thePlantRow,way,damage));
            }
        }
        private static void Fire(Shot shot)
        {
            var factory=CreateBullet.Instance;if(factory==null)return;
            var bullet=factory.SetBullet(shot.Origin.x,shot.Origin.y,shot.Row,(BulletType)ChronoFruitBootstrap.BulletID,shot.Way,false);
            if(bullet==null)return;bullet.transform.rotation=shot.Rotation;
            bullet.Damage=shot.Damage;bullet.Team=shot.Emitter.Team;bullet.shootingLevel=shot.Emitter.shootingLevel;bullet.from=shot.Emitter;bullet.fromType=shot.Emitter.thePlantType;
        }
        internal static bool Select(Plant host,Mouse mouse)
        {
            if(mouse==null||mouse.mouseItemType!=MouseItemType.Nothing||!SuperaquaShroom.IsLiveBoardPlant(host))return false;
            try
            {
                var s=Get(host);if(!s.Clock.Ready)return true;
                var template=Resources.Load<GameObject>("items/CobCannon_target");
                if(template==null)throw new InvalidOperationException("Native targeting reticle missing");
                ClearAim();
                var reticle=NativeMiniSquash.Clone(template);s.Reticle=reticle;aiming=s;
                foreach(var renderer in reticle.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if(renderer.sprite==null)continue;
                    renderer.sprite=BlueTarget(renderer.sprite);renderer.color=Color.white;
                }
                reticle.transform.SetParent(mouse.transform,false);
                reticle.transform.position=new Vector3(mouse.MousePosition.x,mouse.MousePosition.y,0);reticle.name="cannon";reticle.SetActive(true);
                mouse.theItemOnMouse=reticle;mouse.cannonPlant=host;mouse.mouseItemType=MouseItemType.Cannon;return true;
            }
            catch(Exception e){ClearAim();Report(e);return true;}
        }
        // Owned clone only: do not recolor the shared native cannon asset.
        private static Sprite BlueTarget(Sprite original)
        {
            if(blueTarget!=null)return blueTarget;
            int width=Math.Max(32,(int)original.rect.width),height=Math.Max(32,(int)original.rect.height);
            var texture=new Texture2D(width,height,TextureFormat.RGBA32,false);
            var pixels=new Color[width*height];
            for(int y=0;y<height;y++)for(int x=0;x<width;x++)
                pixels[y*width+x]=ChronoFruitRules.ReticlePixel((x+.5f)/width*2-1,(y+.5f)/height*2-1)?new Color(.15f,.65f,1,1):Color.clear;
            texture.SetPixels(pixels);texture.Apply();texture.name="Chrono blue targeting";
            blueTarget=Sprite.Create(texture,new Rect(0,0,width,height),new Vector2(.5f,.5f),original.pixelsPerUnit);
            return blueTarget;
        }
        internal static void ClearAim()
        {
            var s=aiming;aiming=null;
            if(s?.Reticle!=null)UnityEngine.Object.Destroy(s.Reticle);
            if(s!=null)s.Reticle=null;
        }
        internal static bool Place(Mouse mouse)
        {
            if(mouse.mouseItemType!=MouseItemType.Cannon||mouse.cannonPlant==null||(int)mouse.cannonPlant.thePlantType!=ChronoFruit.ID)return false;
            try
            {
                var host=mouse.cannonPlant;var board=Board.Instance;
                if(!SuperaquaShroom.IsLiveBoardPlant(host)||board==null){mouse.ClearItemOnMouse();return true;}
                int column=mouse.theMouseColumn,row=mouse.theMouseRow;
                if(!ChronoFruitRules.ValidTile(column,row,board.columnNum,board.rowNum))return true;
                var s=Get(host);if(!s.Clock.Ready){mouse.ClearItemOnMouse();return true;}
                ChronoFruitBootstrap.EnsureOverlay(board.gridSystem.GetGrid(column,row));
                var shadow=CreatePlant.Instance.SetPlant(column,row,(PlantType)ShadowFruit.ID,null,default,true,false,null);
                if(shadow==null)throw new InvalidOperationException("Native Shadow Fruit creation failed");
                var echo=Get(shadow);echo.Owner=host;echo.Life=10;
                shadow.Team=host.Team;shadow.attackDamage=host.attackDamage;shadow.thePlantAttackInterval=host.thePlantAttackInterval;
                Lights(shadow.gameObject,true);
                if(!s.Clock.TryPlace(true)){BumpingIngredientRemoval.ByMix(shadow);return true;}
                s.Shadow=shadow;mouse.ClearItemOnMouse();
                if(casts++<6)Plugin.Logger.LogInfo("[Chrono Fruit] Real Shadow Fruit 6060 placed | tile="+column+","+row+" | lifetime=10s");
            }
            catch(Exception e){Report(e);mouse.ClearItemOnMouse();}
            return true;
        }
    }
}
namespace PlantsPlus.Plants
{
    public sealed class ChronoFruit:MonoBehaviour
    {
        public const int ID=6059;
        public ChronoFruit(IntPtr pointer):base(pointer){}
        public void Start()=>Core.ChronoFruitBootstrap.Configure(gameObject);
        public void Update()=>Core.ChronoFruitWork.Tick(gameObject);
        public void AnimShoot()=>Core.ChronoFruitWork.AnimationEvent(gameObject);
        public void OnDestroy()=>Core.ChronoFruitWork.Forget(gameObject);
    }
    public sealed class ShadowFruit:MonoBehaviour
    {
        public const int ID=6060;
        public ShadowFruit(IntPtr pointer):base(pointer){}
        public void Start()=>Core.ChronoFruitBootstrap.Configure(gameObject);
        public void Update()=>Core.ChronoFruitWork.Tick(gameObject);
        public void AnimShoot()=>Core.ChronoFruitWork.AnimationEvent(gameObject);
        public void OnDestroy()=>Core.ChronoFruitWork.Forget(gameObject);
    }
    internal static class NativeChronoTarget
    {
        private static IntPtr method;
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static unsafe bool HasTarget(Plant plant)
        {
            if(method==IntPtr.Zero)
                foreach(var field in typeof(StarFruit).GetFields(BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic))
                    if(field.Name.StartsWith("NativeMethodInfoPtr_SearchZombie_")){method=(IntPtr)field.GetValue(null)!;break;}
            if(method==IntPtr.Zero)throw new InvalidOperationException("Native star targeting metadata unavailable");
            IntPtr exception=IntPtr.Zero;var result=IL2CPP.il2cpp_runtime_invoke(method,plant.Pointer,null,ref exception);
            Il2CppException.RaiseExceptionIfNecessary(exception);return result!=IntPtr.Zero;
        }
    }
    internal static class NativeChronoshift
    {
        internal const string Field="NativeMethodInfoPtr_SetPortaled_Public_Virtual_New_Void_Single_0";
        private static IntPtr method;
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static unsafe void Apply(Zombie zombie)
        {
            if(method==IntPtr.Zero)method=(IntPtr)(typeof(Zombie).GetField(Field,BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic)?.GetValue(null)??throw new MissingFieldException(typeof(Zombie).FullName,Field));
            if(method==IntPtr.Zero)throw new InvalidOperationException("Native Chronoshift metadata unavailable");
            var pointer=IL2CPP.Il2CppObjectBaseToPtrNotNull(zombie);var target=IL2CPP.il2cpp_object_get_virtual_method(pointer,method);
            if(target==IntPtr.Zero)throw new InvalidOperationException("Native Chronoshift override unavailable");
            float duration=1.5f;void** args=stackalloc void*[1];args[0]=&duration;
            IntPtr exception=IntPtr.Zero;IL2CPP.il2cpp_runtime_invoke(target,pointer,args,ref exception);Il2CppException.RaiseExceptionIfNecessary(exception);
        }
    }
}
