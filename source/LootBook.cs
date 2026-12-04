using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Chest
{
    internal sealed class LootLine
    {
        public string Id = "";
        public string Name = "Unknown";
        public long Quantity;
        public bool Unknown;
    }

    internal sealed class LootCommit
    {
        public long Value;
        public readonly List<LootLine> Items = new List<LootLine>();
    }

    // One combined chest. A commit is the reward that was on screen when the
    // panel closed, after any rerolls.
    internal sealed class LootBook
    {
        public int Caskets;
        public long Value;
        public int LifetimeCaskets;
        public long LifetimeValue;
        public LootCommit Last;
        LootCommit previous;
        public readonly List<LootLine> Lines = new List<LootLine>();
        public readonly List<LootLine> LifetimeLines = new List<LootLine>();
        public readonly List<long> Opens = new List<long>();
        readonly string root;

        public LootBook(string root) { this.root = root; }

        public string TotalsPath { get { return Path.Combine(root, "totals.json"); } }
        public string LifetimePath { get { return Path.Combine(root, "lifetime.json"); } }
        public string UnknownDirectory { get { return Path.Combine(root, "unknown"); } }

        // A new process starts a blank session. History and the lifetime chest stay.
        public void Load()
        {
            Lines.Clear();
            Caskets = 0;
            Value = 0;
            Last = null;
            previous = null;
            LifetimeLines.Clear();
            LifetimeCaskets = 0;
            LifetimeValue = 0;
            Opens.Clear();
            try
            {
                if (File.Exists(LifetimePath)) AbsorbLifetime(File.ReadAllText(LifetimePath, Encoding.UTF8));
                else if (File.Exists(TotalsPath))
                {
                    AbsorbLifetime(File.ReadAllText(TotalsPath, Encoding.UTF8));
                    SaveLifetime();
                }
            }
            catch (Exception ex) { CrashLog.Write(ex); }
            LoadOpens();
        }

        void AbsorbLifetime(string json)
        {
            Lines.Clear();
            Caskets = 0;
            Value = 0;
            Parse(json);
            LifetimeCaskets = Caskets;
            LifetimeValue = Value;
            LifetimeLines.Clear();
            LifetimeLines.AddRange(Lines);
            Lines.Clear();
            Caskets = 0;
            Value = 0;
            Last = null;
            previous = null;
        }

        string HistoryPath { get { return Path.Combine(root, "history.txt"); } }

        void LoadOpens()
        {
            Opens.Clear();
            if (!File.Exists(HistoryPath)) return;
            try
            {
                foreach (string line in File.ReadAllLines(HistoryPath))
                {
                    long value;
                    if (long.TryParse(line.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
                        Opens.Add(value);
                }
            }
            catch (Exception ex) { CrashLog.Write(ex); }
        }

        void SaveOpens()
        {
            StringBuilder text = new StringBuilder();
            for (int i = 0; i < Opens.Count; i++)
            {
                if (i > 0) text.Append("\r\n");
                text.Append(Opens[i].ToString(CultureInfo.InvariantCulture));
            }
            text.Append("\r\n");
            File.WriteAllText(HistoryPath, text.ToString(), Encoding.UTF8);
        }

        public void Commit(IList<LootLine> items, long value)
        {
            if (items == null || items.Count == 0) return;
            Add(items);
            Caskets++;
            Value += value;
            previous = Clone(Last);
            Last = Snapshot(items, value);
            Opens.Add(value);
            AddLifetime(items, value, true);
            Save();
        }

        // Same open window, new reroll: swap the previous items for these.
        public void ReplaceLast(IList<LootLine> items, long value)
        {
            if (Last == null)
            {
                Commit(items, value);
                return;
            }
            LootCommit old = Last;
            Subtract(old.Items);
            Value -= old.Value;
            if (Value < 0) Value = 0;
            Add(items);
            Value += value;
            Last = Snapshot(items, value);
            if (Opens.Count > 0) Opens[Opens.Count - 1] = value;
            else Opens.Add(value);
            SubLifetime(old.Items, old.Value, false);
            AddLifetime(items, value, false);
            Save();
        }

        public bool UndoLast()
        {
            if (Last == null) return false;
            SubLifetime(Last.Items, Last.Value, true);
            Subtract(Last.Items);
            if (Caskets > 0) Caskets--;
            Value -= Last.Value;
            if (Value < 0) Value = 0;
            Last = null;
            previous = null;
            if (Opens.Count > 0) Opens.RemoveAt(Opens.Count - 1);
            Save();
            return true;
        }

        // The new items were logged a moment too soon, before n dropped.
        // Drop that extra casket, then replace the one before it.
        public void Coalesce(IList<LootLine> items, long value)
        {
            if (Last != null)
            {
                LootCommit extra = Last;
                Subtract(extra.Items);
                Value -= extra.Value;
                if (Value < 0) Value = 0;
                if (Caskets > 0) Caskets--;
                if (Opens.Count > 0) Opens.RemoveAt(Opens.Count - 1);
                SubLifetime(extra.Items, extra.Value, true);
            }
            Last = previous;
            previous = null;
            ReplaceLast(items, value);
        }

        public void Reset()
        {
            Lines.Clear();
            LifetimeLines.Clear();
            Opens.Clear();
            Caskets = 0;
            Value = 0;
            LifetimeCaskets = 0;
            LifetimeValue = 0;
            Last = null;
            previous = null;
            Save();
        }

        // A background lookup named an item that was saved as Unknown.
        public bool RenameUnknown(string oldId, string newId, string newName, int seenQuantity)
        {
            if (string.IsNullOrEmpty(oldId) || string.IsNullOrEmpty(newId) || string.IsNullOrEmpty(newName)) return false;
            if (!WikiLookup.AllowRename(seenQuantity, newName)) return false;
            LootLine line = Find(oldId);
            if (line == null || !line.Unknown) return false;
            LootLine existing = Find(newId);
            if (existing != null && existing != line)
            {
                existing.Quantity += line.Quantity;
                existing.Name = newName;
                existing.Unknown = false;
                Lines.Remove(line);
            }
            else
            {
                line.Id = newId;
                line.Name = newName;
                line.Unknown = false;
            }
            RenameId(Last == null ? null : Last.Items, oldId, newId, newName);
            RenameId(LifetimeLines, oldId, newId, newName);
            Save();
            return true;
        }

        static void RenameId(IList<LootLine> items, string oldId, string newId, string newName)
        {
            if (items == null) return;
            foreach (LootLine item in items)
            {
                if (item.Id != oldId) continue;
                item.Id = newId;
                item.Name = newName;
                item.Unknown = false;
            }
        }

        void Add(IList<LootLine> items)
        {
            foreach (LootLine item in items)
            {
                LootLine line = Find(item.Id);
                if (line == null)
                {
                    line = new LootLine { Id = item.Id, Name = item.Name, Unknown = item.Unknown };
                    Lines.Add(line);
                }
                line.Quantity += item.Quantity;
            }
        }

        void Subtract(IList<LootLine> items)
        {
            if (items == null) return;
            foreach (LootLine item in items)
            {
                LootLine line = Find(item.Id);
                if (line == null) continue;
                line.Quantity -= item.Quantity;
                if (line.Quantity <= 0) Lines.Remove(line);
            }
        }

        LootLine Find(string id)
        {
            return FindIn(Lines, id);
        }

        static LootLine FindIn(IList<LootLine> lines, string id)
        {
            if (lines == null) return null;
            foreach (LootLine existing in lines)
                if (existing.Id == id) return existing;
            return null;
        }

        static LootCommit Clone(LootCommit source)
        {
            if (source == null) return null;
            LootCommit copy = new LootCommit();
            copy.Value = source.Value;
            foreach (LootLine item in source.Items)
                copy.Items.Add(new LootLine { Id = item.Id, Name = item.Name, Quantity = item.Quantity, Unknown = item.Unknown });
            return copy;
        }

        static LootCommit Snapshot(IList<LootLine> items, long value)
        {
            LootCommit commit = new LootCommit();
            commit.Value = value;
            foreach (LootLine item in items)
                commit.Items.Add(new LootLine { Id = item.Id, Name = item.Name, Quantity = item.Quantity, Unknown = item.Unknown });
            return commit;
        }

        void AddLifetime(IList<LootLine> items, long value, bool casket)
        {
            if (items == null) return;
            foreach (LootLine item in items)
            {
                LootLine line = FindIn(LifetimeLines, item.Id);
                if (line == null)
                {
                    line = new LootLine { Id = item.Id, Name = item.Name, Unknown = item.Unknown };
                    LifetimeLines.Add(line);
                }
                line.Quantity += item.Quantity;
                if (!string.IsNullOrEmpty(item.Name) && item.Name != "Unknown") line.Name = item.Name;
                line.Unknown = item.Unknown && line.Unknown;
            }
            LifetimeValue += value;
            if (casket) LifetimeCaskets++;
        }

        void SubLifetime(IList<LootLine> items, long value, bool casket)
        {
            if (items != null)
            {
                foreach (LootLine item in items)
                {
                    LootLine line = FindIn(LifetimeLines, item.Id);
                    if (line == null) continue;
                    line.Quantity -= item.Quantity;
                    if (line.Quantity <= 0) LifetimeLines.Remove(line);
                }
            }
            LifetimeValue -= value;
            if (LifetimeValue < 0) LifetimeValue = 0;
            if (casket && LifetimeCaskets > 0) LifetimeCaskets--;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(root);
                File.WriteAllText(TotalsPath, Format(Caskets, Value, Lines), Encoding.UTF8);
                SaveLifetime();
                SaveOpens();
            }
            catch (Exception ex) { CrashLog.Write(ex); }
        }

        void SaveLifetime()
        {
            Directory.CreateDirectory(root);
            File.WriteAllText(LifetimePath, Format(LifetimeCaskets, LifetimeValue, LifetimeLines), Encoding.UTF8);
        }

        static string Format(int caskets, long value, IList<LootLine> lines)
        {
            StringBuilder json = new StringBuilder();
            json.Append("{\r\n  \"caskets\": ").Append(caskets.ToString(CultureInfo.InvariantCulture));
            json.Append(",\r\n  \"value\": ").Append(value.ToString(CultureInfo.InvariantCulture));
            json.Append(",\r\n  \"items\": [");
            int count = lines == null ? 0 : lines.Count;
            for (int i = 0; i < count; i++)
            {
                LootLine line = lines[i];
                if (i > 0) json.Append(',');
                json.Append("\r\n    {\"id\": \"").Append(Escape(line.Id));
                json.Append("\", \"name\": \"").Append(Escape(line.Name));
                json.Append("\", \"qty\": ").Append(line.Quantity.ToString(CultureInfo.InvariantCulture));
                json.Append(", \"unknown\": ").Append(line.Unknown ? "true" : "false").Append('}');
            }
            if (count > 0) json.Append("\r\n  ");
            json.Append("]\r\n}\r\n");
            return json.ToString();
        }

        void Parse(string json)
        {
            Caskets = ReadInt(json, "caskets");
            Value = ReadLong(json, "value");
            int cursor = 0;
            while (true)
            {
                int idAt = json.IndexOf("\"id\"", cursor, StringComparison.Ordinal);
                if (idAt < 0) break;
                LootLine line = new LootLine();
                line.Id = ReadString(json, idAt);
                int nameAt = json.IndexOf("\"name\"", idAt, StringComparison.Ordinal);
                line.Name = nameAt < 0 ? line.Id : ReadString(json, nameAt);
                int qtyAt = json.IndexOf("\"qty\"", idAt, StringComparison.Ordinal);
                line.Quantity = qtyAt < 0 ? 0 : ReadLongAt(json, qtyAt);
                int unknownAt = json.IndexOf("\"unknown\"", idAt, StringComparison.Ordinal);
                line.Unknown = unknownAt >= 0 && json.IndexOf("true", unknownAt, StringComparison.Ordinal) >= 0 && json.IndexOf("true", unknownAt, StringComparison.Ordinal) < unknownAt + 20;
                Lines.Add(line);
                cursor = idAt + 4;
            }
        }

        static int ReadInt(string json, string key)
        {
            long value = ReadLong(json, key);
            return value > int.MaxValue ? int.MaxValue : (int)value;
        }
        static long ReadLong(string json, string key)
        {
            int at = json.IndexOf("\"" + key + "\"", StringComparison.Ordinal);
            return at < 0 ? 0 : ReadLongAt(json, at);
        }
        static long ReadLongAt(string json, int at)
        {
            int colon = json.IndexOf(':', at);
            if (colon < 0) return 0;
            int i = colon + 1;
            while (i < json.Length && (json[i] == ' ' || json[i] == '\r' || json[i] == '\n')) i++;
            int start = i;
            if (i < json.Length && json[i] == '-') i++;
            while (i < json.Length && json[i] >= '0' && json[i] <= '9') i++;
            long value;
            return long.TryParse(json.Substring(start, i - start), NumberStyles.Integer, CultureInfo.InvariantCulture, out value) ? value : 0;
        }
        static string ReadString(string json, int keyAt)
        {
            int colon = json.IndexOf(':', keyAt);
            int quote = json.IndexOf('"', colon + 1);
            if (quote < 0) return "";
            int end = json.IndexOf('"', quote + 1);
            if (end < 0) return "";
            return json.Substring(quote + 1, end - quote - 1).Replace("\\\"", "\"").Replace("\\\\", "\\");
        }
        static string Escape(string text)
        {
            return (text ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");
        }
    }
}
