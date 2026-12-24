using System;
using System.Linq;
using UnityEngine;

namespace MusicBox.EditorTests
{
    public static class LogicChecks
    {
        static void Check(bool ok,string name)
        {
            if(!ok)throw new InvalidOperationException("Music Box: "+name);
        }
        [UnityEditor.MenuItem("Tools/Music Box/Check first level")]
        static void RunMenu() => Debug.Log(Run());
        public static string Run()
        {
            var r=Vector2Int.right;var u=Vector2Int.up;
            var l=Vector2Int.left;var d=Vector2Int.down;
            var g=new Vector2Int(3,3);
            ScoreModel Fresh()=>new ScoreModel(new Vector2Int(6,6),Vector2Int.one,g);
            var m=Fresh();m.Append(r);m.Append(u);
            Check(m.WouldWin && m.EchoAt(1)==new Vector2Int(2,3),"right up");
            m.Swap(0,1);
            Check(m.WouldWin && m.EchoAt(1)==new Vector2Int(3,2),"up right");
            m.Insert(1,d);Check(!m.WouldWin && m.Position==new Vector2Int(2,1),"insert");
            m.Replace(1,l); Check(m.Count==3 && m.PlayerAt(1)==m.PlayerAt(2),"replace and bump");
            m.Delete(1); Check(m.WouldWin,"delete");
            m.Clear();Check(m.Count==0 && !m.WouldWin,"reset");
            m.Undo();Check(m.WouldWin,"undo clear");m.Redo();Check(m.Count==0,"redo clear");
            m.Undo();m.Undo();m.Undo();Check(m.Direction(1)==d,"undo chain");
            m.Append(l);Check(!m.CanRedo,"branch");
            m=Fresh(); m.Append(l);m.Append(d);Check(m.Count==2 && m.EchoAt(2)==Vector2Int.one,"blocked");
            m=Fresh();m.Append(r);m.Append(r);m.Append(u);m.Append(u);
            Check(m.Position==g && !m.WouldWin,"only last echo cell wins");
            m=Fresh();for(int i=0;i<10000;i++)m.Append(i%2==0?r:u);
            m.Swap(0,9999);
            Check(m.Direction(0)==u && m.Direction(9999)==r && m.EchoAt(m.Count)==new Vector2Int(6,6),"long swap");
            m.Undo(); Check(m.Direction(0)==r && m.Count==10000,"undo long swap");
            foreach(var wh in new[]{new Vector2Int(1920,1080),new Vector2Int(1280,720),new Vector2Int(640,480),new Vector2Int(960,540)})
            {
                var area=PixelGrid.Viewport(wh.x,wh.y);
                Check(area.center==(Vector2)wh*.5f && Mathf.Abs(area.width/area.height-16f/9)<.001f,"viewport");
            }
            return "PASS - both solutions, edit history, collision, late win, 10000 commands, 4 viewports";
        }
    }
}
