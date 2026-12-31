using System;
using System.Collections.Generic;
using System.IO;
using AnirTrim;

class Program
{
    static int failures = 0;

    static void Check(string label, bool ok, string detail)
    {
        Console.WriteLine((ok ? "PASS  " : "FAIL  ") + label.PadRight(46) + detail);
        if (!ok) failures++;
    }

    static void Main()
    {
        List<AppxMatcher.Package> pkgs = new List<AppxMatcher.Package>();
        foreach (string line in File.ReadAllLines("dump.tsv"))
        {
            if (line.Trim().Length == 0) continue;
            string[] f = line.Split('\t');
            pkgs.Add(new AppxMatcher.Package(f[0], f[1], f[2]));
        }
        Console.WriteLine("packages in dump: " + pkgs.Count);
        Console.WriteLine();

        // Every app row the program offers, with the pattern it uses.
        string[,] apps = new string[,]
        {
            {"Microsoft.BingWeather","yes"},{"Microsoft.BingNews","yes"},
            {"Microsoft.GetHelp","yes"},{"Microsoft.Getstarted","yes"},
            {"Microsoft.MicrosoftOfficeHub","yes"},{"Microsoft.MicrosoftSolitaireCollection","yes"},
            {"Microsoft.Microsoft3DViewer","yes"},{"Microsoft.MSPaint","yes"},
            {"Microsoft.MixedReality.Portal","yes"},{"Microsoft.OneConnect","yes"},
            {"Microsoft.Wallet","yes"},{"Microsoft.Print3D","yes"},
            {"Microsoft.YourPhone","yes"},{"Microsoft.People","yes"},
            {"Microsoft.Todos","yes"},{"Microsoft.WindowsFeedbackHub","yes"},
            {"Microsoft.WindowsMaps","yes"},{"Microsoft.SkypeApp","yes"},
            {"MicrosoftTeams","yes"},{"Microsoft.Teams","no"},
            {"Microsoft.549981C3F5F10","yes"},{"Microsoft.ZuneVideo","yes"},
            {"Microsoft.ZuneMusic","yes"},{"microsoft.windowscommunicationsapps","yes"},
            {"Microsoft.Office.OneNote","yes"},{"Microsoft.WindowsSoundRecorder","yes"},
            {"Microsoft.WindowsAlarms","yes"},{"Microsoft.WindowsCamera","yes"},
            {"Microsoft.MicrosoftStickyNotes","yes"},{"Clipchamp.Clipchamp","no"}
        };

        for (int i = 0; i < apps.GetLength(0); i++)
        {
            string pattern = apps[i, 0];
            bool expect = apps[i, 1] == "yes";
            AppxMatcher.Package hit = AppxMatcher.Resolve(pkgs, pattern);
            bool got = hit != null;
            Check(pattern, got == expect, got ? "-> " + hit.Full : "-> (absent)");
        }

        Console.WriteLine();
        // The three name forms a dump can carry must all match the same row.
        AppxMatcher.Package weather = AppxMatcher.Resolve(pkgs, "Microsoft.BingWeather");
        Check("plain name form", weather != null && weather.Name == "Microsoft.BingWeather", weather == null ? "null" : weather.Name);
        Check("family name form matches", AppxMatcher.IsMatch("Microsoft.BingWeather_8wekyb3d8bbwe", "Microsoft.BingWeather"), "");
        Check("full name form matches", AppxMatcher.IsMatch("Microsoft.BingWeather_4.25.20211.0_x64__8wekyb3d8bbwe", "Microsoft.BingWeather"), "");
        Check("different publisher hash still matches", AppxMatcher.IsMatch("Microsoft.SkypeApp_15.96.224.0_x64__kzf8qxf38zg5c", "Microsoft.SkypeApp"), "");
        Check("case does not matter", AppxMatcher.IsMatch("MICROSOFT.BINGWEATHER_8wekyb3d8bbwe", "microsoft.bingweather"), "");
        Check("wildcard", AppxMatcher.IsMatch("Microsoft.BingNews_4.25.20211.0_x64__8wekyb3d8bbwe", "Microsoft.Bing*"), "");
        Check("no false positive on a prefix", !AppxMatcher.IsMatch("Microsoft.BingWeatherExtra_8wekyb3d8bbwe", "Microsoft.BingWeather"), "");
        Check("no match across names", !AppxMatcher.IsMatch("Microsoft.WindowsMaps_8wekyb3d8bbwe", "Microsoft.BingNews"), "");
        Check("empty pattern never matches", !AppxMatcher.IsMatch("Microsoft.BingWeather_8wekyb3d8bbwe", ""), "");

        Console.WriteLine();
        Console.WriteLine(failures == 0 ? "ALL CHECKS PASSED" : failures + " CHECK(S) FAILED");
        Environment.Exit(failures == 0 ? 0 : 1);
    }
}
