using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MusicBox
{
    // Remaps real window coordinates to the exact same native pixels sampled by the display.
    public sealed class ViewRaycaster : GraphicRaycaster
    {
        public PixelDisplay display;
        public override void Raycast(PointerEventData data, List<RaycastResult> results)
        {
            var original=data.position;
            var p=display.ToGame(original);
            if(p.x<0)return;
            data.position=new Vector2(p.x,360-p.y);
            try { base.Raycast(data,results); }
            finally { data.position=original; }
        }
    }
}
