using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MusicBox.Authoring
{
    // Exhaust all direction strings once per start and length. The retained geometry
    // is independent of key placement, note colours and the target recording.
    public static class MechanismSolver
    {
        public const string Moves="URDL";
        public static readonly string[] Targets={"W1","W2","K2","K3","W1+K1","W1+K2","W2+K2","W2+K3"};
        public static readonly int[] Slots={7,8,10,11,12,13};
        public static int Index(int slot)=>Array.IndexOf(Slots,slot);
        public static bool Allows(int slot,string tag)
        {
            int i=Index(slot),j=Array.IndexOf(Targets,tag);
            return i>=0 && (i<2?i==j:i<4?j==2||j==3:j>=4);
        }
        public static int Next(int p,int d)
        {
            switch(d){case 0:return p<30?p+6:p;case 1:return p%6<5?p+1:p;
                      case 2:return p>=6?p-6:p;default:return p%6>0?p-1:p;}
        }
        public sealed class Walk
        {
            public string path;
            public int end,hits,hit=-1;
            public ulong player,cat;
            public int Role(int key)=>key<0?0:(player&(1UL<<key))!=0?1:(cat&(1UL<<key))!=0?2:0;
            public int W=>hits==0?0:hits>1?3:hit<path.Length?1:2;
        }
        static readonly Dictionary<int,List<Walk>[]> cache=new Dictionary<int,List<Walk>[]>();
        public static IEnumerable<Walk> Paths(int start,int n,int goal)
        {
            int id=36*n+start;
            if(!cache.TryGetValue(id,out var bins))
            {
                bins=Enumerable.Range(0,36).Select(_=>new List<Walk>()).ToArray();
                var digits=new char[n];
                for(int bits=0;bits<(1<<(2*n));bits++)
                {
                    int p=start;
                    var w=new Walk();
                    for(int k=0;k<2*n;k++)
                    {
                        int i=k<n?k:2*n-1-k,d=(bits>>(2*i))&3;
                        if(k<n)digits[i]=Moves[d];
                        int q=Next(p,d);
                        if(q==p){w.hits++;w.hit=k;}
                        if(k<n)w.player|=1UL<<q;else w.cat|=1UL<<q;
                        p=q;
                    }
                    w.end=p;w.path=new string(digits);bins[p].Add(w);
                }
                cache.Add(id,bins);
            }
            return bins[goal];
        }
        public static bool OnScore(MelodyMap m,string path)
        {
            int p=m.start,n=m.song.beats;
            if(path==null||path.Length!=n)return false;
            bool got=m.keyCell==0;
            for(int k=0;k<2*n;k++)
            {
                int d=Moves.IndexOf(path[k<n?k:2*n-1-k]);
                if(d<0)return false;
                int q=Next(p,d);
                if((p==q?-1:m.notes[q])!=m.Sound(k))return false;
                got|=q+1==m.keyCell;p=q;
            }
            return p==m.goal && got;
        }
        static bool Target(Walk w,int key,int wall,int role)
            => (wall==0 || w.W==wall) && w.Role(key)==role;
        public static string Validate(MelodyMap m,bool repair=false)
        {
            if(m?.song==null||!Allows(m.slot,m.tag))return "关位和标签不匹配";
            int n=m.song.beats,key=m.keyCell-1;
            bool egypt=m.slot>=10;
            int total=egypt?7:5;
            if(n<4||n>7||m.song.player?.Length!=n||m.song.cat?.Length!=n||
               !m.song.id.StartsWith(egypt?"EG-":"CN-")||m.notes?.Length!=36||m.notes.Any(x=>x<0||x>=total))
                return "主题、拍数或音阶错误";
            if(m.start<0||m.start>=36||m.goal<0||m.goal>=36||m.goal==m.start||
               (egypt?(key<0||key>=36||key==m.start||key==m.goal):key!=-1))return "检查起点、终点与钥匙是否重叠或缺失";
            int wall=m.tag.StartsWith("W")?m.tag[1]-'0':0;
            int kTag=egypt?m.tag[m.tag.Length-1]-'0':0;
            int role=egypt?(kTag==2?2:1):0;
            int h=m.knockBeat-1;
            if(wall==0?h!=-1:h<0||h>=2*n||h%n==0||h%n==n-1||(h<n?1:2)!=wall)
                return "木击只能在指定角色的中间拍出现";
            m.d0=m.dr=m.wins=m.fastest=m.shortest=m.bypass=m.melodies=m.goodShort=m.goodSong=0;
            m.noWall=0;m.pickBeat=0;m.shortestPath=m.counter="";
            string first=null;bool reference=false;
            for(int len=1;len<=n;len++)
            foreach(var w in Paths(m.start,len,m.goal))
            {
                if(m.d0==0)m.d0=len;
                if(egypt && w.Role(key)==0)continue;
                if(egypt && m.dr==0 && w.Role(key)==role)m.dr=len;
                if(m.noWall==0&&w.hits==0)m.noWall=len;
                bool ok=Target(w,key,wall,role);
                m.wins++;
                if(m.shortest==0){m.shortest=len;m.shortestPath=w.path;}
                if(len==m.shortest){m.fastest++;if(ok)m.goodShort++;}
                if(!ok&&m.bypass==0){m.bypass=len;m.counter=w.path;}
                if(len!=n||!OnScore(m,w.path))continue;
                m.melodies++;
                if(ok)
                {
                    m.goodSong++;
                    if(first==null)first=w.path;
                    if(w.path==m.path)reference=true;
                }
            }
            if(m.wins==0)return "长度范围内没有通关路线";
            if(egypt && (m.dr==0 || (m.dr>m.d0)!=(kTag==3)))return "钥匙角色或绕路不符，d₀="+m.d0+"，dᵣ="+(m.dr==0?"未找到":m.dr.ToString());
            if(m.melodies==0)return "没有能奏完两句并通关的解";
            if(!reference && repair && first!=null){m.path=first;reference=true;}
            if(!reference)return "参考路线不符合谱面或目标角色";
            if(m.goodSong!=m.melodies)return "Q谱 未达到 100%";
            if(egypt)
            {
                int p=m.start;
                for(int i=0;i<2*n;i++)
                {
                    p=Next(p,Moves.IndexOf(m.path[i<n?i:2*n-1-i]));
                    if(p==key){m.pickBeat=i+1;break;}
                }
            }
            int count=m.melodies;
            if(!BasicGenerator.CheckBranches(m))return "M0 不通过，B="+m.misleading+"，Z="+m.hidden;
            if(count!=m.melodies)return "两次求解结果不同";
            return "";
        }
        public static bool Replay(MelodyMap m)
        {
            var l=ScriptableObject.CreateInstance<LevelDefinition>();
            try
            {
                m.Apply(l);
                var score=new ScoreModel(l);
                foreach(char c in m.path)score.Append(MelodyMap.Dir(c));
                if(!score.WouldWin)return false;
                int n=m.song.beats;
                for(int i=0;i<2*n;i++)
                {
                    var before=i<n?score.PlayerState(i):score.EchoState(i-n);
                    var after=i<n?score.PlayerState(i+1):score.EchoState(i+1-n);
                    if((before.position==after.position?-1:l.Pitch(after.position))!=m.Sound(i)
                       ||after.hasKey!=(m.pickBeat>0&&i>=m.pickBeat-1))return false;
                }
                return true;
            }
            finally{UnityEngine.Object.DestroyImmediate(l);}
        }
    }
}
