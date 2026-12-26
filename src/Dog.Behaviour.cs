using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace DesktopDog
{
    partial class Dog
    {
        public double FloorAt(double cx)
        {
            Screen sc = Screen.FromPoint(new Point((int)cx, (int)(y + Feet * S)));
            return sc.WorkingArea.Bottom;
        }
        double FloorY { get { return FloorAt(x + box / 2.0) - Feet * S; } }
        Rectangle Bounds2 { get { return Screen.FromPoint(new Point((int)(x + box / 2.0), (int)(y + Feet * S))).WorkingArea; } }
        double MinX { get { return SystemInformation.VirtualScreen.Left - 10 * S; } }
        double MaxX { get { return SystemInformation.VirtualScreen.Right - box + 10 * S; } }
        double MouthX { get { return x + (dir < 0 ? 16 : 112) * S; } }
        double Clamp(double v) { return Math.Max(MinX + 20 * S, Math.Min(MaxX - 20 * S, v)); }
        double CursorTargetX { get { return Clamp(Mouse.Pos.X - box / 2.0); } }

        bool Sleeping { get { return cur != null && (cur.Anim == "sleep" || cur.Anim == "dream" || cur.Anim == "settle" || cur.Anim == "curl"); } }

        void Start(Act a)
        {
            cur = a; actClock = 0;
            SetAnim(a.Anim);

            if (a.FaceCursor) dir = Mouse.Pos.X > x + box / 2.0 ? 1 : -1;
        }

        void Finish()
        {
            Act done = cur; cur = null;
            if (done != null && done.Done != null) done.Done();
        }

        void Clear() { queue.Clear(); cur = null; sleepingForIdle = false; }

        void UpdateGround(double dt)
        {
            y = FloorY;
            if (cur == null)
            {
                if (queue.Count == 0) Decide();
                if (queue.Count > 0) Start(queue.Dequeue());
                else return;
            }
            actClock += dt * 1000;
            Act a = cur;
            if (a.FollowCursor) a.TargetX = CursorTargetX;
            if (!double.IsNaN(a.TargetX))
            {
                double dx = a.TargetX - x;
                if (Math.Abs(dx) > 6 * S) dir = dx > 0 ? 1 : -1;
                double step = a.Speed * S * dt;
                if (Math.Abs(dx) <= step) { x = a.TargetX; Finish(); return; }
                x += Math.Sign(dx) * step;
                if (x < MinX || x > MaxX) { x = Math.Max(MinX, Math.Min(MaxX, x)); Finish(); return; }
            }
            else if (a.Speed > 0)
            {
                x += dir * a.Speed * S * dt;
                if (x < MinX || x > MaxX) { x = Math.Max(MinX, Math.Min(MaxX, x)); dir = -dir; }
            }
            if (a.Until != null && a.Until()) { Finish(); return; }
            if (actClock >= a.Ms) Finish();
        }

        void Decide()
        {
            double idle = Native.UserIdleSeconds();
            int hour = DateTime.Now.Hour;
            bool night = hour >= 23 || hour < 6;

            userCommand = false;
            if (idle > 300) { GoSleep(true); return; }

            int r = rnd.Next(100);
            if (night && r < 55) { GoSleep(false); return; }

            if (r < 12) { Wander(); return; }
            if (r < 40) { GoSleep(false); return; }
            if (r < 41) { Zoomies(false); return; }
            if (r < 43) { RandomTrip(); return; }
            Idle();
        }

        string Pick(params string[] s) { return s[rnd.Next(s.Length)]; }
        double Secs(double a, double b) { return (a + rnd.NextDouble() * (b - a)) * 1000; }
        Act Hold(string anim, double a, double b) { Act x = Act.Play(anim, 1); x.Ms = Secs(a, b); return x; }
        static bool OneShot(string a)
        {
            switch (a) { case "yawn": case "stretch": case "shake": case "roll": case "wake": case "settle": case "highfive":
                case "paw": case "rainshake": case "puddle": case "bow": case "stickdrop": case "treatcatch": return true; }
            return false;
        }

        void Wander()
        {
            string[] gaits = { "walk", "walk", "walk", "walk", "walk", "trot", "trot", "prance", "tiptoe", "sneak" };
            double[] speed = { 45, 45, 45, 45, 45, 75, 75, 65, 30, 28 };
            int i = rnd.Next(gaits.Length);
            Rectangle wa = Bounds2;
            double target = wa.Left + rnd.NextDouble() * Math.Max(1, wa.Width - box);
            if (Math.Abs(target - x) < 150 * S) target = x + (x > wa.Left + wa.Width / 2 ? -1 : 1) * (200 + rnd.Next(300)) * S;
            double maxTrip = speed[i] * S * (3 + rnd.Next(4));
            if (Math.Abs(target - x) > maxTrip) target = x + Math.Sign(target - x) * maxTrip;
            target = Clamp(target);
            Act a = Act.Move(gaits[i], speed[i], target);
            queue.Enqueue(a);
            queue.Enqueue(Hold(Pick("look", "sniff", "sit", "listen", "lie"), 8, 18));
        }

        void Idle()
        {
            string[] all = { "stand", "sit", "sit", "look", "listen", "curious", "sniff", "scratch", "yawn", "stretch", "wag", "bark", "howl",
                             "dig", "roll", "tailchase", "butterfly", "drink", "eatbowl", "shake", "bow", "paw", "lie", "lie", "bellyup",
                             "puddle", "rainshake", "tugrope", "ballpush", "stickhold" };
            string a = all[rnd.Next(all.Length)];
            Act act = Hold(a, 10, 25);
            if (OneShot(a)) act = Act.Play(a, 1 + rnd.Next(2));
            switch (a)
            {
                case "sit": act.Ms = Secs(20, 45); break;
                case "lie": act.Ms = Secs(30, 70); break;
                case "bark": act.Ms = Secs(2.5, 5); act.FaceCursor = true; break;
                case "howl": act.Ms = Secs(3, 5); break;
                case "tailchase": act.Ms = Secs(6, 12); break;
                case "curious": act.FaceCursor = true; break;
                case "bellyup": act.Ms = Secs(12, 25); break;
                case "rainshake": act.Ms = 1280; break;
                case "puddle": act.Ms = 1280; queue.Enqueue(act); queue.Enqueue(Act.Play("shake", 1)); return;
            }
            queue.Enqueue(act);
        }

        void RandomTrip()
        {
            double t = Clamp(x + (rnd.Next(2) == 0 ? -1 : 1) * (150 + rnd.Next(200)) * S);
            queue.Enqueue(Act.Move("leafchase", 110, t));
            queue.Enqueue(Hold("look", 3, 6));
        }

        void Zoomies(bool crazy)
        {
            Clear();
            Rectangle wa = Bounds2;
            int laps = crazy ? 3 : 2 + rnd.Next(2);
            bool left = x > wa.Left + wa.Width / 2;
            queue.Enqueue(Act.Play("happy", 1));
            for (int i = 0; i < laps; i++)
            {
                double target = left ? wa.Left + 30 * S + rnd.Next(80) : wa.Right - box - 30 * S - rnd.Next(80);
                queue.Enqueue(Act.Move("zoomies", 420, Clamp(target)));
                left = !left;
            }
            queue.Enqueue(Hold("lie", 10, 20));
        }

        void GoSleep(bool forIdle)
        {
            if (mode != Mode.Ground) return;
            Clear();
            sleepingForIdle = forIdle;
            queue.Enqueue(Act.Play("yawn", 1));
            queue.Enqueue(Act.Play("settle", 1));
            int naps = forIdle ? 1 : 2 + rnd.Next(3);
            for (int i = 0; i < naps; i++)
            {
                Act s = Hold(rnd.Next(4) == 0 ? "dream" : "sleep", 40, 90);

                if (forIdle) { s.Ms = 1e9; s.Until = delegate { return Native.UserIdleSeconds() < 1.5; }; s.Anim = "sleep"; }
                queue.Enqueue(s);
            }
            queue.Enqueue(Act.Play("wake", 1).Then(delegate { sleepingForIdle = false; }));
            queue.Enqueue(Act.Play("stretch", 1));
        }

        void ComeHere()
        {
            if (mode != Mode.Ground) return;
            Clear(); CancelFetch(false); userCommand = true;
            double t = CursorTargetX;
            string gait = Math.Abs(t - x) > 400 * S ? "sprint" : "run";
            Act a = Act.Move(gait, gait == "sprint" ? 230 : 150, t); a.FollowCursor = true;
            queue.Enqueue(a);
            queue.Enqueue(Act.Play("sit", 3));
            queue.Enqueue(Act.Play("wag", 2));
        }

        void GiveTreat()
        {
            if (mode != Mode.Ground) return;
            Clear(); CancelFetch(false); userCommand = true;
            Act a = Act.Move("trot", 120, CursorTargetX); a.FollowCursor = true;
            queue.Enqueue(a);
            Act w = Act.Play("treatwait", 2); w.FaceCursor = true;
            queue.Enqueue(w);
            queue.Enqueue(Act.Play("treatcatch", 1));
            queue.Enqueue(Act.Play("eat", 2));
            queue.Enqueue(Act.Play("lick", 1));
            queue.Enqueue(Act.Play("wag", 2));
        }
    }
}
