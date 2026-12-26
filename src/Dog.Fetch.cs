using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace DesktopDog
{
    partial class Dog
    {
        void ThrowNew(Kind k)
        {
            if (hiddenByUser) ToggleHidden();
            if (item != null) { item.Close(); item = null; }
            CancelFetch(false);
            item = new Item(this, k, S);
            Point p = Mouse.Pos;
            item.X = p.X - item.Px / 2.0; item.Y = p.Y - item.Px / 2.0;
            Rectangle wa = Screen.FromPoint(p).WorkingArea;
            double side = (p.X - wa.Left) > (wa.Right - p.X) ? -1 : 1;
            double power = (k == Kind.Frisbee ? 700 : 500) + rnd.Next(500);
            item.VX = side * power * S;
            item.VY = (k == Kind.Frisbee ? -350 : -750) * S;
            item.Render();
            ItemThrown(item);
        }

        public void ItemGrabbed(Item it)
        {
            if (it != item) return;
            caughtInAir = false;
            if (mode == Mode.Ground)
            {
                Clear();
                fetch = Fetch.Ready; fetchClock = 0;
                SetAnim("fetchready");
            }
        }

        public void ItemThrown(Item it)
        {
            if (it != item) return;
            it.OnGround = false; it.IdleSeconds = 0; it.Hidden = false; it.Glued = false;
            if (mode == Mode.Dragged) return;
            Clear();
            fetch = Fetch.Chase; fetchClock = 0; approach = 0;
        }

        void CancelFetch(bool dropHere)
        {
            if (item != null && (item.Glued || item.Hidden))
            {
                item.Glued = false; item.Hidden = false; item.OnGround = false;
                item.X = MouthX - item.Px / 2.0; item.Y = y + 50 * S - item.Px / 2.0; item.VX = 0; item.VY = 0;
            }
            fetch = Fetch.None; caughtInAir = false;
        }

        string ChaseAnim { get { return item.Kind == Kind.Stick ? "stickchase" : item.Kind == Kind.Ball ? "ballchase" : "sprint"; } }
        string CarryAnim { get { return item.Kind == Kind.Stick ? "stickcarry" : item.Kind == Kind.Ball ? "ballcarry" : "trot"; } }

        void UpdateFetch(double dt)
        {
            y = FloorY;
            fetchClock += dt;
            if (item == null) { fetch = Fetch.None; return; }
            switch (fetch)
            {
                case Fetch.Ready:
                    dir = item.CenterX > x + box / 2.0 ? 1 : -1;
                    SetAnim("fetchready");
                    if (!item.Held && fetchClock > 1) { fetch = Fetch.Chase; approach = 0; }
                    break;

                case Fetch.Chase:
                {
                    SetAnim(ChaseAnim);
                    double dogC = x + box / 2.0;
                    if (approach == 0) approach = item.CenterX < dogC ? -1 : 1;
                    else if (approach > 0 && item.CenterX < dogC - 40 * S) approach = -1;
                    else if (approach < 0 && item.CenterX > dogC + 40 * S) approach = 1;
                    dir = approach;
                    double target = Clamp(item.CenterX - (approach < 0 ? 16 : 112) * S);
                    double dx = target - x;
                    if (Math.Sign(dx) != dir && Math.Abs(dx) >= 70 * S)
                    {
                        approach = -approach; dir = approach;
                        target = Clamp(item.CenterX - (approach < 0 ? 16 : 112) * S);
                        dx = target - x;
                    }
                    double speed = 240 * S;
                    bool arrived;
                    if (Math.Sign(dx) != dir && Math.Abs(dx) < 70 * S) arrived = true;
                    else
                    {
                        double step = Math.Min(Math.Abs(dx), speed * dt);
                        x += Math.Sign(dx) * step;
                        arrived = Math.Abs(target - x) < 3 * S;
                    }

                    double itemHeight = FloorY + 50 * S - (item.Y + item.Px / 2.0);
                    if (item.Kind == Kind.Frisbee && !item.OnGround && Math.Abs(item.CenterX - MouthX) < 140 * S && itemHeight > 20 * S && itemHeight < 230 * S)
                    {
                        mode = Mode.Air; SetAnim("frisbee");
                        vx = (item.CenterX - MouthX) * 2 + item.VX * 0.3;
                        vy = -Math.Sqrt(2 * 1800 * S * (itemHeight + 20 * S));
                        return;
                    }
                    if (item.Resting && (Math.Abs(item.CenterX - MouthX) < 18 * S || (arrived && Math.Abs(item.CenterX - MouthX) < 80 * S)))
                    {
                        item.VX = 0;
                        if (item.Kind == Kind.Frisbee) item.Glued = true; else item.Hidden = true;
                        fetch = Fetch.Carry; fetchClock = 0;
                        if (item.Kind == Kind.Stick) { SetAnim("stickpick"); fetchClock = -1.28; }
                    }
                    if (fetchClock > 20) { CancelFetch(true); queue.Enqueue(Act.Play("sniff", 2)); }
                    break;
                }

                case Fetch.Carry:
                {
                    if (fetchClock < 0) break;
                    SetAnim(CarryAnim);
                    double target = CursorTargetX;
                    double dx = target - x;
                    if (Math.Abs(dx) > 8 * S) dir = dx > 0 ? 1 : -1;
                    double step = Math.Min(Math.Abs(dx), 130 * S * dt);
                    x += Math.Sign(dx) * step;
                    if (Math.Abs(dx) < 8 * S)
                    {
                        fetch = Fetch.Drop; fetchClock = 0;
                        dir = Mouse.Pos.X > x + box / 2.0 ? 1 : -1;
                        if (item.Kind == Kind.Stick) SetAnim("stickdrop");
                    }
                    break;
                }

                case Fetch.Drop:
                    if (item.Kind == Kind.Stick && fetchClock < 1.2) break;
                    item.Hidden = false; item.Glued = false; item.OnGround = false;
                    item.X = MouthX - item.Px / 2.0 + dir * 10 * S; item.Y = y + 55 * S - item.Px / 2.0;
                    item.VX = dir * 60 * S; item.VY = 0; item.IdleSeconds = 0;
                    fetch = Fetch.Wait; fetchClock = 0;
                    SetAnim("fetchready");

                    break;

                case Fetch.Wait:
                    SetAnim(fetchClock < 4 ? "fetchready" : "wag");
                    if (fetchClock > 8)
                    {
                        fetch = Fetch.None;
                        queue.Enqueue(Act.Play("sit", 3));
                    }
                    break;
            }
        }
    }
}
