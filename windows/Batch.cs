using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace ChainRescue
{
    // One temporary batch starts with the first recognized WeChat copy.
    internal sealed class Batch
    {
        private static readonly Regex Header = new Regex(@"^[ \t]*#[ \t]*接龙[ \t]*\r?$", RegexOptions.Multiline);
        private static readonly Regex Numbered = new Regex(
            @"^[ \t]*(?:[（(]\d+[）)]|\d+(?:[.．:：](?!\d)|[、)）]|[ \t])|[①-⑳])[ \t]*\S",
            RegexOptions.Multiline);
        private readonly List<string> lists = new List<string>();
        private DateTime expires;

        public int Count { get { return lists.Count; } }

        public bool Expire(DateTime now)
        {
            if (Count == 0 || now < expires) return false;
            Clear();
            return true;
        }

        public void Clear() { lists.Clear(); }
        public string[] Snapshot() { return lists.ToArray(); }

        public bool Add(string text, DateTime now)
        {
            Expire(now);
            if (String.IsNullOrWhiteSpace(text) || text.Length > 32768) return false;
            string raw = text.Trim().Replace("\r\n", "\n").Replace('\r', '\n');
            var headers = Header.Matches(raw);
            var additions = new List<string>();
            if (headers.Count == 0)
            {
                if (Numbered.Matches(raw).Count < 2) return false;
                additions.Add(raw);
            }
            for (int i = 0; i < headers.Count; i++)
            {
                int start = headers[i].Index;
                int end = i + 1 < headers.Count ? headers[i + 1].Index : raw.Length;
                string part = raw.Substring(start, end - start).Trim();
                if (part.Contains("\n")) additions.Add(part);
            }
            var unique = additions.FindAll(item => !lists.Contains(item));
            if (unique.Count == 0) return false;
            if (Count + unique.Count > 20) throw new InvalidOperationException("每批最多合并 20 份接龙");
            if (Count == 0) expires = now.AddMinutes(2);
            foreach (string item in unique)
            {
                if (!lists.Contains(item)) lists.Add(item);
            }
            return true;
        }
    }
}
