using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MusicBox.Authoring
{
    public static partial class ChinaScene
    {
        public static string PracticeId(int slot)=>(slot<9?"CN":slot<14?"EG":slot<20?"CT":"JP")+"_Practice_"+slot.ToString("00");
        static bool InPractice(LevelDefinition l)=>l.pool || l.name.Contains("_Practice_");
        public static ChapterTheme EgyptTheme=>Manual(2).theme;
        public static ChapterTheme ThemeFor(int slot)=>Manual(slot<9?0:slot<14?2:slot<20?3:4).theme;
        static void PracticeNavigation(ScoreHud h,Transform parent,int current)
        {
            h.destinations=Enumerable.Range(1,32).Select(PracticeId).ToArray();
            h.chapters=new Button[32];
            Pic(parent,Shared("Practice/JumpFrame"),320,239.5f);
            for(int i=1;i<=32;i++)
            {
                int x=125+((i-1)%16)*26,y=i<=16?226:252;
                var icon=Pic(parent,Shared("Practice/Stage"+i),x,y+.5f);
                icon.rectTransform.sizeDelta=new Vector2(24,21);
                h.chapters[i-1]=Hit(parent,PracticeId(i),x,y,24,23,icon);
                if(current==i)icon.color=new Color32(146,202,186,255);
            }
        }
        public static string BuildChapters()
        {
            if(EditorApplication.isPlaying||SceneManager.sceneCount!=1||SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("请保存场景并退出运行后再创建主线。");
            Prepare();
            var paths=Enumerable.Range(1,32).Select(i=>Root+"Scenes/Practice/"+PracticeId(i)+".unity").ToArray();
            for(int slot=1;slot<=32;slot++)
            {
                string id=PracticeId(slot);
                var l=Asset<LevelDefinition>(PracticeRoot+id+".asset");
                if(Array.IndexOf(Slots,slot)>=0)
                {
                    EditorUtility.CopySerialized(Manual(Array.IndexOf(Slots,slot)),l);
                    l.name=id;l.pool=null;
                }
                else
                {
                    var pool=Pool(slot);
                    if(!pool||pool.maps.Length==0)throw new Exception("Empty pool "+slot);
                    l.name=id;l.number=slot;l.pool=pool;
                    l.theme=ThemeFor(slot);
                    pool.maps[0].Apply(l);
                    l.lesson=slot<6?"Melody":slot<9?"Boundary":slot<14?"Key":slot<20?"Portal":slot<26?"Conductor":"Stone";
                }
                l.campaignSlot=slot;l.nextScene=slot==32?"":PracticeId(slot+1);
                l.beatSeconds=.41f;
                EditorUtility.SetDirty(l);AssetDatabase.SaveAssetIfDirty(l);
                CreateLevelScene(l,Load<SharedArt>(Art+"SharedArt.asset"),paths[slot-1]);
            }
            EditorBuildSettings.scenes=EditorBuildSettings.scenes.Where(x=>!paths.Contains(x.path))
                .Concat(paths.Select(p=>new EditorBuildSettingsScene(p,true))).ToArray();
            EditorSceneManager.OpenScene(paths[13]);
            return PracticeLibrary.Audit();
        }
    }
}
