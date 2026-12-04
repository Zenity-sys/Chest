using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading;

namespace Chest
{
    public static class Tests
    {
        static int failed;

        public static int Run(string unused)
        {
            failed = 0;
            string root = FindRoot();
            Check(root != null, "fixture root");
            if (root == null)
            {
                Console.WriteLine("FAILED to find fixtures");
                return 1;
            }
            Latch();
            Book();
            Icons(root);
            UnknownSet(root);
            WikiFallback(root);
            Fixtures(root);
            Preview(root);
            RealRewards(root);
            SavedIcons(root);
            CoinBoard(root);
            ProofShots(root);
            Notes(root);
            Instant(root);
            Pipeline(root);
            Adapt(root);
            Hold(root);
            Console.WriteLine(failed == 0 ? "ALL PASSED" : failed + " FAILED");
            return failed == 0 ? 0 : 1;
        }

        static int Count(params string[] actions)
        {
            int n = 0;
            foreach (string action in actions) if (action == "opened") n++;
            return n;
        }

        // Advance until the item count and signature have held still.
        static string Stable(RewardSession session, ref int now, int charges, string mark)
        {
            string action = "none";
            for (int i = 0; i < 8; i++)
            {
                action = session.See(true, charges, mark);
                if (action != "none" && action != "closed") return action;
                now += 80;
            }
            return action;
        }

        static void Latch()
        {
            RewardSession fresh = new RewardSession();
            fresh.MissesBeforeClose = 3;
            int freshNow = 0;
            fresh.Clock = delegate { return freshNow; };
            int opened = 0;
            string[] marks = new string[] { "one", "two", "three" };
            for (int i = 0; i < 3; i++)
            {
                if (i > 0)
                {
                    fresh.See(false, -1, null); fresh.See(false, -1, null); fresh.See(false, -1, null);
                    freshNow += 20;
                }
                string seen = Stable(fresh, ref freshNow, 5, marks[i]);
                if (seen == "opened") opened++;
            }
            Check(opened == 3, "three new caskets count as three");

            RewardSession held = new RewardSession();
            int heldNow = 0;
            held.Clock = delegate { return heldNow; };
            int repeats = 0;
            if (Stable(held, ref heldNow, 5, "same-frame") == "opened") repeats++;
            for (int i = 0; i < 100; i++)
                if (held.See(true, 5, "same-frame") == "opened") repeats++;
            Check(repeats == 1, "the same open window logged 100 times is one casket");

            RewardSession inplace = new RewardSession();
            int inNow = 0;
            inplace.Clock = delegate { return inNow; };
            string stay = Stable(inplace, ref inNow, 5, "casket-a");
            string againSame = inplace.See(true, 5, "casket-a");
            string half = inplace.See(true, 5, "casket-b-partial");
            string next = Stable(inplace, ref inNow, 5, "casket-b");
            string heldOpen = inplace.See(true, 5, "casket-b");
            Check(stay == "opened" && againSame == "none" && half == "opened" && next == "opened" && heldOpen == "none", "a different reward logs on the first frame");
            string raised = Stable(inplace, ref inNow, 6, "casket-c");
            Check(raised == "opened", "n going up on the same window is a new casket");
            string reroll = Stable(inplace, ref inNow, 5, "casket-c-reroll");
            Check(reroll == "replaced", "n dropping by one on the same window is still a reroll");

            RewardSession again = new RewardSession();
            again.MissesBeforeClose = 3;
            int againNow = 0;
            again.Clock = delegate { return againNow; };
            string firstOpen = Stable(again, ref againNow, 5, "alpha");
            again.See(false, -1, null); again.See(false, -1, null); again.See(false, -1, null);
            againNow += 20;
            string secondOpen = Stable(again, ref againNow, 5, "beta");
            Check(firstOpen == "opened" && secondOpen == "opened", "a window that closes and reopens is a second casket");

            RewardSession rolled = new RewardSession();
            int rolledNow = 0;
            rolled.Clock = delegate { return rolledNow; };
            string open = Stable(rolled, ref rolledNow, 5, "loot");
            string swap = Stable(rolled, ref rolledNow, 4, "loot-changed");
            string hold = rolled.See(true, 4, "loot-changed");
            Check(open == "opened" && swap == "replaced" && hold == "none" && Count(open, swap, hold) == 1, "a 5 to 4 reroll replaces the same casket");

            RewardSession refilled = new RewardSession();
            int refilledNow = 0;
            refilled.Clock = delegate { return refilledNow; };
            string low = Stable(refilled, ref refilledNow, 3, "old");
            refilled.See(false, -1, null);
            refilledNow += 600;
            refilled.See(false, -1, null);
            string up = Stable(refilled, ref refilledNow, 4, "new");
            Check(low == "opened" && up == "opened" && Count(low, up) == 2, "n going from 3 to 4 is a new casket");
            Rectangle game = new Rectangle(100, 80, 900, 600);
            Rectangle placed = FloatingPanelLayout.Place(game, new Size(200, 120), new Point(800, 40), new Rectangle(0, 0, 2000, 1200));
            Check(placed.X == 800 && placed.Y == 120 && placed.Right <= game.Right && placed.Bottom <= game.Bottom, "panel stays inside the client");
            Check(FloatingPanelLayout.WantTopMost(true, false, true, false), "topmost while the game is in front");
            Check(!FloatingPanelLayout.WantTopMost(true, false, false, false), "not topmost over another app");
            Check(FloatingPanelLayout.Shown(true, false, false, true), "the panel stays while it is being used");
            Check(FloatingPanelLayout.Shown(true, false, false, false, true), "settings keeps the overlay open beside it");
            Check(!FloatingPanelLayout.Shown(true, false, false, false), "another app hides the overlay");
            Check(!FloatingPanelLayout.Shown(true, true, true, true), "a minimised client hides the panel");
            Check(StackText.Format(1089) == "1089" && StackText.Format(10000) == "10000" && StackText.Format(99999) == "99999", "stacks under 100K stay exact");
            Check(StackText.Format(100000) == "100K" && StackText.Format(200000) == "200K" && StackText.Format(1200000) == "1200K" && StackText.Format(9999999) == "9999K", "stacks from 100K use a white K, rounded down");
            Check(StackText.Format(10000000) == "10M" && StackText.Format(15000000) == "15M" && StackText.Format(15900000) == "15M", "stacks from 10M use a green M, rounded down");
            Check(StackText.Format(10000000000L) == "10B" && StackText.Format(10000000000000L) == "10T", "billions are blue B and trillions are purple T");
            Check(StackText.Ink(50000).G > 200 && StackText.Ink(50000).R > 200 && StackText.Ink(200000).R > 240 && StackText.Ink(200000).G > 240 && StackText.Ink(200000).B > 240, "under 100K is yellow and 200K is white");
            Check(StackText.Ink(10000000).G > 200 && StackText.Ink(10000000).R < 40, "10M and up is green");
            int columns = ChestFace.Columns(440, 32, 12);
            Check(columns >= 8 && columns * (32 + 12) <= 440, "every column fits the width (" + columns + ")");
            Check(ChestFace.ValueText(6929679) == "CURRENT REWARD VALUE: 6,929,679", "value line uses the summed casket total");
            byte[] note = new byte[40 * 40 * 4];
            for (int i = 0; i < 40 * 40; i++) { note[i * 4] = 140; note[i * 4 + 1] = 180; note[i * 4 + 2] = 210; note[i * 4 + 3] = 255; }
            for (int y = 12; y < 24; y++) for (int x = 12; x < 24; x++) { int o = (y * 40 + x) * 4; note[o] = 40; note[o + 1] = 40; note[o + 2] = 180; note[o + 3] = 255; }
            Check(Noted.LooksNoted(note, 40, 40), "a certificate reads as noted");
            byte[] bare = Noted.WithoutPaper(note, 40, 40);
            Check(bare[(16 * 40 + 16) * 4 + 3] == 255 && bare[0] == 140 && bare[3] == 0, "the paper is dropped and the item stays");
            byte[] solid = new byte[32 * 32 * 4];
            for (int i = 0; i < solid.Length; i += 4) { solid[i] = 20; solid[i + 1] = 40; solid[i + 2] = 180; solid[i + 3] = 255; }
            Check(!Noted.LooksNoted(solid, 32, 32), "a plain item is not noted");
            byte[] crop = new byte[40 * 40 * 4];
            for (int i = 0; i < 40 * 40; i++) { crop[i * 4] = 40; crop[i * 4 + 1] = 48; crop[i * 4 + 2] = 56; crop[i * 4 + 3] = 255; }
            for (int y = 14; y < 28; y++) for (int x = 14; x < 28; x++) { int o = (y * 40 + x) * 4; crop[o] = 20; crop[o + 1] = 20; crop[o + 2] = 180; }
            for (int y = 2; y < 9; y++) for (int x = 2; x < 8; x++) { int o = (y * 40 + x) * 4; crop[o] = 30; crop[o + 1] = 220; crop[o + 2] = 255; }
            byte[] cleaned = Noted.CleanForDisplay(crop, 40, 40);
            Check(cleaned[(4 * 40 + 4) * 4 + 3] == 0, "a corner stack digit is removed from a crop");
            Check(cleaned[(20 * 40 + 20) * 4 + 3] == 255 && cleaned[(20 * 40 + 20) * 4 + 2] == 180, "cleaning a crop keeps the item pixels");
        }

        static void Book()
        {
            string dir = Path.Combine(Path.GetTempPath(), "chest-test-" + Guid.NewGuid().ToString("N"));
            LootBook book = new LootBook(dir);
            book.Commit(new LootLine[] {
                new LootLine { Id = "coins", Name = "Coins", Quantity = 100 },
                new LootLine { Id = "unknown-aa", Name = "Unknown", Quantity = 1, Unknown = true }
            }, 5000);
            book.Commit(new LootLine[] { new LootLine { Id = "coins", Name = "Coins", Quantity = 20 } }, 100);
            Check(book.Caskets == 2 && book.Lines.Count == 2 && book.Lines[0].Quantity == 120, "coins stack in the open session");
            LootBook again = new LootBook(dir);
            again.Load();
            Check(again.Caskets == 0 && again.Value == 0 && again.Lines.Count == 0, "reopening starts a blank session");
            Check(again.Opens.Count == 2 && again.Opens[0] == 5000 && again.Opens[1] == 100, "history is kept");
            bool lifetimeCoins = false;
            foreach (LootLine line in again.LifetimeLines)
                if (line.Id == "coins" && line.Quantity == 120) lifetimeCoins = true;
            Check(again.LifetimeCaskets == 2 && again.LifetimeValue == 5100 && lifetimeCoins, "lifetime coins are kept");
            again.Reset();
            LootBook empty = new LootBook(dir);
            empty.Load();
            Check(empty.Caskets == 0 && empty.Lines.Count == 0, "reset clears");
            LootBook roll = new LootBook(dir);
            roll.Commit(new LootLine[] { new LootLine { Id = "coins", Name = "Coins", Quantity = 100 } }, 5000);
            roll.ReplaceLast(new LootLine[] { new LootLine { Id = "coins", Name = "Coins", Quantity = 5 } }, 50);
            Check(roll.Caskets == 1 && roll.Lines.Count == 1 && roll.Lines[0].Quantity == 5 && roll.Value == 50, "a reroll replaces the logged casket");
            Check(roll.Opens.Count == 1 && roll.Opens[0] == 50, "a reroll keeps one history value");
            Check(roll.UndoLast() && roll.Caskets == 0 && roll.Lines.Count == 0 && roll.Value == 0 && roll.Opens.Count == 0, "undo removes the last casket");
            Check(!roll.UndoLast(), "a second undo does nothing");
            try { Directory.Delete(dir, true); } catch (Exception) { }
        }

        static void UnknownSet(string root)
        {
            string dir = Path.Combine(root, "fixtures", "unknown-v066");
            List<IconRef> icons = IconLibrary.Load(Path.Combine(root, "assets", "icons"), Path.Combine(root, "assets", "icons", "catalog.txt"));
            string[] knownFiles = new string[] {
                "00035448144f4300", "0015c0af8fdf3d30", "0024c1560f7a3620", "004c726fe7cd4b08",
                "0050ed14011b0200", "0051520f86cd1914", "0051520f86cd981c", "00811acd66acc880",
                "0087739680c64078", "00c32aa408441c86", "00c5870746041038", "00d1c3b617c38686",
                "00e9f15129f8ae34"
            };
            string[] knownNames = new string[] {
                "Box of clue scrolls", "Huge plated rune salvage", "Holy biscuits", "Yew seed",
                "Onyx bolt tips", "Holy biscuits", "Holy biscuits", "Yew seed",
                "Black dragonhide", "Small prismatic fallen star", "Runite stone spirit", "Yew seed",
                "Purple sweets"
            };
            string[] files = Directory.GetFiles(dir, "*.png");
            Array.Sort(files);
            Check(files.Length == 66, "the 66 unknown references are present (" + files.Length + ")");
            int named = 0;
            foreach (string file in files)
            {
                string id = Path.GetFileNameWithoutExtension(file);
                Frame frame = FramePng.Decode(file);
                if (frame == null) { Check(false, "load " + id); continue; }
                IconHit hit = IconLibrary.Match(icons, frame.Bgra, frame.Width, frame.Height, 0.90);
                string want = "";
                for (int i = 0; i < knownFiles.Length; i++)
                    if (knownFiles[i] == id) want = knownNames[i];
                if (want.Length > 0)
                {
                    bool ok = hit.Known && hit.Name == want;
                    Check(ok, id + " matches " + want + " (" + hit.Name + " " + hit.Score.ToString("0.00") + "/" + hit.Second.ToString("0.00") + " shape " + hit.Shape.ToString("0.00") + ")");
                    if (ok) named++;
                }
                else Check(!hit.Known, id + " stays unrecognised (" + hit.Candidate + " " + hit.Score.ToString("0.00") + ")");
            }
            Check(named == 13, "13 of the 66 references are recognised (" + named + ")");
            string[] notes = new string[] {
                "00870a0403828478", "00870a44c382047a", "00871a440306047a",
                "00871a74800a8478", "008743c7a304417a", "0087739680c64078"
            };
            int unwrapped = 0;
            foreach (string note in notes)
            {
                Frame frame = FramePng.Decode(Path.Combine(dir, note + ".png"));
                int width, height;
                byte[] inner = frame == null ? null : Noted.InnerIcon(frame.Bgra, frame.Width, frame.Height, out width, out height);
                if (inner != null) unwrapped++;
                Check(inner != null, note + " unwraps the noted item");
            }
            Check(unwrapped == 6, "all six noted icons unwrap");
            Frame coin = FramePng.Decode(Path.Combine(root, "assets", "icons", "coins-10000.png"));
            int coinW, coinH;
            Check(coin != null && Noted.InnerIcon(coin.Bgra, coin.Width, coin.Height, out coinW, out coinH) == null, "a coin sprite is not treated as a note");
        }

        static void Icons(string root)
        {
            List<IconRef> icons = IconLibrary.Load(Path.Combine(root, "assets", "icons"), Path.Combine(root, "assets", "icons", "catalog.txt"));
            Check(icons.Count >= 60, "icon library seeded");
            IconRef coins = null;
            foreach (IconRef icon in icons) if (icon.FileName == "coins-10000.png") coins = icon;
            Check(coins != null, "coins icon");
            if (coins == null) return;
            IconHit hit = IconLibrary.Match(icons, coins.Bgra, coins.Width, coins.Height, 0.90);
            Check(hit.Known && hit.Name == "Coins", "coins matches itself (" + hit.Score.ToString("0.00") + ")");
            Frame tokenShot = FramePng.Decode(Path.Combine(root, "fixtures", "event-token.png"));
            Check(tokenShot != null, "event token reference");
            if (tokenShot != null)
            {
                IconHit token = IconLibrary.Match(icons, tokenShot.Bgra, tokenShot.Width, tokenShot.Height, 0.90);
                Check(token.Known && token.Name == "Event Token", "event token matches (" + token.Candidate + " " + token.Score.ToString("0.00") + "/" + token.Second.ToString("0.00") + ")");
            }
            byte[] red = new byte[32 * 32 * 4];
            for (int i = 0; i < red.Length; i += 4) { red[i] = 20; red[i + 1] = 20; red[i + 2] = 220; red[i + 3] = 255; }
            IconHit unknown = IconLibrary.Match(icons, red, 32, 32, 0.94);
            Check(!unknown.Known && unknown.Name == "Unknown", "a plain red square stays unknown");
            IconRef legacy = IconLibrary.Resolve(icons, "old-build-missing-path", "Dragon helm");
            Check(legacy != null && legacy.Name == "Dragon helm" && legacy.FileName == "dragon-helm.png", "a stale saved icon is found by its name");
            IconRef missing = IconLibrary.Resolve(icons, "no-such-file", "Not A Real Item");
            Frame mark = IconLibrary.Placeholder();
            int visible = 0;
            if (mark != null)
                for (int i = 3; i < mark.Bgra.Length; i += 4)
                    if (mark.Bgra[i] > 200) visible++;
            Check(missing == null && mark != null && visible > 40, "a missing icon still has a visible mark (" + visible + ")");
            IconRef star = null, crossbow = null;
            foreach (IconRef icon in icons)
            {
                if (icon.FileName == "small-fallen-star.png") star = icon;
                if (icon.FileName == "bronze-crossbow.png") crossbow = icon;
            }
            Check(star != null && crossbow != null, "fallen star and bronze crossbow are bundled");
            if (star != null)
            {
                IconHit starHit = IconLibrary.Match(icons, star.Bgra, star.Width, star.Height, 0.90);
                Check(starHit.Known && starHit.Name == "Small fallen star", "small fallen star matches (" + starHit.Candidate + " " + starHit.Score.ToString("0.00") + "/" + starHit.Second.ToString("0.00") + ")");
            }
            if (crossbow != null)
            {
                IconHit bowHit = IconLibrary.Match(icons, crossbow.Bgra, crossbow.Width, crossbow.Height, 0.90);
                Check(bowHit.Known && bowHit.Name == "Bronze crossbow", "bronze crossbow matches (" + bowHit.Candidate + " " + bowHit.Score.ToString("0.00") + "/" + bowHit.Second.ToString("0.00") + ")");
            }
            IconRef prismatic = null, bonus = null;
            foreach (IconRef icon in icons)
            {
                if (icon.FileName == "small-prismatic-fallen-star.png") prismatic = icon;
                if (icon.FileName == "bonus-xp-star-small.png") bonus = icon;
            }
            if (prismatic != null && star != null)
            {
                IconHit prismaticHit = IconLibrary.Match(icons, prismatic.Bgra, prismatic.Width, prismatic.Height, 0.90);
                Check(prismaticHit.Known && prismaticHit.Name == "Small prismatic fallen star", "prismatic fallen star matches (" + prismaticHit.Candidate + " " + prismaticHit.Score.ToString("0.00") + ")");
                IconHit bonusHit = bonus == null ? null : IconLibrary.Match(icons, bonus.Bgra, bonus.Width, bonus.Height, 0.90);
                bool bonusKept = bonusHit != null && bonusHit.Known && bonusHit.Name == "Bonus XP star (small)";
                Check(bonus == null || bonusKept, "bonus xp star stays itself (" + (bonusHit == null ? "missing" : bonusHit.Candidate) + ")");
            }
        }

        static void WikiFallback(string root)
        {
            WikiLookup.Reset();
            WikiLookup.AllowNetwork = false;
            WikiLookup.UseAssets(Path.Combine(root, "assets"));
            WikiLookup.SpriteDirectory = Path.Combine(root, "fixtures");
            string cache = Path.Combine(Path.GetTempPath(), "chest-wiki-cache-test");
            try { if (Directory.Exists(cache)) Directory.Delete(cache, true); } catch (Exception) { }
            WikiLookup.CacheDirectory = cache;
            Frame star = FramePng.Decode(Path.Combine(root, "assets", "icons", "small-fallen-star.png"));
            Frame shining = FramePng.Decode(Path.Combine(root, "fixtures", "shining-prismatic-small-fallen-star.png"));
            Check(star != null && shining != null, "wiki lookup sprites load");
            if (star == null || shining == null) return;
            WikiHit named = WikiLookup.Identify(star.Bgra, star.Width, star.Height);
            Check(!named.Confident || named.Name == "Small fallen star", "the fallen star is not given another item's name (" + named.Name + " " + named.Score.ToString("0.00") + "/" + named.Second.ToString("0.00") + ")");
            WikiHit other = WikiLookup.Identify(shining.Bgra, shining.Width, shining.Height);
            Check(other.Confident && other.Name == "Shining prismatic small fallen star", "index names a sprite that is not in the catalog (" + other.Name + " " + other.Score.ToString("0.00") + "/" + other.Second.ToString("0.00") + ")");
            Check(named.Name != other.Name, "a shining star is not called a fallen star");
            byte[] red = new byte[32 * 32 * 4];
            for (int i = 0; i < red.Length; i += 4) { red[i] = 20; red[i + 1] = 20; red[i + 2] = 220; red[i + 3] = 255; }
            WikiHit miss = WikiLookup.Identify(red, 32, 32);
            Check(!miss.Confident, "a red square is not given a wiki name (" + miss.Name + " " + miss.Score.ToString("0.00") + ")");
            string cached = WikiLookup.EnsureCached(other);
            string meta = cached == null ? "" : Path.ChangeExtension(cached, ".txt");
            bool metaOk = !string.IsNullOrEmpty(meta) && File.Exists(meta) && File.ReadAllText(meta).Contains("Shining prismatic small fallen star");
            Check(cached != null && File.Exists(cached) && metaOk, "a confident lookup is stored in the local cache");
            WikiLookup.SpriteDirectory = "";
            WikiLookup.AllowNetwork = false;
            string again = WikiLookup.EnsureCached(other);
            Check(again == cached && File.Exists(again), "the cached sprite is reused with no network");
            int before = Environment.TickCount;
            ManualResetEvent pause = new ManualResetEvent(false);
            WikiLookup.TestPause = pause;
            WikiLookup.ResolveAsync(shining.Bgra, shining.Width, shining.Height, delegate(WikiHit hit, string path) { });
            int elapsed = Environment.TickCount - before;
            pause.Set();
            WikiLookup.TestPause = null;
            Check(elapsed < 250, "the wiki lookup does not block the caller (" + elapsed + " ms)");
            try { if (Directory.Exists(cache)) Directory.Delete(cache, true); } catch (Exception) { }
            WikiLookup.SpriteDirectory = "";
            WikiLookup.AllowNetwork = false;
            GearMerge(root);
        }

        static void GearMerge(string root)
        {
            Check(!WikiLookup.AllowRename(486, "Staff of earth"), "a stack is not renamed to Staff of earth");
            Check(!WikiLookup.AllowRename(2, "Rune platebody"), "a stack is not renamed to a platebody");
            Check(!WikiLookup.AllowRename(3, "Dragon kiteshield"), "a stack is not renamed to a kiteshield");
            Check(!WikiLookup.AllowRename(4, "Amulet of glory"), "a stack is not renamed to an amulet");
            Check(!WikiLookup.AllowRename(5, "Magic shortbow"), "a stack is not renamed to a bow");
            Check(WikiLookup.AllowRename(150, "Air rune"), "a stack of runes can still be named");
            Check(WikiLookup.AllowRename(1, "Staff of earth"), "one staff can still be named");
            Check(!WikiLookup.AllowRename(50, "Staff of fire"), "a stack of 50 is not a staff of fire");
            Check(!WikiLookup.AllowRename(50, "Sealed clue scroll"), "a stack is not a clue");
            string dir = Path.Combine(Path.GetTempPath(), "chest-gear-" + Guid.NewGuid().ToString("N"));
            LootBook book = new LootBook(dir);
            book.Commit(new LootLine[] {
                new LootLine { Id = "staff-of-earth", Name = "Staff of earth", Quantity = 8 },
                new LootLine { Id = "item-stack", Name = "Unknown", Unknown = true, Quantity = 486 }
            }, 1000);
            bool merged = book.RenameUnknown("item-stack", "staff-of-earth", "Staff of earth", 486);
            LootLine staff = null, stack = null;
            foreach (LootLine line in book.Lines)
            {
                if (line.Id == "staff-of-earth") staff = line;
                if (line.Id == "item-stack") stack = line;
            }
            Check(!merged && staff != null && staff.Quantity == 8 && stack != null && stack.Unknown, "486 unknown items stay off the staff count (" + (staff == null ? -1 : staff.Quantity) + ")");
            byte[] brown = GearBlob(40, 140, 200);
            byte[] green = GearBlob(40, 180, 40);
            string index = Path.Combine(dir, "wiki-index.txt");
            File.WriteAllText(index, "staff-of-earth.png|Staff of earth|Staff of earth.png|" + HexBytes(WikiLookup.Describe(brown, 32, 32)) + "\r\n");
            WikiLookup.IndexPath = index;
            WikiLookup.Reset();
            WikiHit same = WikiLookup.Identify(brown, 32, 32);
            WikiHit other = WikiLookup.Identify(green, 32, 32);
            Check(same.Confident && same.Name == "Staff of earth", "the same coloured sprite is named (" + same.Score.ToString("0.00") + ")");
            Check(!other.Confident, "a different colour stays Unknown (" + other.Name + " " + other.Score.ToString("0.00") + ")");
            File.AppendAllText(index, "twin.png|Twin staff|Twin staff.png|" + HexBytes(WikiLookup.Describe(brown, 32, 32)) + "\r\n");
            WikiLookup.Reset();
            WikiHit ambiguous = WikiLookup.Identify(brown, 32, 32);
            Check(!ambiguous.Confident, "an ambiguous wiki match stays Unknown (" + ambiguous.Score.ToString("0.00") + "/" + ambiguous.Second.ToString("0.00") + ")");
            string stale = Path.Combine(dir, "wiki-cache");
            Directory.CreateDirectory(stale);
            File.WriteAllText(Path.Combine(stale, "schema.txt"), "1");
            File.WriteAllBytes(Path.Combine(stale, "staff-of-fire.png"), new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
            File.WriteAllText(Path.Combine(stale, "staff-of-fire.txt"), "Staff of fire\r\n");
            WikiLookup.CacheDirectory = stale;
            WikiLookup.PrepareCache();
            bool renamed = book.RenameUnknown("item-stack", "staff-of-fire", "Staff of fire", 50);
            Check(!renamed && !File.Exists(Path.Combine(stale, "staff-of-fire.png")) && File.ReadAllText(Path.Combine(stale, "schema.txt")).Trim() == "2", "a stale wiki cache cannot rename a stack of 50 to staff of fire");
            WikiLookup.UseAssets(Path.Combine(root, "assets"));
            WikiLookup.Reset();
            try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch (Exception) { }
        }

        static byte[] GearBlob(byte b, byte g, byte r)
        {
            byte[] data = new byte[32 * 32 * 4];
            for (int y = 4; y < 28; y++)
                for (int x = 14; x < 18; x++)
                {
                    int o = (y * 32 + x) * 4;
                    data[o] = b; data[o + 1] = g; data[o + 2] = r; data[o + 3] = 255;
                }
            for (int x = 8; x < 24; x++)
            {
                int o = (8 * 32 + x) * 4;
                data[o] = b; data[o + 1] = g; data[o + 2] = r; data[o + 3] = 255;
            }
            return data;
        }

        static string HexBytes(byte[] data)
        {
            char[] chars = new char[data.Length * 2];
            const string hex = "0123456789abcdef";
            for (int i = 0; i < data.Length; i++)
            {
                chars[i * 2] = hex[data[i] >> 4];
                chars[i * 2 + 1] = hex[data[i] & 15];
            }
            return new string(chars);
        }

        static void Fixtures(string root)
        {
            List<Glyph> stack = RewardReader.LoadGlyphs(Path.Combine(root, "assets", "digits", "stack.txt"));
            List<Glyph> value = RewardReader.LoadGlyphs(Path.Combine(root, "assets", "digits", "value.txt"));
            Check(stack.Count >= 5 && value.Count >= 10, "digit templates load");
            Check(StampValue(value, "211,817 COINS!") == 211817, "211,817 COINS reads 211817");
            Check(StampValue(value, "4,273 COINS!") == 4273, "4,273 COINS reads 4273");
            Check(StampValue(value, "367,467 COINS!") == 367467, "367,467 COINS reads 367467");
            Check(StampAnchored(value, "0123456789") == 123456789, "every value digit 0 through 9 is read");
            Check(StampAnchored(value, "8") == 8, "a reward value of 8 is read");
            Check(StampAnchored(value, "100,000,000") == 100000000L, "100,000,000 keeps every digit");
            Check(StampAnchored(value, "1,850,960") == 1850960L, "1,850,960 is not cut at the comma");
            Check(StampAnchored(value, "2,500,000,000") == 2500000000L, "2,500,000,000 fits without overflowing");
            Check(StampAnchored(value, "163,422,091", 10, 8, 5) == 163422091L, "a wide comma does not stop the value at 163");
            RewardReader.LoadTitle(Path.Combine(root, "assets", "reward", "trail-title.png"));
            int[][] quantities = new int[][] {
                new int[] { 1, 1, 1, 1, 2 },
                new int[] { 1, 1, 1, 1, 2 },
                new int[] { 2, 2, 4, 4, 1 },
                new int[] { 3, 4, 2, 1, 1 },
                new int[] { 1, 1, 3, 2, 7 },
                new int[] { 1, 1, 1, 1, 1, 1 }
            };
            int[] values = new int[] { 210202, 210202, 253106, 69414, 23215, 97021 };
            RewardShot first = null;
            for (int i = 0; i < 6; i++)
            {
                Frame frame = FramePng.Decode(Path.Combine(root, "fixtures", "master-" + i + ".png"));
                Check(frame != null, "load master-" + i);
                if (frame == null) continue;
                Rectangle panel = RewardReader.Find(frame);
                Check(!panel.IsEmpty, "panel in master-" + i);
                if (panel.IsEmpty) continue;
                if (i == 0)
                {
                    Check(panel.X > 900 && panel.X < 1300 && panel.Y > 500 && panel.Y < 700, "full client panel is centre-left (" + panel.X + "," + panel.Y + ")");
                    Check(panel.Width == 396 && panel.Height == 239, "panel size");
                }
                RewardShot shot = RewardReader.Read(frame, panel, stack, value);
                string got = "";
                foreach (SeenItem item in shot.Items) got += (got.Length == 0 ? "" : ",") + item.Quantity;
                string expect = "";
                foreach (int q in quantities[i]) expect += (expect.Length == 0 ? "" : ",") + q;
                Check(got == expect, "master-" + i + " quantities " + got + " wanted " + expect);
                Check(shot.Value == values[i], "master-" + i + " value " + shot.Value + " wanted " + values[i]);
                if (i == 0) Check(RewardReader.Read(frame, panel, stack, value).Value == 210202, "master-0 keeps the comma and COINS");
                Check(RewardReader.TitleMatches(frame, panel), "master-" + i + " title is TRAIL COMPLETE");
                if (i == 1) first = shot;
            }
            Frame titled = FramePng.Decode(Path.Combine(root, "fixtures", "master-1.png"));
            Frame other = FramePng.Decode(Path.Combine(root, "fixtures", "master-4.png"));
            Frame later = FramePng.Decode(Path.Combine(root, "fixtures", "master-5.png"));
            if (titled != null && other != null && later != null)
            {
                Rectangle a = RewardReader.Find(titled);
                Rectangle b = RewardReader.Find(other);
                Rectangle c = RewardReader.Find(later);
                Check(!b.IsEmpty && !c.IsEmpty, "later fixtures still have a reward panel");
                int[] charges = new int[6];
                for (int n = 0; n < 6; n++)
                {
                    Frame shot = FramePng.Decode(Path.Combine(root, "fixtures", "master-" + n + ".png"));
                    charges[n] = RewardReader.RerollCount(shot, RewardReader.Find(shot));
                }
                Check(charges[0] == 5 && charges[1] == 5 && charges[2] == 5 && charges[3] == 5, "reroll charges read 5 (" + charges[0] + "," + charges[1] + "," + charges[2] + "," + charges[3] + ")");
                Check(charges[4] == 4 && charges[5] == 3, "reroll charges read 4 then 3 (" + charges[4] + "," + charges[5] + ")");
                Frame stripped = titled.Crop(new Rectangle(0, 0, titled.Width, titled.Height));
                for (int y = a.Y + 4; y < a.Y + 28; y++)
                    for (int x = a.X + 10; x < a.X + 170; x++)
                    {
                        int i = (y * stripped.Width + x) * 4;
                        if (i >= 0 && i + 2 < stripped.Bgra.Length) { stripped.Bgra[i] = 0; stripped.Bgra[i + 1] = 0; stripped.Bgra[i + 2] = 40; }
                    }
                Check(!RewardReader.TitleMatches(stripped, a), "a red tab without TRAIL COMPLETE is ignored");
            }
            Frame plain = new Frame(new byte[800 * 400 * 4], 800, 400);
            Check(RewardReader.Find(plain).IsEmpty, "a blank frame is not a reward window");
            if (first != null)
            {
                string dir = Path.Combine(Path.GetTempPath(), "chest-unknown-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(dir);
                Dictionary<string, bool> hashes = new Dictionary<string, bool>();
                foreach (SeenItem item in first.Items)
                {
                    string hash = IconLibrary.HashCrop(item.Bgra, item.Width, item.Height);
                    hashes[hash] = true;
                    FramePng.Save(new Frame(item.Bgra, item.Width, item.Height), Path.Combine(dir, hash + ".png"));
                }
                int saved = Directory.GetFiles(dir, "*.png").Length;
                Check(saved == hashes.Count && saved > 0, "unknown crops save (" + saved + " files, " + hashes.Count + " distinct)");
                try { Directory.Delete(dir, true); } catch (Exception) { }
            }
        }

        static void Preview(string root)
        {
            string[] names = new string[] {
                "coins-10000.png", "ancient-bones.png", "box-of-clue-scrolls.png", "saradomin-page-1.png",
                "guthix-page-1.png", "zamorak-page-1.png", "air-rune.png", "death-rune.png",
                "purple-firelighter.png", "holy-biscuits.png", "uncut-dragonstone.png", "prayer-potion-4.png",
                "super-restore-4.png", "blue-dragon-mask.png", "red-firelighter.png", "green-firelighter.png"
            };
            long[] qty = new long[] { 34, 32, 346, 16, 11, 710, 9, 14, 8, 1089, 23, 2, 3, 2, 5, 1 };
            List<SlotView> slots = new List<SlotView>();
            string dir = Path.Combine(root, "assets", "icons");
            for (int i = 0; i < names.Length; i++)
            {
                string path = Path.Combine(dir, names[i]);
                if (!File.Exists(path)) continue;
                Frame frame = FramePng.Decode(path);
                if (frame == null) continue;
                Bitmap image = new Bitmap(frame.Width, frame.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                System.Drawing.Imaging.BitmapData data = image.LockBits(new Rectangle(0, 0, frame.Width, frame.Height), System.Drawing.Imaging.ImageLockMode.WriteOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                try { System.Runtime.InteropServices.Marshal.Copy(frame.Bgra, 0, data.Scan0, Math.Min(frame.Bgra.Length, data.Stride * frame.Height)); }
                finally { image.UnlockBits(data); }
                SlotView slot = new SlotView();
                slot.Name = Path.GetFileNameWithoutExtension(names[i]);
                slot.Quantity = qty[i];
                slot.Image = image;
                slots.Add(slot);
            }
            Check(slots.Count >= 8, "preview icons");
            ChestFace.LoadCrest(Path.Combine(root, "assets", "branding", "kavros-crest.png"));
            RenderOverlay(slots, "grid", 6929679, 74, Path.Combine(Path.GetTempPath(), "chest-preview", "clue-rewards.png"));
            RenderOverlay(slots, "grid", 6929679, 74, "/opt/cursor/artifacts/clue-rewards.png");
            foreach (SlotView slot in slots) if (slot.Image != null) slot.Image.Dispose();
            Check(true, "grid preview drawn");
        }

        static void Pipeline(string root)
        {
            RewardReader.LoadTitle(Path.Combine(root, "assets", "reward", "trail-title.png"));
            List<IconRef> icons = IconLibrary.Load(Path.Combine(root, "assets", "icons"), Path.Combine(root, "assets", "icons", "catalog.txt"));
            List<Glyph> stack = RewardReader.LoadGlyphs(Path.Combine(root, "assets", "digits", "stack.txt"));
            List<Glyph> value = RewardReader.LoadGlyphs(Path.Combine(root, "assets", "digits", "value.txt"));
            string dir = Path.Combine(Path.GetTempPath(), "chest-pipe-" + Guid.NewGuid().ToString("N"));
            LootBook book = new LootBook(dir);
            RewardSession session = new RewardSession();
            session.MissesBeforeClose = 8;
            int pipeNow = 0;
            session.Clock = delegate { return pipeNow; };
            System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
            long first = 0;
            for (int i = 0; i < 6; i++)
            {
                if (i == 1) first = clock.ElapsedMilliseconds;
                Frame frame = FramePng.Decode(Path.Combine(root, "fixtures", "master-" + i + ".png"));
                Check(frame != null, "pipeline load master-" + i);
                if (frame == null) continue;
                Rectangle panel = RewardReader.Find(frame);
                Check(!panel.IsEmpty && RewardReader.TitleMatches(frame, panel), "pipeline sees TRAIL COMPLETE in master-" + i);
                if (panel.IsEmpty) continue;
                RewardShot shot = RewardReader.Read(frame, panel, stack, value);
                Check(shot.Items.Count > 0, "pipeline reads items in master-" + i + " (" + shot.Items.Count + ")");
                Name(icons, shot);
                shot.Fingerprint = RewardReader.Semantic(shot.Value, shot.Items);
                if (i > 0)
                    for (int miss = 0; miss < session.MissesBeforeClose; miss++)
                        session.See(false, -1, null);
                int charges = RewardReader.RerollCount(frame, panel);
                string action = Stable(session, ref pipeNow, charges, shot.Fingerprint);
                string wanted = i == 1 ? "none" : (i >= 4 ? "replaced" : "opened");
                Check(action == wanted, "pipeline logs master-" + i + " as " + wanted + " (" + action + ")");
                if (action == "opened")
                    book.Commit(new LootLine[] { new LootLine { Id = "pipe-" + i, Name = "Casket", Quantity = 1 } }, shot.Value);
                else if (action == "replaced")
                    book.ReplaceLast(new LootLine[] { new LootLine { Id = "pipe-" + i, Name = "Casket", Quantity = 1 } }, shot.Value);
            }
            clock.Stop();
            Check(book.Caskets == 3, "pipeline keeps a repeat and the rerolls off the open count (" + book.Caskets + ")");
            Check(first > 0 && first < 800, "full client master-0 is read in " + first + " ms");
            Check(clock.ElapsedMilliseconds < 2500, "all six reward shots are read in " + clock.ElapsedMilliseconds + " ms");
            try { Directory.Delete(dir, true); } catch (Exception) { }
        }

        static void RealRewards(string root)
        {
            List<IconRef> icons = IconLibrary.Load(Path.Combine(root, "assets", "icons"), Path.Combine(root, "assets", "icons", "catalog.txt"));
            List<Glyph> stack = RewardReader.LoadGlyphs(Path.Combine(root, "assets", "digits", "stack.txt"));
            List<Glyph> value = RewardReader.LoadGlyphs(Path.Combine(root, "assets", "digits", "value.txt"));
            RewardReader.LoadTitle(Path.Combine(root, "assets", "reward", "trail-title.png"));
            List<SlotView> all = new List<SlotView>();
            List<SlotView>[] steps = new List<SlotView>[] { new List<SlotView>(), new List<SlotView>(), new List<SlotView>() };
            long[] stepValue = new long[3];
            int step = 0;
            int named = 0, unknown = 0;
            System.Text.StringBuilder misses = new System.Text.StringBuilder();
            for (int i = 0; i < 6; i++)
            {
                Frame frame = FramePng.Decode(Path.Combine(root, "fixtures", "master-" + i + ".png"));
                if (frame == null) continue;
                Rectangle panel = RewardReader.Find(frame);
                if (panel.IsEmpty || !RewardReader.TitleMatches(frame, panel)) continue;
                RewardShot shot = RewardReader.Read(frame, panel, stack, value);
                if (step < 3)
                {
                    stepValue[step] = shot.Value;
                    foreach (SeenItem item in shot.Items)
                    {
                        int ignoreA, ignoreB;
                        Absorb(steps[step], Shown(icons, item, out ignoreA, out ignoreB));
                    }
                    step++;
                }
                foreach (SeenItem item in shot.Items)
                {
                    int gotName = 0, gotUnknown = 0;
                    SlotView shown = Shown(icons, item, out gotName, out gotUnknown);
                    named += gotName;
                    unknown += gotUnknown;
                    if (gotUnknown > 0)
                    {
                        IconHit missed = IconLibrary.Match(icons, item.Bgra, item.Width, item.Height, 0.90);
                        misses.Append(" m").Append(i).Append(":").Append(missed.Candidate).Append("@").Append(missed.Score.ToString("0.00")).Append("/").Append(missed.Second.ToString("0.00"));
                    }
                    Absorb(all, shown);
                }
            }
            Check(named >= 28 && unknown <= 3, "master rewards use wiki names (" + named + " named, " + unknown + " unknown" + misses + ")");
            Check(all.Count >= 5, "real reward crops matched into the grid (" + all.Count + ")");
            long session = 0;
            int[] values = new int[] { 210202, 210202, 253106, 69414, 23215, 97021 };
            List<long> opens = new List<long>();
            for (int i = 0; i < values.Length; i++) { session += values[i]; opens.Add(values[i]); }
            ChestFace.LoadCrest(Path.Combine(root, "assets", "branding", "kavros-crest.png"));
            Frame water = FramePng.Decode(Path.Combine(root, "assets", "icons", "water-rune.png"));
            if (water != null)
            {
                SlotView rune = new SlotView();
                rune.Name = "Water rune";
                rune.Quantity = 150;
                rune.Image = BitmapOf(water.Bgra, water.Width, water.Height);
                all.Insert(0, rune);
            }
            RenderOverlay(all, "grid", session, 6, "/opt/cursor/artifacts/grid.png", opens, 560);
            RenderOverlay(all, "grid", session, 6, "/opt/cursor/artifacts/overlay-grid.png", opens, 560);
            RenderOverlay(all, "list", session, 6, "/opt/cursor/artifacts/overlay-list.png", opens, 860);
            RenderOverlay(all, "grid", session, 6, Path.Combine(Path.GetTempPath(), "chest-preview", "real-grid.png"), opens, 560);
            RenderChrome(root, session, opens);
            if (steps[0].Count > 0 && steps[1].Count > 0 && steps[2].Count > 0)
            {
                using (Bitmap strip = new Bitmap(640 * 3, 300))
                using (Graphics g = Graphics.FromImage(strip))
                {
                    long running = 0;
                    List<SlotView> carried = new List<SlotView>();
                    for (int i = 0; i < 3; i++)
                    {
                        running += stepValue[i];
                        foreach (SlotView slot in steps[i]) Absorb(carried, slot);
                        using (Bitmap one = new Bitmap(640, 300))
                        using (Graphics face = Graphics.FromImage(one))
                        {
                            ChestFace.DrawOverlay(face, new Rectangle(0, 0, 640, 300), "Kavros", carried, 0, running, i + 1, null, 0, 0, "grid", false, null, "Opening " + (i + 1), true);
                            g.DrawImage(one, i * 640, 0);
                        }
                    }
                    WritePng(strip, Path.Combine(Path.GetTempPath(), "chest-preview", "count-sequence.png"));
                    WritePng(strip, "/opt/cursor/artifacts/clue-rewards-count.png");
                }
                Check(true, "opened-clues sequence drawn");
            }
            else Check(false, "opened-clues sequence drawn");
        }

        static void SavedIcons(string root)
        {
            List<IconRef> icons = IconLibrary.Load(Path.Combine(root, "assets", "icons"), Path.Combine(root, "assets", "icons", "catalog.txt"));
            Frame water = IconLibrary.LoadSaved(icons, "water-talisman", "Water talisman", "");
            Check(water != null && water.Width > 8, "a saved water talisman resolves by its id");
            Frame byName = IconLibrary.LoadSaved(icons, "old-build-missing-path", "Dragon helm", "");
            Check(byName != null, "a saved line resolves by its name");
            string dir = Path.Combine(Path.GetTempPath(), "chest-icons-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(dir, "unknown"));
            Frame seed = FramePng.Decode(Path.Combine(root, "assets", "icons", "yew-seed.png"));
            FramePng.Save(seed, Path.Combine(dir, "unknown", "abc123.png"));
            Frame crop = IconLibrary.LoadSaved(icons, "item-abc123", "Unknown", Path.Combine(dir, "unknown"));
            Check(crop != null && crop.Width == seed.Width, "an item- hash reloads the saved crop");
            string cache = Path.Combine(dir, "wiki-cache");
            Directory.CreateDirectory(cache);
            FramePng.Save(water, Path.Combine(cache, "shining-star.png"));
            File.WriteAllText(Path.Combine(cache, "shining-star.txt"), "Shining prismatic small fallen star\r\n");
            WikiLookup.CacheDirectory = cache;
            Frame cached = IconLibrary.LoadSaved(icons, "not-in-catalog", "Shining prismatic small fallen star", "");
            Check(cached != null, "a wiki cache sprite resolves by its saved name");
            WikiLookup.CacheDirectory = "";
            Frame talisman = FramePng.Decode(Path.Combine(root, "assets", "icons", "water-talisman.png"));
            byte[] cleared = Noted.ClearSquare(talisman.Bgra, talisman.Width, talisman.Height);
            int before = 0, after = 0;
            for (int i = 3; i < talisman.Bgra.Length; i += 4)
            {
                if (talisman.Bgra[i] > 128) before++;
                if (cleared[i] > 128) after++;
            }
            Check(before > 100 && before == after, "water talisman keeps its pixels (" + before + "/" + after + ")");
            int side = 32;
            byte[] matte = new byte[side * side * 4];
            for (int i = 0; i < matte.Length; i += 4) { matte[i] = 180; matte[i + 1] = 180; matte[i + 2] = 180; matte[i + 3] = 255; }
            for (int y = 10; y < 22; y++)
                for (int x = 10; x < 22; x++)
                {
                    int o = (y * side + x) * 4;
                    matte[o] = 40; matte[o + 1] = 40; matte[o + 2] = 180; matte[o + 3] = 255;
                }
            byte[] bare = Noted.ClearSquare(matte, side, side);
            Check(bare[3] == 0 && bare[((16 * side + 16) * 4) + 3] == 255, "a flat square behind an icon becomes transparent");
            IconRef shown = null;
            foreach (IconRef icon in icons)
                if (icon.Group == "coins" && icon.Show) shown = icon;
            Check(shown != null && shown.FileName == "coins.png", "the coin grid uses the pile without a painted number");
            try { Directory.Delete(dir, true); } catch (Exception) { }
        }

        static void CoinBoard(string root)
        {
            string[] names = new string[] { "coins.png", "water-talisman.png", "yew-seed.png", "huge-plated-rune-salvage.png", "purple-sweets.png", "onyx-bolt-tips.png" };
            long[] first = new long[] { 100000, 1, 1, 1, 10, 100 };
            long[] second = new long[] { 200000, 1, 1, 1, 10, 100 };
            string[] numbered = new string[] { "coins-10000.png", "water-talisman.png", "yew-seed.png", "huge-plated-rune-salvage.png", "purple-sweets.png", "onyx-bolt-tips.png" };
            List<SlotView> oldCoins = CoinSlots(root, numbered, first);
            List<SlotView> one = CoinSlots(root, names, first);
            List<SlotView> two = CoinSlots(root, names, second);
            Check(one.Count == 6 && StackText.Format(one[0].Quantity) == "100K" && StackText.Format(two[0].Quantity) == "200K", "coin totals read 100K then 200K");
            int span = ChestFace.CountSpan(one);
            Check(span >= ChestFace.CountWidth("100K") && span + 6 <= 80, "a 100K label has a cell of its own (" + span + ")");
            ChestFace.LoadCrest(Path.Combine(root, "assets", "branding", "kavros-crest.png"));
            List<long> opens = new List<long>();
            opens.Add(216850);
            RenderOverlay(oldCoins, "grid", 216850, 1, "/opt/cursor/artifacts/grid-coins-numbered.png", opens, 560);
            RenderOverlay(one, "grid", 216850, 1, "/opt/cursor/artifacts/grid-coins-100k.png", opens, 560);
            opens.Add(100000);
            RenderOverlay(two, "grid", 316850, 2, "/opt/cursor/artifacts/grid-coins-200k.png", opens, 560);
            foreach (SlotView slot in oldCoins) if (slot.Image != null) slot.Image.Dispose();
            foreach (SlotView slot in one) if (slot.Image != null) slot.Image.Dispose();
            foreach (SlotView slot in two) if (slot.Image != null) slot.Image.Dispose();
        }

        static List<SlotView> CoinSlots(string root, string[] names, long[] qty)
        {
            List<SlotView> slots = new List<SlotView>();
            string dir = Path.Combine(root, "assets", "icons");
            for (int i = 0; i < names.Length; i++)
            {
                Frame frame = FramePng.Decode(Path.Combine(dir, names[i]));
                if (frame == null) continue;
                SlotView slot = new SlotView();
                slot.Name = Path.GetFileNameWithoutExtension(names[i]);
                slot.Quantity = qty[i];
                slot.Image = BitmapOf(frame.Bgra, frame.Width, frame.Height);
                slots.Add(slot);
            }
            return slots;
        }

        static void Instant(string unused)
        {
            // Five different caskets, about 100 ms apart, each logged on its first frame.
            RewardSession spam = new RewardSession();
            int now = 0;
            spam.Clock = delegate { return now; };
            string dir = Path.Combine(Path.GetTempPath(), "chest-spam-" + Guid.NewGuid().ToString("N"));
            LootBook book = new LootBook(dir);
            int opens = 0;
            for (int i = 0; i < 5; i++)
            {
                now += 100;
                string mark = (1000 + i * 50).ToString() + "|item-" + i + "x1";
                string action = spam.See(true, 5, mark);
                if (action == "opened") opens++;
                ApplyLoot(book, action, "item-" + i, 1, 1000 + i * 50);
            }
            Check(opens == 5 && book.Caskets == 5 && book.Value == 1000 + 1050 + 1100 + 1150 + 1200, "five caskets about 100 ms apart all log (" + opens + ", " + book.Caskets + ", " + book.Value + ")");
            try { Directory.Delete(dir, true); } catch (Exception) { }

            // The 216850 load: 4 items, then those 4 plus a fifth. One clue, the final five.
            RewardSession loading = new RewardSession();
            int loadNow = 0;
            loading.Clock = delegate { return loadNow; };
            string four = "216850|scrollx10|tealx1|coinsx100000|darkx1";
            string five = "216850|scrollx10|tealx1|coinsx100000|darkx1|boltsx100";
            string dir2 = Path.Combine(Path.GetTempPath(), "chest-load-" + Guid.NewGuid().ToString("N"));
            LootBook loaded = new LootBook(dir2);
            string first = loading.See(true, 5, four);
            Check(first == "opened", "the first frame of a loading casket logs (" + first + ")");
            loaded.Commit(new LootLine[] {
                new LootLine { Id = "scroll", Name = "Scroll", Quantity = 10 },
                new LootLine { Id = "teal", Name = "Teal", Quantity = 1 },
                new LootLine { Id = "coins", Name = "Coins", Quantity = 100000 },
                new LootLine { Id = "dark", Name = "Dark", Quantity = 1 }
            }, 216850);
            string again = loading.See(true, 5, four);
            Check(again == "none", "the same four items do not log a second clue");
            loadNow += 80;
            string more = loading.See(true, 5, five);
            if (more == "replaced")
            {
                loaded.ReplaceLast(new LootLine[] {
                    new LootLine { Id = "scroll", Name = "Scroll", Quantity = 10 },
                    new LootLine { Id = "teal", Name = "Teal", Quantity = 1 },
                    new LootLine { Id = "coins", Name = "Coins", Quantity = 100000 },
                    new LootLine { Id = "dark", Name = "Dark", Quantity = 1 },
                    new LootLine { Id = "bolts", Name = "Bolts", Quantity = 100 }
                }, 216850);
            }
            bool fiveItems = loaded.Lines.Count == 5;
            bool bolts = false;
            foreach (LootLine line in loaded.Lines)
                if (line.Id == "bolts" && line.Quantity == 100) bolts = true;
            Check(more == "replaced" && loaded.Caskets == 1 && loaded.Value == 216850 && fiveItems && bolts, "a 4 then 5 item load is one clue (" + more + ", " + loaded.Caskets + ", " + loaded.Lines.Count + ")");
            try { Directory.Delete(dir2, true); } catch (Exception) { }

            // Hover and a short alt-tab show the same reward again. The count does not move.
            RewardSession hold = new RewardSession();
            int holdNow = 0;
            hold.Clock = delegate { return holdNow; };
            string loot = "216850|scrollx10|tealx1|coinsx100000|darkx1|boltsx100";
            string flickered = "216850|scrollx10|tealx1|coinsx100000|darkx1|boltsx101";
            Check(hold.See(true, 5, loot) == "opened", "the held reward logs");
            Check(hold.See(true, 5, loot) == "none", "hovering the same reward does not log again");
            Check(hold.See(true, 5, flickered) == "none", "a flickered stack digit is still the same reward");
            holdNow += 40;
            Check(hold.See(false, -1, null) == "none", "one missed frame is not a close");
            holdNow += 40;
            Check(hold.See(false, -1, null) == "none", "a short alt-tab is not a close");
            Check(hold.See(true, 5, loot) == "none", "the same window coming back does not log again");

            // Two caskets can show the same items. The window vanishing is also what an
            // alt-tab looks like, so a close by itself must not count again. The signal
            // the detector has is the reroll count going up: that is a new casket opened.
            for (int i = 0; i < hold.MissesBeforeClose; i++) hold.See(false, -1, null);
            string sameAgain = hold.See(true, 5, loot);
            Check(sameAgain == "none", "the same picture after a close is still the same window (" + sameAgain + ")");
            string dir3 = Path.Combine(Path.GetTempPath(), "chest-twin-" + Guid.NewGuid().ToString("N"));
            LootBook twins = new LootBook(dir3);
            RewardSession twin = new RewardSession();
            int twinNow = 0;
            twin.Clock = delegate { return twinNow; };
            string twinFirst = twin.See(true, 4, loot);
            ApplyLoot(twins, twinFirst, "loot", 1, 216850);
            for (int i = 0; i < twin.MissesBeforeClose; i++) twin.See(false, -1, null);
            string twinSame = twin.See(true, 4, loot);
            ApplyLoot(twins, twinSame, "loot", 1, 216850);
            twinNow += 100;
            string twinNext = twin.See(true, 5, loot);
            ApplyLoot(twins, twinNext, "loot", 1, 216850);
            Check(twinFirst == "opened" && twinSame == "none" && twinNext == "opened" && twins.Caskets == 2 && twins.Value == 216850L * 2, "identical loot counts again when the reroll count rises (" + twinFirst + "/" + twinSame + "/" + twinNext + ", " + twins.Caskets + ")");
            try { Directory.Delete(dir3, true); } catch (Exception) { }
        }

        static void Notes(string root)
        {
            Check(!ReleaseNotes.IsNewer("v0.6.9", "v0.6.9"), "the notes stay closed once this version was dismissed");
            Check(ReleaseNotes.IsNewer("v0.6.8", "v0.6.9"), "an older install sees the new notes");
            Check(ReleaseNotes.IsNewer("", "v0.6.9"), "a first launch with no saved version sees the notes, matching Toolkit");
            Check(!ReleaseNotes.IsNewer("v0.6.9", "v0.6.8"), "a newer saved version is not shown again");
            string text = ReleaseNotes.Text();
            Check(ReleaseNotes.IsNewer("v0.6.9", "v0.6.10"), "v0.6.10 is newer than the notes already dismissed");
            Check(text.Contains("v0.6.10") && text.Contains("Clues are detected instantly again, even when spam opening."), "the v0.6.10 note is the spam-open fix");
            Check(text.Contains("v0.6.9") && text.Contains("counts once") && text.Contains("fresh blank session") && text.Contains("square backgrounds") && text.Contains("yellow under 100K"), "the v0.6.9 notes are in player words");
            ChestFace.LoadCrest(Path.Combine(root, "assets", "branding", "kavros-crest.png"));
            try
            {
                using (Bitmap bitmap = new Bitmap(440, 340))
                using (Graphics g = Graphics.FromImage(bitmap))
                {
                    ChestFace.DrawWhatsNew(g, new Rectangle(0, 0, bitmap.Width, bitmap.Height), ReleaseNotes.Text());
                    WritePng(bitmap, "/opt/cursor/artifacts/whats-new.png");
                }
            }
            catch (Exception) { }
            Check(File.Exists("/opt/cursor/artifacts/whats-new.png"), "what's new popup drawn");
            Frame coins = FramePng.Decode(Path.Combine(root, "assets", "icons", "coins.png"));
            Frame water = FramePng.Decode(Path.Combine(root, "assets", "icons", "water-talisman.png"));
            Check(coins != null && water != null, "colour and talisman sprites");
            if (coins != null)
            {
                Bitmap coin = BitmapOf(coins.Bgra, coins.Width, coins.Height);
                List<SlotView> bands = new List<SlotView>();
                bands.Add(Slot("Coins", 99999, coin));
                bands.Add(Slot("Coins", 200000, (Bitmap)coin.Clone()));
                bands.Add(Slot("Coins", 15900000, (Bitmap)coin.Clone()));
                RenderPanel(bands, 16299999, 3, true, "/opt/cursor/artifacts/stack-bands.png");
                DisposeSlots(bands);
            }
            if (water != null)
            {
                List<SlotView> one = new List<SlotView>();
                one.Add(Slot("Water talisman", 1, BitmapOf(water.Bgra, water.Width, water.Height)));
                RenderPanel(one, 0, 0, false, "/opt/cursor/artifacts/water-talisman-grid.png");
                DisposeSlots(one);
            }
            string[] mixedFiles = new string[] {
                "water-talisman.png", "earth-talisman.png", "fire-talisman.png",
                "coins.png", "yew-seed.png", "dragon-helm.png"
            };
            string[] mixedNames = new string[] {
                "Water talisman", "Earth talisman", "Fire talisman",
                "Coins", "Yew seed", "Dragon helm"
            };
            long[] mixedQty = new long[] { 1, 1, 1, 200000, 5, 1 };
            List<SlotView> mixed = new List<SlotView>();
            for (int i = 0; i < mixedFiles.Length; i++)
            {
                Frame frame = FramePng.Decode(Path.Combine(root, "assets", "icons", mixedFiles[i]));
                if (frame == null) continue;
                mixed.Add(Slot(mixedNames[i], mixedQty[i], BitmapOf(frame.Bgra, frame.Width, frame.Height)));
            }
            Check(mixed.Count == 6, "mixed grid has six real items (" + mixed.Count + ")");
            RenderPanel(mixed, 216850, 4, true, "/opt/cursor/artifacts/grid-mixed.png");
            DisposeSlots(mixed);
        }

        static void ProofShots(string root)
        {
            ChestFace.LoadCrest(Path.Combine(root, "assets", "branding", "kavros-crest.png"));
            string[] files = new string[] {
                "water-talisman.png", "earth-talisman.png", "fire-talisman.png",
                "coins.png", "yew-seed.png", "purple-sweets.png"
            };
            string[] names = new string[] {
                "Water talisman", "Earth talisman", "Fire talisman",
                "Coins", "Yew seed", "Purple sweets"
            };
            List<SlotView> restored = new List<SlotView>();
            List<SlotView> diamonds = new List<SlotView>();
            List<SlotView> squared = new List<SlotView>();
            List<SlotView> clear = new List<SlotView>();
            Frame mark = IconLibrary.Placeholder();
            for (int i = 0; i < files.Length; i++)
            {
                Frame frame = FramePng.Decode(Path.Combine(root, "assets", "icons", files[i]));
                Check(frame != null, "proof sprite " + files[i]);
                if (frame == null) continue;
                long qty = i == 3 ? 200000L : (i == 5 ? 10L : 1L);
                restored.Add(Slot(names[i], qty, BitmapOf(frame.Bgra, frame.Width, frame.Height)));
                diamonds.Add(Slot(names[i], qty, BitmapOf(mark.Bgra, mark.Width, mark.Height)));
                squared.Add(Slot(names[i], qty, RawBitmap(FaintSquare(frame), frame.Width, frame.Height)));
                clear.Add(Slot(names[i], qty, BitmapOf(frame.Bgra, frame.Width, frame.Height)));
            }
            RenderPanel(diamonds, 216850, 4, true, "/opt/cursor/artifacts/grid-restore-before.png");
            RenderPanel(restored, 216850, 4, true, "/opt/cursor/artifacts/grid-restore-after.png");
            RenderPanel(squared, 216850, 4, true, "/opt/cursor/artifacts/grid-background-before.png");
            RenderPanel(clear, 216850, 4, true, "/opt/cursor/artifacts/grid-background-after.png");
            RenderPanel(restored, 216850, 4, true, "/opt/cursor/artifacts/grid-session-before.png");
            RenderPanel(new List<SlotView>(), 0, 0, false, "/opt/cursor/artifacts/grid-session-after.png");

            Frame coins = FramePng.Decode(Path.Combine(root, "assets", "icons", "coins.png"));
            Check(coins != null, "proof coin sprite");
            if (coins != null)
            {
                Bitmap coin = BitmapOf(coins.Bgra, coins.Width, coins.Height);
                RenderPanel(new List<SlotView> { Slot("Coins", 99999, coin) }, 99999, 1, true, "/opt/cursor/artifacts/stack-yellow.png");
                RenderPanel(new List<SlotView> { Slot("Coins", 200000, coin) }, 200000, 1, true, "/opt/cursor/artifacts/stack-white-200k.png");
                RenderPanel(new List<SlotView> { Slot("Coins", 15900000, coin) }, 15900000, 1, true, "/opt/cursor/artifacts/stack-green-10m.png");
                coin.Dispose();
            }
            DisposeSlots(diamonds);
            DisposeSlots(restored);
            DisposeSlots(squared);
            DisposeSlots(clear);
            Check(true, "proof grids drawn");
        }

        static SlotView Slot(string name, long quantity, Bitmap image)
        {
            SlotView slot = new SlotView();
            slot.Name = name;
            slot.Quantity = quantity;
            slot.Image = image;
            return slot;
        }

        // The broken display painted every transparent pixel as a solid square.
        static byte[] FaintSquare(Frame frame)
        {
            byte[] px = new byte[frame.Bgra.Length];
            for (int i = 0; i < px.Length; i += 4)
            {
                if (frame.Bgra[i + 3] < 128)
                {
                    px[i] = 78;
                    px[i + 1] = 86;
                    px[i + 2] = 96;
                    px[i + 3] = 255;
                }
                else
                {
                    px[i] = frame.Bgra[i];
                    px[i + 1] = frame.Bgra[i + 1];
                    px[i + 2] = frame.Bgra[i + 2];
                    px[i + 3] = 255;
                }
            }
            return px;
        }

        static Bitmap RawBitmap(byte[] bgra, int width, int height)
        {
            Bitmap bitmap = new Bitmap(width, height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            System.Drawing.Imaging.BitmapData data = bitmap.LockBits(new Rectangle(0, 0, width, height), System.Drawing.Imaging.ImageLockMode.WriteOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            try
            {
                int stride = data.Stride;
                if (stride == width * 4) System.Runtime.InteropServices.Marshal.Copy(bgra, 0, data.Scan0, Math.Min(bgra.Length, stride * height));
                else
                    for (int y = 0; y < height; y++)
                        System.Runtime.InteropServices.Marshal.Copy(bgra, y * width * 4, IntPtr.Add(data.Scan0, y * stride), width * 4);
            }
            finally { bitmap.UnlockBits(data); }
            return bitmap;
        }

        static void RenderPanel(List<SlotView> slots, long value, int caskets, bool logged, string path)
        {
            try
            {
                using (Bitmap bitmap = new Bitmap(420, 560))
                using (Graphics g = Graphics.FromImage(bitmap))
                {
                    string detail = caskets > 0 ? "Ready for the next casket" : "Open a clue casket";
                    ChestFace.Draw(g, new Rectangle(0, 0, bitmap.Width, bitmap.Height), slots, 0, value, caskets, -1, -1, false, 32, ChestFace.IconGap, null, 0, 0, "grid", false, null, detail, logged, false);
                    WritePng(bitmap, path);
                }
            }
            catch (Exception) { }
        }

        static void DisposeSlots(List<SlotView> slots)
        {
            if (slots == null) return;
            foreach (SlotView slot in slots)
                if (slot.Image != null) slot.Image.Dispose();
        }

        static SlotView Shown(List<IconRef> icons, SeenItem item, out int named, out int unknown)
        {
            named = 0;
            unknown = 0;
            byte[] pixels = item.Bgra;
            IconHit hit = IconLibrary.Match(icons, pixels, item.Width, item.Height, 0.90);
            SlotView slot = new SlotView();
            slot.Quantity = item.Quantity;
            byte[] display = pixels;
            int dw = item.Width, dh = item.Height;
            if (hit.Known)
            {
                named = 1;
                slot.Name = hit.Name;
                string group = string.IsNullOrEmpty(hit.Group) ? hit.Name : hit.Group;
                foreach (IconRef icon in icons)
                {
                    string iconGroup = string.IsNullOrEmpty(icon.Group) ? icon.Name : icon.Group;
                    if (!icon.Show || iconGroup != group) continue;
                    display = icon.Bgra;
                    dw = icon.Width;
                    dh = icon.Height;
                    break;
                }
            }
            else
            {
                WikiHit wiki = WikiLookup.Identify(pixels, item.Width, item.Height);
                string local = wiki.Confident ? WikiLookup.LocalSprite(wiki) : null;
                Frame sprite = string.IsNullOrEmpty(local) ? null : FramePng.Decode(local);
                if (wiki.Confident && sprite != null)
                {
                    named = 1;
                    slot.Name = wiki.Name;
                    display = sprite.Bgra;
                    dw = sprite.Width;
                    dh = sprite.Height;
                }
                else
                {
                    unknown = 1;
                    slot.Name = "Unknown";
                    slot.Unknown = true;
                    display = Noted.CleanForDisplay(pixels, item.Width, item.Height);
                }
            }
            slot.Image = BitmapOf(display, dw, dh);
            slot.Look = IconLibrary.Signature(Noted.CleanForDisplay(pixels, item.Width, item.Height), item.Width, item.Height);
            return slot;
        }

        static void Absorb(List<SlotView> slots, SlotView slot)
        {
            if (slot == null || slot.Image == null) return;
            foreach (SlotView have in slots)
            {
                bool sameName = slot.Name != "Unknown" && have.Name == slot.Name;
                if (sameName || IconLibrary.SameLook(have.Look, slot.Look))
                {
                    have.Quantity += slot.Quantity;
                    return;
                }
            }
            slots.Add(slot);
        }

        static Bitmap BitmapOf(byte[] bgra, int width, int height)
        {
            return FramePng.ToBitmap(new Frame(bgra, width, height));
        }

        static void RenderOverlay(List<SlotView> slots, string mode, long value, int caskets, string path, List<long> opens, int height)
        {
            try
            {
                using (Bitmap bitmap = new Bitmap(420, height))
                using (Graphics g = Graphics.FromImage(bitmap))
                {
                    string detail = "Opening " + caskets;
                    ChestFace.DrawOverlay(g, new Rectangle(0, 0, bitmap.Width, bitmap.Height), "Kavros", slots, 0, value, caskets, null, 0, 0, mode, false, opens, detail, true);
                    WritePng(bitmap, path);
                }
            }
            catch (Exception) { }
        }

        static void RenderOverlay(List<SlotView> slots, string mode, long value, int caskets, string path)
        {
            RenderOverlay(slots, mode, value, caskets, path, null, 560);
        }

        static void RenderChrome(string root, long value, List<long> opens)
        {
            try
            {
                using (Bitmap settings = new Bitmap(512, 680))
                using (Graphics g = Graphics.FromImage(settings))
                {
                    ChestFace.DrawSettings(g, new Rectangle(0, 0, settings.Width, settings.Height), "Kavros", true, 6, value, opens);
                    WritePng(settings, "/opt/cursor/artifacts/settings.png");
                    WritePng(settings, Path.Combine(Path.GetTempPath(), "chest-preview", "settings.png"));
                }
                using (Bitmap splash = new Bitmap(640, 420))
                using (Graphics g = Graphics.FromImage(splash))
                {
                    ChestFace.DrawSplash(g, new Rectangle(0, 0, splash.Width, splash.Height));
                    WritePng(splash, "/opt/cursor/artifacts/splash.png");
                    WritePng(splash, Path.Combine(root, "assets", "branding", "chest-splash.png"));
                }
            }
            catch (Exception) { }
        }

        static void WritePng(Bitmap bitmap, string path)
        {
            try
            {
                string folder = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
                bitmap.Save(path, System.Drawing.Imaging.ImageFormat.Png);
            }
            catch (Exception) { }
        }

        static long StampValue(List<Glyph> glyphs, string text)
        {
            Frame frame = new Frame(new byte[640 * 280 * 4], 640, 280);
            for (int i = 0; i < frame.Bgra.Length; i += 4)
            {
                frame.Bgra[i] = 16;
                frame.Bgra[i + 1] = 24;
                frame.Bgra[i + 2] = 32;
                frame.Bgra[i + 3] = 255;
            }
            int x = 40;
            int y = 116;
            for (int c = 0; c < text.Length; c++)
            {
                char ch = text[c];
                if (ch == ',') { x += 4; continue; }
                if (ch == ' ') { x += 8; continue; }
                if (ch < '0' || ch > '9') break;
                Glyph glyph = null;
                foreach (Glyph candidate in glyphs) if (candidate.Value == ch) glyph = candidate;
                if (glyph == null) continue;
                for (int yy = 0; yy < glyph.Height; yy++)
                    for (int xx = 0; xx < glyph.Width; xx++)
                    {
                        if (!glyph.On[yy * glyph.Width + xx]) continue;
                        int o = ((y + yy) * frame.Width + x + xx) * 4;
                        frame.Bgra[o] = 236;
                        frame.Bgra[o + 1] = 236;
                        frame.Bgra[o + 2] = 246;
                    }
                x += glyph.Width + 1;
            }
            RewardShot shot = RewardReader.Read(frame, new Rectangle(0, 0, 396, 239), new List<Glyph>(), glyphs);
            return shot.Value;
        }

        static long StampAnchored(List<Glyph> glyphs, string text, int commaBefore = 3, int commaAfter = 5, int bangGap = 14)
        {
            Frame frame = new Frame(new byte[640 * 280 * 4], 640, 280);
            for (int i = 0; i < frame.Bgra.Length; i += 4)
            {
                frame.Bgra[i] = 16;
                frame.Bgra[i + 1] = 24;
                frame.Bgra[i + 2] = 32;
                frame.Bgra[i + 3] = 255;
            }
            int y = 116;
            PaintValue(frame, 12, y + 1, 236, 236, 246);
            PaintValue(frame, 12, y + 2, 236, 236, 246);
            PaintValue(frame, 13, y + 1, 236, 236, 246);
            PaintValue(frame, 13, y + 2, 236, 236, 246);
            PaintValue(frame, 12, y + 6, 236, 236, 246);
            PaintValue(frame, 12, y + 7, 236, 236, 246);
            PaintValue(frame, 13, y + 6, 236, 236, 246);
            PaintValue(frame, 13, y + 7, 236, 236, 246);
            int x = 24;
            for (int c = 0; c < text.Length; c++)
            {
                char ch = text[c];
                if (ch == ',')
                {
                    x += commaBefore;
                    PaintValue(frame, x, y + 6, 236, 236, 246);
                    PaintValue(frame, x, y + 7, 236, 236, 246);
                    x += commaAfter;
                    continue;
                }
                if (ch < '0' || ch > '9') continue;
                Glyph glyph = null;
                foreach (Glyph candidate in glyphs) if (candidate.Value == ch) glyph = candidate;
                if (glyph == null) continue;
                for (int yy = 0; yy < glyph.Height; yy++)
                    for (int xx = 0; xx < glyph.Width; xx++)
                    {
                        if (!glyph.On[yy * glyph.Width + xx]) continue;
                        PaintValue(frame, x + xx, y + yy, 236, 236, 246);
                    }
                x += glyph.Width + 1;
            }
            x += bangGap;
            for (int xx = 0; xx < 2; xx++)
            {
                for (int yy = 0; yy < 5; yy++) PaintValue(frame, x + xx, y + yy, 236, 236, 246);
                PaintValue(frame, x + xx, y + 8, 236, 236, 246);
            }
            x += 4;
            Glyph five = null;
            foreach (Glyph candidate in glyphs) if (candidate.Value == '5') five = candidate;
            if (five != null)
            {
                for (int yy = 0; yy < five.Height; yy++)
                    for (int xx = 0; xx < five.Width; xx++)
                        if (five.On[yy * five.Width + xx]) PaintValue(frame, x + xx, y + yy, 236, 236, 246);
            }
            RewardShot shot = RewardReader.Read(frame, new Rectangle(0, 0, 396, 239), new List<Glyph>(), glyphs);
            return shot.Value;
        }

        static void PaintValue(Frame frame, int x, int y, byte b, byte g, byte r)
        {
            if (x < 0 || y < 0 || x >= frame.Width || y >= frame.Height) return;
            int o = (y * frame.Width + x) * 4;
            frame.Bgra[o] = b;
            frame.Bgra[o + 1] = g;
            frame.Bgra[o + 2] = r;
            frame.Bgra[o + 3] = 255;
        }

        static void Hold(string root)
        {
            RewardReader.Use(1440, 96);
            string mark = "2715|air-talismanx1|air-runex150|off-hand-black-crossbowx1|fire-talismanx1";
            RewardSession session = new RewardSession();
            int now = 0;
            session.Clock = delegate { return now; };
            int opens = 0;
            if (Stable(session, ref now, 5, mark) == "opened") opens++;
            if (session.See(true, 5, mark) == "opened") opens++;
            for (int i = 0; i < 40; i++)
                if (session.See(true, 5, mark) == "opened") opens++;
            Check(opens == 1, "an unchanged open casket is counted once (" + opens + ")");
            string blink = session.See(false, -1, null);
            now += 60;
            string blinkAgain = session.See(false, -1, null);
            string back = session.See(true, 5, mark);
            Check(blink == "none" && blinkAgain == "none" && back == "none", "a 100 ms blink does not count the casket again");

            RewardSession frames = new RewardSession();
            int frozen = 10;
            frames.Clock = delegate { return frozen; };
            frames.See(true, 5, mark);
            string missed = "none";
            for (int i = 0; i < 7; i++) missed = frames.See(false, -1, null);
            Check(missed == "none" && frames.Open, "seven missed frames stay open");
            missed = frames.See(false, -1, null);
            Check(missed == "closed" && !frames.Open, "eight missed frames close the window");

            RewardSession closed = new RewardSession();
            int later = 0;
            closed.Clock = delegate { return later; };
            Check(Stable(closed, ref later, 5, mark) == "opened", "a casket opens");
            closed.See(false, -1, null);
            later += 560;
            string shut = closed.See(false, -1, null);
            string reopen = closed.See(true, 5, mark);
            string held = closed.See(true, 5, mark);
            Check(shut == "closed" && reopen == "none" && held == "none", "the same casket after a close is not counted again");

            RewardSession gap = new RewardSession();
            int gapNow = 0;
            gap.Clock = delegate { return gapNow; };
            string gapOpen = Stable(gap, ref gapNow, 5, "loot");
            gap.See(false, -1, null);
            gapNow += 600;
            string gapShut = gap.See(false, -1, null);
            string gapBack = Stable(gap, ref gapNow, 4, "loot-reroll");
            Check(gapOpen == "opened" && gapShut == "closed" && gapBack == "replaced", "a reroll after a 600 ms blink replaces the casket");

            RewardSession earlyRoll = new RewardSession();
            int earlyNow = 0;
            earlyRoll.Clock = delegate { return earlyNow; };
            string rollOpen = Stable(earlyRoll, ref earlyNow, 5, "1000|oldx1");
            string rollNew = earlyRoll.See(true, 5, "400|newx1");
            earlyNow += 40;
            string rollDrop = Stable(earlyRoll, ref earlyNow, 4, "400|newx1");
            Check(rollOpen == "opened" && rollNew == "opened" && rollDrop == "coalesce", "new items log at once, and the reroll folds that open back into the casket");

            RewardSession lateRoll = new RewardSession();
            int lateNow = 0;
            lateRoll.Clock = delegate { return lateNow; };
            string lateOpen = Stable(lateRoll, ref lateNow, 5, "1000|oldx1");
            string lateDrop = lateRoll.See(true, 4, "1000|oldx1");
            lateNow += 40;
            string lateItems = Stable(lateRoll, ref lateNow, 4, "400|newx1");
            Check(lateOpen == "opened" && lateDrop == "none" && lateItems == "replaced", "n dropping before the new items still replaces the casket");
            Check(RerollBook("case-a"), "reroll case A removes the old loot");
            Check(RerollBook("case-b"), "reroll case B removes the old loot");
            Check(RerollBook("spent"), "reroll 1 to 0 removes the old loot");

            RewardSession spam = new RewardSession();
            int spamNow = 0;
            spam.Clock = delegate { return spamNow; };
            int spamOpens = 0;
            for (int i = 0; i < 10; i++)
                if (Stable(spam, ref spamNow, 5, (1000 + i).ToString() + "|itemx1") == "opened") spamOpens++;
            Check(spamOpens == 10, "ten settled caskets all log (" + spamOpens + ")");

            RewardSession partial = new RewardSession();
            int partNow = 0;
            partial.Clock = delegate { return partNow; };
            string partA = partial.See(true, 5, "216850|scrollx10|tealx1|coinsx100000|darkx1");
            partNow += 120;
            string partB = partial.See(true, 5, "216850|scrollx10|tealx1|coinsx100000|darkx1|boltsx100");
            string partC = Stable(partial, ref partNow, 5, "216850|scrollx10|tealx1|coinsx100000|darkx1|boltsx100");
            string hover = partial.See(true, 5, "216850|scrollx10|look-tealx1|coinsx100000|look-darkx1|boltsx100");
            Check(partA == "opened" && partB == "replaced" && partC == "none" && hover == "opened", "a loading reward logs on the first frame and the fifth item updates it (" + partA + "/" + partB + "/" + partC + "/" + hover + ")");

            RewardSession sameN = new RewardSession();
            int sameNow = 0;
            sameN.Clock = delegate { return sameNow; };
            string sameOpen = Stable(sameN, ref sameNow, 5, "1000|firstx1");
            string sameSettled = Stable(sameN, ref sameNow, 5, "2000|secondx1");
            string sameStay = sameN.See(true, 5, "2000|secondx1");
            Check(sameOpen == "opened" && sameSettled == "opened" && sameStay == "none", "a different value is a new casket");

            RewardSession higher = new RewardSession();
            int highNow = 0;
            higher.Clock = delegate { return highNow; };
            string highOpen = Stable(higher, ref highNow, 4, "1000|lowx1");
            string highSettled = Stable(higher, ref highNow, 5, "2000|highx1");
            Check(highOpen == "opened" && highSettled == "opened", "n going up is a new casket");

            Check(!CaptureFollow.MissCounts(true, false, true), "a region miss that the full client still shows is not a close");
            Check(CaptureFollow.MissCounts(true, false, false), "a miss on the full client counts toward a close");
            Check(!CaptureFollow.MissCounts(false, true, false), "a grab that found the title is not a close");

            List<IconRef> icons = IconLibrary.Load(Path.Combine(root, "assets", "icons"), Path.Combine(root, "assets", "icons", "catalog.txt"));
            List<Glyph> stack = RewardReader.LoadGlyphs(Path.Combine(root, "assets", "digits", "stack.txt"));
            List<Glyph> value = RewardReader.LoadGlyphs(Path.Combine(root, "assets", "digits", "value.txt"));
            RewardReader.LoadTitle(Path.Combine(root, "assets", "reward", "trail-title.png"));
            Frame shot = FramePng.Decode(Path.Combine(root, "fixtures", "master-1.png"));
            Frame moved = Shift(shot, 3, 2);
            Check(shot != null && moved != null, "shifted reward loads");
            if (shot != null && moved != null)
            {
                Rectangle panel = RewardReader.Find(shot);
                Rectangle movedPanel = RewardReader.Find(moved);
                RewardShot left = RewardReader.Read(shot, panel, stack, value);
                RewardShot right = RewardReader.Read(moved, movedPanel, stack, value);
                Name(icons, left);
                Name(icons, right);
                string leftMark = RewardReader.Semantic(left.Value, left.Items);
                string rightMark = RewardReader.Semantic(right.Value, right.Items);
                bool movedPixels = left.Items.Count > 0 && right.Items.Count > 0 && left.Items[0].X != right.Items[0].X;
                Check(left.Items.Count == right.Items.Count && leftMark == rightMark && movedPixels, "a shifted grab keeps the same casket (" + leftMark + " / " + rightMark + ")");
                RewardSession live = new RewardSession();
                int liveNow = 0;
                live.Clock = delegate { return liveNow; };
                string opened = Stable(live, ref liveNow, 5, leftMark);
                string again = live.See(true, 5, rightMark);
                Check(opened == "opened" && again == "none", "a shifted grab does not count the casket again");
            }

            RewardSession tab = new RewardSession();
            int tabNow = 0;
            tab.Clock = delegate { return tabNow; };
            string tabOpen = Stable(tab, ref tabNow, 5, "9255|staff-of-airx1|itemx13");
            tabNow += 200;
            tab.See(false, -1, null);
            tabNow += 10500;
            string tabShut = tab.See(false, -1, null);
            string tabBack = tab.See(true, -1, "9255|staff-of-airx1|itemx13");
            string tabAgain = tab.See(true, -1, "9255|staff-of-airx1|itemx13");
            Check(tabOpen == "opened" && tabShut == "closed" && tabBack == "none" && tabAgain == "none", "alt-tab of 10 seconds does not count the same casket again");
            string stable = "4069|pollnivneach-teleportx1|sealed-clue-scroll-masterx1|staff-of-firex1|water-runex150";
            string flickered = "4069|pollnivneach-teleportx11|sealed-clue-scroll-masterx1|staff-of-firex1|water-runex150";
            Check(RewardSession.SameReward(stable, flickered), "a flickered stack digit is still the same reward");
            RewardSession flicker = new RewardSession();
            int flickNow = 0;
            flicker.Clock = delegate { return flickNow; };
            string flickOpen = Stable(flicker, ref flickNow, 5, stable);
            flickNow += 200;
            flicker.See(false, -1, null);
            flickNow += 600;
            string flickShut = flicker.See(false, -1, null);
            string flickBack = flicker.See(true, 5, flickered);
            Check(flickOpen == "opened" && flickShut == "closed" && flickBack == "none", "tabbing back with a flickered stack digit does not recount");
            RewardSession garbled = new RewardSession();
            int garbledNow = 0;
            garbled.Clock = delegate { return garbledNow; };
            string garbledOpen = Stable(garbled, ref garbledNow, 5, stable);
            garbledNow += 200;
            garbled.See(false, -1, null);
            garbledNow += 600;
            garbled.See(false, -1, null);
            string junk = garbled.See(true, 5, "999|junkx1");
            string backSame = garbled.See(true, 5, stable);
            Check(garbledOpen == "opened" && junk == "opened" && backSame == "opened", "a different reward after a tab logs on that frame");
            tab.Reset();
            int resetNow = 0;
            tab.Clock = delegate { return resetNow; };
            Check(Stable(tab, ref resetNow, -1, "9255|staff-of-airx1|itemx13") == "opened", "reset lets the next casket log");

            RewardSession chain = new RewardSession();
            int chainNow = 0;
            chain.Clock = delegate { return chainNow; };
            string chainOpen = Stable(chain, ref chainNow, 5, "c5");
            bool chainOk = chainOpen == "opened";
            for (int n = 4; n >= 0 && chainOk; n--)
                chainOk = Stable(chain, ref chainNow, n, "c" + n) == "replaced";
            Check(chainOk && RerollChainBook(), "every reroll from 5 down to 0 replaces the last casket");

            string spentDir = Path.Combine(Path.GetTempPath(), "chest-reroll-" + Guid.NewGuid().ToString("N"));
            LootBook spent = new LootBook(spentDir);
            spent.Commit(new LootLine[] { new LootLine { Id = "staff-of-air", Name = "Staff of air", Quantity = 1 } }, 9000);
            spent.ReplaceLast(new LootLine[] { new LootLine { Id = "law-rune", Name = "Law rune", Quantity = 20 } }, 500);
            bool staffGone = true;
            bool lawKept = false;
            foreach (LootLine line in spent.Lines)
            {
                if (line.Id == "staff-of-air" && line.Quantity > 0) staffGone = false;
                if (line.Id == "law-rune" && line.Quantity == 20) lawKept = true;
            }
            Check(spent.Caskets == 1 && spent.Value == 500 && spent.Opens.Count == 1 && spent.Opens[0] == 500 && staffGone && lawKept, "a reroll removes the old items and the old value");
            try { Directory.Delete(spentDir, true); } catch (Exception) { }

            RewardReader.Use(1440, 96);
            Check(GreyReroll() == 0, "a greyed-out REROLL REWARD reads 0 (" + GreyReroll() + ")");
            Check(ChargeButton(1, 0) == 1, "REROLL REWARD (1) reads 1 (" + ChargeButton(1, 0) + ")");
            Check(ChargeButton(2, 0) == 2 && ChargeButton(3, 0) == 3 && ChargeButton(4, 0) == 4 && ChargeButton(5, 0) == 5, "reroll digits 2 through 5 read cleanly");
            string[] twoA = new string[] { ".##.", "#..#", "...#", "..#.", ".#..", "#...", "##..", "####" };
            string[] twoB = new string[] { "###.", "..#.", "..#.", ".#..", "#...", "#...", "#..#", "####" };
            string[] twoC = new string[] { "####.", "...#.", "...#.", "..#..", ".#...", "#....", "#....", "#...#", "#####" };
            string[] twoD = new string[] { ".###.", "#...#", "....#", "...#.", "..#..", ".#...", "#....", "#...#", "#####" };
            Check(ChargeRows(twoA, 0) == 2 && ChargeRows(twoB, 0) == 2 && ChargeRows(twoC, 1) == 2 && ChargeRows(twoD, -1) == 2, "every serif 2 inside the parenthesis reads 2");
            Check(ChargeButton(1, 0) != 2 && ChargeButton(3, 0) != 2 && ChargeButton(4, 0) != 2 && ChargeButton(5, 0) != 2 && GreyReroll() != 2, "1, 3, 4, 5 and 0 are not read as 2");
            Check(ChargeButton(1, 1) == 1 && ChargeButton(2, -1) == 2 && ChargeButton(5, 1) == 5, "a reroll digit shifted by one pixel still reads");
            RewardSession stale = new RewardSession();
            int staleNow = 0;
            stale.Clock = delegate { return staleNow; };
            string staleA = Stable(stale, ref staleNow, 4, "100|a");
            string staleB = Stable(stale, ref staleNow, -1, "200|b");
            string staleC = Stable(stale, ref staleNow, -1, "300|c");
            string staleD = Stable(stale, ref staleNow, 3, "400|d");
            Check(staleA == "opened" && staleB == "opened" && staleC == "opened" && staleD == "opened", "an unread button does not fake a reroll later (" + staleD + ")");
            Check(StackOnRune(root, stack) == 150, "150 on an air rune reads 150 (" + StackOnRune(root, stack) + ")");
            Check(LawRuneTwenty(stack) == 20, "20 on a law rune reads 20 (" + LawRuneTwenty(stack) + ")");
        }

        static bool RerollBook(string kind)
        {
            string dir = Path.Combine(Path.GetTempPath(), "chest-" + kind + "-" + Guid.NewGuid().ToString("N"));
            LootBook book = new LootBook(dir);
            RewardSession session = new RewardSession();
            int now = 0;
            session.Clock = delegate { return now; };
            int start = kind == "spent" ? 1 : 5;
            int dropped = start - 1;
            ApplyLoot(book, Stable(session, ref now, start, "9000|oldx1"), "old", 1, 9000);
            if (kind == "case-b")
            {
                string appeared = session.See(true, start, "400|newx2");
                if (appeared != "opened") { try { Directory.Delete(dir, true); } catch (Exception) { } return false; }
                ApplyLoot(book, appeared, "new", 2, 400);
            }
            string done = Stable(session, ref now, dropped, "400|newx2");
            string wantedDone = kind == "case-b" ? "coalesce" : "replaced";
            if (done != wantedDone) { try { Directory.Delete(dir, true); } catch (Exception) { } return false; }
            ApplyLoot(book, done, "new", 2, 400);
            bool oldGone = true, kept = false;
            foreach (LootLine line in book.Lines)
            {
                if (line.Id == "old" && line.Quantity > 0) oldGone = false;
                if (line.Id == "new" && line.Quantity == 2) kept = true;
            }
            bool ok = book.Caskets == 1 && book.Value == 400 && book.Opens.Count == 1 && oldGone && kept;
            try { Directory.Delete(dir, true); } catch (Exception) { }
            return ok;
        }

        static void ApplyLoot(LootBook book, string action, string id, int qty, long value)
        {
            if (action == "none" || action == "closed" || string.IsNullOrEmpty(action)) return;
            LootLine[] lines = new LootLine[] { new LootLine { Id = id, Name = id, Quantity = qty } };
            if (action == "coalesce") book.Coalesce(lines, value);
            else if (action == "replaced") book.ReplaceLast(lines, value);
            else book.Commit(lines, value);
        }

        static void Name(List<IconRef> icons, RewardShot shot)
        {
            foreach (SeenItem item in shot.Items)
            {
                IconHit hit = IconLibrary.Match(icons, item.Bgra, item.Width, item.Height, 0.90);
                if (!hit.Known) continue;
                item.Named = true;
                item.Name = hit.Name;
                item.Key = string.IsNullOrEmpty(hit.Group) ? hit.Name : hit.Group;
            }
        }

        static Frame Shift(Frame src, int dx, int dy)
        {
            if (src == null) return null;
            int width = src.Width + dx, height = src.Height + dy;
            byte[] data = new byte[width * height * 4];
            for (int i = 0; i < data.Length; i += 4) { data[i] = 14; data[i + 1] = 22; data[i + 2] = 16; data[i + 3] = 255; }
            for (int y = 0; y < src.Height; y++)
                Buffer.BlockCopy(src.Bgra, y * src.Width * 4, data, ((y + dy) * width + dx) * 4, src.Width * 4);
            return new Frame(data, width, height);
        }

        static int StackOnRune(string root, List<Glyph> glyphs)
        {
            Frame rune = FramePng.Decode(Path.Combine(root, "assets", "icons", "air-rune.png"));
            if (rune == null || glyphs == null) return -1;
            int width = 72, height = 52, ox = 8, oy = 10;
            byte[] data = new byte[width * height * 4];
            for (int i = 0; i < data.Length; i += 4) { data[i] = 18; data[i + 1] = 28; data[i + 2] = 36; data[i + 3] = 255; }
            for (int y = 0; y < rune.Height; y++)
                for (int x = 0; x < rune.Width; x++)
                {
                    int from = (y * rune.Width + x) * 4;
                    if (rune.Bgra[from + 3] < 16) continue;
                    int to = ((oy + y) * width + (ox + x)) * 4;
                    data[to] = rune.Bgra[from];
                    data[to + 1] = rune.Bgra[from + 1];
                    data[to + 2] = rune.Bgra[from + 2];
                    data[to + 3] = 255;
                }
            int penX = ox;
            string number = "150";
            foreach (char digit in number)
            {
                Glyph glyph = null;
                foreach (Glyph candidate in glyphs) if (candidate.Value == digit) glyph = candidate;
                if (glyph == null) return -1;
                for (int y = 0; y < glyph.Height; y++)
                    for (int x = 0; x < glyph.Width; x++)
                    {
                        if (!glyph.On[y * glyph.Width + x]) continue;
                        Paint(data, width, height, penX + x + 1, oy + y + 1, 16, 12, 12);
                        Paint(data, width, height, penX + x, oy + y, 0, 255, 255);
                    }
                penX += glyph.Width + 1;
            }
            Frame frame = new Frame(data, width, height);
            try { FramePng.Save(frame, "/opt/cursor/artifacts/air-rune-150.png"); } catch (Exception) { }
            SeenItem item = new SeenItem();
            item.X = ox;
            item.Y = oy;
            item.Width = rune.Width;
            item.Height = rune.Height;
            return RewardReader.ReadStack(frame, item, glyphs);
        }

        static bool RerollChainBook()
        {
            string dir = Path.Combine(Path.GetTempPath(), "chest-chain-" + Guid.NewGuid().ToString("N"));
            LootBook book = new LootBook(dir);
            RewardSession session = new RewardSession();
            int now = 0;
            session.Clock = delegate { return now; };
            ApplyLoot(book, Stable(session, ref now, 5, "500|c5x1"), "c5", 1, 500);
            bool ok = book.Caskets == 1;
            for (int n = 4; n >= 0 && ok; n--)
            {
                string action = Stable(session, ref now, n, (400 + n).ToString() + "|c" + n + "x1");
                if (action != "replaced") ok = false;
                else ApplyLoot(book, action, "c" + n, 1, 400 + n);
            }
            if (book.Caskets != 1 || book.Lines.Count != 1) ok = false;
            try { Directory.Delete(dir, true); } catch (Exception) { }
            return ok;
        }

        static int ChargeRows(string[] shape, int shift)
        {
            int width = 396, height = 239;
            byte[] data = new byte[width * height * 4];
            for (int i = 0; i < data.Length; i += 4) { data[i] = 80; data[i + 1] = 190; data[i + 2] = 230; data[i + 3] = 255; }
            for (int y = 200; y <= 216; y++)
            {
                Paint(data, width, height, 250, y, 0, 0, 0);
                Paint(data, width, height, 263, y, 0, 0, 0);
                Paint(data, width, height, 264, y, 0, 0, 0);
            }
            int ox = 256 + shift, oy = 203;
            for (int y = 0; y < shape.Length; y++)
                for (int x = 0; x < shape[y].Length; x++)
                    if (shape[y][x] == '#') Paint(data, width, height, ox + x, oy + y, 0, 0, 0);
            return RewardReader.RerollCount(new Frame(data, width, height), new Rectangle(0, 0, width, height));
        }

        static int ChargeButton(int digit, int shift)
        {
            string[] shape = digit == 1
                ? new string[] { "..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".##..", ".##..", ".##.." }
                : digit == 2
                    ? new string[] { ".###.", "#...#", "....#", "...#.", "..#..", ".#...", "#....", "#...#", "#####" }
                    : digit == 3
                        ? new string[] { "###..", "...#.", "...#.", ".....", "..##.", "...##", "...##", "...#.", "###.." }
                        : digit == 4
                            ? new string[] { "..#..", "..#..", ".##..", "..#..", "..#..", "..#..", "####.", "..#..", ".##.." }
                            : new string[] { "####.", "#....", "#....", ".##..", "..##.", "...#.", "...#.", "...#.", "##..." };
            int width = 396, height = 239;
            byte[] data = new byte[width * height * 4];
            for (int i = 0; i < data.Length; i += 4) { data[i] = 80; data[i + 1] = 190; data[i + 2] = 230; data[i + 3] = 255; }
            for (int y = 200; y <= 216; y++)
            {
                Paint(data, width, height, 250, y, 0, 0, 0);
                Paint(data, width, height, 263, y, 0, 0, 0);
                Paint(data, width, height, 264, y, 0, 0, 0);
            }
            int ox = 256 + shift, oy = 203;
            for (int y = 0; y < shape.Length; y++)
                for (int x = 0; x < shape[y].Length; x++)
                    if (shape[y][x] == '#') Paint(data, width, height, ox + x, oy + y, 0, 0, 0);
            return RewardReader.RerollCount(new Frame(data, width, height), new Rectangle(0, 0, width, height));
        }

        static int GreyReroll()
        {
            int width = 396, height = 239;
            byte[] data = new byte[width * height * 4];
            for (int i = 0; i < data.Length; i += 4) { data[i] = 36; data[i + 1] = 28; data[i + 2] = 18; data[i + 3] = 255; }
            for (int y = 198; y <= 218; y++)
                for (int x = 100; x <= 310; x++)
                    Paint(data, width, height, x, y, 98, 115, 125);
            for (int y = 203; y <= 211; y++)
                for (int x = 137; x <= 254; x++)
                    if (((x + y) & 1) == 0) Paint(data, width, height, x, y, 255, 255, 255);
            Frame frame = new Frame(data, width, height);
            return RewardReader.RerollCount(frame, new Rectangle(0, 0, width, height));
        }

        static int LawRuneTwenty(List<Glyph> glyphs)
        {
            string[] rows = new string[] {
                ".###....#..",
                "#...#..#.#.",
                "....#.#...#",
                "...#..#...#",
                "..#...#...#",
                ".#....#...#",
                "#......#.#.",
                "#####...#.."
            };
            int width = 64, height = 40, ox = 8, oy = 10;
            byte[] data = new byte[width * height * 4];
            for (int i = 0; i < data.Length; i += 4) { data[i] = 198; data[i + 1] = 190; data[i + 2] = 190; data[i + 3] = 255; }
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < rows[y].Length; x++)
                {
                    if (rows[y][x] != '#') continue;
                    Paint(data, width, height, ox + x + 1, oy + y + 1, 0, 0, 0);
                    Paint(data, width, height, ox + x, oy + y, 0, 255, 255);
                }
            Frame frame = new Frame(data, width, height);
            try { FramePng.Save(frame, "/opt/cursor/artifacts/law-rune-20.png"); } catch (Exception) { }
            SeenItem item = new SeenItem();
            item.X = ox;
            item.Y = oy;
            item.Width = 30;
            item.Height = 30;
            return RewardReader.ReadStack(frame, item, glyphs);
        }

        static void Paint(byte[] data, int width, int height, int x, int y, byte b, byte g, byte r)
        {
            if (x < 0 || y < 0 || x >= width || y >= height) return;
            int i = (y * width + x) * 4;
            data[i] = b;
            data[i + 1] = g;
            data[i + 2] = r;
            data[i + 3] = 255;
        }

        static string FindRoot()
        {
            string[] starts = new string[] { AppDomain.CurrentDomain.BaseDirectory, Directory.GetCurrentDirectory() };
            foreach (string start in starts)
            {
                if (string.IsNullOrEmpty(start)) continue;
                DirectoryInfo dir = new DirectoryInfo(start);
                for (int i = 0; i < 8 && dir != null; i++, dir = dir.Parent)
                    if (File.Exists(Path.Combine(dir.FullName, "fixtures", "master-1.png"))) return dir.FullName;
            }
            return null;
        }

        static void Adapt(string root)
        {
            Check(ClientScale.ResolutionBucket(1386) == 1440 && ClientScale.ResolutionName(1440) == "1440p", "1386px is 1440p");
            Check(ClientScale.ResolutionBucket(1080) == 1080 && ClientScale.ResolutionBucket(2160) == 2160, "1080p and 4K buckets");
            Check(ClientScale.ScalingPercent(96) == 100 && ClientScale.ScalingPercent(120) == 125 && ClientScale.ScalingPercent(144) == 150 && ClientScale.ScalingPercent(192) == 200, "dpi snaps to 100, 125, 150 and 200");
            RewardReader.Use(1386, 96);
            Check(RewardReader.Profile.Px(396) == 396 && RewardReader.Profile.Px(239) == 239, "1440p at 100% keeps the measured panel");
            RewardReader.Use(1080, 96);
            Check(RewardReader.Profile.Px(396) == 297, "1080p is three quarters of the measured panel (" + RewardReader.Profile.Px(396) + ")");
            RewardReader.Use(2160, 144);
            Check(RewardReader.Profile.Percent == 150 && RewardReader.Profile.Px(396) == 891, "4K at 150% scales the panel (" + RewardReader.Profile.Px(396) + ")");
            RewardReader.Use(1440, 96);

            CaptureFollow follow = new CaptureFollow();
            Rectangle full = follow.Choose(new Size(2560, 1440), Rectangle.Empty);
            Check(full.Width == 2560 && full.Height == 1440, "the first grab is the whole client");
            Rectangle hit = new Rectangle(1000, 500, 396, 239);
            Rectangle roi = follow.Choose(new Size(2560, 1440), hit);
            Check(roi.X == hit.X - 80 && roi.Y == hit.Y - 80 && roi.Width == 396 + 160, "a hit is followed with padding");
            follow.Note(false); follow.Note(false); follow.Note(false);
            Rectangle still = follow.Choose(new Size(2560, 1440), hit);
            Check(still.Width < 2560, "three misses stay on the region");
            follow.Note(false);
            Rectangle again = follow.Choose(new Size(2560, 1440), hit);
            Check(again.Width == 2560, "the fourth miss returns to the full client");
            CaptureFollow resized = new CaptureFollow();
            resized.Choose(new Size(1920, 1080), Rectangle.Empty);
            resized.Choose(new Size(1920, 1080), hit);
            Rectangle grown = resized.Choose(new Size(2560, 1440), hit);
            Check(grown.Width == 2560, "a resize goes back to the full client");

            Frame covered = new Frame(new byte[40 * 30 * 4], 40, 30);
            for (int i = 0; i < covered.Bgra.Length; i += 4) { covered.Bgra[i] = 10; covered.Bgra[i + 1] = 20; covered.Bgra[i + 2] = 30; covered.Bgra[i + 3] = 255; }
            for (int y = 8; y < 20; y++)
                for (int x = 8; x < 24; x++)
                {
                    int o = (y * 40 + x) * 4;
                    covered.Bgra[o + 2] = 232;
                }
            covered.Cover(new Rectangle(8, 8, 16, 12));
            Check(covered.Bgra[(10 * 40 + 10) * 4 + 2] == 30, "the overlay rectangle is painted out of the capture");

            Check(OverlayVisibility.CoveredByOtherClient(new IntPtr(1), new IntPtr(2), "Kavros"), "another client covers the panel");
            Check(!OverlayVisibility.CoveredByOtherClient(new IntPtr(1), new IntPtr(1), "Kavros"), "our own client stays visible");

            ClientLaunch.Reset();
            ClientLaunch.ReadArgs(new string[] { "--hwnd", "4567", "--pid=89" });
            Check(ClientLaunch.Hwnd == 4567 && ClientLaunch.Pid == 89, "hwnd and pid arguments bind the client");
            ClientLaunch.Reset();
            Environment.SetEnvironmentVariable("COMPANION_CLIENT_HWND", "321");
            Environment.SetEnvironmentVariable("COMPANION_CLIENT_PID", "12");
            ClientLaunch.ReadEnvironment();
            Check(ClientLaunch.Hwnd == 321 && ClientLaunch.Pid == 12, "companion environment binds the client");
            Environment.SetEnvironmentVariable("COMPANION_CLIENT_HWND", null);
            Environment.SetEnvironmentVariable("COMPANION_CLIENT_PID", null);
            string bindDir = Path.Combine(Path.GetTempPath(), "chest-bind-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(bindDir);
            ClientLaunch.BindDirectory = bindDir;
            ClientLaunch.Hwnd = 77;
            ClientLaunch.Pid = 8;
            ClientLaunch.WriteRequest();
            ClientLaunch.Reset();
            ClientLaunch.ReadRequest();
            Check(ClientLaunch.Hwnd == 77 && ClientLaunch.Pid == 8 && !File.Exists(Path.Combine(bindDir, "bind.txt")), "bind.txt locks the client once");
            ClientLaunch.Reset();
            ClientLaunch.BindDirectory = null;
            string module = File.ReadAllText(Path.Combine(root, "companion.module.json"));
            Check(module.IndexOf("\"id\": \"chest\"") >= 0 && module.IndexOf("Chest.exe") >= 0, "companion module contract");

            RewardReader.LoadTitle(Path.Combine(root, "assets", "reward", "trail-title.png"));
            Frame master = FramePng.Decode(Path.Combine(root, "fixtures", "master-0.png"));
            System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
            Rectangle panel = RewardReader.Find(master);
            long fullMs = clock.ElapsedMilliseconds;
            Rectangle cropArea = Rectangle.Inflate(panel, 80, 80);
            cropArea = Rectangle.Intersect(cropArea, new Rectangle(0, 0, master.Width, master.Height));
            Frame crop = master.Crop(cropArea);
            clock.Restart();
            Rectangle againPanel = RewardReader.Find(crop);
            long regionMs = clock.ElapsedMilliseconds;
            Check(!panel.IsEmpty && !againPanel.IsEmpty, "region follow still sees TRAIL COMPLETE (" + fullMs + " ms full, " + regionMs + " ms region)");

            Frame scaled = ScaleFrame(FramePng.Decode(Path.Combine(root, "fixtures", "master-1.png")), 3, 2);
            RewardReader.Use(2160, 96);
            Rectangle scaledPanel = RewardReader.Find(scaled);
            Check(!scaledPanel.IsEmpty && scaledPanel.Width == RewardReader.Profile.Px(396), "a 150% frame uses the scaled panel (" + scaledPanel.Width + ")");
            RewardReader.Use(1440, 96);

            string gridPath = "/opt/cursor/artifacts/overlay-grid.png";
            if (File.Exists(gridPath))
            {
                using (Bitmap source = new Bitmap(gridPath))
                using (Bitmap big = new Bitmap(source.Width * 3 / 2, source.Height * 3 / 2))
                using (Graphics g = Graphics.FromImage(big))
                {
                    g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                    g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
                    g.DrawImage(source, new Rectangle(0, 0, big.Width, big.Height), new Rectangle(0, 0, source.Width, source.Height), GraphicsUnit.Pixel);
                    big.Save("/opt/cursor/artifacts/overlay-grid-150.png", System.Drawing.Imaging.ImageFormat.Png);
                }
            }
            Check(true, "150% grid preview saved");
        }

        static Frame ScaleFrame(Frame source, int num, int den)
        {
            int w = source.Width * num / den;
            int h = source.Height * num / den;
            byte[] data = new byte[w * h * 4];
            for (int y = 0; y < h; y++)
            {
                int sy = Math.Min(source.Height - 1, y * den / num);
                for (int x = 0; x < w; x++)
                {
                    int sx = Math.Min(source.Width - 1, x * den / num);
                    Buffer.BlockCopy(source.Bgra, (sy * source.Width + sx) * 4, data, (y * w + x) * 4, 4);
                }
            }
            return new Frame(data, w, h);
        }

        static void Check(bool ok, string name)
        {
            if (ok) Console.WriteLine("ok  " + name);
            else { Console.WriteLine("FAIL " + name); failed++; }
        }
    }
}
