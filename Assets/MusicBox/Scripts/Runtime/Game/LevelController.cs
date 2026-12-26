using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace MusicBox
{
    public sealed class LevelController : MonoBehaviour
    {
        public LevelDefinition level;
        public MusicPlayer music;
        public PixelDisplay display;
        public ScoreHud hud;
        public CourtyardView board;
        public ScoreModel Score {get; private set;}
        public int First {get; private set;} = -1;
        public int Second {get; private set;} = -1;
        public int Linked {get; private set;} = -1;
        public int Page {get; private set;}
        public bool MenuOpen {get; private set;}
        public bool Muted {get; private set;}
        public bool IsPlaying {get; private set;}
        public bool IsPaused => MenuOpen || held;
        public bool Won {get; private set;}
        public bool ShowForecast => Editing && !missed;
        public bool Editing => !IsPlaying && !Won && !MenuOpen;
        public int PlayingIndex => IsPlaying && played>0 ? Score.Count-played : -1;
        bool inserting, held, missed;
        float untilBeat;
        int played;
        static bool mutedBetweenScenes;
        float exitDelay;
        Vector2Int exitCell;
        bool exitReplay;
        public void LoadChapter(string scene)
        {
            if(!MenuOpen && !Won)return;
            mutedBetweenScenes=Muted;
            music.StopAll();
            SceneManager.LoadScene(scene);
        }
        public void NextChapter() => LoadChapter(string.IsNullOrEmpty(level.nextScene) ? (level.pool && level.number==32?"CN_Practice_01":"CN_01") : level.nextScene);

        void Start()
        {
            if(level.pool)
            {
                level=Instantiate(level);
                board.level=level;
                GetComponent<MelodySession>().Select(level);
            }
            Score=new ScoreModel(level);
            music.bank=level.theme.music;
            Muted=mutedBetweenScenes;
            music.SetMuted(Muted);
            board.Initialize();
            hud.Bind(this);
            if(level.pool)GetComponent<MelodySession>().Bind(this);
            Redraw();
            hud.Introduce();
        }

        void OnDestroy()
        {
            if(level && level.pool && Application.isPlaying && level.map!=null)Destroy(level);
        }
        void Update()
        {
            InputKeys();
            if (!IsPaused)
            {
                float dt=Time.unscaledDeltaTime;
                board.Tick(dt); hud.Tick(dt);
                if(exitDelay>0 && (exitDelay-=dt)<=0) PortalExit();
                if (IsPlaying) Advance(dt);
            }
        }

        void InputKeys()
        {
#if UNITY_EDITOR
            // The CLI can keep the player ticking while another window has keyboard focus.
            if(!Application.isFocused)return;
#endif
            var k=Keyboard.current;
            if (k!=null)
            {
                if (k.escapeKey.wasPressedThisFrame)
                {
                    if (MenuOpen) Menu();
                    else if (IsPlaying||Won||missed||First>=0||Linked>=0) Edit();
                    else Menu();
                    return;
                }
                if (MenuOpen) return;
                if (Won && (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame))
                {NextChapter();return;}
                if (k.spaceKey.wasPressedThisFrame || k.pKey.wasPressedThisFrame && IsPlaying)
                {Transport();return;}
                if (k.pKey.wasPressedThisFrame) {Menu();return;}
                if (k.rKey.wasPressedThisFrame && !IsPlaying) {ClearSteps();return;}
                if (k.mKey.wasPressedThisFrame) ToggleMute();
                if (IsPlaying && (k.enterKey.wasPressedThisFrame||k.numpadEnterKey.wasPressedThisFrame)) {Finish();return;}
                if (!Editing) return;
                if (k.zKey.wasPressedThisFrame) History(k.shiftKey.isPressed);
                else if (k.yKey.wasPressedThisFrame) History(true);
                else if (k.pageUpKey.wasPressedThisFrame) Turn(-1);
                else if (k.pageDownKey.wasPressedThisFrame) Turn(1);
                else if (k.xKey.wasPressedThisFrame) ToggleCut();
                else if (k.iKey.wasPressedThisFrame) ToggleInsert();
                else if (k.enterKey.wasPressedThisFrame) Exchange();
                else if (k.backspaceKey.wasPressedThisFrame||k.deleteKey.wasPressedThisFrame) Remove();
                else if (k.upArrowKey.wasPressedThisFrame||k.wKey.wasPressedThisFrame) Move(Vector2Int.up);
                else if (k.downArrowKey.wasPressedThisFrame||k.sKey.wasPressedThisFrame) Move(Vector2Int.down);
                else if (k.leftArrowKey.wasPressedThisFrame||k.aKey.wasPressedThisFrame) Move(Vector2Int.left);
                else if (k.rightArrowKey.wasPressedThisFrame||k.dKey.wasPressedThisFrame) Move(Vector2Int.right);
            }
            if (!Editing)return;
            var mouse=Mouse.current;
            if (mouse!=null && mouse.scroll.ReadValue().y!=0) Turn(mouse.scroll.ReadValue().y>0?-1:1);
            var pointer=Pointer.current;
            if(pointer!=null && pointer.press.wasPressedThisFrame) BoardClick(display.ToGame(pointer.position.ReadValue()));
        }
        public void BoardClick(Vector2 p)
        {
            if(!Editing) return;
            var topLeft = PixelGrid.Center(new Vector2Int(1,level.size.y),level.size);
            var col = Mathf.FloorToInt((p.x-topLeft.x+PixelGrid.Cell/2)/PixelGrid.Cell);
            var row = Mathf.FloorToInt((p.y-topLeft.y+PixelGrid.Cell/2)/PixelGrid.Cell);
            if(col<0 || row<0 || col>=level.size.x || row>=level.size.y)return;
            var target = new Vector2Int(col+1,level.size.y-row);
            var d=target-Score.Position;
            if(d.sqrMagnitude==1) Move(d);
            else if (First>=0 || Linked>=0 || missed) Edit();
        }
        void Deselect()
        {
            First=Second=Linked=-1;
            inserting=false;
            hud.HideNotice();
        }
        void Redraw()
        {
            exitDelay=0;
            missed=false;
            Deselect();
            Page=Mathf.Clamp(Page,0,Mathf.Max(0,(Score.Count-1)/10));
            board.Jump(Score.Position);
            board.Refresh(Score,-1);
            hud.SetTone(level.Degree(Score.Position),false);
            hud.Sync(this);
        }
        public void Edit()
        {
            IsPlaying=held=Won=MenuOpen=false;
            music.SetPaused(false); music.StopAll();
            Redraw();
        }
        public void Move(Vector2Int d)
        {
            if(!Editing || d.sqrMagnitude!=1)return;
            if(Second>=0) {hud.Notify(Notice.Pair);return;}
            if(missed) Edit();
            if(First>=0)
            {
                int i=First;
                if(inserting) Score.Insert(i,d); else Score.Replace(i,d);
                Page=i/10;
                Redraw();
                Sound(Score.PlayerState(i),Score.PlayerState(i+1),false);
                return;
            }
            Deselect();
            var before=Score.PlayerState(Score.Count);
            bool hadCuts=Score.CutLimit>0;
            Score.Append(d);
            var after=Score.PlayerState(Score.Count);
            Page=(Score.Count-1)/10;
            board.Refresh(Score,0);
            board.Step(before.position,after,d,false);
            Sound(before,after,false);
            if(!hadCuts && Score.CutLimit>0)
            {
                music.Pickup();
                hud.Notify(Notice.Conductor,2.4f);
            }
            hud.Sync(this);
        }
        void PortalExit()
        {
            music.PlayPortal(level.Pitch(exitCell),exitReplay,false);
            hud.SetTone(level.Degree(exitCell));
            exitDelay=0;
        }
        void Sound(BoardState before,BoardState after,bool echo)
        {
            if(exitDelay>0)PortalExit();
            if(!before.hasKey && after.hasKey)music.Pickup();
            if(after.broken!=default){music.Fracture();return;}
            if(after.entry!=default)
            {
                music.PlayPortal(level.Pitch(after.entry),echo,true);
                hud.SetTone(level.Degree(after.entry));
                exitCell=after.position;exitReplay=echo;exitDelay=.10f;
                return;
            }
            music.PlayStep(level.Pitch(after.position),echo,before.position==after.position);
            if(before.position!=after.position) hud.SetTone(level.Degree(after.position));
        }
        public void ToggleCut()
        {
            if(!Editing||Linked<0||Score.CutLimit==0)return;
            if(!Score.IsCut(Linked) && Score.RemainingCuts==0){hud.Notify(Notice.Limit);return;}
            Score.ToggleCut(Linked);
            Redraw();
        }
        public void Pick(int slot)
        {
            if (!Editing)return;
            int begin=Page*10, len=Mathf.Min(10,Score.Count-begin);
            if (slot<0 || slot>=20 || slot%10>=len)return;
            if(missed) Edit();
            int i=begin+(slot<10?slot:len-1-slot%10);
            hud.HideNotice();
            inserting=false;
            if(slot>=10)
            {
                First=Second=-1; Linked=Linked==i?-1:i;
                if(Linked>=0 && level.conductor==default) hud.Notify(Notice.Linked);
                else if (Linked>=0 && Score.CutLimit==0) hud.Notify(Notice.FindCat);
            }
            else
            {
                Linked=-1;
                if(First==i){ First=Second;Second=-1; }
                else if(Second==i)Second=-1;
                else if(First<0) First=i;
                else Second=i;
                if(First>=0 && Second<0)hud.Notify(Notice.Replace,2);
            }
            hud.Sync(this);
        }
        public void Turn(int change)
        {
            if(!Editing)return;
            int target=Mathf.Clamp(Page+change,0,Mathf.Max(0,(Score.Count-1)/10));
            if(target==Page)return;
            Page=target;
            if(First>=0)hud.Notify(Notice.Hidden);
            hud.Sync(this);
        }
        public void History(bool redo)
        {
            if(!Editing || !(redo?Score.CanRedo:Score.CanUndo))return;
            if(redo)Score.Redo();else Score.Undo();
            Page=Mathf.Max(0,(Score.Count-1)/10);
            Redraw();
        }
        public void ToggleInsert()
        {
            if(!Editing || Second>=0 || Score.Count==0)return;
            if(missed)Edit();
            if(First<0)First=Page*10;
            Linked=-1;inserting=!inserting;
            hud.Notify(inserting?Notice.Insert:Notice.Replace,inserting?0:2);
            hud.Sync(this);
        }
        public void Exchange()
        {
            if(!Editing || Second<0)return;
            Score.Swap(First,Second);Page=Second/10;Redraw();
        }
        public void Remove()
        {
            if(!Editing || Second>=0 || Score.Count==0)return;
            Score.Delete(First>=0?First:Score.Count-1);
            Redraw();
        }
        public void ClearSteps()
        {
            Score.Clear();Page=0;Edit();
        }
        public void ToggleMute()
        {
            Muted=!Muted;music.SetMuted(Muted);hud.Sync(this);
        }
        public void Menu()
        {
            MenuOpen=!MenuOpen;
            music.SetPaused(IsPaused);
            hud.Sync(this);
        }
        public void Listen(int i)
        {
            if(!Editing)return;
            music.Audition(i);hud.SetTone(i);
        }
        public void Transport()
        {
            if(MenuOpen || Won)return;
            if(Score.Count==0){hud.Notify(Notice.Empty);return;}
            if(IsPlaying)
            {
                held=!held;
                music.SetPaused(held);
                if(held)hud.Notify(Notice.Paused,0);else hud.HideNotice();
            }
            else
            {
                if(missed)Edit();
                Deselect();
                played=0; Page=(Score.Count-1)/10; IsPlaying=true; untilBeat=.23f;
            }
            hud.Sync(this);
        }
        void Advance(float elapsed)
        {
            untilBeat-=elapsed;
            if(untilBeat>0)return;
            if(played==Score.Count){Finish();return;}
            var a=Score.EchoState(played++);
            var b=Score.EchoState(played);
            Page=PlayingIndex/10;
            board.Refresh(Score,played);
            if(Score.IsCut(PlayingIndex))
            {
                board.Rest(b.position);
                hud.SetTone(-1,false);
            }
            else
            {
                board.Step(a.position,b,Score.Direction(PlayingIndex),true);
                Sound(a,b,true);
            }
            hud.Sync(this);
            untilBeat=Mathf.Max(.1f,untilBeat+level.beatSeconds);
        }
        void Finish()
        {
            exitDelay=0;
            if(held)music.SetPaused(false);
            held=IsPlaying=false;Page=0;
            if(played!=Score.Count)
            {
                board.Jump(Score.EchoAt(Score.Count));
                board.Refresh(Score,Score.Count);
                hud.SetTone(level.Degree(Score.EchoAt(Score.Count)));
            }
            Won=Score.WouldWin;missed=!Won;
            board.Finish(Won);
            hud.HideNotice();
            if(Won)music.Win();
            else hud.Notify(level.key!=default && !Score.EchoState(Score.Count).hasKey ? Notice.Key : Notice.Miss,3);
            hud.Sync(this);
        }
    }
}
