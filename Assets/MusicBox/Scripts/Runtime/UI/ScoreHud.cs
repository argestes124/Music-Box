using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using System;

namespace MusicBox
{
    public enum Notice { Insert, Replace, Empty, Miss, Paused, Pair, Linked, Swap, Hidden, Key, Conductor, Limit, FindCat }
    public sealed class ScoreHud : MonoBehaviour
    {
        public SharedArt art;
        public Image[] notes, backgrounds, arrows, identifiers, pageDigits, levelDigits;
        public Image title, sound, transport, transportLabel, actionMenu, notice;
        public Button[] noteButtons, slots, actions;
        public Button undo, previous, next, mute, menu, play, resume, reset, cancel, again, review;
        [FormerlySerializedAs("redo")] public Button quickReset;
        public GameObject pausePanel, winPanel;
        public Button advance,cut;
        public Button[] chapters;
        public string[] destinations;
        public Image meter;
        public Sprite[] quotas;
        public Sprite rest,restSlot,cutMenu,restoreMenu,tip;
        public Sprite heading;
        [FormerlySerializedAs("undoRedo")] public Image[] toolbarIcons;
        public Image prevIcon, nextIcon;
        static readonly Color32 Ink = new Color32(13,13,13,255);
        static readonly Color32 Dim = new Color32(50,50,50,255);
        ChapterTheme theme;
        int lit = -1;
        float shake, remaining;
        static void Click(Button target, Action action) => target.onClick.AddListener(() => action());

        public void Bind(LevelController game)
        {
            theme=game.level.theme;
            foreach(Transform child in notes[0].transform.parent)
                if(child.name.StartsWith("Degree "))child.gameObject.SetActive(false);
            title.sprite=heading?heading:theme.title;
            Number(levelDigits,art.titleDigits,game.level.number.ToString("00"),349,11,12,Ink);
            if(heading)foreach(var digit in levelDigits)digit.enabled=false;
            if(advance)Click(advance,game.NextChapter);
            if(cut)Click(cut,game.ToggleCut);
            for(int i=0;i<chapters.Length;i++)
            {
                int index=i;
                Click(chapters[i],()=>game.LoadChapter(destinations[index]));
            }
            for(int i=0;i<slots.Length;i++)
            {
                int j=i;
                Click(slots[i],()=>game.Pick(j));
            }
            for(int i=0;i<notes.Length;i++)
            {
                int j=i;
                Click(noteButtons[i],()=>game.Listen(j));
            }
            Click(undo,()=>game.History(false)); Click(quickReset,game.ClearSteps);
            Click(previous,()=>game.Turn(-1)); Click(next,()=>game.Turn(1));
            Click(mute,game.ToggleMute); Click(menu,game.Menu);
            Click(play,game.Transport); Click(resume,game.Menu);
            Click(reset,game.ClearSteps); Click(cancel,game.Edit);
            Click(again,game.ClearSteps); Click(review,game.Edit);
            Click(actions[0],game.Exchange); Click(actions[1],game.ToggleInsert); Click(actions[2],game.Remove);
            SetTone(game.level.Degree(game.level.start), false);
        }

        public void SetTone(int index, bool animate = true)
        {
            lit=index;
            shake=animate ? .32f : 0;
            for (int i=0;i<notes.Length;i++)
            {
                notes[i].color=theme.degreeColors[i];
                notes[i].sprite=i==lit ? theme.litNotes[i] : theme.idleNotes[i];
                notes[i].rectTransform.localRotation=Quaternion.identity;
            }
        }
        public void Tick(float delta)
        {
            if(remaining>0 && (remaining-=delta)<=0) HideNotice();
            if(shake<=0 || lit<0)return;
            shake=Mathf.Max(0,shake-delta);
            notes[lit].rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Sin(shake*29)*shake*19);
        }
        public void Notify(Notice what, float seconds = 1.8f)
        {
            notice.sprite=art.notices[(int)what]; notice.rectTransform.sizeDelta=notice.sprite.rect.size;
            notice.gameObject.SetActive(true); remaining=seconds;
        }
        public void Introduce()
        {
            if(!tip)return;
            notice.sprite=tip;notice.rectTransform.sizeDelta=notice.sprite.rect.size;
            notice.gameObject.SetActive(true);remaining=3.8f;
        }
        public void HideNotice() { notice.gameObject.SetActive(false); remaining=0; }
        static void At(Image image, float x,float y)
        {
            image.rectTransform.anchoredPosition=new Vector2(x,-y);
        }
        static void Number(Image[] group,Sprite[] digits,string value,int xc,int yc,int spacing,Color c)
        {
            int step=spacing;
            if (spacing==6 && value.Length>6) step=4;
            for(int i=0;i<group.Length;i++)
            {
                var image=group[i];
                image.enabled=i<value.Length;
                if (!image.enabled)continue;
                char ch=value[i];
                image.sprite=digits[ch=='/' ? 10 : ch-'0']; image.color=c;
                At(image,xc+Mathf.Round((i-(value.Length-1)*.5f)*step),yc);
            }
        }
        static int Arrow(Vector2Int d) => d.x<0?1:d.x>0?2:d.y>0?0:3;
        public void Sync(LevelController game)
        {
            game.board.ShowForecast(game.Score,game.ShowForecast,game.Linked);
            if(game.level.pool)game.GetComponent<MelodySession>().Refresh();
            var score=game.Score;
            bool editing=game.Editing;
            bool paused=game.IsPaused;
            bool playing=game.IsPlaying;
            bool won=game.Won;
            int first=game.First, second=game.Second;
            int start=game.Page*10, length=Mathf.Clamp(score.Count-start,0,10);
            int pages=Mathf.Max(1,(score.Count+9)/10);
            for(int i=0;i<20;i++)
            {
                bool echo=i>=10;
                int j=i%10;
                bool filled=j<length;
                int idx=start+(echo?length-1-j:j);
                bool pair=filled&&(idx==first||idx==second);
                bool active=filled&&idx==game.PlayingIndex;
                bool linked=filled&&idx==game.Linked;
                bool dark=echo ? (active||linked) : pair;
                bool shade=echo ? pair : (active||linked);
                slots[i].interactable=editing&&filled;
                backgrounds[i].sprite=art.stepBackground[!filled?0:dark?3:shade?2:1];
                bool silence=echo&&filled&&score.IsCut(idx);
                if(silence && !dark)backgrounds[i].sprite=restSlot;
                arrows[i].enabled=filled;
                if(filled)
                {
                    arrows[i].sprite=silence ? rest : art.directions[Arrow(score.Direction(idx))];
                    arrows[i].rectTransform.sizeDelta=arrows[i].sprite.rect.size;
                    arrows[i].color=dark?Color.white:Ink;
                }
                string id=filled ? (idx+1).ToString() : "";
                for(int k=0;k<3;k++)
                {
                    var digit=identifiers[3*i+k];
                    digit.enabled=k<id.Length && id.Length<=3;
                    if(!digit.enabled)continue;
                    digit.sprite=art.smallDigits[id[k]-'0']; digit.color=dark?Color.white:Dim;
                    At(digit,3+k*4,5);
                }
            }
            if(meter)
            {
                meter.enabled=score.CutLimit>0;
                if(meter.enabled)meter.sprite=quotas[Mathf.Clamp(score.RemainingCuts,0,quotas.Length-1)];
            }
            bool echoCut=cut && game.Linked>=start && game.Linked<start+length && score.CutLimit>0;
            int anchor = echoCut ? start+length-1-(game.Linked-start) : second>=0 ? second : first;
            bool hasMenu=editing && anchor>=start && anchor<start+length;
            if(cut)cut.gameObject.SetActive(echoCut);
            actionMenu.gameObject.SetActive(hasMenu);
            if (hasMenu)
            {
                actionMenu.sprite=echoCut ? (score.IsCut(game.Linked)?restoreMenu:cutMenu) : art.menu[second<0?0:1];
                actionMenu.rectTransform.sizeDelta=actionMenu.sprite.rect.size;
                for(int i=0;i<actions.Length;i++)actions[i].gameObject.SetActive(!echoCut);
                At(actionMenu,201+(anchor-start)*28,292);
                actions[0].interactable=second>=0;
                actions[1].interactable=actions[2].interactable=second<0;
            }
            undo.interactable=editing&&score.CanUndo;
            quickReset.interactable=score.Count>0 && !game.MenuOpen && !won;
            toolbarIcons[0].color=undo.interactable?Color.white:DisabledTint();
            toolbarIcons[1].color=quickReset.interactable?Color.white:DisabledTint();
            previous.interactable=editing&&game.Page>0;
            next.interactable=editing&&game.Page+1<pages;
            prevIcon.color=previous.interactable?Color.white:DisabledTint();
            nextIcon.color=next.interactable?Color.white:DisabledTint();
            string label=(game.Page+1)+"/"+pages;
            Number(pageDigits,art.pageDigits,label,497,327,6,Dim);
            sound.sprite=game.Muted?art.musicOff:art.musicOn;
            transport.sprite=playing&&!paused?art.pause:art.play;
            transportLabel.sprite=playing ? (paused?art.resumeLabel:art.pauseLabel) : art.replayLabel;
            pausePanel.SetActive(game.MenuOpen);
            winPanel.SetActive(won&&!game.MenuOpen);
            play.interactable=!won;
            for (int i=0;i<noteButtons.Length;i++) noteButtons[i].interactable=editing;
        }
        Color DisabledTint() => new Color(1,1,1,.6f);
    }
}
