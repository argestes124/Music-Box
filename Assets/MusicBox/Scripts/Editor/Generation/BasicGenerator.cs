using System;
using System.Linq;
using System.Collections.Generic;

namespace MusicBox.Authoring
{
    // Exhaustive reference construction on the empty 6x6 board.
    // Direction order is fixed. Only the sampling order and free cells use the seed.
    public static class BasicGenerator
    {
        const string Moves="URDL";
        static readonly int[,] step=BuildSteps();
        static int[,] BuildSteps()
        {
            var s=new int[36,4];
            for(int a=0;a<36;a++)for(int d=0;d<4;d++)
            {
                var v=MelodyMap.Cell(a)+MelodyMap.Dir(Moves[d]);
                s[a,d]=v.x<1||v.x>6||v.y<1||v.y>6 ? a : v.x-1+(v.y-1)*6;
            }
            return s;
        }
        // Dead ends are rejected at their first conflicting note. Echo inherits the turn cell.
        public static List<MelodyMap> Routes(Phrase song)
        {
            int n=song.beats;
            var list=new List<MelodyMap>();
            var notes=Enumerable.Repeat(-1,36).ToArray();
            int[] dirs=new int[n];
            void Extend(int origin,int at,int k)
            {
                if(k==2*n)
                {
                    if(at!=origin)list.Add(new MelodyMap{song=song,start=origin,goal=at,
                        path=new string(dirs.Select(d=>Moves[d]).ToArray()),notes=(int[])notes.Clone()});
                    return;
                }
                int first=k<n?0:dirs[2*n-1-k],end=k<n?4:first+1;
                for(int d=first;d<end;d++)
                {
                    int next=step[at,d],before=notes[next];
                    if(next==at || (before!=-1 && before!=song.At(k)))continue;
                    if(k<n)dirs[k]=d;
                    notes[next]=song.At(k);
                    Extend(origin,next,k+1);
                    notes[next]=before;
                }
            }
            for(int start=0;start<36;start++)Extend(start,start,0);
            return list;
        }

        // Ordinary victories ignore pitches and include edge holds. Cache only by geometry.
        struct Stats { public int count, min, shortestCount; public string first; }
        static readonly Dictionary<int,Stats> geometry=new Dictionary<int,Stats>();
        static Stats Solve(int start,int goal,int n)
        {
            int key=(start*36+goal)*8+n;
            if(geometry.TryGetValue(key,out Stats found))return found;
            Stats s=new Stats{min=n+1};
            int[] seq=new int[n];
            void Walk(int at,int depth)
            {
                for(int d=0;d<4;d++)
                {
                    seq[depth]=d;
                    int p=step[at,d],end=p;
                    for(int i=depth;i>=0;i--)end=step[end,seq[i]];
                    if(end==goal)
                    {
                        s.count++;
                        if(depth+1<s.min)
                        {
                            s.min=depth+1;s.shortestCount=0;
                            s.first=new string(seq.Take(s.min).Select(x=>Moves[x]).ToArray());
                        }
                        if(depth+1==s.min)s.shortestCount++;
                    }
                    if(depth+1<n)Walk(p,depth+1);
                }
            }
            Walk(start,0);
            geometry[key]=s;return s;
        }
        struct Branch { public int wins, worst, free, hidden; public bool playerComplete; }
        public static bool Validate(MelodyMap m)
        {
            if(m==null || m.song==null || m.start<0 || m.goal<0 || m.start>=36 || m.goal>=36 ||
                m.goal==m.start || m.notes==null || m.notes.Length!=36 || m.notes.Any(x=>x<0||x>4))return false;
            int n=m.song.beats;
            if(n<4||n>7||m.path==null||m.path.Length!=n||m.song.player==null||m.song.cat==null ||
                m.song.player.Length!=n||m.song.cat.Length!=n)return false;
            int p=m.start;
            for(int k=0;k<2*n;k++)
            {
                int d=Moves.IndexOf(m.path[k<n?k:2*n-k-1]);
                if(d<0 || step[p,d]==p)return false;
                p=step[p,d];
                if(m.notes[p]!=m.song.At(k))return false;
            }
            if(p!=m.goal)return false;
            var stats=Solve(m.start,m.goal,n);
            m.shortest=stats.min;m.shortestPath=stats.first;m.fastest=stats.shortestCount;m.wins=stats.count;
            return CheckBranches(m);
        }
        public static bool CheckBranches(MelodyMap m)
        {
            int n=m.song.beats;
            var dirs=new int[n];
            Branch Match(int at,int k,int previous,bool hasKey)
            {
                if(k==n)
                {
                    for(int i=n-1;i>=0;i--)
                    {
                        int x=step[at,dirs[i]];
                        if((x==at?-1:m.notes[x])!=m.Sound(2*n-1-i))return new Branch{playerComplete=true};
                        at=x;hasKey|=x+1==m.keyCell;
                    }
                    return new Branch{playerComplete=true,wins=at==m.goal&&hasKey?1:0};
                }
                Branch r=default;
                int valid=0;bool bad=false;
                for(int d=0;d<4;d++)
                {
                    int x=step[at,d];
                    if((x==at?-1:m.notes[x])!=m.Sound(k))continue;
                    dirs[k]=d;
                    var child=Match(x,k+1,at,hasKey||x+1==m.keyCell);
                    r.playerComplete|=child.playerComplete;
                    if(child.wins==0)
                    {
                        // Only an immediate step back is exempt from B. Z still tests the full phrase.
                        if(x!=previous)bad=true;
                        if(child.playerComplete)r.hidden++;
                        continue;
                    }
                    valid++;r.wins+=child.wins;r.free+=child.free;r.hidden+=child.hidden;
                    r.worst=Math.Max(r.worst,child.worst);
                }
                if(valid>1)r.free++;
                if(bad)r.worst++;
                return r;
            }
            var b=Match(m.start,0,-1,m.keyCell==0);
            m.melodies=b.wins;m.forks=b.free;m.misleading=b.worst;m.hidden=b.hidden;
            return b.wins>0 && b.worst==0 && b.hidden==0;
        }
        public sealed class Batch
        {
            public int attempted,rejected,duplicates,routes,solved;
            public List<MelodyMap> maps=new List<MelodyMap>();
        }
        static void Shuffle<T>(List<T> list,Random rng)
        {
            for(int i=list.Count-1;i>0;i--){int j=rng.Next(i+1);var temp=list[i];list[i]=list[j];list[j]=temp;}
        }
        public static Batch Generate(Phrase song,int seed,int attempts,int limit)
        {
            var rng=new Random(seed);
            var routes=Routes(song);
            var batch=new Batch{routes=routes.Count};
            if(routes.Count==0)return batch;
            var keys=new HashSet<string>();
            for(int trial=0;trial<attempts&&batch.maps.Count<limit;trial++)
            {
                if(trial%routes.Count==0)Shuffle(routes,rng);
                var route=routes[trial%routes.Count];
                var m=new MelodyMap{start=route.start,goal=route.goal,notes=(int[])route.notes.Clone(),
                    song=song,seed=seed,path=route.path};
                var blocked=new int[36];
                int p=m.start;
                for(int k=0;k<song.beats;k++)
                {
                    for(int d=0;d<4;d++)blocked[step[p,d]]|=1<<song.At(k);
                    p=step[p,Moves.IndexOf(m.path[k])];
                }
                int[] counts=new int[5];
                foreach(int v in m.notes)if(v>=0)counts[v]++;
                var cells=Enumerable.Range(0,36).Where(i=>m.notes[i]<0).ToList();
                Shuffle(cells,rng);
                foreach(int c in cells)
                {
                    int best=int.MaxValue,selected=0;
                    for(int j=0;j<5;j++)
                    {
                        int weight=counts[j]*6+rng.Next(8)+(j==(c%6+2*(c/6))%5?0:2);
                        if((blocked[c]&(1<<j))!=0)weight+=1000;
                        if(weight<best){best=weight;selected=j;}
                    }
                    m.notes[c]=selected;counts[selected]++;
                }
                if(!Validate(m)){batch.rejected++;batch.attempted++;continue;}
                batch.attempted++;
                if(!keys.Add(m.Fingerprint)){batch.duplicates++;continue;}
                batch.maps.Add(m);batch.solved+=m.melodies;
            }
            return batch;
        }
    }
}
