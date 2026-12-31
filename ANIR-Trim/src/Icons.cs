using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;

namespace AnirTrim
{
    /// <summary>Small icons for the list. Real icons where Windows has one, drawn glyphs where it does not.</summary>
    public static class Glyphs
    {
        public const int Size = 20;

        public static Image Circle(string letter, Color fill)
        {
            Bitmap b = new Bitmap(Size, Size);
            using (Graphics g = Graphics.FromImage(b))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using (SolidBrush br = new SolidBrush(fill))
                    g.FillEllipse(br, 1, 1, Size - 2, Size - 2);
                using (Font f = new Font("Segoe UI", 8.5f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (SolidBrush tb = new SolidBrush(Color.White))
                {
                    SizeF s = g.MeasureString(letter, f);
                    g.DrawString(letter, f, tb, (Size - s.Width) / 2f, (Size - s.Height) / 2f);
                }
            }
            return b;
        }

        public static Image Square(string letter, Color fill)
        {
            Bitmap b = new Bitmap(Size, Size);
            using (Graphics g = Graphics.FromImage(b))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using (SolidBrush br = new SolidBrush(fill))
                    g.FillRectangle(br, 1, 1, Size - 2, Size - 2);
                using (Font f = new Font("Segoe UI", 9f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (SolidBrush tb = new SolidBrush(Color.White))
                {
                    SizeF s = g.MeasureString(letter, f);
                    g.DrawString(letter, f, tb, (Size - s.Width) / 2f, (Size - s.Height) / 2f);
                }
            }
            return b;
        }

        public static Image FromExe(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path)) return null;
                path = path.Trim('"', ' ');
                if (!File.Exists(path)) return null;
                using (Icon ico = Icon.ExtractAssociatedIcon(path))
                {
                    if (ico == null) return null;
                    Bitmap b = new Bitmap(Size, Size);
                    using (Graphics g = Graphics.FromImage(b))
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.Clear(Color.Transparent);
                        g.DrawIcon(ico, new Rectangle(0, 0, Size, Size));
                    }
                    return b;
                }
            }
            catch { return null; }
        }

        public static Image FromPng(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
                using (Image src = Image.FromFile(path))
                {
                    Bitmap b = new Bitmap(Size, Size);
                    using (Graphics g = Graphics.FromImage(b))
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.Clear(Color.Transparent);
                        float scale = Math.Min((float)Size / src.Width, (float)Size / src.Height);
                        int w = Math.Max(1, (int)(src.Width * scale));
                        int h = Math.Max(1, (int)(src.Height * scale));
                        g.DrawImage(src, new Rectangle((Size - w) / 2, (Size - h) / 2, w, h));
                    }
                    return b;
                }
            }
            catch { return null; }
        }

        /// <summary>First executable in a command line, for pulling a real icon out of it.</summary>
        public static string ExeFromCommand(string command)
        {
            if (string.IsNullOrEmpty(command)) return null;
            string c = command.Trim();
            if (c.StartsWith("\""))
            {
                int end = c.IndexOf('"', 1);
                if (end > 1) return c.Substring(1, end - 1);
            }
            int space = c.IndexOf(' ');
            string first = space > 0 ? c.Substring(0, space) : c;
            if (first.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return first;
            int exe = c.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
            if (exe > 0) return c.Substring(0, exe + 4).Trim('"', ' ');
            return null;
        }
    }
}
