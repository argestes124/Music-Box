using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.Collections.Generic;
using System.Linq;
using static MusicBox.Authoring.MechanismSolver;

namespace MusicBox.Authoring
{
    public class PracticeWindow:EditorWindow
    {
        [MenuItem("Tools/Music Box/旋律关卡生成器")]
        public static void Open()
        {
            var win=GetWindow<PracticeWindow>("旋律关卡");
            win.minSize=new Vector2(420,560);
        }
        static readonly int[] numbers={2,3,4,5,7,8,10,11,12,13,15,16,17,18,19,21,22,23,24,25,28,29,30,31,32};
        static readonly string[] names={"02　中国 · 逆序 4 拍","03　中国 · 逆序 5 拍","04　中国 · 逆序 6 拍","05　中国 · 逆序 7 拍",
            "07　中国 · 玩家碰撞","08　中国 · 猫咪碰撞","10　埃及 · 钥匙","11　埃及 · 钥匙","12　埃及 · 碰撞与钥匙","13　埃及 · 碰撞与钥匙",
            "15　凯尔特 · 传送转向","16　凯尔特 · 回放传送","17　凯尔特 · 双机制","18　凯尔特 · 双机制","19　凯尔特 · 双机制",
            "21　日本 · 一次剪切","22　日本 · 剪切组合","23　日本 · 剪切组合","24　日本 · 剪切组合","25　日本 · 剪切组合",
            "28　日本 · 玩家破石","29　日本 · 回放破石","30　日本 · 碎石组合","31　日本 · 碎石组合","32　日本 · 碎石组合"};
        static readonly string[] cn={"宫","商","角","徵","羽"},eg={"C","Db","E","F","G","Ab","Bb"};
        int slotIndex=10,seed=20261226,count=15,choice,index,tagIndex,length,kind,tool,paint;
        int Slot=>numbers[slotIndex];
        bool Basic=>Slot<=5;
        static readonly string[] ct={"C","D","Eb","F","G","A","Bb"},jp={"C","Db","F","G","Ab"};
        string[] Notes=>Slot<10?cn:Slot<14?eg:Slot<20?ct:jp;
        string Code=>Slot<10?"CN-":Slot<14?"EG-":Slot<20?"CT-":"JP-";
        ChapterTheme Theme=>ChinaScene.ThemeFor(Slot);
        Vector2 scroll;
        bool reveal;
        string result="选择关位，读取关卡库或生成候选。";
        List<MelodyMap> maps=new List<MelodyMap>();
        readonly Dictionary<MelodyMap,string> original=new Dictionary<MelodyMap,string>();
        readonly Dictionary<MelodyMap,string> issues=new Dictionary<MelodyMap,string>();
        Phrase[] songs;
        int beat;
        double next,exitTime;
        AudioClip delayed;
        MelodyMap listening;
        void OnEnable()
        {
            songs=PracticeLibrary.Read().Concat(PracticeLibrary.Egypt()).Concat(PracticeLibrary.Later()).ToArray();
            EditorApplication.playModeStateChanged+=State;
        }
        void State(PlayModeStateChange s){Stop();Repaint();}
        void OnDisable(){EditorApplication.playModeStateChanged-=State;Stop();}
        static readonly Type preview=typeof(AudioImporter).Assembly.GetType("UnityEditor.AudioUtil");
        static readonly System.Reflection.MethodInfo play=preview?.GetMethod("PlayPreviewClip",new[]{typeof(AudioClip),typeof(int),typeof(bool)});
        void Stop()
        {
            EditorApplication.update-=Tick;
            delayed=null;
            if(listening!=null)preview?.GetMethod("StopAllPreviewClips",Type.EmptyTypes)?.Invoke(null,null);
            listening=null;
        }
        void Tick()
        {
            if(listening==null||EditorApplication.isPlayingOrWillChangePlaymode){Stop();return;}
            if(delayed && EditorApplication.timeSinceStartup>=exitTime)
            {
                play.Invoke(null,new object[]{delayed,0,false});delayed=null;
            }
            if(EditorApplication.timeSinceStartup<next)return;
            if(beat>=listening.song.beats*2){listening=null;Stop();Repaint();return;}
            int degree=listening.Sound(beat);
            var bank=Theme.music;
            var clip=degree==-3?null:degree==-2?bank.fracture:degree<0?bank.knock:bank.Note(degree,beat>=listening.song.beats);
            if(listening.portalBeat==beat+1)
            {
                delayed=clip;exitTime=EditorApplication.timeSinceStartup+.1;
                clip=bank.Note(listening.notes[listening.entryCell-1],beat>=listening.song.beats);
            }
            if(clip)play.Invoke(null,new object[]{clip,0,false});
            beat++;next=EditorApplication.timeSinceStartup+.41;Repaint();
        }
        void Listen(MelodyMap m)
        {
            Stop();
            if(play==null){result="此版本不支持编辑器预听，请在试玩中点击听一遍。";return;}
            listening=m;beat=0;next=0;EditorApplication.update+=Tick;
        }
        string[] Tags=>Basic?new[]{"基础逆序"}:Slot>=15?JourneySolver.Options(Slot):PracticeLibrary.Choices(Slot);
        bool Filter(MelodyMap m)=> (choice==0||m.song.id[3]=='A'+choice-1)
            &&(length==0||m.song.beats==length+3)&&(tagIndex==0||m.tag==Tags[tagIndex-1])
            &&(kind==0||m.Category==(kind==1?"常规学习":"核心巩固"));
        void Display(IEnumerable<MelodyMap> batch,string info)
        {
            Stop();index=0;original.Clear();issues.Clear();
            maps=batch.Where(Filter).Select(m=>JsonUtility.FromJson<MelodyMap>(JsonUtility.ToJson(m))).ToList();
            foreach(var m in maps)original[m]=JsonUtility.ToJson(m);
            result=info+"　显示 "+maps.Count+" 张";
        }
        void Generate()
        {
            var list=songs.Where(t=>t.id.StartsWith(Code)&&(choice==0||t.id[3]=='A'+choice-1)
                &&(Basic?t.beats==Slot+2:length==0||t.beats==length+3)).ToArray();
            if(!Basic)
            {
                var tags=tagIndex==0?Tags:new[]{Tags[tagIndex-1]};
                string status;
                var batch=Slot>=15?JourneyGenerator.Generate(Slot,list,tags,seed,count,out status,kind):
                    MechanismGenerator.Generate(Slot,list,tags,seed,count,out status,kind);
                Display(batch.Where(Filter).Take(count),status);return;
            }
            var batches=list.Select(song=>BasicGenerator.Generate(song,unchecked(seed+song.id[3]),Math.Max(200,count*10),count)).ToList();
            var picks=new List<MelodyMap>();
            for(int i=0;i<count;i++)foreach(var b in batches)
                if(picks.Count<count&&b.maps.Count>i&&!picks.Any(m=>m.Fingerprint==b.maps[i].Fingerprint))picks.Add(b.maps[i]);
            Display(picks,"铺图 "+batches.Sum(b=>b.attempted)+" 张，M0 退回 "+batches.Sum(b=>b.rejected)+" 张。");
        }
        public static string Recheck(MelodyMap m)
        {
            if(m.slot>=15)return JourneySolver.Check(m,true);
            if(m.slot>=7)return Validate(m,true);
            if(m.start==m.goal)return "起点与终点重叠";
            if(!OnScore(m,m.path))
            {
                var hit=Paths(m.start,m.song.beats,m.goal).FirstOrDefault(w=>OnScore(m,w.path));
                if(hit==null)return "未找到符合乐谱的通关路线";
                m.path=hit.path;
            }
            return BasicGenerator.Validate(m)?"":"请检查同音分支及回放，B="+m.misleading+" Z="+m.hidden;
        }
        void Check(MelodyMap m)
        {
            Stop();
            var reason=Recheck(m);
            if(reason.Length==0){issues.Remove(m);result="逐步求解通过。原库保留，保存时按新图追加。";}
            else issues[m]=reason;
        }
        static string Arrow(string path)=>string.IsNullOrEmpty(path)?"—":path.Replace('U','↑').Replace('D','↓').Replace('L','←').Replace('R','→');
        static string EventAt(int beat,int n)=>beat==0?"无":(beat<=n?"玩家":"猫咪")+"第 "+((beat-1)%n+1)+" 拍";
        void Board(MelodyMap m)
        {
            int n=m.song.beats;
            string Line(int start)=>string.Join("  ",Enumerable.Range(start,n).Select(i=>m.Sound(i)==-3?"休":m.Sound(i)==-2?"碎":m.Sound(i)==-1?"撞":Notes[m.Sound(i)]));
            EditorGUILayout.LabelField("规划  "+Line(0)+"      回放  "+Line(n));
            var tools=new List<string>{"查看","配音","起点","终点"};
            if(m.keyCell>0)tools.Add("钥匙");
            if(m.doorA>0){tools.Add("门A");tools.Add("门B");}
            if(m.rock>0)tools.Add("碎石");
            if(m.baton>0)tools.Add("指挥");
            tool=GUILayout.Toolbar(Math.Min(tool,tools.Count-1),tools.ToArray());
            if(tool==1)paint=GUILayout.Toolbar(paint,Notes);
            var area=GUILayoutUtility.GetRect(246,246,GUILayout.ExpandWidth(true));
            var theme=Theme;
            var style=new GUIStyle(EditorStyles.boldLabel){alignment=TextAnchor.MiddleCenter,fontSize=12};
            style.normal.textColor=new Color(.07f,.12f,.14f);
            for(int i=0;i<36;i++)
            {
                var rect=new Rect(area.center.x-122+i%6*41,area.y+1+(5-i/6)*41,39,39);
                EditorGUI.DrawRect(rect,theme.degreeColors[m.notes[i]]);
                string sign=(i==m.start?"猫":"")+(i==m.goal?"门":"")+(i+1==m.keyCell?"钥":"")+
                    (i+1==m.rock?"石":"")+(i+1==m.baton?"挥":"")+(i+1==m.doorA?"A":"")+(i+1==m.doorB?"B":"");
                GUI.Label(rect,new GUIContent((sign==""?"":sign+"\n")+Notes[m.notes[i]],MelodyMap.Cell(i).ToString()),style);
                var e=Event.current;
                if(tool>0&&e.type==EventType.MouseDown&&e.button==0&&rect.Contains(e.mousePosition))
                {
                    if(tool==1)m.notes[i]=paint;
                    if(tool==2)m.start=i;
                    if(tool==3)m.goal=i;
                    switch(tools[tool])
                    {
                        case "钥匙":m.keyCell=i+1;break;
                        case "门A":m.doorA=i+1;break;
                        case "门B":m.doorB=i+1;break;
                        case "碎石":m.rock=i+1;break;
                        case "指挥":m.baton=i+1;break;
                    }
                    Check(m);e.Use();Repaint();
                }
            }
            EditorGUILayout.BeginHorizontal();
            if(GUILayout.Button("撤回本图修改")){JsonUtility.FromJsonOverwrite(original[m],m);issues.Remove(m);result="已恢复。";}
            if(GUILayout.Button("重新求解"))Check(m);
            using(new EditorGUI.DisabledScope(issues.ContainsKey(m)))
            if(GUILayout.Button(listening==m?"停止":"试听")){if(listening==m)Stop();else Listen(m);}
            EditorGUILayout.EndHorizontal();
        }
        void Details(MelodyMap m)
        {
            int n=m.song.beats;
            string gap=m.bypass>0?m.bypass.ToString():n+" 步内未找到";
            EditorGUILayout.LabelField($"{m.Category}   {m.tag}   L{n}   M0   {m.Roles}   {m.Relation}",EditorStyles.boldLabel);
            if(!string.IsNullOrEmpty(m.evidence))EditorGUILayout.LabelField(m.evidence,EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.LabelField($"通关 U {m.wins}    最短 d {m.shortest} 步 / F {m.fastest} 解    捷径差 J {n-m.shortest}");
            EditorGUILayout.LabelField($"旋律 G / A {m.melodies}    误导 B {m.misleading}    自由 V {m.forks}    隐藏 Z {m.hidden}");
            if(!Basic)
            {
                EditorGUILayout.LabelField($"Q谱 {m.goodSong}/{m.melodies}    Q短 {m.goodShort}/{m.fastest} ({100.0*m.goodShort/m.fastest:0.##}%)    d绕 {gap}");
                EditorGUILayout.LabelField($"木击 {EventAt(m.knockBeat,n)}    首次取钥匙 {EventAt(m.pickBeat,n)}");
                if(m.keyCell>0)EditorGUILayout.LabelField($"忽略钥匙 d₀ {m.d0}    指定角色 dᵣ {m.dr}    绕路 ΔP {m.dr-m.d0}");
                if(m.doorA!=0)EditorGUILayout.LabelField("传送 "+EventAt(m.portalBeat,n)+"    主音按出口");
                if(m.rock!=0)EditorGUILayout.LabelField("破坏 "+EventAt(m.breakBeat,n)+"    首次通过 "+EventAt(m.throughBeat,n));
                if(m.baton!=0)EditorGUILayout.LabelField("拾取 "+EventAt(m.batonBeat,n)+"    最少剪切 "+m.minCuts+"    参考休止 "+EventAt(m.restBeat,n));
                if(m.knockBeat>0)EditorGUILayout.LabelField("双方不撞墙的最短解 "+(m.noWall==0?n+" 步内未找到":m.noWall+" 步"));
            }
            reveal=EditorGUILayout.Toggle("展开路线与反例",reveal);
            string Cuts(int mask)=>mask==0?"":" 剪 "+string.Join(",",Enumerable.Range(1,n).Where(j=>(mask&(1<<(j-1)))!=0));
            if(reveal)
            {
                EditorGUILayout.LabelField("参考 "+Arrow(m.path)+"    最短 "+Arrow(m.shortestPath)+Cuts(m.shortMask));
                if(m.bypass>0)EditorGUILayout.LabelField("绕开目标 "+Arrow(m.counter)+Cuts(m.counterMask));
                EditorGUILayout.LabelField("地块音符数量极差 "+MechanismGenerator.Spread(m)+"    种子 "+m.seed);
            }
        }
        void Play(MelodyMap m)
        {
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            Stop();PracticeLibrary.Save(new[]{m});
            EditorSceneManager.OpenScene(ChinaScene.PracticePath(Slot));
            int pick=Array.FindIndex(ChinaScene.Pool(Slot).maps,x=>x.Fingerprint==m.Fingerprint);
            SessionState.SetInt("MusicBox.PracticePreview",pick);
            EditorApplication.isPlaying=true;
        }
        void OnGUI()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorGUILayout.HelpBox("请退出运行后编辑关卡。",MessageType.Info);return;
            }
            scroll=EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.LabelField("猫咪的旅行    /    6 × 6    /    M0",EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            int prev=slotIndex;
            slotIndex=EditorGUILayout.Popup("主线关位",slotIndex,names);
            if(prev!=slotIndex)choice=length=tagIndex=kind=tool=paint=0;
            choice=EditorGUILayout.Popup("曲目",choice,new[]{"全部"}.Concat(songs.Where(t=>t.id.StartsWith(Code)&&t.beats==4).OrderBy(t=>t.id).Select(t=>t.title)).ToArray());
            if(!Basic)
            {
                length=EditorGUILayout.Popup("拍数",length,new[]{"4～7 拍","4 拍","5 拍","6 拍","7 拍"});
                tagIndex=EditorGUILayout.Popup("机制标签",tagIndex,new[]{"全部"}.Concat(Tags).ToArray());
                kind=EditorGUILayout.Popup("关卡用途",kind,new[]{"全部","常规学习","核心巩固"});
            }
            bool changed=EditorGUI.EndChangeCheck();
            seed=EditorGUILayout.IntField("随机种子",seed);
            count=EditorGUILayout.IntSlider("生成数量",count,1,50);
            EditorGUILayout.BeginHorizontal();
            bool read=GUILayout.Button("读取本关");
            if(changed||read)Display(ChinaScene.Pool(Slot).maps,"已按条件读取。");
            if(GUILayout.Button("生成候选"))Generate();
            if(GUILayout.Button("验证全部"))result=PracticeLibrary.Audit();
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.HelpBox(result,MessageType.Info);
            if(maps.Count>0)
            {
                int prevIndex=index;
                index=EditorGUILayout.IntSlider("候选编号",index+1,1,maps.Count)-1;
                if(index!=prevIndex){Stop();tool=0;}
                var m=maps[index];
                EditorGUILayout.LabelField($"{m.song.id}  {m.song.title}   起点 {MelodyMap.Cell(m.start)}    终点 {MelodyMap.Cell(m.goal)}");
                Board(m);
                if(issues.TryGetValue(m,out var issue))EditorGUILayout.HelpBox(issue,MessageType.Warning);else Details(m);
                using(new EditorGUI.DisabledScope(issues.ContainsKey(m)))
                {
                    EditorGUILayout.BeginHorizontal();
                    if(GUILayout.Button("当前图入库"))result="新增 "+PracticeLibrary.Save(new[]{m})+" 张。重复图自动跳过。";
                    using(new EditorGUI.DisabledScope(issues.Count!=0))
                    if(GUILayout.Button("本批入库"))result="新增 "+PracticeLibrary.Save(maps)+" 张。重复图自动跳过。";
                    if(GUILayout.Button("保存并试玩"))Play(m);
                    EditorGUILayout.EndHorizontal();
                }
                EditorGUILayout.HelpBox("编辑只改变预览副本。切换筛选或重新读取会丢弃未保存的修改。立即退回上一格不计 B，仍检查 Z。",MessageType.None);
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
