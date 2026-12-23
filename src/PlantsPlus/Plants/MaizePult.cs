using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace PlantsPlus.Core
{
    internal static class MaizePultBootstrap
    {
        private const string Label = "Maize-pult";
        private static bool registered;
        private static PlantType Kind => (PlantType)Plants.MaizePult.ID;

        internal static void OnStart()
        {
            if (registered) return;
            if (Enum.IsDefined(typeof(PlantType), Plants.MaizePult.ID))
                throw new InvalidOperationException(Label + " native ID collision");
            var bundle = CustomCore.GetAssetBundle(typeof(MaizePultBootstrap).Assembly,
                "PlantsPlus.Resources.AssetBundles.maize_pult");
            var model = bundle?.GetAsset<GameObject>("Maize-pultPrefab");
            var preview = bundle?.GetAsset<GameObject>("Maize-pultPreview");
            if (model == null || preview == null)
                throw new InvalidOperationException(Label + " prefab or preview is missing.");
            CaptureBasketArt(model);
            V11PlantsBootstrap.IsolateAnimationClips(bundle!, model, Label, "idle", "shoot", "shoot2");
            model.tag = "Plant"; preview.tag = "Preview";
            int kernel = (int)PlantType.Cornpult;
            NativePlantRegistration.Register(Plants.MaizePult.ID, model, preview,
                new() { (kernel, kernel) }, 3f, 0f, 20, 300, 7.5f, 100,
                "Cornpult", Il2CppType.Of<Plants.MaizePult>());
            registered = true;
        }

        internal static void OnGameInit()
        {
            if (!registered) return;
            var donor = PlantDataManager.GetPlantData(PlantType.Cornpult);
            if (donor != null)
            {
                if (CustomCore.CustomPlants.TryGetValue(Kind, out var custom))
                {
                    CopyStats(donor, custom.PlantData);
                    CustomCore.CustomPlants[Kind] = custom;
                }
                var live = PlantDataManager.PlantData_Modified;
                if (live != null && live.ContainsKey(Kind)) CopyStats(donor, live[Kind]);
            }
            var prefabs = GameAPP.resourcesManager?.plantPrefabs;
            if (prefabs != null && prefabs.TryGetValue(Kind, out var prefab))
                Configure(prefab);
        }

        private static void CopyStats(PlantDataManager.PlantData from, PlantDataManager.PlantData to)
        {
            to.maxHealth = from.maxHealth; to.attackDamage = from.attackDamage;
            to.attackInterval = from.attackInterval; to.produceInterval = from.produceInterval;
            to.cd = from.cd; to.cost = from.cost;
        }

        internal static bool Ours(Plant? plant) => plant != null && plant.thePlantType == Kind;

        internal static void Configure(GameObject obj)
        {
            var corn = obj.GetComponent<Cornpult>();
            if (corn == null) return;
            // Keep the supplied animator: it already contains the native shoot/shoot2
            // triggers and both original animation events.
            V11PlantsBootstrap.ApplyLocalAnimationController(obj, Label);
            V11PlantsBootstrap.EnsureShooterRuntimeReferences(corn, Label);
            var prefabs = GameAPP.resourcesManager?.plantPrefabs;
            if (prefabs != null && prefabs.TryGetValue(PlantType.Cornpult, out var prefab))
            {
                var native = prefab.GetComponent<Cornpult>();
                if (native != null)
                {
                    corn.flightTime = native.flightTime;
                    corn.plantTag = native.plantTag;
                    if (native.bulletLayer.value != 0) corn.bulletLayer = native.bulletLayer;
                    if (native.plantLayer.value != 0) corn.plantLayer = native.plantLayer;
                    if (native.zombieLayer.value != 0) corn.zombieLayer = native.zombieLayer;
                    if (corn.zombieLayer.value == 0) corn.zombieLayer = LayerMask.GetMask("Zombie");
                    if (native.potLayer.value != 0) corn.potLayer = native.potLayer;
                }
            }
        }

        // A thrower event owns the entire native launch (including target selection,
        // ballistic movement, sounds and native kernel/butter impact effects).
        private sealed class ShotContext
        {
            internal Thrower Owner = null!;
            internal Plants.MaizePult Companion = null!;
            internal Plants.MaizeVolley Mode;

            internal Bullet? Created;
            internal ShotContext? Previous;
        }
        [ThreadStatic] private static ShotContext? activeShot;
        private static readonly HashSet<IntPtr> cobs = new();
        private static readonly HashSet<IntPtr> consumedCobs = new();

        private static ShotContext? Begin(Thrower owner)
        {
            if (!Ours(owner)) return null;
            // Native Shoot2 can dispatch Shoot1. Only the outer launch owns the roll.
            if (activeShot != null && activeShot.Owner.Pointer == owner.Pointer) return null;
            var helper = owner.gameObject.GetComponent<Plants.MaizePult>();
            if (helper == null) return null;
            var context = new ShotContext { Owner = owner, Companion = helper,
                Mode = helper.TakeRoll(), Previous = activeShot };
            activeShot = context;
            return context;
        }

        private static void End(Bullet result, ShotContext? context)
        {
            if (context == null) return;
            var bullet = result != null ? result : context.Created;
            if (bullet == null || !NativeKernelOrButter(bullet.theBulletType)) { context.Companion.ShotFinished(false); return; }
            bullet.from = context.Owner;
            bullet.fromType = Kind;
            // Mode determines damage too: the native alternate animation can
            // assign its butter multiplier before our factory selects a kernel.
            if (context.Mode != Plants.MaizeVolley.Cob)
                bullet.Damage = (int)Math.Min(int.MaxValue, (long)Math.Max(0, context.Owner.attackDamage) * (context.Mode == Plants.MaizeVolley.Butter ? 2L : 1L));
            if (context.Mode == Plants.MaizeVolley.Cob)
            {
                bullet.Damage = Plants.MaizePult.CobDamage;
                cobs.Add(bullet.Pointer);
                SkinCob(bullet, context.Companion);
            }
            context.Companion.ShotFinished(true);
        }

        private static bool NativeKernelOrButter(BulletType kind) =>
            kind == BulletType.Bullet_kernal || kind == BulletType.Bullet_butter;

        [HarmonyPatch(typeof(Thrower), "Shoot1")]
        private static class ShootOne
        {
            [HarmonyPrefix] private static void Prefix(Thrower __instance, out ShotContext? __state)
                => __state = Begin(__instance);
            [HarmonyPostfix] private static void Postfix(Bullet __result, ShotContext? __state)
                => End(__result, __state);
            [HarmonyFinalizer] private static void Finalizer(ShotContext? __state)
            { if (__state != null) activeShot = __state.Previous; }
        }

        [HarmonyPatch(typeof(Thrower), "Shoot2")]
        private static class ShootTwo
        {
            [HarmonyPrefix] private static void Prefix(Thrower __instance, out ShotContext? __state)
                => __state = Begin(__instance);
            [HarmonyPostfix] private static void Postfix(Bullet __result, ShotContext? __state)
                => End(__result, __state);
            [HarmonyFinalizer] private static void Finalizer(ShotContext? __state)
            { if (__state != null) activeShot = __state.Previous; }
        }

        [HarmonyPatch(typeof(CreateBullet), nameof(CreateBullet.SetBullet))]
        private static class Projectile
        {
            // The native shooter can inline GetBulletType; selecting at the
            // pooled factory keeps both normal clips under the same volley roll.
            [HarmonyPrefix] private static void Prefix(ref BulletType theBulletType)
            {
                if (activeShot == null || !NativeKernelOrButter(theBulletType)) return;
                theBulletType = activeShot.Mode == Plants.MaizeVolley.Butter
                    ? BulletType.Bullet_butter : BulletType.Bullet_kernal;
            }

            [HarmonyPostfix, HarmonyPriority(Priority.First)]
            private static void Postfix(Bullet __result)
            {
                if (__result == null || !NativeKernelOrButter(__result.theBulletType)) return;
                // Restore only formerly marked pooled instances, not all corn art.
                if (cobs.Remove(__result.Pointer)) RestoreKernel(__result);
                consumedCobs.Remove(__result.Pointer);
                if (activeShot != null) activeShot.Created = __result;
            }
        }

        // The native Cornpult chooses shoot/shoot2 at the attack start. Keep its
        // timer and target checks, but choose the supplied matching animation.
        [HarmonyPatch(typeof(Cornpult), "PlantShootUpdate")]
        private static class AttackStart
        {
            [HarmonyPrefix] private static void Prefix(Cornpult __instance, out float __state)
                => __state = Ours(__instance) ? __instance.thePlantAttackCountDown : float.NaN;
            [HarmonyPostfix] private static void Postfix(Cornpult __instance, float __state)
            {
                if (float.IsNaN(__state) || __instance.anim == null || __instance.targetZombie == null)
                    return;
                if (__instance.thePlantAttackCountDown <= __state + 0.01f ||
                    __instance.thePlantAttackCountDown <= 0.1f) return;
                var helper = __instance.gameObject.GetComponent<Plants.MaizePult>();
                if (helper == null) return;
                if (helper.VolleyActive) { __instance.anim.ResetTrigger("shoot"); __instance.anim.ResetTrigger("shoot2"); return; }
                var mode = helper.PrepareVolley();
                __instance.anim.ResetTrigger("shoot");
                __instance.anim.ResetTrigger("shoot2");
                __instance.anim.SetTrigger(mode == Plants.MaizeVolley.Butter ? "shoot2" : "shoot");
            }
        }

        // The user-authored cob, butter and small kernel retain their own pixels.
        // A separate unanimated payload follows the animated basket transform;
        // old animated child positions are deliberately not used to render it.
        private static Sprite? cobSprite, butterSprite, kernelSprite, projectileCobSprite;
        private static Vector3 cobPosition, cobScale, butterPosition, butterScale;
        private static Quaternion cobRotation, butterRotation;
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void CaptureBasketArt(GameObject model)
        {
            var basket=model.transform.Find("Cabbagepult_basket")??throw new InvalidOperationException("Maize basket missing");
            var cob=basket.Find("Cornpult_kernal")??throw new InvalidOperationException("Maize authored cob missing");
            var butter=basket.Find("Cornpult_butter")??throw new InvalidOperationException("Maize authored butter missing");
            cobSprite=cob.GetComponent<SpriteRenderer>()?.sprite; butterSprite=butter.GetComponent<SpriteRenderer>()?.sprite;
            if(cobSprite==null||butterSprite==null) throw new InvalidOperationException("Maize basket sprite reference missing");
            cobPosition=cob.localPosition;cobScale=cob.localScale;cobRotation=cob.localRotation;
            butterPosition=butter.localPosition;butterScale=butter.localScale;butterRotation=butter.localRotation;
            using var stream=typeof(MaizePultBootstrap).Assembly.GetManifestResourceStream("PlantsPlus.Resources.Sprites.maize_kernel.png")??throw new InvalidOperationException("Maize authored kernel missing");
            using var bytes=new MemoryStream();stream.CopyTo(bytes);
            var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
            if(!ImageConversion.LoadImage(texture,bytes.ToArray(),true))throw new InvalidOperationException("Maize kernel PNG decode failed");
            texture.filterMode=FilterMode.Bilinear;texture.wrapMode=TextureWrapMode.Clamp;
            // Native basket kernel occupies ~1.32 world units at 100 PPU.
            // Preserve the artist's small-grain proportions and bottom anchor.
            kernelSprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.22f),texture.width/1.32f);
            kernelSprite.name="Maize authored kernel";
            projectileCobSprite=Sprite.Create(cobSprite.texture,cobSprite.rect,new Vector2(.5f,.5f),cobSprite.pixelsPerUnit);
            projectileCobSprite.name="Maize authored cob projectile";
            UnityEngine.Object.DontDestroyOnLoad(texture);UnityEngine.Object.DontDestroyOnLoad(kernelSprite);UnityEngine.Object.DontDestroyOnLoad(projectileCobSprite);
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static SpriteRenderer? CreateBasketPayload(GameObject obj)
        {
            var basket=obj.transform.Find("Cabbagepult_basket");if(basket==null)return null;
            var original=basket.Find("Cornpult_kernal")?.GetComponent<SpriteRenderer>();
            var butter=basket.Find("Cornpult_butter")?.GetComponent<SpriteRenderer>();
            if(original==null||butter==null)return null;
            var existing=basket.Find("MaizeBasketPayload");
            var renderer=existing!=null?existing.GetComponent<SpriteRenderer>():null;
            if(renderer==null)
            {
                var go=new GameObject("MaizeBasketPayload");go.layer=original.gameObject.layer;go.transform.SetParent(basket,false);
                renderer=go.AddComponent<SpriteRenderer>();renderer.sharedMaterial=original.sharedMaterial;
                renderer.sortingLayerID=original.sortingLayerID;renderer.sortingOrder=original.sortingOrder;
                renderer.color=original.color;
            }
            // Native clips animate the GameObjects' visibility and local pose,
            // not Renderer.enabled. Keep their art off but their rig intact.
            original.enabled=false;butter.enabled=false;
            return renderer;
        }
        internal static void DisplayPayload(SpriteRenderer? renderer,Plants.MaizeVolley kind,bool visible)
        {
            if(renderer==null)return;
            renderer.enabled=visible;
            if(!visible)return;
            bool isButter=kind==Plants.MaizeVolley.Butter;
            renderer.sprite=isButter?butterSprite:kind==Plants.MaizeVolley.Cob?cobSprite:kernelSprite;
            var t=renderer.transform;t.localPosition=isButter?butterPosition:cobPosition;
            t.localRotation=isButter?butterRotation:cobRotation;t.localScale=isButter?butterScale:cobScale;
        }
        internal static float PayloadHeight(SpriteRenderer? renderer)=>renderer!=null?renderer.bounds.size.y:0f;
        internal static SpriteRenderer? ProjectileBody(Bullet bullet) =>
            bullet.transform.Find("Sprite")?.GetComponent<SpriteRenderer>();

        private static SpriteRenderer? StockBody(BulletType type)
        {
            var prefabs = GameAPP.resourcesManager?.bulletPrefabs;
            return prefabs != null && prefabs.TryGetValue(type, out var prefab) && prefab != null
                ? prefab.transform.Find("Sprite")?.GetComponent<SpriteRenderer>() : null;
        }

        // Use the artist's cob sprite on a kernel's ordinary lobbed trajectory.
        // Bullet_cannon itself is a targeted missile and would inherit its unrelated
        // cannon-only movement and damage, so no cannon component is attached.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void SkinCob(Bullet bullet, Plants.MaizePult companion)
        {
            var body=ProjectileBody(bullet);if(body==null||projectileCobSprite==null)return;
            float desired=companion.PayloadHeight;
            body.sprite=projectileCobSprite;
            float current=body.bounds.size.y;
            if(desired>.001f&&current>.001f)body.transform.localScale*=desired/current;
        }

        private static void RestoreKernel(Bullet bullet)
        {
            var body = ProjectileBody(bullet);
            var native = StockBody(BulletType.Bullet_kernal);
            if (body == null || native == null) return;
            body.sprite = native.sprite;
            body.transform.localScale = native.transform.localScale;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool Detonate(Bullet bullet, Zombie? direct)
        {
            if(consumedCobs.Contains(bullet.Pointer))return true;
            if(!cobs.Remove(bullet.Pointer))return false;
            consumedCobs.Add(bullet.Pointer);
            // The previous per-zombie loop compiled a generated IDamageMaker
            // cast and TakeDamage overload during the collision callback. The
            // real host crashed in Detonate. Use the same native 3x3 Cherry
            // explosion used by Boom-me-not, with 100 damage and our report ID.
            try{ExplodeNative(bullet,direct);}
            finally{FinishCobImpact(bullet);}
            return true;
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ExplodeNative(Bullet bullet,Zombie? direct)
        {
            var board=Board.Instance;if(board==null||board.boardAction==null)return;
            Vector2 point=direct!=null?direct.ColliderCenter:(Vector2)bullet.transform.position;
            int row=direct!=null?direct.theZombieRow:bullet.theBulletRow;
            int column=Mathf.Clamp(Lawnf.GetColumnFromX(point.x),0,board.columnNum-1);
            row=Mathf.Clamp(row,0,board.rowNum-1);
            var center=new Vector2(Lawnf.GetBoxXFromColumn(column),Lawnf.GetBoxYFromRow(row));
            board.boardAction.CreateCherryExplode(center,row,CherryBombType.Normal,Plants.MaizePult.CobDamage,Kind,null,true);
            Plugin.Logger.LogInfo("[Maize-pult] Native cob blast 100 at "+column+","+row);
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void FinishCobImpact(Bullet bullet)
        {
            RestoreKernel(bullet);bullet.Die();
        }

        [HarmonyPatch(typeof(Bullet_kernal), "HitZombie")]
        private static class CobHit
        {
            [HarmonyPrefix] private static bool Prefix(Bullet_kernal __instance, Zombie __0)
                => !Detonate(__instance, __0);
        }

        [HarmonyPatch(typeof(Bullet_kernal), nameof(Bullet_kernal.HitLand))]
        private static class CobGround
        {
            [HarmonyPrefix] private static bool Prefix(Bullet_kernal __instance)
                => !Detonate(__instance, null);
        }

        [HarmonyPatch(typeof(Bullet), nameof(Bullet.Die))]
        private static class RestoreOnDeath
        {
            [HarmonyPrefix] private static void Prefix(Bullet __instance)
            {
                if (cobs.Remove(__instance.Pointer))
                {
                    consumedCobs.Add(__instance.Pointer);
                    RestoreKernel(__instance);
                }
            }
        }
    }
}

namespace PlantsPlus.Plants
{
    public enum MaizeVolley { Kernels, Butter, Cob }

    public sealed class MaizePult : MonoBehaviour
    {
        public const int ID = 787;
        public const int CobDamage = 100;
        private MaizeVolley planned;
        private bool hasPlan,volleyActive,waitingReturn;
        private int shotsRemaining;
        private Cornpult? corn;
        private SpriteRenderer? payload;
        private static readonly int Idle=Animator.StringToHash("Base Layer.idle");
        private static readonly int Shoot=Animator.StringToHash("Base Layer.shoot");
        private static readonly int Shoot2=Animator.StringToHash("Base Layer.shoot2");
        public MaizePult(IntPtr pointer):base(pointer){}
        internal bool VolleyActive=>volleyActive;
        internal float PayloadHeight=>Core.MaizePultBootstrap.PayloadHeight(payload);
        internal static MaizeVolley SelectVolley(int roll)=>roll<10?MaizeVolley.Cob:roll<40?MaizeVolley.Butter:MaizeVolley.Kernels;
        internal static bool InArea(int row,int column,int otherRow,int otherColumn)=>Math.Abs(row-otherRow)<=1&&Math.Abs(column-otherColumn)<=1;
        private void PlanNext()
        {
            planned=SelectVolley(UnityEngine.Random.Range(0,100));hasPlan=true;
            Core.MaizePultBootstrap.DisplayPayload(payload,planned,true);
        }
        internal MaizeVolley PrepareVolley()
        {
            if(!hasPlan)PlanNext();
            volleyActive=true;waitingReturn=false;shotsRemaining=planned==MaizeVolley.Cob?1:2;
            Core.MaizePultBootstrap.DisplayPayload(payload,planned,true);
            return planned;
        }
        internal MaizeVolley TakeRoll()=>volleyActive?planned:PrepareVolley();
        internal void ShotFinished(bool launched)
        {
            if(!volleyActive)return;
            if(!launched)shotsRemaining=0;
            else if(shotsRemaining>0)shotsRemaining--;
            waitingReturn=true;
            Core.MaizePultBootstrap.DisplayPayload(payload,planned,false);
        }
        public void Start()
        {
            Core.MaizePultBootstrap.Configure(gameObject);
            var plant=gameObject.GetComponent<Plant>();if(plant!=null)corn=new Cornpult(plant.Pointer);
            payload=Core.MaizePultBootstrap.CreateBasketPayload(gameObject);
            PlanNext();
        }
        public void LateUpdate()
        {
            if(corn==null||corn.dying||corn.thePlantHealth<=0||!Core.MaizePultBootstrap.Ours(corn))return;
            var animator=corn.anim;
            if(animator==null||!corn.Active||GameAPP.theGameStatus!=GameStatus.InGame)return;
            if(!waitingReturn)return;
            // Wait for the actual first throw clip to return to idle. The
            // second throw is another authored shoot/shoot2 clip, and only its
            // native animation event creates the next projectile.
            if(animator.IsInTransition(0)||animator.GetCurrentAnimatorStateInfo(0).fullPathHash!=Idle)return;
            waitingReturn=false;
            if(shotsRemaining>0)
            {
                Core.MaizePultBootstrap.DisplayPayload(payload,planned,true);
                animator.ResetTrigger("shoot"); animator.ResetTrigger("shoot2");
                animator.Play(planned==MaizeVolley.Butter?Shoot2:Shoot,0,0f);
            }
            else{volleyActive=false;PlanNext();}
        }
    }
}
