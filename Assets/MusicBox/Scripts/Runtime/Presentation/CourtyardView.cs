using UnityEngine;

namespace MusicBox
{
    public sealed class CourtyardView : MonoBehaviour
    {
        public LevelDefinition level;
        public SharedArt art;
        public SpriteRenderer cat, outline, ghost, shadow, gate, bell, trail, wave;
        public SpriteRenderer[] glints, leaves, stones;
        public SpriteRenderer accentA, accentB;
        public void TintBoard()
        {
            for(int i=0;i<stones.Length;i++)
            {
                var cell=new Vector2Int(1+i%level.size.x,level.size.y-i/level.size.x);
                var main=cell==level.portalA?level.portalB:cell==level.portalB?level.portalA:cell;
                stones[i].color=level.map==null ? level.theme.Tone(main) : level.theme.degreeColors[level.Degree(main)];
            }
            if(accentA && level.portalA!=default)accentA.color=level.theme.degreeColors[level.Degree(level.portalA)];
            if(accentB && level.portalB!=default)accentB.color=level.theme.degreeColors[level.Degree(level.portalB)];
        }
        bool forecastWarp;
        float clock, moveAge = 1, ringAge = 1, chimeAge = 1;
        bool stopped, echo, bump, facingLeft;
        Vector2 from, to, direction;
        Vector2 bellPivot;
        RouteInk ink;
        public SpriteRenderer key, padlock, portalA, portalB, conductor;
        public SpriteRenderer[] obstacles, fragments;
        public Sprite[] baton;
        Vector2 entryCenter, impact;
        float fractureAge=1;
        bool teleport;
        SpriteRenderer forecast;
        public void ShowForecast(ScoreModel score,bool show,int toggle)
        {
            if(!forecast)return;
            forecast.enabled=show && score.Count>0;
            if(level.map!=null && level.conductor!=default)
            {
                bool preview=forecast.enabled && toggle>=0 && score.CutLimit>0;
                var endState=preview?score.Predict(toggle):default;
                var faint=new Color(1,1,1,.32f);
                if(key)key.color=padlock.color=preview&&endState.hasKey?faint:Color.white;
                for(int i=0;i<obstacles.Length;i++)obstacles[i].color=preview&&endState.IsBroken(i)?faint:Color.white;
                if(portalA && portalA.enabled)
                {
                    forecastWarp=preview&&score.PredictWarp(toggle);
                }
            }
            if(!forecast.enabled)return;
            var end=score.Predict(toggle).position;
            var point=PixelGrid.Center(end,level.size);
            bool overlap=end==score.Position;
            forecast.transform.localScale=Vector3.one*(overlap?.5f:1f);
            if(overlap)point+=new Vector2Int(10,-10);
            PixelGrid.Place(forecast.transform,point);
        }
        public void Initialize()
        {
            if(art.forecast)
            {
                forecast=new GameObject("Predicted landing").AddComponent<SpriteRenderer>();
                forecast.transform.SetParent(cat.transform.parent,false);
                forecast.sharedMaterial=cat.sharedMaterial;
                forecast.sprite=art.forecast;
                forecast.sortingOrder=11;
                forecast.enabled=false;
            }
            var target = PixelGrid.Center(level.goal, level.size);
            PixelGrid.Place(gate.transform,target);
            if(level.map!=null && level.number>=15)
            {
                void Set(SpriteRenderer item,Vector2Int cell)
                {
                    item.enabled=cell!=default;
                    if(item.enabled)PixelGrid.Place(item.transform,PixelGrid.Center(cell,level.size));
                }
                Set(portalA,level.portalA);Set(portalB,level.portalB);
                Set(accentA,level.portalA);Set(accentB,level.portalB);
                Set(conductor,level.conductor);Set(key,level.key);
                padlock.enabled=level.key!=default;
                for(int i=0;i<obstacles.Length;i++)Set(obstacles[i],level.stones[i]);
            }
            if(key && level.map!=null && level.key!=default)
            {
                PixelGrid.Place(key.transform,PixelGrid.Center(level.key,level.size));
                PixelGrid.Snap(padlock,(Vector2)target+new Vector2(-4.5f,5.5f));
            }
            bellPivot = (Vector2)target + new Vector2(.5f,-15);
            if(bell)PixelGrid.Snap(bell,bellPivot + Vector2.up * 11.5f);
            for (int i=0; i<stones.Length; i++)
            {
                int col = i%level.size.x, row = i/level.size.x;
                stones[i].sprite = art.tiles[(col*7+row*5+col*row)%art.tiles.Length];
                PixelGrid.Place(stones[i].transform,PixelGrid.Center(new Vector2Int(col+1,level.size.y-row),level.size));
            }
            TintBoard();
            ink = new RouteInk(trail, wave, level.size);
            Jump(level.start);
        }
        public void Refresh(ScoreModel score, int played)
        {
            ink.Draw(score,played);
            var state=played>0?score.EchoState(played):score.PlayerState(score.Count);
            if(key)key.enabled=padlock.enabled=level.key!=default&&!state.hasKey;
            if(conductor)conductor.enabled=level.conductor!=default&&score.CutLimit==0;
            if(obstacles!=null)for(int i=0;i<obstacles.Length;i++)
                obstacles[i].enabled=!state.IsBroken(i);
        }
        public void Rest(Vector2Int position)
        {
            echo=true;teleport=bump=false;
            from=to=PixelGrid.Center(position,level.size);
            moveAge=ringAge=1;
            Tick(0);
        }
        public void Jump(Vector2Int p)
        {
            stopped = echo = bump = facingLeft = teleport = false;
            fractureAge=chimeAge=1;
            moveAge = ringAge = 1f;
            from = to = PixelGrid.Center(p,level.size);
            direction = Vector2.zero;
            Tick(0);
        }
        public void Step(Vector2Int a, BoardState after, Vector2Int d, bool replay)
        {
            var b=after.position;
            teleport=after.entry!=default;
            if(teleport)entryCenter=PixelGrid.Center(after.entry,level.size);
            if(after.broken!=default)
            {
                impact=PixelGrid.Center(after.broken,level.size);
                fractureAge=0;
            }
            from = PixelGrid.Center(a,level.size);
            to = PixelGrid.Center(b,level.size);
            moveAge = 0; echo = replay; stopped = false; bump = a==b;
            direction = new Vector2(d.x,-d.y);
            if (d.x != 0) facingLeft = d.x<0;
            ringAge = bump ? 1f : -.10f;
            if (!bump && b==level.goal) chimeAge=0;
            Tick(0);
        }
        public void Finish(bool won)
        {
            echo = false;
            stopped = won;
            moveAge=1f;
            if (won) chimeAge=0;
            Tick(0);
        }
        public void Tick(float delta)
        {
            clock+=delta; moveAge+=delta; ringAge+=delta; chimeAge+=delta;
            float t=Mathf.Clamp01(moveAge/.16f);
            int frame=Mathf.Min(3,(int)(t*4));
            float hop=Mathf.Sin(Mathf.PI*t);
            Vector2 center=Vector2.Lerp(from,to,Mathf.SmoothStep(0,1,t));
            if(teleport && moveAge<.10f)
                center=Vector2.Lerp(from,entryCenter,Mathf.SmoothStep(0,1,moveAge/.10f));
            else if(teleport)center=to;
            if(conductor && conductor.enabled)conductor.sprite=baton[(int)(clock*5.4f)%baton.Length];
            if(portalA && portalA.enabled)
            {
                float lift=forecastWarp?.7f:teleport?Mathf.Max(0,1-moveAge/.28f):0;
                portalA.transform.localScale=portalB.transform.localScale=Vector3.one*(1+.12f*lift);
                portalA.color=portalB.color=new Color(1,1,1,1-lift*.44f);
            }
            fractureAge+=delta;
            if(fragments!=null)for(int i=0;i<fragments.Length;i++)
            {
                var shard=fragments[i];
                float age=fractureAge/.34f;
                shard.enabled=age<1;
                if(!shard.enabled)continue;
                float dx=(i%2==0?1:-1)*(6+2*i)*(age+.4f);
                float dy=age*age*34-(22+i*3)*age+(i%3-1)*5;
                PixelGrid.Snap(shard,impact+new Vector2(dx,dy));
                shard.color=new Color(1,1,1,1-age);
            }
            if (bump) center+=direction*(3*hop);
            PixelGrid.Place(shadow.transform,center+new Vector2(0,10));
            bool walking=t<1 && !bump;
            int id=Mathf.FloorToInt(clock*3.3f)%4;
            if (id==3) id=1;
            bool vertical=direction.y!=0;
            var walkSet = !vertical ? art.walk : direction.y<0 ? art.up : art.down;
            var edges = !vertical ? art.echoWalk : direction.y<0 ? art.echoUp : art.echoDown;
            cat.sprite = stopped ? art.sit[id] : bump && t<.8f ? art.bump : walking ? walkSet[frame] :
                !echo && clock%4.3f>4.15f ? art.blink : art.idle[id];
            cat.flipX = facingLeft && !(walking && vertical);
            PixelGrid.Place(cat.transform,center + Vector2.down*(walking?2*hop:0));
            outline.enabled=echo;
            outline.sprite = walking ? edges[frame] : art.echoIdle[id];
            outline.flipX=cat.flipX;
            outline.transform.localPosition=cat.transform.localPosition;
            ghost.enabled=echo && !bump && moveAge<.32f;
            if (ghost.enabled)
            {
                ghost.sprite=walkSet[frame];
                ghost.flipX=cat.flipX;
                PixelGrid.Place(ghost.transform,Vector2.Lerp(from,teleport?entryCenter:to,Mathf.Clamp01((moveAge-.09f)/.18f)));
                ghost.color=new Color(1,1,1,.28f*(1f-moveAge/.32f));
            }
            ink.Ripple(to,ringAge);
            float drift=Mathf.Sin(clock*2f)*(1.8f+Mathf.Max(0,1-chimeAge)*7);
            if(bell)bell.transform.localRotation=Quaternion.Euler(0,0,drift);
            if(bell)PixelGrid.Snap(bell,bellPivot+new Vector2(drift*.2f,11.5f));
            var goal=(Vector2)PixelGrid.Center(level.goal,level.size);
            for(int i=0;i<glints.Length;i++)
            {
                var g=glints[i];
                float a=clock*2.6f+i*2.4f;
                g.enabled = i<2 || chimeAge<.72f;
                if (!g.enabled) continue;
                Vector2 offset = i==0 ? new Vector2(-16,-14) : i==1 ? new Vector2(15,7) :
                    new Vector2(Mathf.Cos(i*2.4f),Mathf.Sin(i*2.4f))*(12+14*chimeAge);
                var p=goal+offset;
                p.x=Mathf.Clamp(p.x,215,425); p.y=Mathf.Clamp(p.y,62,273);
                PixelGrid.Snap(g,p);
                g.transform.localScale=Vector3.one*(Mathf.Sin(a)>.4f ? 1f:.55f);
            }
            for (int i=0;i<leaves.Length;i++)
            {
                float u=Mathf.Repeat(clock*.07f+i*.43f,1);
                float x=(i%2==0 ? 115:530)+Mathf.Sin(u*8f+i)*29;
                PixelGrid.Snap(leaves[i],new Vector2(x,36+u*230));
                leaves[i].flipX=Mathf.Sin(u*14+i)>0;
                leaves[i].color=new Color(1,1,1,Mathf.Min(1,Mathf.Min(u,1-u)*9)*.7f);
            }
        }
        void OnDestroy() => ink?.Dispose();
    }
}
