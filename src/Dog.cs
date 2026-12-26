using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using Microsoft.Win32;

namespace DesktopDog
{
    partial class Dog : LayeredForm
    {
        const int FrameMs = 80;
        Dictionary<string, int> feetOf = new Dictionary<string, int>();
        int Feet { get { Frames(anim); int f; return feetOf.TryGetValue(anim, out f) ? f : 114; } }
        public double S = 1;
        double dpiScale = 1;

        static double SizeFactor
        {
            get
            {
                try
                {
                    using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Dog"))
                    {
                        object v = k == null ? null : k.GetValue("Size");
                        if (v != null) return Math.Max(0.25, Math.Min(2, int.Parse(v.ToString()) / 100.0));
                    }
                }
                catch { }
                return 0.75;
            }
            set
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\Dog"))
                    k.SetValue("Size", ((int)Math.Round(value * 100)).ToString());
            }
        }
        int box;
        int canvasW, canvasH, offX, offY;

        string framesDir;
        Dictionary<string, Bitmap[]> frames = new Dictionary<string, Bitmap[]>();
        Bitmap canvas;
        Random rnd = new Random();

        enum Mode { Ground, Air, Dragged }
        Mode mode = Mode.Ground;
        double x, y, vx, vy;
        int dir = -1;
        string anim = "jump";
        int frame;
        double frameClock, actClock;
        Act cur;
        Queue<Act> queue = new Queue<Act>();

        Point pressAt; DateTime pressTime; bool pressed, dragging; Point grabOffset;
        List<KeyValuePair<DateTime, Point>> trail = new List<KeyValuePair<DateTime, Point>>();
        List<DateTime> pets = new List<DateTime>();
        Point lastCursor; DateTime lastCursorMove = DateTime.Now; double cursorSpeed;
        double dodgeCooldown, pounceCooldown = 60;

        public Item item;
        Fetch fetch = Fetch.None;
        bool caughtInAir;
        int approach;
        double fetchClock;

        bool hiddenByUser, hiddenByFullscreen;
        bool sleepingForIdle;
        bool userCommand;
        double topClock, fullscreenClock;

        bool menuOpen;
        DateTime menuOpenedAt;
        ToolStripMenuItem sizeMenu;
        NotifyIcon tray;
        ContextMenuStrip menu;
        Timer timer;
        Stopwatch watch = Stopwatch.StartNew();
        double lastT;

        public Dog(string dir)
        {
            framesDir = dir;
            timer = new Timer();
            timer.Interval = 15;
            timer.Tick += delegate { Tick(); };
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
                dpiScale = Math.Max(1.0, Math.Round(g.DpiX / 96.0 * 2) / 2);
            S = dpiScale * SizeFactor;
            box = (int)Math.Round(128 * S);
            canvasW = box; canvasH = box;
            offX = (canvasW - box) / 2; offY = canvasH - box;
            canvas = new Bitmap(canvasW, canvasH, PixelFormat.Format32bppArgb);
            Cursor = Cursors.Hand;

            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            x = wa.Right - box - 200 * S; y = wa.Bottom - Feet * S; vx = 0; vy = 0;
            mode = Mode.Ground;
            anim = "stand";
            queue.Enqueue(Act.Play("stretch", 1));
            queue.Enqueue(Act.Play("wag", 3));

            BuildMenu();
            ContextMenuStrip = menu;
        }

        void Tick()
        {
            double now = watch.Elapsed.TotalSeconds;
            double dt = Math.Min(0.05, now - lastT);
            lastT = now;

            fullscreenClock -= dt;
            if (fullscreenClock <= 0) { fullscreenClock = 1; CheckFullscreen(); }
            if (hiddenByUser || hiddenByFullscreen) return;

            if (menuOpen)
            {
                if (Mouse.Down && (DateTime.Now - menuOpenedAt).TotalSeconds > 0.3)
                {
                    Point p = Mouse.Pos;
                    bool inside = menu.Bounds.Contains(p) || (sizeMenu != null && sizeMenu.DropDown.Visible && sizeMenu.DropDown.Bounds.Contains(p));
                    if (!inside) menu.Close(ToolStripDropDownCloseReason.AppClicked);
                }
                Render();
                return;
            }

            topClock -= dt;
            if (topClock <= 0) { topClock = 2; KeepOnTop(); if (item != null) item.KeepOnTop(); }

            dodgeCooldown -= dt; pounceCooldown -= dt;

            WatchCursor(dt);

            if (mode == Mode.Dragged) { }
            else if (mode == Mode.Air) UpdateAir(dt);
            else if (fetch != Fetch.None) UpdateFetch(dt);
            else UpdateGround(dt);

            if (item != null)
            {
                item.Update(dt);
                if (item.Glued)
                {
                    item.X = MouthX - item.Px / 2.0; item.Y = y + 50 * S - item.Px / 2.0;
                }
                if (fetch == Fetch.None && !item.Held && item.IdleSeconds > 120) { item.Close(); item = null; }
                else item.Render();
            }

            frameClock += dt * 1000;
            Bitmap[] fr = Frames(anim);
            while (frameClock >= FrameMs) { frameClock -= FrameMs; frame = (frame + 1) % fr.Length; }
            Render();
        }

        void Render()
        {
            Bitmap[] fr = Frames(anim);
            Bitmap b = fr[frame % fr.Length];
            using (Graphics g = Graphics.FromImage(canvas))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                if (dir < 0) g.DrawImage(b, new Rectangle(offX, offY, box, box));
                else
                {
                    g.TranslateTransform(offX + box, offY);
                    g.ScaleTransform(-1, 1);
                    g.DrawImage(b, new Rectangle(0, 0, box, box));
                    g.ResetTransform();
                }
            }
            SetBits(canvas, (int)Math.Round(x) - offX, (int)Math.Round(y) - offY);
        }

        void SetAnim(string a)
        {
            if (anim != a) { anim = a; frame = 0; frameClock = 0; }
        }
    }
}
