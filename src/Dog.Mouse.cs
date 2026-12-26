using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace DesktopDog
{
    partial class Dog
    {
        void Pet()
        {
            DateTime now = DateTime.Now;
            pets.Add(now);
            pets.RemoveAll(delegate(DateTime t) { return (now - t).TotalSeconds > 2.5; });
            if (mode != Mode.Ground) return;
            if (pets.Count >= 6) { pets.Clear(); CancelFetch(false); Zoomies(true); return; }
            bool wasSleeping = Sleeping;
            Clear(); CancelFetch(false);
            if (wasSleeping)
            {
                queue.Enqueue(Act.Play("wake", 1));
                queue.Enqueue(Act.Play("yawn", 1));
                return;
            }
            dir = Mouse.Pos.X > x + box / 2.0 ? 1 : -1;
            queue.Enqueue(Act.Play("heart", 2));
            queue.Enqueue(Hold("wag", 4, 6));
        }

        void Trick(string anim, double seconds)
        {
            if (mode != Mode.Ground) return;
            Clear(); CancelFetch(false); userCommand = true;
            dir = Mouse.Pos.X > x + box / 2.0 ? 1 : -1;
            Act a = Act.Play(anim, 1); a.Ms = seconds * 1000; a.FaceCursor = true;
            queue.Enqueue(a);
            queue.Enqueue(Hold("wag", 3, 4));
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            pressed = true; dragging = false;
            pressAt = Mouse.Pos; pressTime = DateTime.Now;
            grabOffset = new Point(Mouse.Pos.X - (int)x, Mouse.Pos.Y - (int)y);
            trail.Clear();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!pressed) return;
            Point p = Mouse.Pos;
            if (!dragging && (Math.Abs(p.X - pressAt.X) > 5 || Math.Abs(p.Y - pressAt.Y) > 5))
            {
                dragging = true; mode = Mode.Dragged;
                Clear(); CancelFetch(true);
                SetAnim("happy");
            }
            if (dragging)
            {
                x = p.X - grabOffset.X; y = p.Y - grabOffset.Y;
                trail.Add(new KeyValuePair<DateTime, Point>(DateTime.Now, p));
                if (trail.Count > 6) trail.RemoveAt(0);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || !pressed) return;
            pressed = false;
            if (!dragging) { Pet(); return; }
            dragging = false;
            vx = 0; vy = 0;
            if (trail.Count >= 2)
            {
                KeyValuePair<DateTime, Point> a = trail[0], b = trail[trail.Count - 1];
                double t = Math.Max(0.016, (b.Key - a.Key).TotalSeconds);
                if ((DateTime.Now - b.Key).TotalSeconds < 0.12) { vx = (b.Value.X - a.Value.X) / t; vy = (b.Value.Y - a.Value.Y) / t; }
            }
            double max = 3000 * S;
            vx = Math.Max(-max, Math.Min(max, vx)); vy = Math.Max(-max, Math.Min(max, vy));
            mode = Mode.Air;
        }

        void WatchCursor(double dt)
        {
            Point p = Mouse.Pos;
            double moved = Math.Sqrt(Math.Pow(p.X - lastCursor.X, 2) + Math.Pow(p.Y - lastCursor.Y, 2));
            cursorSpeed = cursorSpeed * 0.8 + (moved / Math.Max(dt, 0.001)) * 0.2;
            if (moved > 0) lastCursorMove = DateTime.Now;
            lastCursor = p;
            if (mode != Mode.Ground || fetch != Fetch.None || pressed || Mouse.Down || userCommand) return;

            bool overDog = p.X > x + 10 * S && p.X < x + box - 10 * S && p.Y > y + 30 * S && p.Y < y + Feet * S;
            double still = (DateTime.Now - lastCursorMove).TotalSeconds;

            if (overDog && still > 1.5 && dodgeCooldown <= 0)
            {
                dodgeCooldown = 6;
                bool wasSleeping = Sleeping;
                Clear();
                double away = p.X > x + box / 2.0 ? -1 : 1;
                if (wasSleeping) queue.Enqueue(Act.Play("wake", 1));
                Act a = Act.Move("trot", 100, Clamp(x + away * (box * 0.9)));

                queue.Enqueue(a);
                queue.Enqueue(Act.Play("sit", 2));
                return;
            }

            double dist = Math.Abs(p.X - (x + box / 2.0));
            double above = FloorAt(p.X) - p.Y;
            if (!Sleeping && cursorSpeed > 2200 * S && dist < 350 * S && pounceCooldown <= 0)
            {
                pounceCooldown = 60 + rnd.Next(60);
                if (rnd.Next(3) != 0) return;
                Clear();
                dir = p.X > x + box / 2.0 ? 1 : -1;
                if (above < 260 * S && rnd.Next(2) == 0)
                {
                    mode = Mode.Air; SetAnim("jump");
                    double tFly = 0.55;
                    vx = Math.Max(-900 * S, Math.Min(900 * S, (p.X - (x + box / 2.0)) / tFly));
                    vy = -Math.Min(1100 * S, Math.Max(500 * S, Math.Sqrt(2 * 1800 * S * Math.Max(40 * S, above - 40 * S))));
                }
                else
                {
                    Act b = Act.Play("bark", 2); b.FaceCursor = true;
                    queue.Enqueue(b);
                }
            }
        }

        void UpdateAir(double dt)
        {
            double g = 1800 * S;
            vy += g * dt;
            x += vx * dt; y += vy * dt;
            if (Math.Abs(vx) > 30 * S) dir = vx > 0 ? 1 : -1;
            if (anim != "frisbee") SetAnim("jump");
            if (x < MinX) { x = MinX; vx = -vx * 0.5; }
            if (x > MaxX) { x = MaxX; vx = -vx * 0.5; }
            Rectangle vs = SystemInformation.VirtualScreen;
            if (y < vs.Top - box) { y = vs.Top - box; if (vy < 0) vy = 0; }

            if (fetch == Fetch.Chase && item != null && !caughtInAir && !item.OnGround && !item.Held
                && Math.Abs(item.CenterX - MouthX) < 45 * S && Math.Abs((item.Y + item.Px / 2.0) - (y + 50 * S)) < 50 * S)
            {
                caughtInAir = true; item.Glued = true;
            }

            if (y >= FloorY && vy > 0)
            {
                double impact = vy;
                y = FloorY; vx = 0; vy = 0; mode = Mode.Ground;
                if (fetch != Fetch.None)
                {
                    if (caughtInAir) { caughtInAir = false; fetch = Fetch.Carry; fetchClock = 0; }
                    return;
                }
                Clear();
                if (impact > 1500 * S)
                {
                    queue.Enqueue(Act.Play("roll", 1));
                    queue.Enqueue(Act.Play("shake", 1));
                    queue.Enqueue(Act.Play("sit", 2));
                }
                else if (impact > 900 * S)
                {
                    queue.Enqueue(Act.Play("shake", 1));
                    queue.Enqueue(Act.Play("happy", 1));
                }
                else
                {
                    queue.Enqueue(Act.Play("shake", 1));
                    queue.Enqueue(Act.Play("wag", 1));
                }
            }
        }
    }
}
