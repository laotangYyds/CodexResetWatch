using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace ResetWatch
{
    /// <summary>时间、公告状态与恢复去重的针对性测试。@author GloryScience</summary>
    public static class Tests
    {
        private static int passed;
        private static void Check(bool condition, string message) { if (!condition) throw new Exception(message); passed++; }
        private static News Item(string id, string stage, DateTimeOffset time) { return new News { Id = id, Stage = stage, At = time.ToString("o"), Important = true }; }
        public static int Main(string[] args)
        {
            try {
                Check(Data.Beijing("2026-12-12T04:00:02Z") == "2026-12-12 12:00", "北京时间转换");
                Check(Data.Beijing("2026-12-12T20:30:00Z") == "2026-12-13 04:30", "北京时间跨日");
                Check(Data.Beijing("2026-12-11T20:00:00-08:00") == "2026-12-12 12:00", "PST 输入转换");
                Check(Data.Beijing("bad") == "未提供准确时间", "缺失时间不能推算");
                Check(Data.SafeUrl("https://x.com/thsottiaux/status/123").Length > 0, "原帖允许");
                Check(Data.SafeUrl("https://x.com.evil.example/a") == "", "域名不可冒充");
                Check(Data.SafeUrl("file:///c:/windows/notepad.exe") == "" && Data.SafeUrl("javascript:alert(1)") == "", "禁止可执行链接");
                Check(Data.Json.Deserialize<Preferences>("{\"Theme\":2}").OffsetMinutes==480,"旧设置默认北京");
                var clock=DateTimeOffset.UtcNow;
                Check(Data.SyncAge(clock.AddSeconds(-59).ToString("o"),clock)=="刚刚同步","未满一分钟");
                Check(Data.SyncAge(clock.AddMinutes(-1).ToString("o"),clock)=="1 分钟前同步","分钟边界");
                Check(Data.SyncAge(clock.AddHours(-1).ToString("o"),clock)=="1 小时前同步","小时边界");
                Check(Data.SyncAge("bad",clock)=="等待同步","缺少时间");
                Check(Data.SyncAge(clock.AddHours(2).ToString("o"),clock)=="请检查系统时间","错误时钟");
                L.English=true;
                Check(Data.SyncAge(clock.ToString("o"),clock)=="Just synced","英文即时同步");
                Check(Data.SyncAge(clock.AddDays(-1).ToString("o"),clock)=="Synced 1 day ago","英文一天");
                L.English=false;
                Data.Offset=-480;
                Check(Data.Display("2026-12-12T04:00:02Z")=="2026-12-11 20:00","负时区跨日");
                Data.Offset=345;
                Check(Data.Display("2026-12-12T04:00:02Z")=="2026-12-12 09:45"&&Data.Zone(345)=="UTC+5:45","非整点时区");
                Data.Offset=0;
                Check(Data.Display("2026-12-12T04:00:02Z")=="2026-12-12 04:00","零时区");
                Data.Offset=Data.ValidOffset(900);
                Check(Data.Offset==480,"无效配置回退");
                var now = DateTimeOffset.Parse("2026-12-14T06:00:00Z");
                var state = new WatchState(); var snapshot = new Snapshot(); snapshot.News.Add(Item("old", "announced", now.AddDays(-2)));
                Check(state.Apply(snapshot, now).Count == 0 && state.Initialized, "首次建立基线不提醒");
                Check(state.Apply(snapshot, now).Count == 0, "重复抓取不提醒");
                snapshot.News.Add(Item("new", "announced", now));
                Check(state.Apply(snapshot, now).Count == 1 && state.Unread.Count == 1, "新增公告提醒");
                var disk = new Store(args.Length > 0 ? args[0] : ".work/tests"); disk.Save("state.json", state);
                var restored = disk.Load<WatchState>("state.json");
                Check(restored.Apply(snapshot, now).Count == 0 && restored.Unread.Count == 1, "重启后不重复且未读保留");
                snapshot.News.RemoveAll(n => n.Id == "new"); snapshot.News.Add(Item("new", "confirmed", now));
                Check(restored.Apply(snapshot, now).Count == 1, "预告变确认提醒");
                snapshot.News.RemoveAll(n => n.Id == "new"); snapshot.News.Add(Item("new", "announced", now));
                Check(restored.Apply(snapshot, now).Count == 0, "上游阶段回退不提醒");
                snapshot.News.Add(Item("backfill", "confirmed", now.AddDays(-20)));
                Check(restored.Apply(snapshot, now).Count == 0, "历史补录不冒充新公告");
                var ordinary = Item("hint", "hint", now); ordinary.Important = false; snapshot.News.Add(ordinary);
                Check(restored.Apply(snapshot, now).Count == 0, "普通暗示不强提醒");
                snapshot.News.Add(Item("offline-new", "confirmed", now.AddDays(2)));
                Check(restored.Apply(snapshot, now.AddDays(2)).Count == 1, "关闭期间的新公告恢复提醒");
                string fixture = Path.GetFullPath(Path.Combine(args[0], ".."));
                var real = Snapshot.Parse(File.ReadAllText(Path.Combine(fixture, "forecast.json")), File.ReadAllText(Path.Combine(fixture, "timeline.json")), File.ReadAllText(Path.Combine(fixture, "feed.json")));
                Check(real.News.Count > 20 && real.Odds24 >= 0 && real.LastReset.Length > 0, "真实公开接口解析");
                Check(real.News.All(n => Data.Time(n.At).HasValue), "历史公告时间有效");
                Check(real.News.Any(n => n.Kind == "banked") && real.News.Any(n => n.Kind == "global"), "区分重置与额度发放");
                Check(real.News.Where(n => n.Kind == "banked").All(n => n.Title.Contains("额度")), "额度发放不冒充统一重置");
                bool rejected = false; try { Snapshot.Parse("{}", "{}", "{}"); } catch (InvalidDataException) { rejected = true; }
                Check(rejected, "接口结构变化停止覆盖缓存");
                var handler = new FixtureHandler(fixture);
                var cacheStore = new Store(Path.Combine(args[0], "cache"));
                using (var client = new PublicClient(cacheStore, handler)) {
                    var fetched = client.Fetch().GetAwaiter().GetResult();
                    Check(fetched.LastSuccess.Length > 0 && handler.Calls == 3, "异步客户端读取三个公开接口");
                    var cached = client.Cached();
                    Check(cached.Cached && cached.News.Count == fetched.News.Count && cached.LastSuccess == fetched.LastSuccess, "离线缓存保留内容与成功时间");
                    bool limited = false;
                    try { client.Fetch().GetAwaiter().GetResult(); } catch (InvalidOperationException) { limited = true; }
                    Check(limited && handler.Calls == 3, "一分钟内不重复请求接口");
                }
                using (var failed = new PublicClient(cacheStore, new FailureHandler())) {
                    bool error = false;
                    try { failed.Fetch().GetAwaiter().GetResult(); } catch (HttpRequestException) { error = true; }
                    Check(error && failed.Cached().News.Count == real.News.Count, "断网不覆盖有效缓存");
                }
                Check(real.Joint&&real.Global24>=0&&real.Pace!="—","分离概率口径与站点间隔");
                Check(real.TotalResets==64&&real.Grants==16,"累计统计");
                var merged=real.News.First(n=>n.Id=="2131494304573215049");
                Check(merged.LinkedId=="2131602423676641488"&&!real.News.Any(n=>n.Id==merged.LinkedId)&&merged.Url.EndsWith(merged.LinkedId),"确认帖合并且保留来源");
                Check(merged.Observed.Length>0&&merged.At!=merged.Observed,"观测和发布分开");
                var calendar=real.Calendar();
                Check(calendar[new DateTime(2026,12,12)]==1&&calendar.Values.Any(x=>(x&2)!=0),"热力图事件类型");
                var prior=new WatchState{Initialized=true,BaselineUtc=merged.At};
                prior.Seen.Add(merged.LinkedId+":announced");
                Check(!prior.Apply(real,now).Any(n=>n.Id==merged.Id),"老版本已提醒的记录不重播");
                var many=new WatchState();
                many.Unread.AddRange(real.News.Take(25));
                Check(many.Visible(real).Count==25,"超过十二条未读可访问");
                var corrected=Item("correction","confirmed",now);var stamp=corrected.Stamp;corrected.Effective=now.ToString("o");
                Check(stamp!=corrected.Stamp,"生效时间修正会刷新");
                foreach(string key in new[]{"forecast","feed","timeline"}){
                    using(var degraded=new PublicClient(cacheStore,new FixtureHandler(fixture){Broken=key})){
                        var partial=degraded.Fetch().GetAwaiter().GetResult();
                        Check(partial.Partial&&partial.News.Count>10&&partial.Odds24>=0,"单接口失败保留有效数据 "+key);
                    }
                }
                Console.WriteLine("PASS " + passed + " targeted assertions"); return 0;
            } catch (Exception ex) { Console.WriteLine("FAIL: " + ex); return 1; }
        }
    }

    /// <summary>使用真实公开响应的隔离传输夹具。@author GloryScience</summary>
    public class FixtureHandler : HttpMessageHandler
    {
        private readonly string root;
        public int Calls; public string Broken;
        public FixtureHandler(string path) { root = path; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Calls++;
            if (request.RequestUri.Host != "codex-reset.com") throw new Exception("请求域名异常");
            string name = request.RequestUri.Segments.Last();if(name==Broken)throw new HttpRequestException("单个接口离线");
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(File.ReadAllText(Path.Combine(root, name + ".json"))) });
        }
    }

    /// <summary>断网响应夹具，避免影响本机网络。@author GloryScience</summary>
    public class FailureHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token) { throw new HttpRequestException("测试离线"); }
    }
}
