import Foundation

// 公共接口快照与事件归一化。@author GloryScience
struct ResetEvent: Codable, Identifiable, Sendable {
    var id: String
    var stage: String
    var summary: String
    var at: String
    var effective: String
    var observed: String
    var link: String
    var banked: Bool
    var grant: Bool
    var preview: Bool
    var linkedID = ""
    var key: String { id + ":" + stage }
    func title(_ english: Bool) -> String {
        if banked { return english ? "Banked reset" : "重置额度发放" }
        if stage == "confirmed" { return english ? "Global reset confirmed" : "统一重置已确认" }
        if stage == "watch" || stage == "promised" { return english ? "Reset expected" : "新的重置预告" }
        return english ? "Reset announced" : "统一重置公告"
    }
}

func string(_ d: [String: Any], _ key: String) -> String { d[key] as? String ?? "" }
func object(_ d: [String: Any], _ key: String) -> [String: Any] { d[key] as? [String: Any] ?? [:] }
// 日期格式器与解析结果按工作线程复用，避免排序和绘图反复创建格式器。@author GloryScience
final class TimestampParser: NSObject {
    let precise=ISO8601DateFormatter()
    let regular=ISO8601DateFormatter()
    let day=DateFormatter()
    let cache=NSCache<NSString,NSDate>()
    override init() {
        super.init()
        precise.formatOptions=[.withInternetDateTime,.withFractionalSeconds]
        regular.formatOptions=[.withInternetDateTime]
        day.locale=Locale(identifier:"en_US_POSIX")
        day.timeZone=TimeZone(secondsFromGMT:0)
        day.dateFormat="yyyy-MM-dd"
        cache.countLimit=2048
    }
    func parse(_ text:String) -> Date? {
        if let d=cache.object(forKey:text as NSString) { return d as Date }
        guard let result=precise.date(from:text) ?? regular.date(from:text) ?? day.date(from:text) else { return nil }
        cache.setObject(result as NSDate,forKey:text as NSString)
        return result
    }
}
func date(_ text: String) -> Date? {
    if text.isEmpty { return nil }
    let key="ResetWatch.TimestampParser"
    let parser:TimestampParser
    if let existing=Thread.current.threadDictionary[key] as? TimestampParser { parser=existing }
    else { parser=TimestampParser();Thread.current.threadDictionary[key]=parser }
    return parser.parse(text)
}

// 同步阶段的 CPU 工作交给通用执行器，不继承界面的 MainActor。
func parseSnapshotOffMain(_ f:Data,_ t:Data,_ d:Data) async throws -> Snapshot {
    try await Task.detached(priority:.utility) { try Snapshot.parse(f,t,d) }.value
}

// 连接等待与资源传输均设定边界，三个接口并行处理。@author GloryScience
private let publicSession:URLSession = {
    let config=URLSessionConfiguration.ephemeral
    config.timeoutIntervalForRequest=15
    config.timeoutIntervalForResource=25
    config.waitsForConnectivity=false
    config.httpMaximumConnectionsPerHost=3
    return URLSession(configuration:config)
}()
func fetchPublicData() async -> [String:Data] {
    await withTaskGroup(of:(String,Data?).self) { group in
        for name in ["forecast","timeline","feed"] {
            group.addTask {
                var request=URLRequest(url:URL(string:"https://codex-reset.com/api/"+name)!)
                request.setValue("ResetWatch/1.0.0 (macOS; https://github.com/laotangYyds/CodexResetWatch)",forHTTPHeaderField:"User-Agent")
                do {
                    let (data,response)=try await publicSession.data(for:request)
                    guard (response as? HTTPURLResponse)?.statusCode==200 else { return (name,nil) }
                    let valid=await Task.detached(priority:.utility) { (try? JSONSerialization.jsonObject(with:data)) is [String:Any] }.value
                    return (name,valid ? data : nil)
                } catch { return (name,nil) }
            }
        }
        var result=[String:Data]()
        for await (key,data) in group { if let data=data { result[key]=data } }
        return result
    }
}
func safeURL(_ text: String) -> URL? {
    guard let u = URL(string: text), u.scheme == "https",
          ["x.com", "www.x.com", "twitter.com", "tiboreset.com", "codex-reset.com", "www.codex-reset.com"].contains(u.host ?? "") else { return nil }
    return u
}
func plain(_ s: String) -> String {
    s.replacingOccurrences(of: "https?://\\S+", with: "", options: .regularExpression)
        .replacingOccurrences(of: "\\s+", with: " ", options: .regularExpression).trimmingCharacters(in: .whitespacesAndNewlines)
}

struct Snapshot: Codable, Sendable {
    var events: [ResetEvent]
    var last: String
    var odds24: Int
    var odds48: Int
    var global24: Int
    var total: Int
    var grants: Int
    var pace: String
    var combined: Bool
    var stale: Bool
    var synced: Date
    var updated: String
    static func parse(_ forecast: Data, _ timeline: Data, _ feed: Data) throws -> Snapshot {
        guard let f = try JSONSerialization.jsonObject(with: forecast) as? [String: Any],
              let t = try JSONSerialization.jsonObject(with: timeline) as? [String: Any],
              let d = try JSONSerialization.jsonObject(with: feed) as? [String: Any],
              let rows = t["events"] as? [[String: Any]], f["probabilities"] != nil else {
            throw NSError(domain: "ResetWatch", code: 1, userInfo: [NSLocalizedDescriptionKey: "Data format changed"])
        }
        var events = rows.compactMap { row -> ResetEvent? in
            guard ["reset", "banked"].contains(string(row, "type")) || ["reset", "banked"].contains(string(row, "group")),
                  !string(row, "id").isEmpty, date(string(row, "announced_at")) != nil else { return nil }
            let banked = string(row, "type") == "banked" || string(row, "group") == "banked"
            return ResetEvent(id: string(row, "id"), stage: banked ? "banked" : row["confirmed"] as? Bool == true ? "confirmed" : "announced",
                              summary: plain(string(row, "summary")), at: string(row, "announced_at"),
                              effective: string(row, "effective_at"), observed: string(row, "observed_at"), link: string(row, "url"),
                              banked: banked, grant: row["banked_grant"] as? Bool == true, preview: row["preview"] as? Bool == true)
        }
        let alert = object(f, "latest_alert")
        let id = string(alert, "id"), state = string(alert, "state")
        if ["confirmed", "watch", "promised", "announced", "banked", "available"].contains(state), !id.isEmpty {
            if let i = events.firstIndex(where: { $0.id == id }) {
                if !events[i].banked { events[i].stage = state }
            } else if date(string(alert, "source_at")) != nil {
                events.append(ResetEvent(id: id, stage: state, summary: plain(string(alert, "summary")),
                    at: string(alert, "source_at"), effective: "", observed: string(alert, "observed_at"),
                    link: string(alert, "url"), banked: string(alert, "kind") == "banked", grant: false, preview: false))
            }
        }
        let confirmation = string(alert, "confirmation_url")
        if state == "confirmed", safeURL(confirmation) != nil, let i = events.firstIndex(where: { $0.id == id && !$0.banked }) {
            if let post = events.first(where: { $0.link == confirmation && $0.id != id }) {
                events[i].at = post.at
                events[i].summary = post.summary
                events[i].effective = post.effective
            } else if date(string(alert, "confirmed_at")) != nil { events[i].at = string(alert, "confirmed_at") }
            events[i].linkedID = URL(string: confirmation)?.lastPathComponent ?? ""
            events[i].link = confirmation
            if !string(alert, "observed_at").isEmpty { events[i].observed = string(alert, "observed_at") }
            events.removeAll { $0.id != id && $0.link == confirmation }
        }
        let outlook = object(f, "reset_outlook")
        let p = object(outlook, "probabilities").isEmpty ? object(f, "probabilities") : object(outlook, "probabilities")
        func number(_ x: [String: Any], _ key: String) -> Int { (x[key] as? NSNumber)?.intValue ?? -1 }
        let pace = object(outlook, "pace")["days"] as? Double
        var seen = Set<String>()
        events = events.filter { seen.insert($0.key).inserted }.sorted { (date($0.at) ?? .distantPast) > (date($1.at) ?? .distantPast) }
        return Snapshot(events: Array(events.prefix(100)), last: string(f, "last_reset_at"),
                        odds24: number(p, "rounded_24h"), odds48: number(p, "rounded_48h"),
                        global24: number(object(f, "probabilities"), "rounded_24h"),
                        total: number(object(t, "stats"), "reset"), grants: events.filter { $0.grant && !$0.preview }.count,
                        pace: pace.map { String(format: "%.1f", $0) } ?? "—",
                        combined: string(outlook, "scope") == "global_or_new_banked",
                        stale: d["stale"] as? Bool == true, synced: Date(), updated: string(f, "updated_at"))
    }
}

// 未读记录独立持久化，关闭通知不清空记录。@author GloryScience
struct Ledger: Codable {
    var baseline: Date?
    var seen = Set<String>()
    var unread = [ResetEvent]()
    mutating func apply(_ snapshot: Snapshot) -> [ResetEvent] {
        let old = seen
        let first = baseline == nil
        if first { baseline = Date() }
        var fresh = [ResetEvent]()
        for e in snapshot.events where !e.preview {
            if !first, !old.contains(e.key), (date(e.at) ?? .distantPast) >= baseline!.addingTimeInterval(-86400),
               !old.contains(e.linkedID + ":" + e.stage) {
                fresh.append(e)
            }
            seen.insert(e.key)
        }
        for e in fresh {
            unread.removeAll { $0.id == e.id || $0.id == e.linkedID || $0.linkedID == e.id }
            unread.insert(e, at: 0)
        }
        unread = Array(unread.prefix(50))
        return fresh
    }
}
