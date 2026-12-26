using System;

namespace DesktopDog
{
    class Act
    {
        public string Anim;
        public double Ms;
        public double Speed;
        public double TargetX = double.NaN;
        public bool FollowCursor;
        public Action Done;
        public Func<bool> Until;
        public bool FaceCursor;

        public static Act Play(string anim, int loops) { Act a = new Act(); a.Anim = anim; a.Ms = loops * 16 * 80; return a; }
        public static Act Move(string anim, double speed, double targetX) { Act a = new Act(); a.Anim = anim; a.Speed = speed; a.TargetX = targetX; a.Ms = 30000; return a; }
        public Act Then(Action d) { Done = d; return this; }
    }
}
