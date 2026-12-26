using System;
using System.Collections.Generic;
using System.Linq;

namespace MusicBox
{
    // Each chapter contains at most five generated slots. Plan the remaining slots
    // before committing so a random early pick cannot strand the next lesson.
    public static class ChapterDraw
    {
        static int Transform(int p,int r)
        {
            int x=p%6,y=p/6;
            if(r>=4)x=5-x;
            for(int j=0;j<r%4;j++){int a=x;x=y;y=5-a;}
            return x+6*y;
        }
        public static bool Similar(MelodyMap a,MelodyMap b)
        {
            bool Same(int x,int y,int r)=>x==0?y==0:y>0&&Transform(x-1,r)==y-1;
            for(int r=0;r<8;r++)
                if(Transform(a.start,r)==b.start&&Transform(a.goal,r)==b.goal&&
                    Same(a.keyCell,b.keyCell,r)&&Same(a.baton,b.baton,r)&&Same(a.rock,b.rock,r)&&
                    ((Same(a.doorA,b.doorA,r)&&Same(a.doorB,b.doorB,r))||
                     (Same(a.doorA,b.doorB,r)&&Same(a.doorB,b.doorA,r))))return true;
            return false;
        }
        static bool Compatible(int slot,MelodyMap a,List<MelodyMap> past)
        {
            if(past.Any(p=>a.song.id==p.song.id||a.path==p.path))return false;
            if(slot>=17 && slot<=19 || slot>=22&&slot<=25 || slot>=30)
            {
                int begin=slot>=30?30:slot>=22?22:17;
                int unique=begin==17?2:3;
                var earlier=past.Where(p=>p.slot>=begin).ToArray();
                if(earlier.Any(p=>p.tag==a.tag))return false;
                if(earlier.Length<unique && earlier.Any(p=>p.Group==a.Group))return false;
                if(earlier.Length>=unique && earlier.Last().Group==a.Group)return false;
            }
            if(past.Count==0)return true;
            var prev=past[past.Count-1];
            if(slot==11 && prev.slot==10)return prev.tag!=a.tag;
            if(slot==13 && prev.slot==12)
                return prev.tag[1]!=a.tag[1] || (prev.pickBeat<=prev.song.beats)!=(a.pickBeat<=a.song.beats);
            return true;
        }
        public static int Choose(MelodyPool[] pools,int slot,List<MelodyMap> past,int recent,int manual,int seed)
        {
            var rng=new System.Random(seed);
            int result=-1;
            bool Visit(int i)
            {
                if(i==pools.Length)return true;
                var pool=pools[i];
                var candidates=Enumerable.Range(0,pool.maps.Length).Where(j=>Compatible(pool.slot,pool.maps[j],past));
                if(i==0 && manual>=0)candidates=candidates.OrderBy(j=>(j+pool.maps.Length-manual)%pool.maps.Length);
                else candidates=candidates.OrderBy(j=>i==0&&j==recent?1:0)
                    .ThenBy(j=>past.Count>0&&pool.maps[j].dependency>0&&pool.maps[j].dependency<past.Last().dependency?1:0)
                    .ThenBy(j=>past.Count(p=>p.song.id[3]==pool.maps[j].song.id[3]))
                    .ThenBy(j=>past.Count>0&&past.Last().song.id[3]==pool.maps[j].song.id[3]?1:0)
                    .ThenBy(j=>past.Skip(Math.Max(0,past.Count-3)).Count(p=>Similar(pool.maps[j],p))).ThenBy(j=>rng.Next());
                foreach(int j in candidates.ToArray())
                {
                    past.Add(pool.maps[j]);
                    bool ok=Visit(i+1);
                    past.RemoveAt(past.Count-1);
                    if(!ok)continue;
                    if(i==0)result=j;
                    return true;
                }
                return false;
            }
            if(pools.Length==0||pools[0].slot!=slot||!Visit(0))throw new InvalidOperationException("关卡库无法排出符合章节要求的路线 "+slot);
            return result;
        }
    }
}
