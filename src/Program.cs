using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Media;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ResetWatch
{
    /// <summary>公开网站桌面提醒程序入口。@author GloryScience</summary>
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e) { MessageBox.Show(L.T("程序发生错误：") + e.Exception.Message, "Reset Watch", MessageBoxButtons.OK, MessageBoxIcon.Warning); };
            if(args.Length>0&&args[0]=="--cold-check"){
                using(var a=new WatchApp(true)){
                    a.Widget.Show();a.Details.Open(true);Application.DoEvents();
                    File.WriteAllText("cold-check.json",Data.Json.Serialize(new{scale=Brand.Scale(a.Widget),width=a.Widget.Width,height=a.Widget.Height,panelHeight=a.Details.Height,theme=a.Prefs.Theme}));
                    a.Quitting=true;a.Details.Close();a.Widget.Close();
                }
                return;
            }
            if (args.Length > 0 && args[0] == "--render") { using(var pump=new System.Windows.Forms.Timer{Interval=50}){
                    pump.Tick+=delegate{
                        pump.Stop();
                        try{Render(args.Length>1?args[1]:".work");}
                        catch(Exception ex){File.WriteAllText("render-error.txt",ex.ToString());Environment.ExitCode=1;}
                        Application.ExitThread();
                    };
                    pump.Start();Application.Run();
                }
                return; }
            bool created;
            using (var mutex = new Mutex(true, @"Local\GloryScience.ResetWatch.v1", out created)) {
                if (!created) { try { using (var show = EventWaitHandle.OpenExisting(@"Local\GloryScience.ResetWatch.Show")) show.Set(); } catch { } return; }
                try { using(var app=new WatchApp(false)) Application.Run(app); }
                catch (Exception e) { MessageBox.Show(L.T("无法启动：") + e.Message, "Reset Watch", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            }
        }
        private static void Render(string directory)
        {
            Directory.CreateDirectory(directory);
            using (var app = new WatchApp(true)) {
                string fixture = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ".work");
                app.Current = Snapshot.Parse(File.ReadAllText(Path.Combine(fixture, "forecast.json")), File.ReadAllText(Path.Combine(fixture, "timeline.json")), File.ReadAllText(Path.Combine(fixture, "feed.json")));
                app.Current.LastSuccess = DateTimeOffset.UtcNow.ToString("o"); app.State = new WatchState(); app.State.Apply(app.Current, DateTimeOffset.UtcNow);
                Brand.Sunrise=app.Prefs.Sunrise=false;Brand.Orbit=app.Prefs.Orbit=false;app.ChangeLanguage(false);app.ChangeZone(480);app.Details.Show(); Application.DoEvents();
                string[] themeNames = { "云白", "星夜", "青岚" };
                for (int i = 0; i < 3; i++) {
                    app.Details.Controls.OfType<ActionButton>().First(b => b.Text == themeNames[i]).PerformClick();
                    if (app.Prefs.Theme != i) throw new InvalidOperationException("主题按钮未生效");
                    app.Widget.FollowPointer(true);
                    app.Details.CaptureView(Path.Combine(directory, "theme-" + i + ".png"), new[]{464,664,540}[i], 498);
                    app.Details.Controls.OfType<ActionButton>().First(b=>b.Glyph==1).PerformClick();
                    if(!app.Details.ShowingStats)throw new Exception("趋势按钮无效");
                    app.Details.CaptureView(Path.Combine(directory,"stats-"+i+".png"),new[]{464,664,540}[i],498);
                    app.Details.Controls.OfType<ActionButton>().First(b=>b.Glyph==10).PerformClick();
                    if(app.Details.ShowingStats)throw new Exception("主页按钮无效");
                    Brand.Sunrise=false;
                    app.Details.Controls.OfType<ActionButton>().First(b=>b.Glyph==5).PerformClick();
                    if(!L.English||!app.Prefs.English||app.Menu.Items[0].Text!="View reset alerts")throw new Exception("Language switch failed");
                    app.Details.CaptureView(Path.Combine(directory,"en-"+i+".png"),new[]{464,664,540}[i],498);
                    app.Details.Controls.OfType<ActionButton>().First(b=>b.Glyph==1).PerformClick();
                    if(!app.Details.ShowingStats)throw new Exception("趋势按钮无效");
                    app.Details.CaptureView(Path.Combine(directory,"en-stats-"+i+".png"),new[]{464,664,540}[i],498);
                    app.Details.Controls.OfType<ActionButton>().First(b=>b.Glyph==10).PerformClick();
                    if(app.Details.ShowingStats)throw new Exception("主页按钮无效");
                    if(i==0){
                        app.Details.CaptureView(Path.Combine(directory,"en-low.png"),386,345);
                        Brand.Sunrise=true;using(var badge=app.Widget.RenderBadge())badge.Save(Path.Combine(directory,"sunrise.png"));Brand.Sunrise=false;
                        using(var popup=new AlertWindow(app,WatchApp.PreviewItem(),true)){
                            popup.Show();Application.DoEvents();
                            using(var bmp=new Bitmap(popup.Width,popup.Height)){popup.DrawToBitmap(bmp,popup.ClientRectangle);bmp.Save(Path.Combine(directory,"en-alert.png"));}
                        }
                    }
                    if(!app.Details.Visible)app.ShowDetails();
                    Brand.Sunrise=false;
                    app.Details.Controls.OfType<ActionButton>().First(b=>b.Glyph==5).PerformClick();
                    if(L.English||app.Prefs.English||app.Menu.Items[0].Text!="查看重置公告")throw new Exception("中文切换失败");
                }
                app.Prefs.Theme = 0; app.Details.ApplyTheme();
                app.Details.CheckFooter(directory);
                app.Details.CaptureView(Path.Combine(directory, "narrow.png"), 420, 480);
                app.Details.CaptureView(Path.Combine(directory, "low-height.png"), 700, 345);
                app.Details.ShowStats(true);app.Details.CaptureView(Path.Combine(directory,"stats-low.png"),414,345);
                app.Details.ShowStats(false);
                app.Details.Hide();app.Widget.Show();app.Widget.UpdateState();Application.DoEvents();
                for(int step=0;step<4;step++)app.Widget.Step(new Point(app.Widget.Left+30,app.Widget.Top+20));
                var saved=app.Widget.Location;
                var area=Screen.FromControl(app.Widget).WorkingArea;
                foreach(int x in new[]{area.Left+20,area.Right-app.Widget.Width-20}){
                    app.Widget.Location=new Point(x,area.Bottom-app.Widget.Height-20);
                    app.Details.SetInitialSize();app.Details.TestSwitches();
                }
                app.Widget.Location=saved;app.Details.SetInitialSize();
                if(!app.Details.Visible||!app.Details.Floating)throw new Exception("悬停展开失败");
                app.Details.Hide();app.ShowDetails();
                for(int attempt=0;attempt<80&&Control.MouseButtons==MouseButtons.Left;attempt++){Application.DoEvents();Thread.Sleep(20);}
                app.Widget.Step(new Point(app.Details.Left+50,app.Details.Top+100));
                for(int k=0;k<5;k++)app.Widget.Step(new Point(-9999,-9999));
                if(app.Details.Visible)throw new Exception("托盘入口不能自动收起");
                app.Widget.Step(new Point(app.Widget.Left+30,app.Widget.Top+20));
                if(!app.Details.Visible)throw new Exception("首次进入未展开");
                for(int step=0;step<10;step++)app.Widget.Step(new Point(app.Details.Left+50,app.Details.Top+100));
                if(!app.Details.Visible)throw new Exception("跨窗误收起");
                for(int step=0;step<10;step++)app.Widget.Step(new Point(-9999,-9999));
                if(app.Details.Visible)throw new Exception("自动收起失败");
                using (var image = app.Widget.RenderBadge()) { image.Save(Path.Combine(directory, "widget.png")); }
                Brand.Orbit=true;
                using(var image=app.Widget.RenderBadge())image.Save(Path.Combine(directory,"orbit.png"));
                app.Prefs.Scale=150;app.Prefs.Alpha=80;app.Widget.UpdateState();
                using(var large=app.Widget.RenderBadge())large.Save(Path.Combine(directory,"orbit-large.png"));
                app.Prefs.Scale=100;app.Prefs.Alpha=100;Brand.Orbit=app.Prefs.Orbit;app.Widget.UpdateState();
                app.State.Unread.Add(app.Current.News.First()); app.Widget.UpdateState(); Application.DoEvents();
                using (var image = app.Widget.RenderBadge()) { image.Save(Path.Combine(directory, "widget-unread.png")); }
                app.Details.Show();app.Details.UpdateData(); app.Details.Controls.OfType<ActionButton>().First(b => b.Text == "全部已读").PerformClick();
                if (app.State.Unread.Count != 0) throw new InvalidOperationException("已读按钮未清除未读标记");
                app.Menu.Show(app.Widget, new Point(0, app.Widget.Height)); Application.DoEvents();
                using (var image = new Bitmap(app.Menu.Width, app.Menu.Height)) { app.Menu.DrawToBitmap(image, app.Menu.ClientRectangle); image.Save(Path.Combine(directory, "tray-menu.png")); }
                app.Menu.Hide();app.Details.Show();
                app.Details.Controls.OfType<ActionButton>().First(b=>b.Glyph==9).PerformClick();Application.DoEvents();
                if(!app.Settings.Visible)throw new Exception("设置未展开");
                using(var bmp=new Bitmap(app.Settings.Width,app.Settings.Height)){app.Settings.DrawToBitmap(bmp,app.Settings.ClientRectangle);bmp.Save(Path.Combine(directory,"settings.png"));}
                var themeMenu = app.Settings.Items.OfType<ToolStripMenuItem>().First(item => item.Text == "主题与布局"); themeMenu.ShowDropDown(); Application.DoEvents();
                using (var image = new Bitmap(themeMenu.DropDown.Width, themeMenu.DropDown.Height)) { themeMenu.DropDown.DrawToBitmap(image, themeMenu.DropDown.ClientRectangle); image.Save(Path.Combine(directory, "theme-menu.png")); }
                themeMenu.HideDropDown(); app.Settings.Hide();
                var languages=app.Settings.Items.OfType<ToolStripMenuItem>().First(x=>x.Name=="语言");
                languages.DropDownItems[1].PerformClick();
                if(!L.English||!new Store(Path.Combine(fixture,"render-state")).Load<Preferences>("preferences.json").English)throw new Exception("语言保存失败");
                app.Menu.Show(app.Widget,new Point(0,app.Widget.Height));Application.DoEvents();
                using(var bmp=new Bitmap(app.Menu.Width,app.Menu.Height)){app.Menu.DrawToBitmap(bmp,app.Menu.ClientRectangle);bmp.Save(Path.Combine(directory,"en-menu.png"));}
                app.Menu.Hide();
                languages.DropDownItems[0].PerformClick();
                if(L.English)throw new Exception("中文菜单切换失败");
                app.SetTheme(1);app.Details.ShowStats(true);
                app.SetTheme(2);if(!app.Details.ShowingStats)throw new Exception("切换主题时趋势页丢失");
                app.SetTheme(1);app.Details.ShowStats(false);
                app.Menu.Show(app.Widget,new Point(0,app.Widget.Height));Application.DoEvents();
                using(var img=new Bitmap(app.Menu.Width,app.Menu.Height)){app.Menu.DrawToBitmap(img,app.Menu.ClientRectangle);img.Save(Path.Combine(directory,"menu-dark.png"));}
                app.Menu.Hide();
                app.Prefs.Theme=0;app.Details.ApplyTheme();
                using (var preview = new AlertWindow(app, WatchApp.PreviewItem(),true)) {
                    preview.Show(); Application.DoEvents();
                    using (var image = new Bitmap(preview.Width, preview.Height)) { preview.DrawToBitmap(image, new Rectangle(0, 0, preview.Width, preview.Height)); image.Save(Path.Combine(directory, "alert-preview.png")); }
                }
                using (var graphics = app.Details.CreateGraphics()) File.WriteAllText(Path.Combine(directory, "render-info.json"), Data.Json.Serialize(new { languageSwitches=8,languageSaved=true,themeSwitches=12, scrollRange=true, zoneSwitch=true, hover=true, leave=true, dpi = graphics.DpiX, themes = 3, layouts = 3, themeButtonsVerified = true, markReadVerified = true, menusExpanded = true, narrow = true, lowHeight = true, alertPreview = true }));
                app.Quitting = true;app.Details.Close();app.Widget.Close();Application.DoEvents();
            }
        }
    }

    /// <summary>生命周期、轮询及托盘提醒编排。@author GloryScience</summary>
    public class WatchApp : ApplicationContext
    {
        public Preferences Prefs;
        public WatchState State;
        public Snapshot Current;
        public bool Busy, Quitting;
        public string LastError = "";
        public ContextMenuStrip Menu,Settings;
        public DesktopWidget Widget;
        public DetailWindow Details;
        private DetailWindow spare;
        private readonly Store store;
        private readonly PublicClient client;
        private readonly bool testing;
        private NotifyIcon tray;
        private System.Windows.Forms.Timer timer;
        private EventWaitHandle showEvent;
        private AlertWindow alert,previewAlert;
        private DateTimeOffset nextRefresh = DateTimeOffset.MinValue, lastAttempt = DateTimeOffset.MinValue;
        private int errors;
        public WatchApp(bool test)
        {
            testing = test;
            string root = AppDomain.CurrentDomain.BaseDirectory;
            store = new Store(Path.Combine(root, test ? ".work\\render-state" : "data"));
            Prefs = store.Load<Preferences>("preferences.json"); Prefs.Theme = Math.Max(0, Math.Min(2, Prefs.Theme));
            Data.Offset=Prefs.OffsetMinutes=Data.ValidOffset(Prefs.OffsetMinutes);
            Brand.Orbit=Prefs.Orbit;Brand.Sunrise=Prefs.Sunrise;L.English=Prefs.English;
            Prefs.Scale=Math.Max(100,Math.Min(150,Prefs.Scale));Prefs.Alpha=Math.Max(60,Math.Min(100,Prefs.Alpha));
            State = store.Load<WatchState>("watch-state.json");
            if (State.Seen == null) State.Seen = new System.Collections.Generic.List<string>();
            if (State.Unread == null) State.Unread = new System.Collections.Generic.List<News>();
            client = new PublicClient(store); Current = client.Cached();
            BuildMenu(); Widget = new DesktopWidget(this); Details = new DetailWindow(this);
            Details.Prepare();if (test) return;
            tray = new NotifyIcon { Icon = Brand.Icon(false), Text = L.T("Reset Watch · Codex 重置公告"), ContextMenuStrip = Menu, Visible = true };
            tray.MouseClick += delegate(object sender, MouseEventArgs e) { if (e.Button == MouseButtons.Left) ShowDetails(); };
            tray.BalloonTipClicked += delegate { ShowDetails(); };
            showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\GloryScience.ResetWatch.Show");
            timer = new System.Windows.Forms.Timer { Interval = 1000 };
            timer.Tick += async delegate {
                if (showEvent.WaitOne(0)) { Widget.Show(); ShowDetails(); }
                if(Details.Visible)Details.UpdateClock();
                if (!Busy && DateTimeOffset.UtcNow >= nextRefresh) await RefreshData(true);
            };
            Widget.Show(); UpdateViews(); timer.Start();
        }
        private void BuildMenu()
        {
            Menu = new ContextMenuStrip { Font = new Font("Microsoft YaHei UI", 10) };
            Menu.Items.Add("查看重置公告", null, delegate { ShowDetails(); });
            Menu.Items.Add("重置趋势",null,delegate{ShowDetails();Details.ShowStats(true);});
            Settings=new ContextMenuStrip();
            var alerts=new ToolStripMenuItem("提醒");
            alerts.DropDownItems.Add("预览新公告提醒",null,delegate{
                if(previewAlert!=null&&!previewAlert.IsDisposed)previewAlert.Close();
                previewAlert=new AlertWindow(this,PreviewItem(),true);previewAlert.Show();
            });
            Menu.Items.Add("显示桌面浮标", null, delegate { Widget.Show(); Widget.BringToFront(); });
            Menu.Items.Add("隐藏桌面浮标", null, delegate { Widget.Hide(); });
            Menu.Items.Add("立即检查", null, async delegate { await RefreshData(false); });
            Menu.Items.Add(new ToolStripSeparator());
            var lang=new ToolStripMenuItem("语言");
            lang.DropDownItems.Add("简体中文",null,delegate{ChangeLanguage(false);});
            lang.DropDownItems.Add("English",null,delegate{ChangeLanguage(true);});
            lang.DropDownOpening+=delegate{for(int i=0;i<2;i++)((ToolStripMenuItem)lang.DropDownItems[i]).Checked=(i==1)==L.English;};
            Settings.Items.Add(lang);
            var themes = new ToolStripMenuItem("主题与布局");
            for (int i = 0; i < 3; i++) { int index = i; themes.DropDownItems.Add(new[] { "云白", "星夜", "青岚" }[i], null, delegate { SetTheme(index); }); }
            themes.DropDownOpening+=delegate{for(int i=0;i<3;i++)((ToolStripMenuItem)themes.DropDownItems[i]).Checked=i==Prefs.Theme;};
            Settings.Items.Add(themes);
            var badge=new ToolStripMenuItem("浮标外观");
            var style=new ToolStripMenuItem("图标");
            for(int i=0;i<3;i++){
                bool orbit=i==1,sun=i==2;
                style.DropDownItems.Add(sun?"晨光":orbit?"星轨时钟":"星芒终端",null,delegate{
                    Brand.Sunrise=Prefs.Sunrise=sun;Brand.Orbit=Prefs.Orbit=orbit;SavePreferences();UpdateViews();
                });
            }
            style.DropDownOpening+=delegate{for(int i=0;i<3;i++)((ToolStripMenuItem)style.DropDownItems[i]).Checked=i==(Prefs.Sunrise?2:Prefs.Orbit?1:0);};
            badge.DropDownItems.Add(style);
            var edgeMenu=new ToolStripMenuItem("贴边收起");
            for(int i=0;i<3;i++){
                int side=i;var item=new ToolStripMenuItem(new[]{"取消贴边","屏幕右侧","屏幕底部"}[i]);
                item.Click+=delegate{Widget.DockTo(side);};edgeMenu.DropDownItems.Add(item);
            }
            edgeMenu.DropDownOpening+=delegate{for(int i=0;i<3;i++)((ToolStripMenuItem)edgeMenu.DropDownItems[i]).Checked=Prefs.Edge==i;};
            badge.DropDownItems.Add(edgeMenu);
            foreach(bool size in new[]{true,false}){
                bool scale=size;var options=new ToolStripMenuItem(scale?"显示大小":"不透明度");
                foreach(int n in scale?new[]{100,125,150}:new[]{100,90,80,70,60}){
                    int v=n;var item=new ToolStripMenuItem(n+"%"){Name="appearance"+n};
                    item.Click+=delegate{if(scale)Prefs.Scale=v;else Prefs.Alpha=v;Widget.UpdateState();SavePreferences();};
                    options.DropDownItems.Add(item);
                }
                options.DropDownOpening+=delegate{foreach(ToolStripMenuItem b in options.DropDownItems)b.Checked=int.Parse(b.Name.Substring(10))==(scale?Prefs.Scale:Prefs.Alpha);};
                badge.DropDownItems.Add(options);
            }
            Settings.Items.Add(badge);
            var zoneMenu=new ToolStripMenuItem("显示时区");
            PopulateZones(zoneMenu.DropDownItems);
            Settings.Items.Add(zoneMenu);
            var top = new ToolStripMenuItem("浮标保持置顶") { Checked = Prefs.Topmost, CheckOnClick = true };
            top.Click += delegate { Prefs.Topmost = top.Checked; SavePreferences(); Widget.UpdateState(); }; Settings.Items.Add(top);
            var sound = new ToolStripMenuItem("新公告提示音") { Checked = Prefs.Sound, CheckOnClick = true };
            sound.Click += delegate { Prefs.Sound = sound.Checked; SavePreferences(); }; alerts.DropDownItems.Insert(0,sound);Settings.Items.Add(alerts);
            var startup = new ToolStripMenuItem("开机启动") { CheckOnClick = true };
            using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")) startup.Checked = key != null && key.GetValue("GloryScienceResetWatch") != null;
            startup.Click += delegate {
                try {
                    using (var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")) {
                        if (startup.Checked) key.SetValue("GloryScienceResetWatch", "\"" + Application.ExecutablePath + "\""); else key.DeleteValue("GloryScienceResetWatch", false);
                    }
                } catch (Exception ex) { startup.Checked = !startup.Checked; MessageBox.Show(L.T("启动设置未保存：") + ex.Message); }
            }; Settings.Items.Add(startup);
            Menu.Items.Add("设置",null,delegate{Settings.Show(Cursor.Position);});
            Menu.Items.Add("全部标记已读", null, delegate { MarkRead(); });
            Menu.Items.Add("网站公告历史", null, delegate { Open("https://tiboreset.com/tracker"); });
            Menu.Items.Add(new ToolStripSeparator());
            Menu.Items.Add("退出", null, delegate { Quit(); });
            Menu.Opening+=delegate{
                Menu.Items["显示桌面浮标"].Available=!Widget.Visible;
                Menu.Items["隐藏桌面浮标"].Available=Widget.Visible;
            };
            MenuSkin.Attach(Settings,this);MenuSkin.Language(Settings);
            MenuSkin.Attach(Menu,this);MenuSkin.Language(Menu);
        }
        public static News PreviewItem(){
            return new News{Title="Codex 全球重置已确认",Summary="这是提醒效果预览。实际收到重置消息后，这里会显示公告原文和发布时间。",At=DateTimeOffset.UtcNow.ToString("o"),Url="https://tiboreset.com/tracker"};
        }
        // 按偏移方向分组，避免长菜单超出屏幕。
        public void PopulateZones(ToolStripItemCollection target){
            foreach(int v in new[]{480,0,-480,-300,60,540})AddZone(target,v);
            target.Add(new ToolStripSeparator());
            foreach(int sign in new[]{1,-1}){
                var group=new ToolStripMenuItem(sign==1?"东区  UTC+":"西区  UTC−");
                for(int i=1;i<=(sign==1?14:12);i++)AddZone(group.DropDownItems,i*sign*60);
                target.Add(group);
            }
            var part=new ToolStripMenuItem("非整点时区");
            foreach(int v in new[]{-570,-210,-150,210,270,330,345,390,525,570,630,765,825})AddZone(part.DropDownItems,v);
            target.Add(part);
        }
        void AddZone(ToolStripItemCollection items,int offset){
            var b=new ToolStripMenuItem(Data.Zone(offset)){Checked=offset==Data.Offset,Tag=offset};
            b.Click+=delegate{ChangeZone(offset);};items.Add(b);
        }
        public static void CheckZone(ToolStripItemCollection items){
            foreach(var item in items.OfType<ToolStripMenuItem>()){
                if(item.Tag is int)item.Checked=(int)item.Tag==Data.Offset;
                if(item.HasDropDownItems)CheckZone(item.DropDownItems);
            }
        }
        // 原位更新菜单和窗口，避免重启及丢失阅读位置。
        public void ChangeLanguage(bool english){
            Prefs.English=L.English=english;SavePreferences();
            MenuSkin.Language(Menu);MenuSkin.Language(Settings);
            Widget.Text=L.T("Codex 重置动态");
            Details.ApplyTheme();
            if(alert!=null&&!alert.IsDisposed)alert.Skin();
            if(previewAlert!=null&&!previewAlert.IsDisposed)previewAlert.Skin();
            UpdateViews();
        }
        public void ChangeZone(int minutes){
            Data.Offset=Prefs.OffsetMinutes=Data.ValidOffset(minutes);SavePreferences();
            CheckZone(Settings.Items);Details.ApplyTheme();
            if(alert!=null&&!alert.IsDisposed)alert.UpdateZone();if(previewAlert!=null&&!previewAlert.IsDisposed)previewAlert.UpdateZone();
        }
        public static void Open(string url)
        {
            string safe = Data.SafeUrl(url); if (safe.Length == 0) return;
            try { Process.Start(new ProcessStartInfo(safe) { UseShellExecute = true }); } catch (Exception e) { MessageBox.Show(L.T("无法打开链接：") + e.Message); }
        }
        public void ShowDetails()
        {
            Widget.ExpandDock();
            if (Details.IsDisposed) Details = new DetailWindow(this);
            if(Details.ShowingStats)Details.ShowStats(false);if(State.Unread.Count>0)Details.ScrollFirst();Details.Open(false);
        }
        public void SetTheme(int value)
        {
            if(value==Prefs.Theme)return;
            var old=Details;
            Prefs.Theme=value;
            if(old.Visible){
                // 在不可见的窗口完成排版，让原窗口完整保留至新画面就绪。
                if(spare==null||spare.IsDisposed)spare=new DetailWindow(this);
                else spare.ApplyTheme();
                spare.ShowStats(old.ShowingStats);spare.CopyPosition(old);
                spare.Reveal(old.Floating);
                Details=spare;spare=old;
                old.Hide();
            }else old.ApplyTheme();
            Widget.UpdateState();SavePreferences();
            if(alert!=null&&!alert.IsDisposed)alert.Skin();if(previewAlert!=null&&!previewAlert.IsDisposed)previewAlert.Skin();
        }
        public void SavePreferences() { try { store.Save("preferences.json", Prefs); } catch { LastError = "偏好保存失败，请检查目录写入权限"; } }
        public void MarkRead()
        {
            State.Unread.Clear(); PersistState(); if (alert != null && !alert.IsDisposed) alert.Close(); UpdateViews();
        }
        private void PersistState() { try { store.Save("watch-state.json", State); } catch { LastError = "提醒状态未保存，重新启动后可能重复提醒"; } }
        public async Task RefreshData(bool automatic)
        {
            if(!automatic&&Details!=null)Details.RefreshFeedback();
            if (Busy || Quitting) return;
            if (DateTimeOffset.UtcNow - lastAttempt < TimeSpan.FromMinutes(1)) { if (!automatic) { LastError = "刚检查过，请一分钟后再试"; UpdateViews(); } return; }
            lastAttempt = DateTimeOffset.UtcNow; Busy = true; LastError = ""; UpdateViews();
            try {
                var data = await client.Fetch(); if (Quitting) return;
                Current = data; errors = 0; nextRefresh = DateTimeOffset.UtcNow.AddMinutes(5);
                var fresh = State.Apply(data, DateTimeOffset.UtcNow); PersistState();
                if(fresh.Count>0&&Details!=null)Details.ScrollFirst();
                if (fresh.Count > 0) Notify(fresh.First(), fresh.Count);
            } catch (Exception ex) {
                if (Quitting) return;
                errors++; nextRefresh = DateTimeOffset.UtcNow.AddMinutes(Math.Min(30, 5 * Math.Pow(2, Math.Min(errors - 1, 3))));
                if (Current != null) Current.Cached = true;
                LastError = ex is System.Threading.Tasks.TaskCanceledException ? "连接超时，稍后自动重试" : (ex is System.Net.Http.HttpRequestException ? "连接失败，稍后自动重试" : "数据读取失败，稍后自动重试");
            } finally { Busy = false; if (!Quitting) UpdateViews(); }
        }
        private void Notify(News news, int count)
        {
            if (testing) return;
            tray.BalloonTipTitle = count > 1 ? count + L.T(" 条新的 Codex 重置消息") : L.T(news.Title);
            tray.BalloonTipText = L.T("公告发布 ") + Data.Display(news.At) + " "+Data.Zone(Data.Offset)+L.T("\n点击查看原帖及详情");
            tray.BalloonTipIcon = ToolTipIcon.Info; tray.ShowBalloonTip(15000);
            if (Prefs.Sound) SystemSounds.Exclamation.Play();
            if (alert != null && !alert.IsDisposed) alert.Close();
            if(Details.ShowingStats)Details.ShowStats(false);alert = new AlertWindow(this, news); alert.Show(); Widget.Show();
        }
        private void UpdateViews()
        {
            if (Widget != null) Widget.UpdateState(); if (Details != null) Details.UpdateData();if(previewAlert!=null&&!previewAlert.IsDisposed)previewAlert.Invalidate();if(alert!=null&&!alert.IsDisposed)alert.Invalidate();
            if (tray != null) {
                var old = tray.Icon; tray.Icon = Brand.Icon(State.Unread.Count > 0); if (old != null) old.Dispose();
                tray.Text = State.Unread.Count > 0 ? "Reset Watch · " + State.Unread.Count + L.T(" 条新公告") : L.T("Reset Watch · 暂无未读公告");
            }
        }
        public void Quit() { Quitting = true; if (timer != null) timer.Stop(); PersistState(); SavePreferences(); ExitThread(); }
        protected override void Dispose(bool disposing)
        {
            if (disposing) {
                Quitting = true;
                if (timer != null) timer.Dispose(); if (tray != null) { tray.Visible = false; var icon = tray.Icon; tray.Dispose(); if (icon != null) icon.Dispose(); }
                if(previewAlert!=null)previewAlert.Dispose();if (alert != null) alert.Dispose(); if (Widget != null) Widget.Dispose(); if (Details != null) Details.Dispose();if(spare!=null)spare.Dispose();
                if(Settings!=null)Settings.Dispose();if (Menu != null) Menu.Dispose(); if (showEvent != null) showEvent.Dispose(); client.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
