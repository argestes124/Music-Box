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
        static readonly string[] LevelIds={"CN_01","CN_02","EG_03","CT_04","JP_05_Cut","JP_06","JP_07"};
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
            bool dynamicProps=level.pool && level.number>=15;
            if(level.key!=default||dynamicProps)
            {
                board.key=Prop("Key",theme.key,level.key);
                var p=PixelGrid.Center(level.goal,level.size);
                board.padlock=World(group,"Locked",theme.padlock?theme.padlock:EgyptTheme.padlock,p.x-4.5f,p.y+5.5f,5);
                board.key.enabled=board.padlock.enabled=level.key!=default;
            }
            if(level.portalA!=default||dynamicProps)
            {
                board.portalA=Prop("Portal A",theme.portalA,level.portalA);
                board.portalB=Prop("Portal B",theme.portalB,level.portalB);
                var triangle=Shared("Manual/Accent");
                board.accentA=Prop("Entry note A",triangle,level.portalA);
                board.accentB=Prop("Entry note B",triangle,level.portalB);
                board.accentA.sortingOrder=board.accentB.sortingOrder=1;
                board.portalA.enabled=board.portalB.enabled=board.accentA.enabled=board.accentB.enabled=level.portalA!=default;
            }
            if(level.conductor!=default||dynamicProps)
            {
                board.baton=ArrayOf(4,i=>Shared("Mechanics/Conductor/"+i));
                board.conductor=Prop("Conductor",board.baton[0],level.conductor);board.conductor.enabled=level.conductor!=default;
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
        public static string AssembleCampaign()=>BuildManualStages();
    }
}
