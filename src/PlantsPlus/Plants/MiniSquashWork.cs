using System;
using System.Runtime.CompilerServices;
using Il2Cpp;
using UnityEngine;

namespace PlantsPlus.Plants
{
    // The injected component is only a lifecycle relay, as BumpingFusionRunner.
    public sealed class MiniSquashRunner:MonoBehaviour
    {
        public MiniSquashRunner(IntPtr pointer):base(pointer){}
        public void Update()=>MiniSquashWork.Tick(gameObject);
    }

    internal static class MiniSquashWork
    {
        private static readonly MiniSpawnQueue pending=new();
        private static int requests,spawnTraces;
        internal static void Clear()=>pending.Clear();
        internal static void EnsureRunner(Board board)
        {
            if(board!=null && board.gameObject.GetComponent<MiniSquashRunner>()==null)board.gameObject.AddComponent<MiniSquashRunner>();
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void Queue(int board,int row,float x,float y,int frame)
        {
            pending.Enqueue(new MiniSpawnRequest(board,row,x,y,frame));
            if(requests++<6)Plugin.Logger.LogInfo("[Big Crunchweed] Mini queued | no native spawn in attack callback");
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void Tick(GameObject owner)
        {
            var board=Board.Instance;
            if(board==null||board.gameObject!=owner||GameAPP.theGameStatus!=GameStatus.InGame||Time.deltaTime<=0)return;
            pending.Drain(owner.GetInstanceID(),Time.frameCount,r=>Spawn(r.Board,r.Row,r.X,r.Y),Core.TrioWeeds.Report);
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Spawn(int boardId,int row,float x,float y)
        {
            var board=Board.Instance;if(board==null||board.gameObject.GetInstanceID()!=boardId)return;
            bool trace=spawnTraces++<6;
            if(trace)Plugin.Logger.LogInfo("[Big Crunchweed] Deferred mini | resolve template");
            var template=Template();
            if(trace)Plugin.Logger.LogInfo("[Big Crunchweed] Deferred mini | clone");
            var root=NativeMiniSquash.Clone(template);
            try
            {
                if(trace)Plugin.Logger.LogInfo("[Big Crunchweed] Deferred mini | initialize");
                Initialize(root,row,x,y);
                if(trace)Plugin.Logger.LogInfo("[Big Crunchweed] Deferred mini ready | six nuclear jumps");
            }
            catch{UnityEngine.Object.Destroy(root);throw;}
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static GameObject Template()
        {
            var prefabs=GameAPP.resourcesManager?.plantPrefabs;
            if(prefabs==null||!prefabs.ContainsKey(PlantType.SquashPumpkin))throw new InvalidOperationException("Native SquashPumpkin prefab unavailable");
            var template=prefabs[PlantType.SquashPumpkin].GetComponent<SquashPumpkin>()?.squashPrefab_nuclear;
            if(template==null||template.GetComponent<LittleSquash>()==null)throw new InvalidOperationException("Native nuclear LittleSquash prefab unavailable");
            return template;
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Initialize(GameObject root,int row,float x,float y)
        {
            var board=Board.Instance;
            root.transform.position=new Vector3(x,y,0f);
            if(board!=null)root.transform.SetParent(board.transform,true);
            var mini=root.GetComponent<LittleSquash>();
            mini.theRow=row;mini.board=board;mini.thePlantType=PlantType.NuclearSquash;mini.maxCrashCount=6;
            var data=PlantDataManager.GetPlantData(PlantType.NuclearSquash);mini.theDamage=Math.Max(1,(data?.attackDamage??3600)/8);
        }
    }
}
