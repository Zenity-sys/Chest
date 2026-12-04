using System.Drawing;
using System.Globalization;

namespace Chest
{
    // Same placement rules as the Toolkit clue panel: stay inside the chosen
    // client, sit above that client only, and get out of the way when it is not
    // the window in front.
    internal static class FloatingPanelLayout
    {
        public static Rectangle Place(Rectangle game, Size panel, Point offset, Rectangle desktop)
        {
            Rectangle area = Rectangle.Intersect(game, desktop);
            if (area.Width < 1 || area.Height < 1) area = game;
            int x = game.Left + offset.X;
            int y = game.Top + offset.Y;
            int limitX = area.Right - panel.Width;
            int limitY = area.Bottom - panel.Height;
            if (limitX < area.Left) x = area.Left;
            else x = System.Math.Max(area.Left, System.Math.Min(x, limitX));
            if (limitY < area.Top) y = area.Top;
            else y = System.Math.Max(area.Top, System.Math.Min(y, limitY));
            return new Rectangle(x, y, panel.Width, panel.Height);
        }

        public static bool Shown(bool gameExists, bool minimised, bool gameForeground, bool panelFocused)
        {
            return Shown(gameExists, minimised, gameForeground, panelFocused, false);
        }

        // Settings sits beside the overlay. Opening it must not hide the overlay.
        public static bool Shown(bool gameExists, bool minimised, bool gameForeground, bool panelFocused, bool settingsOpen)
        {
            if (!gameExists || minimised) return false;
            if (settingsOpen) return true;
            return gameForeground || panelFocused;
        }

        public static bool WantTopMost(bool gameExists, bool minimised, bool gameForeground, bool panelForeground)
        {
            if (!gameExists || minimised) return false;
            return gameForeground || panelForeground;
        }
    }

    // RuneScape stack truncation. The number is always rounded down.
    // https://runescape.wiki/w/Stackable_items
    internal static class StackText
    {
        public static string Format(long quantity)
        {
            if (quantity < 0) quantity = 0;
            if (quantity >= 10000000000000000L) return (quantity / 1000000000000000L).ToString(CultureInfo.InvariantCulture) + "Q";
            if (quantity >= 10000000000000L) return (quantity / 1000000000000L).ToString(CultureInfo.InvariantCulture) + "T";
            if (quantity >= 10000000000L) return (quantity / 1000000000L).ToString(CultureInfo.InvariantCulture) + "B";
            if (quantity >= 10000000L) return (quantity / 1000000L).ToString(CultureInfo.InvariantCulture) + "M";
            if (quantity >= 100000L) return (quantity / 1000L).ToString(CultureInfo.InvariantCulture) + "K";
            return quantity.ToString(CultureInfo.InvariantCulture);
        }

        public static Color Ink(long quantity)
        {
            if (quantity >= 10000000000000000L) return Color.FromArgb(255, 128, 0);
            if (quantity >= 10000000000000L) return Color.FromArgb(196, 64, 255);
            if (quantity >= 10000000000L) return Color.FromArgb(80, 160, 255);
            if (quantity >= 10000000L) return Color.FromArgb(0, 255, 0);
            if (quantity >= 100000L) return Color.White;
            return Color.FromArgb(255, 255, 0);
        }
    }
}
