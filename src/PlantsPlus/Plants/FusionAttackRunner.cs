using System;
using System.Collections.Generic;
using Il2Cpp;
using UnityEngine;
using PlantsPlus.Core;

namespace PlantsPlus.Plants
{
    // The bundle Animator only presents the attack. Board targets and the
    // damage clock do not depend on a native animator behaviour being linked.
    public sealed class FusionAttackRunner:MonoBehaviour
    {
        private Plant? plant;
        private const float SawInterval=.02f;
        private float cooldown,animationLeft,scan,sawTime;
        private bool spinning;
        private int sawHits;
        public FusionAttackRunner(IntPtr pointer):base(pointer){}
        public void Start(){plant=GetComponent<Plant>();}
        public void Update()
        {
            if(plant==null||plant.dying||Board.Instance==null||GameAPP.theGameStatus!=GameStatus.InGame)return;
            if((int)plant.thePlantType==PayMeNot.ID || plant.anim==null || !plant.Active)return;
            if(!spinning&&animationLeft>0&&(animationLeft-=Time.deltaTime)<=0&&plant.anim!=null)
                plant.anim.Play("Base Layer.idle",0,0);
            cooldown-=Time.deltaTime;
            if(cooldown>0||(scan-=Time.deltaTime)>0)return;
            scan=.12f;
            if(!SuperaquaShroom.IsLiveBoardPlant(plant))return;
            TryAttack(plant);
        }
        public void FixedUpdate()
        {
            if(plant==null||(int)plant.thePlantType!=PayMeNot.ID||plant.dying||Board.Instance==null||
                GameAPP.theGameStatus!=GameStatus.InGame||!SuperaquaShroom.IsLiveBoardPlant(plant))return;
            if(plant.anim==null || !plant.Active)
            {
                sawTime=0f;
                SetSaw(plant,false);
                return;
            }
            sawTime+=Time.fixedDeltaTime;
            while(sawTime+.00001f>=SawInterval)
            {
                sawTime=Mathf.Max(0,sawTime-SawInterval);
                TryAttack(plant);
            }
        }
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private void TryAttack(Plant p)
        {
            bool saw=(int)p.thePlantType==PayMeNot.ID;
            if(!saw&&(int)p.thePlantType!=LithopsHarvester.Lithops)return;
            // GetAllZombies(false) allocates and copies Board.zombieArray.
            // Filter that same source in the same order, then damage a snapshot.
            var enemies=Board.Instance?.zombieArray;
            if(enemies==null){SetSaw(p,false);return;}
            float x=p.transform.position.x;
            float tile=Mathf.Max(.5f,Mathf.Abs(Lawnf.GetBoxXFromColumn(1)-Lawnf.GetBoxXFromColumn(0)));
            List<Zombie>? targets=null;
            Zombie? nearest=null;
            float best=float.PositiveInfinity;
            for(int i=0;i<enemies.Count;i++)
            {
                var z=enemies[i];
                if(z==null||!z.Alive||z.isMindControlled||z.isPreview||z.theHealth<=0)continue;
                float gap=z.ColliderCenter.x-x;
                if(saw)
                {
                    if(z.theZombieRow==p.thePlantRow&&gap>=-.4f*tile&&gap<=1.35f*tile)(targets??=new List<Zombie>()).Add(z);
                }
                else if(Math.Abs(z.theZombieRow-p.thePlantRow)<=1&&
                    Math.Abs(Lawnf.GetColumnFromX(z.ColliderCenter.x)-p.thePlantColumn)<=1&&Mathf.Abs(gap)<best)
                {best=Mathf.Abs(gap);nearest=z;}
            }
            if(!saw&&nearest!=null)(targets??=new List<Zombie>(1)).Add(nearest);
            if(saw)SetSaw(p,targets!=null);
            if(targets==null)return;
            var data=PlantDataManager.GetPlantData(p.thePlantType);
            var parent=PlantDataManager.GetPlantData(saw?PlantType.Shulkflower:PlantType.Lichen);
            int damage=Math.Max(1,data?.attackDamage>0?data.attackDamage:parent?.attackDamage>0?parent.attackDamage:20);
            cooldown=Mathf.Max(.12f,p.thePlantAttackInterval>0?p.thePlantAttackInterval:1f);
            if(!saw)
            {
                animationLeft=.6f;
                if(p.anim!=null)p.anim.Play("Base Layer.shoot",0,0);
            }
            foreach(var z in targets)
            {
                if(!saw)LithopsHarvester.ShowSpike(z);
                NativeFourPlantDamage.Apply(z,p,damage);
                if(saw&&(z==null||!z.Alive||z.theHealth<=0))PayMeNot.PayKill(p);
            }
            if(saw)
            {
                if(++sawHits==4){sawHits=0;PayMeNot.PaySilver(p);}
            }
            else SunnyBlock.Sun(p.thePlantColumn,p.thePlantRow,ItemType.LittleSun,15);
        }
        private void SetSaw(Plant p,bool running)
        {
            if(spinning==running)return;
            spinning=running;
            if(p.anim==null)return;
            p.anim.SetBool("shooting",running);
            if(running)p.anim.Play("Base Layer.shoot_loop",0,0);
        }
    }
}
