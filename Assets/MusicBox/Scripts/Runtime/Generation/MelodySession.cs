using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace MusicBox
{
    public sealed class MelodySession : MonoBehaviour
    {
        public Image[] cells, glyphs;
        public Sprite[] symbols;
        public Image matched;
        public Button change;
        public Button listen;
        public Image family;
        public Sprite[] names;
        public static int forced=-1;
        public MelodyPool[] upcoming;
        static readonly int[] recent={-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1};
        static readonly System.Collections.Generic.List<MelodyMap> chapter=new System.Collections.Generic.List<MelodyMap>();
        static int previous=-1;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession(){chapter.Clear();previous=-1;forced=-1;System.Array.Fill(recent,-1);}
        LevelController game;
        MelodyMap map;
        int index;
        float beat;
        int audition=-1;
        public void Select(LevelDefinition level)
        {
            bool previewing=false;
            #if UNITY_EDITOR
            int preview=UnityEditor.SessionState.GetInt("MusicBox.PracticePreview",-1);
            UnityEditor.SessionState.EraseInt("MusicBox.PracticePreview");
            if(preview>=0){forced=preview;previewing=true;}
            #endif
            var maps=level.pool.maps;
            int slot=level.number-2;
            int number=level.number;
            if(number==previous && chapter.Count>0)chapter.RemoveAt(chapter.Count-1);
            else if(number!=previous+1 || number==2 || number==7 || number==10)chapter.Clear();
            previous=number;
            if(forced>=0 && forced<maps.Length)
            {
                index=forced;
                if(previewing)chapter.Clear();
            }
            else index=ChapterDraw.Choose(upcoming,number,chapter,recent[slot],-1,UnityEngine.Random.Range(0,int.MaxValue));
            forced=-1;
            recent[slot]=index;
            map=maps[index];
            chapter.Add(map);
            map.Apply(level);
        }
        public void Bind(LevelController owner)
        {
            game=owner;
            int n=map.song.beats;
            for(int i=0;i<cells.Length;i++)
            {
                bool active=i<2*n;
                cells[i].enabled=glyphs[i].enabled=active;
                if(active)cells[i].rectTransform.anchoredPosition=glyphs[i].rectTransform.anchoredPosition=
                    new Vector2(106+(i%n)*22-(n-1)*11,i<n?-147:-197);
            }
            family.sprite=names[map.song.id[3]-'A'];
            change.onClick.AddListener(()=>{
                if(!game.Editing)return;
                var pool=game.level.pool.maps;
                var past=new System.Collections.Generic.List<MelodyMap>(chapter);
                past.RemoveAt(past.Count-1);
                forced=ChapterDraw.Choose(upcoming,game.level.number,past,index,(index+1)%pool.Length,0);
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            });
            listen.onClick.AddListener(()=>{
                if(!game.Editing)return;
                game.music.StopAll();
                if(audition>=0){audition=-1;Refresh();return;}
                audition=0;beat=0;
            });
        }
        void Update()
        {
            if(audition<0 || !game)return;
            if(game.MenuOpen)return;
            if(!game.Editing){audition=-1;Refresh();return;}
            beat-=Time.unscaledDeltaTime;
            if(beat>0)return;
            if(audition==map.song.beats*2){audition=-1;Refresh();return;}
            int tone=map.Sound(audition);
            game.music.PlayStep(tone,audition>=map.song.beats,tone<0);
            if(map.pickBeat==audition+1)game.music.Pickup();
            game.hud.SetTone(tone);
            audition++;
            beat+=game.level.beatSeconds;
            Refresh();
        }
        public void Refresh()
        {
            var score=game.Score;
            int n=map.song.beats;
            bool exact=score.Count==n;
            int current=audition>=0 ? audition-1 : game.IsPlaying ?
                (game.PlayingIndex<0?n:2*n-1-game.PlayingIndex) : score.Count<n?score.Count:-1;
            for(int i=0;i<cells.Length;i++)
            {
                if(i>=n*2)break;
                int k=i%n+1;bool echo=i>=n;
                int value=map.Sound(i);
                bool entered=k<=score.Count && (!echo || score.Count==n);
                bool correct=false;
                if(entered)
                {
                    var pos=echo?score.EchoAt(k):score.PlayerAt(k);
                    var prev=echo?score.EchoAt(k-1):score.PlayerAt(k-1);
                    correct=(pos==prev?-1:game.level.Degree(pos))==value;
                }
                exact&=correct;
                cells[i].color=i==current?new Color32(24,55,51,255):
                    value<0?new Color32(221,209,189,255):game.level.theme.degreeColors[value];
                glyphs[i].sprite=symbols[value<0?symbols.Length-1:value];
                glyphs[i].color=i==current?Color.white:entered&&!correct?new Color32(139,34,25,255):new Color32(12,29,27,255);
            }
            matched.enabled=exact && score.WouldWin;
            listen.interactable=change.interactable=game.Editing;
        }
    }
}
