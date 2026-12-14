using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace ResetWatch
{
    /// <summary>公开数据解析和北京时间格式化。@author GloryScience</summary>
    public static class Data
    {
        public static JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = 4000000 };
        public static Dictionary<string, object> Obj(object value) { return value as Dictionary<string, object> ?? new Dictionary<string, object>(); }
        public static object Get(object value, string key) { object result; return Obj(value).TryGetValue(key, out result) ? result : null; }
        public static string Text(object value) { return value == null ? "" : Convert.ToString(value, CultureInfo.InvariantCulture); }
        public static string Str(object value, string key) { return Text(Get(value, key)); }
        public static bool Yes(object value, string key) { return Get(value, key) is bool && (bool)Get(value, key); }
        public static IEnumerable<object> Items(object value) { return value as object[] ?? (value as ArrayList ?? new ArrayList()).Cast<object>(); }
        public static DateTimeOffset? Time(string value)
        {
            DateTimeOffset time;
            return DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out time) ? time : (DateTimeOffset?)null;
        }
        public static int Offset = 480;
        public static int ValidOffset(int v){return v>=-720&&v<=840&&v%15==0?v:480;}
        public static string Zone(int v){
            int n=Math.Abs(v);
            return (v==480?L.T("北京时间  "):"")+"UTC"+(v==0?"":(v>0?"+":"-")+(n/60)+(n%60==0?"":":"+(n%60).ToString("00")));
        }
        public static string Beijing(string value){return Format(value,480);}
        public static string Display(string value){return Format(value,Offset);}
        static string Format(string value,int minutes)
        {
            var time = Time(value);
            return time.HasValue ? time.Value.ToOffset(TimeSpan.FromMinutes(minutes)).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) : L.T("未提供准确时间");
        }
        public static string Ago(string value)
        {
            var time = Time(value); if (!time.HasValue) return L.T("尚无记录");
            var elapsed = DateTimeOffset.UtcNow - time.Value;
            if (elapsed.TotalSeconds < 0) return L.T("尚未到时间");
            if (elapsed.TotalMinutes < 60) return Math.Max(0, (int)elapsed.TotalMinutes) + L.T(" 分钟前");
            if (elapsed.TotalHours < 24) return (int)elapsed.TotalHours + L.T(" 小时前");
            return elapsed.TotalDays.ToString("0.0", CultureInfo.InvariantCulture) + L.T(" 天前");
        }
        // 按经过时间取整，切换时区不改变相对时间。
        public static string SyncAge(string value,DateTimeOffset now){
            var time=Time(value);
            if(!time.HasValue)return L.T("等待同步");
            var span=now-time.Value;
            if(span.TotalMinutes < -1)return L.T("请检查系统时间");
            if(span.TotalMinutes<1)return L.T("刚刚同步");
            int count=span.TotalHours<1?(int)span.TotalMinutes:span.TotalDays<1?(int)span.TotalHours:(int)span.TotalDays;
            string unit=span.TotalHours<1?" 分钟前":span.TotalDays<1?" 小时前":" 天前";
            if(L.English)return "Synced "+count+(unit==" 天前"&&count==1?" day ago":L.T(unit));
            return count+unit+"同步";
        }
        public static string SafeUrl(string value)
        {
            Uri uri;
            if (!Uri.TryCreate(value, UriKind.Absolute, out uri) || uri.Scheme != "https") return "";
            string host = uri.Host.ToLowerInvariant();
            return new[] { "x.com", "www.x.com", "twitter.com", "tiboreset.com", "codex-reset.com", "www.codex-reset.com" }.Contains(host) ? uri.AbsoluteUri : "";
        }
        public static string Plain(string text)
        {
            return Regex.Replace(Regex.Replace(text ?? "", @"https?://\S+", ""), @"\s+", " ").Trim();
        }
    }

    /// <summary>归一化公告，保留真实来源与时间种类。@author GloryScience</summary>
    public class News
    {
        public string Id = "", Stage = "", Kind = "", Title = "", Summary = "", At = "", Effective = "", Url = "";
        public bool Important, Grant;
        public string Observed="",LinkedId="";
        public string Stamp {get{return string.Join("|",Key,Title,At,Observed,Effective,Summary,Url);}}
        public string Key { get { return Id + ":" + Stage; } }
        public static News From(object item)
        {
            string type = Data.Str(item, "type"), kind = Data.Str(item, "reset_kind");
            bool banked = kind == "banked" || Data.Yes(item, "banked_grant");
            if (type != "reset" && !banked) return null;
            bool confirmed = Data.Yes(item, "confirmed") || Data.Str(item, "observation_result") == "reset_observed";
            bool preview = Data.Yes(item, "preview");
            return new News {
                Id = Data.Str(item, "id"), Stage = banked ? (Data.Str(item, "banked_state") == "available" ? "available" : "banked") : (confirmed ? "confirmed" : "announced"),
                Kind = banked ? "banked" : "global", Title = banked ? "重置额度发放动态" : (confirmed ? "统一重置已确认" : "统一重置公告"),
                Summary = Data.Plain(Data.Str(item, "text").Length > 0 ? Data.Str(item, "text") : Data.Str(item, "summary")),
                At = Data.Str(item, "announced_at"), Effective = Data.Str(item, "effective_at"), Url = Data.SafeUrl(Data.Str(item, "url")),
                Grant=Data.Yes(item,"banked_grant"),Observed=Data.Str(item,"observed_at"),Important = !preview
            };
        }
    }

    /// <summary>网站当前概况及历史公告快照。@author GloryScience</summary>
    public class Snapshot
    {
        public List<News> News = new List<News>();
        public string LastReset = "", Updated = "", PromiseTime = "", PromiseText = "", Error = "", LastSuccess = "";
        public int Odds24 = -1, Odds48 = -1, TotalResets=-1;
        public bool Cached, Stale,Partial,Joint,TimelineReady=true;
        public int Grants,Global24=-1,Global48=-1;
        public string Pace="—";
        public Dictionary<DateTime,int> Calendar(){
            var days=new Dictionary<DateTime,int>();
            foreach(var n in News.Where(x=>x.Important&&(x.Grant||x.Kind=="global"&&x.Stage=="confirmed"))){
                var at=Data.Time(n.Effective)??Data.Time(n.Observed)??Data.Time(n.At);
                if(!at.HasValue)continue;
                var day=at.Value.ToOffset(TimeSpan.FromMinutes(Data.Offset)).Date;
                int flags;days.TryGetValue(day,out flags);days[day]=flags|(n.Grant?2:1);
            }
            return days;
        }
        public string Today(){
            var date=DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromMinutes(Data.Offset)).Date;
            var at=Data.Time(LastReset);
            if((at.HasValue&&at.Value.ToOffset(TimeSpan.FromMinutes(Data.Offset)).Date==date)||Calendar().Any(k=>k.Key==date&&(k.Value&1)!=0))return L.T("今日已重置");
            return Cached||Stale||Partial||!at.HasValue?L.T("今日待核实"):L.T("今日暂无重置");
        }
        static int Percent(object source,string key){
            int v;return int.TryParse(Data.Str(source,key),out v)?Math.Min(100,Math.Max(0,v)):-1;
        }
        // 只合并站点明确给出确认链接的事件，保留观测与发帖两个时刻。
        internal void JoinConfirmation(object alert){
            var url=Data.SafeUrl(Data.Str(alert,"confirmation_url"));
            if(url.Length==0||Data.Str(alert,"state")!="confirmed")return;
            var root=News.Find(n=>n.Id==Data.Str(alert,"id")&&n.Kind=="global");
            if(root==null)return;
            var post=News.Find(n=>n!=root&&n.Url==url&&n.Kind=="global");
            root.Observed=Data.Str(alert,"observed_at").Length>0?Data.Str(alert,"observed_at"):root.Observed;
            if(post!=null){
                root.LinkedId=post.Id;root.At=post.At;root.Summary=post.Summary;
                if(post.Effective.Length>0)root.Effective=post.Effective;
                News.Remove(post);
            }else{
                var at=Data.Str(alert,"confirmed_at");
                if(Data.Time(at).HasValue)root.At=at;
                root.LinkedId=new Uri(url).Segments.Last().Trim('/');
                if(Data.Str(alert,"summary").Length>0)root.Summary=Data.Plain(Data.Str(alert,"summary"));
            }
            root.Url=url;
        }
        public static Snapshot Parse(string forecast, string timeline, string feed)
        {
            var f = Data.Json.DeserializeObject(forecast); var t = Data.Json.DeserializeObject(timeline); var d = Data.Json.DeserializeObject(feed);
            if (Data.Get(f, "probabilities") == null || Data.Get(t, "events") == null) throw new InvalidDataException("网站数据字段发生变化");
            var result = new Snapshot();
            result.LastReset = Data.Str(f, "last_reset_at"); result.Updated = Data.Str(f, "updated_at");
            result.Stale = Data.Yes(d, "stale");
            object outlook = Data.Get(f, "reset_outlook"); object probabilities = Data.Get(outlook, "probabilities") ?? Data.Get(f, "probabilities");
            result.Joint=Data.Str(outlook,"scope")=="global_or_new_banked";
            result.Global24=Percent(Data.Get(f,"probabilities"),"rounded_24h");
            result.Global48=Percent(Data.Get(f,"probabilities"),"rounded_48h");
            double days;
            if(double.TryParse(Data.Str(Data.Get(outlook,"pace"),"days"),NumberStyles.Float,CultureInfo.InvariantCulture,out days)&&days>0)result.Pace=days.ToString("0.0",CultureInfo.InvariantCulture);
            int number;
            if (int.TryParse(Data.Str(probabilities, "rounded_24h"), out number)) result.Odds24 = Math.Max(0, Math.Min(100, number));
            if (int.TryParse(Data.Str(probabilities, "rounded_48h"), out number)) result.Odds48 = Math.Max(0, Math.Min(100, number));
            if (int.TryParse(Data.Str(Data.Get(t, "stats"), "reset"), out number)) result.TotalResets = number;
            foreach (var row in Data.Items(Data.Get(t, "events"))) {
                var news = ResetWatch.News.From(row);
                if (news != null && news.Id.Length > 0 && Data.Time(news.At).HasValue) result.News.Add(news);
            }
            object alert = Data.Get(f, "latest_alert");
            if (alert != null) {
                string state = Data.Str(alert, "state"), kind = Data.Str(alert, "kind"), id = Data.Str(alert, "id");
                if (id.Length > 0 && new[] { "confirmed", "watch", "promised", "announced", "banked", "available" }.Contains(state)) {
                    var matching = result.News.Find(n => n.Id == id);
                    if (state == "confirmed" && matching != null && matching.Kind != "banked") { matching.Stage = "confirmed"; matching.Title = "统一重置已确认"; matching.Important = true; }
                    if (matching != null && new[] { "watch", "promised" }.Contains(state) && matching.Stage != "confirmed") { matching.Stage = state; matching.Title = "新的重置预告"; matching.Important = true; }
                    if (matching == null && (kind == "reset" || kind == "watch" || kind == "banked" || kind == "commitment")) {
                        result.News.Add(new News { Id = id, Stage = state, Kind = kind == "banked" ? "banked" : "global", Title = state == "confirmed" ? "统一重置已确认" : (kind == "banked" ? "重置额度发放动态" : "新的重置预告"),
                            Summary = Data.Plain(Data.Str(alert, "summary")), At = Data.Str(alert, "source_at"), Url = Data.SafeUrl(Data.Str(alert, "url")), Important = true });
                    }
                }
            }
            if(alert!=null)result.JoinConfirmation(alert);
            result.Grants=result.News.Where(n=>n.Grant&&n.Important).Select(n=>n.Id).Distinct().Count();
            object signal = Data.Get(outlook, "display_signal") ?? Data.Get(f, "official_signal") ?? Data.Get(d, "signal");
            if (signal != null) {
                string stage = Data.Str(signal, "state"); if (stage == "") stage = Data.Str(signal, "kind");
                string at = Data.Str(signal, "at"); if (at == "") at = Data.Str(signal, "source_at");
                if (new[] { "watch", "promised", "commitment", "announced", "confirmed", "reset", "banked" }.Contains(stage)) {
                    result.PromiseTime = Data.Str(signal, "reset_at");
                    result.PromiseText = Data.Plain(Data.Str(signal, "summary"));
                    string id = Data.Str(signal, "id");
                    if (id.Length > 0 && !result.News.Any(n => n.Id == id||n.LinkedId==id) && Data.Time(at).HasValue) result.News.Add(new News { Id = id, Stage = stage, Kind = stage == "banked" ? "banked" : "global", Title = stage=="confirmed"?"统一重置已确认":stage=="banked"?"重置额度发放动态":"新的重置预告", At = at, Effective = result.PromiseTime, Summary = result.PromiseText, Url = Data.SafeUrl(Data.Str(signal, "url")), Important = true });
                }
            }
            result.News = result.News.GroupBy(n => n.Key).Select(g => g.First()).OrderByDescending(n => Data.Time(n.At) ?? DateTimeOffset.MinValue).Take(100).ToList();
            return result;
        }
    }

    /// <summary>持久化公告基线、去重和未读状态。@author GloryScience</summary>
    public class WatchState
    {
        public bool Initialized,InitialPartial;
        public string BaselineUtc = "";
        public List<string> Seen = new List<string>();
        public List<News> Unread = new List<News>();
        public Dictionary<string,string> Links=new Dictionary<string,string>();
        public List<News> Visible(Snapshot data){
            var all=data==null?new List<News>():data.News;
            return Unread.Select(u=>all.FirstOrDefault(n=>n.Key==u.Key)??u).Concat(all.Take(12)).GroupBy(n=>n.Key).Select(g=>g.First()).ToList();
        }
        public List<News> Apply(Snapshot data, DateTimeOffset now)
        {
            foreach(var entry in data.News.Where(n=>!string.IsNullOrEmpty(n.LinkedId)&&n.LinkedId!=n.Id))Links[entry.LinkedId]=entry.Id;
            foreach(var pair in Links){
                var main=data.News.Find(n=>n.Id==pair.Value);
                if(main==null){
                    if(Seen.Contains(pair.Value+":confirmed"))data.News.RemoveAll(n=>n.Id==pair.Key);
                    continue;
                }
                var confirmation=data.News.Find(n=>n.Id==pair.Key);
                if(confirmation!=null){
                    if(main.Kind=="global"&&Seen.Contains(main.Id+":confirmed")){main.Stage="confirmed";main.Title="统一重置已确认";}
                    main.Summary=confirmation.Summary;main.Url=confirmation.Url;main.At=confirmation.At;
                    data.News.Remove(confirmation);
                }
                if(Seen.Contains(pair.Key+":announced")||Seen.Contains(pair.Key+":confirmed")){
                    if(!Seen.Contains(main.Key))Seen.Add(main.Key);
                }
                if(Unread.RemoveAll(n=>n.Id==pair.Key)>0&&!Unread.Any(n=>n.Id==main.Id))Unread.Add(main);
            }
            var incoming=data.News.Where(n=>n.Important&&Data.Time(n.At).HasValue).GroupBy(n=>n.Key).Select(g=>g.First()).ToList();
            var fresh = new List<News>();
            if (!Initialized) {
                Initialized=true;BaselineUtc=now.ToString("o");
                InitialPartial=!data.TimelineReady;
            }
            else {
                var fence=(Data.Time(BaselineUtc)??now).AddHours(InitialPartial?0:-24);
                if(data.TimelineReady)InitialPartial=false;
                fresh = incoming.Where(n => !Seen.Contains(n.Key) && !(n.Stage != "confirmed" && Seen.Contains(n.Id + ":confirmed")) && !(n.Stage == "banked" && Seen.Contains(n.Id + ":available")) && (Data.Time(n.At) ?? DateTimeOffset.MinValue) >= fence).ToList();
                foreach (var n in fresh){
                    Unread.RemoveAll(v=>v.Id==n.Id);Unread.Add(n);
                }
                Unread=Unread.Select(u=>incoming.Find(n=>n.Key==u.Key)??u).ToList();
                Unread = Unread.OrderByDescending(n => Data.Time(n.At)).Take(50).ToList();
            }
            foreach (var item in incoming) if (!Seen.Contains(item.Key)) Seen.Add(item.Key);
            if (Seen.Count > 1500) Seen = Seen.Skip(Seen.Count - 1500).ToList();
            return fresh;
        }
    }

    /// <summary>界面偏好与桌面位置。@author GloryScience</summary>
    public class Preferences
    {
        public int Scale=100,Alpha=100;
        public bool Orbit,English,Sunrise;
        public int OffsetMinutes = 480;
        public int Edge;
        public int Theme, X = -1, Y = -1;
        public bool Topmost = true, Sound = true;
    }

    /// <summary>项目目录内原子保存，不涉及账户凭据。@author GloryScience</summary>
    public class Store
    {
        public readonly string Root;
        public Store(string root) { Root = root; Directory.CreateDirectory(root); }
        public T Load<T>(string name) where T : class, new()
        {
            try { var path = Path.Combine(Root, name); return File.Exists(path) ? Data.Json.Deserialize<T>(File.ReadAllText(path, Encoding.UTF8)) ?? new T() : new T(); }
            catch (Exception) { return new T(); }
        }
        public void Save(string name, object data)
        {
            string path = Path.Combine(Root, name), temp = path + ".tmp";
            File.WriteAllText(temp, Data.Json.Serialize(data), new UTF8Encoding(false));
            if (File.Exists(path)) File.Replace(temp, path, null); else File.Move(temp, path);
        }
    }

    /// <summary>公共接口客户端，限频、缓存及错误恢复。@author GloryScience</summary>
    public class PublicClient : IDisposable
    {
        private readonly HttpClient http;
        private readonly Store store;
        private readonly Dictionary<string, DateTimeOffset> attempts = new Dictionary<string, DateTimeOffset>();
        public PublicClient(Store storage, HttpMessageHandler handler = null)
        {
            store = storage;
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            http = new HttpClient(handler ?? new HttpClientHandler { AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate, UseCookies = false });
            http.Timeout = TimeSpan.FromSeconds(20); http.MaxResponseContentBufferSize = 3000000;
            http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "ResetWatch/1.0 (Windows desktop; data source: codex-reset.com)");
            http.DefaultRequestHeaders.TryAddWithoutValidation("Accept", "application/json");
        }
        private async Task<string> Read(string endpoint)
        {
            DateTimeOffset previous;
            if (attempts.TryGetValue(endpoint, out previous) && DateTimeOffset.UtcNow - previous < TimeSpan.FromMinutes(1)) throw new InvalidOperationException("刚检查过，请稍后再试");
            attempts[endpoint] = DateTimeOffset.UtcNow;
            using (var response = await http.GetAsync("https://codex-reset.com/api/" + endpoint)) {
                if ((int)response.StatusCode == 429) throw new HttpRequestException("网站请求限流，稍后自动重试");
                response.EnsureSuccessStatusCode();
                return await response.Content.ReadAsStringAsync();
            }
        }
        // 各来源独立校验，单个端点超时不丢弃其他来源的新公告。
        private async Task<string> ReadValid(string endpoint){
            try{
                string payload=await Read(endpoint);object obj;
                try{obj=Data.Json.DeserializeObject(payload);}catch(InvalidOperationException){return null;}
                if(endpoint=="forecast"&&!(Data.Get(obj,"probabilities") is Dictionary<string,object>))return null;
                if(endpoint=="timeline"&&!(Data.Get(obj,"events") is object[]))return null;
                if(endpoint=="feed"&&Data.Get(obj,"stale")==null&&Data.Get(obj,"signal")==null)return null;
                return payload;
            }catch(InvalidOperationException){throw;}
            catch(HttpRequestException){return null;}catch(OperationCanceledException){return null;}
            catch(ArgumentException){return null;}catch(InvalidDataException){return null;}
        }
        public async Task<Snapshot> Fetch(){
            var keys=new[]{"forecast","timeline","feed"};
            var responses=await Task.WhenAll(keys.Select(ReadValid));
            if(responses.All(x=>x==null))throw new HttpRequestException("所有来源均暂不可用");
            var cache=store.Load<Dictionary<string,string>>("cache.json");
            var fallback=new[]{"{\"probabilities\":{}}","{\"events\":[]}","{\"stale\":true}"};
            for(int i=0;i<keys.Length;i++){
                if(responses[i]!=null)cache[keys[i]]=responses[i];
                else if(!cache.ContainsKey(keys[i]))cache[keys[i]]=fallback[i];
            }
            var result=Snapshot.Parse(cache["forecast"],cache["timeline"],cache["feed"]);
            result.Partial=responses.Any(x=>x==null);
            result.TimelineReady=responses[1]!=null;
            result.LastSuccess=DateTimeOffset.UtcNow.ToString("o");
            cache["success"]=result.LastSuccess;cache["partial"]=result.Partial?"1":"0";
            store.Save("cache.json",cache);
            return result;
        }
        public Snapshot Cached()
        {
            try {
                var cache = store.Load<Dictionary<string, string>>("cache.json");
                if (!cache.ContainsKey("forecast")) return null;
                var result = Snapshot.Parse(cache["forecast"], cache["timeline"], cache["feed"]);
                result.Partial=cache.ContainsKey("partial")&&cache["partial"]=="1";result.Cached = true; result.LastSuccess = cache["success"]; return result;
            } catch { return null; }
        }
        public void Dispose() { http.Dispose(); }
    }
}
