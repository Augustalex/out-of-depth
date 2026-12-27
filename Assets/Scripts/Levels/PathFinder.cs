using System;
using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace LightSnack.Levels
{
    /// <summary>
    /// Shows the way through the level. Each goal has a map of how far it is to swim there from everywhere, and a
    /// fish finds its way by going where that gets shorter. One map serves any number of fish.
    /// </summary>
    public sealed class PathFinder : IDisposable
    {
        public const float CellSize = 2f;
        public const float Unreachable = 1e6f;
        const int MaxGoals = 48;
        /// <summary>Room a fish needs on each side.</summary>
        const float Room = 1.1f;

        public static PathFinder Current { get; private set; }

        readonly LevelMap map;
        readonly int2 cells;
        readonly List<Block> blocks = new();
        readonly Vector2[] goals = new Vector2[MaxGoals];
        NativeArray<float> room;
        NativeArray<float> fields;
        int goalCount;

        public sealed class Block
        {
            public Vector2 Centre;
            public float Radius;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => Current = null;

        public PathFinder(LevelMap map)
        {
            this.map = map;
            cells = (int2)math.ceil((float2)map.Points / CellSize);
            room = new NativeArray<float>(cells.x * cells.y, Allocator.Persistent);
            fields = new NativeArray<float>(cells.x * cells.y * MaxGoals, Allocator.Persistent);
            Survey();
            Current = this;
        }

        public void Dispose()
        {
            if (Current == this) Current = null;
            room.Dispose();
            fields.Dispose();
        }

        internal Waters ToWaters() => new()
        {
            Distance = map.Distances, Points = map.Points, Surface = map.Surface, Paths = fields, Cells = cells,
        };

        /// <summary>Starts keeping a map of the way to a place. Returns its number.</summary>
        public int AddGoal(Vector2 place)
        {
            if (goalCount == MaxGoals) throw new InvalidOperationException("Too many places to find the way to");
            MoveGoal(goalCount, place);
            return goalCount++;
        }

        public void MoveGoal(int goal, Vector2 place)
        {
            goals[goal] = place;
            Solve(goal);
        }

        /// <summary>Looks at the level again after its rock has changed.</summary>
        public void Refresh()
        {
            Survey();
            SolveAll();
        }

        /// <summary>Closes off a round area until the block is removed.</summary>
        public Block AddBlock(Vector2 centre, float radius)
        {
            var block = new Block { Centre = centre, Radius = radius };
            blocks.Add(block);
            Survey();
            SolveAll();
            return block;
        }

        public void Remove(Block block)
        {
            if (!blocks.Remove(block)) return;
            Survey();
            SolveAll();
        }

        /// <summary>How far it is to swim to a goal, or <see cref="Unreachable"/>.</summary>
        public float DistanceTo(int goal, Vector2 from)
        {
            int2 cell = math.clamp((int2)((float2)from / CellSize), 0, cells - 1);
            float best = Unreachable;
            for (int y = -1; y <= 1; y++)
            for (int x = -1; x <= 1; x++)
            {
                int2 near = math.clamp(cell + new int2(x, y), 0, cells - 1);
                best = math.min(best, fields[goal * cells.x * cells.y + near.y * cells.x + near.x]);
            }
            return best;
        }

        /// <summary>Which way to swim to get closer to a goal, or zero when there is no way.</summary>
        public Vector2 WayTo(int goal, Vector2 from) => ToWaters().WayTo(goal, from);

        void SolveAll()
        {
            for (int i = 0; i < goalCount; i++) Solve(i);
        }

        void Survey()
        {
            for (int y = 0; y < cells.y; y++)
            for (int x = 0; x < cells.x; x++)
            {
                Vector2 centre = (Vector2)(new float2(x, y) + 0.5f) * CellSize;
                float free = centre.y > map.Surface - Room ? -1f : map.Distance(centre);
                foreach (Block block in blocks)
                    if (Vector2.Distance(centre, block.Centre) < block.Radius)
                        free = -1f;
                room[y * cells.x + x] = free;
            }
        }

        void Solve(int goal)
        {
            int count = cells.x * cells.y;
            new SolveJob
            {
                Cells = cells, Room = room, Goal = (int2)((float2)goals[goal] / CellSize),
                Field = fields.GetSubArray(goal * count, count),
            }.Run();
        }

        /// <summary>Spreads out from the goal, nearest first. Swimming close to rock counts as further.</summary>
        [BurstCompile]
        struct SolveJob : IJob
        {
            const int Buckets = 64;

            public int2 Cells;
            [ReadOnly] public NativeArray<float> Room;
            public int2 Goal;
            public NativeArray<float> Field;

            public void Execute()
            {
                for (int i = 0; i < Field.Length; i++) Field[i] = Unreachable;
                // Costs per step stay far below the number of buckets, so a ring of them keeps everything in order.
                var ring = new NativeArray<UnsafeList<int2>>(Buckets, Allocator.Temp);
                for (int i = 0; i < Buckets; i++) ring[i] = new UnsafeList<int2>(64, Allocator.Temp);

                int2 start = NearestOpen(math.clamp(Goal, 0, Cells - 1));
                if (start.x < 0) return;
                Field[start.y * Cells.x + start.x] = 0f;
                Push(ring, 0, start);
                int empty = 0;
                for (int bucket = 0; empty < Buckets; bucket++)
                {
                    int slot = bucket % Buckets;
                    empty++;
                    for (int i = 0; i < ring[slot].Length; i++)
                    {
                        empty = 0;
                        int2 cell = ring[slot][i];
                        float here = Field[cell.y * Cells.x + cell.x];
                        if ((int)here != bucket) continue;
                        Spread(ring, cell, here);
                    }
                    UnsafeList<int2> done = ring[slot];
                    done.Clear();
                    ring[slot] = done;
                }
            }

            void Spread(NativeArray<UnsafeList<int2>> ring, int2 cell, float here)
            {
                for (int y = -1; y <= 1; y++)
                for (int x = -1; x <= 1; x++)
                {
                    if (x == 0 && y == 0) continue;
                    int2 to = cell + new int2(x, y);
                    if (math.any(to < 0) || math.any(to >= Cells)) continue;
                    int at = to.y * Cells.x + to.x;
                    float free = Room[at];
                    if (free < PathFinder.Room) continue;
                    if (x != 0 && y != 0 && (Room[cell.y * Cells.x + to.x] < 0f || Room[to.y * Cells.x + cell.x] < 0f)) continue;

                    float step = (x != 0 && y != 0 ? 1.41421f : 1f) * CellSize * (1f + 1.2f * math.saturate((4f - free) / 4f));
                    float reached = here + step;
                    if (reached >= Field[at] - 0.01f) continue;
                    Field[at] = reached;
                    Push(ring, (int)reached % Buckets, to);
                }
            }

            static void Push(NativeArray<UnsafeList<int2>> ring, int slot, int2 cell)
            {
                UnsafeList<int2> bucket = ring[slot];
                bucket.Add(cell);
                ring[slot] = bucket;
            }

            int2 NearestOpen(int2 cell)
            {
                for (int reach = 0; reach < 8; reach++)
                for (int y = -reach; y <= reach; y++)
                for (int x = -reach; x <= reach; x++)
                {
                    if (math.max(math.abs(x), math.abs(y)) != reach) continue;
                    int2 near = cell + new int2(x, y);
                    if (math.all(near >= 0) && math.all(near < Cells) && Room[near.y * Cells.x + near.x] >= PathFinder.Room)
                        return near;
                }
                return -1;
            }
        }
    }

    /// <summary>The level as jobs see it.</summary>
    public struct Waters : IComponentData
    {
        [ReadOnly] public NativeArray<float> Distance;
        [ReadOnly] public NativeArray<float> Paths;
        public int2 Points;
        public int2 Cells;
        public float Surface;

        public readonly bool IsLevel => Points.x > 0;

        public readonly float RoomAt(float2 position) => LevelMap.Sample(Distance, Points, position);

        public readonly float2 AwayFromRock(float2 position) =>
            math.normalizesafe(LevelMap.Gradient(Distance, Points, position));

        /// <summary>Which way to swim to get closer to a goal, or zero when there is no way.</summary>
        public readonly float2 WayTo(int goal, float2 position)
        {
            int start = goal * Cells.x * Cells.y;
            int2 cell = math.clamp((int2)(position / PathFinder.CellSize), 1, Cells - 2);
            float here = Paths[start + cell.y * Cells.x + cell.x];
            // Straight at the neighbour that gets closest, measured from where the fish is.
            float best = float.MaxValue;
            float2 way = 0f;
            for (int y = -1; y <= 1; y++)
            for (int x = -1; x <= 1; x++)
            {
                if (x == 0 && y == 0) continue;
                int2 to = cell + new int2(x, y);
                float there = Paths[start + to.y * Cells.x + to.x];
                if (there >= PathFinder.Unreachable) continue;
                float2 offset = ((float2)to + 0.5f) * PathFinder.CellSize - position;
                float total = there + math.length(offset) * 1.05f;
                if (total >= best) continue;
                best = total;
                way = offset;
            }
            return here <= 0.01f && best > 8f ? 0f : math.normalizesafe(way);
        }
    }
}
