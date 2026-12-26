using System;
using System.Collections.Generic;
using UnityEngine;

namespace MusicBox
{
    /// <summary>Snapshot after one beat. Entry and broken are events on this beat only.</summary>
    public readonly struct BoardState
    {
        public readonly Vector2Int position, entry, broken;
        public readonly bool hasKey;
        // Share unmodified snapshots. Only a first collision needs a new array.
        readonly bool[] cleared;

        internal BoardState(Vector2Int position, int stoneCount)
            : this(position, false, new bool[stoneCount]) { }

        BoardState(Vector2Int position, bool hasKey, bool[] cleared,
                   Vector2Int entry = default, Vector2Int broken = default)
        {
            this.position = position;
            this.hasKey = hasKey;
            this.cleared = cleared;
            this.entry = entry;
            this.broken = broken;
        }

        public bool IsBroken(int index) =>
            cleared != null && (uint)index < cleared.Length && cleared[index];

        internal BoardState Hold() => new BoardState(position, hasKey, cleared);

        internal BoardState Break(Vector2Int at, int index)
        {
            var next = (bool[])cleared.Clone();
            next[index] = true;
            return new BoardState(position, hasKey, next, broken: at);
        }

        internal BoardState Land(Vector2Int target, Vector2Int via, Vector2Int key) =>
            new BoardState(target, hasKey || target == key, cleared, via);
    }

    /// <summary>One-based cells, zero-based command indices. History stores only changed ranges.</summary>
    public sealed class ScoreModel
    {
        readonly Vector2Int size, goal, key, portalA, portalB, conductor;
        readonly int maxCuts;
        int acquiredAt = -1, nextId;
        // A cut refers to a stable command id, even across swaps of identical directions.
        // The short id list is immutable and shared by unchanged history entries.
        int[] cuts = Array.Empty<int>();
        readonly struct Command
        {
            public readonly int id;
            public readonly Vector2Int direction;
            public Command(int id, Vector2Int direction)
            {
                if (direction.sqrMagnitude != 1) throw new ArgumentException("Expected cardinal direction");
                this.id = id;
                this.direction = direction;
            }
        }
        readonly Dictionary<Vector2Int, int> stones = new Dictionary<Vector2Int, int>();
        readonly List<Command> steps = new List<Command>();
        readonly List<BoardState> player = new List<BoardState>(), echo = new List<BoardState>();
        readonly Stack<Edit> undo = new Stack<Edit>(), redo = new Stack<Edit>();
        readonly struct Edit
        {
            public readonly int at;
            public readonly Command[] old, next;
            public readonly int[] beforeCuts, afterCuts;
            public Edit(int i,Command[] old,Command[] next,int[] beforeCuts,int[] afterCuts)
            {
                at=i;this.old=old;this.next=next;
                this.beforeCuts=beforeCuts;this.afterCuts=afterCuts;
            }
        }
        public ScoreModel(Vector2Int size, Vector2Int start, Vector2Int goal)
            : this(size, start, goal, default, default, default, null) { }

        public ScoreModel(LevelDefinition level)
            : this(level.size, level.start, level.goal, level.key, level.portalA, level.portalB, level.stones,
                   level.conductor, level.cutLimit) { }

        ScoreModel(Vector2Int size, Vector2Int start, Vector2Int goal, Vector2Int key,
                   Vector2Int portalA, Vector2Int portalB, Vector2Int[] obstacles,
                   Vector2Int conductor = default, int cutLimit = 0)
        {
            this.size = size;
            this.goal = goal;
            this.key = key;
            this.portalA = portalA;
            this.portalB = portalB;
            this.conductor = conductor;
            maxCuts = Math.Max(0, cutLimit);
            if (conductor != default && !Inside(conductor)) throw new ArgumentOutOfRangeException(nameof(conductor));
            if (!Inside(start) || !Inside(goal)) throw new ArgumentException("Start and goal must be on the board.");
            if (key != default && !Inside(key)) throw new ArgumentOutOfRangeException(nameof(key));
            if ((portalA != default || portalB != default) &&
                (!Inside(portalA) || !Inside(portalB) || portalA == portalB))
                throw new ArgumentException("Portals require two distinct cells on the board.");
            if (obstacles != null)
            {
                for (int i = 0; i < obstacles.Length; i++)
                {
                    if (!Inside(obstacles[i])) throw new ArgumentOutOfRangeException(nameof(obstacles));
                    stones.Add(obstacles[i], i);
                }
            }
            var initial = new BoardState(start, stones.Count);
            player.Add(initial);
            echo.Add(initial);
        }

        bool Inside(Vector2Int p) => p.x >= 1 && p.x <= size.x && p.y >= 1 && p.y <= size.y;

        BoardState Step(BoardState previous, Vector2Int direction)
        {
            var target = previous.position + direction;
            if (!Inside(target)) return previous.Hold();
            if (stones.TryGetValue(target, out int index) && !previous.IsBroken(index))
                return previous.Break(target, index);
            // Send exactly once. Only a later move into a portal triggers it again.
            if (target == portalA) return previous.Land(portalB, target, key);
            if (target == portalB) return previous.Land(portalA, target, key);
            return previous.Land(target, default, key);
        }

        public int Count => steps.Count;
        public Vector2Int Position => PlayerAt(Count);
        public Vector2Int Direction(int i) => steps[i].direction;
        public int CutLimit => acquiredAt >= 0 ? maxCuts : 0;
        public int RemainingCuts => CutLimit - cuts.Length;
        public bool IsCut(int playerIndex) => (uint)playerIndex < Count &&
                                             Array.IndexOf(cuts, steps[playerIndex].id) >= 0;
        public void ToggleCut(int playerIndex)
        {
            if ((uint)playerIndex >= Count || CutLimit == 0) return;
            int id = steps[playerIndex].id;
            int[] next;
            if (IsCut(playerIndex))
                next = Array.FindAll(cuts, item => item != id);
            else
            {
                if (RemainingCuts == 0) return;
                next = new int[cuts.Length+1];
                cuts.CopyTo(next,0);
                next[cuts.Length] = id;
            }
            // An empty range at the end preserves the entire player route.
            Change(Count,0,Array.Empty<Command>(),next);
        }
        public BoardState PlayerState(int completed) => player[completed];
        public Vector2Int PlayerAt(int completed) => PlayerState(completed).position;
        public Vector2Int EchoAt(int completed) => EchoState(completed).position;
        public BoardState EchoState(int completed)
        {
            if (completed < 0 || completed > Count) throw new ArgumentOutOfRangeException(nameof(completed));
            while (echo.Count <= completed)
            {
                int i=Count-echo.Count;
                var last=echo[echo.Count-1];
                echo.Add(IsCut(i) ? last.Hold() : Step(last,Direction(i)));
            }
            return echo[completed];
        }

        // Preview a possible rest without mutating the score, history or collected items.
        public BoardState Predict(int toggle=-1)
        {
            if(toggle<0 || toggle>=Count || CutLimit==0 || (!IsCut(toggle) && RemainingCuts==0))
                return EchoState(Count);
            var state=PlayerState(Count).Hold();
            for(int i=Count-1;i>=0;i--)
                state=IsCut(i)^(i==toggle) ? state.Hold() : Step(state,Direction(i));
            return state;
        }

        public bool PredictWarp(int toggle)
        {
            bool allowed=toggle>=0&&toggle<Count&&CutLimit>0&&(IsCut(toggle)||RemainingCuts>0);
            var state=PlayerState(Count).Hold();
            for(int i=Count-1;i>=0;i--)
            {
                if(IsCut(i)^(allowed&&i==toggle))continue;
                state=Step(state,Direction(i));
                if(state.entry!=default)return true;
            }
            return false;
        }
        public bool WouldWin => Count > 0 && EchoAt(Count) == goal &&
                                (key == default || EchoState(Count).hasKey);
        public bool CanUndo=>undo.Count!=0;
        public bool CanRedo=>redo.Count!=0;
        void Apply(Edit e,bool reverse)
        {
            var removed=reverse?e.next:e.old;
            var added=reverse?e.old:e.next;
            steps.RemoveRange(e.at,removed.Length);
            steps.InsertRange(e.at,added);
            player.RemoveRange(e.at+1,player.Count-e.at-1);
            if(acquiredAt>e.at) acquiredAt=-1;
            for(int i=e.at;i<Count;i++)
            {
                var after=Step(player[i],Direction(i));
                player.Add(after);
                if(acquiredAt<0 && after.position==conductor) acquiredAt=i+1;
            }
            cuts=acquiredAt<0 ? Array.Empty<int>() : (reverse ? e.beforeCuts : e.afterCuts);
            echo.Clear();echo.Add(player[Count].Hold());
        }
        void Change(int i,int count,Command[] next,int[] nextCuts=null)
        {
            var edit=new Edit(i,steps.GetRange(i,count).ToArray(),next,cuts,nextCuts??cuts);
            Apply(edit,false); undo.Push(edit);redo.Clear();
        }
        public void Append(Vector2Int d)=>Insert(Count,d);
        public void Insert(int before,Vector2Int d)=>Change(before,0,new[]{new Command(nextId++,d)});
        public void Delete(int i)
        {
            int id=steps[i].id;
            Change(i,1,Array.Empty<Command>(),IsCut(i) ? Array.FindAll(cuts, n=>n!=id) : cuts);
        }
        public void Replace(int i,Vector2Int d)
        {
            if(Direction(i)!=d)Change(i,1,new[]{new Command(steps[i].id,d)});
        }
        public void Swap(int a,int b)
        {
            if(a==b)return;
            int i=Math.Min(a,b), n=Math.Abs(b-a)+1;
            var swapped=steps.GetRange(i,n).ToArray();
            (swapped[0],swapped[n-1])=(swapped[n-1],swapped[0]);
            Change(i,n,swapped);
        }
        public void Clear(){if(Count!=0) Change(0,Count,Array.Empty<Command>(),Array.Empty<int>());}
        public void Undo(){if(CanUndo){var e=undo.Pop();Apply(e,true);redo.Push(e);}}
        public void Redo(){if(CanRedo){var e=redo.Pop();Apply(e,false);undo.Push(e);}}
    }
}
