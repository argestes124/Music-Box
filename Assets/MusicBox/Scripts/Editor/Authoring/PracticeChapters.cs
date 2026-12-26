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
        public static string PracticeId(int slot)=>(slot<9?"CN":"EG")+"_Practice_"+slot.ToString("00");
        static bool InPractice(LevelDefinition l)=>l.pool || l.name.Contains("_Practice_");
        public static ChapterTheme EgyptTheme=>Manual(2).theme;
        static void PracticeNavigation(ScoreHud h,Transform parent,int current)
        {
            h.destinations=Enumerable.Range(1,13).Select(PracticeId).ToArray();
            h.chapters=new Button[13];
            for(int i=1;i<=13;i++)
            {
                int x=320+(i-7)*25;
                var icon=Pic(parent,Shared("Practice/Stage"+i),x,235.5f);
                icon.rectTransform.sizeDelta=new Vector2(24,21);
                h.chapters[i-1]=Hit(parent,PracticeId(i),x,235,24,23,icon);
                if(current==i)icon.color=new Color32(146,202,186,255);
            }
        }
        public static string BuildChapters()
        {
            if(EditorApplication.isPlaying||SceneManager.sceneCount!=1||SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("请保存场景并退出运行后再创建主线。");
            Prepare();
            var paths=Enumerable.Range(1,13).Select(i=>Root+"Scenes/Practice/"+PracticeId(i)+".unity").ToArray();
            for(int slot=1;slot<=13;slot++)
            {
                string id=PracticeId(slot);
                var l=Asset<LevelDefinition>(PracticeRoot+id+".asset");
                if(slot==1||slot==6||slot==9)
                {
                    EditorUtility.CopySerialized(Manual(slot==1?0:slot==6?1:2),l);
                    l.name=id;l.pool=null;
                }
                else
                {
                    var pool=Pool(slot);
                    if(!pool||pool.maps.Length==0)throw new Exception("Empty pool "+slot);
                    l.name=id;l.number=slot;l.pool=pool;
                    l.theme=slot<9?ChinaTheme:EgyptTheme;
                    pool.maps[0].Apply(l);
                    l.lesson=slot<6?"Melody":slot<9?"Boundary":"Key";
                }
                l.campaignSlot=slot;l.nextScene=slot==13?"":PracticeId(slot+1);
                l.beatSeconds=.41f;
                EditorUtility.SetDirty(l);AssetDatabase.SaveAssetIfDirty(l);
                CreateLevelScene(l,Load<SharedArt>(Art+"SharedArt.asset"),paths[slot-1]);
            }
            EditorBuildSettings.scenes=EditorBuildSettings.scenes.Where(x=>!paths.Contains(x.path))
                .Concat(paths.Select(p=>new EditorBuildSettingsScene(p,true))).ToArray();
            EditorSceneManager.OpenScene(paths[5]);
            return PracticeLibrary.Audit();
        }
    }
}
