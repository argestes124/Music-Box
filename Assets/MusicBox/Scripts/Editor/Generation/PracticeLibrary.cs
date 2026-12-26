using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MusicBox.Authoring
{
    public static partial class PracticeLibrary
    {
        [Serializable] class Songs { public Phrase[] tracks;public int beatMs,degreeBase; }
        [Serializable] class Export {public MelodyMap[] maps;}
        const string Source="Assets/MusicBox/Content/Themes/CN/PracticeSongs.json";
        public const string Report="MusicBoxReports";
        public static Phrase[] Read()
        {
            var list=JsonUtility.FromJson<Songs>(File.ReadAllText(Source));
            if(list.degreeBase!=1 || list.beatMs!=410 || list.tracks.Length!=12 ||
                list.tracks.Select(t=>t.id).Distinct().Count()!=12)throw new Exception("曲库版本或数量错误");
            foreach(var r in list.tracks)
                if(r.id.Length!=5 || !r.id.StartsWith("CN-") || !"ABC".Contains(r.id[3].ToString()) ||
                   r.beats<4||r.beats>7||r.id[4]-'0'!=r.beats||
                   r.player.Length!=r.beats||r.cat.Length!=r.beats||
                   r.player.Concat(r.cat).Any(v=>v<1||v>5))throw new Exception("曲目校验失败 "+r.id);
            return list.tracks;
        }
        public static bool Verify(MelodyMap item)
        {
            if(item.slot>=15)return JourneySolver.Check(item)==""&&JourneyLibrary.Replay(item);
            if(item.slot>=7)return MechanismSolver.Validate(item)=="" && MechanismSolver.Replay(item);
            if(!BasicGenerator.Validate(item))return false;
            var score=new ScoreModel(new Vector2Int(6,6),MelodyMap.Cell(item.start),MelodyMap.Cell(item.goal));
            foreach(char c in item.path)score.Append(MelodyMap.Dir(c));
            if(!score.WouldWin)return false;
            for(int i=1;i<=score.Count;i++)
            {
                var a=score.PlayerAt(i);var b=score.EchoAt(i);
                if(item.notes[a.x-1+(a.y-1)*6]!=item.song.At(i-1) ||
                    item.notes[b.x-1+(b.y-1)*6]!=item.song.At(score.Count+i-1))return false;
            }
            return true;
        }
        public static int Save(IEnumerable<MelodyMap> source,bool replace=false)
        {
            var library=Read().Concat(Egypt()).Concat(Later()).ToDictionary(x=>x.id);
            var candidates=source.ToList();
            foreach(var m in candidates)
                if(!Verify(m)||!library.TryGetValue(m.song.id,out var current) ||
                    !current.player.SequenceEqual(m.song.player)||!current.cat.SequenceEqual(m.song.cat))
                    throw new Exception("地图或谱面已变更，请重新生成。");
            int total=0;
            foreach(var rows in candidates.GroupBy(x=>x.slot>=7?x.slot:x.song.beats-2))
            {
                int slot=rows.Key;
                var pool=ChinaScene.Pool(slot);
                if(!pool)
                {
                    pool=ScriptableObject.CreateInstance<MelodyPool>();
                    AssetDatabase.CreateAsset(pool,ChinaScene.PracticeRoot+"Pool"+slot.ToString("00")+".asset");
                }
                Undo.RecordObject(pool,"Save Melody Maps");
                var saved=replace?new List<MelodyMap>():pool.maps.ToList();
                var keys=new HashSet<string>(saved.Select(x=>x.Fingerprint));
                foreach(var m in rows)if(keys.Add(m.Fingerprint)){saved.Add(m);total++;}
                pool.slot=slot;pool.maps=saved.ToArray();
                EditorUtility.SetDirty(pool);
            }
            foreach(int slot in candidates.Select(x=>x.slot>=7?x.slot:x.song.beats-2).Distinct())
                AssetDatabase.SaveAssetIfDirty(ChinaScene.Pool(slot));
            return total;
        }
        public static string Benchmark(bool recreateScenes=true)
        {
            if(EditorApplication.isPlaying||UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("请在编辑模式下保存场景");
            if(recreateScenes)ChinaScene.Prepare();
            var text=new StringBuilder("曲目,名称,种子,几何与音符相容的路线总数,尝试铺图,未通过M0,完全重复,合格候选,旋律解总数,入选\n");
            var selected=new List<MelodyMap>();
            var songs=Read().OrderBy(x=>x.beats).ThenBy(x=>x.id).ToArray();
            foreach(var song in songs)
            {
                int seed=20261225+song.beats*10+song.id[3]-65;
                var b=BasicGenerator.Generate(song,seed,1000,1000);
                var group=new List<MelodyMap>();
                var paths=new HashSet<string>();
                var geometry=new HashSet<string>();
                foreach(var m in b.maps.OrderByDescending(x=>x.melodies))
                {
                    var pair=m.start+":"+m.goal;
                    if(paths.Contains(m.path)||geometry.Contains(pair) ||
                        selected.Any(x=>x.Fingerprint==m.Fingerprint))continue;
                    paths.Add(m.path);geometry.Add(pair);
                    group.Add(m);selected.Add(m);
                    if(group.Count==5)break;
                }
                text.AppendLine($"{song.id},{song.title},{seed},{b.routes},{b.attempted},{b.rejected},{b.duplicates},{b.maps.Count},{b.solved},{group.Count}");
            }
            if(selected.GroupBy(m=>m.song.beats).Count()!=4)throw new Exception("Incomplete pools");
            Directory.CreateDirectory(Report);
            File.WriteAllText(Report+"/CN.csv",text.ToString(),new UTF8Encoding(true));
            File.WriteAllText(Report+"/CN.json",JsonUtility.ToJson(new Export{maps=selected.ToArray()},true));
            int added=Save(selected);
            if(recreateScenes)
            {
                if(ChinaScene.Pool(13))ChinaScene.BuildChapters();
                else ChinaScene.CreatePractice();
            }
            return "Saved "+added+" new, "+Audit();
        }
        public static string Audit()
        {
            int total=0;
            foreach(int slot in Enumerable.Range(2,4))
            {
                var pool=ChinaScene.Pool(slot);
                if(!pool||pool.slot!=slot||pool.maps.Length<1||pool.maps.Any(m=>m.song.beats!=slot+2||!Verify(m))
                    || pool.maps.Select(m=>m.Fingerprint).Distinct().Count()!=pool.maps.Length)
                    throw new Exception("Invalid slot "+slot);
                total+=pool.maps.Length;
            }
            foreach(int slot in MechanismSolver.Slots.Concat(JourneySolver.Levels))
            {
                var pool=ChinaScene.Pool(slot);
                if(!pool)throw new Exception("缺少机关关卡库 "+slot);
                if(pool.slot!=slot||pool.maps.Length<1||pool.maps.Any(m=>m.slot!=slot||!Verify(m))
                   ||pool.maps.Select(x=>x.Fingerprint).Distinct().Count()!=pool.maps.Length)
                    throw new Exception("Invalid slot "+slot);
                total+=pool.maps.Length;
            }
            return total+" maps validated. "+ChinaScene.CheckManual()+" "+MusicBox.EditorTests.LogicChecks.Run();
        }
    }
}
