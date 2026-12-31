using System;
using System.Collections.Generic;
using System.Text;

namespace AnirTrim
{
    /// <summary>
    /// Matching a package the way Windows names it. Get-AppxPackage can hand back a plain
    /// name (Microsoft.BingWeather), a family name (Microsoft.BingWeather_8wekyb3d8bbwe) or
    /// a full name (Microsoft.BingWeather_4.25.20211.0_x64__8wekyb3d8bbwe), depending on the
    /// field and the build. Comparing those strings directly is why installed apps looked
    /// absent, so everything is compared on the part before the first underscore.
    /// </summary>
    public static class AppxMatcher
    {
        public class Package
        {
            public string Name = "";
            public string Family = "";
            public string Full = "";

            public Package() { }

            public Package(string name, string family, string full)
            {
                Name = name;
                Family = family;
                Full = full;
            }

            public string Best
            {
                get
                {
                    if (!string.IsNullOrEmpty(Full)) return Full;
                    if (!string.IsNullOrEmpty(Family)) return Family;
                    return Name;
                }
            }
        }

        /// <summary>Microsoft.BingWeather_4.25..._x64__8wekyb3d8bbwe becomes microsoft.bingweather</summary>
        public static string Base(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            string s = name.Trim();
            int cut = s.IndexOf('_');
            if (cut > 0) s = s.Substring(0, cut);
            return s.Trim().ToLowerInvariant();
        }

        public static bool IsMatch(string candidate, string pattern)
        {
            if (string.IsNullOrEmpty(candidate) || string.IsNullOrEmpty(pattern)) return false;
            string c = Base(candidate);
            string p = Base(pattern);
            if (c.Length == 0 || p.Length == 0) return false;
            if (p.IndexOf('*') < 0 && p.IndexOf('?') < 0)
                return string.Equals(c, p, StringComparison.Ordinal);
            return Wildcard(c, p);
        }

        public static bool AnyMatch(Package p, string pattern)
        {
            if (p == null) return false;
            return IsMatch(p.Name, pattern) || IsMatch(p.Family, pattern) || IsMatch(p.Full, pattern);
        }

        /// <summary>The package the pattern really points at, or null.</summary>
        public static Package Resolve(IEnumerable<Package> packages, string pattern)
        {
            if (packages == null || string.IsNullOrEmpty(pattern)) return null;
            foreach (Package p in packages)
                if (AnyMatch(p, pattern)) return p;
            return null;
        }

        public static List<Package> All(IEnumerable<Package> packages, string pattern)
        {
            List<Package> found = new List<Package>();
            if (packages == null || string.IsNullOrEmpty(pattern)) return found;
            foreach (Package p in packages)
                if (AnyMatch(p, pattern)) found.Add(p);
            return found;
        }

        static bool Wildcard(string text, string pattern)
        {
            // Small, allocation-light wildcard: * and ?.
            int t = 0, p = 0, star = -1, mark = 0;
            while (t < text.Length)
            {
                if (p < pattern.Length && (pattern[p] == '?' || pattern[p] == text[t]))
                {
                    t++;
                    p++;
                }
                else if (p < pattern.Length && pattern[p] == '*')
                {
                    star = p++;
                    mark = t;
                }
                else if (star >= 0)
                {
                    p = star + 1;
                    t = ++mark;
                }
                else return false;
            }
            while (p < pattern.Length && pattern[p] == '*') p++;
            return p == pattern.Length;
        }
    }
}
