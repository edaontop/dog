using System.Drawing;
using System.Windows.Forms;

namespace DesktopDog
{
    static class Mouse
    {
        public static Point Pos { get { return Cursor.Position; } }
        public static bool Down { get { return Control.MouseButtons != MouseButtons.None; } }
    }
}
