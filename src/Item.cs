using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace DesktopDog
{
    enum Kind { Ball, Stick, Frisbee }
    enum Fetch { None, Ready, Chase, Carry, Drop, Wait }

    class Item : LayeredForm
    {
        public Kind Kind;
        public double X, Y, VX, VY;
        public bool Held, Glued, Hidden, OnGround;
        public double IdleSeconds;
        public int Px;
        Bitmap canvas;
        Dog dog;
        Point grab; List<KeyValuePair<DateTime, Point>> trail = new List<KeyValuePair<DateTime, Point>>();
        double spin;

        public Item(Dog d, Kind k, double scale)
        {
            dog = d; Kind = k;
            Px = (int)(40 * scale);
            canvas = new Bitmap(Px, Px, PixelFormat.Format32bppArgb);
            Cursor = Cursors.Hand;
        }

        void DrawItem()
        {
            using (Bitmap small = new Bitmap(20, 20, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(small))
                {
                    g.Clear(Color.Transparent);
                    g.SmoothingMode = SmoothingMode.None;
                    g.TranslateTransform(10, 10);
                    g.RotateTransform((float)(Kind == Kind.Frisbee ? (OnGround ? 0 : Math.Max(-10, Math.Min(10, VY / 40.0))) : spin));
                    Color ink = Color.FromArgb(255, 58, 38, 28);
                    if (Kind == Kind.Ball)
                    {
                        g.FillEllipse(new SolidBrush(ink), -5, -5, 10, 10);
                        g.FillEllipse(new SolidBrush(Color.FromArgb(255, 0xD7, 0x56, 0x49)), -4, -4, 8, 8);
                        g.FillRectangle(Brushes.White, -2, -3, 2, 2);
                    }
                    else if (Kind == Kind.Stick)
                    {
                        g.FillRectangle(new SolidBrush(ink), -9, -2, 18, 4);
                        g.FillRectangle(new SolidBrush(Color.FromArgb(255, 0x9A, 0x63, 0x34)), -8, -1, 16, 2);
                        g.FillRectangle(new SolidBrush(Color.FromArgb(255, 0x9A, 0x63, 0x34)), 2, -4, 2, 3);
                    }
                    else
                    {
                        g.FillEllipse(new SolidBrush(ink), -8, -3, 16, 6);
                        g.FillEllipse(new SolidBrush(Color.FromArgb(255, 0x3C, 0x8D, 0xD9)), -7, -2, 14, 4);
                        g.FillRectangle(new SolidBrush(Color.FromArgb(255, 0xA8, 0xD4, 0xFF)), -4, -2, 6, 1);
                    }
                }
                using (Graphics g = Graphics.FromImage(canvas))
                {
                    g.Clear(Color.Transparent);
                    g.InterpolationMode = InterpolationMode.NearestNeighbor;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                    g.DrawImage(small, new Rectangle(0, 0, Px, Px));
                }
            }
        }

        public void Render()
        {
            if (Hidden || Glued && Kind != Kind.Frisbee) { if (Visible) Hide(); return; }
            if (!Visible) Show();
            DrawItem();
            SetBits(canvas, (int)X, (int)Y);
        }

        public void Update(double dt)
        {
            if (Held || Glued || Hidden) return;
            double s = dog.S;
            double grav = (Kind == Kind.Frisbee ? 500 : 1700) * s;
            double floor = dog.FloorAt(X + Px / 2.0) - Px * 0.75;
            Rectangle vs = SystemInformation.VirtualScreen;
            if (!OnGround)
            {
                VY += grav * dt;
                if (Kind == Kind.Frisbee) { VX *= Math.Pow(0.75, dt); if (VY > 260 * s) VY = 260 * s; }
                X += VX * dt; Y += VY * dt;
                spin += VX * dt * 1.2;
                if (X < vs.Left) { X = vs.Left; VX = -VX * 0.6; }
                if (X > vs.Right - Px) { X = vs.Right - Px; VX = -VX * 0.6; }
                if (Y >= floor)
                {
                    Y = floor;
                    if (Math.Abs(VY) > 180 * s && Kind == Kind.Ball) { VY = -VY * 0.5; VX *= 0.8; }
                    else { VY = 0; OnGround = true; }
                }
            }
            else
            {
                Y = floor;
                VX *= Math.Pow(Kind == Kind.Ball ? 0.35 : 0.02, dt);
                X += VX * dt; spin += VX * dt * (Kind == Kind.Ball ? 4 : 0);
                if (X < vs.Left) { X = vs.Left; VX = -VX * 0.5; }
                if (X > vs.Right - Px) { X = vs.Right - Px; VX = -VX * 0.5; }
            }
            if (Kind != Kind.Ball && OnGround) spin = 0;
            IdleSeconds += dt;
        }

        public bool Resting { get { return OnGround && Math.Abs(VX) < 25 * dog.S; } }
        public double CenterX { get { return X + Px / 2.0; } }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            Held = true; Glued = false; OnGround = false; IdleSeconds = 0;
            grab = e.Location;
            trail.Clear();
            dog.ItemGrabbed(this);
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!Held) return;
            Point p = Mouse.Pos;
            X = p.X - grab.X; Y = p.Y - grab.Y;
            trail.Add(new KeyValuePair<DateTime, Point>(DateTime.Now, p));
            if (trail.Count > 6) trail.RemoveAt(0);
            Render();
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (!Held) return;
            Held = false;
            double vx = 0, vy = 0;
            if (trail.Count >= 2)
            {
                KeyValuePair<DateTime, Point> a = trail[0], b = trail[trail.Count - 1];
                double t = Math.Max(0.016, (b.Key - a.Key).TotalSeconds);
                vx = (b.Value.X - a.Value.X) / t; vy = (b.Value.Y - a.Value.Y) / t;
            }
            double max = 2600 * dog.S;
            VX = Math.Max(-max, Math.Min(max, vx)); VY = Math.Max(-max, Math.Min(max, vy));
            dog.ItemThrown(this);
        }
    }
}
