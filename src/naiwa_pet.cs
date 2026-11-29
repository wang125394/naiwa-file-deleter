// 奶蛙文件删除器 —— 桌面宠物（C# / WinForms 逐像素透明窗口）
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Media;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

static class Nat
{
    [StructLayout(LayoutKind.Sequential)]
    public struct POINT { public int X; public int Y; public POINT(int x, int y) { X = x; Y = y; } }
    [StructLayout(LayoutKind.Sequential)]
    public struct SIZE { public int CX; public int CY; public SIZE(int cx, int cy) { CX = cx; CY = cy; } }
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct BLENDFUNCTION { public byte BlendOp; public byte BlendFlags; public byte SourceConstantAlpha; public byte AlphaFormat; }

    public const int GWL_EXSTYLE = -20;
    public const int WS_EX_LAYERED = 0x00080000;
    public const int WS_EX_TOOLWINDOW = 0x00000080;
    public const int ULW_ALPHA = 2;

    [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int i, int v);
    [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
    [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr obj);
    [DllImport("user32.dll")] public static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst,
        ref POINT pptDst, ref SIZE psize, IntPtr hdcSrc, ref POINT pptSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);

    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr ctx);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct SHFILEOPSTRUCT
    {
        public IntPtr hwnd;
        public uint wFunc;
        public string pFrom;
        public string pTo;
        public ushort fFlags;
        public bool fAnyOperationsAborted;
        public IntPtr hNameMappings;
        public string lpszProgressTitle;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    public static extern int SHFileOperation(ref SHFILEOPSTRUCT op);

    [DllImport("shell32.dll")] public static extern void DragAcceptFiles(IntPtr hwnd, bool accept);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    public static extern int DragQueryFile(IntPtr hDrop, uint i, System.Text.StringBuilder f, uint cch);
    [DllImport("shell32.dll")] public static extern void DragFinish(IntPtr hDrop);

    public static bool ToRecycleBin(string path)
    {
        SHFILEOPSTRUCT op = new SHFILEOPSTRUCT();
        op.wFunc = 3;
        op.pFrom = path + "\0";
        op.pTo = null;
        op.fFlags = (ushort)(0x0040 | 0x0010 | 0x0004 | 0x0400);
        int rc = SHFileOperation(ref op);
        return rc == 0 && !op.fAnyOperationsAborted;
    }
}

enum St { Idle, Dialog, Confirm, Eat, Chew, Laugh, Throw }

class Pet : Form
{
    const float BASE_FROG = 300f;
    static readonly Color BORDER = Color.FromArgb(127, 166, 90);
    static readonly Color TEXT = Color.FromArgb(40, 51, 31);
    static readonly Color BTN = Color.FromArgb(134, 188, 92);
    static readonly Color BTN2 = Color.FromArgb(201, 205, 196);

    float sc = 1f;
    int FROG, W, H, frogBottom, frogTop;
    int x, y;

    Image imgIdle, imgMouth, imgChew, imgLaugh;
    SoundPlayer sdBaji, sdGulp, sdLaugh;
    Font fBody, fBtn;

    System.Windows.Forms.Timer timer;
    int tickN = 0;
    int pendingTick = -1;
    Action pendingAction = null;

    St st = St.Idle;
    DateTime t0 = DateTime.Now;
    string bubbleText = "";
    bool showYesNo = false;
    List<RectangleF> btnRects = new List<RectangleF>();

    bool dragging = false, moved = false;
    Point downScreen, downWin;
    int breathI, chewN, rotIdx;
    double tvx, tvy;
    string targetPath = "";

    public Pet(string[] args)
    {
        Text = "奶蛙文件删除器";
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;

        using (Graphics gs = Graphics.FromHwnd(IntPtr.Zero))
            sc = (float)(gs.DpiX / 96.0);
        if (sc < 1f) sc = 1f;
        if (sc > 1.6f) sc = 1.6f;

        FROG = (int)Math.Round(BASE_FROG * sc);
        W = (int)(FROG * 1.62f);
        H = (int)(FROG * 1.68f);
        frogBottom = H - (int)(FROG * 0.06f);
        frogTop = frogBottom - FROG;

        Screen s = Screen.PrimaryScreen;
        x = s.WorkingArea.Right - W - (int)(30 * sc);
        y = s.WorkingArea.Bottom - H - (int)(30 * sc);
        Location = new Point(x, y);
        Size = new Size(W, H);

        imgIdle = LoadImg("idle.png");
        imgMouth = LoadImg("mouth.png");
        imgChew = LoadImg("chew.png");
        imgLaugh = LoadImg("laugh.png");

        fBody = new Font("Microsoft YaHei UI", 15f * sc, FontStyle.Regular, GraphicsUnit.Pixel);
        fBtn = new Font("Microsoft YaHei UI", 14f * sc, FontStyle.Bold, GraphicsUnit.Pixel);

        try
        {
            sdBaji = LoadSnd("baji.wav");
            sdGulp = LoadSnd("gulp.wav");
            sdLaugh = LoadSnd("laugh.wav");
        }
        catch { }

        if (args != null && args.Length > 0 && (File.Exists(args[0]) || Directory.Exists(args[0])))
            targetPath = args[0];
    }

    static Image LoadImg(string name)
    {
        Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
        if (s == null) throw new Exception("missing resource " + name);
        return Image.FromStream(s);
    }

    static SoundPlayer LoadSnd(string name)
    {
        Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
        if (s == null) return null;
        SoundPlayer p = new SoundPlayer(s);
        p.Load();
        return p;
    }

    static void Play(SoundPlayer p) { if (p != null) { try { p.Play(); } catch { } } }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x0233)
        {
            IntPtr h = m.WParam;
            int n = Nat.DragQueryFile(h, 0xFFFFFFFFu, null, 0);
            string path = null;
            if (n > 0)
            {
                System.Text.StringBuilder sb = new System.Text.StringBuilder(1024);
                Nat.DragQueryFile(h, 0u, sb, 1024u);
                path = sb.ToString();
            }
            Nat.DragFinish(h);
            if (path != null && path.Length > 0 && (File.Exists(path) || Directory.Exists(path)))
            {
                if (st == St.Idle) { bubbleText = ""; ConfirmEat(path); }
            }
            return;
        }
        base.WndProc(ref m);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        int ex = Nat.GetWindowLong(Handle, Nat.GWL_EXSTYLE);
        Nat.SetWindowLong(Handle, Nat.GWL_EXSTYLE, ex | Nat.WS_EX_LAYERED | Nat.WS_EX_TOOLWINDOW);
        Nat.DragAcceptFiles(Handle, true);

        timer = new System.Windows.Forms.Timer();
        timer.Interval = 25;
        timer.Tick += OnTick;
        timer.Start();

        if (targetPath.Length > 0)
        {
            LockIn();
            ConfirmEat(targetPath);
        }
        else
        {
            bubbleText = "点我一下\n我就帮你吃掉一个文件～";
            Render();
            Later(3600, ClearBubbleIfIdle);
        }
    }

    void LockIn() { }

    double Elapsed() { return (DateTime.Now - t0).TotalMilliseconds; }

    void SetState(St s) { st = s; t0 = DateTime.Now; }

    void Later(int ms, Action a)
    {
        pendingAction = a;
        pendingTick = tickN + (int)(ms / 25.0);
    }

    void RunPending()
    {
        if (pendingTick >= 0 && tickN >= pendingTick)
        {
            Action a = pendingAction;
            pendingTick = -1;
            pendingAction = null;
            if (a != null) a();
        }
    }

    // ---------------- 主循环 ----------------
    void OnTick(object sender, EventArgs e)
    {
        tickN++;
        RunPending();
        bool redraw = false;

        switch (st)
        {
            case St.Idle:
                if (tickN % 9 == 0) { breathI = (breathI + 1) % 4; redraw = true; }
                break;
            case St.Confirm:
                break;
            case St.Eat:
                {
                    double el = Elapsed();
                    if (el > 380 && bubbleText.Length > 0) { bubbleText = ""; redraw = true; }
                    if (el > 380 && el < 1050) redraw = true;
                    if (el >= 1050) { DoDelete(); }
                    break;
                }
            case St.Chew:
                {
                    double el = Elapsed();
                    int n = (int)(el / 160.0);
                    if (n != chewN) { chewN = n; redraw = true; }
                    if (chewN >= 7) { GoLaugh(); }
                    break;
                }
            case St.Laugh:
                if (Elapsed() > 1500) { GoThrow(); }
                break;
            case St.Throw:
                StepThrow();
                redraw = true;
                break;
        }

        if (redraw) Render();
    }

    void ClearBubbleIfIdle()
    {
        if (st == St.Idle) { bubbleText = ""; Render(); }
    }

    // ---------------- 交互 ----------------
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        if (st == St.Throw) return;
        dragging = true; moved = false;
        downScreen = Cursor.Position;
        downWin = new Point(x, y);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!dragging || st == St.Throw || st == St.Dialog) return;
        Point cur = Cursor.Position;
        int dx = cur.X - downScreen.X, dy = cur.Y - downScreen.Y;
        if (!moved && (Math.Abs(dx) > 4 || Math.Abs(dy) > 4)) moved = true;
        if (moved)
        {
            x = downWin.X + dx; y = downWin.Y + dy;
            Render();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Right && !moved && st != St.Throw)
        {
            timer.Stop();
            Close();
            return;
        }
        if (e.Button != MouseButtons.Left) return;
        bool wasMoved = moved;
        dragging = false;
        if (wasMoved) return;

        Point p = PointToClient(Cursor.Position);
        if (st == St.Confirm)
        {
            for (int i = 0; i < btnRects.Count; i++)
            {
                if (btnRects[i].Contains((float)p.X, (float)p.Y))
                {
                    if (i == 0) StartEat(); else Refuse();
                    return;
                }
            }
            return;
        }
        if (st == St.Idle) AskFile();
    }

    void AskFile()
    {
        bubbleText = "你想让我吃掉什么呀？\n挑一个倒霉鬼给我～";
        showYesNo = false;
        st = St.Dialog;
        Render();
        Later(520, OpenDialog);
    }

    void OpenDialog()
    {
        if (st != St.Dialog) return;
        string picked = null;
        try
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = "选一个让奶蛙吃掉的文件";
                dlg.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                dlg.Filter = "所有文件 (*.*)|*.*";
                if (dlg.ShowDialog(this) == DialogResult.OK) picked = dlg.FileName;
            }
        }
        catch { picked = null; }

        if (picked == null || picked.Length == 0)
        {
            SetState(St.Idle);
            bubbleText = "那好吧…\n下次记得喂我。";
            showYesNo = false;
            Render();
            Later(1700, () => { if (st == St.Idle) { bubbleText = ""; Render(); } });
            return;
        }
        ConfirmEat(picked);
    }

    static string ShortName(string path)
    {
        string n = Path.GetFileName(path.TrimEnd('\\', '/'));
        if (n.Length == 0) n = path;
        if (n.Length > 18) n = n.Substring(0, 16) + "…";
        return n;
    }

    void ConfirmEat(string path)
    {
        targetPath = path;
        SetState(St.Confirm);
        bubbleText = "这个「" + ShortName(path) + "」\n真的要让我一口吃掉吗？";
        showYesNo = true;
        Render();
    }

    void Refuse()
    {
        SetState(St.Idle);
        showYesNo = false;
        bubbleText = "哼，那我就不吃了～";
        Render();
        Later(1500, () => { if (st == St.Idle) { bubbleText = ""; Render(); } });
    }

    void StartEat()
    {
        btnRects.Clear();
        showYesNo = false;
        bubbleText = "啊——张嘴！";
        SetState(St.Eat);
        Render();
        Later(420, () => Play(sdGulp));
    }

    void DoDelete()
    {
        bool ok = Nat.ToRecycleBin(targetPath);
        if (!ok)
        {
            SetState(St.Idle);
            bubbleText = "咬不动它…\n可能没有权限哦。";
            showYesNo = false;
            Render();
            Later(2600, () => { if (st == St.Idle) { bubbleText = ""; Render(); } });
            return;
        }
        SetState(St.Chew);
        chewN = 0;
        bubbleText = "吧唧…吧唧…吧唧…";
        showYesNo = false;
        Play(sdBaji);
        Render();
    }

    void GoLaugh()
    {
        SetState(St.Laugh);
        bubbleText = "嗝～真香！\n哇哈哈哈哈哈！";
        showYesNo = false;
        Play(sdLaugh);
        Render();
    }

    void GoThrow()
    {
        SetState(St.Throw);
        bubbleText = "";
        showYesNo = false;
        tvx = 22 * sc;
        tvy = -24 * sc;
        rotIdx = 0;
    }

    void StepThrow()
    {
        rotIdx++;
        x += (int)tvx;
        y += (int)tvy;
        tvy += 3.2 * sc;
        Screen s = Screen.PrimaryScreen;
        if (x > s.Bounds.Right + W * 0.5f || y > s.Bounds.Bottom + H * 0.5f || x < -W * 1.5f)
        {
            timer.Stop();
            Close();
        }
    }

    // ---------------- 绘制 ----------------
    void Render()
    {
        using (Bitmap bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(Color.Transparent);
            DrawBubble(g);
            DrawFrog(g);
            DrawCard(g);
            UpdateLayer(bmp);
        }
        if (btnRects.Count > 0)
        {
            string dbg = Environment.GetEnvironmentVariable("NAIWA_DEBUG");
            if (dbg == "1")
            {
                string s = "pid=" + System.Diagnostics.Process.GetCurrentProcess().Id +
                           " win=" + x + "," + y + " size=" + W + "x" + H +
                           " act=" + Screen.PrimaryScreen.Bounds.Width + "x" + Screen.PrimaryScreen.Bounds.Height;
                foreach (RectangleF rr in btnRects)
                    s += "|" + (int)(rr.X + rr.Width / 2f) + "," + (int)(rr.Y + rr.Height / 2f);
                try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "naiwa_btn.txt"), s); }
                catch { }
            }
        }
    }

    void DrawFrog(Graphics g)
    {
        Image img = imgIdle;
        float size = FROG;
        float deg = 0;

        switch (st)
        {
            case St.Idle:
            case St.Dialog:
                img = imgIdle;
                if (breathI == 1) size = FROG + 2 * sc;
                else if (breathI == 2) size = FROG + 4 * sc;
                break;
            case St.Confirm:
            case St.Eat:
                img = imgMouth;
                break;
            case St.Chew:
                img = (chewN % 2 == 0) ? imgChew : imgIdle;
                break;
            case St.Laugh:
            case St.Throw:
                img = imgLaugh;
                if (st == St.Throw) deg = (rotIdx * 13) % 360;
                break;
        }

        if (deg == 0f)
        {
            g.DrawImage(img, W / 2f - size / 2f, frogBottom - size, size, size);
        }
        else
        {
            float cx = W / 2f, cy = frogBottom - size / 2f;
            GraphicsState gs = g.Save();
            g.TranslateTransform(cx, cy);
            g.RotateTransform(deg);
            g.DrawImage(img, -size / 2f, -size / 2f, size, size);
            g.Restore(gs);
        }
    }

    Font Body(float m) { return fBody; }

    void DrawBubble(Graphics g)
    {
        btnRects.Clear();
        if (bubbleText == null || bubbleText.Length == 0) return;

        float maxw = W * 0.74f - 30f * sc;
        List<string> lines = Wrap(g, bubbleText, fBody, maxw);
        float lh = fBody.GetHeight(g) * 1.02f;
        float tw = 0f;
        foreach (string l in lines)
        {
            float w2 = g.MeasureString(l, fBody).Width;
            if (w2 > tw) tw = w2;
        }
        float padx = 17f * sc, pady = 13f * sc;
        float bw = tw + padx * 2f;
        float bh = lh * lines.Count + pady * 2f;
        float btnH = 0f, btnW = 84f * sc, btnHH = 30f * sc;
        float gap = 14f * sc;
        if (showYesNo) { btnH = 46f * sc; bh += btnH; }

        float bottom = frogTop - 4f;
        float top = bottom - bh;
        float left = (W - bw) / 2f;
        RectangleF r = new RectangleF(left, top, bw, bh);

        // 小尾巴
        PointF[] tail = new PointF[] {
            new PointF(W / 2f - 11f * sc, bottom - 8f),
            new PointF(W / 2f + 11f * sc, bottom - 8f),
            new PointF(W / 2f, bottom + 14f * sc)
        };
        using (GraphicsPath tr = new GraphicsPath())
        {
            tr.AddPolygon(tail);
            using (SolidBrush b = new SolidBrush(Color.White)) g.FillPath(b, tr);
        }

        using (GraphicsPath p = RoundRect(r, 16f * sc))
        {
            using (SolidBrush b = new SolidBrush(Color.White)) g.FillPath(b, p);
            using (Pen pen = new Pen(BORDER, 2f * sc)) g.DrawPath(pen, p);
        }

        float textTop = top + pady + ((bh - pady * 2f - btnH - lh * lines.Count) / 2f);
        for (int i = 0; i < lines.Count; i++)
        {
            float y2 = textTop + i * lh;
            g.DrawString(lines[i], fBody, new SolidBrush(TEXT),
                new RectangleF(left + padx, y2, bw - padx * 2f, lh), CenterFmt());
        }

        if (showYesNo)
        {
            float total = btnW * 2f + gap;
            float bx = (W - total) / 2f;
            float by = top + bh - btnH + (btnH - btnHH) / 2f;
            string[] labels = new string[] { "吃掉！", "算了" };
            Color[] colors = new Color[] { BTN, BTN2 };
            for (int i = 0; i < 2; i++)
            {
                RectangleF br = new RectangleF(bx, by, btnW, btnHH);
                btnRects.Add(br);
                using (GraphicsPath bp = RoundRect(br, 13f * sc))
                {
                    using (SolidBrush sb = new SolidBrush(colors[i])) g.FillPath(sb, bp);
                }
                Color fc = (i == 0) ? Color.White : Color.FromArgb(90, 97, 82);
                g.DrawString(labels[i], fBtn, new SolidBrush(fc),
                    new RectangleF(bx, by - 1f * sc, btnW, btnHH), CenterFmt());
                bx += btnW + gap;
            }
        }
    }

    void DrawCard(Graphics g)
    {
        if (st != St.Eat) return;
        double el = Elapsed();
        if (el < 380 || el >= 1050) return;
        float t = (float)((el - 380) / 670.0);
        if (t > 1f) t = 1f;
        float x0 = W / 2f, y0 = frogTop - 34f * sc;
        float x1 = W / 2f, y1 = frogTop + FROG * 0.46f;
        float cx2 = x0 + (x1 - x0) * t;
        float cy2 = y0 + (y1 - y0) * (t * t);
        float s0 = 74f * sc;
        float s = s0 * (1f - 0.92f * t);
        if (s < 2f) s = 2f;
        RectangleF r = new RectangleF(cx2 - s / 2f, cy2 - s / 2f, s, s);
        using (GraphicsPath p = RoundRect(r, 9f * sc))
        {
            using (SolidBrush b = new SolidBrush(Color.White)) g.FillPath(b, p);
            using (Pen pen = new Pen(BORDER, 2f * sc)) g.DrawPath(pen, p);
        }
        if (s > s0 * 0.45f)
        {
            g.DrawString("文件", fBtn, new SolidBrush(TEXT),
                new RectangleF(r.X, r.Y - 2f * sc, r.Width, r.Height), CenterFmt());
        }
    }

    static StringFormat CenterFmt()
    {
        StringFormat f = new StringFormat();
        f.Alignment = StringAlignment.Center;
        f.LineAlignment = StringAlignment.Center;
        f.FormatFlags = StringFormatFlags.NoWrap;
        return f;
    }

    List<string> Wrap(Graphics g, string text, Font f, float maxw)
    {
        List<string> outl = new List<string>();
        foreach (string para in text.Split('\n'))
        {
            string line = "";
            foreach (char ch in para.ToCharArray())
            {
                string t = line + ch;
                if (g.MeasureString(t, f).Width > maxw && line.Length > 0)
                {
                    outl.Add(line);
                    line = ch.ToString();
                }
                else line = t;
            }
            outl.Add(line);
        }
        return outl;
    }

    static GraphicsPath RoundRect(RectangleF r, float rad)
    {
        GraphicsPath p = new GraphicsPath();
        float d = rad * 2f;
        if (d > r.Width) d = r.Width;
        if (d > r.Height) d = r.Height;
        p.AddArc(r.X, r.Y, d, d, 180f, 90f);
        p.AddArc(r.Right - d, r.Y, d, d, 270f, 90f);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0f, 90f);
        p.AddArc(r.X, r.Bottom - d, d, d, 90f, 90f);
        p.CloseFigure();
        return p;
    }

    void UpdateLayer(Bitmap bmp)
    {
        IntPtr hdcScreen = Nat.GetDC(IntPtr.Zero);
        IntPtr hdcMem = Nat.CreateCompatibleDC(hdcScreen);
        IntPtr hBmp = bmp.GetHbitmap(Color.FromArgb(0));
        IntPtr old = Nat.SelectObject(hdcMem, hBmp);

        Nat.POINT ptDst = new Nat.POINT(x, y);
        Nat.SIZE size = new Nat.SIZE(bmp.Width, bmp.Height);
        Nat.POINT ptSrc = new Nat.POINT(0, 0);
        Nat.BLENDFUNCTION bf = new Nat.BLENDFUNCTION();
        bf.BlendOp = 0;
        bf.BlendFlags = 0;
        bf.SourceConstantAlpha = 255;
        bf.AlphaFormat = 1;

        Nat.UpdateLayeredWindow(Handle, hdcScreen, ref ptDst, ref size, hdcMem, ref ptSrc, 0, ref bf, Nat.ULW_ALPHA);

        Nat.SelectObject(hdcMem, old);
        Nat.DeleteObject(hBmp);
        Nat.DeleteDC(hdcMem);
        Nat.ReleaseDC(IntPtr.Zero, hdcScreen);
    }
}

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        try
        {
            if (!Nat.SetProcessDpiAwarenessContext(new IntPtr(-4))) Nat.SetProcessDPIAware();
        }
        catch (Exception)
        {
            try { Nat.SetProcessDPIAware(); } catch { }
        }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new Pet(args));
    }
}
