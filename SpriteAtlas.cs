using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace FrenchiePet
{
    internal enum ParticleKind
    {
        Heart,
        Zzz,
        Exclamation,
        Question,
        MusicNote,
        BoneIcon,
        SadDrop,
        Grumpy,
        HappyStar,
        IdeaBulb,
        MeatIcon,
        SleepBubble,
        Dust,
        DizzyStar,
        SweatDrop,
        Spark,
        BreathPuff,
        PawPrint,
        DreamBubble,
        RainDrop,
        Snowflake,
        WaterSplash,
        ThoughtBubble
    }

    internal sealed class FloatingParticle
    {
        public ParticleKind Kind;
        public float X;
        public float Y;
        public float VelX;
        public float VelY;
        public float Gravity;
        public float Drag;
        public float Phase;
        public float OrbitCenterX;
        public float OrbitCenterY;
        public float OrbitRadiusX;
        public float OrbitRadiusY;
        public float OrbitSpeed;
        public float AgeMs;
        public float LifetimeMs;
        public float Scale;
        public bool FacingRight;
    }

    internal sealed class SpriteAtlas : IDisposable
    {
        public const int Rows = 18;
        public const int Cols = 4;

        private readonly Bitmap[,] _baseFrames;
        private Bitmap[,] _scaledRight;
        private Bitmap[,] _scaledLeft;
        private IntPtr[,] _hBitmapsRight;
        private IntPtr[,] _hBitmapsLeft;
        private Bitmap _compositeBuffer;
        private Bitmap _premulBuffer;
        private byte[] _premulByteBuffer;
        private int _sleepBaseTrimWidth;
        private float _totalScale = 1.0f;
        private bool _disposed;

        public int UniformWidth { get; private set; }
        public int UniformHeight { get; private set; }
        public int ScaledWidth { get; private set; }
        public int ScaledHeight { get; private set; }
        public int SleepScaledWidth { get; private set; }
        public int TopPadding { get; private set; }
        public int BottomPadding { get; private set; }
        public int SpriteBodyHeight { get; private set; }
        public float DpiScale { get; private set; }
        public bool HadOpaqueBackgroundRemoved { get; private set; }
        public bool HasBuiltInSleepBed { get; private set; }

        public SpriteAtlas(Bitmap sheet)
        {
            _baseFrames = new Bitmap[Rows, Cols];
            DpiScale = 1.0f;
            SliceAndNormalize(sheet);
        }

        private void SliceAndNormalize(Bitmap source)
        {
            Bitmap working = EnsureArgb32(source);
            try
            {
                bool hasTransparentBackground = HasTransparentBorders(working);
                Bitmap[,] rawCells = new Bitmap[Rows, Cols];
                Rectangle[,] trimRects = new Rectangle[Rows, Cols];
                int maxTrimW = 1;
                int maxTrimH = 1;

                for (int r = 0; r < Rows; r++)
                {
                    int y0 = (int)Math.Round(r * working.Height / (double)Rows);
                    int y1 = (int)Math.Round((r + 1) * working.Height / (double)Rows);
                    int cellH = Math.Max(1, y1 - y0);

                    for (int c = 0; c < Cols; c++)
                    {
                        int x0 = (int)Math.Round(c * working.Width / (double)Cols);
                        int x1 = (int)Math.Round((c + 1) * working.Width / (double)Cols);
                        int cellW = Math.Max(1, x1 - x0);

                        Bitmap cell = working.Clone(new Rectangle(x0, y0, cellW, cellH), PixelFormat.Format32bppArgb);
                        if (!hasTransparentBackground)
                        {
                            RemoveOpaqueWhiteBorderFloodFill(cell);
                            HadOpaqueBackgroundRemoved = true;
                        }

                        Rectangle bounds = FindOpaqueBounds(cell, 20);
                        rawCells[r, c] = cell;
                        trimRects[r, c] = bounds;

                        if (bounds.Width > maxTrimW) maxTrimW = bounds.Width;
                        if (bounds.Height > maxTrimH) maxTrimH = bounds.Height;
                    }
                }

                UniformWidth = maxTrimW;
                UniformHeight = maxTrimH;
                _sleepBaseTrimWidth = Math.Max(1, trimRects[4, 0].Width);

                for (int r = 0; r < Rows; r++)
                {
                    for (int c = 0; c < Cols; c++)
                    {
                        Bitmap cell = rawCells[r, c];
                        Rectangle bounds = trimRects[r, c];

                        Bitmap normalized = new Bitmap(UniformWidth, UniformHeight, PixelFormat.Format32bppArgb);
                        using (Graphics g = Graphics.FromImage(normalized))
                        {
                            g.Clear(Color.Transparent);
                            g.CompositingMode = CompositingMode.SourceCopy;
                            g.InterpolationMode = InterpolationMode.NearestNeighbor;
                            g.PixelOffsetMode = PixelOffsetMode.Half;

                            int destX = (UniformWidth - bounds.Width) / 2;
                            int destY = UniformHeight - bounds.Height;
                            g.DrawImage(cell, new Rectangle(destX, destY, bounds.Width, bounds.Height), bounds, GraphicsUnit.Pixel);
                        }

                        cell.Dispose();
                        _baseFrames[r, c] = normalized;
                    }
                }

                HasBuiltInSleepBed = DetectOrangeBedInFrame(_baseFrames[4, 0]);
            }
            finally
            {
                if (!ReferenceEquals(working, source))
                {
                    working.Dispose();
                }
            }
        }

        private static bool DetectOrangeBedInFrame(Bitmap bmp)
        {
            int w = bmp.Width;
            int h = bmp.Height;
            int opaqueCount = 0;
            int orangeCount = 0;

            Rectangle rect = new Rectangle(0, 0, w, h);
            BitmapData data = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                int stride = data.Stride;
                byte[] pixels = new byte[Math.Abs(stride) * h];
                Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);

                for (int y = 0; y < h; y++)
                {
                    int rowOffset = y * stride;
                    for (int x = 0; x < w; x++)
                    {
                        int idx = rowOffset + x * 4;
                        byte a = pixels[idx + 3];
                        if (a < 128) continue;

                        opaqueCount++;
                        byte b = pixels[idx];
                        byte g = pixels[idx + 1];
                        byte r = pixels[idx + 2];

                        if (r >= 175 && g >= 70 && g <= 190 && b <= 95 && (r - b) >= 85)
                        {
                            orangeCount++;
                        }
                    }
                }
            }
            finally
            {
                bmp.UnlockBits(data);
            }

            return opaqueCount > 0 && orangeCount > 60 && (orangeCount * 100 / opaqueCount) >= 4;
        }

        public void RebuildScaledFrames(float sizeMultiplier, float dpiScale)
        {
            if (_disposed) return;

            DisposeScaledFrames();

            DpiScale = dpiScale < 1.0f ? 1.0f : dpiScale;
            float totalScale = DpiScale * sizeMultiplier;
            _totalScale = totalScale;

            float targetBodyHeight = 104f * totalScale;
            float scale = targetBodyHeight / (float)UniformHeight;

            int shadowPx = Math.Max(2, (int)Math.Round(2f * totalScale));
            SpriteBodyHeight = Math.Max(16, (int)Math.Round(UniformHeight * scale));
            TopPadding = Math.Max(24, (int)Math.Round(32f * totalScale));
            BottomPadding = shadowPx * 2;
            ScaledWidth = Math.Max(16, (int)Math.Round(UniformWidth * scale));
            ScaledHeight = SpriteBodyHeight + TopPadding + BottomPadding;
            SleepScaledWidth = Math.Max(48, (int)Math.Round(_sleepBaseTrimWidth * scale));

            _scaledRight = new Bitmap[Rows, Cols];
            _scaledLeft = new Bitmap[Rows, Cols];
            _hBitmapsRight = new IntPtr[Rows, Cols];
            _hBitmapsLeft = new IntPtr[Rows, Cols];

            _compositeBuffer = new Bitmap(ScaledWidth, ScaledHeight, PixelFormat.Format32bppArgb);
            _premulBuffer = new Bitmap(ScaledWidth, ScaledHeight, PixelFormat.Format32bppPArgb);
            _premulByteBuffer = new byte[ScaledWidth * ScaledHeight * 4];

            for (int r = 0; r < Rows; r++)
            {
                bool bakeShadow = !(r == 4 && HasBuiltInSleepBed);
                for (int c = 0; c < Cols; c++)
                {
                    Bitmap right = RenderScaledPremultiplied(_baseFrames[r, c], ScaledWidth, SpriteBodyHeight, TopPadding, BottomPadding, false);
                    Bitmap left = RenderScaledPremultiplied(_baseFrames[r, c], ScaledWidth, SpriteBodyHeight, TopPadding, BottomPadding, true);
                    _scaledRight[r, c] = right;
                    _scaledLeft[r, c] = left;
                    if (bakeShadow)
                    {
                        _hBitmapsRight[r, c] = CreateShadowedHBitmap(right);
                        _hBitmapsLeft[r, c] = CreateShadowedHBitmap(left);
                    }
                    else
                    {
                        _hBitmapsRight[r, c] = right.GetHbitmap(Color.FromArgb(0));
                        _hBitmapsLeft[r, c] = left.GetHbitmap(Color.FromArgb(0));
                    }
                }
            }
        }

        public IntPtr GetCachedHBitmap(int row, int col, bool facingRight)
        {
            if (_disposed || _hBitmapsRight == null || _hBitmapsLeft == null)
            {
                return IntPtr.Zero;
            }
            row = ClampIndex(row, Rows);
            col = ClampIndex(col, Cols);
            return facingRight ? _hBitmapsRight[row, col] : _hBitmapsLeft[row, col];
        }

        public bool RenderFrameWithParticles(
            IntPtr hwnd,
            int row,
            int col,
            bool facingRight,
            int windowX,
            int windowY,
            List<FloatingParticle> particles,
            float shadowScale = 1.0f,
            float squashX = 1.0f,
            float squashY = 1.0f,
            byte alpha = 255)
        {
            if (_disposed || _scaledRight == null || _scaledLeft == null || _compositeBuffer == null || _premulBuffer == null)
            {
                return false;
            }

            row = ClampIndex(row, Rows);
            col = ClampIndex(col, Cols);
            Bitmap baseScaled = facingRight ? _scaledRight[row, col] : _scaledLeft[row, col];

            using (Graphics g = Graphics.FromImage(_compositeBuffer))
            {
                g.Clear(Color.Transparent);
                g.CompositingMode = CompositingMode.SourceOver;
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.SmoothingMode = SmoothingMode.None;
                g.PixelOffsetMode = PixelOffsetMode.Half;

                if (shadowScale > 0.05f)
                {
                    DrawContactShadow(g, ScaledWidth, TopPadding + SpriteBodyHeight, shadowScale * Math.Max(0.85f, squashX));
                }

                if (Math.Abs(squashX - 1.0f) > 0.01f || Math.Abs(squashY - 1.0f) > 0.01f)
                {
                    int destW = Math.Max(4, (int)Math.Round(ScaledWidth * squashX));
                    int destH = Math.Max(4, (int)Math.Round(ScaledHeight * squashY));
                    int anchorBottom = TopPadding + SpriteBodyHeight;
                    int destX = (ScaledWidth - destW) / 2;
                    int destY = anchorBottom - (int)Math.Round(SpriteBodyHeight * squashY) - (int)Math.Round(TopPadding * squashY);
                    g.DrawImage(baseScaled, new Rectangle(destX, destY, destW, destH), new Rectangle(0, 0, ScaledWidth, ScaledHeight), GraphicsUnit.Pixel);
                }
                else
                {
                    g.DrawImageUnscaled(baseScaled, 0, 0);
                }

                if (particles != null)
                {
                    for (int i = 0; i < particles.Count; i++)
                    {
                        DrawParticle(g, particles[i]);
                    }
                }
            }

            ConvertIntoPremultiplied(_compositeBuffer, _premulBuffer, ref _premulByteBuffer);

            IntPtr hTemp = _premulBuffer.GetHbitmap(Color.FromArgb(0));
            if (hTemp == IntPtr.Zero) return false;
            try
            {
                return NativeMethods.ApplyLayeredHBitmap(hwnd, hTemp, ScaledWidth, ScaledHeight, windowX, windowY, alpha);
            }
            finally
            {
                NativeMethods.DeleteObject(hTemp);
            }
        }

        private IntPtr CreateShadowedHBitmap(Bitmap spriteBitmap)
        {
            using (Graphics g = Graphics.FromImage(_compositeBuffer))
            {
                g.Clear(Color.Transparent);
                g.CompositingMode = CompositingMode.SourceOver;
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.SmoothingMode = SmoothingMode.None;
                g.PixelOffsetMode = PixelOffsetMode.Half;

                DrawContactShadow(g, ScaledWidth, TopPadding + SpriteBodyHeight, 1.0f);
                g.DrawImageUnscaled(spriteBitmap, 0, 0);
            }

            ConvertIntoPremultiplied(_compositeBuffer, _premulBuffer, ref _premulByteBuffer);
            return _premulBuffer.GetHbitmap(Color.FromArgb(0));
        }

        private void DrawContactShadow(Graphics g, int width, int bodyBottomY, float shadowScale)
        {
            if (shadowScale <= 0.05f) return;
            if (shadowScale > 1.0f) shadowScale = 1.0f;

            int px = Math.Max(2, (int)Math.Round(2f * _totalScale));
            int fullW = Math.Max(px * 6, (int)Math.Round(width * 0.56f * shadowScale));
            fullW = (fullW / px) * px;
            if (fullW < px * 4) fullW = px * 4;

            int outerAlpha = (int)Math.Round(42f * shadowScale);
            int innerAlpha = (int)Math.Round(82f * shadowScale);
            if (outerAlpha < 4) return;

            int cx = width / 2;
            int topY = bodyBottomY - px;

            using (SolidBrush outerBrush = new SolidBrush(Color.FromArgb(outerAlpha, 22, 16, 30)))
            using (SolidBrush innerBrush = new SolidBrush(Color.FromArgb(innerAlpha, 22, 16, 30)))
            {
                int narrowW = Math.Max(px * 2, fullW - px * 2);
                int coreW = Math.Max(px * 2, fullW - px * 4);

                g.FillRectangle(outerBrush, cx - narrowW / 2, topY, narrowW, px);
                g.FillRectangle(outerBrush, cx - fullW / 2, topY + px, fullW, px);
                g.FillRectangle(innerBrush, cx - coreW / 2, topY + px, coreW, px);
                g.FillRectangle(outerBrush, cx - narrowW / 2, topY + px * 2, narrowW, px);
            }
        }

        public bool RenderPeekFrame(
            IntPtr hwnd,
            int row,
            int col,
            bool fromLeftEdge,
            float visibleFraction,
            int windowX,
            int windowY,
            List<FloatingParticle> particles)
        {
            if (_disposed || _scaledRight == null || _scaledLeft == null || _compositeBuffer == null || _premulBuffer == null)
            {
                return false;
            }

            row = ClampIndex(row, Rows);
            col = ClampIndex(col, Cols);
            Bitmap baseScaled = fromLeftEdge ? _scaledRight[row, col] : _scaledLeft[row, col];

            if (visibleFraction < 0f) visibleFraction = 0f;
            if (visibleFraction > 1f) visibleFraction = 1f;
            int visibleW = (int)Math.Round(ScaledWidth * visibleFraction);

            using (Graphics g = Graphics.FromImage(_compositeBuffer))
            {
                g.Clear(Color.Transparent);
                g.CompositingMode = CompositingMode.SourceOver;
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.SmoothingMode = SmoothingMode.None;
                g.PixelOffsetMode = PixelOffsetMode.Half;

                if (visibleW > 0)
                {
                    Rectangle srcRect;
                    Rectangle dstRect;
                    if (fromLeftEdge)
                    {
                        srcRect = new Rectangle(ScaledWidth - visibleW, 0, visibleW, ScaledHeight);
                        dstRect = new Rectangle(0, 0, visibleW, ScaledHeight);
                    }
                    else
                    {
                        srcRect = new Rectangle(0, 0, visibleW, ScaledHeight);
                        dstRect = new Rectangle(ScaledWidth - visibleW, 0, visibleW, ScaledHeight);
                    }
                    g.DrawImage(baseScaled, dstRect, srcRect, GraphicsUnit.Pixel);
                }

                if (particles != null)
                {
                    for (int i = 0; i < particles.Count; i++)
                    {
                        DrawParticle(g, particles[i]);
                    }
                }
            }

            ConvertIntoPremultiplied(_compositeBuffer, _premulBuffer, ref _premulByteBuffer);

            IntPtr hTemp = _premulBuffer.GetHbitmap(Color.FromArgb(0));
            if (hTemp == IntPtr.Zero) return false;
            try
            {
                return NativeMethods.ApplyLayeredHBitmap(hwnd, hTemp, ScaledWidth, ScaledHeight, windowX, windowY);
            }
            finally
            {
                NativeMethods.DeleteObject(hTemp);
            }
        }

        public bool RenderBurrowFrame(
            IntPtr hwnd,
            int row,
            int col,
            bool facingRight,
            float sinkProgress,
            float holeAlpha,
            int windowX,
            int windowY,
            List<FloatingParticle> particles,
            float squashX = 1.0f,
            float squashY = 1.0f)
        {
            if (_disposed || _scaledRight == null || _scaledLeft == null || _compositeBuffer == null || _premulBuffer == null)
            {
                return false;
            }

            row = ClampIndex(row, Rows);
            col = ClampIndex(col, Cols);
            Bitmap baseScaled = facingRight ? _scaledRight[row, col] : _scaledLeft[row, col];

            if (sinkProgress < 0f) sinkProgress = 0f;
            if (sinkProgress > 1f) sinkProgress = 1f;
            if (holeAlpha < 0f) holeAlpha = 0f;
            if (holeAlpha > 1f) holeAlpha = 1f;

            int groundLineY = TopPadding + SpriteBodyHeight;
            int sinkPx = (int)Math.Round(SpriteBodyHeight * sinkProgress);
            int px = Math.Max(2, (int)Math.Round(2f * _totalScale));

            using (Graphics g = Graphics.FromImage(_compositeBuffer))
            {
                g.Clear(Color.Transparent);
                g.CompositingMode = CompositingMode.SourceOver;
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.SmoothingMode = SmoothingMode.None;
                g.PixelOffsetMode = PixelOffsetMode.Half;

                // Draw pixel-art burrow hole back rim at ground line
                if (holeAlpha > 0.04f)
                {
                    float holeOpen = Math.Min(1f, 0.35f + sinkProgress * 0.85f);
                    int holeW = Math.Max(px * 8, (int)Math.Round(ScaledWidth * 0.62f * holeOpen));
                    holeW = (holeW / px) * px;
                    int cx = ScaledWidth / 2;
                    int holeTop = groundLineY - px * 2;
                    int aHole = (int)Math.Round(215f * holeAlpha);
                    int aRim = (int)Math.Round(185f * holeAlpha);

                    using (SolidBrush rimBrush = new SolidBrush(Color.FromArgb(aRim, 118, 86, 58)))
                    using (SolidBrush holeBrush = new SolidBrush(Color.FromArgb(aHole, 28, 20, 26)))
                    {
                        g.FillRectangle(rimBrush, cx - (holeW + px * 2) / 2, holeTop - px, holeW + px * 2, px * 3);
                        g.FillRectangle(holeBrush, cx - holeW / 2, holeTop, holeW, px * 2);
                    }
                }

                // Draw sprite shifted downward and clipped at the ground line
                if (sinkPx < SpriteBodyHeight)
                {
                    var prevClip = g.Clip;
                    g.SetClip(new Rectangle(0, 0, ScaledWidth, groundLineY));
                    try
                    {
                        if (Math.Abs(squashX - 1.0f) > 0.01f || Math.Abs(squashY - 1.0f) > 0.01f)
                        {
                            int destW = Math.Max(4, (int)Math.Round(ScaledWidth * squashX));
                            int destH = Math.Max(4, (int)Math.Round(ScaledHeight * squashY));
                            int destX = (ScaledWidth - destW) / 2;
                            int destY = groundLineY - (int)Math.Round(SpriteBodyHeight * squashY) - (int)Math.Round(TopPadding * squashY) + sinkPx;
                            g.DrawImage(baseScaled, new Rectangle(destX, destY, destW, destH), new Rectangle(0, 0, ScaledWidth, ScaledHeight), GraphicsUnit.Pixel);
                        }
                        else
                        {
                            g.DrawImageUnscaled(baseScaled, 0, sinkPx);
                        }
                    }
                    finally
                    {
                        g.Clip = prevClip;
                    }
                }

                // Draw front dirt rim lip over Filip's lower edge so he looks inside the burrow
                if (holeAlpha > 0.04f)
                {
                    float holeOpen = Math.Min(1f, 0.35f + sinkProgress * 0.85f);
                    int holeW = Math.Max(px * 8, (int)Math.Round(ScaledWidth * 0.62f * holeOpen));
                    holeW = (holeW / px) * px;
                    int cx = ScaledWidth / 2;
                    int aLip = (int)Math.Round(210f * holeAlpha);
                    int aHighlight = (int)Math.Round(165f * holeAlpha);

                    using (SolidBrush lipBrush = new SolidBrush(Color.FromArgb(aLip, 96, 68, 45)))
                    using (SolidBrush lumpBrush = new SolidBrush(Color.FromArgb(aHighlight, 145, 108, 72)))
                    {
                        g.FillRectangle(lipBrush, cx - (holeW + px * 2) / 2, groundLineY - px, holeW + px * 2, px * 2);
                        g.FillRectangle(lumpBrush, cx - holeW / 2 - px, groundLineY - px, px * 3, px);
                        g.FillRectangle(lumpBrush, cx + holeW / 2 - px * 2, groundLineY - px, px * 3, px);
                    }
                }

                if (particles != null)
                {
                    for (int i = 0; i < particles.Count; i++)
                    {
                        DrawParticle(g, particles[i]);
                    }
                }
            }

            ConvertIntoPremultiplied(_compositeBuffer, _premulBuffer, ref _premulByteBuffer);

            IntPtr hTemp = _premulBuffer.GetHbitmap(Color.FromArgb(0));
            if (hTemp == IntPtr.Zero) return false;
            try
            {
                return NativeMethods.ApplyLayeredHBitmap(hwnd, hTemp, ScaledWidth, ScaledHeight, windowX, windowY);
            }
            finally
            {
                NativeMethods.DeleteObject(hTemp);
            }
        }

        private static void DrawParticle(Graphics g, FloatingParticle p)
        {
            float progress = p.AgeMs / p.LifetimeMs;
            if (progress < 0f) progress = 0f;
            if (progress > 1f) progress = 1f;

            float alphaFactor = progress < 0.15f
                ? (progress / 0.15f)
                : (progress > 0.65f ? (1f - (progress - 0.65f) / 0.35f) : 1f);
            int alpha = (int)Math.Round(255f * alphaFactor);
            if (alpha <= 5) return;

            int px = Math.Max(2, (int)Math.Round(2f * p.Scale));
            int ox = (int)Math.Round(p.X);
            int oy = (int)Math.Round(p.Y);

            if (p.Kind == ParticleKind.Heart)
            {
                string[] pattern = new string[]
                {
                    ".OO.OO.",
                    "OXXOXXO",
                    "OXWXXXO",
                    ".OXXXO.",
                    "..OXO..",
                    "...O..."
                };

                using (SolidBrush outline = new SolidBrush(Color.FromArgb(alpha, 90, 20, 40)))
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(alpha, 255, 78, 120)))
                using (SolidBrush shine = new SolidBrush(Color.FromArgb(alpha, 255, 210, 225)))
                {
                    DrawPixelPattern(g, pattern, ox, oy, px, outline, fill, shine, fill);
                }
            }
            else if (p.Kind == ParticleKind.Zzz)
            {
                string[] pattern = new string[]
                {
                    "XXXXX",
                    "...X.",
                    "..X..",
                    ".X...",
                    "XXXXX"
                };

                using (SolidBrush shadow = new SolidBrush(Color.FromArgb(alpha, 45, 65, 115)))
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(alpha, 165, 215, 255)))
                {
                    for (int r = 0; r < pattern.Length; r++)
                    {
                        string line = pattern[r];
                        for (int c = 0; c < line.Length; c++)
                        {
                            if (line[c] != 'X') continue;
                            g.FillRectangle(shadow, ox + c * px + 1, oy + r * px + 1, px, px);
                            g.FillRectangle(fill, ox + c * px, oy + r * px, px, px);
                        }
                    }
                }
            }
            else if (p.Kind == ParticleKind.Exclamation)
            {
                string[] pattern = new string[]
                {
                    ".OOO.",
                    "OWXXO",
                    "OXXXO",
                    "OXXDO",
                    ".OXO.",
                    "..O..",
                    ".OOO.",
                    ".OXO.",
                    ".OOO."
                };

                using (SolidBrush outline = new SolidBrush(Color.FromArgb(alpha, 78, 36, 12)))
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(alpha, 255, 214, 52)))
                using (SolidBrush shine = new SolidBrush(Color.FromArgb(alpha, 255, 252, 210)))
                using (SolidBrush dark = new SolidBrush(Color.FromArgb(alpha, 236, 152, 24)))
                {
                    DrawPixelPattern(g, pattern, ox, oy, px, outline, fill, shine, dark);
                }
            }
            else if (p.Kind == ParticleKind.Question)
            {
                string[] pattern = new string[]
                {
                    ".OOOOO.",
                    "OWXXXOO",
                    "OXOOXXO",
                    ".O.OXXO",
                    "..OXXO.",
                    "..OXO..",
                    "...O...",
                    "..OOO..",
                    "..OXO.."
                };

                using (SolidBrush outline = new SolidBrush(Color.FromArgb(alpha, 32, 52, 96)))
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(alpha, 118, 214, 255)))
                using (SolidBrush shine = new SolidBrush(Color.FromArgb(alpha, 232, 248, 255)))
                using (SolidBrush dark = new SolidBrush(Color.FromArgb(alpha, 72, 168, 235)))
                {
                    DrawPixelPattern(g, pattern, ox, oy, px, outline, fill, shine, dark);
                }
            }
            else if (p.Kind == ParticleKind.MusicNote)
            {
                string[] pattern = new string[]
                {
                    "...OOOO",
                    "..OXXXO",
                    "..OXOO.",
                    "..OXO..",
                    ".OOXO..",
                    "OWXXO..",
                    "OXXXO..",
                    ".OOO..."
                };

                using (SolidBrush outline = new SolidBrush(Color.FromArgb(alpha, 24, 68, 56)))
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(alpha, 88, 236, 168)))
                using (SolidBrush shine = new SolidBrush(Color.FromArgb(alpha, 215, 255, 236)))
                using (SolidBrush dark = new SolidBrush(Color.FromArgb(alpha, 46, 188, 128)))
                {
                    DrawPixelPattern(g, pattern, ox, oy, px, outline, fill, shine, dark);
                }
            }
            else if (p.Kind == ParticleKind.BoneIcon)
            {
                string[] pattern = new string[]
                {
                    ".OO....OO.",
                    "OWXO..OXXO",
                    ".OXOOOOXO.",
                    ".OXXXXXXO.",
                    "OXDOOOODDO",
                    ".OO....OO."
                };

                using (SolidBrush outline = new SolidBrush(Color.FromArgb(alpha, 58, 42, 34)))
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(alpha, 250, 242, 222)))
                using (SolidBrush shine = new SolidBrush(Color.FromArgb(alpha, 255, 255, 255)))
                using (SolidBrush dark = new SolidBrush(Color.FromArgb(alpha, 212, 196, 168)))
                {
                    DrawPixelPattern(g, pattern, ox, oy, px, outline, fill, shine, dark);
                }
            }
            else if (p.Kind == ParticleKind.SadDrop)
            {
                string[] pattern = new string[]
                {
                    "...O...",
                    "..OXO..",
                    ".OWXXO.",
                    "OWXXXDO",
                    "OXXXXDO",
                    ".ODDDO.",
                    "..OOO.."
                };

                using (SolidBrush outline = new SolidBrush(Color.FromArgb(alpha, 28, 58, 118)))
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(alpha, 96, 178, 246)))
                using (SolidBrush shine = new SolidBrush(Color.FromArgb(alpha, 224, 246, 255)))
                using (SolidBrush dark = new SolidBrush(Color.FromArgb(alpha, 52, 122, 206)))
                {
                    DrawPixelPattern(g, pattern, ox, oy, px, outline, fill, shine, dark);
                }
            }
            else if (p.Kind == ParticleKind.Grumpy)
            {
                string[] pattern = new string[]
                {
                    ".O...O.",
                    "OXO.OXO",
                    ".OXOXO.",
                    "OOXXXOO",
                    ".OXOXO.",
                    "OXO.OXO",
                    ".O...O."
                };

                using (SolidBrush outline = new SolidBrush(Color.FromArgb(alpha, 112, 22, 22)))
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(alpha, 248, 76, 62)))
                using (SolidBrush shine = new SolidBrush(Color.FromArgb(alpha, 255, 196, 160)))
                using (SolidBrush dark = new SolidBrush(Color.FromArgb(alpha, 198, 40, 34)))
                {
                    DrawPixelPattern(g, pattern, ox, oy, px, outline, fill, shine, dark);
                }
            }
            else if (p.Kind == ParticleKind.HappyStar)
            {
                string[] pattern = new string[]
                {
                    "...O...",
                    "..OXO..",
                    ".OWXXO.",
                    "OOWXXOO",
                    ".OXXXO.",
                    ".OXOXO.",
                    "O.....O"
                };

                using (SolidBrush outline = new SolidBrush(Color.FromArgb(alpha, 126, 78, 12)))
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(alpha, 255, 224, 64)))
                using (SolidBrush shine = new SolidBrush(Color.FromArgb(alpha, 255, 255, 232)))
                using (SolidBrush dark = new SolidBrush(Color.FromArgb(alpha, 240, 166, 26)))
                {
                    DrawPixelPattern(g, pattern, ox, oy, px, outline, fill, shine, dark);
                }
            }
            else if (p.Kind == ParticleKind.IdeaBulb)
            {
                string[] pattern = new string[]
                {
                    "..OOO..",
                    ".OWXXO.",
                    "OWXXXXO",
                    "OXXXXDO",
                    ".OXDXO.",
                    "..ODO..",
                    "..OOO.."
                };

                using (SolidBrush outline = new SolidBrush(Color.FromArgb(alpha, 96, 68, 14)))
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(alpha, 255, 234, 82)))
                using (SolidBrush shine = new SolidBrush(Color.FromArgb(alpha, 255, 255, 240)))
                using (SolidBrush dark = new SolidBrush(Color.FromArgb(alpha, 168, 174, 186)))
                {
                    DrawPixelPattern(g, pattern, ox, oy, px, outline, fill, shine, dark);
                }
            }
            else if (p.Kind == ParticleKind.MeatIcon)
            {
                string[] pattern = new string[]
                {
                    "..OOOO..",
                    ".ORRRRO.",
                    "ORWWRRDO",
                    "ORRRRRDO",
                    ".ORRRDOO",
                    "..OOOWXO",
                    ".....OO."
                };

                using (SolidBrush outline = new SolidBrush(Color.FromArgb(alpha, 74, 28, 24)))
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(alpha, 224, 78, 68)))
                using (SolidBrush shine = new SolidBrush(Color.FromArgb(alpha, 252, 240, 220)))
                using (SolidBrush dark = new SolidBrush(Color.FromArgb(alpha, 172, 46, 42)))
                {
                    for (int r = 0; r < pattern.Length; r++)
                    {
                        string line = pattern[r];
                        for (int c = 0; c < line.Length; c++)
                        {
                            char ch = line[c];
                            if (ch == '.') continue;
                            Brush b = fill;
                            if (ch == 'O') b = outline;
                            else if (ch == 'W') b = shine;
                            else if (ch == 'D') b = dark;
                            else if (ch == 'X') b = shine;
                            g.FillRectangle(b, ox + c * px, oy + r * px, px, px);
                        }
                    }
                }
            }
            else if (p.Kind == ParticleKind.SleepBubble)
            {
                // Classic cartoon nose bubble that inflates on exhale, holds, then shrinks or pops
                bool willPop = p.Phase > 0.5f;
                int bAlpha = Math.Min(230, (int)Math.Round(225f * (progress < 0.08f ? progress / 0.08f : (progress > 0.92f ? (1f - progress) / 0.08f : 1f))));
                if (bAlpha <= 8) return;

                string[] pattern;
                int offsetX = 0;
                int offsetY = 0;

                if (willPop && progress >= 0.86f)
                {
                    pattern = new string[]
                    {
                        ".W...W.",
                        "W..X..W",
                        "...W...",
                        ".X...X.",
                        "W.....W"
                    };
                    offsetX = -px;
                    offsetY = -px;
                }
                else
                {
                    float swell = willPop
                        ? Math.Min(1f, progress / 0.78f)
                        : (float)Math.Sin(progress * Math.PI);

                    if (swell < 0.36f)
                    {
                        pattern = new string[]
                        {
                            ".OO.",
                            "OWXO",
                            "OXDO",
                            ".OO."
                        };
                    }
                    else if (swell < 0.72f)
                    {
                        pattern = new string[]
                        {
                            ".OOOO.",
                            "OWXXXO",
                            "OWXXXO",
                            "OXXXDO",
                            "OXXDDO",
                            ".OOOO."
                        };
                        offsetX = -px;
                        offsetY = -px;
                    }
                    else
                    {
                        pattern = new string[]
                        {
                            "..OOOO..",
                            ".OWXXXO.",
                            "OWWXXXXO",
                            "OWXXXXDO",
                            "OXXXXXDO",
                            "OXXXXDDO",
                            ".OXXDDO.",
                            "..OOOO.."
                        };
                        offsetX = -px * 2;
                        offsetY = -px * 2;
                    }
                }

                int fillAlpha = Math.Max(12, (int)Math.Round(bAlpha * 0.68f));
                using (SolidBrush outline = new SolidBrush(Color.FromArgb(bAlpha, 78, 128, 184)))
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(fillAlpha, 198, 236, 255)))
                using (SolidBrush shine = new SolidBrush(Color.FromArgb(bAlpha, 255, 255, 255)))
                using (SolidBrush dark = new SolidBrush(Color.FromArgb(fillAlpha, 138, 196, 238)))
                {
                    DrawPixelPattern(g, pattern, ox + offsetX, oy + offsetY, px, outline, fill, shine, dark);
                }
            }
            else if (p.Kind == ParticleKind.Dust)
            {
                int dustAlpha = (int)Math.Round(210f * (1f - progress * progress));
                if (dustAlpha <= 6) return;

                int dpx = Math.Max(2, (int)Math.Round(1.8f * p.Scale));
                string[] pattern = (progress < 0.5f)
                    ? new string[]
                    {
                        ".WW.",
                        "WXXD",
                        ".DD."
                    }
                    : new string[]
                    {
                        ".W.",
                        "WXD",
                        ".D."
                    };

                using (SolidBrush outline = new SolidBrush(Color.FromArgb(dustAlpha, 150, 138, 124)))
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(dustAlpha, 228, 218, 202)))
                using (SolidBrush shine = new SolidBrush(Color.FromArgb(dustAlpha, 248, 244, 236)))
                using (SolidBrush dark = new SolidBrush(Color.FromArgb(dustAlpha, 192, 178, 160)))
                {
                    DrawPixelPattern(g, pattern, ox, oy, dpx, outline, fill, shine, dark);
                }
            }
            else if (p.Kind == ParticleKind.DizzyStar)
            {
                bool alt = (((int)(p.AgeMs / 130f)) % 2) == 0;
                string[] pattern = alt
                    ? new string[]
                    {
                        "..O..",
                        ".OXO.",
                        "OXWXO",
                        ".ODO.",
                        "..O.."
                    }
                    : new string[]
                    {
                        ".O.O.",
                        "O.X.O",
                        ".XWX.",
                        "O.D.O",
                        ".O.O."
                    };

                int spx = Math.Max(2, (int)Math.Round(1.8f * p.Scale));
                using (SolidBrush outline = new SolidBrush(Color.FromArgb(alpha, 128, 72, 14)))
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(alpha, 255, 218, 56)))
                using (SolidBrush shine = new SolidBrush(Color.FromArgb(alpha, 255, 255, 232)))
                using (SolidBrush dark = new SolidBrush(Color.FromArgb(alpha, 242, 158, 24)))
                {
                    DrawPixelPattern(g, pattern, ox - spx * 2, oy - spx * 2, spx, outline, fill, shine, dark);
                }
            }
            else if (p.Kind == ParticleKind.SweatDrop)
            {
                string[] pattern = new string[]
                {
                    "..O..",
                    ".OXO.",
                    ".OWO.",
                    "OWXXO",
                    "OXDDO",
                    ".OOO."
                };

                int spx = Math.Max(2, (int)Math.Round(1.85f * p.Scale));
                using (SolidBrush outline = new SolidBrush(Color.FromArgb(alpha, 34, 78, 138)))
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(alpha, 112, 208, 255)))
                using (SolidBrush shine = new SolidBrush(Color.FromArgb(alpha, 242, 252, 255)))
                using (SolidBrush dark = new SolidBrush(Color.FromArgb(alpha, 64, 158, 235)))
                {
                    DrawPixelPattern(g, pattern, ox, oy, spx, outline, fill, shine, dark);
                }
            }
            else if (p.Kind == ParticleKind.Spark)
            {
                int sparkAlpha = (int)Math.Round(255f * (1f - progress * 0.85f));
                if (sparkAlpha <= 6) return;

                int spx = Math.Max(2, (int)Math.Round(1.6f * p.Scale));
                string[] pattern = (progress < 0.55f)
                    ? new string[]
                    {
                        "..X..",
                        ".XWX.",
                        "XWWWX",
                        ".XDX.",
                        "..D.."
                    }
                    : new string[]
                    {
                        ".X.",
                        "XWX",
                        ".D."
                    };

                using (SolidBrush outline = new SolidBrush(Color.FromArgb(sparkAlpha, 255, 168, 36)))
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(sparkAlpha, 255, 224, 78)))
                using (SolidBrush shine = new SolidBrush(Color.FromArgb(sparkAlpha, 255, 255, 240)))
                using (SolidBrush dark = new SolidBrush(Color.FromArgb(sparkAlpha, 255, 152, 42)))
                {
                    DrawPixelPattern(g, pattern, ox - spx, oy - spx, spx, outline, fill, shine, dark);
                }
            }
            else if (p.Kind == ParticleKind.BreathPuff)
            {
                int puffAlpha = (int)Math.Round(185f * (progress < 0.15f ? progress / 0.15f : (1f - progress)));
                if (puffAlpha <= 6) return;

                int ppx = Math.Max(2, (int)Math.Round(1.65f * p.Scale));
                string[] pattern = (progress < 0.45f)
                    ? new string[]
                    {
                        ".WW.",
                        "WXXO",
                        ".OO."
                    }
                    : new string[]
                    {
                        "..W..",
                        ".WXO.",
                        "WXXO.",
                        ".OO.."
                    };

                using (SolidBrush outline = new SolidBrush(Color.FromArgb(puffAlpha, 162, 184, 206)))
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(puffAlpha, 232, 244, 255)))
                using (SolidBrush shine = new SolidBrush(Color.FromArgb(puffAlpha, 255, 255, 255)))
                using (SolidBrush dark = new SolidBrush(Color.FromArgb(puffAlpha, 198, 218, 236)))
                {
                    DrawPixelPattern(g, pattern, ox, oy, ppx, outline, fill, shine, dark);
                }
            }
            else if (p.Kind == ParticleKind.PawPrint)
            {
                int pawAlpha = (int)Math.Round(135f * (1f - progress));
                if (pawAlpha <= 6) return;

                int ppx = Math.Max(2, (int)Math.Round(1.5f * p.Scale));
                string[] pattern = new string[]
                {
                    ".O.O.",
                    "O.O.O",
                    ".OOO.",
                    ".OOO."
                };

                using (SolidBrush fill = new SolidBrush(Color.FromArgb(pawAlpha, 72, 58, 68)))
                {
                    DrawPixelPattern(g, pattern, ox, oy, ppx, fill, fill, fill, fill);
                }
            }
            else if (p.Kind == ParticleKind.RainDrop)
            {
                int rAlpha = Math.Min(210, alpha);
                int rpx = Math.Max(2, (int)Math.Round(1.5f * p.Scale));
                using (SolidBrush br = new SolidBrush(Color.FromArgb(rAlpha, 100, 175, 255)))
                {
                    g.FillRectangle(br, ox, oy, rpx, rpx * 3);
                }
            }
            else if (p.Kind == ParticleKind.Snowflake)
            {
                int sAlpha = Math.Min(235, alpha);
                int spx = Math.Max(2, (int)Math.Round(1.6f * p.Scale));
                int swayX = ox + (int)Math.Round(Math.Sin(p.AgeMs * 0.004 + p.Phase) * 3.0 * p.Scale);
                string[] snowPattern = new string[]
                {
                    ".X.",
                    "XWX",
                    ".X."
                };
                using (SolidBrush ice = new SolidBrush(Color.FromArgb(sAlpha, 200, 232, 255)))
                using (SolidBrush core = new SolidBrush(Color.FromArgb(sAlpha, 255, 255, 255)))
                {
                    DrawPixelPattern(g, snowPattern, swayX, oy, spx, ice, ice, core, ice);
                }
            }
            else if (p.Kind == ParticleKind.WaterSplash)
            {
                int wAlpha = Math.Min(235, alpha);
                int wpx = Math.Max(2, (int)Math.Round(1.7f * p.Scale));
                using (SolidBrush drop = new SolidBrush(Color.FromArgb(wAlpha, 78, 198, 255)))
                using (SolidBrush shine = new SolidBrush(Color.FromArgb(wAlpha, 230, 250, 255)))
                {
                    g.FillRectangle(drop, ox, oy, wpx * 2, wpx * 2);
                    g.FillRectangle(shine, ox, oy, wpx, wpx);
                }
            }
            else if (p.Kind == ParticleKind.DreamBubble)
            {
                int bAlpha = Math.Min(235, alpha);
                int bpx = Math.Max(2, (int)Math.Round(1.75f * p.Scale));
                string[] bubble = new string[]
                {
                    "..OOOOOOO..",
                    ".OWWWWWWWOO",
                    "OWWWWWWWWXO",
                    "OWWWWWWWWXO",
                    "OWWWWWWWWXO",
                    ".OXXXXXXXO.",
                    "..OOOOOOO..",
                    "....OXO....",
                    "..OO......."
                };

                using (SolidBrush outline = new SolidBrush(Color.FromArgb(bAlpha, 70, 82, 118)))
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(bAlpha, 224, 234, 252)))
                using (SolidBrush shine = new SolidBrush(Color.FromArgb(bAlpha, 255, 255, 255)))
                {
                    DrawPixelPattern(g, bubble, ox, oy, bpx, outline, fill, shine, fill);
                }

                // Draw tiny dream icon inside bubble based on p.Phase (0=bone, 1=ball, 2=butterfly)
                int iconX = ox + 3 * bpx;
                int iconY = oy + 2 * bpx;
                if (p.Phase < 0.5f)
                {
                    string[] bone = new string[] { "X..X", "XXXX", "X..X" };
                    using (SolidBrush br = new SolidBrush(Color.FromArgb(bAlpha, 198, 152, 92)))
                    {
                        DrawPixelPattern(g, bone, iconX, iconY, bpx, br, br, br, br);
                    }
                }
                else if (p.Phase < 1.5f)
                {
                    string[] ball = new string[] { ".XX.", "XXXX", ".XX." };
                    using (SolidBrush br = new SolidBrush(Color.FromArgb(bAlpha, 128, 206, 46)))
                    {
                        DrawPixelPattern(g, ball, iconX, iconY, bpx, br, br, br, br);
                    }
                }
                else
                {
                    string[] fly = new string[] { "X..X", "XXXX", "X..X" };
                    using (SolidBrush br = new SolidBrush(Color.FromArgb(bAlpha, 246, 134, 48)))
                    {
                        DrawPixelPattern(g, fly, iconX, iconY, bpx, br, br, br, br);
                    }
                }
            }
            else if (p.Kind == ParticleKind.ThoughtBubble)
            {
                float tbAlphaFactor = progress < 0.12f
                    ? (progress / 0.12f)
                    : (progress > 0.82f ? (1f - progress) / 0.18f : 1f);
                int bAlpha = Math.Min(242, (int)Math.Round(242f * tbAlphaFactor));
                if (bAlpha <= 8) return;

                int bpx = Math.Max(2, (int)Math.Round(1.8f * p.Scale));
                string[] cloud = p.FacingRight
                    ? new string[]
                    {
                        "...OOOO.OOOO...",
                        "..OWWWWOWWWWO..",
                        ".OWWWWWWWWWWWO.",
                        "OWWWWWWWWWWWWWO",
                        "OWWWWWWWWWWWWWO",
                        "OWWWWWWWWWWWWWO",
                        "OWWWWWWWWWWWWWO",
                        "OWWWWWWWWWWWWWO",
                        ".OXXXXXXXXXXXO.",
                        "..OOOOOOOOOOO..",
                        "....OO.........",
                        "...............",
                        "..OO..........."
                    }
                    : new string[]
                    {
                        "...OOOO.OOOO...",
                        "..OWWWWOWWWWO..",
                        ".OWWWWWWWWWWWO.",
                        "OWWWWWWWWWWWWWO",
                        "OWWWWWWWWWWWWWO",
                        "OWWWWWWWWWWWWWO",
                        "OWWWWWWWWWWWWWO",
                        "OWWWWWWWWWWWWWO",
                        ".OXXXXXXXXXXXO.",
                        "..OOOOOOOOOOO..",
                        ".........OO....",
                        "...............",
                        "...........OO.."
                    };

                using (SolidBrush outline = new SolidBrush(Color.FromArgb(bAlpha, 58, 70, 102)))
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(bAlpha, 224, 232, 246)))
                using (SolidBrush shine = new SolidBrush(Color.FromArgb(bAlpha, 255, 255, 255)))
                {
                    DrawPixelPattern(g, cloud, ox, oy, bpx, outline, fill, shine, fill);
                }

                PetDesire desire = (PetDesire)(int)Math.Round(p.Phase);
                int iconX = ox + 4 * bpx;
                int iconY = oy + 2 * bpx;

                if (desire == PetDesire.Food)
                {
                    string[] meat = new string[]
                    {
                        "..OOOO.",
                        ".OXWWXO",
                        "OXXXXXO",
                        ".OXXODO",
                        "..OOODO",
                        "....OO."
                    };
                    using (SolidBrush iOut = new SolidBrush(Color.FromArgb(bAlpha, 84, 34, 26)))
                    using (SolidBrush iFill = new SolidBrush(Color.FromArgb(bAlpha, 226, 82, 68)))
                    using (SolidBrush iShine = new SolidBrush(Color.FromArgb(bAlpha, 255, 246, 238)))
                    using (SolidBrush iBone = new SolidBrush(Color.FromArgb(bAlpha, 244, 228, 198)))
                    {
                        DrawPixelPattern(g, meat, iconX, iconY, bpx, iOut, iFill, iShine, iBone);
                    }
                }
                else if (desire == PetDesire.Water)
                {
                    string[] drop = new string[]
                    {
                        "...O...",
                        "..OXO..",
                        ".OWXXO.",
                        "OWXXXXO",
                        "OXXXDDO",
                        ".OOOOO."
                    };
                    using (SolidBrush iOut = new SolidBrush(Color.FromArgb(bAlpha, 24, 66, 128)))
                    using (SolidBrush iFill = new SolidBrush(Color.FromArgb(bAlpha, 76, 196, 255)))
                    using (SolidBrush iShine = new SolidBrush(Color.FromArgb(bAlpha, 236, 252, 255)))
                    using (SolidBrush iDark = new SolidBrush(Color.FromArgb(bAlpha, 44, 138, 224)))
                    {
                        DrawPixelPattern(g, drop, iconX, iconY, bpx, iOut, iFill, iShine, iDark);
                    }
                }
                else if (desire == PetDesire.Sleep)
                {
                    string[] moon = new string[]
                    {
                        "..OOO..",
                        ".OWXXO.",
                        "OWXXO..",
                        "OXDD.W.",
                        ".ODDXO.",
                        "..OOO.."
                    };
                    using (SolidBrush iOut = new SolidBrush(Color.FromArgb(bAlpha, 56, 52, 112)))
                    using (SolidBrush iFill = new SolidBrush(Color.FromArgb(bAlpha, 255, 208, 66)))
                    using (SolidBrush iShine = new SolidBrush(Color.FromArgb(bAlpha, 255, 248, 200)))
                    using (SolidBrush iDark = new SolidBrush(Color.FromArgb(bAlpha, 232, 158, 34)))
                    {
                        DrawPixelPattern(g, moon, iconX, iconY, bpx, iOut, iFill, iShine, iDark);
                    }
                }
                else if (desire == PetDesire.Attention)
                {
                    string[] heart = new string[]
                    {
                        ".OO.OO.",
                        "OXXOXXO",
                        "OXWXXXO",
                        ".OXXXO.",
                        "..OXO..",
                        "...O..."
                    };
                    using (SolidBrush iOut = new SolidBrush(Color.FromArgb(bAlpha, 110, 24, 52)))
                    using (SolidBrush iFill = new SolidBrush(Color.FromArgb(bAlpha, 255, 76, 124)))
                    using (SolidBrush iShine = new SolidBrush(Color.FromArgb(bAlpha, 255, 224, 236)))
                    {
                        DrawPixelPattern(g, heart, iconX, iconY, bpx, iOut, iFill, iShine, iFill);
                    }
                }
                else if (desire == PetDesire.Play)
                {
                    string[] ball = new string[]
                    {
                        "..OOO..",
                        ".OXWXO.",
                        "OXWXXWO",
                        "OXXWXXO",
                        ".ODWDO.",
                        "..OOO.."
                    };
                    using (SolidBrush iOut = new SolidBrush(Color.FromArgb(bAlpha, 44, 92, 24)))
                    using (SolidBrush iFill = new SolidBrush(Color.FromArgb(bAlpha, 168, 232, 52)))
                    using (SolidBrush iShine = new SolidBrush(Color.FromArgb(bAlpha, 255, 255, 255)))
                    using (SolidBrush iDark = new SolidBrush(Color.FromArgb(bAlpha, 118, 186, 36)))
                    {
                        DrawPixelPattern(g, ball, iconX, iconY, bpx, iOut, iFill, iShine, iDark);
                    }
                }
            }
        }

        private static void DrawPixelPattern(
            Graphics g,
            string[] pattern,
            int ox,
            int oy,
            int px,
            Brush bOut,
            Brush bFill,
            Brush bShine,
            Brush bDark)
        {
            for (int r = 0; r < pattern.Length; r++)
            {
                string line = pattern[r];
                for (int c = 0; c < line.Length; c++)
                {
                    char ch = line[c];
                    if (ch == '.') continue;
                    Brush b = bFill;
                    if (ch == 'O') b = bOut;
                    else if (ch == 'W') b = bShine;
                    else if (ch == 'D') b = bDark;
                    g.FillRectangle(b, ox + c * px, oy + r * px, px, px);
                }
            }
        }

        public Icon CreateTrayIcon()
        {
            using (Bitmap iconBmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(iconBmp))
                {
                    g.Clear(Color.Transparent);
                    g.InterpolationMode = InterpolationMode.NearestNeighbor;
                    g.PixelOffsetMode = PixelOffsetMode.Half;

                    Bitmap sample = _baseFrames[0, 0];
                    float scale = Math.Min(30f / sample.Width, 30f / sample.Height);
                    int w = Math.Max(1, (int)Math.Round(sample.Width * scale));
                    int h = Math.Max(1, (int)Math.Round(sample.Height * scale));
                    int x = (32 - w) / 2;
                    int y = (32 - h) / 2;
                    g.DrawImage(sample, new Rectangle(x, y, w, h));
                }

                IntPtr hIcon = iconBmp.GetHicon();
                try
                {
                    using (Icon temp = Icon.FromHandle(hIcon))
                    {
                        return (Icon)temp.Clone();
                    }
                }
                finally
                {
                    NativeMethods.DestroyIcon(hIcon);
                }
            }
        }

        private static int ClampIndex(int val, int max)
        {
            if (val < 0) return 0;
            if (val >= max) return max - 1;
            return val;
        }

        private static Bitmap RenderScaledPremultiplied(Bitmap src, int width, int bodyHeight, int topPadding, int bottomPadding, bool flipHorizontal)
        {
            int totalHeight = bodyHeight + topPadding + bottomPadding;
            Bitmap scaled = new Bitmap(width, totalHeight, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(scaled))
            {
                g.Clear(Color.Transparent);
                g.CompositingMode = CompositingMode.SourceCopy;
                g.CompositingQuality = CompositingQuality.HighSpeed;
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.SmoothingMode = SmoothingMode.None;
                g.PixelOffsetMode = PixelOffsetMode.Half;

                if (flipHorizontal)
                {
                    g.TranslateTransform(width, 0);
                    g.ScaleTransform(-1f, 1f);
                }

                g.DrawImage(src, new Rectangle(0, topPadding, width, bodyHeight), new Rectangle(0, 0, src.Width, src.Height), GraphicsUnit.Pixel);
            }

            Bitmap premul = new Bitmap(width, totalHeight, PixelFormat.Format32bppPArgb);
            byte[] tempBuf = null;
            ConvertIntoPremultiplied(scaled, premul, ref tempBuf);
            scaled.Dispose();
            return premul;
        }

        public static void ConvertIntoPremultiplied(Bitmap src, Bitmap dst)
        {
            byte[] tempBuf = null;
            ConvertIntoPremultiplied(src, dst, ref tempBuf);
        }

        public static void ConvertIntoPremultiplied(Bitmap src, Bitmap dst, ref byte[] scratchBuffer)
        {
            int w = src.Width;
            int h = src.Height;
            Rectangle rect = new Rectangle(0, 0, w, h);
            BitmapData srcData = src.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            BitmapData dstData = dst.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
            try
            {
                int bytes = Math.Abs(srcData.Stride) * h;
                if (scratchBuffer == null || scratchBuffer.Length < bytes)
                {
                    scratchBuffer = new byte[bytes];
                }

                Marshal.Copy(srcData.Scan0, scratchBuffer, 0, bytes);

                for (int y = 0; y < h; y++)
                {
                    int rowOffset = y * srcData.Stride;
                    for (int x = 0; x < w; x++)
                    {
                        int idx = rowOffset + x * 4;
                        byte a = scratchBuffer[idx + 3];
                        if (a == 0)
                        {
                            scratchBuffer[idx] = 0;
                            scratchBuffer[idx + 1] = 0;
                            scratchBuffer[idx + 2] = 0;
                        }
                        else if (a < 255)
                        {
                            scratchBuffer[idx] = (byte)((scratchBuffer[idx] * a + 127) / 255);
                            scratchBuffer[idx + 1] = (byte)((scratchBuffer[idx + 1] * a + 127) / 255);
                            scratchBuffer[idx + 2] = (byte)((scratchBuffer[idx + 2] * a + 127) / 255);
                        }
                    }
                }

                Marshal.Copy(scratchBuffer, 0, dstData.Scan0, bytes);
            }
            finally
            {
                src.UnlockBits(srcData);
                dst.UnlockBits(dstData);
            }
        }

        public static Bitmap CreatePremultipliedCopy(Bitmap src)
        {
            Bitmap dst = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppPArgb);
            ConvertIntoPremultiplied(src, dst);
            return dst;
        }

        private static Bitmap EnsureArgb32(Bitmap src)
        {
            if (src.PixelFormat == PixelFormat.Format32bppArgb)
            {
                return src;
            }

            Bitmap copy = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(copy))
            {
                g.CompositingMode = CompositingMode.SourceCopy;
                g.DrawImage(src, 0, 0, src.Width, src.Height);
            }
            return copy;
        }

        private static bool HasTransparentBorders(Bitmap bmp)
        {
            int w = bmp.Width;
            int h = bmp.Height;
            int transparentSamples = 0;
            int totalSamples = 0;

            for (int x = 0; x < w; x += Math.Max(1, w / 64))
            {
                if (bmp.GetPixel(x, 0).A < 250) transparentSamples++;
                if (bmp.GetPixel(x, h - 1).A < 250) transparentSamples++;
                totalSamples += 2;
            }

            for (int y = 0; y < h; y += Math.Max(1, h / 64))
            {
                if (bmp.GetPixel(0, y).A < 250) transparentSamples++;
                if (bmp.GetPixel(w - 1, y).A < 250) transparentSamples++;
                totalSamples += 2;
            }

            return totalSamples > 0 && transparentSamples > totalSamples / 4;
        }

        private static void RemoveOpaqueWhiteBorderFloodFill(Bitmap cell)
        {
            int w = cell.Width;
            int h = cell.Height;
            Rectangle rect = new Rectangle(0, 0, w, h);
            BitmapData data = cell.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            try
            {
                int stride = data.Stride;
                int bytes = Math.Abs(stride) * h;
                byte[] pixels = new byte[bytes];
                Marshal.Copy(data.Scan0, pixels, 0, bytes);

                bool[] visited = new bool[w * h];
                Queue<int> queue = new Queue<int>();

                Action<int, int> tryEnqueue = delegate(int x, int y)
                {
                    int pos = y * w + x;
                    if (visited[pos]) return;
                    int idx = y * stride + x * 4;
                    byte b = pixels[idx];
                    byte g = pixels[idx + 1];
                    byte r = pixels[idx + 2];
                    byte a = pixels[idx + 3];

                    if (a == 0 || (r >= 240 && g >= 240 && b >= 240))
                    {
                        visited[pos] = true;
                        queue.Enqueue(pos);
                    }
                };

                for (int x = 0; x < w; x++)
                {
                    tryEnqueue(x, 0);
                    tryEnqueue(x, h - 1);
                }
                for (int y = 0; y < h; y++)
                {
                    tryEnqueue(0, y);
                    tryEnqueue(w - 1, y);
                }

                while (queue.Count > 0)
                {
                    int pos = queue.Dequeue();
                    int x = pos % w;
                    int y = pos / w;
                    int idx = y * stride + x * 4;

                    pixels[idx] = 0;
                    pixels[idx + 1] = 0;
                    pixels[idx + 2] = 0;
                    pixels[idx + 3] = 0;

                    if (x > 0) tryEnqueue(x - 1, y);
                    if (x + 1 < w) tryEnqueue(x + 1, y);
                    if (y > 0) tryEnqueue(x, y - 1);
                    if (y + 1 < h) tryEnqueue(x, y + 1);
                }

                Marshal.Copy(pixels, 0, data.Scan0, bytes);
            }
            finally
            {
                cell.UnlockBits(data);
            }
        }

        private static Rectangle FindOpaqueBounds(Bitmap bmp, byte alphaThreshold)
        {
            int w = bmp.Width;
            int h = bmp.Height;
            int minX = w;
            int minY = h;
            int maxX = -1;
            int maxY = -1;

            Rectangle rect = new Rectangle(0, 0, w, h);
            BitmapData data = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                int stride = data.Stride;
                byte[] pixels = new byte[Math.Abs(stride) * h];
                Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);

                for (int y = 0; y < h; y++)
                {
                    int rowOffset = y * stride;
                    for (int x = 0; x < w; x++)
                    {
                        byte a = pixels[rowOffset + x * 4 + 3];
                        if (a > alphaThreshold)
                        {
                            if (x < minX) minX = x;
                            if (x > maxX) maxX = x;
                            if (y < minY) minY = y;
                            if (y > maxY) maxY = y;
                        }
                    }
                }
            }
            finally
            {
                bmp.UnlockBits(data);
            }

            if (maxX < minX || maxY < minY)
            {
                return new Rectangle(0, 0, 1, 1);
            }

            return Rectangle.FromLTRB(minX, minY, maxX + 1, maxY + 1);
        }

        private void DisposeScaledFrames()
        {
            if (_hBitmapsRight != null)
            {
                for (int r = 0; r < Rows; r++)
                {
                    for (int c = 0; c < Cols; c++)
                    {
                        if (_hBitmapsRight[r, c] != IntPtr.Zero)
                        {
                            NativeMethods.DeleteObject(_hBitmapsRight[r, c]);
                            _hBitmapsRight[r, c] = IntPtr.Zero;
                        }
                    }
                }
                _hBitmapsRight = null;
            }

            if (_hBitmapsLeft != null)
            {
                for (int r = 0; r < Rows; r++)
                {
                    for (int c = 0; c < Cols; c++)
                    {
                        if (_hBitmapsLeft[r, c] != IntPtr.Zero)
                        {
                            NativeMethods.DeleteObject(_hBitmapsLeft[r, c]);
                            _hBitmapsLeft[r, c] = IntPtr.Zero;
                        }
                    }
                }
                _hBitmapsLeft = null;
            }

            if (_scaledRight != null)
            {
                for (int r = 0; r < Rows; r++)
                {
                    for (int c = 0; c < Cols; c++)
                    {
                        if (_scaledRight[r, c] != null) _scaledRight[r, c].Dispose();
                    }
                }
                _scaledRight = null;
            }

            if (_scaledLeft != null)
            {
                for (int r = 0; r < Rows; r++)
                {
                    for (int c = 0; c < Cols; c++)
                    {
                        if (_scaledLeft[r, c] != null) _scaledLeft[r, c].Dispose();
                    }
                }
                _scaledLeft = null;
            }

            if (_compositeBuffer != null)
            {
                _compositeBuffer.Dispose();
                _compositeBuffer = null;
            }

            if (_premulBuffer != null)
            {
                _premulBuffer.Dispose();
                _premulBuffer = null;
            }

            _premulByteBuffer = null;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            DisposeScaledFrames();
            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    if (_baseFrames[r, c] != null) _baseFrames[r, c].Dispose();
                }
            }
        }
    }
}
