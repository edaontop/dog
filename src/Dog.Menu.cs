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
    partial class Dog
    {
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            uint ctrlAlt = 0x2 | 0x1 | 0x4000;
            Native.RegisterHotKey(Handle, 1, ctrlAlt, (uint)Keys.B);
            Native.RegisterHotKey(Handle, 2, ctrlAlt, (uint)Keys.K);
            Native.RegisterHotKey(Handle, 3, ctrlAlt, (uint)Keys.F);
            Native.RegisterHotKey(Handle, 4, ctrlAlt, (uint)Keys.P);
            Native.RegisterHotKey(Handle, 5, ctrlAlt, (uint)Keys.H);
            Native.RegisterHotKey(Handle, 6, ctrlAlt, (uint)Keys.J);
            timer.Start();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x312)
            {
                switch (m.WParam.ToInt32())
                {
                    case 1: ThrowNew(Kind.Ball); break;
                    case 2: ThrowNew(Kind.Stick); break;
                    case 3: ThrowNew(Kind.Frisbee); break;
                    case 4: GiveTreat(); break;
                    case 5: ToggleHidden(); break;
                    case 6: ComeHere(); break;
                }
                return;
            }
            base.WndProc(ref m);
        }

        void BuildMenu()
        {
            menu = new ContextMenuStrip();
            menu.Opening += delegate { menuOpen = true; menuOpenedAt = DateTime.Now; };
            menu.Closed += delegate { menuOpen = false; };
            menu.Items.Add("Throw ball   Ctrl+Alt+B", null, delegate { ThrowNew(Kind.Ball); });
            menu.Items.Add("Throw stick   Ctrl+Alt+K", null, delegate { ThrowNew(Kind.Stick); });
            menu.Items.Add("Throw frisbee   Ctrl+Alt+F", null, delegate { ThrowNew(Kind.Frisbee); });
            menu.Items.Add("Give treat   Ctrl+Alt+P", null, delegate { GiveTreat(); });
            menu.Items.Add("Come here   Ctrl+Alt+J", null, delegate { ComeHere(); });
            menu.Items.Add("Go to sleep", null, delegate { GoSleep(false); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Hide / show   Ctrl+Alt+H", null, delegate { ToggleHidden(); });
            ToolStripMenuItem auto = new ToolStripMenuItem("Start with Windows");
            auto.Checked = AutoStart;
            auto.Click += delegate
            {
                AutoStart = !AutoStart; auto.Checked = AutoStart;
            };
            menu.Items.Add(auto);
            ToolStripMenuItem size = new ToolStripMenuItem("Size");
            sizeMenu = size;
            double cur = SizeFactor;
            string[] names = { "Small", "Medium", "Large" };
            double[] facts = { 0.5, 0.75, 1.0 };
            for (int i = 0; i < 3; i++)
            {
                double f = facts[i];
                ToolStripMenuItem it = new ToolStripMenuItem(names[i]);
                it.Checked = Math.Abs(cur - f) < 0.01;
                it.Click += delegate { if (Math.Abs(SizeFactor - f) > 0.01) { SizeFactor = f; Restart(); } };
                size.DropDownItems.Add(it);
            }
            menu.Items.Add(size);
            menu.Items.Add("Help", null, delegate { ShowHelp(); });
            menu.Items.Add("Quit", null, delegate { Quit(); });

            tray = new NotifyIcon();
            tray.Text = "Dog";
            tray.ContextMenuStrip = menu;
            tray.DoubleClick += delegate { if (hiddenByUser) ToggleHidden(); else ComeHere(); };
            try
            {
                Bitmap sit = Frames("sit")[0];
                using (Bitmap ico = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(ico))
                    {
                        g.InterpolationMode = InterpolationMode.NearestNeighbor;
                        g.DrawImage(sit, new Rectangle(0, 0, 32, 32), new Rectangle(8, 16, 112, 112), GraphicsUnit.Pixel);
                    }
                    tray.Icon = Icon.FromHandle(ico.GetHicon());
                }
            }
            catch { tray.Icon = SystemIcons.Application; }
            tray.Visible = true;
        }

        static string ExePath { get { return Application.ExecutablePath; } }
        static bool AutoStart
        {
            get
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
                    return k != null && k.GetValue("Dog") != null;
            }
            set
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
                {
                    if (value) k.SetValue("Dog", "\"" + ExePath + "\"");
                    else k.DeleteValue("Dog", false);
                }
            }
        }

        void ShowHelp()
        {
            MessageBox.Show(
                "Click the dog to pet him.\n" +
                "Drag him with the mouse and let go to throw him.\n" +
                "Right-click the dog or the tray icon for the menu.\n\n" +
                "Ctrl+Alt+B  throw ball\nCtrl+Alt+K  throw stick\nCtrl+Alt+F  throw frisbee\n" +
                "Ctrl+Alt+P  give treat\nCtrl+Alt+J  come here\nCtrl+Alt+H  hide / show\n\n" +
                "You can pick up a toy with the mouse and throw it again. The dog brings it back to the cursor.\n" +
                "He falls asleep when you're away and hides while a game or video is full screen.",
                "Dog");
        }

        void Quit()
        {
            timer.Stop();
            tray.Visible = false;
            if (item != null) item.Close();
            Application.Exit();
        }

        void Restart()
        {
            timer.Stop();
            tray.Visible = false;
            if (item != null) item.Close();
            Process.Start(ExePath);
            Application.Exit();
        }

        void ToggleHidden()
        {
            hiddenByUser = !hiddenByUser;
            UpdateVisibility();
        }

        void UpdateVisibility()
        {
            bool show = !hiddenByUser && !hiddenByFullscreen;
            if (show && !Visible) Show();
            if (!show && Visible) Hide();
            if (item != null)
            {
                if (!show && item.Visible) item.Hide();
            }
        }

        void CheckFullscreen()
        {
            bool full = false;
            try
            {
                IntPtr fg = Native.GetForegroundWindow();
                if (fg != IntPtr.Zero && fg != Handle && (item == null || fg != item.Handle))
                {
                    System.Text.StringBuilder cls = new System.Text.StringBuilder(64);
                    Native.GetClassName(fg, cls, 64);
                    string c = cls.ToString();
                    if (c != "WorkerW" && c != "Progman" && c != "Shell_TrayWnd")
                    {
                        Native.RECT r;
                        if (Native.GetWindowRect(fg, out r))
                        {
                            Rectangle sb = Screen.FromHandle(fg).Bounds;
                            full = r.Left <= sb.Left && r.Top <= sb.Top && r.Right >= sb.Right && r.Bottom >= sb.Bottom;
                        }
                    }
                }
            }
            catch { }
            if (full != hiddenByFullscreen) { hiddenByFullscreen = full; UpdateVisibility(); }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            for (int i = 1; i <= 6; i++) Native.UnregisterHotKey(Handle, i);
            if (tray != null) tray.Visible = false;
            base.OnFormClosed(e);
        }
    }
}
