using System;
using System.Linq;
using System.Collections.Generic;
using static MusicBox.Authoring.MechanismSolver;

namespace MusicBox.Authoring
{
    public static class MechanismGenerator
    {
        // Construct the answer and assign both phrases before filling unused cells.
        static MelodyMap TryRoute(int slot,string tag,Phrase song,Random rng,int seed)
        {
            int n=song.beats,scale=slot<10?5:7,wall=tag[0]=='W'?tag[1]-48:0;
            bool catKey=tag.EndsWith("K2");
            var notes=Enumerable.Repeat(-1,36).ToArray();
            var avoid=new int[36];var path=new char[n];var cells=new int[2*n];
            int start=rng.Next(36),p=start,knock=0;
            for(int i=0;i<2*n;i++)
            {
                if(i<n)path[i]=Moves[rng.Next(4)];
                int q=Next(p,Moves.IndexOf(path[i<n?i:2*n-1-i]));
                cells[i]=q;
                if(q==p)
                {
                    if(knock!=0 || wall!=(i<n?1:2)||i%n==0||i%n==n-1)return null;
                    knock=i+1;
                }
                else
                {
                    int tone=song.At(i);
                    if(notes[q]!=-1&&notes[q]!=tone)return null;
                    notes[q]=tone;
                    if(i<n)for(int d=0;d<4;d++)avoid[Next(p,d)]|=1<<tone;
                }
                p=q;
            }
            if(p==start||wall!=0&&knock==0)return null;
            int key=-1;
            if(slot>=10)
            {
                int seen=0;
                for(int i=catKey?n:0;i<(catKey?2*n:n);i++)
                    if(cells[i]!=p&&cells[i]!=start&&Array.IndexOf(cells,cells[i])==i&&rng.Next(++seen)==0)
                        key=cells[i];
                if(key<0)return null;
            }
            var counts=new int[scale];
            foreach(int t in notes)if(t>=0)counts[t]++;
            foreach(int cell in Enumerable.Range(0,36).Where(i=>notes[i]<0).OrderBy(i=>rng.Next()))
            {
                int min=int.MaxValue;
                for(int t=0;t<scale;t++)
                {
                    int weight=counts[t]*6+rng.Next(9)+(((avoid[cell]>>t)&1)*500);
                    if(weight<min){min=weight;notes[cell]=t;}
                }
                counts[notes[cell]]++;
            }
            return new MelodyMap{slot=slot,tag=tag,song=song,notes=notes,keyCell=key+1,start=start,goal=p,
                path=new string(path),knockBeat=knock,seed=seed};
        }
        public static int Spread(MelodyMap m)
        {
            var counts=new int[m.slot>=10&&m.slot<20?7:5];foreach(int t in m.notes)counts[t]++;
            return counts.Max()-counts.Min();
        }
        public static IOrderedEnumerable<MelodyMap> Ranked(IEnumerable<MelodyMap> maps)
            =>maps.OrderByDescending(m=>(decimal)m.goodShort/m.fastest).ThenBy(m=>m.song.beats-m.shortest)
                .ThenByDescending(m=>m.bypass==0?m.song.beats+1:m.bypass)
                .ThenByDescending(m=>m.forks).ThenByDescending(m=>m.melodies).ThenBy(Spread);
        public static List<MelodyMap> Generate(int slot,Phrase[] songs,string[] tags,int seed,int count,out string status,int category=0)
        {
            var r=new Random(seed);
            var groups=(from s in songs from tag in tags where Allows(slot,tag)
                        select (s,tag)).OrderBy(x=>r.Next()).ToArray();
            var sets=groups.Select(_=>new List<MelodyMap>()).ToArray();
            var unique=new HashSet<string>();
            int attempts=0,filled=0,valid=0;
            if(groups.Length==0)throw new ArgumentException("没有符合条件的组合");
            int quota=Math.Max(2,(count*2+groups.Length-1)/groups.Length);
            for(int i=0;i<groups.Length;i++)
            {
                int layouts=0;
                for(int k=0;k<24000 && layouts<200 && sets[i].Count<quota;k++)
                {
                    attempts++;
                    var map=TryRoute(slot,groups[i].tag,groups[i].s,r,seed);
                    if(map==null)continue;
                    filled++;layouts++;
                    if(Validate(map)!=""||!unique.Add(map.Fingerprint))continue;
                    if(category>0 && (map.goodShort==map.fastest)!=(category==2))continue;
                    sets[i].Add(map);valid++;
                }
            }
            var ranked=sets.Select(s=>Ranked(s).ToList()).ToArray();
            var result=new List<MelodyMap>();
            var paths=new HashSet<string>();
            var layoutsSeen=new HashSet<string>();
            for(int pass=0;pass<2&&result.Count<count;pass++)
            for(int j=0;j<quota && result.Count<count;j++)
            foreach(var list in ranked)
            {
                if(j>=list.Count)continue;
                var m=list[j];var pair=m.start+"/"+m.goal;
                if(result.Contains(m)||pass==0&&(paths.Contains(m.path)||layoutsSeen.Contains(pair)))continue;
                paths.Add(m.path);layoutsSeen.Add(pair);result.Add(m);
                if(result.Count==count)break;
            }
            status=$"路径 {attempts} · 铺图 {filled} · 合格 {valid} · 选取 {result.Count}/{count}";
            if(result.Count<count)status+="。本批不足，换种子或放宽曲目范围重试。";
            return result;
        }
    }
}
