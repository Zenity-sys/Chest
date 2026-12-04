using System;

namespace Chest
{
    // Hand-written notes for players. Shown once when this version is newer
    // than the one they last dismissed. Same rule as Toolkit: a blank
    // last-seen version counts as older, so the first launch shows the notes.
    internal static class ReleaseNotes
    {
        internal static bool IsNewer(string seen, string current)
        {
            Version now, last;
            if (!TryParse(current, out now)) return false;
            if (!TryParse(seen, out last)) return true;
            return now > last;
        }

        static bool TryParse(string text, out Version version)
        {
            version = null;
            if (string.IsNullOrEmpty(text)) return false;
            string value = text.Trim();
            if (value.StartsWith("v") || value.StartsWith("V")) value = value.Substring(1);
            string[] parts = value.Split('.');
            if (parts.Length < 2) return false;
            int major, minor, patch = 0;
            if (!int.TryParse(parts[0], out major) || !int.TryParse(parts[1], out minor)) return false;
            if (parts.Length >= 3 && !int.TryParse(parts[2], out patch)) return false;
            version = new Version(major, minor, patch);
            return true;
        }

        internal static string Text()
        {
            return "v0.6.10\r\n"
                + "Clues are detected instantly again, even when spam opening.\r\n"
                + "\r\n"
                + "v0.6.9\r\n"
                + "Each clue now counts once. Hovering an item, alt-tabbing, or the reward window still loading no longer counts it twice.\r\n"
                + "\r\n"
                + "Reopening Chest starts a fresh blank session. Your history and lifetime totals are kept.\r\n"
                + "\r\n"
                + "Icons no longer have square backgrounds, and fewer items get the wrong name.\r\n"
                + "\r\n"
                + "Coin stacks use RuneScape colours: yellow under 100K, white K from 100K, and green M from 10M.";
        }
    }
}
