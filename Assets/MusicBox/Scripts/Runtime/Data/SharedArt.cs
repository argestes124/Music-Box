using System;
using UnityEngine;

namespace MusicBox
{
    [CreateAssetMenu(menuName = "Music Box/Shared Art")]
    public sealed class SharedArt : ScriptableObject
    {
        public Sprite[] tiles;
        public Sprite[] idle, walk, up, down, sit;
        public Sprite forecast;
        public Sprite blink, bump, shadow, star;
        public Sprite[] echoWalk, echoUp, echoDown, echoIdle;
        public Sprite[] smallDigits, pageDigits, titleDigits, directions;
        public Sprite[] stepBackground;
        public Sprite[] menu;
        public Sprite musicOn, musicOff, play, pause, replayLabel, pauseLabel, resumeLabel;
        public Sprite[] notices;
    }
}
