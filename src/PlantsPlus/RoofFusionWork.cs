using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Il2Cpp;
using UnityEngine;

namespace PlantsPlus.Core
{
    public sealed class RoofFusionRunner : MonoBehaviour
    {
        public RoofFusionRunner(IntPtr pointer) : base(pointer) { }
        public void Update() => RoofFusionWork.Tick(gameObject);
    }

    internal static class RoofFusionWork
    {
        private sealed class Job
        {
            internal Board Board = null!;
            internal Plant Parent = null!;
            internal Plant? Second;
            internal Bucket? Device;
            internal PlantType ParentType, SecondType;
            internal bool RequiresRoofSupport, HasSecond, HasDevice;
            internal int Result, Column, Row, Frames = 1;
        }

        private static readonly List<Job> pending = new();

        internal static void Observe(Plant source)
        {
            Board? board = Board.Instance;
            if (!NightRoofSupportedFusion.IsRoof(board) || source == null ||
                (int)source.thePlantType != Plants.BounceShroom.ID ||
                !Plants.SuperaquaShroom.IsLiveBoardPlant(source)) return;
            int column = source.thePlantColumn, row = source.thePlantRow;
            if (BumpingShroomBootstrap.CountLobShrooms(column, row) >= 3) return;
            var plants = Lawnf.Get1x1Plants(column, row);
            for (int i = 0; plants != null && i < plants.Count; i++)
            {
                Plant other = plants[i];
                if (other == null || other == source || other.dying || other.thePlantHealth <= 0) continue;
                int result = NightRoofSupportedFusion.Result((int)source.thePlantType, (int)other.thePlantType);
                if (result < 0 || !SupportedRoofTile(board!, column, row)) continue;
                TryQueue(board!, source, result, column, row, other, null, true);
                return;
            }
        }

        internal static bool Queue(Board board, Plant parent, int result, int column, int row, Plant? second = null) =>
            TryQueue(board, parent, result, column, row, second, null, false);

        internal static bool QueueRoofCard(Board board, Plant parent, int result, int column, int row) =>
            TryQueue(board, parent, result, column, row, null, null, true);

        internal static bool QueueDevice(Board board, Plant parent, int result, int column, int row, Bucket device) =>
            device != null && TryQueue(board, parent, result, column, row, null, device, false);

        private static bool TryQueue(Board board, Plant parent, int result, int column, int row,
            Plant? second, Bucket? device, bool requiresRoofSupport)
        {
            if (board == null || parent == null || parent == second || result == (int)parent.thePlantType ||
                !InBounds(board, column, row))
                return false;

            foreach (var queued in pending)
            {
                if (queued.Board != board) continue;
                bool sameTile = queued.Column == column && queued.Row == row;
                bool sameDevice = device != null && queued.Device == device;
                if (!sameTile && !sameDevice) continue;
                // Do not steal a second ingredient, device or result from a
                // different job just because it entered the same tile.
                return sameTile && queued.Parent == parent && queued.Result == result &&
                    queued.Second == second && queued.HasSecond == (second != null) &&
                    queued.Device == device && queued.HasDevice == (device != null) &&
                    queued.RequiresRoofSupport == requiresRoofSupport;
            }

            var job = new Job
            {
                Board = board, Parent = parent, Second = second, Device = device,
                ParentType = parent.thePlantType, SecondType = second == null ? PlantType.Nothing : second.thePlantType,
                HasSecond = second != null, HasDevice = device != null, RequiresRoofSupport = requiresRoofSupport,
                Result = result, Column = column, Row = row
            };
            pending.Add(job);
            try
            {
                if (board.GetComponent<RoofFusionRunner>() == null)
                    board.gameObject.AddComponent<RoofFusionRunner>();
                return true;
            }
            catch (Exception error)
            {
                pending.Remove(job);
                Plugin.Logger.LogError("[Roof Fusion] Queue admission failed: " + error);
                return false;
            }
        }

        private static bool InBounds(Board board, int x, int y) =>
            x >= 0 && y >= 0 && x < board.columnNum && y < board.rowNum;

        private static bool SupportedRoofTile(Board board, int x, int y)
        {
            if (!NightRoofSupportedFusion.IsRoof(board) || !InBounds(board, x, y)) return false;
            var grid = board.gridSystem?.GetGrid(x, y);
            return grid != null && NightRoofSupportedFusion.ValidSupport(board, grid, true);
        }

        private static bool Occupies(Plant? plant, PlantType expected, int column, int row)
        {
            if (plant == null || plant.dying || plant.thePlantHealth <= 0 || plant.thePlantType != expected ||
                plant.thePlantColumn != column || plant.thePlantRow != row) return false;
            var plants = Lawnf.Get1x1Plants(column, row);
            for (int i = 0; plants != null && i < plants.Count; i++)
                if (plants[i] == plant) return true;
            return false;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void Tick(GameObject owner)
        {
            if (GameAPP.theGameStatus != GameStatus.InGame) return;
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                if (i >= pending.Count) continue;
                Job job = pending[i];
                if (job.Board == null || job.Board != Board.Instance) { pending.RemoveAt(i); continue; }
                if (job.Board.gameObject != owner || job.Frames-- > 0) continue;
                try { Commit(job); }
                catch (Exception error) { Plugin.Logger.LogError("[Roof Fusion] " + error); }
                finally { pending.Remove(job); }
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Commit(Job job)
        {
            int x = job.Column, y = job.Row;
            var creator = CreatePlant.Instance;
            if (creator == null || !InBounds(job.Board, x, y) ||
                !Occupies(job.Parent, job.ParentType, x, y) ||
                (job.HasSecond && !Occupies(job.Second, job.SecondType, x, y)) ||
                (job.HasDevice && job.Device == null) ||
                (job.RequiresRoofSupport && !SupportedRoofTile(job.Board, x, y))) return;

            Plants.BumpingIngredientRemoval.Validate();
            // The native free, null-target path registers a NEW occupant.
            // Grid removal is by object identity, so the existing pot and
            // unrelated layers stay untouched. Keep the queue entry in flight
            // during SetPlant (which may call back into mod code).
            var type = (PlantType)job.Result;
            Plant created = creator.SetPlant(x, y, type, null, default, true, false, null);
            if (job.Board != Board.Instance || created == job.Parent || created == job.Second ||
                !Occupies(created, type, x, y))
            {
                Plugin.Logger.LogWarning("[Roof Fusion] Result was not placed; ingredients retained | result=" + job.Result);
                return;
            }

            if (Occupies(job.Parent, job.ParentType, x, y))
                Plants.BumpingIngredientRemoval.ByMix(job.Parent);
            if (job.HasSecond && Occupies(job.Second, job.SecondType, x, y))
                Plants.BumpingIngredientRemoval.ByMix(job.Second!);
            if (job.HasDevice && job.Device != null)
                UnityEngine.Object.Destroy(job.Device.gameObject);
            Plugin.Logger.LogInfo("[Roof Fusion] Committed result=" + job.Result + " | Tile=" + x + "," + y);
        }

        [HarmonyPatch(typeof(Board), "OnDestroy")]
        private static class EndBoard
        {
            [HarmonyPrefix]
            private static void Prefix(Board __instance)
            {
                for (int i = pending.Count - 1; i >= 0; i--)
                    if (pending[i].Board == null || pending[i].Board == __instance)
                        pending.RemoveAt(i);
            }
        }
    }
}
