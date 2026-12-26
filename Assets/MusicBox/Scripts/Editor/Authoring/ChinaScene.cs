using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

namespace MusicBox.Authoring
{
    // One-time constructor. The saved scene, music bank and artwork are editable independently.
    public static partial class ChinaScene
    {
        const string Root="Assets/MusicBox/";
        const string Art=Root+"Content/Shared/";
        const string Chapter=Root+"Content/Themes/CN/";
        const string ScenePath=Root+"Scenes/CN/CN_01.unity";
        static T Load<T>(string p) where T:Object =>
            AssetDatabase.LoadAssetAtPath<T>(p) ?? throw new Exception("Missing asset "+p);
        static Sprite SpriteAt(string p)=>Load<Sprite>(p+".png");
        static Sprite Shared(string p)=>SpriteAt(Art+p);
        static Sprite Theme(string p)=>SpriteAt(Chapter+p);
        static Sprite Skin(string p)=>Shared("UI/"+p);
        static Sprite[] ArrayOf(int count, Func<int,Sprite> get)=>Enumerable.Range(0,count).Select(get).ToArray();
        static Sprite[] Frames(string name,int n,bool outline=false)=>ArrayOf(n,i=>
            Shared((outline?"Effects/Outline/":"Cat/")+name+"_"+i+(outline?"_rim":"")));
        static void Folder(string p)
        {
            if(AssetDatabase.IsValidFolder(p))return;
            var parent=p.Substring(0,p.LastIndexOf('/'));
            Folder(parent); AssetDatabase.CreateFolder(parent,p.Substring(parent.Length+1));
        }
        static T Asset<T>(string path) where T:ScriptableObject
        {
            var asset=AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset){asset=ScriptableObject.CreateInstance<T>();AssetDatabase.CreateAsset(asset,path);}
            EditorUtility.SetDirty(asset);
            return asset;
        }
        static SharedArt SharedAssets()
        {
            var a=Asset<SharedArt>(Art+"SharedArt.asset");
            a.tiles=ArrayOf(3,i=>Shared("Board/stone_"+(i+1)));
            a.idle=Frames("idle",3);a.walk=Frames("walk",4);a.sit=Frames("sit",3);
            a.up=Frames("up",4);a.down=Frames("down",4);
            a.echoIdle=Frames("idle",3,true);a.echoWalk=Frames("walk",4,true);
            a.echoUp=Frames("up",4,true);a.echoDown=Frames("down",4,true);
            a.blink=Shared("Cat/black_cat_blink");a.bump=Shared("Cat/bump");
            a.shadow=Shared("Effects/Shadow");a.star=Shared("Effects/Star");
            a.directions=ArrayOf(4,i=>Shared("Icons/"+"ULRD"[i]));
            a.smallDigits=ArrayOf(10,i=>Skin("Digits/Small"+i));
            a.pageDigits=ArrayOf(11,i=>Skin("Digits/Page"+i));
            a.titleDigits=ArrayOf(10,i=>Skin("Digits/Title"+i));
            a.stepBackground=new[]{"step_empty","step_idle","step_paired","step_selected"}.Select(Skin).ToArray();
            a.menu=new[]{Skin("menu_single"),Skin("menu_select")};
            a.musicOn=Shared("Icons/note");a.musicOff=Skin("Mute");
            a.play=Skin("play");a.pause=Skin("pause");
            a.replayLabel=Skin("Replay");a.pauseLabel=Skin("PauseText");a.resumeLabel=Skin("Resume");
            a.notices=new[]{"InsertHint","ReplaceHint","Empty","Miss","Paused","Pair","Linked","SwapHint","Hidden","NeedKey","Collected","Limit","FindCat"}.Select(Skin).ToArray();
            return a;
        }
        static LevelDefinition Configure()
        {
            var bank=Asset<MusicBank>(Chapter+"Audio/Pentatonic.asset");
            AudioClip Sound(string p)=>Load<AudioClip>(Chapter+"Audio/"+p+".wav");
            bank.playerNotes=Enumerable.Range(0,16).Select(i=>Sound("Guzheng/"+i.ToString("00"))).ToArray();
            bank.replayNotes=Enumerable.Range(0,16).Select(i=>Sound("Dizi/"+i.ToString("00"))).ToArray();
            bank.knock=Sound("Knock");bank.ending=Sound("Ending");
            var theme=Asset<ChapterTheme>(Chapter+"China.asset");
            theme.country="中国";theme.title=Theme("Labels/Country");
            theme.palette=Load<TextAsset>(Chapter+"Palette.json");
            theme.music=bank;
            theme.landscape=new[]{"sky","wall","garden","eaves"}.Select(n=>Theme("Courtyard/"+n)).ToArray();
            theme.gate=Theme("Goal/moon_gate");theme.bell=Theme("Goal/wind_bell");
            theme.frame=Theme("Board/frame");theme.leaf=Theme("Courtyard/Leaf");
            theme.idleNotes=ArrayOf(5,i=>Theme("Tones/"+(i+1)+"_idle"));
            theme.litNotes=ArrayOf(5,i=>Theme("Tones/"+(i+1)+"_lit"));
            var level=Asset<LevelDefinition>(Root+"Levels/CN/CN_01.asset");
            level.theme=theme;
            return level;
        }
        static Transform Group(string name,Transform parent=null)
        {
            var obj=new GameObject(name);
            obj.transform.SetParent(parent,false);
            return obj.transform;
        }
        static Material unlit;
        static SpriteRenderer World(Transform parent,string name,Sprite s,float x,float y,int order)
        {
            var r=Group(name,parent).gameObject.AddComponent<SpriteRenderer>();
            r.sprite=s; r.sortingOrder=order; r.sharedMaterial=unlit;
            if (s) PixelGrid.Snap(r,new Vector2(x,y));
            else PixelGrid.Place(r.transform,new Vector2(x,y));
            return r;
        }
        static CourtyardView DrawBoard(LevelDefinition def,SharedArt art)
        {
            var theme=def.theme;
            var env=Group("02 · Courtyard");
            for(int i=0;i<theme.landscape.Length;i++) World(env,theme.landscape[i].name,theme.landscape[i],320,180,-20+i);
            if(theme.beam)World(env,"Music rail",theme.beam,320,35.5f,-8);
            var root=Group("03 · Board");
            var v=root.gameObject.AddComponent<CourtyardView>();
            v.level=def;v.art=art;
            v.leaves=new SpriteRenderer[theme.leaf?4:0];
            var wind=Group("Wind",env);
            for(int i=0;i<v.leaves.Length;i++)v.leaves[i]=World(wind,"Leaf "+i,theme.leaf,i%2==0?130:520,70+i*49,-5);
            var floor=Group("Stones",root);
            v.stones=new SpriteRenderer[def.size.x*def.size.y];
            for(int j=0;j<def.size.y;j++)for(int i=0;i<def.size.x;i++)
            {
                var cell=new Vector2Int(i+1,def.size.y-j);
                var pos=PixelGrid.Center(cell,def.size);
                v.stones[j*def.size.x+i]=World(floor,$"Cell {cell.x},{cell.y}",art.tiles[(i*7+j*5+i*j)%3],pos.x,pos.y,0);
            }
            var frame=def.size==new Vector2Int(6,6)?theme.frame:Shared("Manual/Frame"+def.number);
            World(root,"Frame",frame,320,168,1);
            v.trail=World(root,"Paths",null,320,168,2);
            var target=Group("Goal",root);
            var center=PixelGrid.Center(def.goal,def.size);
            v.gate=World(target,"Landmark",theme.gate,center.x,center.y,3);
            if(theme.bell)v.bell=World(target,"Wind bell",theme.bell,center.x+.5f,center.y-3.5f,4);
            v.glints=new SpriteRenderer[7];
            for(int i=0;i<v.glints.Length;i++)
            {
                var g=World(target,"Spark "+(i+1),art.star,center.x+(i==0?-16:15),center.y+(i==0?-14:7),5);
                g.color=new Color32(13,13,13,255);
                g.enabled=i<2; v.glints[i]=g;
            }
            PlaceMechanics(root,v,def);
            v.TintBoard();
            var actor=Group("04 · Cat");
            var start=PixelGrid.Center(def.start,def.size);
            v.wave=World(actor,"Footfall",null,start.x,start.y,6);
            v.shadow=World(actor,"Shadow",art.shadow,start.x,start.y+10,7);
            v.ghost=World(actor,"Echo trail",art.idle[0],start.x,start.y,8);
            v.outline=World(actor,"Echo outline",art.echoIdle[0],start.x,start.y,9);
            v.ghost.enabled=v.outline.enabled=false;
            v.cat=World(actor,"Black cat",art.idle[0],start.x,start.y,10);
            return v;
        }

        static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h)
        {
            var r=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            r.SetParent(parent,false);
            r.anchorMin=r.anchorMax=new Vector2(0,1);
            r.sizeDelta=new Vector2(w,h);
            r.anchoredPosition=new Vector2(x,-y);
            return r;
        }
        static Image Pic(Transform parent,Sprite s,float x,float y,string name=null)
        {
            var r=Rect(parent,name??s.name,x,y,s.rect.width,s.rect.height);
            var p=r.gameObject.AddComponent<Image>();
            p.sprite=s;p.raycastTarget=false;
            return p;
        }
        static Button Hit(Transform parent,string name,float x,float y,float w,float h,Image graphic=null)
        {
            var r=Rect(parent,name,x,y,w,h);
            var surface=r.gameObject.AddComponent<Image>();
            surface.color=Color.clear;
            var b=r.gameObject.AddComponent<Button>();
            b.navigation=new Navigation{mode=Navigation.Mode.None};
            b.targetGraphic=graphic?graphic:surface;
            var colors=b.colors;
            colors.highlightedColor=new Color(.86f,.86f,.86f);
            colors.pressedColor=new Color(.64f,.64f,.64f);
            colors.disabledColor=Color.white;
            colors.fadeDuration=.05f;
            b.colors=colors;
            return b;
        }
        static RectTransform UIGroup(Transform parent,string name)=>Rect(parent,name,320,180,640,360);
        static GameObject Overlay(Transform parent,string name)
        {
            var rect=UIGroup(parent,name);
            var dim=rect.gameObject.AddComponent<Image>();
            dim.color=new Color(0,0,0,.22f);
            return rect.gameObject;
        }
        static Button Tool(Transform t,string skin,int x,int y)
        {
            var a=Pic(t,Skin(skin),x,y);
            return Hit(t,skin+" button",x,y,72,23,a);
        }
        static ScoreHud DrawHud(Camera camera,PixelDisplay display,LevelDefinition level,SharedArt art)
        {
            var canvas=new GameObject("05 · Interface",typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;
            canvas.planeDistance=1;canvas.sortingOrder=100;canvas.pixelPerfect=true;
            canvas.gameObject.AddComponent<ViewRaycaster>().display=display;
            var hud=canvas.gameObject.AddComponent<ScoreHud>();hud.art=art;
            var t=canvas.transform;
            var head=UIGroup(t,"Chapter and notes");
            hud.heading=InPractice(level)?Shared("Practice/Title"+level.campaignSlot):Shared("Manual/Title"+level.number);
            hud.title=Pic(head,hud.heading,320,12);
            hud.levelDigits=new Image[4];
            for (int i=0;i<4;i++)
            {
                var digit=Pic(head,art.titleDigits[i==1?1:0],343+12*i,11);
                digit.color=new Color32(13,13,13,255);digit.enabled=false;hud.levelDigits[i]=digit;
            }
            hud.sound=Pic(head,art.musicOn,596,15);
            hud.mute=Hit(head,"Sound",596,15,26,28,hud.sound);
            var pause=Pic(head,Shared("Icons/pause"),623,15);
            hud.menu=Hit(head,"Menu",623,15,26,28,pause);
            int total=level.theme.idleNotes.Length;
            hud.notes=new Image[total];hud.noteButtons=new Button[total];
            for(int i=0;i<total;i++)
            {
                int x=320+Mathf.RoundToInt((i-(total-1)*.5f)*Mathf.Min(40,208f/Mathf.Max(1,total-1)));
                hud.notes[i]=Pic(head,i==level.theme.music.DegreeAt(level.start)?level.theme.litNotes[i]:level.theme.idleNotes[i],x+.5f,43,"Tone "+(i+1));
                hud.notes[i].color=level.theme.degreeColors[i];
                hud.noteButtons[i]=Hit(head,"Audition "+(i+1),x,43,32,26,hud.notes[i]);
            }
            var bar=UIGroup(t,"Transport");
            Pic(bar,Skin("Toolbar"),320,326.5f);
            hud.toolbarIcons=new[]{Pic(bar,Skin("Undo"),34,329.5f),Pic(bar,Skin("QuickReset"),80,329.5f)};
            hud.undo=Hit(bar,"Undo",34,327,44,54,hud.toolbarIcons[0]);
            hud.quickReset=Hit(bar,"QuickReset button",80,327,44,54,hud.toolbarIcons[1]);
            hud.prevIcon=Pic(bar,Skin("Previous"),497,307.5f);
            hud.nextIcon=Pic(bar,Skin("Next"),497,347.5f);
            hud.previous=Hit(bar,"Previous page",497,306,34,22,hud.prevIcon);
            hud.next=Hit(bar,"Next page",497,348,34,22,hud.nextIcon);
            hud.pageDigits=new Image[15];
            for(int i=0;i<hud.pageDigits.Length;i++)
            {
                var p=Pic(bar,art.pageDigits[i==1?10:1],491+i*6,327);
                p.color=new Color32(50,50,50,255);p.enabled=i<3;hud.pageDigits[i]=p;
            }
            hud.transport=Pic(bar,art.play,554.5f,327.5f);
            hud.transportLabel=Pic(bar,art.replayLabel,599,328);
            hud.play=Hit(bar,"Transport button",578,327,111,53,hud.transport);
            hud.slots=new Button[20];hud.backgrounds=new Image[20];
            hud.arrows=new Image[20];hud.identifiers=new Image[60];
            for(int row=0;row<2;row++)
            {
                var strip=UIGroup(t,row==0?"Player steps":"Echo steps");
                int y=316+row*27;
                Pic(strip,Skin(row==0?"PlayerRow":"EchoRow"),153,y);
                for(int j=0;j<10;j++)
                {
                    int i=j+row*10;
                    int x=201+j*28;
                    var bg=Pic(strip,art.stepBackground[0],x+.5f,y,"Step "+(j+1));
                    hud.backgrounds[i]=bg;
                    hud.arrows[i]=Pic(bg.transform,art.directions[0],14,11,"Direction");
                    hud.arrows[i].enabled=false;
                    for(int z=0;z<3;z++)
                    {
                        var id=Pic(bg.transform,art.smallDigits[0],3+z*4,5,"Number "+z);
                        id.enabled=false;hud.identifiers[3*i+z]=id;
                    }
                    hud.slots[i]=Hit(bg.transform,"Select",12.5f,11,27,24,bg);
                }
            }
            hud.actionMenu=Pic(t,art.menu[0],201,292,"Step actions");
            hud.actions=new Button[3];
            for(int i=0;i<3;i++)
                hud.actions[i]=Hit(hud.actionMenu.transform,new[]{"Swap","Insert","Delete"}[i],30+i*58,10,58,19);
            hud.actionMenu.gameObject.SetActive(false);
            hud.notice=Pic(t,art.notices[0],320,88,"Hint");
            hud.notice.gameObject.SetActive(false);
            AddPanels(hud,level);
            return hud;
        }

        static void AddPanels(ScoreHud hud, LevelDefinition level)
        {
            var t=hud.transform;
            if(level.conductor!=default||level.pool&&level.number>=30)
            {
                hud.cut=Hit(hud.actionMenu.transform,"Cut or restore",154,10,44,21);
                hud.cutMenu=Skin("CutMenu");hud.restoreMenu=Skin("RestoreMenu");
                hud.quotas=ArrayOf(3,i=>Skin("Cuts"+i));
                hud.meter=Pic(t,hud.quotas[2],514.5f,228);
                hud.meter.enabled=false;hud.rest=Skin("Rest");hud.restSlot=Skin("RestSlot");
                hud.tip=level.pool?null:Skin("CatTip");
            }
            else if(level.pool)hud.tip=null;
            else if(level.number==2)hud.tip=Shared("Manual/BumpTip");
            else if(level.number>2)hud.tip=Label(level,"Tip");
            hud.winPanel=Overlay(t,"Complete");
            var win=hud.winPanel.transform;
            Pic(win,Skin("ClearPanel"),320,93);
            hud.again=Tool(win,"Again",239,105);hud.review=Tool(win,"Back",320,105);
            hud.advance=Tool(win,string.IsNullOrEmpty(level.nextScene)?"FromStart":"NextLevel",401,105);
            hud.winPanel.SetActive(false);
            hud.pausePanel=Overlay(t,"Pause");
            var modal=hud.pausePanel.transform;
            Pic(modal,level.pool?Label(level,"Pause"):level.number==2?Shared("Manual/BumpPause"):level.conductor==default?Label(level,"Pause"):Skin("PauseCut"),320,171.5f);
            hud.resume=Tool(modal,"Continue",240,191);
            hud.cancel=Tool(modal,"Back",320,191);
            hud.reset=Tool(modal,"Reset",400,191);
            if(InPractice(level))
            {
                PracticeNavigation(hud,modal,level.campaignSlot);
                hud.pausePanel.SetActive(false);
                return;
            }
            hud.destinations=LevelIds;
            hud.chapters=new Button[LevelIds.Length];
            for(int i=0;i<LevelIds.Length;i++)
            {
                var icon=Pic(modal,Shared("Manual/Jump"+(i+1)),320+(i-3)*46+.5f,236.5f);
                hud.chapters[i]=Hit(modal,"Visit "+LevelIds[i],320+(i-3)*46,236,45,25,icon);
                if(i+1==level.number)icon.color=new Color(.76f,.76f,.76f);
            }
            hud.pausePanel.SetActive(false);
        }

        static PixelDisplay Display(Camera camera,RenderTexture rt)
        {
            var canvas=new GameObject("06 · Pixel output",typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=200;
            var backdrop=UIGroup(canvas.transform,"Letterbox");
            backdrop.anchorMin=Vector2.zero;backdrop.anchorMax=Vector2.one;
            backdrop.offsetMin=backdrop.offsetMax=Vector2.zero;
            var fill=backdrop.gameObject.AddComponent<Image>();
            fill.color=new Color32(13,13,13,255);fill.raycastTarget=false;
            var output=Rect(canvas.transform,"640x360",0,0,640,360);
            output.anchorMin=output.anchorMax=output.pivot=Vector2.zero;
            var raw=output.gameObject.AddComponent<RawImage>();
            raw.texture=rt;raw.raycastTarget=false;
            var display=canvas.gameObject.AddComponent<PixelDisplay>();
            display.sceneCamera=camera;display.output=output;
            return display;
        }
        public static string Build()
        {
            if(EditorApplication.isPlaying || SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Exit play mode and save the current scene before creating CN_01.");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)!=null)
                throw new InvalidOperationException("CN_01 already exists. Existing scene left untouched.");
            Folder(Root+"Scenes/CN");Folder(Root+"Levels/CN");Folder(Root+"Rendering");
            return CreateLevelScene(Configure(),SharedAssets(),ScenePath);
        }
        static string CreateLevelScene(LevelDefinition level,SharedArt art,string scenePath)
        {
            string matPath=Root+"Rendering/PixelUnlit.mat";
            unlit=AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if(!unlit)
            {
                var shader=Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if(!shader)throw new Exception("Missing 2D URP unlit shader.");
                unlit=new Material(shader);
                AssetDatabase.CreateAsset(unlit,matPath);
            }
            string rtPath=Root+"Rendering/PixelCanvas.renderTexture";
            var rt=AssetDatabase.LoadAssetAtPath<RenderTexture>(rtPath);
            if(!rt)
            {
                rt=new RenderTexture(640,360,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
                rt.filterMode=FilterMode.Point;rt.useMipMap=false;rt.antiAliasing=1;
                rt.wrapMode=TextureWrapMode.Clamp;AssetDatabase.CreateAsset(rt,rtPath);
            }
            AssetDatabase.SaveAssets();
            var levelPath=AssetDatabase.GetAssetPath(level);
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            // Single mode unloads all assets that were referenced only by the previous scene.
            level=Load<LevelDefinition>(levelPath);
            art=Load<SharedArt>(Art+"SharedArt.asset");
            unlit=Load<Material>(matPath);
            rt=Load<RenderTexture>(rtPath);
            var main=Group("00 · Game");
            var c=main.gameObject.AddComponent<LevelController>();
            c.level=level;
            c.music=Group("Music",main).gameObject.AddComponent<MusicPlayer>();
            c.music.bank=level.theme.music;
            var camera=Group("01 · Pixel camera").gameObject.AddComponent<Camera>();
            camera.tag="MainCamera";camera.orthographic=true;
            camera.orthographicSize=180f/PixelGrid.Ppu;
            camera.transform.position=new Vector3(0,0,-10);
            camera.nearClipPlane=.1f;camera.farClipPlane=30f;
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;
            camera.allowHDR=false;camera.allowMSAA=false;camera.targetTexture=rt;
            camera.gameObject.AddComponent<AudioListener>();
            camera.GetUniversalAdditionalCameraData().renderPostProcessing=false;
            var display=Display(camera,rt);
            c.display=display;
            c.board=DrawBoard(level,art);
            c.hud=DrawHud(camera,display,level,art);
            if(level.pool)PracticeHud(c);
            new GameObject("07 · Input",typeof(EventSystem),typeof(InputSystemUIInputModule));
            var screen=Group("08 · Screen clear").gameObject.AddComponent<Camera>();
            screen.orthographic=true;screen.cullingMask=0;screen.depth=-10;
            screen.clearFlags=CameraClearFlags.SolidColor;screen.backgroundColor=Color.black;
            screen.allowHDR=false;screen.allowMSAA=false;
            screen.GetUniversalAdditionalCameraData().renderPostProcessing=false;
            if(!EditorSceneManager.SaveScene(scene,scenePath))throw new Exception("Could not save "+scenePath);
            Selection.activeObject=c.gameObject;
            return scene.path+" | "+scene.rootCount+" root objects";
        }
    }
}
