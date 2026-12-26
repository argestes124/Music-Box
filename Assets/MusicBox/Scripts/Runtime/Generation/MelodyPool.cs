using System;
using UnityEngine;

namespace MusicBox
{
    [Serializable]
    public class Phrase
    {
        public string id, title;
        public int beats;
        public int[] player, cat;
        public int At(int i) => (i<beats ? player[i] : cat[i-beats])-1;
    }

    [Serializable]
    public class MelodyMap
    {
        public Phrase song;
        public int seed, start, goal, shortest, wins, fastest, melodies, forks, misleading, hidden;
        public string path, shortestPath;
        // One-based optional cell / beat values. Zero keeps legacy basic maps unchanged.
        public int slot, keyCell, knockBeat, pickBeat, d0, dr, bypass, goodShort, goodSong, noWall;
        public string tag, counter;
        public int doorA,doorB,entryCell,portalBeat,rock,breakBeat,throughBeat,baton,batonBeat,restBeat,minCuts,shortMask,counterMask;
        public string Group=>string.IsNullOrEmpty(tag)?"":tag.Length==5?tag.Substring(0,1)+tag.Substring(3,1):tag;
        public int DisplayTone(int beat)=>restBeat==beat+1?song.At(beat):Sound(beat);
        public int Sound(int beat)=>breakBeat==beat+1?-2:restBeat==beat+1?-3:knockBeat==beat+1?-1:song.At(beat);
        public string Category=>slot<7?"基础逆序":goodShort==fastest?"核心巩固":"常规学习";
        public int dependency;
        public string evidence;
        public string Relation=>dependency>0?"D"+dependency:tag!=null&&tag.Length==5?"D1":"—";
        public string Roles=>keyCell==0?"":(dr==d0?"P1":"P2")+(pickBeat<=song.beats?" · R1":" · R2");
        public int[] notes; // bottom row first, zero-based scale degrees
        public static Vector2Int Cell(int n)=>new Vector2Int(n%6+1,n/6+1);
        public static Vector2Int Dir(char c)=>c=='U'?Vector2Int.up:c=='D'?Vector2Int.down:c=='L'?Vector2Int.left:Vector2Int.right;
        public string Fingerprint => doorA+":"+doorB+":"+rock+":"+baton+":"+breakBeat+":"+restBeat+":"+song.id+":"+keyCell+":"+knockBeat+":"+start+":"+goal+":"+string.Join("",notes);
        public void Apply(LevelDefinition target)
        {
            target.key=keyCell>0?Cell(keyCell-1):default;target.map=this;target.start=Cell(start);target.goal=Cell(goal);
            target.size=new Vector2Int(6,6);
            target.portalA=doorA==0?default:Cell(doorA-1);
            target.portalB=doorB==0?default:Cell(doorB-1);
            target.conductor=baton==0?default:Cell(baton-1);
            target.stones=rock==0?Array.Empty<Vector2Int>():new[]{Cell(rock-1)};
            target.cutLimit=2;
        }
    }

    public sealed class MelodyPool : ScriptableObject
    {
        public MelodyMap[] maps=Array.Empty<MelodyMap>();
        public int slot;
    }
}
