using System;
using System.Collections.Generic;
using HarmonyLib;
using Il2Cpp;
using PlantsPlus.Plants;
using UnityEngine;
using Il2CppAlmanacData;
using System.Reflection;
using System.Text.RegularExpressions;

namespace PlantsPlus.Core
{
    // Native plants keep their original prefabs, animations and attack paths.
    internal static class NativeFusionReworks
    {
        private const int IceDamageSource=-6140;
        private static readonly Dictionary<int,SunnyReserve> reserves=new();
        private static readonly Dictionary<int,IcePotChargeClock> iceClocks=new();
        private static readonly HashSet<int> aloeFamily=new();
        private static int recipeCount=-1;
        private static readonly HashSet<string> observations=new();
        private static readonly Dictionary<int,IntPtr> ironSpawns=new();
        [ThreadStatic] private static int blizzardDepth;

        private static bool Live(Plant plant) => plant!=null && !plant.dying && plant.thePlantHealth>0 &&
            SuperaquaShroom.IsLiveBoardPlant(plant);
        private static bool Running(Plant plant) => Live(plant) && plant.Active &&
            GameAPP.theGameStatus==GameStatus.InGame && Time.timeScale>0;
        private static SunnyReserve Bank(Plant plant)
        {
            int key=plant.gameObject.GetInstanceID();
            if(!reserves.TryGetValue(key,out var bank)) reserves[key]=bank=new SunnyReserve();
            return bank;
        }
        private static void Observe(string key,string message)
        {
            if(observations.Count<48 && observations.Add(key)) Plugin.Logger.LogInfo("[Reworks] "+message);
        }
        private static void ObservePlant(string route,Plant plant)
        {
            if(plant==null) return;
            int id=(int)plant.thePlantType;
            bool live=Live(plant),active=plant.Active;
            string key=route+id+"/"+live+"/"+active+"/"+GameAPP.theGameStatus;
            if(observations.Contains(key)) return;
            Observe(key,route+" | plant="+id+" | live="+live+" | active="+active+
                " | dying="+plant.dying+" | hp="+plant.thePlantHealth+" | game="+GameAPP.theGameStatus);
        }
        private static bool Scared(Plant plant) => plant.anim!=null && plant.anim.GetBool("NearZombie");
        internal static void RefreshStats()
        {
            var data=PlantDataManager.GetPlantData(PlantType.TumbleSnow);
            if(data!=null) data.cost=50;
            RebuildAloeFamily();
            Observe("stats","Stats applied | Tundraweed="+(data?.cost.ToString()??"missing"));
        }
        private static bool Reworked(PlantType type) => (int)type is RoyalHypno.Empress or RoyalHypno.Enchantress || type==PlantType.ScaredSun || type==PlantType.IronSquash ||
            type==PlantType.IcePot || type==PlantType.TumbleSnow || (TypeData.PotPlants?.Contains(type)??false) ||
            (TypeData.SnowPlants?.Contains(type)??false);
        private static PlantInfo? TranslatedInfo(PlantType type)
        {
            foreach(var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if(assembly.GetName().Name!="PvZ_Fusion_Translator") continue;
                object? cache=assembly.GetType("PvZ_Fusion_Translator.Patches.GameObjects.AlmanacPlantMenu_Patch")?
                    .GetField("plantInfoDict",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic)?.GetValue(null);
                if(ReworkCompatibility.TryReadTranslated<PlantInfo>(cache,(int)type,out var entry)) return entry;
            }
            return null;
        }
        private static void ProjectAlmanac(AlmanacPlantWindow window)
        {
            if(window==null || window.showedPlantIntroduce==null || !Reworked(window.currentPlantType)) return;
            var type=window.currentPlantType;
            if(AlmanacDataLoader.plantDatas==null || !AlmanacDataLoader.plantDatas.ContainsKey(type)) return;
            var native=AlmanacDataLoader.plantDatas[type];
            var translated=TranslatedInfo(type);
            if(translated==null && LocalizationBridge.Current!=PlantsPlusLanguage.Chinese)
            {
                Observe("missingTranslation"+(int)type,"Almanac unchanged: translated entry unavailable | plant="+(int)type);
                return;
            }
            string info=RewriteInfo(type,translated?.info??native.info??"");
            string lore=translated?.introduce??native.introduce;
            string cost=translated?.cost??native.cost??"";
            cost=RoyalHypnoAlmanac.Cost((int)type,(int)LocalizationBridge.Current,cost);
            if(type==PlantType.TumbleSnow)
                cost=Regex.Replace(cost,@"(<color=(?:#8B0000|red)>)25(</color>)","${1}50${2}",RegexOptions.IgnoreCase);
            string visible=Regex.Replace(info+"\n\n"+lore+"\n\n"+cost+"\n\n",@"</?size(?:=[^>]*)?>","");
            window.showedPlantIntroduce.text=visible;
            window.showedPlantIntroduce.ForceMeshUpdate(false,false);
            if(window.plantTextContent!=null)
                window.plantTextContent.sizeDelta=new Vector2(window.plantTextContent.sizeDelta.x,window.showedPlantIntroduce.preferredHeight);
            Observe("ui"+(int)type,"Almanac visible | plant="+(int)type+" | translator="+(translated!=null)+
                " | assigned="+(window.showedPlantIntroduce.text==visible));
        }
        [HarmonyPatch(typeof(AlmanacPlantWindow),"UpdateText")]
        private static class VisibleAlmanac
        {
            [HarmonyPostfix,HarmonyPriority(Priority.Last)] private static void Postfix(AlmanacPlantWindow __instance) => ProjectAlmanac(__instance);
        }
        // Outer lifecycle runs after the translator's nested UpdateText postfix,
        // independently of postfix priority on that inner method.
        [HarmonyPatch(typeof(AlmanacPlantWindow),"SetPlant")]
        private static class VisibleAlmanacSelection
        {
            [HarmonyPostfix,HarmonyPriority(Priority.Last)] private static void Postfix(AlmanacPlantWindow __instance) => ProjectAlmanac(__instance);
        }
        // Native card selection calls InitWindow -> SetPlant -> UpdateText.
        // Finish after the entire selection, including the translator's final
        // UpdateText postfix, rather than relying on nested postfix ordering.
        [HarmonyPatch(typeof(AlmanacPlantWindow),"InitWindow")]
        private static class VisibleRoyalAlmanacOpening
        {
            [HarmonyPostfix,HarmonyPriority(Priority.Last)] private static void Postfix(AlmanacPlantWindow __instance)
            {
                if((int)__instance.currentPlantType is RoyalHypno.Empress or RoyalHypno.Enchantress)
                    ProjectAlmanac(__instance);
            }
        }
        private static string RewriteInfo(PlantType type,string original)
        {
            if((int)type is RoyalHypno.Empress or RoyalHypno.Enchantress)
                return RoyalHypnoAlmanac.Info((int)type,original,(int)LocalizationBridge.Current);
            string? replacement=type switch
                {
                    PlantType.ScaredSun => LocalizationBridge.Select(
                        "储存阳光，直到释放部分储量或受到惊吓。\n\n<color=#3D1400>融合配方：</color><color=red>向日葵+胆小菇</color>\n<color=#3D1400>阳光产量：</color><color=red>25/25秒</color>\n<color=#3D1400>储量上限：</color><color=red>500</color>",
                        "Stores Sun inside until releasing part of its reserve or becoming scared.\n\n<color=black>Sun Output: </color><color=#8B0000>25 per ordinary Sunflower cycle</color>\n<color=black>Storage Capacity: </color><color=#8B0000>500 Sun</color>",
                        "Stocke du soleil en réserve avant d'en libérer une partie ou de prendre peur.\n\n<color=black>Production de soleil : </color><color=#8B0000>25 par cycle de Tournesol classique</color>\n<color=black>Capacité de stockage : </color><color=#8B0000>500 soleils</color>"),
                    PlantType.IcePot => LocalizationBridge.Select(
                        "强化盆内冰系融合植物，并为芦荟家族补充寒冰攻击。\n\n<color=#3D1400>融合配方：</color><color=red>花盆<sub>[底座]</sub>+寒冰菇</color>\n<color=#3D1400>特性：</color><color=red>可种裸地，低矮，载体</color>\n<color=#3D1400>伤害加成：</color><color=red>盆内冰系融合伤害×2</color>\n<color=#3D1400>充能：</color><color=red>每5秒为盆内芦荟及其融合增加1次寒冰攻击</color>",
                        "Boosts Ice fusions inside and replenishes the Aloe family's ice ammunition.\n\n<color=black>Damage Boost: </color><color=#8B0000>x2 for Ice fusions inside</color>\n<color=black>Ice Charges: </color><color=#8B0000>1 every 5s for Aloe and its fusions inside</color>",
                        "Renforce les fusions de glace dans le pot et recharge les attaques glacées de la famille de l'Aloe.\n\n<color=black>Bonus de dégâts : </color><color=#8B0000>x2 pour les fusions de glace dans le pot</color>\n<color=black>Charges de glace : </color><color=#8B0000>1 toutes les 5 s pour l'Aloe et ses fusions dans le pot</color>"),
                    _ => null
                };
            string notes=type==PlantType.ScaredSun ? LocalizationBridge.Select(
                "达到500或经过25秒时释放一半，其余阳光只有害怕时才释放。",
                "Releases half at 500 Sun or after 25s. The remainder is released only when scared.",
                "Libère la moitié à 500 soleils ou après 25 s. Le reste n'est libéré que lorsqu'il prend peur.") :
                type==PlantType.IronSquash ? LocalizationBridge.Select(
                    "落地时眩晕周围3×3格敌人3秒。",
                    "Stuns enemies in a centered 3 x 3 area for 3s on impact.",
                    "À l'impact, étourdit les ennemis dans les 3 x 3 cases autour de lui pendant 3 s.") : "";
            if(TypeMgr.IsPot(type)) notes+=(notes.Length>0?"\n":"")+LocalizationBridge.Select(
                    "上方植物不可碾压时，花盆也不可碾压。",
                    "Cannot be crushed while carrying an uncrushable plant.",
                    "Ne peut pas être écrasé tant que la plante portée est impossible à écraser.");
            if(TypeData.SnowPlants?.Contains(type)??false) notes+=(notes.Length>0?"\n":"")+LocalizationBridge.Select(
                    "免疫暴风雪，其他冻结效果不变。","Immune to blizzards; other freeze sources are unchanged.",
                    "Insensible aux blizzards ; les autres sources de gel restent inchangées.");
            if (LocalizationBridge.Current == PlantsPlusLanguage.Chinese && !string.IsNullOrEmpty(notes))
                return (replacement ?? original) + "\n<color=#3D1400>补充特点：</color><color=red>" + notes + "</color>";
            return ReworkCompatibility.ComposeInfo(original,replacement,notes);
        }
        [HarmonyPatch(typeof(CreatePlant),nameof(CreatePlant.SetPlant))]
        private static class IronSpawnOwnership
        {
            [HarmonyPostfix]
            private static void Postfix(Plant __result)
            {
                if(__result==null || __result.thePlantType!=PlantType.IronSquash || Board.Instance==null ||
                    GameAPP.theGameStatus!=GameStatus.InGame) return;
                ironSpawns[__result.gameObject.GetInstanceID()]=Board.Instance.Pointer;
                Observe("ironSpawn","Iron world spawn ownership recorded");
            }
        }
        private static void RebuildAloeFamily()
        {
            aloeFamily.Clear();
            var recipes=CustomizeLib.MelonLoader.CustomCore.CustomFusions;
            var all=new List<(int result,int left,int right)>();
            if(MixData._recipes!=null)foreach(var r in MixData._recipes)all.Add(((int)r.Value,(int)r.Key.Item1,(int)r.Key.Item2));
            if(recipes!=null)all.AddRange(recipes);
            aloeFamily.UnionWith(FusionReworkRules.AloeFamily(new[]{(int)PlantType.WaterAloes,(int)PlantType.LotusAloes,(int)PlantType.ThronsAloes},all));
            recipeCount=recipes?.Count??0;
        }
        private static bool IsAloe(Plant plant)
        {
            if(recipeCount!=(CustomizeLib.MelonLoader.CustomCore.CustomFusions?.Count??0)) RebuildAloeFamily();
            return aloeFamily.Contains((int)plant.thePlantType);
        }
        private static bool IsPot(Plant plant) => plant!=null && (plant.plantTag.potPlant || TypeMgr.IsPot(plant.thePlantType));
        private static bool IsIce(Plant plant) => plant.plantTag.icePlant ||
            (TypeData.IcePlants?.Contains(plant.thePlantType)??false);
        private static bool IsSnow(Plant plant) => plant.plantTag.snowPlant ||
            (TypeData.SnowPlants?.Contains(plant.thePlantType)??false);

        private static bool ProtectedPot(Plant plant)
        {
            if(!Live(plant) || !IsPot(plant)) return false;
            var occupants=Lawnf.Get1x1Plants(plant.thePlantColumn,plant.thePlantRow);
            for(int i=0;occupants!=null && i<occupants.Count;i++)
            {
                var upper=occupants[i];
                if(upper==null || upper.Pointer==plant.Pointer || IsPot(upper) ||
                    upper.plantTag.pumpkinPlant || upper.plantTag.flyingPlant || TypeMgr.IsLily(upper.thePlantType)) continue;
                if(FusionReworkRules.ProtectPot(true,upper.uncrashable,Live(upper)))
                {Observe("crush"+(int)plant.thePlantType,"Pot crushing blocked | pot="+(int)plant.thePlantType+" | upper="+(int)upper.thePlantType);return true;}
            }
            return false;
        }
        private static bool OnIcePot(Plant plant)
        {
            if(!Live(plant) || IsPot(plant) || !IsIce(plant)) return false;
            var occupants=Lawnf.Get1x1Plants(plant.thePlantColumn,plant.thePlantRow);
            for(int i=0;occupants!=null && i<occupants.Count;i++)
            {
                var support=occupants[i];
                if(support!=null && support.thePlantType==PlantType.IcePot)
                {ObservePlant("Ice support",support);if(Running(support)) return true;}
            }
            return false;
        }
        private static void SetIceBonus(Plant plant,float amount) => plant.ModifyDamage(
            (PlantDamageAdder)IceDamageSource,amount,false,new Il2CppSystem.Nullable<float>(float.MaxValue));

        [HarmonyPatch(typeof(Plant),"PlantUpdate")]
        private static class IceDamage
        {
            [HarmonyPrefix]
            private static void Prefix(Plant __instance)
            {
                if(__instance==null || __instance.damageAdder==null) return;
                bool supported=OnIcePot(__instance);
                var key=(PlantDamageAdder)IceDamageSource;
                bool had=__instance.damageAdder.ContainsKey(key) && __instance.damageAdder[key]!=0;
                if(!supported) { if(had) SetIceBonus(__instance,0); return; }
                SetIceBonus(__instance,0);
                var data=PlantDataManager.GetPlantData(__instance.thePlantType);
                if(data!=null) SetIceBonus(__instance,FusionReworkRules.IceDamageBonus(__instance.attackDamage,data.attackDamage,true));
                Observe("iceDamage"+(int)__instance.thePlantType,"Ice damage bonus | plant="+(int)__instance.thePlantType+" | damage="+__instance.attackDamage);
            }
        }
        // Retain Plant.Update and every unrelated IcePot-derived custom plant.
        // The native IcePot update otherwise consumes/replaces selected plants.
        [HarmonyPatch(typeof(IcePot),nameof(IcePot.Tick))]
        private static class IceCharges
        {
            [HarmonyPrefix]
            private static void Prefix(IcePot __instance,out float __state)
            {
                __state=float.NaN;
                if(__instance==null || __instance.thePlantType!=PlantType.IcePot) return;
                ObservePlant("Ice Pot update",__instance);
                __state=__instance.coolTimer;
                __instance.coolTimer=-1e20f;
            }
            [HarmonyPostfix]
            private static void Postfix(IcePot __instance,float __state)
            {
                if(float.IsNaN(__state)) return;
                __instance.coolTimer=__state;
                if(!Running(__instance)) return;
                int id=__instance.gameObject.GetInstanceID();
                if(!iceClocks.TryGetValue(id,out var clock))iceClocks[id]=clock=new IcePotChargeClock();
                var targets=new List<Plant>();
                var occupants=Lawnf.Get1x1Plants(__instance.thePlantColumn,__instance.thePlantRow);
                for(int i=0;occupants!=null&&i<occupants.Count;i++)
                {
                    var target=occupants[i];if(target!=null&&Live(target)&&!IsPot(target)&&IsAloe(target))targets.Add(target);
                }
                int pulses=clock.Advance(Time.deltaTime,true,targets.Count>0);
                if(pulses==0)return;
                // Independent from the native transformation cooldown. Every
                // stacked Aloe-family plant receives its own ice ammunition.
                foreach(var target in targets)
                {
                    target.attributeCount=(int)Math.Min(int.MaxValue,(long)Math.Max(0,target.attributeCount)+pulses);
                    Plugin.Logger.LogInfo("[Reworks] Ice Pot pulse | plant="+(int)target.thePlantType+" | added="+pulses+" | charges="+target.attributeCount);
                }
            }
            [HarmonyFinalizer]
            private static Exception? Finalizer(IcePot __instance,float __state,Exception? __exception)
            {
                if(__exception!=null && __instance!=null && !float.IsNaN(__state)) __instance.coolTimer=__state;
                return __exception;
            }
        }
        [HarmonyPatch(typeof(Plant),"Crashed")]
        private static class GenericCrush
        {
            [HarmonyPrefix] private static bool Prefix(Plant __instance) => !ProtectedPot(__instance);
        }
        [HarmonyPatch(typeof(Pot),"Crashed")]
        private static class PotCrush
        {
            [HarmonyPrefix] private static bool Prefix(Pot __instance) => !ProtectedPot(__instance);
        }
        [HarmonyPatch(typeof(Squash),"AttackZombie")]
        private static class IronStun
        {
            [HarmonyPrefix]
            private static void Prefix(Squash __instance)
            {
                if(__instance==null) return;
                if(__instance.thePlantType==PlantType.IronSquash) ObservePlant("Iron impact",__instance);
                if(__instance.thePlantType!=PlantType.IronSquash) return;
                bool tracked=Board.Instance!=null && ironSpawns.TryGetValue(__instance.gameObject.GetInstanceID(),out var owner) && owner==Board.Instance.Pointer;
                bool playing=Board.Instance!=null && GameAPP.theGameStatus==GameStatus.InGame && Time.timeScale>0;
                bool usable=__instance.Active && !__instance.dying && __instance.thePlantHealth>0 && __instance.gameObject.activeInHierarchy;
                if(!ReworkCompatibility.AllowImpact(Live(__instance),tracked,playing,usable)) return;
                int column=Lawnf.GetColumnFromX(__instance.transform.position.x);
                var zombies=Lawnf.GetAllZombies(false);
                for(int i=0;zombies!=null && i<zombies.Count;i++)
                {
                    var zombie=zombies[i];
                    if(zombie==null || !zombie.Alive || zombie.isMindControlled) continue;
                    if(FusionReworkRules.InStunArea(column,__instance.thePlantRow,
                        Lawnf.GetColumnFromX(zombie.transform.position.x),zombie.theZombieRow))
                    {
                        // Native stun without the corn sprite; do not hide or alter existing butter effects.
                        zombie.Buttered(3f, false);
                        Observe("ironStun","Iron Squash applied 3s stun without corn sprite");
                    }
                }
            }
        }
        [HarmonyPatch(typeof(SnowMap),"Freeze")]
        private static class BlizzardScope
        {
            [HarmonyPrefix] private static void Prefix(out int __state)
            {__state=blizzardDepth;blizzardDepth++;Observe("snowStep","Native blizzard freeze step observed");}
            [HarmonyFinalizer] private static Exception? Finalizer(int __state,Exception? __exception)
            {blizzardDepth=__state;return __exception;}
        }
        [HarmonyPatch(typeof(FreezedPlant),nameof(FreezedPlant.FreezePlant))]
        private static class BlizzardImmunity
        {
            [HarmonyPrefix]
            private static bool Prefix(Plant __0,ref FreezedPlant __result)
            {
                if(__0==null || !FusionReworkRules.BlockBlizzard(blizzardDepth>0,IsSnow(__0))) return true;
                __result=null!;
                Observe("blizzard","Snow plant blizzard freeze blocked | plant="+(int)__0.thePlantType);
                return false;
            }
        }
        // Run the actual Producer cycle, without ScaredySun's acceleration.
        [HarmonyPatch(typeof(ScaredySun),nameof(ScaredySun.ProducerUpdate))]
        private static class SunnyProduction
        {
            [HarmonyPrefix]
            private static bool Prefix(ScaredySun __instance)
            {
                if(__instance==null || __instance.thePlantType!=PlantType.ScaredSun) return true;
                ObservePlant("Sunny production",__instance);
                if(!Running(__instance)) return false;
                var data=PlantDataManager.GetPlantData(PlantType.SunFlower);
                if(data==null || data.produceInterval<=0) return false;
                __instance.thePlantProduceInterval=data.produceInterval;
                NativeProducerCycle.Tick(__instance);
                Release(__instance,Time.deltaTime);
                return false;
            }
        }
        [HarmonyPatch(typeof(Producer),"ProduceSun")]
        private static class SunnyStore
        {
            [HarmonyPrefix]
            private static bool Prefix(Producer __instance)
            {
                if(__instance==null || __instance.thePlantType!=PlantType.ScaredSun) return true;
                ObservePlant("Sunny output",__instance);
                if(Running(__instance)) {Bank(__instance).AddCycle();Observe("sunStored","Sunny stored 25 Sun");Release(__instance,0);}
                return false;
            }
        }
        private static void Release(Plant plant,float dt)
        {
            var bank=Bank(plant);
            bool scared=Scared(plant);
            int amount=bank.RequestRelease(dt,scared);
            if(amount<=0 || CreateItem.Instance==null) return;
            // One native pickup can carry an exact value (including odd halves).
            // realCost is the game's persistent explicit-value override.
            var obj=CreateItem.Instance.SetCoin(plant.thePlantColumn,plant.thePlantRow,(int)ItemType.NormalSun,0);
            var coin=obj!=null ? obj.GetComponent<CoinSun>() : null;
            if(coin==null) return;
            coin.realCost=amount;
            coin.sunPrice=amount;
            bank.CommitRelease(amount);
            Observe("sunPaid"+scared,"Sunny payout | amount="+amount+" | scared="+scared+" | retained="+bank.Stored);
        }
        [HarmonyPatch(typeof(PlantDataManager),nameof(PlantDataManager.Init))]
        private static class StatsReady
        {
            [HarmonyPostfix,HarmonyPriority(Priority.Last)] private static void Postfix() => RefreshStats();
        }
        [HarmonyPatch(typeof(Board),nameof(Board.OnDestroy))]
        private static class ClearBoard
        {
            [HarmonyPostfix] private static void Postfix() {reserves.Clear();iceClocks.Clear();observations.Clear();ironSpawns.Clear();}
        }
        // Do not patch Plant.DieEventMustExecute: its empty native base body
        // may share code with unrelated functions. Startup classification was
        // entering that detour with a non-Plant pointer (alpha15 crash).
        // Banks use Unity instance IDs and expire with the board; retaining a
        // dead plant's small managed bank until then never touches native memory.
    }
}
