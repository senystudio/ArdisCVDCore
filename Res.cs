using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;

namespace ArdisCVDCore
{
    internal static class Res
    {
        private const string Prefix = "ArdisCVDCore.res.";

        private static readonly Image _valveClosed = LoadImage("Valve_red.png");
        private static readonly Image _valveOpen = LoadImage("Valve_green.png");
        private static readonly Color _onGreen = Color.FromArgb(0, 145, 14);
        private static readonly Color _closeHot = Color.FromArgb(232, 17, 35);
        private static readonly Color _closePressed = Color.FromArgb(241, 112, 122);
        private static readonly Image _logo = LoadImage("logo.png");
        private static readonly Image _qr = LoadImage("QR.png");
        private static readonly Icon _appIcon = LoadIcon("ardis.ico");
        private static readonly string _glyphFont = FindGlyphFont("Segoe Fluent Icons", "Segoe MDL2 Assets");

        public static Image ValveClosed { get { return _valveClosed; } }

        public static Image ValveOpen { get { return _valveOpen; } }

        public static Color OnGreen { get { return _onGreen; } }

        public static Color CloseHot { get { return _closeHot; } }

        public static Color ClosePressed { get { return _closePressed; } }

        public static Image Logo { get { return _logo; } }

        public static Image Qr { get { return _qr; } }

        public static Icon AppIcon { get { return _appIcon; } }

        public static Image LoadSplash()
        {
            return LoadImage("start.png");
        }

        public static Image Glyph(char glyph, Color color, int size)
        {
            if (_glyphFont == null)
                return null;

            Bitmap bitmap = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(bitmap))
            using (Font font = new Font(_glyphFont, size * 0.8f, GraphicsUnit.Pixel))
            using (SolidBrush brush = new SolidBrush(color))
            using (StringFormat format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.DrawString(glyph.ToString(), font, brush, new RectangleF(0, 0, size, size), format);
            }
            return bitmap;
        }

        public const char PlayGlyph = '\uE768';
        public const char PauseGlyph = '\uE769';
        public const char StopGlyph = '\uE71A';

        public static Image BoldGlyph(char glyph, Color color, int size)
        {
            Bitmap bitmap = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(bitmap))
            using (SolidBrush brush = new SolidBrush(color))
            {
                int margin = Math.Max(1, (int)Math.Round(size * 0.18));
                int inner = size - 2 * margin;

                switch (glyph)
                {
                    case PlayGlyph:
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        float left = margin + inner * 0.12f;
                        float right = size - margin + inner * 0.04f;
                        g.FillPolygon(brush, new[]
                        {
                            new PointF(left, margin),
                            new PointF(right, size / 2f),
                            new PointF(left, size - margin)
                        });
                        return bitmap;
                    }
                    case PauseGlyph:
                    {
                        int bar = Math.Max(2, (int)Math.Round(inner * 0.32));
                        int gap = Math.Max(2, inner - 2 * bar - 2 * (int)Math.Round(inner * 0.08));
                        int left = (size - (2 * bar + gap)) / 2;
                        g.FillRectangle(brush, left, margin, bar, inner);
                        g.FillRectangle(brush, left + bar + gap, margin, bar, inner);
                        return bitmap;
                    }
                    case StopGlyph:
                    {
                        int side = inner - Math.Max(0, (int)Math.Round(inner * 0.1));
                        int left = (size - side) / 2;
                        g.FillRectangle(brush, left, left, side, side);
                        return bitmap;
                    }
                }

                if (_glyphFont == null)
                {
                    bitmap.Dispose();
                    return null;
                }

                using (FontFamily family = new FontFamily(_glyphFont))
                using (GraphicsPath path = new GraphicsPath())
                using (Pen pen = new Pen(color, Math.Max(1f, size / 12f)) { LineJoin = LineJoin.Round })
                {
                    path.AddString(glyph.ToString(), family, (int)FontStyle.Regular, size,
                        PointF.Empty, StringFormat.GenericTypographic);
                    RectangleF ink = path.GetBounds();
                    if (ink.Width <= 0 || ink.Height <= 0)
                        return bitmap;

                    float room = size - 2 * margin + 2 - pen.Width;
                    float scale = Math.Min(room / ink.Width, room / ink.Height);
                    using (Matrix fit = new Matrix())
                    {
                        fit.Translate(size / 2f, size / 2f);
                        fit.Scale(scale, scale);
                        fit.Translate(-(ink.Left + ink.Width / 2f), -(ink.Top + ink.Height / 2f));
                        path.Transform(fit);
                    }

                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.FillPath(brush, path);
                    g.DrawPath(pen, path);
                }
            }
            return bitmap;
        }

        private static string FindGlyphFont(params string[] names)
        {
            using (InstalledFontCollection installed = new InstalledFontCollection())
            {
                foreach (string name in names)
                    foreach (FontFamily family in installed.Families)
                        if (string.Equals(family.Name, name, StringComparison.OrdinalIgnoreCase))
                            return family.Name;
            }
            return null;
        }

        private static Image LoadImage(string fileName)
        {
            Stream stream = Open(fileName);
            return stream == null ? null : Image.FromStream(stream);
        }

        private static Icon LoadIcon(string fileName)
        {
            using (Stream stream = Open(fileName))
                return stream == null ? null : new Icon(stream);
        }

        private static Stream Open(string fileName)
        {
            return Assembly.GetExecutingAssembly().GetManifestResourceStream(Prefix + fileName);
        }
    }
}
