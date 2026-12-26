using System;
using System.Linq;
using System.Collections.Generic;
using static MusicBox.Authoring.MechanismSolver;

namespace MusicBox.Authoring
{
    // Cell ids are one-based. Beat numbers are global, including the reversed phrase.
    public static class JourneySolver
    {
        public static readonly int[] Levels={15,16,17,18,19,21,22,23,24,25,28,29,30,31,32};
        public static string[] Options(int slot)
        {
            if(slot==15)return new[]{"T2"};
            if(slot==16)return new[]{"T3"};
            if(slot>=17&&slot<=19)return new[]{"W1+T1","W1+T3","K1+T1","K2+T2"};
            if(slot==21)return new[]{"C1"};
            if(slot>=22&&slot<=25)return new[]{"W1+C1","W2+C1","K1+C1","K2+C1","T1+C1","T2+C1"};
            if(slot==28)return new[]{"S3"};
            if(slot==29)return new[]{"S4"};
            if(slot>=30&&slot<=32)return new[]{"K1+S1","K1+S3","K2+S4","T1+S1","T3+S2","T3+S4","C1+S1","C1+S3","C1+S4"};
            return Array.Empty<string>();
        }
        public static int Actor(int beat,int n)=>beat==0?0:beat<=n?1:2;
        public static string Path(int code,int len)
        {
            var a=new char[len];
            for(int i=0;i<len;i++)a[i]=Moves[(code>>(i*2))&3];
            return new string(a);
        }
        public static int Code(string path)
        {
            int code=0;
            for(int i=0;i<path.Length;i++)code|=Moves.IndexOf(path[i])<<(2*i);
            return code;
        }
        public struct State
        {
            public int cell,wall,walls,key,baton,portal,ports,entry,stone,through,rest,rests,turn;
            public int Step(MelodyMap m,int d,int beat,int n,bool cut)
            {
                if(cut){rest=beat;rests++;return -3;}
                int x=Next(cell-1,d)+1;
                if(x==cell){wall=beat;walls++;return -1;}
                if(x==m.rock && stone==0){stone=beat;return -2;}
                if(x==m.rock && through==0)through=beat;
                if(x==m.doorA||x==m.doorB)
                {
                    portal=beat;ports++;entry=x;
                    x=x==m.doorA?m.doorB:m.doorA;
                }
                cell=x;
                if(cell==m.keyCell && key==0)key=beat;
                if(cell==m.baton && baton==0 && beat<=n)baton=beat;
                return m.notes[cell-1];
            }
            public int T(int n)=>ports!=1?0:portal>n?3:turn!=0?2:1;
            public int S(int n)=>stone==0?0:through==0?Actor(stone,n):stone>n?4:through<=n?3:5;
            public bool Win(MelodyMap m)=>cell==m.goal+1&&(m.keyCell==0||key>0);
        }
        public static int DirAt(int code,int j)=>(code>>(2*j))&3;
        public static int Step(ref State a,MelodyMap m,int code,int k,int n,int mask)
        {
            int d=DirAt(code,k<n?k:2*n-1-k);
            if(k>0&&k<n&&a.portal==k&&DirAt(code,k-1)!=d)a.turn=1;
            return a.Step(m,d,k+1,n,k>=n&&(mask&(1<<(k-n)))!=0);
        }
        public struct Requirement
        {
            public int w,t,s,key,cut;
            public Requirement(string tag)
            {
                int Get(char c){int i=tag.IndexOf(c);return i<0?0:tag[i+1]-48;}
                w=Get('W');t=Get('T');s=Get('S');key=Get('K');cut=Get('C');
            }
            public bool Accept(State a,int n)
            {
                if(w!=0 && (a.walls!=1||Actor(a.wall,n)!=w))return false;
                if(key>0 && Actor(a.key,n)!=key)return false;
                if(t>0 && a.T(n)!=t)return false;
                if(s>0 && a.S(n)!=s)return false;
                if(cut>0 && (a.rests!=1||a.baton==0))return false;
                return true;
            }
        }
        static string Layout(MelodyMap m,Requirement req)
        {
            int n=m.song.beats;
            bool ct=m.slot<20;
            if(!Options(m.slot).Contains(m.tag)||n<4||n>7||!m.song.id.StartsWith(ct?"CT-":"JP-")||
               m.notes?.Length!=36||m.notes.Any(x=>x<0||x>=(ct?7:5)))return "关位、音阶或拍数不符";
            var ids=new[]{m.start+1,m.goal+1,m.doorA,m.doorB,m.rock,m.baton,m.keyCell};
            if(ids.Any(x=>x<0||x>36)||ids[0]==0||ids[1]==0||ids.Where(x=>x>0).Distinct().Count()!=ids.Count(x=>x>0))return "地图对象重叠或越界";
            if((req.t>0)!=(m.doorA>0)||(req.t>0)!=(m.doorB>0)||(req.s>0)!=(m.rock>0)||
                (req.cut>0)!=(m.baton>0)||(req.key>0)!=(m.keyCell>0))return "机关与模板不符";
            if((req.w>0)!=(m.knockBeat>0)||(req.cut>0)!=(m.restBeat>0)||(req.s>0)!=(m.breakBeat>0))return "节拍与模板不符";
            foreach(int beat in new[]{m.knockBeat,m.restBeat,m.breakBeat})
                if(beat!=0&&(beat<=0||beat>2*n||(beat-1)%n==0||beat%n==0))return "首尾拍受到保护";
            if(m.restBeat>0 && m.restBeat<=n)return "休止只能用于回放";
            return "";
        }

        // Prefix tree over the audible player phrase. The intended rest is tested
        // only in the echo. A wrong cut on a valid direction string isn't a new fork.
        struct Tree {public int count,good,b,v,z;public bool half;}
        static string Melody(MelodyMap m,Requirement req,bool repair)
        {
            int n=m.song.beats,witness=-1;State chosen=default;
            int refcode=m.path?.Length==n && m.path.All(c=>Moves.Contains(c))?Code(m.path):-1;
            int mask=m.restBeat==0?0:1<<(m.restBeat-n-1);
            Tree Visit(State a,int k,int code,int previous)
            {
                if(k==n)
                {
                    Tree leaf=new Tree{half=true};
                    if(mask!=0&&a.baton==0)return leaf;
                    for(int j=n;j<2*n;j++)
                        if(Step(ref a,m,code,j,n,mask)!=m.Sound(j))return leaf;
                    if(!a.Win(m))return leaf;
                    leaf.count=1;
                    if(req.Accept(a,n))
                    {
                        leaf.good=1;
                        if(witness<0||code==refcode){chosen=a;witness=code;}
                    }
                    return leaf;
                }
                Tree sum=default;bool bad=false;int branches=0;
                for(int d=0;d<4;d++)
                {
                    var next=a;int c=code|(d<<(k*2));
                    int tone=Step(ref next,m,c,k,n,0);
                    if(tone!=m.Sound(k))continue;
                    var branch=Visit(next,k+1,c,a.cell);
                    sum.half|=branch.half;
                    if(branch.count==0)
                    {
                        if(next.cell!=previous||next.portal==k+1||a.portal==k&&k>0||tone<0)bad=true;
                        if(branch.half)sum.z++;
                        continue;
                    }
                    branches++;sum.count+=branch.count;sum.good+=branch.good;
                    sum.b=Math.Max(sum.b,branch.b);sum.z+=branch.z;sum.v+=branch.v;
                }
                if(bad)sum.b++;
                if(branches>1)sum.v++;
                return sum;
            }
            var tree=Visit(new State{cell=m.start+1},0,0,0);
            m.melodies=tree.count;m.goodSong=tree.good;m.misleading=tree.b;m.forks=tree.v;m.hidden=tree.z;
            if(tree.count==0)return "没有完整匹谱通关方案";
            if(tree.good!=tree.count)return "Q谱 不足 100%";
            if(tree.b!=0||tree.z!=0)return "M0 未通过，B="+tree.b+" Z="+tree.z;
            if(!repair&&witness!=refcode)return "参考答案与谱面不一致";
            m.path=Path(witness,n);
            m.pickBeat=chosen.key;m.portalBeat=chosen.portal;m.entryCell=chosen.entry;
            m.throughBeat=chosen.through;m.batonBeat=chosen.baton;
            return "";
        }
        static readonly int[][] masks=Enumerable.Range(0,8).Select(n=>Enumerable.Range(0,1<<n)
            .Where(x=>(x&(x-1)&((x&(x-1))-1))==0).ToArray()).ToArray();

        // A mask is ordered by echo beat; it never changes the original player phase.
        static string All(MelodyMap m,Requirement req)
        {
            int n=m.song.beats;
            m.d0=m.dr=m.wins=m.fastest=m.shortest=m.bypass=m.goodShort=m.noWall=0;
            m.minCuts=3;m.shortestPath=m.counter="";m.shortMask=m.counterMask=0;
            for(int len=1;len<=n;len++)
            for(int code=0;code<(1<<(2*len));code++)
            {
                var player=new State{cell=m.start+1};
                for(int j=0;j<len;j++)Step(ref player,m,code,j,len,0);
                var choices=player.baton>0?masks[len]:masks[0];
                foreach(int mask in choices)
                {
                    var a=player;
                    for(int j=len;j<2*len;j++)Step(ref a,m,code,j,len,mask);
                    if(a.cell!=m.goal+1)continue;
                    if(m.d0==0)m.d0=len;
                    if(!a.Win(m))continue;
                    if(req.cut>0 && mask==0)return "存在不剪也能通关的路线";
                    if(req.key>0 && m.dr==0 && Actor(a.key,len)==req.key)m.dr=len;
                    if(m.noWall==0 && a.walls==0)m.noWall=len;
                    bool good=req.Accept(a,len);
                    m.minCuts=Math.Min(a.rests,m.minCuts);m.wins++;
                    if(m.shortest==0){m.shortest=len;m.shortestPath=Path(code,len);m.shortMask=mask;}
                    if(len==m.shortest){m.fastest++;if(good)m.goodShort++;}
                    if(!good&&m.bypass==0){m.bypass=len;m.counter=Path(code,len);m.counterMask=mask;}
                }
            }
            if(m.shortest==0||m.minCuts!=req.cut)return "最少剪切次数不符";
            if(req.key>0 && m.dr!=m.d0)return "指定角色不能顺路取得钥匙";
            return "";
        }
        // Dependency is a property of the reference performance. Neither
        // deleting commands nor turning the outer boundary off is a valid control.
        static void Compare(MelodyMap m)
        {
            m.dependency=0;m.evidence="";
            if(m.tag.Length!=5)return;
            int n=m.song.beats,code=Code(m.path);
            int mask=m.restBeat>0?1<<(m.restBeat-n-1):0;
            int source=0,target=0;
            string control="",effect="";
            var test=new MelodyMap{notes=m.notes,doorA=m.doorA,doorB=m.doorB,rock=m.rock,baton=m.baton,keyCell=m.keyCell};
            var orig=new State{cell=m.start+1};
            for(int k=0;k<2*n;k++)Step(ref orig,m,code,k,n,mask);
            int[] events={orig.portal,orig.stone,orig.rest,orig.wall,orig.key};
            source=events.Where(v=>v>0).Min();target=events.Max();
            m.dependency=1;
            if(source==orig.portal){test.doorA=test.doorB=0;control="关闭传送";}
            else if(source==orig.stone){test.rock=0;control="移去碎石";}
            else if(source==orig.rest){mask=0;control="恢复剪切拍";}
            else if(source==orig.key){test.keyCell=0;control="移去钥匙";}
            else
            {
                m.evidence="边界固定，分开检查撞击和后续动作，不推定因果。";
                return;
            }
            var after=new State{cell=m.start+1};
            bool wallAt=false,portalAt=false;
            for(int k=0;k<2*n;k++)
            {
                Step(ref after,test,code,k,n,mask);
                if(k+1!=target)continue;
                wallAt=after.wall==target;
                portalAt=after.entry==orig.entry&&after.portal==target;
            }
            bool lost=false;
            if(target==orig.portal){effect="同一入口传送";lost=!portalAt;}
            if(target==orig.stone){effect="撞碎同一块石头";lost=after.stone!=target;}
            if(target==orig.key){effect="指定角色首次取钥匙";lost=Actor(after.key,n)!=Actor(orig.key,n);}
            if(target==orig.wall){effect="指定拍撞边";lost=!wallAt;}
            if(target==orig.rest){effect="剪切可用";lost=after.baton==0;}
            if(lost)m.dependency=source<=n&&target>n?3:2;
            m.evidence=control+"后，"+effect+(lost?"未按要求发生。":"仍然成立。");
        }
        public static string Check(MelodyMap m,bool repair=false)
        {
            var req=new Requirement(m.tag);
            var err=Layout(m,req);
            if(err=="")err=Melody(m,req,repair);
            if(err=="")err=All(m,req);
            if(err=="")Compare(m);
            return err;
        }
    }
}
