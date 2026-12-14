using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Drawing.Imaging;
using System.Linq;
using System.Windows.Forms;

namespace ResetWatch {
    /// <summary>明亮、夜间和薄荷主题。@author GloryScience</summary>
    public class Palette {
        public Color Bg, Surface, Text, Muted, Line, Accent, Alert, Soft;
        public static Color C(int n){return Color.FromArgb(255,Color.FromArgb(n));}
        public static Palette For(int i){
            int[] a=i==1?new[]{0x161822,0x222532,0xf6f7ff,0xb2b8ce,0x36394c,0xb7a3ff,0xffab67,0x333049}:
                i==2?new[]{0xe6f4ef,0xffffff,0x103c35,0x446962,0xc6e3d9,0x007564,0xb14210,0xc9ebe1}:
                new[]{0xffffff,0xf8f9fb,0x151d30,0x58667e,0xe3e7ef,0x0765b4,0xc2470c,0xe4f1fc};
            return new Palette{Bg=C(a[0]),Surface=C(a[1]),Text=C(a[2]),Muted=C(a[3]),Line=C(a[4]),Accent=C(a[5]),Alert=C(a[6]),Soft=C(a[7])};
        }
    }
    /// <summary>应用图标和圆角绘图。@author GloryScience</summary>
    public static class Brand {
        public static bool Orbit,Sunrise;
        [DllImport("user32.dll")]static extern uint GetDpiForWindow(IntPtr hwnd);
        // 分层窗口的绘图上下文偶尔报告 96 DPI，以窗口所在显示器为准。
        public static float Scale(Control c){
            try{uint dpi=GetDpiForWindow(c.Handle);if(dpi>=72)return dpi/96f;}
            catch(EntryPointNotFoundException){}
            using(var g=c.CreateGraphics())return g.DpiX/96f;
        }
        // 按实际输出分辨率绘制轨道与时针。
        public static void Mark(Graphics g,float x,float y,float size){
            var state=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(size/40f,size/40f);
            g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            if(Sunrise){
                using(var sky=new LinearGradientBrush(new Rectangle(0,0,40,40),Palette.C(0x334ed9),Palette.C(0x101e59),80))
                using(var tile=Round(0,0,40,40,13))g.FillPath(sky,tile);
                using(var sun=new SolidBrush(Palette.C(0xffbd41)))g.FillPie(sun,10,13,20,20,180,180);
                using(var ray=new Pen(Color.White,2.7f){StartCap=LineCap.Round,EndCap=LineCap.Round}){
                    g.DrawLine(ray,7,24,33,24);g.DrawLine(ray,14,30,26,30);
                    g.DrawLine(ray,20,6,20,9);g.DrawLine(ray,8,11,10,13);g.DrawLine(ray,32,11,30,13);
                }
            }else if(!Orbit){
                using(var bg=new LinearGradientBrush(new Rectangle(0,0,40,40),Palette.C(0x7462fa),Palette.C(0x1345bf),67f))
                using(var tile=Round(0,0,40,40,12))g.FillPath(bg,tile);
                using(var pen=new Pen(Color.White,3.7f){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round}){
                    g.DrawLines(pen,new[]{new Point(9,13),new Point(16,20),new Point(9,27)});
                    g.DrawLine(pen,20,27,30,27);
                }
                using(var star=new SolidBrush(Palette.C(0x76ffed)))
                    g.FillPolygon(star,new[]{new Point(27,5),new Point(29,11),new Point(35,13),new Point(29,15),new Point(27,21),new Point(25,15),new Point(19,13),new Point(25,11)});
            }
            else{
                using(var b=new LinearGradientBrush(new Rectangle(0,0,40,40),Palette.C(0x6860ff),Palette.C(0x0b3198),55f))
                using(var r=Round(0,0,40,40,14))g.FillPath(b,r);
                using(var pen=new Pen(Color.White,2.8f){StartCap=LineCap.Round,EndCap=LineCap.Round}){
                    g.DrawArc(pen,8,8,24,24,8,280);
                    g.DrawLines(pen,new[]{new Point(20,13),new Point(20,20),new Point(26,23)});
                }
                using(var b=new SolidBrush(Palette.C(0x60f8d0)))g.FillEllipse(b,26,7,7,7);
            }
            g.Restore(state);
        }
        public static Icon Icon(bool alert){
            using(var b=new Bitmap(40,40)){
                using(var g=Graphics.FromImage(b)){g.SmoothingMode=SmoothingMode.AntiAlias;Mark(g,0,0,40);if(alert)g.FillEllipse(Brushes.DarkOrange,24,23,16,16);}
                var h=b.GetHicon();try{using(var icon=System.Drawing.Icon.FromHandle(h))return (Icon)icon.Clone();}finally{DestroyIcon(h);}
            }
        }
        [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr icon);
        public static GraphicsPath Round(float x,float y,float w,float h,float r){
            var p=new GraphicsPath();float d=Math.Min(Math.Min(w,h),r*2);
            p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();return p;
        }
        public static void Shape(Control c,float r){
            if(c.Width<1||c.Height<1)return;
            using(var p=Round(0,0,c.Width,c.Height,r)){var old=c.Region;c.Region=new Region(p);if(old!=null)old.Dispose();}
        }
        public static void Fill(Graphics g,Color color,float x,float y,float w,float h,float r){
            if(w<=0||h<=0)return;
            using(var b=new SolidBrush(color))using(var path=Round(x,y,w,h,r))g.FillPath(b,path);
        }
        public static void Text(Graphics g,string value,float x,float y,float size,Color c,bool bold=false,bool center=false){
            using(var font=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
            using(var b=new SolidBrush(c))using(var f=new StringFormat{Alignment=center?StringAlignment.Center:StringAlignment.Near,LineAlignment=StringAlignment.Center})
                g.DrawString(value,font,b,x,y,f);
        }
        public static string Odds(int i){return i<0?"—":i+"%";}
        public static string Time(string v){var t=Data.Display(v);return t.Length==16?t.Substring(5).Replace("-","/"):t;}
    }
    /// <summary>圆角操作按钮。@author GloryScience</summary>
    public class ActionButton:Button{
        Palette p=Palette.For(0);bool active;
        public ActionButton(string label,EventHandler action){
            Text=label;Click+=action;Cursor=Cursors.Hand;FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;
            Font=new Font("Microsoft YaHei UI",9.5f);DoubleBuffered=true;
            spinTimer.Tick+=delegate{
                if(!Visible||!spinning&&System.Diagnostics.Stopwatch.GetTimestamp()>=feedbackUntil){StopSpin();return;}
                angle=(angle+18)%360;
                Invalidate();Update();
            };
            VisibleChanged+=delegate{if(Visible&&(spinning||System.Diagnostics.Stopwatch.GetTimestamp()<feedbackUntil))StartSpin();else StopSpin();};
        }
        public void Theme(Palette palette,bool selected){p=palette;active=selected;Invalidate();}
        public int Glyph;
        public bool Dimmed;
        readonly Timer spinTimer=new Timer{Interval=33};
        bool spinning,animating;
        long feedbackUntil;
        float angle;
        public bool Spinning{
            get{return spinning;}
            set{
                spinning=value;
                if(Visible&&(value||System.Diagnostics.Stopwatch.GetTimestamp()<feedbackUntil))StartSpin();
                else StopSpin();
            }
        }
        // 点击立即反馈；短请求或刷新间隔限制也可看见一次旋转。
        public void RefreshFeedback(){
            feedbackUntil=System.Diagnostics.Stopwatch.GetTimestamp()+System.Diagnostics.Stopwatch.Frequency*8/10;
            if(Visible)StartSpin();
        }
        void StartSpin(){
            animating=true;spinTimer.Start();Invalidate();Update();
        }
        void StopSpin(){
            animating=false;spinTimer.Stop();angle=0;Invalidate();
            if(Visible)Update();
        }
        protected override void Dispose(bool disposing){
            if(disposing)spinTimer.Dispose();
            base.Dispose(disposing);
        }
        // 底栏图形使用逻辑像素，在当前显示器分辨率下绘制。
        void DrawSymbol(Graphics g,Color color){
            using(var pen=new Pen(color,1.8f){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round}){
                switch(Glyph){
                    case 1:
                        for(int i=0;i<3;i++)Brand.Fill(g,color,2+6*i,new[]{9,2,6}[i],4,new[]{9,16,12}[i],1.8f);
                        break;
                    case 9:
                        {
                            var state=g.Save();g.TranslateTransform(10,10);
                            for(int i=0;i<8;i++){Brand.Fill(g,color,-1.8f,-10,3.6f,6,1);g.RotateTransform(45);}
                            using(var ring=new Pen(color,4.6f))g.DrawEllipse(ring,-5.5f,-5.5f,11,11);
                            g.Restore(state);
                        }
                        break;
                    case 10:
                        using(var body=new SolidBrush(color))g.FillPolygon(body,new[]{new Point(1,9),new Point(10,1),new Point(19,9),new Point(19,18),new Point(13,18),new Point(13,12),new Point(7,12),new Point(7,18),new Point(1,18)});
                        break;
                    case 2:
                        g.DrawArc(pen,2,2,16,16,14,314);
                        g.DrawLines(pen,new[]{new Point(12,6),new Point(17,6),new Point(17,1)});break;
                    case 3:
                        g.DrawArc(pen,2,2,16,16,185,318);
                        g.DrawLines(pen,new[]{new Point(10,6),new Point(10,10),new Point(14,12)});
                        g.DrawLines(pen,new[]{new Point(0,5),new Point(2,10),new Point(6,8)});break;
                    case 4:
                        g.DrawLines(pen,new[]{new Point(1,10),new Point(5,14),new Point(13,5)});
                        g.DrawLines(pen,new[]{new Point(9,13),new Point(11,15),new Point(19,6)});break;
                    case 5:
                        g.DrawEllipse(pen,1,1,18,18);g.DrawEllipse(pen,6,1,8,18);g.DrawLine(pen,1,10,19,10);break;
                }
            }
        }
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Parent.BackColor);
            bool over=Enabled&&ClientRectangle.Contains(PointToClient(Cursor.Position));
            float k=Brand.Scale(this)*(Parent is DetailWindow?1.10f:1f);
            var ink=!Enabled||Dimmed?p.Muted:animating||active||over?p.Accent:p.Text;
            var bounds=ClientRectangle;
            bool dock=Glyph>=1&&Glyph<=5||Glyph==9||Glyph==10;
            if(dock){
                bool night=p.Bg.GetBrightness()<0.4f;
                if(Enabled&&!Dimmed&&!over&&!active){
                    if(Glyph==3)ink=Palette.C(night?0xffbe75:0xc46713);
                    if(Glyph==4)ink=Palette.C(night?0x6ce2b7:0x088464);
                    if(Glyph==5)ink=Palette.C(night?0xbdaaff:0x6655d6);
                }
                if(over)Brand.Fill(g,Capture?p.Line:p.Soft,3*k,2*k,Width-6*k,Height-4*k,10*k);
                var state=g.Save();float unit=k*1.08f;
                g.TranslateTransform(Width/2-10*unit,Height/2-11*unit);g.ScaleTransform(unit,unit);
                if(Glyph==2&&animating){g.TranslateTransform(10,10);g.RotateTransform(angle);g.TranslateTransform(-10,-10);}
                DrawSymbol(g,ink);g.Restore(state);
                if(active)Brand.Fill(g,p.Accent,Width/2-10*k,Height-3*k,20*k,2.5f*k,1.25f*k);
            }else{
                if(Glyph!=6||over)Brand.Fill(g,Capture?p.Line:active?p.Accent:over?p.Soft:p.Surface,0,0,Width,Height,Glyph==8?9*k:Height/2f);
                if(active)ink=p.Bg;
            }
            if(Focused&&ShowFocusCues)using(var path=Brand.Round(2,2,Width-4,Height-4,9*k))using(var pen=new Pen(p.Text))g.DrawPath(pen,path);
            if(!dock)TextRenderer.DrawText(g,Text,Font,bounds,ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
        }
    }
    /// <summary>悬停展开，跨窗移动和拖动时暂停收起。@author GloryScience</summary>
    public class DesktopWidget:Form{
        readonly WatchApp app;
        readonly Timer timer=new Timer{Interval=30};
        Point down,start;bool moving;
        int outside,edgeIdle;long transitUntil;
        bool tucked;
        public bool Docked {get{return tucked;}}
        public DesktopWidget(WatchApp a){
            app=a;Text=L.T("Codex 重置动态");Icon=Brand.Icon(false);StartPosition=FormStartPosition.Manual;FormBorderStyle=FormBorderStyle.None;
            ShowInTaskbar=false;AutoScaleMode=AutoScaleMode.None;DoubleBuffered=true;ContextMenuStrip=a.Menu;Cursor=Cursors.Hand;
            Location=a.Prefs.X==-1?new Point(Screen.PrimaryScreen.WorkingArea.Right-Px(150),Px(75)):new Point(a.Prefs.X,a.Prefs.Y);
            UpdateState();
            MouseEnter+=delegate{timer.Start();};
            MouseMove+=delegate{if(!timer.Enabled)timer.Start();};
            Shown+=delegate{timer.Start();};
            timer.Tick+=delegate{
                if(!Step(Cursor.Position))timer.Stop();
                else if(!(app.Menu.Visible||app.Settings.Visible)&&!app.Details.ZoneOpen)app.Details.FinishReveal();
            };
            MouseDown+=delegate(object s,MouseEventArgs e){if(e.Button!=MouseButtons.Left)return;down=Cursor.Position;start=Location;Capture=true;moving=false;};
            MouseMove+=delegate(object s,MouseEventArgs e){
                if(!Capture||e.Button!=MouseButtons.Left)return;int x=Cursor.Position.X-down.X,y=Cursor.Position.Y-down.Y;
                if(Math.Abs(x)+Math.Abs(y)>Px(4))moving=true;
                if(moving){if(app.Details.Floating)app.Details.Hide();Location=new Point(start.X+x,start.Y+y);}
            };
            MouseUp+=delegate(object s,MouseEventArgs e){
                if(e.Button!=MouseButtons.Left)return;Capture=false;
                if(moving){
                    moving=false;app.Prefs.Edge=0;UpdateState();Clamp();
                    var area=Screen.FromControl(this).WorkingArea;
                    int side=area.Right-Right<=Px(24)?1:area.Bottom-Bottom<=Px(24)?2:0;
                    app.Prefs.X=Left;app.Prefs.Y=Top;DockTo(side);
                }timer.Start();
            };
            VisibleChanged+=delegate{if(!Visible&&app.Details!=null&&app.Details.Floating)app.Details.Hide();};
            FormClosing+=delegate(object s,FormClosingEventArgs e){if(!a.Quitting){e.Cancel=true;Hide();}};
        }
        protected override bool ShowWithoutActivation{get{return true;}}
        int Px(int v){return (int)Math.Round(v*Brand.Scale(this));}
        // 保存完整浮标的位置，收起时只在工作区内显示小标签。
        public void DockTo(int edge){
            ExpandDock();app.Prefs.Edge=Math.Max(0,Math.Min(2,edge));
            UpdateState();app.Prefs.X=Left;app.Prefs.Y=Top;app.SavePreferences();
            edgeIdle=0;timer.Start();
        }
        public void ExpandDock(){
            if(!tucked)return;
            tucked=false;edgeIdle=0;UpdateState();
        }
        bool DockIdle(){
            if(app.Prefs.Edge==0)return false;
            if(tucked)return true;
            if(++edgeIdle<24)return true;
            tucked=true;UpdateState();return true;
        }
        // 通过托盘等外部入口打开时，允许指针先抵达面板。
        public void FollowPointer(bool external){
            outside=edgeIdle=0;transitUntil=external?DateTime.UtcNow.AddMilliseconds(1500).Ticks:0;
            timer.Start();
        }
        // 两个窗口之间保留可穿越的短距离。
        public bool Step(Point point){
            if(app.Quitting||app.Details==null){outside=0;return false;}
            var d=app.Details;
            if(Capture||moving||(app.Menu.Visible||app.Settings.Visible)||d.ZoneOpen){outside=0;return true;}
            if(Visible&&Bounds.Contains(point)){
                outside=edgeIdle=0;ExpandDock();
                transitUntil=0;if(!d.Visible)d.Open(true);
                return true;
            }
            if(!d.Visible)return DockIdle();
            edgeIdle=0;if(!d.Floating)return true;
            // 沿相邻边建立短通道，鼠标可停在两个圆角之间。
            var bridge=Visible?Rectangle.Intersect(Rectangle.Inflate(Bounds,Px(8),Px(8)),Rectangle.Inflate(d.Bounds,Px(8),Px(8))):Rectangle.Empty;
            if(d.Bounds.Contains(point)||bridge.Contains(point)){outside=0;transitUntil=0;}
            else if(DateTime.UtcNow.Ticks<transitUntil||Control.MouseButtons==MouseButtons.Left)outside=0;
            else if(++outside>=4){d.Hide();outside=0;return app.Prefs.Edge!=0;}
            return true;
        }
        void Clamp(){
            var a=Screen.FromPoint(Location).WorkingArea;Location=new Point(Math.Max(a.Left,Math.Min(Left,a.Right-Width)),Math.Max(a.Top,Math.Min(Top,a.Bottom-Height)));
        }
        public void UpdateState(){
            TopMost=app.Prefs.Topmost;
            float factor=Brand.Scale(this)*app.Prefs.Scale/100f;
            Size=tucked?(app.Prefs.Edge==1?new Size(Px(12),Px(44)):new Size(Px(54),Px(12))):new Size((int)Math.Round(126*factor),(int)Math.Round(52*factor));
            if(app.Prefs.Edge!=0){
                var area=Screen.FromPoint(new Point(app.Prefs.X<0?Left:app.Prefs.X,app.Prefs.Y<0?Top:app.Prefs.Y)).WorkingArea;
                Location=app.Prefs.Edge==1?new Point(area.Right-Width,app.Prefs.Y<0?Top:app.Prefs.Y):new Point(app.Prefs.X<0?Left:app.Prefs.X,area.Bottom-Height);
            }
            Clamp();
            BackColor=Palette.For(app.Prefs.Theme).Bg;Present();
        }
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);
        }
        // 分层窗口保留圆角边缘的每像素透明度。
        protected override CreateParams CreateParams {get{var cp=base.CreateParams;cp.ExStyle|=0x80000;return cp;}}
        [DllImport("user32.dll",SetLastError=true)]static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr dest,ref Point pos,ref Size size,IntPtr src,ref Point origin,int key,ref int blend,int flags);
        [DllImport("gdi32.dll")]static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")]static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
        [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32.dll")]static extern bool DeleteDC(IntPtr dc);
        protected override void OnShown(EventArgs e){base.OnShown(e);Present();}
        void Present(){
            using(var b=RenderBadge())PaintLayer(this,b,app.State.Unread.Count>0?255:app.Prefs.Alpha*255/100);
        }
        internal static void PaintLayer(Form target,Bitmap b,int opacity){
                var dc=CreateCompatibleDC(IntPtr.Zero);var hb=b.GetHbitmap(Color.FromArgb(0));var old=SelectObject(dc,hb);
                try{
                    var pos=target.Location;var size=b.Size;var origin=Point.Empty;int blend=0x01000000|(opacity<<16);
                    if(!UpdateLayeredWindow(target.Handle,IntPtr.Zero,ref pos,ref size,dc,ref origin,0,ref blend,2))
                        throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                }finally{SelectObject(dc,old);DeleteObject(hb);DeleteDC(dc);}
        }
        public Bitmap RenderBadge(){
            var result=new Bitmap(Width,Height,PixelFormat.Format32bppPArgb);
            if(tucked){
                using(var g=Graphics.FromImage(result)){
                    var p=Palette.For(app.Prefs.Theme);float k=Brand.Scale(this);
                    g.SmoothingMode=SmoothingMode.AntiAlias;
                    Brand.Fill(g,p.Bg,.5f,.5f,Width-1,Height-1,Math.Min(Width,Height)/2f);
                    using(var outline=new Pen(p.Line,k))using(var path=Brand.Round(k/2,k/2,Width-k,Height-k,Math.Min(Width,Height)/2f))g.DrawPath(outline,path);
                    using(var pen=new Pen(app.State.Unread.Count>0?p.Alert:p.Accent,2*k){StartCap=LineCap.Round,EndCap=LineCap.Round}){
                        float cx=Width/2f,cy=Height/2f;
                        if(app.Prefs.Edge==1)g.DrawLines(pen,new[]{new PointF(cx+2*k,cy-5*k),new PointF(cx-2*k,cy),new PointF(cx+2*k,cy+5*k)});
                        else g.DrawLines(pen,new[]{new PointF(cx-5*k,cy+2*k),new PointF(cx,cy-2*k),new PointF(cx+5*k,cy+2*k)});
                    }
                }
                return result;
            }
            using(var big=new Bitmap(Width*3,Height*3,PixelFormat.Format32bppPArgb)){
                using(var g=Graphics.FromImage(big)){
                    g.ScaleTransform(big.Width/126f,big.Height/52f);g.SmoothingMode=SmoothingMode.AntiAlias;
                    g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                    Brand.Fill(g,BackColor,.7f,.7f,124.6f,50.6f,25.3f);
                    PaintBadge(g);
                }
                using(var g=Graphics.FromImage(result)){
                    g.PixelOffsetMode=PixelOffsetMode.HighQuality;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                    g.DrawImage(big,new Rectangle(0,0,Width,Height),0,0,big.Width,big.Height,GraphicsUnit.Pixel);
                }
            }
            return result;
        }
        void PaintBadge(Graphics g){
            var p=Palette.For(app.Prefs.Theme);var s=app.Current;int n=app.State.Unread.Count;
            bool offline=s==null||s.Cached||s.Stale||s.Partial;
            using(var pen=new Pen(n>0?p.Alert:p.Line,1.15f))using(var path=Brand.Round(1,1,124,50,25))g.DrawPath(pen,path);
            Brand.Mark(g,9,8,36);
            using(var b=new SolidBrush(n>0?p.Alert:offline?Color.DarkOrange:Palette.C(0x16b789)))g.FillEllipse(b,106,12,6,6);
            Brand.Text(g,n>0?L.T("新公告"):s==null?L.T("同步中"):s.Cached?L.T("缓存"):s.Partial?L.T("部分"):s.Stale?L.T("延迟"):"24h",54,16,12,n>0?p.Alert:p.Muted,true);
            Brand.Text(g,n>0?(L.English?n.ToString():n+" 条"):s==null?"—":Brand.Odds(s.Odds24),53,34,18,n>0?p.Alert:p.Text,true);
        }
        protected override void Dispose(bool disposing){if(disposing&&!IsDisposed){timer.Dispose();var icon=Icon;Icon=null;if(icon!=null&&icon!=Icon)icon.Dispose();}base.Dispose(disposing);}
    }
    /// <summary>细圆角滚动条，支持滑块拖动与翻页。@author GloryScience</summary>
    public class ScrollRail:Control{
        public Palette Colors=Palette.For(0);
        public Action Changed;
        public int Value{get;private set;}
        int max,thumb,grab;
        bool hot,drag;
        int Y{get{return max==0?0:(int)Math.Round((Height-thumb)*(double)Value/max);}}
        public ScrollRail(){DoubleBuffered=true;Cursor=Cursors.Hand;TabStop=false;}
        public void Configure(int total,int page){
            max=Math.Max(0,total-page);thumb=Math.Min(Height,Math.Max(Width*2,Height*page/Math.Max(1,total)));
            Visible=max>0;MoveTo(Value);
        }
        public void MoveTo(int value){
            Value=Math.Min(max,Math.Max(0,value));if(Changed!=null)Changed();Invalidate();
        }
        protected override void OnMouseDown(MouseEventArgs e){
            if(e.Button!=MouseButtons.Left)return;
            if(e.Y<Y||e.Y>Y+thumb){MoveTo(Value+(e.Y<Y?-Height:Height));Capture=false;return;}
            grab=e.Y-Y;drag=Capture=true;
        }
        protected override void OnMouseMove(MouseEventArgs e){
            if(drag&&Capture)MoveTo((int)Math.Round((e.Y-grab)*(double)max/Math.Max(1,Height-thumb)));
        }
        protected override void OnMouseCaptureChanged(EventArgs e){if(!Capture){drag=false;Invalidate();}}
        protected override void OnMouseUp(MouseEventArgs e){drag=Capture=false;Invalidate();}
        protected override void OnMouseEnter(EventArgs e){hot=true;Invalidate();}
        protected override void OnMouseLeave(EventArgs e){hot=false;Invalidate();}
        protected override void OnPaint(PaintEventArgs e){
            if(max==0)return;
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;float width=Width*(hot||drag?.46f:.30f);
            Brand.Fill(g,Color.FromArgb(hot||drag?220:130,hot||drag?Colors.Accent:Colors.Muted),(Width-width)/2,Y,width,thumb,width/2);
        }
    }
    /// <summary>复用公告行，一次绘制文字和背景，只保留可访问的原帖链接。@author GloryScience</summary>
    sealed class NewsCard:Panel{
        public readonly LinkLabel Link=new LinkLabel{TextAlign=ContentAlignment.MiddleRight,LinkBehavior=LinkBehavior.HoverUnderline,Font=new Font("Microsoft YaHei UI",9.75f)};
        public News Item;
        public string Published;
        Palette colors;
        bool unread;
        readonly Font title=new Font("Microsoft YaHei UI",11.5f,FontStyle.Bold);
        readonly Font small=new Font("Microsoft YaHei UI",9.75f);
        readonly Font body=new Font("Microsoft YaHei UI",11f);
        const TextFormatFlags wrap=TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix;
        int x,bh;
        float scale;
        int Px(int v){return (int)Math.Round(v*scale);}
        public NewsCard(){
            DoubleBuffered=true;Controls.Add(Link);
            Link.LinkClicked+=delegate{WatchApp.Open(Item.Url.Length>0?Item.Url:"https://tiboreset.com/tracker");};
        }
        public void Bind(News n,Palette palette,bool isNew){
            Item=n;colors=palette;unread=isNew;Published=L.T("发布  ")+Data.Display(n.At);
            AccessibleName=L.T(n.Title);AccessibleDescription=Published+" "+n.Summary;
            BackColor=palette.Bg;Link.BackColor=palette.Surface;
            Link.LinkColor=Link.VisitedLinkColor=palette.Accent;Link.ActiveLinkColor=palette.Alert;
            Link.Text=n.Url.Length>0?L.T("查看原帖"):L.T("查看站点记录");Invalidate();
        }
        public void Place(int left,int y,int width,float factor){
            scale=factor;x=Px(14);
            int available=Math.Max(1,width-2*x);
            bh=TextRenderer.MeasureText(Item.Summary,body,new Size(available,30000),wrap).Height+Px(6);
            SetBounds(left,y,width,Px(102)+bh);
            Link.SetBounds(width-x-Px(84),Px(11),Px(84),Px(23));
        }
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            Brand.Fill(g,colors.Line,0,0,Width,Height,Px(14));
            Brand.Fill(g,colors.Surface,1,1,Width-2,Height-2,Px(14)-1);
            int width=Width-2*x;
            TextRenderer.DrawText(g,L.T(Item.Title),title,new Rectangle(x,Px(10),width-Px(84),Px(25)),unread?colors.Alert:colors.Text,TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g,Published,small,new Rectangle(x,Px(36),width,Px(22)),colors.Muted,TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g,Item.Summary,body,new Rectangle(x,Px(62),width,bh),colors.Text,wrap);
            string effect=Item.Effective.Length>0?L.T("生效  ")+Data.Display(Item.Effective):!string.IsNullOrEmpty(Item.Observed)?L.T("观测  ")+Data.Display(Item.Observed):L.T("生效时间未公布");
            TextRenderer.DrawText(g,effect,small,new Rectangle(x,Px(66)+bh,width,Px(24)),colors.Muted,TextFormatFlags.NoPrefix);
        }
        protected override void Dispose(bool disposing){
            if(disposing&&!IsDisposed){title.Dispose();small.Dispose();body.Dispose();Link.Font.Dispose();}base.Dispose(disposing);
        }
    }
    /// <summary>按工作区自动定位的悬浮公告面板。@author GloryScience</summary>
    public partial class DetailWindow:Form,IMessageFilter{
        readonly WatchApp app;
        readonly Panel newsPanel=new Panel();
        readonly Panel viewport=new Panel();
        readonly ScrollRail rail=new ScrollRail();
        readonly ContextMenuStrip zones=new ContextMenuStrip();
        readonly ActionButton zone;
        public bool ZoneOpen {get{return zones.Visible;}}
        bool changing,alignLeft;int displayTheme;
        int wheelRemainder;
        // 只处理公告区域内的滚轮，避免子控件吞掉滚动。
        public bool PreFilterMessage(ref Message m){
            if(ShowingStats||m.Msg!=0x20a||!Visible||ZoneOpen||(app.Menu.Visible||app.Settings.Visible)||!viewport.RectangleToScreen(viewport.ClientRectangle).Contains(Cursor.Position))return false;
            wheelRemainder+=(short)(m.WParam.ToInt64()>>16);
            rail.MoveTo(rail.Value-Px(54)*(wheelRemainder/120));wheelRemainder%=120;return true;
        }
        readonly ActionButton[] themes=new ActionButton[3];
        readonly ActionButton refresh,openSite,markRead,close,language,settings,home;
        readonly ToolTip tip=new ToolTip{ShowAlways=true,InitialDelay=250,ReshowDelay=100,AutoPopDelay=6000};
        string rendered="";
        public bool Floating;
        int w,h,top,left;Size lastShape;
        bool split,mint;
        const float Zoom=1.10f;
        float dpiScale=1;
        int Px(int v){return (int)Math.Round(v*dpiScale);}
        // 将子控件与父窗口合成为完整的一帧。
        protected override CreateParams CreateParams{get{var cp=base.CreateParams;cp.ExStyle|=0x02000000;return cp;}}
        public void Prepare(){
            foreach(Control child in Controls){var handle=child.Handle;}
            using(var frame=new Bitmap(Width,Height))DrawToBitmap(frame,ClientRectangle);

        }
        public DetailWindow(WatchApp a){
            app=a;Text=L.T("Codex 重置公告");Icon=Brand.Icon(false);StartPosition=FormStartPosition.Manual;
            FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;AutoScaleMode=AutoScaleMode.None;DoubleBuffered=true;
            newsPanel.Paint+=delegate(object sender,PaintEventArgs evt){
                if(!mint)return;
                var g=evt.Graphics;var palette=Palette.For(2);g.SmoothingMode=SmoothingMode.AntiAlias;
                using(var pen=new Pen(palette.Line,Px(2)))g.DrawLine(pen,Px(9),0,Px(9),newsPanel.Height);
                foreach(Control card in newsPanel.Controls){
                    using(var b=new SolidBrush(palette.Accent))g.FillEllipse(b,Px(4),card.Top+Px(16),Px(10),Px(10));
                }
            };
            ContextMenuStrip=a.Menu;KeyPreview=true;
            Controls.Add(viewport);viewport.Controls.Add(newsPanel);Controls.Add(rail);
            rail.Changed=delegate{newsPanel.Top=-rail.Value;};
            a.PopulateZones(zones.Items);MenuSkin.Attach(zones,a);InitStats();
            zone=new ActionButton("",delegate{zones.Show(zone,new Point(0,zone.Height));});
            zone.AccessibleName=L.T("显示时区");Controls.Add(zone);
            Application.AddMessageFilter(this);
            for(int i=0;i<3;i++){int index=i;themes[i]=new ActionButton(new[]{L.T("云白"),L.T("星夜"),L.T("青岚")}[i],delegate{a.SetTheme(index);});Controls.Add(themes[i]);}
            refresh=new ActionButton(L.T("刷新"),async delegate{await a.RefreshData(false);});
            openSite=new ActionButton(L.T("网站历史"),delegate{WatchApp.Open("https://tiboreset.com/tracker");});
            markRead=new ActionButton(L.T("全部已读"),delegate{a.MarkRead();});
            close=new ActionButton("×",delegate{Hide();});close.AccessibleName=L.T("关闭");close.Font=new Font("Segoe UI",14);
            language=new ActionButton("",delegate{app.ChangeLanguage(!L.English);});
            settings=new ActionButton("",delegate{a.Settings.Show(settings,new Point(settings.Width,0),ToolStripDropDownDirection.AboveLeft);}){Glyph=9};
            home=new ActionButton("",delegate{ShowStats(false);ScrollFirst();}){Glyph=10};
            Controls.AddRange(new Control[]{refresh,openSite,markRead,close,language,settings,home});
            InitFooter();
            history.Glyph=1;refresh.Glyph=2;openSite.Glyph=3;markRead.Glyph=4;language.Glyph=5;
            close.Glyph=6;zone.Glyph=7;
            foreach(var tab in themes)tab.Glyph=8;
            // 浮窗不会激活，主动显示提示以支持悬停与键盘访问。
            foreach(var b in Controls.OfType<ActionButton>()){
                b.MouseEnter+=delegate{ShowHint(b);};
                b.MouseLeave+=delegate{tip.Hide(b);};
                b.GotFocus+=delegate{if(!Floating)ShowHint(b);};
                b.LostFocus+=delegate{tip.Hide(b);};
            }
            VisibleChanged+=delegate{if(!Visible)tip.RemoveAll();else UpdateData();};
            FormClosing+=delegate(object s,FormClosingEventArgs e){if(!a.Quitting){e.Cancel=true;Hide();}};
            KeyDown+=async delegate(object s,KeyEventArgs e){if(e.KeyCode==Keys.Escape){if(ShowingStats)ShowStats(false);else Hide();}
                if(e.KeyCode==Keys.PageDown||e.KeyCode==Keys.PageUp){rail.MoveTo(rail.Value+(e.KeyCode==Keys.PageDown?1:-1)*viewport.Height);e.Handled=true;}if(e.Control&&e.KeyCode==Keys.R)await a.RefreshData(false);};
            dpiScale=Brand.Scale(this)*Zoom;Resize+=delegate{if(!changing)Arrange();};
            foreach(var button in Controls.OfType<ActionButton>())if(button!=close)button.Font=new Font("Microsoft YaHei UI",10.25f);
            ApplyTheme();
        }
        protected override bool ShowWithoutActivation{get{return Floating;}}
        // 根据浮标位置选择上下或左右方向，避开任务栏。
        public void SetInitialSize(){
            var anchor=app.Widget.Bounds;var area=Screen.FromRectangle(anchor).WorkingArea;dpiScale=Brand.Scale(app.Widget)*Zoom;
            int i=app.Prefs.Theme,gap=Px(6);
            int width=Math.Min(area.Width-Px(12),Px(new[]{464,664,540}[i]));
            int height=Math.Min(area.Height-Px(12),Px(498));
            alignLeft=anchor.Left-area.Left<area.Right-anchor.Right;
            int x=alignLeft?anchor.Left:anchor.Right-width,y=anchor.Top-height-gap;
            if(y<area.Top)y=anchor.Bottom+gap;
            if(y+height>area.Bottom){
                y=anchor.Top+(anchor.Height-height)/2;
                if(alignLeft&&anchor.Right+Px(664)+gap<=area.Right)x=anchor.Right+gap;
                else if(anchor.Left-Px(664)-gap>=area.Left){x=anchor.Left-width-gap;alignLeft=false;}

            }
            x=Math.Max(area.Left,Math.Min(x,area.Right-width));y=Math.Max(area.Top,Math.Min(y,area.Bottom-height));
            var target=new Rectangle(x,y,width,height);if(Bounds!=target)Bounds=target;if(!changing)Arrange();
        }
        public void Open(bool hover){
            SetInitialSize();UpdateData();Reveal(hover);
        }
        [DllImport("user32.dll",SetLastError=true)]static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int width,int height,uint flags);
        [DllImport("user32.dll")]static extern bool RedrawWindow(IntPtr hwnd,IntPtr update,IntPtr region,int flags);
        // 内容、边线和交互控件共用一个不透明窗口，显示时一次刷新整个控件树。
        bool checkOrder;
        // 首次显示后系统可能重排置顶窗口，在下一次指针检查时仅校正一次。
        public void FinishReveal(){
            if(!checkOrder)return;
            checkOrder=false;
            if(Visible)SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,0x0013);
        }
        public void Reveal(bool hover){
            checkOrder=!Visible;
            Floating=true;TopMost=true;
            if(!Visible)Show();
            // 显示后再设置置顶，保持当前应用的输入焦点。
            SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,0x0053);
            RedrawWindow(Handle,IntPtr.Zero,IntPtr.Zero,0x585);
            app.Widget.FollowPointer(!hover);
        }
        public void CopyPosition(DetailWindow previous){
            int value=previous.rail.Value;
            var rows=previous.newsPanel.Controls;
            var current=rows.Cast<Control>().LastOrDefault(c=>c.Top<=value);
            int index=current==null?-1:rows.IndexOf(current);
            if(index<0||index>=newsPanel.Controls.Count){rail.MoveTo(0);return;}
            var target=newsPanel.Controls[index];
            var fraction=(value-current.Top)/(double)Math.Max(1,current.Height);
            rail.MoveTo(target.Top+(int)Math.Round(target.Height*fraction));
        }
        public void ApplyTheme(){
            // 保留当前公告和卡片内的阅读位置，完成重排后一次刷新。
            int before=rail.Value;
            var current=newsPanel.Controls.Cast<Control>().LastOrDefault(c=>c.Top<=before);
            int index=current==null?-1:newsPanel.Controls.IndexOf(current);
            double fraction=current==null?0:(before-current.Top)/(double)Math.Max(1,current.Height);
            displayTheme=app.Prefs.Theme;changing=true;SuspendLayout();newsPanel.SuspendLayout();
            try{
            SetInitialSize();
            var p=Palette.For(app.Prefs.Theme);history.Theme(p,ShowingStats);BackColor=viewport.BackColor=newsPanel.BackColor=p.Bg;
            rail.Colors=p;rail.BackColor=p.Bg;
            Text=L.T("Codex 重置公告");close.AccessibleName=L.T("关闭");zone.AccessibleName=L.T("显示时区");
            language.Text=L.English?"中文":"English";language.AccessibleName=L.T("语言");language.Theme(p,false);
            settings.Text=L.T("设置");settings.Theme(p,false);
            home.Text=L.T("查看重置公告");home.Theme(p,!ShowingStats);
            markRead.Text=L.T("全部已读");openSite.Text=L.T("网站历史");history.Text=L.T("重置趋势");
            for(int i=0;i<3;i++)themes[i].Text=L.Theme(i);
            MenuSkin.Language(zones);
            zone.Text=Data.Zone(Data.Offset)+"  ▾";zone.Theme(p,false);WatchApp.CheckZone(zones.Items);
            for(int i=0;i<3;i++)themes[i].Theme(p,i==app.Prefs.Theme);
            foreach(var b in new[]{refresh,openSite,markRead,close})b.Theme(p,false);
            rendered="";UpdateData();
            if(index>=0&&index<newsPanel.Controls.Count){
                var row=newsPanel.Controls[index];rail.MoveTo(row.Top+(int)Math.Round(row.Height*fraction));
            }
            }finally{changing=false;newsPanel.ResumeLayout(true);ResumeLayout(true);Invalidate(true);if(Visible){Update();}}
        }
        void ShowHint(ActionButton button){
            string label=tip.GetToolTip(button);
            if(label.Length>0)tip.Show(label,button,new Point(button.Width/2,-Px(31)),6000);
        }
        public void RefreshFeedback(){refresh.RefreshFeedback();}
        public void ScrollFirst(){rail.MoveTo(0);}
        public void UpdateData(){
            var s=app.Current;
            markRead.Dimmed=app.State.Unread.Count==0;markRead.Enabled=true;refresh.Enabled=true;refresh.Spinning=app.Busy;refresh.Text=app.Busy?L.T("检查中"):L.T("刷新");
            foreach(var b in new[]{refresh,openSite,markRead,settings,home,history}){
                b.AccessibleName=b.Text;tip.SetToolTip(b,b.Text);
            }
            tip.SetToolTip(language,L.English?"切换为简体中文":"Switch to English");
            tip.SetToolTip(history,history.Text);
            foreach(var b in themes)tip.SetToolTip(b,b.Text);
            tip.SetToolTip(close,L.T("关闭"));tip.SetToolTip(zone,L.T("显示时区"));
            UpdateClock();
            status.BackColor=source.BackColor=BackColor;
            source.AccessibleName=L.T("查看数据来源")+" · "+Credit;
            string detail=(s==null?L.T("等待同步"):L.T("最近同步 ")+Data.Display(s.LastSuccess)+"  "+Data.Zone(Data.Offset)+L.T("\n网站更新 ")+Data.Display(s.Updated))+"\nTibo Reset · "+Credit;
            if(app.LastError.Length>0)detail+="\n"+L.T(app.LastError);
            status.AccessibleDescription=source.AccessibleDescription=detail;
            tip.SetToolTip(status,detail);tip.SetToolTip(source,L.T("查看数据来源")+"\n"+detail);
            tip.SetToolTip(refresh,refresh.Text);
            string key=app.Prefs.Theme+":"+string.Join("|",app.State.Visible(s).Select(n=>n.Stamp))+":"+string.Join("|",app.State.Unread.Select(n=>n.Key));
            if(key!=rendered){rendered=key;BuildNews();Arrange();}
            Invalidate();
        }
        // 同一条公告保持原控件及链接，避免滚动时丢失焦点。
        private void BuildNews(){
            var p=Palette.For(app.Prefs.Theme);
            var list=app.State.Visible(app.Current).ToArray();
            if(list.Length==0){
                foreach(var c in newsPanel.Controls.Cast<Control>().ToArray())c.Dispose();
                newsPanel.Controls.Add(new Label{Text=L.T("暂无公告，稍后自动刷新"),ForeColor=p.Muted,Font=Font});return;
            }
            if(newsPanel.Controls.Count>0&&!(newsPanel.Controls[0] is NewsCard))newsPanel.Controls[0].Dispose();
            while(newsPanel.Controls.Count>list.Length)newsPanel.Controls[newsPanel.Controls.Count-1].Dispose();
            for(int i=0;i<list.Length;i++){
                if(newsPanel.Controls.Count<=i){
                    var card=new NewsCard();
                    card.Link.Enter+=delegate{if(!changing&&(card.Top<rail.Value||card.Top>=rail.Value+viewport.Height))rail.MoveTo(card.Top);};
                    newsPanel.Controls.Add(card);
                }
                var n=list[i];
                ((NewsCard)newsPanel.Controls[i]).Bind(n,p,app.State.Unread.Any(u=>u.Key==n.Key));
            }
        }

        void Put(Control b,int x,int y,int width,int height){b.SetBounds(Px(x),Px(y),Px(width),Px(height));}
        void Arrange(){
            if(close==null||Width<200)return;
            dpiScale=Brand.Scale(this)*Zoom;w=(int)Math.Round(Width/dpiScale);h=(int)Math.Round(Height/dpiScale);
            if(lastShape!=Size){Brand.Shape(this,Px(24));lastShape=Size;}split=app.Prefs.Theme==1&&w>=550&&h>=390;mint=app.Prefs.Theme==2&&w>=410;
            left=split?219:18;top=split?102:h<395?160:mint?202:209;
            int tw=Math.Min(54,(w-188)/3);
            for(int i=0;i<3;i++)themes[i].SetBounds(alignLeft?Px(Math.Min(192,w-54-3*tw)+i*tw):Width-Px(54+(3-i)*tw),Px(17),Px(tw-3),Px(30));
            Put(close,w-46,17,30,30);
            int right=w-18;
            var dock=new[]{home,history,openSite,markRead,language,refresh,settings};
            int slot=Math.Min(48,(w-32)/7);
            for(int i=0;i<dock.Length;i++)Put(dock[i],i<5?14+i*slot:w-14-(7-i)*slot,h-69,slot,42);
            ArrangeFooter();
            Put(zone,right-165,ShowingStats?64:top-35,165,29);
            int space=Math.Max(52,h-top-82);
            Put(viewport,left,top,right-left-14,space);Put(rail,right-14,top,14,space);
            newsPanel.Width=viewport.Width;
            LayoutNews();if(ShowingStats)rail.Hide();Invalidate();
        }
        // 公告正文按实际行高排版，保留完整原文。
        void LayoutNews(){
            if(newsPanel.ClientSize.Width<Px(130))return;
            newsPanel.SuspendLayout();
            int width=newsPanel.Width,y=0;
            foreach(Control row in newsPanel.Controls){
                var card=row as NewsCard;
                if(card==null){row.SetBounds(0,0,width,Px(60));y=Px(60);continue;}
                int dx=mint?Px(24):0;
                card.Place(dx,y,width-dx,dpiScale);y+=row.Height+Px(10);
            }
            newsPanel.Height=Math.Max(viewport.Height,y);rail.Configure(newsPanel.Height,viewport.Height);newsPanel.Invalidate();newsPanel.ResumeLayout();
        }
        // 概率圆环按实际百分比绘制。
        void Gauge(Graphics g,Palette p,int x,int y,int d,int value){
            using(var pen=new Pen(p.Soft,8))g.DrawEllipse(pen,x,y,d,d);
            if(value>0)using(var pen=new Pen(p.Accent,8){StartCap=LineCap.Round,EndCap=LineCap.Round})g.DrawArc(pen,x,y,d,d,-90,value*3.6f);
            Brand.Text(g,Brand.Odds(value),x+d/2,y+d/2-9,24,p.Text,true,true);
            Brand.Text(g,app.Current!=null&&app.Current.Joint?L.T("24h 综合"):L.T("24h 全球"),x+d/2,y+d/2+16,12,p.Muted,false,true);
        }
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;float scale=dpiScale;g.ScaleTransform(scale,scale);g.SmoothingMode=SmoothingMode.AntiAlias;
            var p=Palette.For(displayTheme);var s=app.Current;int n=app.State.Unread.Count;
            string last=s==null?"—":Brand.Time(s.LastReset),ago=s==null?L.T("等待数据"):Data.Ago(s.LastReset);
            int v=s==null?-1:s.Odds24;string next=s==null?"—":Brand.Odds(s.Odds48);

            // 原生圆角区域限定命中范围，抗锯齿轮廓直接绘制在面板内。
            var state=g.Save();g.ResetTransform();
            float radius=Px(24),inset=Math.Max(1f,dpiScale*.85f);
            g.Clear(displayTheme==1?Palette.C(0x454958):Palette.C(0x919fae));
            Brand.Fill(g,p.Line,.55f,.55f,Width-1.1f,Height-1.1f,radius-.55f);
            Brand.Fill(g,p.Bg,inset,inset,Width-2*inset,Height-2*inset,radius-inset);
            g.Restore(state);
            Brand.Mark(g,15,13,36);Brand.Text(g,"Codex",60,31,18,p.Text,true);
            if(w>=398)Brand.Text(g,L.T("重置"),124,32,16,p.Muted,false);
            if(!ShowingStats){
            if(split){
                Brand.Fill(g,p.Surface,18,64,184,h-146,19);
                int room=h-146;
                int size=Math.Min(133,room-150);
                int y=64+(room-size-124)/2;
                Gauge(g,p,110-size/2,y,size,v);
                int second=y+size+30;
                Brand.Text(g,s!=null&&s.Joint?L.T("48h 综合"):L.T("48h 全球"),40,second,14,p.Muted);
                Brand.Text(g,next,155,second,16,p.Accent,true,true);
                Brand.Fill(g,p.Line,42,second+18,136,6,3);
                if(s!=null)Brand.Fill(g,p.Accent,42,second+18,1.36f*s.Odds48,6,3);
                Brand.Text(g,L.T("最近重置 · ")+ago,110,second+55,13,p.Muted,false,true);
                Brand.Text(g,last,110,second+84,20,p.Text,true,true);
            }else if(h<395){
                Brand.Text(g,L.T("最近重置   ")+last,18,76,16,p.Text,true);
                Brand.Text(g,(s!=null&&s.Joint?L.T("综合预测"):L.T("全球预测"))+"    24h  "+Brand.Odds(v)+"     48h  "+next,18,103,14,p.Accent,true);
            }else if(mint){
                Brand.Text(g,L.T("最近统一重置"),20,81,14,p.Muted);
                Brand.Text(g,last,18,116,24,p.Text,true);
                Brand.Text(g,ago,20,148,14,p.Accent,true);
                for(int i=0;i<2;i++){
                    int x=w/2+6,y=86+i*42,val=s==null?-1:i==0?v:s.Odds48;
                    Brand.Text(g,(i==0?"24h ":"48h ")+(s!=null&&s.Joint?L.T("综合"):L.T("全球")),x,y,13,p.Muted);
                    Brand.Text(g,Brand.Odds(val),w-49,y,17,p.Text,true,true);
                    Brand.Fill(g,p.Soft,x,y+14,w-x-24,7,4);
                    Brand.Fill(g,p.Accent,x,y+14,(w-x-24)*val/100f,7,4);
                }
            }else{
                Brand.Fill(g,p.Surface,16,61,w-32,108,15);
                Brand.Fill(g,p.Soft,16,61,w-157,108,15);
                Brand.Text(g,L.T("最近统一重置"),30,81,14,p.Muted);
                Brand.Text(g,last,28,114,26,p.Text,true);
                Brand.Text(g,ago+"   ·   48h "+(s!=null&&s.Joint?L.T("综合 "):L.T("全球 "))+next,30,149,13,p.Accent,true);
                Gauge(g,p,w-125,68,94,v);
            }
            Brand.Text(g,n>0?L.T("新公告  ")+n:L.T("近期公告"),left,top-19,15,n>0?p.Alert:p.Text,true);

            }else DrawStats(g,p,s);
            Brand.Fill(g,p.Line,17,h-73,w-34,1,0.5f);
        }
        // 在真实悬浮窗口上连续切换，检查滚动锚点、按钮位置与时区。
        public void TestSwitches(){
            rail.MoveTo(int.MaxValue);if(rail.Value!=newsPanel.Height-viewport.Height)throw new Exception("滚动范围异常");rail.MoveTo(newsPanel.Controls[2].Top);
            var origin=themes[0].PointToScreen(Point.Empty);
            foreach(int i in new[]{1,2,0,2,1,0}){
                app.Details.themes[i].PerformClick();
                var active=app.Details;
                if(app.Prefs.Theme!=i||active.themes[0].PointToScreen(Point.Empty)!=origin||Math.Abs(active.rail.Value-active.newsPanel.Controls[2].Top)>2)
                    throw new Exception("切换 "+i+" 按钮 "+origin+" → "+active.themes[0].PointToScreen(Point.Empty)+" 阅读位置 "+active.rail.Value+" / "+active.newsPanel.Controls[2].Top);
            }
            ((ToolStripMenuItem)zones.Items[1]).PerformClick();
            if(Data.Offset!=0||!((NewsCard)newsPanel.Controls[0]).Published.Contains(Data.Display(app.Current.News[0].At)))throw new Exception("时区未更新");
            ((ToolStripMenuItem)zones.Items[0]).PerformClick();
            rail.MoveTo(0);
        }
        readonly Panel status=new Panel();
        readonly Button source=new Button();
        const string Credit="Data: codex-reset.com";
        string caption="";
        Color dot;
        bool overSource;
        // 署名在鼠标或键盘访问来源链接时展开。
        void InitFooter(){
            status.Paint+=delegate(object sender,PaintEventArgs e){
                var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(dpiScale,dpiScale);
                g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                using(var fill=new SolidBrush(dot))g.FillEllipse(fill,1,8,6,6);
                Brand.Text(g,caption,13,11,12,Palette.For(displayTheme).Muted);
            };
            source.FlatStyle=FlatStyle.Flat;source.FlatAppearance.BorderSize=0;source.Cursor=Cursors.Hand;
            source.Click+=delegate{WatchApp.Open("https://tiboreset.com/");};
            source.MouseEnter+=delegate{overSource=true;ArrangeFooter();};
            source.MouseLeave+=delegate{overSource=false;ArrangeFooter();};
            source.GotFocus+=delegate{ArrangeFooter();};
            source.LostFocus+=delegate{ArrangeFooter();};
            source.Paint+=delegate(object sender,PaintEventArgs e){
                var p=Palette.For(displayTheme);var g=e.Graphics;g.Clear(p.Bg);
                g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(dpiScale,dpiScale);
                g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                bool expanded=source.Width>Px(40);
                float x=source.Width/dpiScale-21;
                if(expanded)Brand.Text(g,Credit,x-80,11,12,p.Accent,false,true);
                using(var pen=new Pen(expanded?p.Accent:p.Muted,1.45f){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round}){
                    g.TranslateTransform(x,4);
                    g.DrawLines(pen,new[]{new Point(6,2),new Point(1,2),new Point(1,13),new Point(12,13),new Point(12,8)});
                    g.DrawLines(pen,new[]{new Point(9,1),new Point(14,1),new Point(14,6)});
                    g.DrawLine(pen,6,9,14,1);
                }
            };
            Controls.Add(status);Controls.Add(source);
        }
        void ArrangeFooter(){
            if(w<100||h<60||IsDisposed||Disposing)return;
            int width=overSource||source.Focused?179:30;
            Put(source,w-18-width,h-26,width,22);
            Put(status,24,h-26,Math.Max(1,w-width-45),22);
            source.Invalidate();status.Invalidate();
        }
        // 沿用应用时钟，时间文字有变化时只刷新底栏。
        public void UpdateClock(){
            var s=app.Current;
            var p=Palette.For(displayTheme);
            var now=DateTimeOffset.UtcNow;
            var time=s==null?null:Data.Time(s.LastSuccess);
            bool retry=app.LastError=="刚检查过，请一分钟后再试";
            bool failed=app.LastError.Length>0&&!retry;
            bool warning=retry||s!=null&&(s.Cached||s.Partial||s.Stale||!time.HasValue||time.Value>now.AddMinutes(1));
            var color=failed?Palette.C(0xe75150):warning?Palette.C(0xe19928):s==null?p.Muted:Palette.C(displayTheme==1?0x42d6a1:0x12ad7c);
            string text=app.LastError.Length>0?L.T(app.LastError):s==null?L.T("正在同步"):
                s.Cached?L.T("缓存 ")+Brand.Time(s.LastSuccess):s.Partial?L.T("部分同步 ").Trim():s.Stale?L.T("延迟 ").Trim():Data.SyncAge(s.LastSuccess,now);
            if(caption==text&&dot==color)return;
            caption=text;dot=color;status.AccessibleName=text;status.Invalidate();
        }
        public void CheckFooter(string directory){
            if(!tip.GetToolTip(status).Contains(Credit)||!tip.GetToolTip(source).Contains(Data.Zone(Data.Offset)))throw new Exception("底栏信息缺失");
            if(!source.Focus())throw new Exception("来源按钮键盘焦点异常");
            CaptureView(Path.Combine(directory,"credit.png"),386,345);
            if(source.Width<Px(160))throw new Exception("来源署名未展开");
            home.Focus();
            app.LastError="连接失败，稍后自动重试";
            CaptureView(Path.Combine(directory,"offline.png"),386,345);
            if(dot!=Palette.C(0xe75150))throw new Exception("异常颜色错误");
            app.LastError="";
            app.Current.LastSuccess=DateTimeOffset.UtcNow.AddMinutes(-3).ToString("o");
            CaptureView(Path.Combine(directory,"age.png"),464,498);
            if(caption!="3 分钟前同步")throw new Exception("相对时间错误 "+caption);
            app.Current.LastSuccess=DateTimeOffset.UtcNow.ToString("o");UpdateData();
        }

        public void CaptureView(string file,int width,int height){
            ClientSize=new Size(Px(width),Px(height));Show();UpdateData();Application.DoEvents();
            using(var image=new Bitmap(Width,Height))
            using(var raw=new Bitmap(Width,Height))
            {
                DrawToBitmap(raw,ClientRectangle);
                using(var g=Graphics.FromImage(image)){
                    g.Clear(Color.FromArgb(25,32,44));g.Clip=Region;g.DrawImageUnscaled(raw,0,0);g.ResetClip();
                }
                image.Save(file);
            }
        }
        protected override void Dispose(bool disposing){if(disposing&&!IsDisposed){Application.RemoveMessageFilter(this);zones.Dispose();tip.Dispose();var icon=Icon;Icon=null;if(icon!=null&&icon!=Icon)icon.Dispose();}base.Dispose(disposing);}
    }
}
