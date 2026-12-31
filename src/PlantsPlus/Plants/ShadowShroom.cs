
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Il2Cpp;
using UnityEngine;

namespace PlantsPlus.Plants;

public static class ShadowShroomRules
{
    public const int Id=6093, Cost=50;
    public const float Recharge=10f;
    public static bool InArea(int column,int row,int otherColumn,int otherRow) =>
        Math.Abs(column-otherColumn)<=1 && Math.Abs(row-otherRow)<=1;
    public static bool Lit(bool night,bool lantern)=>!night||lantern;
    public static long Weaken(long damage)=>damage<=0||damage>=int.MaxValue?damage:damage+damage/4;
}

public sealed class ShadowShroomRuntime : MonoBehaviour
{
    public ShadowShroomRuntime(IntPtr p):base(p){}
    private Plant? plant;
    private Animator? animator;
    private float scan; private SpriteRenderer? aura;
    internal bool Expanded, Lit;
    public void Start()
    {
        plant=GetComponent<Plant>();
        animator=plant?.anim??GetComponentInChildren<Animator>(true);
        if(plant!=null)ShadowShroomPatches.Active[plant.Pointer]=this;
        scan=0;
    }
    public void OnDisable(){if(plant!=null)ShadowShroomPatches.Active.Remove(plant.Pointer);}
    public void OnEnable(){scan=0;}
    [MethodImpl(MethodImplOptions.NoInlining|MethodImplOptions.NoOptimization)]
    public void Update()
    {
        if(!NightRoofNewPlants.Live(plant))return;
        if(!ShadowShroomPatches.Active.ContainsKey(plant!.Pointer))ShadowShroomPatches.Active[plant.Pointer]=this;
        scan-=Time.deltaTime;
        if(scan>0)return;
        scan=.12f;
        bool lantern=false;
        var plants=Lawnf.GetAllPlants();
        for(int i=0;i<plants.Count;i++)
        {
            var p=plants[i];
            if(p!=null&&!p.dying&&p.Active&&ShadowShroomRules.InArea(plant.thePlantColumn,plant.thePlantRow,p.thePlantColumn,p.thePlantRow)&&TypeMgr.IsPlantern(p.thePlantType))
            {lantern=true;break;}
        }
        Lit=ShadowShroomRules.Lit(Board.Instance.boardTag.isNight,lantern);
        Expanded=false;
        foreach(var z in NightRoofNewPlants.Enemies())
            if(Contains(z)){Expanded=true;break;}
        if(animator!=null){animator.SetBool("lit",Lit);animator.SetBool("expanded",Expanded);}
    }
    public void LateUpdate()
    {
        if(!NightRoofNewPlants.Live(plant))return;
        if(aura==null)
        {
            aura=transform.Find("Shadow")?.GetComponent<SpriteRenderer>();
            var prefabs=GameAPP.resourcesManager?.plantPrefabs;
            if(aura!=null&&prefabs!=null&&prefabs.ContainsKey(PlantType.Chomper))
            {
                var donor=prefabs[PlantType.Chomper]?.transform.Find("Shadow")?.GetComponent<SpriteRenderer>();
                if(donor!=null){aura.sortingLayerID=donor.sortingLayerID;aura.sharedMaterial=donor.sharedMaterial;aura.sortingOrder=donor.sortingOrder;}
            }
        }
        if(aura==null)return;
        var c=aura.color;
        aura.color=new Color(1f,1f,1f,Expanded?Mathf.Max(c.a,.8f):c.a);
    }
    internal bool Live
    {
        [MethodImpl(MethodImplOptions.NoInlining|MethodImplOptions.NoOptimization)]
        get=>NightRoofNewPlants.Live(plant);
    }
    [MethodImpl(MethodImplOptions.NoInlining|MethodImplOptions.NoOptimization)]
    internal bool Contains(Zombie z)=>plant!=null&&ShadowShroomRules.InArea(plant.thePlantColumn,plant.thePlantRow,Lawnf.GetColumnFromX(z.ColliderCenter.x),z.theZombieRow);
}

internal static class ShadowShroomPatches
{
    internal static readonly Dictionary<IntPtr,ShadowShroomRuntime> Active=new();
    [HarmonyPatch(typeof(Zombie),nameof(Zombie.CanAttack),new[]{typeof(IDamageable)})]
    private static class IgnoreInDark
    {
        [HarmonyPostfix]
        private static void Postfix(Zombie __instance,IDamageable __0,ref bool __result)
        {
            if(!__result||__0==null||__instance==null||__instance.isMindControlled)return;
            if(Active.TryGetValue(__0.Pointer,out var shadow)&&shadow!=null&&shadow.Live&&!shadow.Lit)
                __result=false;
        }
    }
    [ThreadStatic] private static HashSet<IntPtr>? damaging;
    private static bool Amplify(Zombie z,ref int damage)
    {
        if(damage<=0||damage==int.MaxValue||Active.Count==0||!ColdestNativeContact.IsEnemy(z))return false;
        damaging??=new();
        if(damaging.Contains(z.Pointer))return false;
        foreach(var shadow in Active.Values)
            if(shadow!=null&&shadow.Live&&shadow.Expanded&&shadow.Contains(z))
            {
                damaging.Add(z.Pointer);
                damage=(int)Math.Min(int.MaxValue,ShadowShroomRules.Weaken(damage));
                return true;
            }
        return false;
    }
    private static Exception? End(Zombie z,bool owns,Exception? error)
    {if(owns&&z!=null)damaging?.Remove(z.Pointer);return error;}
    [HarmonyPatch(typeof(Zombie),nameof(Zombie.TakeDamage),new[]{typeof(int),typeof(IDamageMaker),typeof(DamageType),typeof(PlantType),typeof(bool)})]
    private static class Hit
    {
        [HarmonyPrefix]private static void Prefix(Zombie __instance,ref int __0,out bool __state)=>__state=Amplify(__instance,ref __0);
        [HarmonyFinalizer]private static Exception? Finalizer(Zombie __instance,bool __state,Exception? __exception)=>End(__instance,__state,__exception);
    }
    [HarmonyPatch(typeof(Zombie),nameof(Zombie.ApplyDamage),new[]{typeof(DamageType),typeof(int),typeof(PlantType)})]
    private static class DirectHit
    {
        [HarmonyPrefix]private static void Prefix(Zombie __instance,ref int __1,out bool __state)=>__state=Amplify(__instance,ref __1);
        [HarmonyFinalizer]private static Exception? Finalizer(Zombie __instance,bool __state,Exception? __exception)=>End(__instance,__state,__exception);
    }
    [HarmonyPatch(typeof(Zombie),nameof(Zombie.ApplyDamageCore),new[]{typeof(DamageType),typeof(int),typeof(PlantType),typeof(bool)})]
    private static class CoreHit
    {
        [HarmonyPrefix]private static void Prefix(Zombie __instance,ref int __1,out bool __state)=>__state=Amplify(__instance,ref __1);
        [HarmonyFinalizer]private static Exception? Finalizer(Zombie __instance,bool __state,Exception? __exception)=>End(__instance,__state,__exception);
    }
}