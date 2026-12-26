using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using MusicBox.Authoring;

namespace MusicBox.EditorTests
{
    public static class ChapterChecks
    {
        public static string Test()
        {
            int edited=0,walks=0;
            foreach(var slots in new[]{new[]{2,3,4,5},new[]{7,8},new[]{10,11,12,13}})
            {
                var pools=slots.Select(ChinaScene.Pool).ToArray();
                for(int round=0;round<100;round++)
                {
                    var past=new List<MelodyMap>();
                    for(int j=0;j<slots.Length;j++)
                    {
                        int slot=slots[j];
                        var p=pools[j];
                        int pick=ChapterDraw.Choose(pools.Skip(j).ToArray(),slot,past,-1,-1,round*27+slot);
                        var m=p.maps[pick];
                        if(past.Any(x=>x.song.id==m.song.id||x.path==m.path))throw new Exception("duplicate");
                        if(slot==11&&past.Last().tag==m.tag)throw new Exception("K2/K3");
                        if(slot==13&&past.Last().tag[1]==m.tag[1]&&(past.Last().pickBeat<=past.Last().song.beats)==(m.pickBeat<=m.song.beats))
                            throw new Exception("WK role pair");
                        past.Add(m);
                    }
                    walks++;
                }
                foreach(var pool in pools)
                foreach(var original in pool.maps)
                {
                    var copy=JsonUtility.FromJson<MelodyMap>(JsonUtility.ToJson(original));
                    copy.path="";
                    if(PracticeWindow.Recheck(copy)!="" || !PracticeLibrary.Verify(copy))throw new Exception("edit solve "+pool.slot);
                    if(copy.keyCell!=0)copy.keyCell=copy.goal+1;else copy.goal=copy.start;
                    if(PracticeWindow.Recheck(copy)=="")throw new Exception("overlap accepted");
                    if(original.start==original.goal)throw new Exception("mutated original");
                    edited++;
                }
            }
            foreach(int slot in MechanismSolver.Slots)
            {
                var songs=slot<9?PracticeLibrary.Read():PracticeLibrary.Egypt();
                var tags=PracticeLibrary.Choices(slot);
                string[] Sample()=>MechanismGenerator.Generate(slot,songs,tags,47,5,out _).Select(m=>m.Fingerprint).ToArray();
                var a=Sample();
                if(a.Length!=5||!a.SequenceEqual(Sample()))throw new Exception("seed "+slot);
            }
            return $"PASS {walks} chapter draws, {edited} edit + overlap tests, 6 seed repeats.";
        }
    }
}
