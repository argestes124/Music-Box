using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace MusicBox.Authoring
{
    public static partial class ChinaScene
    {
        static readonly string[] LevelIds={"CN_01","EG_02","CT_03","JP_04","JP_05"};
        static string PathFor(string id)=>Root+"Scenes/"+id.Substring(0,2)+"/"+id+".unity";
        static string ThemeRoot(string code)=>Root+"Content/Themes/"+code+"/";
        static Sprite Label(LevelDefinition level,string name)=>
            SpriteAt(ThemeRoot(level.name.Substring(0,2))+"Labels/"+name);
        static ChapterTheme ChapterAssets(string code,string title,int count)
        {
            bool china=code=="CN";
            var dir=ThemeRoot(code);
            Sprite Image(string file)=>SpriteAt(dir+file);
            var bank=Asset<MusicBank>(dir+"Audio/"+(china?"Pentatonic":"Scale")+".asset");
            AudioClip[] Bank(string name)=>Enumerable.Range(0,16)
                .Select(i=>Load<AudioClip>(dir+"Audio/"+name+"/"+i.ToString("00")+".wav")).ToArray();
            bank.degreesPerOctave=count;bank.rowStride=2;
            bank.playerNotes=Bank(china?"Guzheng":"Player");
            bank.replayNotes=Bank("Replay");
            bank.knock=Load<AudioClip>(Chapter+"Audio/Knock.wav");
            bank.ending=Load<AudioClip>(dir+"Audio/Ending.wav");
            bank.pickup=Load<AudioClip>(Art+"Audio/Key.wav");
            bank.fracture=Load<AudioClip>(Art+"Audio/Fracture.wav");
            var theme=Asset<ChapterTheme>(dir+(china?"China":code)+".asset");
            theme.country=title;theme.music=bank;
            theme.palette=Load<TextAsset>(dir+"Palette.json");
            theme.idleNotes=ArrayOf(count,i=>Image("Tones/"+(i+1)+"_idle"));
            theme.litNotes=ArrayOf(count,i=>Image("Tones/"+(i+1)+"_lit"));
            theme.key=Image("Mechanics/Key");theme.portalA=Image("Mechanics/PortalA");
            theme.portalB=Image("Mechanics/PortalB");theme.stone=Image("Mechanics/Stone");
            theme.stoneAlt=Image("Mechanics/StoneAlt");
            if(code=="EG")theme.padlock=Image("Goal/Lock");
            if(!china)
            {
                theme.gate=Image("Goal/Destination");theme.frame=Image("Board/Frame");
                theme.title=Image("Labels/Heading");theme.beam=Image("Tones/Beam");
                theme.landscape=new[]{"Horizon","Landscape","Foreground"}.Select(n=>Image("Backdrop/"+n)).ToArray();
            }
            EditorUtility.SetDirty(theme);EditorUtility.SetDirty(bank);return theme;
        }
        static LevelDefinition Make(int i,ChapterTheme theme,Vector2Int start,Vector2Int goal)
        {
            string id=LevelIds[i];
            string code=id.Substring(0,2);
            Folder(Root+"Scenes/"+code);Folder(Root+"Levels/"+code);
            var l=Asset<LevelDefinition>(Root+"Levels/"+code+"/"+id+".asset");
            l.theme=theme;l.number=i+1;l.start=start;l.goal=goal;
            l.nextScene=i+1<LevelIds.Length?LevelIds[i+1]:"";
            l.key=l.portalA=l.portalB=l.conductor=default;
            l.stones=Array.Empty<Vector2Int>();
            return l;
        }
        static void PlaceMechanics(Transform parent,CourtyardView board,LevelDefinition level)
        {
            var group=Group("Mechanics",parent);
            var theme=level.theme;
            SpriteRenderer Prop(string name,Sprite s,Vector2Int cell)
            {
                var p=PixelGrid.Center(cell,level.size);
                return World(group,name,s,p.x,p.y,4);
            }
            if(level.key!=default)
            {
                board.key=Prop("Key",theme.key,level.key);
                var p=PixelGrid.Center(level.goal,level.size);
                board.padlock=World(group,"Locked",theme.padlock,p.x-4.5f,p.y+5.5f,5);
            }
            if(level.portalA!=default)
            {
                board.portalA=Prop("Portal A",theme.portalA,level.portalA);
                board.portalB=Prop("Portal B",theme.portalB,level.portalB);
            }
            if(level.conductor!=default)
            {
                board.baton=ArrayOf(4,i=>Shared("Mechanics/Conductor/"+i));
                board.conductor=Prop("Conductor",board.baton[0],level.conductor);
            }
            board.obstacles=level.stones.Select((p,i)=>Prop("Stone "+(i+1),i%2==0?theme.stone:theme.stoneAlt,p)).ToArray();
            if(board.obstacles.Length>0)
            {
                board.fragments=new SpriteRenderer[8];
                for(int j=0;j<8;j++){
                    var shard=World(group,"Shard "+j,Shared("Effects/Shard"),320,180,6);
                    shard.enabled=false;board.fragments[j]=shard;
                }
            }
        }
        public static string AssembleCampaign()
        {
            var active=SceneManager.GetActiveScene();
            if(active.isDirty || EditorApplication.isPlaying || SceneManager.sceneCount!=1)
                throw new InvalidOperationException("Save changes and exit Play mode before assembly.");
            if(LevelIds.Skip(1).Any(id=>AssetDatabase.LoadAssetAtPath<SceneAsset>(PathFor(id))))
                throw new InvalidOperationException("Campaign scenes already exist. Preserving authored scenes.");
            var cn=ChapterAssets("CN","中国",5);
            var eg=ChapterAssets("EG","埃及",7);
            var ct=ChapterAssets("CT","凯尔特",7);
            var jp=ChapterAssets("JP","日本",5);
            Vector2Int P(int x,int y)=>new Vector2Int(x,y);
            var one=Make(0,cn,P(1,1),P(3,3));
            var two=Make(1,eg,P(4,2),P(2,4));two.key=P(1,4);
            var three=Make(2,ct,P(1,1),P(5,4));three.portalA=P(2,4);three.portalB=P(4,1);
            var four=Make(3,jp,P(1,1),P(4,4));four.conductor=P(2,2);four.cutLimit=2;
            var five=Make(4,jp,P(2,1),P(3,4));
            five.stones=new[]{P(1,1),P(1,2),P(1,3),P(2,3),P(3,1),P(4,2),P(4,3)};
            var shared=Load<SharedArt>(Art+"SharedArt.asset");
            shared.notices=shared.notices.Take(9).Concat(new[]{"NeedKey","Collected","Limit","FindCat"}.Select(Skin)).ToArray();
            EditorUtility.SetDirty(shared);
            AssetDatabase.SaveAssets();
            string checks=MusicBox.FourChecks.Run();
            // Keep the existing first scene, including its hand-positioned camera and sprites.
            var first=active.path==ScenePath?active:EditorSceneManager.OpenScene(ScenePath);
            var hud=Object.FindAnyObjectByType<ScoreHud>();
            if(!hud.advance)
            {
                Object.DestroyImmediate(hud.winPanel);Object.DestroyImmediate(hud.pausePanel);
                AddPanels(hud,one);
                EditorSceneManager.MarkSceneDirty(first);
                if(!EditorSceneManager.SaveScene(first))throw new Exception("Cannot save campaign controls");
            }
            foreach(var id in LevelIds.Skip(1))
            {
                var path=Root+"Levels/"+id.Substring(0,2)+"/"+id+".asset";
                CreateLevelScene(Load<LevelDefinition>(path),Load<SharedArt>(Art+"SharedArt.asset"),PathFor(id));
            }
            var paths=LevelIds.Select(PathFor).ToArray();
            EditorBuildSettings.scenes=paths.Select(p=>new EditorBuildSettingsScene(p,true))
                .Concat(EditorBuildSettings.scenes.Where(s=>!paths.Contains(s.path))).ToArray();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(ScenePath);
            return checks;
        }
    }
}
