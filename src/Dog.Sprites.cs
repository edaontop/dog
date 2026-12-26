using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace DesktopDog
{
    partial class Dog
    {
        Bitmap[] Frames(string name)
        {
            Bitmap[] arr;
            if (frames.TryGetValue(name, out arr)) return arr;
            string strip = Path.Combine(Path.Combine(framesDir, "Sprites"), name + ".png");
            List<Bitmap> list = new List<Bitmap>();
            if (File.Exists(strip))
            {
                int feet = 0;
                using (Bitmap all = new Bitmap(strip))
                {
                    int h = all.Height, n = Math.Max(1, all.Width / h);
                    for (int i = 0; i < n; i++)
                    {
                        Bitmap c = new Bitmap(128, 128, PixelFormat.Format32bppArgb);
                        using (Graphics g = Graphics.FromImage(c))
                        {
                            g.InterpolationMode = InterpolationMode.NearestNeighbor;
                            g.PixelOffsetMode = PixelOffsetMode.Half;
                            g.DrawImage(all, new Rectangle(0, 0, 128, 128), new Rectangle(i * h, 0, h, h), GraphicsUnit.Pixel);
                        }
                        feet = Math.Max(feet, FeetRow(c));
                        list.Add(c);
                    }
                }
                feetOf[name] = feet > 0 ? feet + 1 : 114;
            }
            if (list.Count == 0 && name != "stand") arr = Frames("stand");
            else arr = list.ToArray();
            frames[name] = arr;
            return arr;
        }

        static bool Water(int p)
        {
            int r = (p >> 16) & 255, b = p & 255;
            return b >= r - 5 && b > 150;
        }

        static int FeetRow(Bitmap c)
        {
            for (int y = c.Height - 1; y >= 0; y--)
                for (int x = 0; x < c.Width; x++)
                {
                    int p = c.GetPixel(x, y).ToArgb();
                    if (((p >> 24) & 255) > 0 && !Water(p)) return y;
                }
            return 0;
        }
    }
}
