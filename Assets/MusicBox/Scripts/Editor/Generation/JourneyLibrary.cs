using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace MusicBox.Authoring
{
    public static partial class PracticeLibrary
    {
        public static Phrase[] Later()
        {
            return new[]{"CT","JP"}.SelectMany(code=>{
                var data=JsonUtility.FromJson<Songs>(File.ReadAllText("Assets/MusicBox/Content/Themes/"+code+"/PracticeSongs.json"));
                if(data.tracks.Length!=12||data.beatMs!=410||data.degreeBase!=1||
                   data.tracks.Any(s=>!s.id.StartsWith(code+"-")||s.beats!=s.id[4]-48||s.player.Length!=s.beats||
                    s.cat.Length!=s.beats||s.player.Concat(s.cat).Any(x=>x<1||x>(code=="CT"?7:5))))throw new Exception(code+" 曲库错误");
                return data.tracks;
            }).ToArray();
        }
        public static void Snapshot()
        {
            var all=JourneySolver.Levels.SelectMany(i=>ChinaScene.Pool(i).maps).ToArray();
            File.WriteAllText(Report+"/Journey.json",JsonUtility.ToJson(new Export{maps=all},true));
        }
    }
    public static class JourneyLibrary
    {
        public static bool Replay(MelodyMap m)
        {
            var l=ScriptableObject.CreateInstance<LevelDefinition>();
            try
            {
                m.Apply(l);
                var score=new ScoreModel(l);int n=m.song.beats;
                foreach(var d in m.path)score.Append(MelodyMap.Dir(d));
                if(m.restBeat>0)score.ToggleCut(2*n-m.restBeat);
                if(!score.WouldWin||score.CutLimit!=(m.baton==0?0:2))return false;
                for(int i=0;i<2*n;i++)
                {
                    var a=i<n?score.PlayerState(i):score.EchoState(i-n);
                    var b=i<n?score.PlayerState(i+1):score.EchoState(i-n+1);
                    bool rest=i>=n&&score.IsCut(2*n-i-1);
                    int sound=rest?-3:b.broken!=default?-2:b.position==a.position&&b.entry==default?-1:l.Pitch(b.position);
                    if(sound!=m.Sound(i)||b.hasKey!=(m.pickBeat>0&&m.pickBeat<=i+1)||
                      (b.entry!=default)!=(m.portalBeat==i+1)||b.entry!=default&&b.entry!=MelodyMap.Cell(m.entryCell-1))return false;
                }
                return true;
            }
            finally{UnityEngine.Object.DestroyImmediate(l);}
        }
        public static string Fill(int from,int to)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("先退出运行");
            var all=PracticeLibrary.Later();
            var log=new System.Text.StringBuilder();
            var used=new HashSet<string>();
            foreach(int i in JourneySolver.Levels)
                if(ChinaScene.Pool(i))foreach(var a in ChinaScene.Pool(i).maps)used.Add(a.Fingerprint);
            foreach(int slot in JourneySolver.Levels.Where(i=>i>=from&&i<=to))
            {
                var songs=all.Where(s=>s.id.StartsWith(slot<20?"CT-":"JP-")).ToArray();
                var pool=ChinaScene.Pool(slot);
                int need=15-(pool?pool.maps.Length:0);
                var selected=new List<MelodyMap>();
                for(int round=0;round<4 && selected.Count<need;round++)
                {
                    var batch=JourneyGenerator.Generate(slot,songs,JourneySolver.Options(slot),20261227+slot+round*100,22,out var report);
                    log.AppendLine(report);
                    foreach(var m in batch)
                    {
                        if(selected.Count>=need)break;
                        if(!used.Add(m.Fingerprint))continue;
                        if(!Replay(m))throw new Exception("score mismatch "+slot+" "+m.tag);
                        selected.Add(m);
                    }
                }
                if(selected.Count>0)PracticeLibrary.Save(selected);
                log.AppendLine(slot+" 新增 "+selected.Count+" 缺口 "+(need-selected.Count));
            }
            Directory.CreateDirectory(PracticeLibrary.Report);
            File.WriteAllText(PracticeLibrary.Report+"/Batch"+from+".txt",log.ToString());
            return log.ToString();
        }
    }
}
