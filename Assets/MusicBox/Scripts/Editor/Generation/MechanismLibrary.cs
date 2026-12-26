using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEditor;
using static MusicBox.Authoring.MechanismSolver;

namespace MusicBox.Authoring
{
    public static partial class PracticeLibrary
    {
        public static Phrase[] Egypt()
        {
            var data=JsonUtility.FromJson<Songs>(File.ReadAllText("Assets/MusicBox/Content/Themes/EG/PracticeSongs.json"));
            if(data.beatMs!=410||data.degreeBase!=1||data.tracks.Length!=12||data.tracks.Select(x=>x.id).Distinct().Count()!=12||
                data.tracks.Any(t=>!t.id.StartsWith("EG-")||t.beats<4||t.beats>7||t.id[4]-48!=t.beats||
                    t.player.Length!=t.beats||t.cat.Length!=t.beats||t.player.Concat(t.cat).Any(x=>x<1||x>7)))
                throw new Exception("埃及旋律库格式错误");
            return data.tracks;
        }
        public static string[] Choices(int slot)=>Targets.Where(t=>Allows(slot,t)).ToArray();
        public static string GenerateChapters()
        {
            if(EditorApplication.isPlaying)throw new Exception("请退出运行。");
            var result=new List<MelodyMap>();var report=new StringBuilder();
            foreach(int slot in Slots)
            {
                var songs=slot<9?Read():Egypt();
                var batch=MechanismGenerator.Generate(slot,songs,Choices(slot),20261226+slot,52,out var status);
                var pairs=new HashSet<string>();var paths=new HashSet<string>();
                int count=0;
                foreach(var m in batch)
                {
                    var pair=m.start+"/"+m.goal;
                    if(paths.Contains(m.path)||pairs.Contains(pair)||result.Any(v=>v.Fingerprint==m.Fingerprint))continue;
                    if(!Verify(m))throw new Exception("Replay mismatch "+slot);
                    pairs.Add(pair);paths.Add(m.path);result.Add(m);
                    if(++count==15)break;
                }
                report.AppendLine(slot+" "+status+" / 入选 "+count);
            }
            if(result.Count!=90)return report+"库存不足，未保存。";
            int added=Save(result);
            ExportMechanisms();
            return report+"新增 "+added+" 张。"+Audit();
        }
        public static void ExportMechanisms()
        {
            var maps=Slots.SelectMany(slot=>ChinaScene.Pool(slot).maps).ToArray();
            Directory.CreateDirectory(Report);
            File.WriteAllText(Report+"/Mechanisms.json",JsonUtility.ToJson(new Export{maps=maps},true));
        }
    }
}
