using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace MusicBox.Authoring
{
    public static partial class ChinaScene
    {
        static readonly int[] Slots={1,6,9,14,20,26,27};
        static readonly string[] Lessons={"Reverse","Boundary","K1","T1","Conductor","S3","S2"};
        static string LevelPath(string id)=>Root+"Levels/"+id.Substring(0,2)+"/"+id+".asset";
        static LevelDefinition Manual(int i)=>Load<LevelDefinition>(LevelPath(LevelIds[i]));
        static void Keep(string original,string tag)
        {
            var path=Root+"Levels/Archive/"+tag+".asset";
            if(AssetDatabase.LoadAssetAtPath<LevelDefinition>(path))return;
            if(!AssetDatabase.CopyAsset(LevelPath(original),path))throw new Exception("Cannot preserve "+original);
            var level=Load<LevelDefinition>(path);
            level.lesson=tag;level.nextScene="";EditorUtility.SetDirty(level);
        }
        static void Colors(ChapterTheme theme,string hex)
        {
            theme.degreeColors=hex.Split(' ').Select(s=>{
                if(!ColorUtility.TryParseHtmlString("#"+s,out var c)) throw new Exception(s);
                return (Color32)c;
            }).ToArray();
            if(theme.degreeColors.Length!=theme.music.degreesPerOctave)throw new Exception(theme.name);
            EditorUtility.SetDirty(theme);
        }
        public static string BuildManualStages()
        {
            if(EditorApplication.isPlaying || SceneManager.sceneCount!=1 || SceneManager.GetActiveScene().isDirty)
                throw new Exception("Save scene and exit Play mode first");
            foreach(string png in System.IO.Directory.GetFiles(Art+"Manual","*.png"))
            {
                var path=png.Replace('\\','/');
                var t=(TextureImporter)AssetImporter.GetAtPath(path);
                t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;
                t.textureCompression=TextureImporterCompression.Uncompressed;
                t.filterMode=FilterMode.Point;t.mipmapEnabled=false;t.spritePixelsPerUnit=32;
                t.alphaIsTransparency=true;t.SaveAndReimport();
            }
            Folder(Root+"Levels/Archive");
            Keep("EG_02","K4");Keep("CT_03","T2");
            var cn=Load<LevelDefinition>(LevelPath("CN_01")).theme;
            var eg=Load<LevelDefinition>(LevelPath("EG_02")).theme;
            var ct=Load<LevelDefinition>(LevelPath("CT_03")).theme;
            var jp=Load<LevelDefinition>(LevelPath("JP_04")).theme;
            Colors(cn,"DEF6EF AEE7D7 79D0BB 50B69F 309780");
            Colors(eg,"FFF5D8 FFE6AB FFDA80 F8C35F EBA44D DB8540 C56538");
            Colors(ct,"DBF7E4 B1EACF 82DAB9 5CC5A7 45ABA5 478FA2 5877A0");
            Colors(jp,"FFF1E5 FFDFDE FFC4D4 F3A6C4 D885B0");
            var origin=Vector2Int.one;
            Vector2Int P(int x,int y)=>new Vector2Int(x,y);
            LevelDefinition Stage(int i,ChapterTheme theme,int w,int h)
            {
                var l=Make(i,theme,origin,P(w,h));l.size=P(w,h);
                l.lesson=Lessons[i];l.campaignSlot=Slots[i];return l;
            }
            Stage(0,cn,3,3);
            Stage(1,cn,1,4);
            Stage(2,eg,3,3).key=P(1,2);
            var portal=Stage(3,ct,3,3);portal.portalA=P(2,1);portal.portalB=P(2,3);
            var cut=Stage(4,jp,6,6);
            var oldCut=Load<LevelDefinition>(LevelPath("JP_04"));
            cut.start=oldCut.start;cut.goal=oldCut.goal;cut.conductor=oldCut.conductor;cut.cutLimit=oldCut.cutLimit;
            Stage(5,jp,1,3).stones=new[]{P(1,2)};
            var last=Stage(6,jp,6,6);
            var oldRock=Load<LevelDefinition>(LevelPath("JP_05"));
            last.start=oldRock.start;last.goal=oldRock.goal;last.stones=oldRock.stones.ToArray();
            AssetDatabase.SaveAssets();
            var paths=LevelIds.Select(PathFor).ToArray();
            for(int i=0;i<paths.Length;i++)
            {
                Folder(Root+"Scenes/"+LevelIds[i].Substring(0,2));
                CreateLevelScene(Manual(i),Load<SharedArt>(Art+"SharedArt.asset"),paths[i]);
            }
            var old=new[]{"EG_02","CT_03","JP_04","JP_05"}.Select(PathFor);
            EditorBuildSettings.scenes=paths.Select(p=>new EditorBuildSettingsScene(p,true))
                .Concat(EditorBuildSettings.scenes.Where(s=>!paths.Contains(s.path)&&!old.Contains(s.path))).ToArray();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(paths[0]);
            return CheckManual();
        }
        [MenuItem("Tools/Music Box/Verify seven lessons")]
        static void CheckMenu()=>Debug.Log(CheckManual());
        public static string CheckManual()
        {
            string[] solutions={"RU","UU","UR","R","URRU","UU","UUR"};
            for(int i=0;i<7;i++)
            {
                var level=Manual(i);
                var m=new ScoreModel(level);
                foreach(char c in solutions[i])m.Append(c=='U'?Vector2Int.up:Vector2Int.right);
                if(i==4){m.ToggleCut(2);m.ToggleCut(0);}
                if(!m.WouldWin || level.number!=i+1 || level.campaignSlot!=Slots[i] ||
                    level.nextScene!=(i<6?LevelIds[i+1]:""))throw new Exception("Lesson "+(i+1));
                if(i==1 && m.EchoAt(1)!=m.EchoAt(2))throw new Exception("Missing collision");
                if(i==2 && !m.PlayerState(1).hasKey)throw new Exception("Missing key");
                if(i==3 && m.PlayerState(1).position!=level.portalB)throw new Exception("Missing portal");
                if(i==5 && (m.PlayerState(1).broken==default || m.PlayerAt(2)!=level.stones[0]))throw new Exception("S3");
                if(i==6){
                    var a=m.PlayerState(2).broken;var b=m.EchoState(1).broken;
                    if(a==default || b==default || a==b)throw new Exception("S2 breaks");
                    for(int j=1;j<=3;j++)if(m.PlayerAt(j)==a || m.PlayerAt(j)==b || m.EchoAt(j)==a || m.EchoAt(j)==b)
                        throw new Exception("S2 crossing");
                }
            }
            return "PASS 7 manual levels | "+FourChecks.Run();
        }
    }
}