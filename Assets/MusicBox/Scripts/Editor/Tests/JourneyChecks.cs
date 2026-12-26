using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using MusicBox.Authoring;

namespace MusicBox.EditorTests
{
    public static class JourneyChecks
    {
        public static string Run()
        {
            if(EditorApplication.isPlaying)throw new Exception("请先退出运行");
            int total=0,draws=0,edits=0,cuts=0;
            var songs=PracticeLibrary.Later().ToDictionary(s=>s.id);
            var maps=new List<MelodyMap>();
            foreach(var slot in JourneySolver.Levels)
            {
                var pool=ChinaScene.Pool(slot);
                if(!pool||pool.maps.Length<1)throw new Exception("missing "+slot);
                foreach(var m in pool.maps)
                {
                    var song=songs[m.song.id];
                    if(!song.player.SequenceEqual(m.song.player)||!song.cat.SequenceEqual(m.song.cat)||!PracticeLibrary.Verify(m))throw new Exception("song "+slot);
                    var other=JsonUtility.FromJson<MelodyMap>(JsonUtility.ToJson(m));
                    other.path="";
                    if(PracticeWindow.Recheck(other)!=""||!JourneyLibrary.Replay(other))throw new Exception("repair "+slot);
                    other.goal=other.start;
                    if(PracticeWindow.Recheck(other)=="")throw new Exception("overlap "+slot);
                    edits++;
                    if(m.baton>0)
                    {
                        var l=ScriptableObject.CreateInstance<LevelDefinition>();
                        m.Apply(l);
                        var score=new ScoreModel(l);
                        foreach(char d in m.path)score.Append(MelodyMap.Dir(d));
                        int cut=2*m.song.beats-m.restBeat;
                        var preview=score.Predict(cut);
                        bool warp=score.PredictWarp(cut);
                        if(score.WouldWin||score.RemainingCuts!=2)throw new Exception("zero cut");
                        score.ToggleCut(cut);
                        var end=score.EchoState(score.Count);
                        if(!score.WouldWin||score.RemainingCuts!=1||end.position!=preview.position||end.hasKey!=preview.hasKey||
                            end.IsBroken(0)!=preview.IsBroken(0)||warp!=Enumerable.Range(1,score.Count).Any(i=>score.EchoState(i).entry!=default))
                            throw new Exception("prediction "+slot);
                        score.ToggleCut(cut);
                        if(score.RemainingCuts!=2||score.WouldWin)throw new Exception("restore");
                        UnityEngine.Object.DestroyImmediate(l);cuts++;
                    }
                    total++;maps.Add(m);
                }
                EditorUtility.SetDirty(pool);AssetDatabase.SaveAssetIfDirty(pool);
            }
            foreach(int first in new[]{15,21,28})
            {
                var pools=Enumerable.Range(first,5).Select(ChinaScene.Pool).ToArray();
                for(int test=0;test<150;test++)
                {
                    var past=new List<MelodyMap>();
                    for(int i=0;i<5;i++)
                    {
                        int index=ChapterDraw.Choose(pools.Skip(i).ToArray(),first+i,past,-1,-1,9281*test+i);
                        var m=pools[i].maps[index];
                        if(past.Any(x=>x.path==m.path||x.song.id==m.song.id||x.tag==m.tag))throw new Exception("duplicate "+m.slot);
                        past.Add(m);
                    }
                    if(past.Where(m=>m.tag.Length>2).Select(m=>m.Group).Distinct().Count()!=(first==15?2:3))throw new Exception("coverage "+first);
                    draws++;
                }
            }
            foreach(int slot in Enumerable.Range(1,32))
            {
                string name=ChinaScene.PracticeId(slot);
                var l=AssetDatabase.LoadAssetAtPath<LevelDefinition>(ChinaScene.PracticeRoot+name+".asset");
                if(!l||l.campaignSlot!=slot||l.nextScene!=(slot==32?"":ChinaScene.PracticeId(slot+1))||
                    !EditorBuildSettings.scenes.Any(x=>x.enabled&&x.path.EndsWith("/"+name+".unity")))
                    throw new Exception("chain "+slot);
                if(l.pool&&(!l.theme.music.knock||!l.theme.music.pickup||slot>=28&&!l.theme.music.fracture))throw new Exception("audio "+slot);
            }
            PracticeLibrary.Snapshot();
            string details=string.Join(", ",maps.GroupBy(x=>x.Relation).Select(g=>g.Key+"="+g.Count()));
            var result=$"{total} maps, {edits} repairs and overlap tests, {cuts} cut forecasts/restores, {draws} chapter draws. {details}. "+PracticeLibrary.Audit();
            File.WriteAllText(PracticeLibrary.Report+"/JourneyChecks.txt",result);return result;
        }
    }
}
