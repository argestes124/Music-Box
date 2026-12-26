using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MusicBox
{
    // Repeated visits share a single raster. Memory used to draw paths is independent of step count.
    sealed class RouteInk : IDisposable
    {
        readonly Texture2D map, pulse;
        readonly Color32[] pixels;
        readonly Vector2Int size;
        readonly SpriteRenderer trail, wave;
        readonly Color32 black=new Color32(13,13,13,255), gray=new Color32(50,50,50,255);
        public RouteInk(SpriteRenderer trail, SpriteRenderer wave, Vector2Int size)
        {
            this.trail=trail; this.wave=wave; this.size=size;
            map=Texture(216); pulse=Texture(36); pixels=new Color32[216*216];
            trail.sprite=Make(map); wave.sprite=Make(pulse);
            var ring=new Color32[36*36];
            for(int y=0;y<36;y++) for(int x=0;x<36;x++)
                if(x==0 || y==0 || x==35 || y==35) ring[y*36+x]=gray;
            pulse.SetPixels32(ring); pulse.Apply();
        }
        static Texture2D Texture(int w) => new Texture2D(w,w,TextureFormat.RGBA32,false)
            {filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        static Sprite Make(Texture2D t) => Sprite.Create(t,new Rect(0,0,t.width,t.height),
            new Vector2(.5f,.5f),PixelGrid.Ppu,0,SpriteMeshType.FullRect);
        void Dab(Vector2Int p,Color32 c)
        {
            int i=(p.y*216)+p.x;
            pixels[i]=pixels[i+1]=pixels[i+216]=pixels[i+217]=c;
        }
        Vector2Int Local(Vector2Int cell) => PixelGrid.Center(cell,size) * new Vector2Int(1,-1) + new Vector2Int(-213,275);
        // The print is a 16px stamp centered on the tile, including the half-pixel pivot.
        // Mark the cells that the cat leaves. Its current tile stays clear beneath the actor.
        static readonly string[] paw={
            "................",
            "....##....##....",
            "...####..####...",
            "...####..####...",
            "....##....##....",
            ".##..........##.",
            "####..####..####",
            "####.######.####",
            ".##.########.##.",
            "....########....",
            "...##########...",
            "..############..",
            "..############..",
            "..#####..#####..",
            "...###....###...",
            "................"
        };
        readonly Color32 mist=new Color32(148,148,148,255), echoBlue=new Color32(44,116,200,255);
        // One bit per side. Repeated visits cost no additional draw memory.
        readonly byte[] playerInk=new byte[36], echoInk=new byte[36];
        readonly int[] jumps=new int[36];
        readonly bool[] echoJumps=new bool[36];
        static readonly Vector2Int[] dirs={Vector2Int.up,Vector2Int.right,Vector2Int.down,Vector2Int.left};
        static int Index(Vector2Int p)=>(p.y-1)*6+p.x-1;
        static Vector2Int Cell(int i)=>new Vector2Int(i%6+1,i/6+1);
        void Trace(Vector2Int from,BoardState after,bool replay)
        {
            var end=after.entry==default ? after.position : after.entry;
            if(from==end)return; // Rest, collision or blocked exit.
            int d=Array.IndexOf(dirs,end-from);
            if(d<0)return;
            var layer=replay?echoInk:playerInk;
            layer[Index(from)]|=(byte)((1<<d)|16);
            layer[Index(end)]|=(byte)(1<<((d+2)%4));
            if(after.entry!=default)
            {
                int entrance=Index(end), exit=Index(after.position);
                jumps[entrance]=1+exit;
                if(replay)echoJumps[entrance]=echoJumps[exit]=true;
            }
        }
        void Print(Vector2Int center,bool dark,bool both)
        {
            for(int row=0;row<16;row++)for(int col=0;col<16;col++)
                if(paw[row][col]=='#')
                    pixels[(center.y+8-row)*216+center.x-7+col]=dark?gray:echoBlue;
            if(!both)return;
            // A dashed outer ring preserves the echo even when a footprint is shared.
            for(int j=0;j<64;j++)
            {
                if(j%8>=4)continue;
                float angle=j*Mathf.PI/32f;
                Dab(center+Vector2Int.RoundToInt(new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*11f),echoBlue);
            }
        }
        void Repaint(Vector2Int current)
        {
            Array.Clear(pixels,0,pixels.Length);
            for(int i=0;i<36;i++)
            {
                var p=Local(Cell(i));
                if(jumps[i]>0)
                {
                    var b=Local(Cell(jumps[i]-1));
                    int len=Mathf.CeilToInt((b-p).magnitude);
                    for(int t=13;t<len-12;t++)
                        if(t%8<3)Dab(Vector2Int.RoundToInt(Vector2.Lerp(p,b,(float)t/len)),echoJumps[i]?echoBlue:mist);
                }
                for(int d=0;d<4;d++)
                {
                    bool solid=(playerInk[i]&(1<<d))!=0;
                    bool dashed=(echoInk[i]&(1<<d))!=0;
                    if(!solid&&!dashed)continue;
                    var v=dirs[d];
                    var offset=solid&&dashed ? new Vector2Int(Math.Abs(v.y),Math.Abs(v.x))*3 : default;
                    for(int k=10;k<=18;k++)
                    {
                        if(solid)Dab(p+v*k,gray);
                        if(dashed && (k-10)%6<3)Dab(p+v*k+offset,echoBlue);
                    }
                }
            }
            for(int i=0;i<36;i++)
            {
                bool a=(playerInk[i]&16)!=0, b=(echoInk[i]&16)!=0;
                if((a||b) && Cell(i)!=current)Print(Local(Cell(i)),a,a&&b);
            }
            map.SetPixels32(pixels);map.Apply(false);
        }
        int players, beats;
        public void Draw(ScoreModel score,int played)
        {
            bool extend=played>=0 && ((players+1==score.Count && beats==0 && played==0) ||
                (players==score.Count && beats+1==played));
            played=Mathf.Max(0,played);
            if(!extend)
            {
                Array.Clear(playerInk,0,36);Array.Clear(echoInk,0,36);Array.Clear(jumps,0,36);
                Array.Clear(echoJumps,0,36);
                players=beats=0;
            }
            for(int i=players;i<score.Count;i++)Trace(score.PlayerAt(i),score.PlayerState(i+1),false);
            for(int i=beats;i<played;i++)Trace(score.EchoAt(i),score.EchoState(i+1),true);
            players=score.Count;beats=played;
            Repaint(played>0?score.EchoAt(played):score.Position);
        }
        public void Ripple(Vector2 p,float age)
        {
            wave.enabled=age>=0 && age<.23f;
            if(!wave.enabled)return;
            PixelGrid.Place(wave.transform,p);
            wave.color=new Color(1,1,1,.65f*(1f-age/.23f));
            wave.transform.localScale=Vector3.one*(.54f+age*1.9f);
        }
        public void Dispose()
        {
            if (trail) Object.Destroy(trail.sprite);
            if (wave) Object.Destroy(wave.sprite);
            Object.Destroy(map);Object.Destroy(pulse);
        }
    }
}
