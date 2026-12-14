using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Linq;

namespace ResetWatch {
    /// <summary>统一菜单的选中、分隔线和主题配色。@author GloryScience</summary>
    sealed class MenuSkin:ToolStripProfessionalRenderer{
        readonly WatchApp app;
        Palette P{get{return Palette.For(app.Prefs.Theme);}}
        public MenuSkin(WatchApp a){app=a;RoundedEdges=false;}
        public static void Attach(ToolStrip menu,WatchApp a){
            menu.Renderer=new MenuSkin(a);menu.Font=new Font("Microsoft YaHei UI",10f);
            menu.BackColor=Palette.For(a.Prefs.Theme).Bg;
            foreach(ToolStripItem item in menu.Items){
                if(item is ToolStripSeparator)continue;
                item.Padding=new Padding(4,5,6,5);
                var sub=item as ToolStripMenuItem;
                if(sub!=null&&sub.HasDropDownItems)Attach(sub.DropDown,a);
            }
        }
        // 菜单文本使用原始键，可在两个方向往返切换。
        public static void Language(ToolStrip bar){
            foreach(ToolStripItem b in bar.Items){
                if(b is ToolStripSeparator)continue;
                if(string.IsNullOrEmpty(b.Name))b.Name=b.Text;
                b.Text=b.Tag is int?Data.Zone((int)b.Tag):b.Name.StartsWith("appearance")?b.Text:L.T(b.Name);
                var child=b as ToolStripMenuItem;
                if(child!=null&&child.HasDropDownItems)Language(child.DropDown);
            }
        }
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){e.Graphics.Clear(P.Bg);}
        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e){}
        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){
            using(var pen=new Pen(P.Line))e.Graphics.DrawRectangle(pen,0,0,e.ToolStrip.Width-1,e.ToolStrip.Height-1);
        }
        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){
            if(e.Item.Selected){e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;Brand.Fill(e.Graphics,P.Soft,2,1,e.Item.Width-4,e.Item.Height-2,10);}
        }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){
            var item=e.Item as ToolStripMenuItem;
            if(item!=null&&!item.Checked&&item.Owner is ContextMenuStrip){
                var g=e.Graphics;var state=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
                float k=g.DpiX/96f;g.TranslateTransform(e.TextRectangle.Left-20*k,(e.Item.Height-14*k)/2);g.ScaleTransform(k,k);
                using(var pen=new Pen(e.Item.Selected?P.Accent:P.Muted,1.45f){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round}){
                    string text=item.Name;
                    if(!e.Item.Selected){
                        if(text=="语言"||text=="主题与布局")pen.Color=Palette.C(app.Prefs.Theme==1?0xc7b5ff:0x6252cb);
                        if(text=="提醒"||text=="显示时区")pen.Color=Palette.C(app.Prefs.Theme==1?0xffbe75:0xb85809);
                        if(text=="浮标外观"||text=="设置"||text=="重置趋势")pen.Color=P.Accent;
                    }
                    if(text=="提醒"){
                        g.DrawArc(pen,3,2,8,9,180,180);g.DrawLines(pen,new[]{new Point(3,6),new Point(2,11),new Point(12,11),new Point(11,6)});g.DrawLine(pen,6,13,8,13);
                    }else if(text=="浮标保持置顶"){g.DrawLines(pen,new[]{new Point(4,1),new Point(10,1),new Point(10,6),new Point(12,8),new Point(2,8),new Point(4,6),new Point(4,1)});g.DrawLine(pen,7,8,7,13);}
                    else if(text=="开机启动"){g.DrawArc(pen,1,1,12,12,-50,280);g.DrawLine(pen,7,0,7,6);}
                    else
                    if(text=="设置"){g.DrawEllipse(pen,2,2,10,10);g.DrawEllipse(pen,5,5,4,4);}else if(text=="语言"){g.DrawEllipse(pen,1,1,12,12);g.DrawEllipse(pen,4,1,6,12);g.DrawLine(pen,1,7,13,7);}else if(text=="重置趋势"){for(int i=0;i<3;i++)g.DrawLine(pen,2+i*5,12,2+i*5,new[]{7,2,5}[i]);}
                    else if(text=="立即检查"){g.DrawArc(pen,1,1,12,12,-30,295);g.DrawLines(pen,new[]{new Point(10,4),new Point(13,4),new Point(13,1)});}
                    else if(text=="退出"){g.DrawArc(pen,1,1,12,12,-50,280);g.DrawLine(pen,7,0,7,6);}
                    else if(text=="显示时区"){g.DrawEllipse(pen,1,1,12,12);g.DrawLines(pen,new[]{new Point(7,3),new Point(7,7),new Point(10,8)});}
                    else if(text=="主题与布局"){for(int i=0;i<4;i++)g.DrawRectangle(pen,1+i%2*7,1+i/2*7,5,5);}
                    else if(text=="浮标外观"){g.DrawEllipse(pen,1,1,12,12);g.DrawEllipse(pen,5,5,4,4);}
                    else if(text=="全部标记已读"){g.DrawLines(pen,new[]{new Point(1,7),new Point(5,11),new Point(13,3)});}
                    else if(text=="网站公告历史"){g.DrawEllipse(pen,1,1,12,12);g.DrawEllipse(pen,4,1,6,12);g.DrawLine(pen,1,7,13,7);}
                    else if(text.Contains("桌面浮标")){g.DrawEllipse(pen,0,3,14,8);g.DrawEllipse(pen,5,5,4,4);if(text.StartsWith("隐藏"))g.DrawLine(pen,1,1,13,13);}
                    else if(text.Contains("预览")){g.DrawPolygon(pen,new[]{new Point(3,1),new Point(12,7),new Point(3,13)});}
                    else if(text.Contains("查看重置")){g.DrawRectangle(pen,1,1,12,12);g.DrawLine(pen,4,5,10,5);g.DrawLine(pen,4,9,8,9);}
                }
                g.Restore(state);
            }
            e.TextColor=e.Item.Selected?P.Accent:P.Text;base.OnRenderItemText(e);
        }
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e){
            var r=e.ImageRectangle;e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
            using(var pen=new Pen(P.Accent,2.4f){StartCap=LineCap.Round,EndCap=LineCap.Round})
                e.Graphics.DrawLines(pen,new[]{new Point(r.Left+2,r.Top+r.Height/2),new Point(r.Left+r.Width/3,r.Bottom-3),new Point(r.Right-1,r.Top+2)});
        }
        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e){e.ArrowColor=P.Muted;base.OnRenderArrow(e);}
        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e){
            using(var pen=new Pen(P.Line))e.Graphics.DrawLine(pen,12,e.Item.Height/2,e.Item.Width-12,e.Item.Height/2);
        }
    }

    /// <summary>按显示时区绘制最近 182 天，区分全球重置与额外额度。@author GloryScience</summary>
    public partial class DetailWindow{
        ActionButton history;
        public bool ShowingStats{get;private set;}
        int hoverDay=-1;
        float cellX,cellY,gridY;
        void InitStats(){
            history=new ActionButton(L.T("重置趋势"),delegate{ShowStats(true);});Controls.Add(history);
            MouseMove+=delegate(object sender,MouseEventArgs e){
                if(!ShowingStats||cellX<=0||cellY<=0)return;
                int col=(int)Math.Floor((e.X/dpiScale-46)/cellX),row=(int)Math.Floor((e.Y/dpiScale-gridY)/cellY);
                int index=col>=0&&col<26&&row>=0&&row<7?col*7+row:-1;
                if(hoverDay!=index){hoverDay=index;Invalidate();}
            };
            MouseLeave+=delegate{if(hoverDay>=0){hoverDay=-1;Invalidate();}};
        }
        public void ShowStats(bool value){
            ShowingStats=value;hoverDay=-1;home.Theme(Palette.For(displayTheme),!value);
            viewport.Visible=!value;history.Theme(Palette.For(displayTheme),value);Arrange();
        }
        void DrawStats(Graphics g,Palette p,Snapshot s){
            if(s==null){Brand.Text(g,L.T("联网后显示重置趋势"),w/2,h/2,15,p.Muted,false,true);return;}
            bool compact=h<420;
            var orange=Palette.C(displayTheme==1?0xffb65d:0xed873a);
            Brand.Text(g,s.Today(),19,79,16,p.Text,true);
            int y=compact?102:106,cardH=compact?52:64;
            float step=(w-28)/3f;
            string[] names={L.T("全球重置"),L.T("额外发放"),L.T("近期平均间隔")};
            string[] values={s.TotalResets<0?"—":s.TotalResets+L.T(" 次"),s.TotalResets<0?"—":s.Grants+L.T(" 次"),s.Pace=="—"?"—":"≈ "+s.Pace+L.T(" 天")};
            for(int i=0;i<3;i++){
                float x=18+i*step,c=x+(step-8)/2;
                Brand.Fill(g,p.Surface,x,y,step-8,cardH,14);
                Brand.Text(g,names[i],c,y+15,13,p.Muted,false,true);
                Brand.Text(g,values[i],c,y+cardH-17,18,i==0?p.Accent:i==1?p.Alert:p.Text,true,true);
            }
            float head=y+cardH+(compact?14:21);
            Brand.Text(g,L.T("近 26 周"),18,head,14,p.Text,true);
            Brand.Fill(g,p.Accent,w-178,head-5,10,10,3);Brand.Text(g,L.T("全球"),w-164,head,12,p.Muted);
            Brand.Fill(g,orange,w-107,head-5,10,10,3);Brand.Text(g,L.T("额外发放"),w-93,head,12,p.Muted);
            DateTime today=DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromMinutes(Data.Offset)).Date;
            var first=today.AddDays(-181);var map=s.Calendar();
            gridY=head+(compact?12:28);cellX=(w-62)/26f;cellY=Math.Max(6,Math.Min(21,(h-126-gridY)/7));
            int month=-1;
            for(int i=0;i<182;i++){
                var date=first.AddDays(i);float x=46+i/7*cellX,cy=gridY+i%7*cellY;
                if(i%7==0&&!compact&&date.Month!=month&&i/7<25){
                    if(i==0||date.Day<8&&i/7>=2)Brand.Text(g,L.English?date.ToString("MMM",System.Globalization.CultureInfo.InvariantCulture):date.Month+"月",x-1,gridY-10,11,p.Muted);
                    month=date.Month;
                }
                if(i==0||i==3||i==6)Brand.Text(g,L.English?date.ToString("ddd",System.Globalization.CultureInfo.InvariantCulture):"周"+"日一二三四五六"[(int)date.DayOfWeek],13,cy+cellY/2,11,p.Muted);
                int flag;map.TryGetValue(date,out flag);
                Brand.Fill(g,flag==0?p.Line:flag==2?orange:p.Accent,x,cy,cellX-2,cellY-2,3);
                if(flag==3)Brand.Fill(g,orange,x+cellX/2,cy,cellX/2-2,cellY-2,2);
                if(hoverDay==i)using(var pen=new Pen(p.Text,1.4f))using(var path=Brand.Round(x,cy,cellX-2,cellY-2,3))g.DrawPath(pen,path);
            }
            string line=L.T("全球 ")+Brand.Odds(s.Global24)+(s.Joint?L.T("    ·    全球或额外发放 ")+Brand.Odds(s.Odds24):"");
            if(hoverDay>=0){
                var day=first.AddDays(hoverDay);int mask;map.TryGetValue(day,out mask);
                line=day.ToString("yyyy/MM/dd")+"    "+new[]{L.T("无记录"),L.T("全球重置"),L.T("额外发放"),L.T("全球重置 + 额外发放")}[mask];
            }
            Brand.Text(g,hoverDay<0?L.T("24h 预测    ")+line:line,18,h-101,13,p.Muted);
        }
    }

    /// <summary>独立预览与新公告通知，预览不影响真实未读记录。@author GloryScience</summary>
    public class AlertWindow:Form{
        readonly WatchApp app;readonly News item;readonly bool preview;
        readonly ActionButton source,open,later;
        readonly TextBox summary;
        float scale;
        int Px(int n){return (int)Math.Round(scale*n);}
        public void UpdateZone(){Invalidate();}
        public void Skin(){
            Text=preview?L.T("提醒预览"):L.T("Codex 重置公告");
            source.Text=preview?L.T("查看网站"):L.T("查看原帖");open.Text=L.T("打开公告");later.Text=preview?L.T("关闭预览"):L.T("稍后查看");
            if(preview)summary.Text=L.T(item.Summary);
            var p=Palette.For(app.Prefs.Theme);BackColor=p.Bg;summary.BackColor=p.Surface;summary.ForeColor=p.Text;
            source.Theme(p,true);open.Theme(p,false);later.Theme(p,false);Invalidate(true);
        }
        public AlertWindow(WatchApp a,News n,bool demo=false){
            app=a;item=n;preview=demo;Text=demo?L.T("提醒预览"):L.T("Codex 重置公告");Icon=Brand.Icon(true);
            FormBorderStyle=FormBorderStyle.None;TopMost=true;ShowInTaskbar=false;DoubleBuffered=true;
            StartPosition=FormStartPosition.Manual;AutoScaleMode=AutoScaleMode.None;
            scale=Brand.Scale(app.Widget);
            var area=Screen.FromControl(app.Widget).WorkingArea;Size=new Size(Px(426),Px(273));
            Location=new Point(area.Right-Width-Px(16),area.Bottom-Height-Px(18));Brand.Shape(this,Px(23));
            source=new ActionButton(demo?L.T("查看网站"):L.T("查看原帖"),delegate{WatchApp.Open(n.Url.Length==0?"https://tiboreset.com/tracker":n.Url);});
            open=new ActionButton(L.T("打开公告"),delegate{app.ShowDetails();Close();});
            later=new ActionButton(demo?L.T("关闭预览"):L.T("稍后查看"),delegate{Close();});
            summary=new TextBox{Text=n.Summary,ReadOnly=true,Multiline=true,TabStop=false,BorderStyle=BorderStyle.None,Font=new Font("Microsoft YaHei UI",10.5f),Bounds=new Rectangle(Px(32),Px(116),Px(362),Px(78))};
            if(TextRenderer.MeasureText(n.Summary,summary.Font,new Size(Px(362),50000),TextFormatFlags.WordBreak).Height>Px(78))summary.ScrollBars=ScrollBars.Vertical;
            var buttons=new[]{source,open,later};
            for(int i=0;i<3;i++){buttons[i].SetBounds(Px(20+i*132),Px(216),Px(122),Px(37));Controls.Add(buttons[i]);}
            Controls.Add(summary);ActiveControl=later;Skin();KeyPreview=true;KeyDown+=delegate(object sender,KeyEventArgs e){if(e.KeyCode==Keys.Escape)Close();};
        }
        protected override bool ShowWithoutActivation{get{return true;}}
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.ScaleTransform(scale,scale);g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            var p=Palette.For(app.Prefs.Theme);
            using(var pen=new Pen(p.Alert,2))using(var path=Brand.Round(1,1,424,271,22))g.DrawPath(pen,path);
            Brand.Mark(g,17,16,41);
            Brand.Text(g,preview?L.T("提醒预览"):L.T("CODEX   /   新公告"),68,25,14,p.Alert,true);
            Brand.Text(g,L.T(item.Title),20,78,19,p.Text,true);
            Brand.Text(g,Data.Display(item.At)+"   "+Data.Zone(Data.Offset),68,46,12,p.Muted);
            Brand.Fill(g,p.Surface,18,100,390,103,16);
            using(var pen=new Pen(p.Accent,3){StartCap=LineCap.Round,EndCap=LineCap.Round}){
                g.DrawArc(pen,360,26,34,34,-68,295);g.DrawLines(pen,new[]{new Point(379,31),new Point(379,44),new Point(387,48)});
            }
        }
        protected override void Dispose(bool disposing){if(disposing&&!IsDisposed){var icon=Icon;Icon=null;if(icon!=null&&icon!=Icon)icon.Dispose();}base.Dispose(disposing);}
    }
}
