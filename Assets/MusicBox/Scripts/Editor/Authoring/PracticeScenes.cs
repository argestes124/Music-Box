using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace MusicBox.Authoring
{
    public static partial class ChinaScene
    {
        public static readonly string[] PracticeScenes={"CN_Practice_02","CN_Practice_03","CN_Practice_04","CN_Practice_05"};
        public const string PracticeRoot="Assets/MusicBox/Levels/Practice/";
        public static string PracticePath(int slot)=>Root+"Scenes/Practice/"+(slot<6?PracticeScenes[slot-2]:PracticeId(slot))+".unity";
        public static MelodyPool Pool(int slot)=>AssetDatabase.LoadAssetAtPath<MelodyPool>(PracticeRoot+"Pool"+slot.ToString("00")+".asset");
        public static ChapterTheme ChinaTheme=>Load<LevelDefinition>(LevelPath("CN_01")).theme;
        static void PracticeHud(LevelController c)
        {
            var ui=c.gameObject.AddComponent<MelodySession>();
            int slot=c.level.number,end=slot<=5?5:slot<=8?8:slot<=13?13:slot<=19?19:slot<=25?25:32;
            ui.upcoming=Enumerable.Range(slot,end-slot+1).Select(Pool).ToArray();
            var hud=c.hud;
            var t=UIGroup(hud.transform,"Melody");
            t.SetAsFirstSibling();
            Sprite S(string name)=>Shared("Practice/"+name);
            Pic(t,S("Card"),106,167);
            bool egypt=slot>=10&&slot<14;
            string code=slot<14?"":slot<20?"CT":"JP";
            int tones=c.level.theme.music.degreesPerOctave;
            ui.names=ArrayOf(3,i=>S((egypt?"Egypt":code+"Name")+i));
            ui.family=Pic(t,ui.names[0],106,108);
            ui.symbols=ArrayOf(tones+2,i=>i==tones?S("Knock"):i==tones+1?S("Break"):S((egypt?"EGTone":code+"Tone")+i));
            int n=c.level.number>=7?7:c.level.number+2;
            ui.cells=new Image[n*2];ui.glyphs=new Image[n*2];
            for(int i=0;i<n*2;i++)
            {
                int x=106+(i%n)*22-(n-1)*11, y=i<n?147:197;
                ui.cells[i]=Pic(t,S("Tile"),x,y);
                ui.glyphs[i]=Pic(t,ui.symbols[0],x,y);
            }
            ui.matched=Pic(t,S("Match"),106,222);ui.matched.enabled=false;
            ui.listen=Hit(t,"Listen",65,252,76,26,Pic(t,S("Listen"),65,252));
            ui.change=Hit(t,"Change map",147,252,76,26,Pic(t,S("Change"),147,252));
            hud.notice.rectTransform.anchoredPosition=new Vector2(531,-91);
        }
        public static void Prepare()
        {
            Folder(Root+"Scenes/Practice"); Folder(Root+"Levels/Practice");
            foreach(string png in System.IO.Directory.GetFiles(Art+"Practice","*.png"))
            {
                var t=(TextureImporter)AssetImporter.GetAtPath(png.Replace('\\','/'));
                t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;
                t.textureCompression=TextureImporterCompression.Uncompressed;
                t.filterMode=FilterMode.Point;t.mipmapEnabled=false;t.spritePixelsPerUnit=32;
                t.alphaIsTransparency=true;t.SaveAndReimport();
            }
        }
        public static void CreatePractice()
        {
            if(EditorApplication.isPlaying||SceneManager.sceneCount!=1||SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("请先保存当前场景并退出运行。");
            for(int i=0;i<4;i++)
            {
                int slot=i+2;
                var pool=Pool(slot);
                if(!pool || pool.maps.Length==0)throw new Exception("Empty slot "+slot);
                var def=Asset<LevelDefinition>(PracticeRoot+PracticeScenes[i]+".asset");
                def.pool=pool;def.number=def.campaignSlot=slot;def.theme=ChinaTheme;
                def.nextScene=i<3?PracticeScenes[i+1]:"";
                def.start=MelodyMap.Cell(pool.maps[0].start);def.goal=MelodyMap.Cell(pool.maps[0].goal);
                def.lesson="Melody";def.beatSeconds=.41f;
                EditorUtility.SetDirty(def);AssetDatabase.SaveAssets();
                CreateLevelScene(def,Load<SharedArt>(Art+"SharedArt.asset"),PracticePath(slot));
            }
            var paths=Enumerable.Range(2,4).Select(PracticePath).ToArray();
            EditorBuildSettings.scenes=EditorBuildSettings.scenes.Where(x=>!paths.Contains(x.path))
                .Concat(paths.Select(x=>new EditorBuildSettingsScene(x,true))).ToArray();
            EditorSceneManager.OpenScene(paths[0]);
        }
    }
}
