using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace FrenchiePet
{
    internal enum ToyKind
    {
        Ball,
        Bone
    }

    internal enum TreasureKind
    {
        GoldenBone,
        Sock,
        AutumnLeaf
    }

    internal abstract class LayeredPropForm : Form
    {
        private IntPtr _cachedHBitmap = IntPtr.Zero;
        protected bool OwnsCachedHBitmap = true;
        private int _bmpWidth;
        private int _bmpHeight;
        private int _lastX = int.MinValue;
        private int _lastY = int.MinValue;
        private IntPtr _lastHBitmap = IntPtr.Zero;
        private byte _alpha = 255;
        private byte _lastAlpha = 255;

        public float PosX;
        public float PosY;
        public float VelX;
        public float VelY;
        public bool IsDragging { get; protected set; }

        public event Action<LayeredPropForm> RightClicked;
        public event Action PropInteracted;

        protected bool MouseDownState;
        protected Point MouseDownScreen;
        protected Point DragOffset;
        protected Point PrevDragScreen;
        protected float PropScale = 1.0f;
        private DateTime _lastDragSampleUtc = DateTime.MinValue;

        internal static void ComputeThrowVelocity(int dx, int dy, double dtSec, float prevVx, float prevVy, float physicsScale, out float outVx, out float outVy)
        {
            double dt = dtSec;
            if (dt < 0.008) dt = 0.008;
            if (dt > 0.05) dt = 0.05;
            float scale = physicsScale < 0.5f ? 0.5f : physicsScale;
            float cap = 950f * scale;
            float instVx = (float)(dx / dt);
            float instVy = (float)(dy / dt);
            outVx = Clamp(prevVx * 0.4f + instVx * 0.6f, -cap, cap);
            outVy = Clamp(prevVy * 0.4f + instVy * 0.6f, -cap, cap);
        }

        protected LayeredPropForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;

            MouseDown += HandleMouseDown;
            MouseMove += HandleMouseMove;
            MouseUp += HandleMouseUp;
            MouseCaptureChanged += HandleMouseCaptureChanged;
        }

        public int PropWidth { get { return _bmpWidth; } }
        public int PropHeight { get { return _bmpHeight; } }
        public float CenterX { get { return PosX + _bmpWidth * 0.5f; } }
        public float CenterY { get { return PosY + _bmpHeight * 0.5f; } }
        public byte Alpha
        {
            get { return _alpha; }
            set
            {
                if (_alpha != value)
                {
                    _alpha = value;
                    Render(false);
                }
            }
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= NativeMethods.WS_EX_LAYERED
                            | NativeMethods.WS_EX_TOPMOST
                            | NativeMethods.WS_EX_TOOLWINDOW
                            | NativeMethods.WS_EX_NOACTIVATE;
                return cp;
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_MOUSEACTIVATE)
            {
                m.Result = (IntPtr)NativeMethods.MA_NOACTIVATE;
                return;
            }
            base.WndProc(ref m);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Render(true);
        }

        protected void SetPropBitmap(Bitmap argbBitmap)
        {
            IntPtr oldHBitmap = _cachedHBitmap;
            bool ownedOld = OwnsCachedHBitmap;
            _cachedHBitmap = IntPtr.Zero;
            _lastHBitmap = IntPtr.Zero;
            OwnsCachedHBitmap = true;

            using (Bitmap premul = SpriteAtlas.CreatePremultipliedCopy(argbBitmap))
            {
                _bmpWidth = premul.Width;
                _bmpHeight = premul.Height;
                _cachedHBitmap = premul.GetHbitmap(Color.FromArgb(0));
            }

            if (ownedOld && oldHBitmap != IntPtr.Zero)
            {
                NativeMethods.DeleteObject(oldHBitmap);
            }

            Size = new Size(_bmpWidth, _bmpHeight);
            Render(true);
        }

        protected void SetPropPremultipliedBitmap(Bitmap premulBitmap)
        {
            IntPtr oldHBitmap = _cachedHBitmap;
            bool ownedOld = OwnsCachedHBitmap;
            _cachedHBitmap = IntPtr.Zero;
            _lastHBitmap = IntPtr.Zero;
            OwnsCachedHBitmap = true;

            int newW = premulBitmap.Width;
            int newH = premulBitmap.Height;
            bool sizeChanged = (_bmpWidth != newW || _bmpHeight != newH);
            _bmpWidth = newW;
            _bmpHeight = newH;
            _cachedHBitmap = premulBitmap.GetHbitmap(Color.FromArgb(0));

            if (ownedOld && oldHBitmap != IntPtr.Zero)
            {
                NativeMethods.DeleteObject(oldHBitmap);
            }

            if (sizeChanged)
            {
                Size = new Size(_bmpWidth, _bmpHeight);
            }
            Render(true);
        }

        protected void UseExternalHBitmap(IntPtr hBitmap, int width, int height)
        {
            if (OwnsCachedHBitmap && _cachedHBitmap != IntPtr.Zero && _cachedHBitmap != hBitmap)
            {
                NativeMethods.DeleteObject(_cachedHBitmap);
            }
            OwnsCachedHBitmap = false;
            _cachedHBitmap = hBitmap;
            _bmpWidth = width;
            _bmpHeight = height;
            _lastHBitmap = IntPtr.Zero;
            Size = new Size(_bmpWidth, _bmpHeight);
            Render(false);
        }

        public void Render(bool force)
        {
            if (!IsHandleCreated || !Visible || _cachedHBitmap == IntPtr.Zero) return;

            int x = (int)Math.Round(PosX);
            int y = (int)Math.Round(PosY);
            if (!force && x == _lastX && y == _lastY && _cachedHBitmap == _lastHBitmap && _alpha == _lastAlpha)
            {
                return;
            }

            if (NativeMethods.ApplyLayeredHBitmap(Handle, _cachedHBitmap, _bmpWidth, _bmpHeight, x, y, _alpha))
            {
                _lastX = x;
                _lastY = y;
                _lastHBitmap = _cachedHBitmap;
                _lastAlpha = _alpha;
            }
        }

        private void NotifyInteracted()
        {
            if (PropInteracted != null)
            {
                PropInteracted();
            }
        }

        private void HandleMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                OnPropRightClicked();
                if (RightClicked != null)
                {
                    RightClicked(this);
                }
                NotifyInteracted();
                return;
            }

            if (e.Button != MouseButtons.Left) return;
            MouseDownState = true;
            IsDragging = false;
            MouseDownScreen = Cursor.Position;
            PrevDragScreen = MouseDownScreen;
            _lastDragSampleUtc = DateTime.UtcNow;
            DragOffset = new Point(MouseDownScreen.X - (int)Math.Round(PosX), MouseDownScreen.Y - (int)Math.Round(PosY));
            Capture = true;
            OnGrabStarted();
            NotifyInteracted();
        }

        private void HandleMouseMove(object sender, MouseEventArgs e)
        {
            if (!MouseDownState) return;
            Point cur = Cursor.Position;
            if (!IsDragging)
            {
                int dx = cur.X - MouseDownScreen.X;
                int dy = cur.Y - MouseDownScreen.Y;
                if (dx * dx + dy * dy >= 25)
                {
                    IsDragging = true;
                    VelX = 0f;
                    VelY = 0f;
                    OnDragStarted();
                }
            }

            if (IsDragging && !SuppressDefaultDrag)
            {
                DateTime nowUtc = DateTime.UtcNow;
                double dtSec = (_lastDragSampleUtc != DateTime.MinValue)
                    ? (nowUtc - _lastDragSampleUtc).TotalSeconds
                    : 0.016;
                float newVx;
                float newVy;
                ComputeThrowVelocity(cur.X - PrevDragScreen.X, cur.Y - PrevDragScreen.Y, dtSec, VelX, VelY, PropScale, out newVx, out newVy);
                VelX = newVx;
                VelY = newVy;
                PrevDragScreen = cur;
                _lastDragSampleUtc = nowUtc;

                Rectangle virt = SystemInformation.VirtualScreen;
                PosX = Clamp(cur.X - DragOffset.X, virt.Left, virt.Right - _bmpWidth);
                PosY = Clamp(cur.Y - DragOffset.Y, virt.Top, virt.Bottom - _bmpHeight);
                Render(false);
            }
        }

        private void HandleMouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || !MouseDownState) return;
            MouseDownState = false;
            Capture = false;

            if (IsDragging)
            {
                IsDragging = false;
                OnDragReleased();
            }
            else
            {
                OnPropClicked();
            }
            OnGrabReleased();
            NotifyInteracted();
        }

        private void HandleMouseCaptureChanged(object sender, EventArgs e)
        {
            if (!Capture && MouseDownState)
            {
                MouseDownState = false;
                if (IsDragging)
                {
                    IsDragging = false;
                    OnDragReleased();
                }
                OnGrabReleased();
            }
        }

        protected virtual bool SuppressDefaultDrag { get { return false; } }
        protected virtual void OnGrabStarted() { }
        protected virtual void OnGrabReleased() { }
        protected virtual void OnPropClicked() { }
        protected virtual void OnPropRightClicked() { }
        protected virtual void OnDragStarted() { }
        protected virtual void OnDragReleased() { }

        public virtual void RebuildForScale(float scale) { }

        public virtual void ClampToWorkArea(Rectangle wa) { }

        protected Rectangle GetCurrentWorkArea()
        {
            Point center = new Point((int)Math.Round(CenterX), (int)Math.Round(CenterY));
            return Screen.FromPoint(center).WorkingArea;
        }

        protected static float Clamp(float value, float min, float max)
        {
            if (max < min) return min;
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        protected override void Dispose(bool disposing)
        {
            if (OwnsCachedHBitmap && _cachedHBitmap != IntPtr.Zero)
            {
                NativeMethods.DeleteObject(_cachedHBitmap);
            }
            _cachedHBitmap = IntPtr.Zero;
            base.Dispose(disposing);
        }
    }

    internal sealed class BedProp : LayeredPropForm
    {
        public event Action BedClicked;
        public event Action BedMoved;

        public BedProp(float x, Rectangle workArea, int targetWidthPx)
        {
            RebuildGraphic(targetWidthPx);
            PosX = Clamp(x, workArea.Left + 8, workArea.Right - PropWidth - 8);
            PosY = workArea.Bottom - PropHeight;
            Render(true);
        }

        public void RebuildGraphic(int targetWidthPx)
        {
            string[] art = new string[]
            {
                ".....OOOOOOOOOOOO.....",
                "...OOXXLLLXXLLLXXOO...",
                "..OXXLLXXDDXXDDLLXXO..",
                ".OXLLXXDDHHHHDDXXLLXO.",
                "OXLXXDDHHHHHHHHDDXXLXO",
                "OXXXXDHHDDDDDDHHDXXXXO",
                "OXXXXLLXXXXXXXXLLXXXXO",
                "OXXXXXXLLLLLLXXXXXXXXO",
                ".OXXDDXXXXXXXXXXDDXXO.",
                "..OODDDDDDDDDDDDDDOO..",
                "....OOOOOOOOOOOOOO...."
            };

            int cols = art[0].Length;
            int rows = art.Length;
            int px = Math.Max(2, (int)Math.Round(targetWidthPx / (float)cols));

            using (Bitmap bmp = new Bitmap(cols * px, rows * px, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.SmoothingMode = SmoothingMode.None;

                using (SolidBrush bOut = new SolidBrush(Color.FromArgb(255, 58, 36, 30)))
                using (SolidBrush bMain = new SolidBrush(Color.FromArgb(255, 244, 140, 42)))
                using (SolidBrush bLight = new SolidBrush(Color.FromArgb(255, 255, 180, 92)))
                using (SolidBrush bDark = new SolidBrush(Color.FromArgb(255, 212, 106, 22)))
                using (SolidBrush bHollow = new SolidBrush(Color.FromArgb(255, 178, 80, 14)))
                {
                    for (int r = 0; r < rows; r++)
                    {
                        string line = art[r];
                        for (int c = 0; c < cols; c++)
                        {
                            char ch = line[c];
                            if (ch == '.') continue;
                            Brush b = bMain;
                            if (ch == 'O') b = bOut;
                            else if (ch == 'L') b = bLight;
                            else if (ch == 'D') b = bDark;
                            else if (ch == 'H') b = bHollow;
                            g.FillRectangle(b, c * px, r * px, px, px);
                        }
                    }

                    if (PetForm.IsHolidayGarlandDate(DateTime.Now))
                    {
                        Color[] bulbs = new Color[]
                        {
                            Color.FromArgb(255, 255, 224, 122),
                            Color.FromArgb(255, 255, 118, 92),
                            Color.FromArgb(255, 128, 224, 140),
                            Color.FromArgb(255, 255, 196, 84)
                        };
                        using (SolidBrush wire = new SolidBrush(Color.FromArgb(255, 42, 68, 44)))
                        {
                            for (int c = 2; c <= cols - 3; c++)
                            {
                                int wy = (c % 4 == 0 || c % 4 == 1) ? 2 : 1;
                                g.FillRectangle(wire, c * px, wy * px, px, Math.Max(1, px / 2));
                            }
                        }
                        int bIdx = 0;
                        for (int c = 3; c <= cols - 4; c += 3)
                        {
                            int by = (c % 4 == 0 || c % 4 == 1) ? 2 : 1;
                            Color bc = bulbs[bIdx % bulbs.Length];
                            bIdx++;
                            using (SolidBrush glow = new SolidBrush(Color.FromArgb(95, bc.R, bc.G, bc.B)))
                            using (SolidBrush bulb = new SolidBrush(bc))
                            {
                                g.FillRectangle(glow, c * px - px / 2, by * px - px / 2, px * 2, px * 2);
                                g.FillRectangle(bulb, c * px, by * px, px, px);
                            }
                        }
                    }
                }

                SetPropBitmap(bmp);
            }
        }

        protected override void OnPropClicked()
        {
            if (BedClicked != null)
            {
                BedClicked();
            }
        }

        protected override void OnDragReleased()
        {
            SnapToTaskbar();
            if (BedMoved != null)
            {
                BedMoved();
            }
        }

        public void SnapToTaskbar()
        {
            Rectangle wa = GetCurrentWorkArea();
            PosX = Clamp(PosX, wa.Left + 8, wa.Right - PropWidth - 8);
            PosY = wa.Bottom - PropHeight;
            Render(true);
        }
    }
    internal sealed class BalloonProp : LayeredPropForm
    {
        private float _swayPhase;
        private readonly Color _color;

        public bool IsAutonomous;
        public bool IsFloatingAway;
        public int AutonomousBoopsLeft;
        public float UntouchedSeconds;

        public BalloonProp(float x, float y, Color color, float scale)
        {
            _color = color;
            _swayPhase = (float)(new Random(Guid.NewGuid().GetHashCode()).NextDouble() * Math.PI * 2.0);
            PosX = x;
            PosY = y;
            VelY = -40f;
            RebuildGraphic(scale);
        }

        public void RebuildGraphic(float scale)
        {
            PropScale = scale < 0.5f ? 0.5f : scale;
            int px = Math.Max(2, (int)Math.Round(3f * PropScale));
            int w = 13 * px;
            int h = 19 * px;

            using (Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.SmoothingMode = SmoothingMode.None;

                string[] art = new string[]
                {
                    "....OOOOO....",
                    "..OOXXXXXOO..",
                    ".OXXWWXXXXXO.",
                    ".OXWWXXXXXXO.",
                    "OXXWXXXXXXXXO",
                    "OXXXXXXXXXXXO",
                    "OXXXXXXXXXXXO",
                    "OXXXXXXXXXDDO",
                    ".OXXXXXXXDDO.",
                    ".OXXXXXXDDDO.",
                    "..OOXXXXDOO..",
                    "....OOOOO....",
                    ".....OXO.....",
                    "......S......",
                    ".....S.......",
                    "......S......",
                    ".......S.....",
                    "......S......",
                    ".....S......."
                };

                Color dark = Color.FromArgb(255, Math.Max(0, _color.R - 55), Math.Max(0, _color.G - 55), Math.Max(0, _color.B - 55));
                Color outline = Color.FromArgb(255, 45, 35, 50);
                Color shine = Color.FromArgb(255, 255, 255, 255);
                Color strColor = Color.FromArgb(220, 210, 210, 220);

                using (SolidBrush bFill = new SolidBrush(_color))
                using (SolidBrush bDark = new SolidBrush(dark))
                using (SolidBrush bOut = new SolidBrush(outline))
                using (SolidBrush bShine = new SolidBrush(shine))
                using (SolidBrush bStr = new SolidBrush(strColor))
                {
                    for (int r = 0; r < art.Length; r++)
                    {
                        string row = art[r];
                        for (int c = 0; c < row.Length; c++)
                        {
                            char ch = row[c];
                            if (ch == '.') continue;
                            Brush b = bFill;
                            if (ch == 'O') b = bOut;
                            else if (ch == 'W') b = bShine;
                            else if (ch == 'D') b = bDark;
                            else if (ch == 'S') b = bStr;
                            g.FillRectangle(b, c * px, r * px, px, px);
                        }
                    }
                }

                SetPropBitmap(bmp);
            }
        }

        public void BoopUp(float kickX, float kickY)
        {
            VelX = kickX;
            VelY = kickY;
            UntouchedSeconds = 0f;
        }

        public bool IsOffscreenTop()
        {
            Rectangle wa = GetCurrentWorkArea();
            return PosY + PropHeight < wa.Top - 16;
        }

        protected override void OnDragStarted()
        {
            IsFloatingAway = false;
            UntouchedSeconds = 0f;
            if (IsAutonomous && AutonomousBoopsLeft < 3)
            {
                AutonomousBoopsLeft = 3;
            }
        }

        protected override void OnPropClicked()
        {
            IsFloatingAway = false;
            UntouchedSeconds = 0f;
            if (IsAutonomous && AutonomousBoopsLeft < 3)
            {
                AutonomousBoopsLeft = 3;
            }
            Random rng = new Random(Guid.NewGuid().GetHashCode());
            BoopUp((float)(rng.Next(-120, 121)) * PropScale, -260f * PropScale);
        }

        protected override void OnPropRightClicked()
        {
            // Natural playful boop on right-click too (no desktop UI)
            OnPropClicked();
        }

        public void StepPhysics(float dt, float physicsScale)
        {
            StepPhysics(dt, physicsScale, 0f);
        }

        public void StepPhysics(float dt, float physicsScale, float windVelX)
        {
            if (IsDragging) return;

            _swayPhase += dt * 2.6f;

            if (IsFloatingAway)
            {
                // Drift gracefully up and off the top of the screen
                VelY -= 115f * physicsScale * dt;
                if (VelY < -165f * physicsScale) VelY = -165f * physicsScale;
                VelX += ((float)Math.Sin(_swayPhase) * 28f * physicsScale + windVelX * 0.5f) * dt;
                VelX *= (float)Math.Pow(0.55, dt);

                PosX += VelX * dt;
                PosY += VelY * dt;
                Render(false);
                return;
            }

            UntouchedSeconds += dt;

            float gravity = 105f * physicsScale;
            VelY += gravity * dt;
            VelX += ((float)Math.Sin(_swayPhase) * 26f * physicsScale + windVelX) * dt;

            float drag = (float)Math.Pow(0.45, dt);
            VelX *= drag;
            if (VelY > 95f * physicsScale) VelY = 95f * physicsScale;

            PosX += VelX * dt;
            PosY += VelY * dt;

            Rectangle wa = GetCurrentWorkArea();
            if (PosX < wa.Left)
            {
                PosX = wa.Left;
                VelX = Math.Abs(VelX) * 0.75f + 20f;
            }
            else if (PosX > wa.Right - PropWidth)
            {
                PosX = wa.Right - PropWidth;
                VelX = -Math.Abs(VelX) * 0.75f - 20f;
            }

            if (PosY < wa.Top)
            {
                PosY = wa.Top;
                VelY = Math.Abs(VelY) * 0.5f;
            }
            else if (PosY > wa.Bottom - PropHeight)
            {
                PosY = wa.Bottom - PropHeight;
                VelY = -Math.Abs(VelY) * 0.65f;
                if (Math.Abs(VelY) < 18f) VelY = 0f;
            }

            Render(false);
        }
    }

    internal sealed class ToyProp : LayeredPropForm
    {
        public ToyKind Kind { get; private set; }
        public bool IsCarried;
        public bool PendingFetch;
        public bool IsAutonomous;
        public float UntouchedSeconds;

        public event Action<ToyProp> ToyThrown;
        public event Action<ToyProp> ToyGrabbed;

        public ToyProp(float x, float y, ToyKind kind, float scale)
        {
            Kind = kind;
            PosX = x;
            PosY = y;
            RebuildGraphic(scale);
        }

        public void RebuildGraphic(float scale)
        {
            PropScale = scale < 0.5f ? 0.5f : scale;
            int px = Math.Max(2, (int)Math.Round(1.8f * PropScale));
            string[] art;
            if (Kind == ToyKind.Ball)
            {
                art = new string[]
                {
                    "....OOOOOO....",
                    "..OOLLXXXXOO..",
                    ".OLXXWWXXXXXO.",
                    ".OXXWXXWXXXXO.",
                    "OXXWXXXXWXXXXO",
                    "OXXWXXXXWXXXDO",
                    "OXXXWXXWXXXXDO",
                    "OXXXXWWXXXXDDO",
                    "OXXXXXXXXXDDDO",
                    "OXXXXXXXXDDDDO",
                    ".OXXXXXXDDDDO.",
                    ".OXXXXDDDDDDO.",
                    "..OODDDDDDOO..",
                    "....OOOOOO...."
                };
            }
            else
            {
                art = new string[]
                {
                    ".OOO..........OOO.",
                    "OLLXO........OXXXO",
                    "OLXXOOOOOOOOOOXXXO",
                    ".OLXXXXXXXXXXXXDO.",
                    "OXXOOOOOOOOOODDDDO",
                    "ODDXO........ODDD.",
                    ".OOO..........OOO."
                };
            }

            int cols = art[0].Length;
            int rows = art.Length;
            using (Bitmap bmp = new Bitmap(cols * px, rows * px, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.SmoothingMode = SmoothingMode.None;

                Color mainColor = (Kind == ToyKind.Ball) ? Color.FromArgb(255, 166, 232, 62) : Color.FromArgb(255, 248, 238, 214);
                Color lightColor = (Kind == ToyKind.Ball) ? Color.FromArgb(255, 212, 250, 120) : Color.FromArgb(255, 255, 250, 238);
                Color shadeColor = (Kind == ToyKind.Ball) ? Color.FromArgb(255, 108, 174, 34) : Color.FromArgb(255, 206, 186, 152);
                Color stripeColor = Color.FromArgb(255, 255, 255, 255);
                Color outline = Color.FromArgb(255, 48, 36, 32);

                using (SolidBrush bMain = new SolidBrush(mainColor))
                using (SolidBrush bLight = new SolidBrush(lightColor))
                using (SolidBrush bShade = new SolidBrush(shadeColor))
                using (SolidBrush bStripe = new SolidBrush(stripeColor))
                using (SolidBrush bOut = new SolidBrush(outline))
                {
                    for (int r = 0; r < rows; r++)
                    {
                        for (int c = 0; c < cols; c++)
                        {
                            char ch = art[r][c];
                            if (ch == '.') continue;
                            Brush b = bMain;
                            if (ch == 'O') b = bOut;
                            else if (ch == 'L') b = bLight;
                            else if (ch == 'W' || ch == 'S') b = bStripe;
                            else if (ch == 'D') b = bShade;
                            g.FillRectangle(b, c * px, r * px, px, px);
                        }
                    }
                }

                SetPropBitmap(bmp);
            }
        }

        public void Kick(float vx, float vy)
        {
            VelX = vx;
            VelY = vy;
            UntouchedSeconds = 0f;
        }

        protected override void OnDragStarted()
        {
            if (IsCarried)
            {
                IsCarried = false;
            }
            PendingFetch = false;
            UntouchedSeconds = 0f;
            if (ToyGrabbed != null)
            {
                ToyGrabbed(this);
            }
        }

        protected override void OnDragReleased()
        {
            IsCarried = false;
            PendingFetch = true;
            UntouchedSeconds = 0f;
            if (ToyThrown != null)
            {
                ToyThrown(this);
            }
        }

        protected override void OnPropClicked()
        {
            if (IsCarried) return;
            Random rng = new Random(Guid.NewGuid().GetHashCode());
            Kick((float)rng.Next(-220, 221) * PropScale, -280f * PropScale);
            PendingFetch = true;
            UntouchedSeconds = 0f;
            if (ToyThrown != null)
            {
                ToyThrown(this);
            }
        }

        protected override void OnPropRightClicked()
        {
            // Playful toss instead of deleting silently so desktop stays Zero-UI
            OnPropClicked();
        }

        public void StepPhysics(float dt, float physicsScale)
        {
            if (IsDragging || IsCarried)
            {
                UntouchedSeconds = 0f;
                return;
            }

            float gravity = 920f * physicsScale;
            VelY += gravity * dt;
            PosX += VelX * dt;
            PosY += VelY * dt;

            Rectangle wa = GetCurrentWorkArea();
            float groundY = wa.Bottom - PropHeight;

            if (PosY >= groundY)
            {
                PosY = groundY;
                if (Math.Abs(VelY) > 65f * physicsScale)
                {
                    VelY = -VelY * 0.56f;
                }
                else
                {
                    VelY = 0f;
                }
                VelX *= (float)Math.Pow(0.08, dt);
                if (Math.Abs(VelX) < 6f) VelX = 0f;

                if (VelX == 0f && VelY == 0f && !PendingFetch)
                {
                    UntouchedSeconds += dt;
                }
            }

            if (PosX < wa.Left)
            {
                PosX = wa.Left;
                VelX = Math.Abs(VelX) * 0.7f;
            }
            else if (PosX > wa.Right - PropWidth)
            {
                PosX = wa.Right - PropWidth;
                VelX = -Math.Abs(VelX) * 0.7f;
            }

            Render(false);
        }
    }

    internal sealed class FoodBowlProp : LayeredPropForm
    {
        private float _scale;
        public int FoodLevel { get; private set; }
        public event Action BowlRefilled;

        public FoodBowlProp(float x, Rectangle workArea, float scale)
        {
            _scale = scale;
            FoodLevel = 0;
            RebuildGraphic(scale);

            PosX = Clamp(x, workArea.Left + 20, workArea.Right - PropWidth - 20);
            PosY = workArea.Bottom - PropHeight;
            Render(true);
        }

        public void Refill()
        {
            FoodLevel = 4;
            RebuildGraphic(_scale);
            if (BowlRefilled != null)
            {
                BowlRefilled();
            }
        }

        public bool TakeBite()
        {
            if (FoodLevel <= 0) return false;
            FoodLevel--;
            RebuildGraphic(_scale);
            return true;
        }

        public void RebuildGraphic(float scale)
        {
            _scale = scale;
            int px = Math.Max(2, (int)Math.Round(3f * scale));
            int cols = 16;
            int rows = 10;

            using (Bitmap bmp = new Bitmap(cols * px, rows * px, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.SmoothingMode = SmoothingMode.None;

                string[] foodArt;
                if (FoodLevel >= 4)
                {
                    foodArt = new string[]
                    {
                        ".....OOOOOO.....",
                        "...OOKLKKLKOO...",
                        "..OKLKKKKKDKLO..",
                        ".OOKKKKKKKKKKOO."
                    };
                }
                else if (FoodLevel == 3)
                {
                    foodArt = new string[]
                    {
                        "................",
                        "....OOOOOOOO....",
                        "..OKLKKKKKDKLO..",
                        ".OOKKKKKKKKKKOO."
                    };
                }
                else if (FoodLevel == 2)
                {
                    foodArt = new string[]
                    {
                        "................",
                        "................",
                        "...OOKLKKDKOO...",
                        ".OOKKKKKKKKKKOO."
                    };
                }
                else if (FoodLevel == 1)
                {
                    foodArt = new string[]
                    {
                        "................",
                        "................",
                        "................",
                        "..OOOKKDKLKKOO.."
                    };
                }
                else
                {
                    foodArt = new string[]
                    {
                        "................",
                        "................",
                        "................",
                        "................"
                    };
                }

                string[] bowlArt = new string[]
                {
                    "..OOOOOOOOOOOO..",
                    ".OOWWWWWWWWWROO.",
                    "OORRRRRRRRRRRROO",
                    "ORRRRRRRRRRRRDRO",
                    "ORRRRRRRRRRRDDRO",
                    ".OOOOOOOOOOOOOO."
                };

                using (SolidBrush bOut = new SolidBrush(Color.FromArgb(255, 52, 28, 22)))
                using (SolidBrush bBowl = new SolidBrush(Color.FromArgb(255, 182, 112, 72)))
                using (SolidBrush bBowlDark = new SolidBrush(Color.FromArgb(255, 146, 82, 52)))
                using (SolidBrush bShine = new SolidBrush(Color.FromArgb(255, 212, 148, 102)))
                using (SolidBrush bKibble = new SolidBrush(Color.FromArgb(255, 134, 82, 46)))
                using (SolidBrush bKibbleLight = new SolidBrush(Color.FromArgb(255, 174, 114, 68)))
                using (SolidBrush bKibbleDark = new SolidBrush(Color.FromArgb(255, 92, 52, 28)))
                {
                    for (int r = 0; r < foodArt.Length; r++)
                    {
                        for (int c = 0; c < cols; c++)
                        {
                            char ch = foodArt[r][c];
                            if (ch == '.') continue;
                            Brush b = bKibble;
                            if (ch == 'O') b = bOut;
                            else if (ch == 'L') b = bKibbleLight;
                            else if (ch == 'D') b = bKibbleDark;
                            g.FillRectangle(b, c * px, r * px, px, px);
                        }
                    }

                    for (int r = 0; r < bowlArt.Length; r++)
                    {
                        for (int c = 0; c < cols; c++)
                        {
                            char ch = bowlArt[r][c];
                            if (ch == '.') continue;
                            Brush b = bBowl;
                            if (ch == 'O') b = bOut;
                            else if (ch == 'W') b = bShine;
                            else if (ch == 'D') b = bBowlDark;
                            g.FillRectangle(b, c * px, (r + 4) * px, px, px);
                        }
                    }
                }

                SetPropBitmap(bmp);
            }
        }

        protected override void OnPropClicked()
        {
            Refill();
        }

        protected override void OnDragReleased()
        {
            SnapToTaskbar();
        }

        public void SnapToTaskbar()
        {
            Rectangle wa = GetCurrentWorkArea();
            PosX = Clamp(PosX, wa.Left + 8, wa.Right - PropWidth - 8);
            PosY = wa.Bottom - PropHeight;
            Render(true);
        }
    }
    internal sealed class CrumbProp : LayeredPropForm
    {
        public bool OnGround { get; private set; }

        public CrumbProp(float x, float y, float vx, float vy, float scale)
        {
            PosX = x;
            PosY = y;
            VelX = vx;
            VelY = vy;
            OnGround = false;
            RebuildGraphic(scale);
        }

        public void RebuildGraphic(float scale)
        {
            int px = Math.Max(2, (int)Math.Round(2.5f * scale));
            string[] art = new string[]
            {
                ".OO.",
                "OLKO",
                "OKDO",
                ".OO."
            };

            using (Bitmap bmp = new Bitmap(4 * px, 4 * px, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.SmoothingMode = SmoothingMode.None;

                using (SolidBrush bOut = new SolidBrush(Color.FromArgb(255, 58, 36, 22)))
                using (SolidBrush bMain = new SolidBrush(Color.FromArgb(255, 162, 102, 52)))
                using (SolidBrush bLight = new SolidBrush(Color.FromArgb(255, 206, 146, 86)))
                using (SolidBrush bDark = new SolidBrush(Color.FromArgb(255, 118, 68, 30)))
                {
                    for (int r = 0; r < 4; r++)
                    {
                        for (int c = 0; c < 4; c++)
                        {
                            char ch = art[r][c];
                            if (ch == '.') continue;
                            Brush b = bMain;
                            if (ch == 'O') b = bOut;
                            else if (ch == 'L') b = bLight;
                            else if (ch == 'D') b = bDark;
                            g.FillRectangle(b, c * px, r * px, px, px);
                        }
                    }
                }

                SetPropBitmap(bmp);
            }

            if (OnGround)
            {
                Rectangle wa = GetCurrentWorkArea();
                PosX = Clamp(PosX, wa.Left + 4, wa.Right - PropWidth - 4);
                PosY = wa.Bottom - PropHeight;
                Render(true);
            }
        }

        protected override void OnDragReleased()
        {
            OnGround = false;
        }

        public void StepPhysics(float dt, float physicsScale)
        {
            if (OnGround || IsDragging) return;

            VelY += 860f * physicsScale * dt;
            PosX += VelX * dt;
            PosY += VelY * dt;

            Rectangle wa = GetCurrentWorkArea();
            float groundY = wa.Bottom - PropHeight;

            if (PosX < wa.Left + 4)
            {
                PosX = wa.Left + 4;
                VelX = Math.Abs(VelX) * 0.4f;
            }
            else if (PosX > wa.Right - PropWidth - 4)
            {
                PosX = wa.Right - PropWidth - 4;
                VelX = -Math.Abs(VelX) * 0.4f;
            }

            if (PosY >= groundY)
            {
                PosY = groundY;
                VelX = 0f;
                VelY = 0f;
                OnGround = true;
            }

            Render(false);
        }
    }

    internal sealed class LaserDotProp : LayeredPropForm
    {
        public LaserDotProp(float scale)
        {
            RebuildGraphic(scale);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= NativeMethods.WS_EX_TRANSPARENT;
                return cp;
            }
        }

        public void RebuildGraphic(float scale)
        {
            int px = Math.Max(2, (int)Math.Round(2.4f * scale));
            string[] art = new string[]
            {
                "..GGG..",
                ".GRRRG.",
                "GRWWWRG",
                "GRWWWRG",
                "GRWWWRG",
                ".GRRRG.",
                "..GGG.."
            };

            int size = art.Length * px;
            using (Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.SmoothingMode = SmoothingMode.None;

                using (SolidBrush bGlow = new SolidBrush(Color.FromArgb(115, 255, 42, 42)))
                using (SolidBrush bRed = new SolidBrush(Color.FromArgb(235, 255, 58, 58)))
                using (SolidBrush bCore = new SolidBrush(Color.FromArgb(255, 255, 232, 232)))
                {
                    for (int r = 0; r < art.Length; r++)
                    {
                        string row = art[r];
                        for (int c = 0; c < row.Length; c++)
                        {
                            char ch = row[c];
                            if (ch == '.') continue;
                            Brush b = bGlow;
                            if (ch == 'R') b = bRed;
                            else if (ch == 'W') b = bCore;
                            g.FillRectangle(b, c * px, r * px, px, px);
                        }
                    }
                }

                SetPropBitmap(bmp);
            }
        }

        public void MoveToCursor(Point cursorScreen)
        {
            PosX = cursorScreen.X - PropWidth * 0.5f;
            PosY = cursorScreen.Y - PropHeight * 0.5f;
            Render(false);
        }
    }

    internal sealed class ButterflyProp : LayeredPropForm
    {
        private float _scale;
        private float _phase;
        private float _flapTimer;
        private bool _wingsOpen = true;
        private IntPtr _hBmpOpen = IntPtr.Zero;
        private IntPtr _hBmpClosed = IntPtr.Zero;
        private int _cachedW;
        private int _cachedH;
        private float _targetX;
        private float _targetY;
        private float _retargetTimer;
        private readonly Color _wingColor;
        private readonly Random _rng = new Random(Guid.NewGuid().GetHashCode());

        public float RemainingSeconds = 26f;
        public bool IsFlyingAway;
        public bool IsFirefly { get; private set; }

        public ButterflyProp(float x, float y, Color wingColor, float scale, bool isFirefly = false)
        {
            _wingColor = wingColor;
            _scale = scale;
            IsFirefly = isFirefly;
            RemainingSeconds = isFirefly ? 32f : 26f;
            PosX = x;
            PosY = y;
            _targetX = x;
            _targetY = y;
            _phase = (float)(_rng.NextDouble() * Math.PI * 2.0);
            RebuildGraphic(scale);
        }

        private IntPtr CreateWingHBitmap(bool wingsOpen, float scale, out int width, out int height)
        {
            int px = Math.Max(2, (int)Math.Round(2.6f * scale));
            string[] art = wingsOpen
                ? new string[]
                {
                    ".OO...OO.",
                    "OXXO.OXXO",
                    "OXWOOOWXO",
                    ".OXXBXXO.",
                    "OXXOBOXXO",
                    ".OO.B.OO."
                }
                : new string[]
                {
                    ".........",
                    "...O.O...",
                    "..OXBXO..",
                    "..OXBXO..",
                    "...OBO...",
                    "....B...."
                };

            int cols = art[0].Length;
            int rows = art.Length;
            width = cols * px;
            height = rows * px;
            using (Bitmap bmp = new Bitmap(width, height, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.SmoothingMode = SmoothingMode.None;

                using (SolidBrush bOut = new SolidBrush(Color.FromArgb(255, 48, 34, 42)))
                using (SolidBrush bWing = new SolidBrush(_wingColor))
                using (SolidBrush bShine = new SolidBrush(Color.FromArgb(255, 255, 248, 210)))
                using (SolidBrush bBody = new SolidBrush(Color.FromArgb(255, 58, 46, 40)))
                {
                    for (int r = 0; r < rows; r++)
                    {
                        for (int c = 0; c < cols; c++)
                        {
                            char ch = art[r][c];
                            if (ch == '.') continue;
                            Brush b = bWing;
                            if (ch == 'O') b = bOut;
                            else if (ch == 'W') b = bShine;
                            else if (ch == 'B') b = bBody;
                            g.FillRectangle(b, c * px, r * px, px, px);
                        }
                    }
                }
                using (Bitmap premul = SpriteAtlas.CreatePremultipliedCopy(bmp))
                {
                    return premul.GetHbitmap(Color.FromArgb(0));
                }
            }
        }

        private IntPtr CreateFireflyHBitmap(bool brightGlow, float scale, out int width, out int height)
        {
            int px = Math.Max(2, (int)Math.Round(2.5f * scale));
            string[] art = brightGlow
                ? new string[]
                {
                    "..HHHHH..",
                    ".HHMMMHH.",
                    "HMMBBBMMH",
                    "HMBWWBBMH",
                    "HMBWWCBMH",
                    "HMMBCCMMH",
                    ".HHMMMHH.",
                    "..HHHHH..",
                    "........."
                }
                : new string[]
                {
                    ".........",
                    "..HHHHH..",
                    ".HHMMMHH.",
                    ".HMBBBMH.",
                    ".HMBWCMH.",
                    ".HMMCMMH.",
                    "..HHHHH..",
                    ".........",
                    "........."
                };

            int cols = art[0].Length;
            int rows = art.Length;
            width = cols * px;
            height = rows * px;
            using (Bitmap bmp = new Bitmap(width, height, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.SmoothingMode = SmoothingMode.None;

                using (SolidBrush bHalo = new SolidBrush(Color.FromArgb(52, 255, 206, 72)))
                using (SolidBrush bMid = new SolidBrush(Color.FromArgb(138, 255, 218, 86)))
                using (SolidBrush bBright = new SolidBrush(Color.FromArgb(255, 255, 238, 128)))
                using (SolidBrush bCore = new SolidBrush(Color.FromArgb(255, 255, 252, 224)))
                using (SolidBrush bBody = new SolidBrush(Color.FromArgb(220, 68, 52, 40)))
                {
                    for (int r = 0; r < rows; r++)
                    {
                        for (int c = 0; c < cols; c++)
                        {
                            char ch = art[r][c];
                            if (ch == '.') continue;
                            Brush b = bBright;
                            if (ch == 'H') b = bHalo;
                            else if (ch == 'M') b = bMid;
                            else if (ch == 'W') b = bCore;
                            else if (ch == 'C') b = bBody;
                            g.FillRectangle(b, c * px, r * px, px, px);
                        }
                    }
                }
                using (Bitmap premul = SpriteAtlas.CreatePremultipliedCopy(bmp))
                {
                    return premul.GetHbitmap(Color.FromArgb(0));
                }
            }
        }

        private void DisposeCachedWingBitmaps()
        {
            if (_hBmpOpen != IntPtr.Zero)
            {
                NativeMethods.DeleteObject(_hBmpOpen);
                _hBmpOpen = IntPtr.Zero;
            }
            if (_hBmpClosed != IntPtr.Zero)
            {
                NativeMethods.DeleteObject(_hBmpClosed);
                _hBmpClosed = IntPtr.Zero;
            }
        }

        public void RebuildGraphic(float scale)
        {
            _scale = scale;
            DisposeCachedWingBitmaps();
            int w, h;
            if (IsFirefly)
            {
                _hBmpOpen = CreateFireflyHBitmap(true, scale, out w, out h);
                _hBmpClosed = CreateFireflyHBitmap(false, scale, out w, out h);
            }
            else
            {
                _hBmpOpen = CreateWingHBitmap(true, scale, out w, out h);
                _hBmpClosed = CreateWingHBitmap(false, scale, out w, out h);
            }
            _cachedW = w;
            _cachedH = h;
            UseExternalHBitmap(_wingsOpen ? _hBmpOpen : _hBmpClosed, _cachedW, _cachedH);
        }

        protected override void Dispose(bool disposing)
        {
            DisposeCachedWingBitmaps();
            base.Dispose(disposing);
        }

        public void ScareUp(float kickX)
        {
            VelX = kickX;
            VelY = (IsFirefly ? -115f : -165f) * _scale;
            _retargetTimer = 0.8f;
        }

        public bool IsOffscreenTop()
        {
            Rectangle wa = GetCurrentWorkArea();
            return PosY + PropHeight < wa.Top - 16;
        }

        protected override void OnPropClicked()
        {
            ScareUp((_rng.Next(2) == 0 ? 1f : -1f) * 140f * _scale);
        }

        public void StepPhysics(float dt, float physicsScale, float groundY)
        {
            if (IsDragging) return;

            _flapTimer += dt;
            float flapInterval = IsFirefly ? 0.42f : 0.16f;
            if (_flapTimer >= flapInterval)
            {
                _flapTimer = 0f;
                _wingsOpen = !_wingsOpen;
                UseExternalHBitmap(_wingsOpen ? _hBmpOpen : _hBmpClosed, _cachedW, _cachedH);
            }

            _phase += dt * (IsFirefly ? 2.8f : 5.2f);
            if (IsFirefly)
            {
                Alpha = (byte)(215 + Math.Round(40.0 * Math.Sin(_phase * 1.1)));
            }

            if (IsFlyingAway)
            {
                VelY -= 120f * physicsScale * dt;
                if (VelY < -170f * physicsScale) VelY = -170f * physicsScale;
                VelX += (float)Math.Sin(_phase) * 45f * physicsScale * dt;
                PosX += VelX * dt;
                PosY += VelY * dt;
                Render(false);
                return;
            }

            RemainingSeconds -= dt;
            if (RemainingSeconds <= 0f)
            {
                IsFlyingAway = true;
                return;
            }

            Rectangle wa = GetCurrentWorkArea();
            _retargetTimer -= dt;
            if (_retargetTimer <= 0f)
            {
                _retargetTimer = IsFirefly
                    ? (2.0f + (float)_rng.NextDouble() * 1.6f)
                    : (1.4f + (float)_rng.NextDouble() * 1.6f);
                _targetX = wa.Left + 60f + (float)_rng.NextDouble() * Math.Max(80f, wa.Width - 120f);
                float minY = Math.Max(wa.Top + 40f, groundY - 220f * physicsScale);
                float maxY = groundY - 22f * physicsScale;
                _targetY = minY + (float)_rng.NextDouble() * Math.Max(30f, maxY - minY);
            }

            float dx = _targetX - PosX;
            float dy = _targetY - PosY;
            float maxVx = (IsFirefly ? 85f : 150f) * physicsScale;
            float maxVy = (IsFirefly ? 70f : 120f) * physicsScale;
            float bobAmp = (IsFirefly ? 28f : 55f) * physicsScale;
            VelX += Clamp(dx * 2.2f, -maxVx, maxVx) * dt;
            VelY += Clamp(dy * 2.2f, -maxVy, maxVy) * dt;
            VelY += (float)Math.Sin(_phase) * bobAmp * dt;

            float damp = (float)Math.Pow(0.28, dt);
            VelX *= damp;
            VelY *= damp;

            PosX = Clamp(PosX + VelX * dt, wa.Left + 16f, wa.Right - PropWidth - 16f);
            PosY = Clamp(PosY + VelY * dt, wa.Top + 16f, groundY - 10f * physicsScale);
            Render(false);
        }
    }

    internal sealed class SunbeamProp : LayeredPropForm
    {
        public float AgeSeconds;
        public float DurationSeconds = 52f;

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= NativeMethods.WS_EX_TRANSPARENT;
                return cp;
            }
        }

        public SunbeamProp(float x, Rectangle workArea, float scale)
        {
            RebuildGraphic(scale);
            PosX = Clamp(x, workArea.Left + 24, workArea.Right - PropWidth - 24);
            PosY = workArea.Bottom - PropHeight;
            Alpha = 1;
            Render(true);
        }

        public void RebuildGraphic(float scale)
        {
            PropScale = scale < 0.5f ? 0.5f : scale;
            int px = Math.Max(2, (int)Math.Round(3f * PropScale));
            int cols = 28;
            int rows = 8;

            using (Bitmap bmp = new Bitmap(cols * px, rows * px, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.SmoothingMode = SmoothingMode.None;

                using (SolidBrush bOuter = new SolidBrush(Color.FromArgb(55, 255, 232, 128)))
                using (SolidBrush bMid = new SolidBrush(Color.FromArgb(95, 255, 238, 150)))
                using (SolidBrush bCore = new SolidBrush(Color.FromArgb(130, 255, 248, 196)))
                {
                    g.FillRectangle(bOuter, 4 * px, 0, (cols - 8) * px, rows * px);
                    g.FillRectangle(bMid, 2 * px, 2 * px, (cols - 4) * px, (rows - 2) * px);
                    g.FillRectangle(bCore, 6 * px, 4 * px, (cols - 12) * px, (rows - 4) * px);
                }
                SetPropBitmap(bmp);
            }
        }

        public bool StepFade(float dt)
        {
            AgeSeconds += dt;
            if (AgeSeconds >= DurationSeconds) return false;

            float fade = 1f;
            if (AgeSeconds < 2.5f) fade = AgeSeconds / 2.5f;
            else if (AgeSeconds > DurationSeconds - 3.0f) fade = (DurationSeconds - AgeSeconds) / 3.0f;

            byte targetAlpha = (byte)Math.Max(1, Math.Min(255, (int)Math.Round(215f * fade)));
            Alpha = targetAlpha;
            return true;
        }
    }

    internal sealed class UmbrellaProp : LayeredPropForm
    {
        public event Action UmbrellaClicked;
        public event Action UmbrellaMoved;

        public bool IsAutoRain;

        public UmbrellaProp(float x, Rectangle workArea, float scale)
        {
            RebuildGraphic(scale);
            PosX = Clamp(x, workArea.Left + 8, workArea.Right - PropWidth - 8);
            PosY = workArea.Bottom - PropHeight;
            Render(true);
        }

        public void RebuildGraphic(float scale)
        {
            string[] art = new string[]
            {
                "............OO............",
                "...........OLLO...........",
                "........OOOXLLXOOO........",
                "......OOXXLLWWLLXXOO......",
                "....OOXXXWWWWWXXXXXOO.....",
                "...OXXXXWWWWWWXXXXXXXO....",
                "..OXXXXWWWWWWWWXXXXXXXO...",
                ".OXXXXWWWWWWWWWWXXXXXXXO..",
                ".OXXDDWWWWWWWWWWDDXXXXXDO.",
                "OODDDDOOWWWWWWOODDDDOODDDO",
                ".OOOOO..OOOOOO..OOOO..OOO.",
                "............PP............",
                "............PP............",
                "............PP............",
                "............PP............",
                "............PP............",
                "............PP............",
                "............PP............",
                "............PP............",
                "............PP............",
                "............PP............",
                "............PP............",
                "............PP............",
                "............PP............",
                "............PP............",
                "............PP............",
                "............PP............",
                "............PP............",
                "............PP............",
                "...........OHHO...........",
                "..........OH..HO..........",
                "...........OOOO..........."
            };

            int cols = art[0].Length;
            int rows = art.Length;
            int px = Math.Max(3, (int)Math.Round(5.4f * scale));

            using (Bitmap bmp = new Bitmap(cols * px, rows * px, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.SmoothingMode = SmoothingMode.None;

                using (SolidBrush bOut = new SolidBrush(Color.FromArgb(255, 58, 36, 30)))
                using (SolidBrush bMain = new SolidBrush(Color.FromArgb(255, 224, 62, 54)))
                using (SolidBrush bLight = new SolidBrush(Color.FromArgb(255, 250, 118, 96)))
                using (SolidBrush bDark = new SolidBrush(Color.FromArgb(255, 174, 38, 34)))
                using (SolidBrush bStripe = new SolidBrush(Color.FromArgb(255, 255, 240, 206)))
                using (SolidBrush bPole = new SolidBrush(Color.FromArgb(255, 138, 92, 56)))
                using (SolidBrush bHandle = new SolidBrush(Color.FromArgb(255, 186, 128, 76)))
                {
                    for (int r = 0; r < rows; r++)
                    {
                        string line = art[r];
                        for (int c = 0; c < cols; c++)
                        {
                            char ch = line[c];
                            if (ch == '.') continue;
                            Brush b = bMain;
                            if (ch == 'O') b = bOut;
                            else if (ch == 'L') b = bLight;
                            else if (ch == 'D') b = bDark;
                            else if (ch == 'W') b = bStripe;
                            else if (ch == 'P') b = bPole;
                            else if (ch == 'H') b = bHandle;
                            g.FillRectangle(b, c * px, r * px, px, px);
                        }
                    }
                }

                SetPropBitmap(bmp);
            }
        }

        protected override void OnPropClicked()
        {
            if (UmbrellaClicked != null)
            {
                UmbrellaClicked();
            }
        }

        protected override void OnDragReleased()
        {
            SnapToTaskbar();
            if (UmbrellaMoved != null)
            {
                UmbrellaMoved();
            }
        }

        public void SnapToTaskbar()
        {
            Rectangle wa = GetCurrentWorkArea();
            PosX = Clamp(PosX, wa.Left + 8, wa.Right - PropWidth - 8);
            PosY = wa.Bottom - PropHeight;
            Render(true);
        }
    }

    internal sealed class WaterBowlProp : LayeredPropForm
    {
        private float _scale;
        public int WaterLevel { get; private set; }
        public event Action BowlRefilled;

        public WaterBowlProp(float x, Rectangle workArea, float scale)
        {
            _scale = scale;
            WaterLevel = 4;
            RebuildGraphic(scale);

            PosX = Clamp(x, workArea.Left + 20, workArea.Right - PropWidth - 20);
            PosY = workArea.Bottom - PropHeight;
            Render(true);
        }

        public void Refill()
        {
            WaterLevel = 4;
            RebuildGraphic(_scale);
            if (BowlRefilled != null)
            {
                BowlRefilled();
            }
        }

        public bool TakeSip()
        {
            if (WaterLevel <= 0) return false;
            WaterLevel--;
            RebuildGraphic(_scale);
            return true;
        }

        public void RebuildGraphic(float scale)
        {
            _scale = scale;
            int px = Math.Max(2, (int)Math.Round(3f * scale));
            int cols = 16;
            int rows = 9;

            using (Bitmap bmp = new Bitmap(cols * px, rows * px, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.SmoothingMode = SmoothingMode.None;

                string waterRow1 = "................";
                string waterRow2 = "................";
                if (WaterLevel >= 4)
                {
                    waterRow1 = "..OOWWWAAAWWOO..";
                    waterRow2 = ".OOAAWWAAAAAADO.";
                }
                else if (WaterLevel == 3)
                {
                    waterRow1 = "................";
                    waterRow2 = "..OOAWWAAAADOO..";
                }
                else if (WaterLevel == 2)
                {
                    waterRow1 = "................";
                    waterRow2 = "...OOAAWAADOO...";
                }
                else if (WaterLevel == 1)
                {
                    waterRow1 = "................";
                    waterRow2 = "....OOAADDOO....";
                }

                string[] art = new string[]
                {
                    waterRow1,
                    waterRow2,
                    "..OOOOOOOOOOOO..",
                    ".OOSSSSSSSSSSOO.",
                    "OOBBBBBBBBBBBBOO",
                    "OBBBBBBBBBBBBBDO",
                    "OBBBBBBBBBBBBBDO",
                    "OBBBBBBBBBBBBBDO",
                    ".OOOOOOOOOOOOOO."
                };

                using (SolidBrush bOut = new SolidBrush(Color.FromArgb(255, 28, 42, 64)))
                using (SolidBrush bBowl = new SolidBrush(Color.FromArgb(255, 64, 134, 204)))
                using (SolidBrush bBowlDark = new SolidBrush(Color.FromArgb(255, 42, 96, 162)))
                using (SolidBrush bShine = new SolidBrush(Color.FromArgb(255, 136, 198, 246)))
                using (SolidBrush bWater = new SolidBrush(Color.FromArgb(255, 86, 206, 255)))
                using (SolidBrush bWaterShine = new SolidBrush(Color.FromArgb(255, 212, 248, 255)))
                using (SolidBrush bWaterDark = new SolidBrush(Color.FromArgb(255, 48, 162, 224)))
                {
                    for (int r = 0; r < rows; r++)
                    {
                        for (int c = 0; c < cols; c++)
                        {
                            char ch = art[r][c];
                            if (ch == '.') continue;
                            Brush b = bBowl;
                            if (ch == 'O') b = bOut;
                            else if (ch == 'S') b = bShine;
                            else if (ch == 'D') b = (r < 2 ? bWaterDark : bBowlDark);
                            else if (ch == 'A') b = bWater;
                            else if (ch == 'W') b = bWaterShine;
                            g.FillRectangle(b, c * px, r * px, px, px);
                        }
                    }
                }

                SetPropBitmap(bmp);
            }
        }

        protected override void OnPropClicked()
        {
            Refill();
        }

        protected override void OnDragReleased()
        {
            SnapToTaskbar();
        }

        public void SnapToTaskbar()
        {
            Rectangle wa = GetCurrentWorkArea();
            PosX = Clamp(PosX, wa.Left + 8, wa.Right - PropWidth - 8);
            PosY = wa.Bottom - PropHeight;
            Render(true);
        }
    }

    internal sealed class TreasureProp : LayeredPropForm
    {
        public const float MaxIdleSeconds = 180f;
        public TreasureKind Kind { get; private set; }
        public bool OnGround { get; private set; }
        public bool IsCarried;
        public float UntouchedSeconds;

        public TreasureProp(TreasureKind kind, float x, float y, float scale)
        {
            Kind = kind;
            PosX = x;
            PosY = y;
            OnGround = false;
            RebuildGraphic(scale);
        }

        public void RebuildGraphic(float scale)
        {
            int px = Math.Max(2, (int)Math.Round(2.6f * scale));
            string[] art;
            if (Kind == TreasureKind.GoldenBone)
            {
                art = new string[]
                {
                    ".OO........OO.",
                    "OLLO......OLLO",
                    "OLGOOOOOOOOGDO",
                    ".OOGGGGGGGGDO.",
                    "OLLO......OLLO",
                    ".OO........OO."
                };
            }
            else if (Kind == TreasureKind.Sock)
            {
                art = new string[]
                {
                    "..OOOOOO...",
                    ".OSSSSSSO..",
                    ".OCCCCCCOO.",
                    ".ORRRRRRRO.",
                    ".OCCCCCCRO.",
                    ".ORRRRRRRRO",
                    ".OORRRRRRRO",
                    "...OOOOOOO."
                };
            }
            else
            {
                art = new string[]
                {
                    "....OO....",
                    "...OLLO...",
                    ".OOLLLLO..",
                    "OLLOOOOLLO",
                    "OOOOOOODDO",
                    ".OODDDDDO.",
                    "...OODO...",
                    "....OO...."
                };
            }

            int rows = art.Length;
            int cols = art[0].Length;
            using (Bitmap bmp = new Bitmap(cols * px, rows * px, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.SmoothingMode = SmoothingMode.None;

                using (SolidBrush bOut = new SolidBrush(Color.FromArgb(255, 58, 36, 22)))
                using (SolidBrush bGold = new SolidBrush(Color.FromArgb(255, 246, 196, 48)))
                using (SolidBrush bGoldLight = new SolidBrush(Color.FromArgb(255, 255, 242, 152)))
                using (SolidBrush bGoldDark = new SolidBrush(Color.FromArgb(255, 194, 134, 24)))
                using (SolidBrush bRed = new SolidBrush(Color.FromArgb(255, 226, 86, 78)))
                using (SolidBrush bCream = new SolidBrush(Color.FromArgb(255, 248, 238, 214)))
                using (SolidBrush bLeaf = new SolidBrush(Color.FromArgb(255, 228, 114, 38)))
                using (SolidBrush bLeafLight = new SolidBrush(Color.FromArgb(255, 248, 178, 52)))
                using (SolidBrush bLeafDark = new SolidBrush(Color.FromArgb(255, 166, 68, 22)))
                {
                    for (int r = 0; r < rows; r++)
                    {
                        for (int c = 0; c < cols; c++)
                        {
                            char ch = art[r][c];
                            if (ch == '.') continue;
                            Brush b = bOut;
                            if (ch == 'G') b = bGold;
                            else if (ch == 'L') b = (Kind == TreasureKind.AutumnLeaf ? bLeafLight : bGoldLight);
                            else if (ch == 'D') b = (Kind == TreasureKind.AutumnLeaf ? bLeafDark : bGoldDark);
                            else if (ch == 'R') b = bRed;
                            else if (ch == 'C') b = bCream;
                            else if (ch == 'S') b = bLeafLight;
                            else if (ch == 'O') b = (Kind == TreasureKind.AutumnLeaf && r > 2 && r < 5 && c > 1 && c < 7 ? bLeaf : bOut);
                            g.FillRectangle(b, c * px, r * px, px, px);
                        }
                    }
                }

                SetPropBitmap(bmp);
            }

            if (OnGround && !IsCarried)
            {
                Rectangle wa = GetCurrentWorkArea();
                PosX = Clamp(PosX, wa.Left + 4, wa.Right - PropWidth - 4);
                PosY = wa.Bottom - PropHeight;
                Render(true);
            }
        }

        protected override void OnDragStarted()
        {
            IsCarried = false;
            UntouchedSeconds = 0f;
            Alpha = 255;
        }

        protected override void OnDragReleased()
        {
            OnGround = false;
            UntouchedSeconds = 0f;
        }

        public void DropAt(float vx, float vy)
        {
            IsCarried = false;
            OnGround = false;
            VelX = vx;
            VelY = vy;
            UntouchedSeconds = 0f;
        }

        public void StepPhysics(float dt, float physicsScale)
        {
            if (IsCarried || IsDragging) return;
            UntouchedSeconds += dt;
            if (OnGround) return;

            VelY += 860f * physicsScale * dt;
            PosX += VelX * dt;
            PosY += VelY * dt;

            Rectangle wa = GetCurrentWorkArea();
            float groundY = wa.Bottom - PropHeight;

            if (PosX < wa.Left + 4)
            {
                PosX = wa.Left + 4;
                VelX = Math.Abs(VelX) * 0.4f;
            }
            else if (PosX > wa.Right - PropWidth - 4)
            {
                PosX = wa.Right - PropWidth - 4;
                VelX = -Math.Abs(VelX) * 0.4f;
            }

            if (PosY >= groundY)
            {
                PosY = groundY;
                VelX = 0f;
                VelY = 0f;
                OnGround = true;
            }

            Render(false);
        }
    }

    internal sealed class TugRopeProp : LayeredPropForm
    {
        public bool IsUserGrabbing { get { return MouseDownState; } }
        public event Action GrabStarted;
        public event Action GrabReleased;

        private float _scale = 1.0f;
        private float _mouthX;
        private float _mouthY;
        private float _endX;
        private float _endY;
        private float _tension01;
        private float _phaseTime;
        private bool _isInviting;
        private Color[] _grid;
        private bool[] _filled;
        private int _cachedGridW;
        private int _cachedGridH;
        private int _cachedCanvasW;
        private int _cachedCanvasH;
        private Bitmap _premulBmp;
        private byte[] _pixelBuf;

        protected override bool SuppressDefaultDrag { get { return true; } }

        public TugRopeProp(float x, float y, float scale)
        {
            _scale = Math.Max(0.8f, scale);
            _mouthX = x;
            _mouthY = y;
            _endX = x + 44f * _scale;
            _endY = y + 14f * _scale;
            RedrawRope();
        }

        protected override void OnGrabStarted()
        {
            if (GrabStarted != null) GrabStarted();
        }

        protected override void OnGrabReleased()
        {
            if (GrabReleased != null) GrabReleased();
        }

        public void RebuildGraphic(float scale)
        {
            _scale = Math.Max(0.8f, scale);
            RedrawRope();
        }

        public void UpdateEndpoints(float mouthX, float mouthY, float endX, float endY, float tension01, float phaseTime, bool isInviting)
        {
            _mouthX = mouthX;
            _mouthY = mouthY;
            _endX = endX;
            _endY = endY;
            _tension01 = Math.Max(0f, Math.Min(1f, tension01));
            _phaseTime = phaseTime;
            _isInviting = isInviting;
            RedrawRope();
        }

        public static PointF ComputeRopeMidpoint(float x0, float y0, float x1, float y1, float tension01, float phaseTime)
        {
            float dx = x1 - x0;
            float dy = y1 - y0;
            float dist = (float)Math.Sqrt(dx * dx + dy * dy);
            float t = Math.Max(0f, Math.Min(1f, tension01));
            float sag = (1f - t) * Math.Min(26f, 8f + dist * 0.22f);
            float vib = t * (float)Math.Sin(phaseTime * 2.2f) * 2.8f;
            return new PointF((x0 + x1) * 0.5f, (y0 + y1) * 0.5f + sag + vib);
        }

        private void RedrawRope()
        {
            float s = _scale;
            int canvasW = Math.Max(140, (int)Math.Round(240 * s));
            int canvasH = Math.Max(100, (int)Math.Round(150 * s));

            float midWorldX = (_mouthX + _endX) * 0.5f;
            float midWorldY = (_mouthY + _endY) * 0.5f + 10f * s;
            float originX = midWorldX - canvasW * 0.5f;
            float originY = midWorldY - canvasH * 0.5f;

            float pad = 16f * s;
            float x0 = Math.Max(pad, Math.Min(canvasW - pad, _mouthX - originX));
            float y0 = Math.Max(pad, Math.Min(canvasH - pad, _mouthY - originY));
            float x1 = Math.Max(pad, Math.Min(canvasW - pad, _endX - originX));
            float y1 = Math.Max(pad, Math.Min(canvasH - pad, _endY - originY));

            PointF ctrl = ComputeRopeMidpoint(x0, y0, x1, y1, _tension01, _phaseTime);

            int pixelSize = Math.Max(2, (int)Math.Round(2.5f * s));
            int gridW = Math.Max(16, (int)Math.Ceiling(canvasW / (float)pixelSize));
            int gridH = Math.Max(16, (int)Math.Ceiling(canvasH / (float)pixelSize));

            float gx0 = x0 / pixelSize;
            float gy0 = y0 / pixelSize;
            float gx1 = x1 / pixelSize;
            float gy1 = y1 / pixelSize;
            float gCtrlX = ctrl.X / pixelSize;
            float gCtrlY = ctrl.Y / pixelSize;

            if (_grid == null || _cachedGridW != gridW || _cachedGridH != gridH)
            {
                _grid = new Color[gridW * gridH];
                _filled = new bool[gridW * gridH];
                _cachedGridW = gridW;
                _cachedGridH = gridH;
            }
            else
            {
                Array.Clear(_grid, 0, _grid.Length);
                Array.Clear(_filled, 0, _filled.Length);
            }
            Color[] grid = _grid;

            Color cOutline = Color.FromArgb(255, 42, 26, 22);
            Color cCream = Color.FromArgb(255, 242, 226, 196);
            Color cCreamShade = Color.FromArgb(255, 201, 179, 144);
            Color cCreamHigh = Color.FromArgb(255, 255, 249, 232);
            Color cRed = Color.FromArgb(255, 217, 87, 83);
            Color cRedShade = Color.FromArgb(255, 168, 59, 56);
            Color cBlue = Color.FromArgb(255, 77, 134, 198);
            Color cBlueShade = Color.FromArgb(255, 53, 97, 150);

            float d0c = (float)Math.Sqrt((gCtrlX - gx0) * (gCtrlX - gx0) + (gCtrlY - gy0) * (gCtrlY - gy0));
            float dc1 = (float)Math.Sqrt((gx1 - gCtrlX) * (gx1 - gCtrlX) + (gy1 - gCtrlY) * (gy1 - gCtrlY));
            float approxGridDist = d0c + dc1;
            int steps = Math.Max(24, (int)Math.Ceiling(approxGridDist * 2.5f));

            float prevX = gx0;
            float prevY = gy0;
            float arcLen = 0f;

            for (int i = 0; i <= steps; i++)
            {
                float u = i / (float)steps;
                float inv = 1f - u;
                float gx = inv * inv * gx0 + 2f * inv * u * gCtrlX + u * u * gx1;
                float gy = inv * inv * gy0 + 2f * inv * u * gCtrlY + u * u * gy1;

                if (i > 0)
                {
                    float dx = gx - prevX;
                    float dy = gy - prevY;
                    arcLen += (float)Math.Sqrt(dx * dx + dy * dy);
                }
                prevX = gx;
                prevY = gy;

                // Taper slightly near the mouth so the rope sits cleanly between the teeth
                float r = (u < 0.10f) ? (0.75f + (u / 0.10f) * 0.40f) : 1.15f;
                int stripeIdx = ((int)(arcLen / 2.4f)) % 4;
                Color baseCol;
                Color shadeCol;
                if (stripeIdx == 1)
                {
                    baseCol = cRed;
                    shadeCol = cRedShade;
                }
                else if (stripeIdx == 3)
                {
                    baseCol = cBlue;
                    shadeCol = cBlueShade;
                }
                else
                {
                    baseCol = cCream;
                    shadeCol = cCreamShade;
                }

                int minPx = Math.Max(1, (int)Math.Floor(gx - r - 1f));
                int maxPx = Math.Min(gridW - 2, (int)Math.Ceiling(gx + r + 1f));
                int minPy = Math.Max(1, (int)Math.Floor(gy - r - 1f));
                int maxPy = Math.Min(gridH - 2, (int)Math.Ceiling(gy + r + 1f));
                float rSq = r * r;

                for (int py = minPy; py <= maxPy; py++)
                {
                    for (int px = minPx; px <= maxPx; px++)
                    {
                        float ox = px - gx;
                        float oy = py - gy;
                        if (ox * ox + oy * oy <= rSq)
                        {
                            grid[py * gridW + px] = (oy > 0.25f) ? shadeCol : baseCol;
                        }
                    }
                }
            }

            // Free-end tassels oriented along the rope tangent
            float tx = gx1 - gCtrlX;
            float ty = gy1 - gCtrlY;
            float tLen = (float)Math.Sqrt(tx * tx + ty * ty);
            if (tLen < 0.001f)
            {
                tx = gx1 - gx0;
                ty = gy1 - gy0;
                tLen = (float)Math.Sqrt(tx * tx + ty * ty);
            }
            if (tLen < 0.001f)
            {
                tx = 1f;
                ty = 0f;
            }
            else
            {
                tx /= tLen;
                ty /= tLen;
            }
            float nx = -ty;
            float ny = tx;

            float[] tasselOffsets = new float[] { -1.3f, 0f, 1.3f };
            for (int tIdx = 0; tIdx < tasselOffsets.Length; tIdx++)
            {
                float off = tasselOffsets[tIdx];
                Color tCol = (tIdx == 2) ? cCreamShade : cCream;
                for (int step = 2; step <= 5; step++)
                {
                    float fx = gx1 + tx * step + nx * (off + (step - 2) * 0.22f * off);
                    float fy = gy1 + ty * step + ny * (off + (step - 2) * 0.22f * off);
                    int px = (int)Math.Round(fx);
                    int py = (int)Math.Round(fy);
                    if (px >= 1 && px <= gridW - 2 && py >= 1 && py <= gridH - 2)
                    {
                        grid[py * gridW + px] = tCol;
                    }
                }
            }

            // Compact pixel knot at the free end only (no knot at the mouth end)
            float knotR = 2.25f;
            float knotRSq = knotR * knotR;
            int kMinX = Math.Max(1, (int)Math.Floor(gx1 - knotR - 1f));
            int kMaxX = Math.Min(gridW - 2, (int)Math.Ceiling(gx1 + knotR + 1f));
            int kMinY = Math.Max(1, (int)Math.Floor(gy1 - knotR - 1f));
            int kMaxY = Math.Min(gridH - 2, (int)Math.Ceiling(gy1 + knotR + 1f));
            for (int py = kMinY; py <= kMaxY; py++)
            {
                for (int px = kMinX; px <= kMaxX; px++)
                {
                    float ox = px - gx1;
                    float oy = py - gy1;
                    if (ox * ox + oy * oy <= knotRSq)
                    {
                        if (ox + oy < -0.6f)
                        {
                            grid[py * gridW + px] = cCreamHigh;
                        }
                        else if (oy > 0.5f)
                        {
                            grid[py * gridW + px] = cCreamShade;
                        }
                        else
                        {
                            grid[py * gridW + px] = cCream;
                        }
                    }
                }
            }

            // 1-pixel dark pixel-art outline around filled rope/knot pixels
            bool[] filled = _filled;
            for (int y = 0; y < gridH; y++)
            {
                int rowOff = y * gridW;
                for (int x = 0; x < gridW; x++)
                {
                    filled[rowOff + x] = grid[rowOff + x].A > 0;
                }
            }
            for (int y = 0; y < gridH; y++)
            {
                int rowOff = y * gridW;
                for (int x = 0; x < gridW; x++)
                {
                    if (filled[rowOff + x]) continue;
                    bool touches = (x > 0 && filled[rowOff + x - 1])
                        || (x < gridW - 1 && filled[rowOff + x + 1])
                        || (y > 0 && filled[rowOff - gridW + x])
                        || (y < gridH - 1 && filled[rowOff + gridW + x]);
                    if (touches)
                    {
                        grid[rowOff + x] = cOutline;
                    }
                }
            }

            // Crisp pixel sparkles near the free knot when inviting play
            if (_isInviting)
            {
                Color cSparkGold = Color.FromArgb(255, 255, 232, 133);
                Color cSparkCore = Color.FromArgb(255, 255, 248, 220);
                float bob = (float)Math.Sin(_phaseTime * 3.0f) * 1.0f;

                if (Math.Sin(_phaseTime * 4.5f) > -0.25)
                {
                    int sx1 = (int)Math.Round(gx1 + 4.2f);
                    int sy1 = (int)Math.Round(gy1 - 4.2f + bob);
                    DrawPixelSparkle(grid, gridW, gridH, sx1, sy1, true, cSparkCore, cSparkGold);
                }

                if (Math.Sin(_phaseTime * 4.5f + 2.4f) > -0.1)
                {
                    int sx2 = (int)Math.Round(gx1 - 3.6f);
                    int sy2 = (int)Math.Round(gy1 + 4.4f - bob);
                    DrawPixelSparkle(grid, gridW, gridH, sx2, sy2, false, cSparkCore, cSparkGold);
                }
            }

            if (_premulBmp == null || _cachedCanvasW != canvasW || _cachedCanvasH != canvasH)
            {
                if (_premulBmp != null) _premulBmp.Dispose();
                _premulBmp = new Bitmap(canvasW, canvasH, PixelFormat.Format32bppPArgb);
                _cachedCanvasW = canvasW;
                _cachedCanvasH = canvasH;
            }

            Rectangle rect = new Rectangle(0, 0, canvasW, canvasH);
            BitmapData data = _premulBmp.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
            try
            {
                int stride = data.Stride;
                int totalBytes = Math.Abs(stride) * canvasH;
                if (_pixelBuf == null || _pixelBuf.Length < totalBytes)
                {
                    _pixelBuf = new byte[totalBytes];
                }
                else
                {
                    Array.Clear(_pixelBuf, 0, totalBytes);
                }

                for (int gy = 0; gy < gridH; gy++)
                {
                    int srcRow = gy * gridW;
                    int dstYStart = gy * pixelSize;
                    int dstYEnd = Math.Min(canvasH, dstYStart + pixelSize);
                    for (int gx = 0; gx < gridW; gx++)
                    {
                        Color c = grid[srcRow + gx];
                        if (c.A == 0) continue;
                        byte a = c.A;
                        byte b = (a == 255) ? c.B : (byte)((c.B * a + 127) / 255);
                        byte gVal = (a == 255) ? c.G : (byte)((c.G * a + 127) / 255);
                        byte rVal = (a == 255) ? c.R : (byte)((c.R * a + 127) / 255);
                        int dstXStart = gx * pixelSize;
                        int dstXEnd = Math.Min(canvasW, dstXStart + pixelSize);
                        for (int dy = dstYStart; dy < dstYEnd; dy++)
                        {
                            int rowOff = dy * stride;
                            for (int dx = dstXStart; dx < dstXEnd; dx++)
                            {
                                int idx = rowOff + dx * 4;
                                _pixelBuf[idx] = b;
                                _pixelBuf[idx + 1] = gVal;
                                _pixelBuf[idx + 2] = rVal;
                                _pixelBuf[idx + 3] = a;
                            }
                        }
                    }
                }

                System.Runtime.InteropServices.Marshal.Copy(_pixelBuf, 0, data.Scan0, totalBytes);
            }
            finally
            {
                _premulBmp.UnlockBits(data);
            }

            PosX = originX;
            PosY = originY;
            SetPropPremultipliedBitmap(_premulBmp);
        }

        private static void DrawPixelSparkle(Color[] grid, int gridW, int gridH, int cx, int cy, bool cross, Color core, Color arm)
        {
            if (cx >= 0 && cx < gridW && cy >= 0 && cy < gridH)
            {
                grid[cy * gridW + cx] = core;
            }
            if (!cross) return;

            int[] dx = new int[] { -1, 1, 0, 0 };
            int[] dy = new int[] { 0, 0, -1, 1 };
            for (int i = 0; i < 4; i++)
            {
                int px = cx + dx[i];
                int py = cy + dy[i];
                if (px >= 0 && px < gridW && py >= 0 && py < gridH && grid[py * gridW + px].A == 0)
                {
                    grid[py * gridW + px] = arm;
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _premulBmp != null)
            {
                _premulBmp.Dispose();
                _premulBmp = null;
            }
            base.Dispose(disposing);
        }
    }

    internal sealed class PomodoroBadgeProp : LayeredPropForm
    {
        private string _lastKey = string.Empty;

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= NativeMethods.WS_EX_TRANSPARENT;
                return cp;
            }
        }

        public PomodoroBadgeProp(float scale)
        {
            UpdateContent("25:00", "Focus", 0.0, 1, scale);
        }

        public void UpdateContent(string timeText, string phaseLabel, double progressRatio, int sessionNumber, float scale)
        {
            int pct = (int)Math.Round(progressRatio * 100.0);
            string key = timeText + "|" + phaseLabel + "|" + pct.ToString() + "|" + sessionNumber.ToString() + "|" + ((int)Math.Round(scale * 10)).ToString();
            if (string.Equals(_lastKey, key, StringComparison.Ordinal))
            {
                return;
            }
            _lastKey = key;

            float s = Math.Max(0.9f, scale);
            int w = (int)Math.Round(132 * s);
            int h = (int)Math.Round(38 * s);

            using (Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            {
                bmp.SetResolution(96f, 96f);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

                    int r = (int)Math.Round(10 * s);
                    Rectangle rect = new Rectangle(1, 1, w - 3, h - 3);
                    using (GraphicsPath path = CreateRoundedRectPath(rect, r))
                    {
                        using (SolidBrush bg = new SolidBrush(Color.FromArgb(244, 255, 250, 243)))
                        {
                            g.FillPath(bg, path);
                        }
                        using (Pen border = new Pen(Color.FromArgb(230, 214, 196, 178), 1.4f))
                        {
                            g.DrawPath(border, path);
                        }
                    }

                    string title = sessionNumber > 1
                        ? string.Format("{0} #{1}  {2}", phaseLabel, sessionNumber, timeText)
                        : string.Format("{0}  {1}", phaseLabel, timeText);

                    using (Font f = new Font("Segoe UI", ComputePomodoroBadgeFontPx(s), FontStyle.Bold, GraphicsUnit.Pixel))
                    using (SolidBrush ink = new SolidBrush(Color.FromArgb(255, 58, 42, 34)))
                    using (StringFormat sf = new StringFormat())
                    {
                        sf.Alignment = StringAlignment.Center;
                        sf.LineAlignment = StringAlignment.Center;
                        g.DrawString(title, f, ink, new RectangleF(4 * s, 2 * s, w - 8 * s, 21 * s), sf);
                    }

                    int barX = (int)Math.Round(10 * s);
                    int barY = h - (int)Math.Round(11 * s);
                    int barW = w - barX * 2;
                    int barH = Math.Max(4, (int)Math.Round(5 * s));
                    using (SolidBrush track = new SolidBrush(Color.FromArgb(255, 232, 220, 206)))
                    {
                        g.FillRectangle(track, barX, barY, barW, barH);
                    }
                    int fillW = (int)Math.Round(barW * Math.Max(0.0, Math.Min(1.0, progressRatio)));
                    if (fillW > 0)
                    {
                        using (SolidBrush fill = new SolidBrush(Color.FromArgb(255, 230, 126, 34)))
                        {
                            g.FillRectangle(fill, barX, barY, fillW, barH);
                        }
                    }

                    SetPropBitmap(bmp);
                }
            }
        }

        internal static float ComputePomodoroBadgeFontPx(float physicsScale)
        {
            return SettingsForm.ComputePixelFontSize(8.5f, physicsScale);
        }

        public void PositionAbove(float centerX, float topY, Rectangle workArea)
        {
            PosX = Clamp(centerX - PropWidth * 0.5f, workArea.Left + 4f, workArea.Right - PropWidth - 4f);
            PosY = Math.Max(workArea.Top + 4f, topY - PropHeight - 6f);
            Render(false);
        }

        private static GraphicsPath CreateRoundedRectPath(Rectangle rect, int radius)
        {
            int d = radius * 2;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    internal sealed class SnowdriftProp : LayeredPropForm
    {
        private int _level = 1;
        private double _lifeMs;
        private float _scale;

        public bool IsExpired { get { return _lifeMs <= 0; } }
        public int Level { get { return _level; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= NativeMethods.WS_EX_TRANSPARENT;
                return cp;
            }
        }

        public SnowdriftProp(float centerX, Rectangle workArea, float scale)
        {
            _scale = Math.Max(0.6f, scale);
            _level = 1;
            _lifeMs = 90000.0;
            RebuildGraphic();
            PosX = Clamp(centerX - PropWidth * 0.5f, workArea.Left + 8f, workArea.Right - PropWidth - 8f);
            PosY = workArea.Bottom - PropHeight + 1f;
            Alpha = 235;
            Render(true);
        }

        public void Grow(Rectangle workArea)
        {
            _lifeMs = Math.Max(_lifeMs, 90000.0);
            if (_level < 3)
            {
                _level++;
                float oldCenterX = CenterX;
                RebuildGraphic();
                PosX = Clamp(oldCenterX - PropWidth * 0.5f, workArea.Left + 8f, workArea.Right - PropWidth - 8f);
                PosY = workArea.Bottom - PropHeight + 1f;
                Render(true);
            }
        }

        public override void RebuildForScale(float scale)
        {
            _scale = Math.Max(0.6f, scale);
            Rectangle wa = GetCurrentWorkArea();
            float oldCenterX = CenterX;
            RebuildGraphic();
            PosX = Clamp(oldCenterX - PropWidth * 0.5f, wa.Left + 8f, wa.Right - PropWidth - 8f);
            PosY = wa.Bottom - PropHeight + 1f;
            Render(true);
        }

        public override void ClampToWorkArea(Rectangle wa)
        {
            PosX = Clamp(PosX, wa.Left + 8f, wa.Right - PropWidth - 8f);
            PosY = wa.Bottom - PropHeight + 1f;
            Render(true);
        }

        public void Step(double dtMs, bool isSnowing)
        {
            if (isSnowing)
            {
                _lifeMs = 90000.0;
                Alpha = 235;
                return;
            }
            _lifeMs -= dtMs;
            if (_lifeMs < 20000.0)
            {
                double t = Math.Max(0.0, _lifeMs / 20000.0);
                Alpha = (byte)(int)Math.Round(235.0 * t);
            }
        }

        private void RebuildGraphic()
        {
            int px = Math.Max(2, (int)Math.Round(3f * _scale));
            int cols = 10 + _level * 4;
            int rows = 2 + _level;
            using (Bitmap bmp = new Bitmap(cols * px, rows * px, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                using (SolidBrush snow = new SolidBrush(Color.FromArgb(240, 240, 248, 255)))
                using (SolidBrush shade = new SolidBrush(Color.FromArgb(220, 206, 222, 240)))
                {
                    for (int r = 0; r < rows; r++)
                    {
                        int inset = Math.Max(0, (rows - 1 - r) * 2);
                        int span = Math.Max(2, cols - inset * 2);
                        Brush b = (r == rows - 1) ? shade : snow;
                        g.FillRectangle(b, inset * px, r * px, span * px, px);
                    }
                }
                SetPropBitmap(bmp);
            }
        }
    }

    internal sealed class PuddleProp : LayeredPropForm
    {
        private double _lifeMs;
        private readonly double _maxLifeMs = 180000.0;

        public bool IsExpired { get { return _lifeMs <= 0; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= NativeMethods.WS_EX_TRANSPARENT;
                return cp;
            }
        }

        public PuddleProp(float centerX, Rectangle workArea, float scale)
        {
            _lifeMs = _maxLifeMs;
            RebuildGraphic(scale);
            PosX = Clamp(centerX - PropWidth * 0.5f, workArea.Left + 8f, workArea.Right - PropWidth - 8f);
            PosY = workArea.Bottom - PropHeight + 1f;
            Alpha = 210;
            Render(true);
        }

        private void RebuildGraphic(float scale)
        {
            int px = Math.Max(2, (int)Math.Round(3f * Math.Max(0.6f, scale)));
            int cols = 16;
            int rows = 3;
            using (Bitmap bmp = new Bitmap(cols * px, rows * px, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                using (SolidBrush water = new SolidBrush(Color.FromArgb(185, 118, 178, 224)))
                using (SolidBrush shine = new SolidBrush(Color.FromArgb(215, 204, 236, 255)))
                {
                    g.FillRectangle(water, 2 * px, 0, (cols - 4) * px, px);
                    g.FillRectangle(water, 0, px, cols * px, px);
                    g.FillRectangle(water, px, 2 * px, (cols - 2) * px, px);
                    g.FillRectangle(shine, 4 * px, 0, 3 * px, px);
                    g.FillRectangle(shine, 10 * px, px, 2 * px, px);
                }
                SetPropBitmap(bmp);
            }
        }

        public override void RebuildForScale(float scale)
        {
            Rectangle wa = GetCurrentWorkArea();
            float oldCenterX = CenterX;
            RebuildGraphic(scale);
            PosX = Clamp(oldCenterX - PropWidth * 0.5f, wa.Left + 8f, wa.Right - PropWidth - 8f);
            PosY = wa.Bottom - PropHeight + 1f;
            Render(true);
        }

        public override void ClampToWorkArea(Rectangle wa)
        {
            PosX = Clamp(PosX, wa.Left + 8f, wa.Right - PropWidth - 8f);
            PosY = wa.Bottom - PropHeight + 1f;
            Render(true);
        }

        public void Step(double dtMs)
        {
            _lifeMs -= dtMs;
            if (_lifeMs < 40000.0)
            {
                double t = Math.Max(0.0, _lifeMs / 40000.0);
                Alpha = (byte)(int)Math.Round(210.0 * t);
            }
        }
    }

    internal sealed class FallingLeafProp : LayeredPropForm
    {
        private float _swayPhase;
        private float _fallSpeed;
        private double _settledMs;
        private bool _settled;

        private readonly Color _color;

        public bool IsExpired { get { return _settled && _settledMs <= 0; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= NativeMethods.WS_EX_TRANSPARENT;
                return cp;
            }
        }

        public FallingLeafProp(float startX, float startY, float scale, Color color, float phase)
        {
            _swayPhase = phase;
            _fallSpeed = 28f + (phase % 18f);
            _settledMs = 25000.0;
            _color = color;
            RebuildGraphic(scale);
            PosX = startX;
            PosY = startY;
            Alpha = 235;
            Render(true);
        }

        private void RebuildGraphic(float scale)
        {
            int px = Math.Max(2, (int)Math.Round(2.5f * Math.Max(0.6f, scale)));
            string[] art = new string[]
            {
                ".XX.",
                "XXXX",
                ".XXS",
                "..S."
            };
            using (Bitmap bmp = new Bitmap(4 * px, 4 * px, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                using (SolidBrush leaf = new SolidBrush(_color))
                using (SolidBrush stem = new SolidBrush(Color.FromArgb(255, 92, 56, 30)))
                {
                    for (int r = 0; r < 4; r++)
                    {
                        for (int c = 0; c < 4; c++)
                        {
                            char ch = art[r][c];
                            if (ch == '.') continue;
                            g.FillRectangle(ch == 'S' ? stem : leaf, c * px, r * px, px, px);
                        }
                    }
                }
                SetPropBitmap(bmp);
            }
        }

        public override void RebuildForScale(float scale)
        {
            RebuildGraphic(scale);
            if (_settled)
            {
                Rectangle wa = GetCurrentWorkArea();
                PosX = Clamp(PosX, wa.Left + 2f, wa.Right - PropWidth - 2f);
                PosY = wa.Bottom - PropHeight + 1f;
            }
            Render(true);
        }

        public override void ClampToWorkArea(Rectangle wa)
        {
            PosX = Clamp(PosX, wa.Left + 2f, wa.Right - PropWidth - 2f);
            if (_settled)
            {
                PosY = wa.Bottom - PropHeight + 1f;
            }
            Render(true);
        }

        public void Step(double dtMs, float windSpeed, Rectangle workArea)
        {
            float dt = (float)(dtMs / 1000.0);
            if (!_settled)
            {
                _swayPhase += dt * 3.2f;
                PosX += (float)Math.Sin(_swayPhase) * 32f * dt + windSpeed * 2.5f * dt;
                PosY += _fallSpeed * dt;
                PosX = Clamp(PosX, workArea.Left + 2f, workArea.Right - PropWidth - 2f);
                if (PosY >= workArea.Bottom - PropHeight + 1f)
                {
                    PosY = workArea.Bottom - PropHeight + 1f;
                    _settled = true;
                }
                Render(false);
            }
            else
            {
                _settledMs -= dtMs;
                if (_settledMs < 6000.0)
                {
                    double t = Math.Max(0.0, _settledMs / 6000.0);
                    Alpha = (byte)(int)Math.Round(235.0 * t);
                }
            }
        }
    }
}
