using System.Collections.Generic;
using Il2Cpp;
using UnityEngine;

namespace PlantsPlus.Zombies
{
    // Visuals only: native BlackFootballZombie still owns armor damage, falling
    // armor, dismemberment, death and the monotonic broken-stage counter.
    internal static class FootballZombillagerVisuals
    {
        private sealed class Head
        {
            internal SpriteRenderer? Renderer;
            internal GameObject? Phase2,Phase3;
            internal int Stage=-1;
        }
        private static Sprite? original;
        private static readonly Dictionary<int,Head> heads=new();
        private static Head Find(GameObject obj)
        {
            var result=new Head();
            foreach(var t in obj.GetComponentsInChildren<Transform>(true))
            {
                if(t.name=="Zombie_football_head")result.Renderer=t.GetComponent<SpriteRenderer>();
                else if(t.name=="head_phase2")result.Phase2=t.gameObject;
                else if(t.name=="head_phase3")result.Phase3=t.gameObject;
            }
            return result;
        }
        internal static void Capture(GameObject prefab)
        {
            heads.Clear();var head=Find(prefab);original=head.Renderer?.sprite;
            if(head.Phase2!=null)head.Phase2.SetActive(false);
            if(head.Phase3!=null)head.Phase3.SetActive(false);
        }
        internal static void Sync(GameObject obj)
        {
            var zombie=obj.GetComponent<Zombie>();
            if(zombie==null||zombie.theZombieType!=(ZombieType)FootballZombillager.ID)return;
            int stage=ZombillagerRules.HeadStage(zombie.theFirstArmorHealth,zombie.theFirstArmorMaxHealth,zombie.theFirstArmorBroken);
            if(stage<0)return; // Never revive or reactivate fallen native armor.
            int id=obj.GetInstanceID();
            if(!heads.TryGetValue(id,out var head))heads[id]=head=Find(obj);
            if(head.Renderer==null)return;
            if(stage!=head.Stage)
            {
                if(stage==0&&original!=null)head.Renderer.sprite=original;
                bool available=stage==1?head.Phase2!=null:stage==2?head.Phase3!=null:true;
                head.Renderer.enabled=stage==0||!available;
                head.Stage=stage;
            }
            Set(head.Phase2,stage==1,head.Renderer.color);Set(head.Phase3,stage==2,head.Renderer.color);
        }
        private static void Set(GameObject? phase,bool visible,Color tint)
        {
            if(phase==null)return;
            if(phase.activeSelf!=visible)phase.SetActive(visible);
            var renderer=phase.GetComponent<SpriteRenderer>();if(renderer!=null){renderer.enabled=visible;if(visible)renderer.color=tint;}
        }
        internal static void Forget(GameObject obj){if(obj!=null)heads.Remove(obj.GetInstanceID());}
    }
}
