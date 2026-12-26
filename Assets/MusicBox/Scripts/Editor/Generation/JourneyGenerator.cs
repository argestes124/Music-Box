using System;
using System.Linq;
using System.Collections.Generic;
using static MusicBox.Authoring.JourneySolver;
using static MusicBox.Authoring.MechanismSolver;
using Random=System.Random;

namespace MusicBox.Authoring
{
    public static class JourneyGenerator
    {
        static int Pick(Random rng,int n,int actor,bool inner=false)
            =>(actor-1)*n+(inner?rng.Next(2,n):rng.Next(1,n+1));
        static MelodyMap Construct(int slot,Phrase song,string tag,Random rng,int seed)
        {
            var req=new Requirement(tag);
            int n=song.beats,count=slot<20?7:5;
            int code=rng.Next(1<<(2*n)),start=rng.Next(36);
            int warp=req.t==0?0:Pick(rng,n,req.t==3?2:1);
            int smash=req.s==0?0:Pick(rng,n,req.s==2||req.s==4?2:1,true);
            int rest=req.cut==0?0:Pick(rng,n,2,true);
            if(rest!=0&&rest==smash||warp!=0&&(warp==smash||warp==rest))return null;
            if(req.s==3||req.s==4)
            {
                // A second push through the gap is a common simple crossing.
                int j=smash<=n?smash-1:2*n-smash,after=j+(smash<=n?1:-1);
                if(rng.Next(3)!=0)code=(code&~(3<<(2*after)))|(DirAt(code,j)<<(after*2));
            }
            if(req.t==1 && warp<n)code=(code&~(3<<(2*warp)))|(DirAt(code,warp-1)<<(2*warp));
            var m=new MelodyMap{slot=slot,song=song,tag=tag,seed=seed,start=start,notes=new int[36],restBeat=rest,breakBeat=smash};
            for(int j=0;j<36;j++)m.notes[j]=-1;
            int[] path=new int[2*n],avoid=new int[36];
            var state=new State{cell=start+1};ulong visited=1UL<<start;
            for(int k=0;k<2*n;k++)
            {
                int d=DirAt(code,k<n?k:2*n-1-k);
                int dest=Next(state.cell-1,d)+1;
                if(k+1==warp||k+1==smash)
                {
                    if((visited&(1UL<<(dest-1)))!=0||dest==m.rock||dest==m.doorA)return null;
                    if(k+1==warp)
                    {
                        m.doorA=dest;m.doorB=rng.Next(1,37);
                        if(m.doorB==dest||m.doorB==m.rock||(visited&(1UL<<(m.doorB-1)))!=0)return null;
                    }
                    else m.rock=dest;
                }
                int old=state.cell;
                Step(ref state,m,code,k,n,rest==0?0:1<<(rest-n-1));
                if(state.ports>1||state.walls>1)return null;
                if(state.wall==k+1)
                {
                    if(req.w!=Actor(k+1,n)||k%n==0||k%n==n-1)return null;
                    m.knockBeat=k+1;
                }
                else if(k+1!=smash && k+1!=rest)
                {
                    int t=song.At(k),i=state.cell-1;
                    if(m.notes[i]>=0&&m.notes[i]!=t)return null;
                    m.notes[i]=t;
                    if(k<n)for(int j=0;j<4;j++)avoid[Next(old-1,j)]|=1<<t;
                }
                path[k]=state.cell;
                visited|=1UL<<(state.cell-1);
            }
            if(req.t!=state.T(n)||req.s!=state.S(n)||req.w!=Actor(state.wall,n))return null;
            m.goal=state.cell-1;
            if(m.goal==m.start||state.cell==m.rock||state.cell==m.doorA||state.cell==m.doorB)return null;
            if(req.key!=0||req.cut!=0)
            {
                int keys=0,batons=0;
                for(int j=0;j<2*n;j++)
                {
                    int cell=path[j];
                    if(cell==state.cell||cell==start+1||cell==m.doorA||cell==m.doorB||cell==m.rock||Array.IndexOf(path,cell)!=j)continue;
                    if(req.key==Actor(j+1,n)&&rng.Next(++keys)==0)m.keyCell=cell;
                }
                if(req.key!=0&&keys==0)return null;
                if(req.cut!=0)
                {
                    for(int j=0;j<n;j++)
                    {
                        int cell=path[j];
                        if(cell==state.cell||cell==start+1||cell==m.doorA||cell==m.doorB||cell==m.rock||cell==m.keyCell)continue;
                        if(rng.Next(++batons)==0)m.baton=cell;
                    }
                    if(m.baton==0)return null;
                }
            }
            int[] sizes=new int[count];
            foreach(int tone in m.notes)if(tone>=0)sizes[tone]++;
            for(int cell=0;cell<36;cell++)
            {
                if(m.notes[cell]>=0)continue;
                int best=int.MaxValue;
                for(int t=0;t<count;t++)
                {
                    int cost=sizes[t]*5+rng.Next(9)+((avoid[cell]>>t)&1)*500;
                    if(cost>=best)continue;
                    best=cost;m.notes[cell]=t;
                }
                sizes[m.notes[cell]]++;
            }
            m.path=Path(code,n);
            return m;
        }
        public static List<MelodyMap> Generate(int slot,Phrase[] songs,string[] tags,int seed,int count,out string status,int category=0)
        {
            var rng=new Random(seed);
            var groups=(from t in tags from s in songs where Options(slot).Contains(t) select (t,s)).OrderBy(x=>rng.Next()).ToArray();
            if(groups.Length==0)throw new ArgumentException("缺少主题或组合");
            var ready=new List<MelodyMap>();
            int tried=0,filled=0;
            var unique=new HashSet<string>();
            int limit=Math.Max(2,(count*2+groups.Length-1)/groups.Length);
            foreach(var pair in groups)
            {
                int good=0,boards=0;
                for(int i=0;i<12000 && boards<Math.Min(200,limit*8) && good<limit;i++)
                {
                    tried++;
                    var m=Construct(slot,pair.s,pair.t,rng,seed);
                    if(m==null||!unique.Add(m.Fingerprint))continue;
                    boards++;filled++;
                    if(Check(m)!="")continue;
                    if(category>0 && (m.goodShort==m.fastest)!=(category==2))continue;
                    good++;ready.Add(m);
                }
            }
            var result=new List<MelodyMap>();
            var ranked=MechanismGenerator.Ranked(ready).ToList();
            while(result.Count<count && ranked.Count>0)
            {
                var best=ranked.OrderBy(x=>result.Count(y=>y.tag==x.tag))
                    .ThenBy(x=>result.Count(y=>x.song.id==y.song.id))
                    .ThenBy(x=>result.Count(y=>y.path==x.path)).First();
                result.Add(best);ranked.Remove(best);
            }
            status=$"{slot} 路径 {tried} / 铺图 {filled} / 合格 {ready.Count} / 入选 {result.Count}/{count}";
            return result;
        }
    }
}
