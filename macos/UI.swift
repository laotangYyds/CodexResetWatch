import AppKit
import SwiftUI

// 刷新反馈独立计时，短请求和限流点击也能看见旋转。@author GloryScience
@MainActor final class RefreshFeedback: ObservableObject {
    @Published var angle = 0.0
    @Published var running = false
    private var until = 0.0
    private var requesting = false
    private var timer: Timer?
    var visible = true {
        didSet { if visible != oldValue { update() } }
    }
    func pulse() {
        until = ProcessInfo.processInfo.systemUptime + 0.8
        update()
    }
    func request(_ value: Bool) {
        requesting = value
        update()
    }
    private func update() {
        running = requesting || ProcessInfo.processInfo.systemUptime < until
        if !running || !visible {
            timer?.invalidate()
            timer = nil
            if !running { angle = 0 }
            return
        }
        guard timer == nil else { return }
        let next = Timer(timeInterval: 1.0 / 30.0, repeats: true) { [weak self] _ in
            MainActor.assumeIsolated {
                guard let self = self else { return }
                if !self.requesting && ProcessInfo.processInfo.systemUptime >= self.until {
                    self.update()
                } else { self.angle += 18 }
            }
        }
        timer = next
        RunLoop.main.add(next, forMode: .common)
    }
}

// 保持刷新箭头本身旋转，按钮在请求中仍能响应点击反馈。@author GloryScience
struct RefreshControl: View {
    @ObservedObject var model: Model
    @ObservedObject var feedback: RefreshFeedback
    var body: some View {
        Button { model.refresh() } label: {
            Image(systemName: "arrow.clockwise")
                .font(.system(size: 22, weight: .medium))
                .rotationEffect(.degrees(feedback.angle))
                .animation(feedback.running ? .linear(duration: 1.0 / 30.0) : nil, value: feedback.angle)
                .frame(width: 26, height: 26)
        }
        .buttonStyle(.plain)
        .foregroundColor(feedback.running ? Theme(model.theme).accent : Theme(model.theme).ink)
        .help(model.t(model.busy ? "正在刷新" : "刷新", model.busy ? "Refreshing" : "Refresh"))
        .accessibilityLabel(model.t("刷新", "Refresh"))
    }
}

// 主线程状态与公开数据同步。@author GloryScience
@MainActor final class Model: ObservableObject {
    @Published var snapshot: Snapshot? { didSet { rebuildCalendar() } }
    @Published private(set) var dayEvents = [Date: Int]()
    private(set) var calendarRebuilds = 0
    @Published var ledger = Ledger()
    @Published var english = UserDefaults.standard.bool(forKey: "english")
    @Published var theme = UserDefaults.standard.integer(forKey: "theme")
    @Published var offset = UserDefaults.standard.object(forKey: "offset") as? Int ?? 480 { didSet { rebuildCalendar() } }
    @Published var trends = false
    @Published var busy = false { didSet { feedback.request(busy) } }
    let feedback = RefreshFeedback()
    @Published var cached = false
    @Published var partial = false
    @Published var error = ""
    @Published var now = Date()
    var notify: ((ResetEvent) -> Void)?
    var changed: (() -> Void)?
    var lastAttempt = Date.distantPast
    var nextRefresh = Date.distantPast
    let folder: URL
    init() {
        folder = FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0].appendingPathComponent("ResetWatch", isDirectory: true)
        try? FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
        if let data = try? Data(contentsOf: folder.appendingPathComponent("snapshot.json")) {
            snapshot = try? JSONDecoder().decode(Snapshot.self, from: data)
            cached = snapshot != nil
        }
        if let data = try? Data(contentsOf: folder.appendingPathComponent("ledger.json")),
           let saved = try? JSONDecoder().decode(Ledger.self, from: data) { ledger = saved }
        rebuildCalendar()
    }
    // 日历只在数据或时区变化时归一化，绘图阶段按日期直接查表。
    func rebuildCalendar() {
        calendarRebuilds += 1
        var calendar=Calendar(identifier:.gregorian)
        calendar.timeZone=TimeZone(secondsFromGMT:offset*60) ?? TimeZone(secondsFromGMT:0)!
        var values=[Date:Int]()
        for e in snapshot?.events ?? [] where !e.preview {
            if let stamp=date(!e.effective.isEmpty ? e.effective : !e.observed.isEmpty ? e.observed : e.at) {
                let day=calendar.startOfDay(for:stamp)
                values[day,default:0] |= e.banked ? 2 : 1
            }
        }
        dayEvents=values
    }
    func t(_ cn: String, _ en: String) -> String { english ? en : cn }
    func savePreferences() {
        UserDefaults.standard.set(english, forKey: "english")
        UserDefaults.standard.set(theme, forKey: "theme")
        UserDefaults.standard.set(offset, forKey: "offset")
        changed?()
    }
    func write<T: Encodable>(_ value: T, _ name: String) {
        do { try JSONEncoder().encode(value).write(to: folder.appendingPathComponent(name), options: .atomic) }
        catch { self.error = t("设置未保存", "Could not save local data") }
    }
    func readAll() {
        ledger.unread.removeAll()
        write(ledger, "ledger.json")
        changed?()
    }
    func format(_ value: String, short: Bool = false) -> String {
        guard let d = date(value) else { return t("时间未公布", "Time not provided") }
        let f = DateFormatter()
        f.locale = Locale(identifier: english ? "en_US_POSIX" : "zh_CN")
        f.timeZone = TimeZone(secondsFromGMT: offset * 60)
        f.dateFormat = short ? "MM/dd HH:mm" : "yyyy-MM-dd HH:mm"
        return f.string(from: d)
    }
    var zone: String {
        let n = abs(offset)
        return (offset == 480 ? t("北京时间 ", "Beijing ") : "") + "UTC" + (offset == 0 ? "" : (offset > 0 ? "+" : "−") + String(n / 60) + (n % 60 == 0 ? "" : String(format: ":%02d", n % 60)))
    }
    var age: String {
        if !error.isEmpty { return error }
        guard let s = snapshot else { return t("正在同步", "Syncing") }
        if cached { return t("缓存 ", "Cached ") + format(ISO8601DateFormatter().string(from: s.synced), short: true) }
        if partial { return t("部分同步", "Partial sync") }
        if s.stale { return t("同步延迟", "Stale data") }
        let seconds = max(0, now.timeIntervalSince(s.synced))
        if seconds < 60 { return t("刚刚同步", "Just synced") }
        let minutes = Int(seconds / 60)
        return minutes < 60 ? t("\(minutes) 分钟前同步", "Synced \(minutes) min ago") : t("\(minutes / 60) 小时前同步", "Synced \(minutes / 60) hr ago")
    }
    var events: [ResetEvent] {
        var result = ledger.unread
        for e in snapshot?.events.prefix(12) ?? [] {
            if !result.contains(where: { $0.id == e.id || $0.linkedID == e.id || $0.id == e.linkedID }) { result.append(e) }
        }
        return result
    }
    func refresh(manual: Bool = true) {
        if manual { feedback.pulse() }
        guard !busy else { return }
        guard Date().timeIntervalSince(lastAttempt) >= 60 else { error = t("请一分钟后再试", "Retry in one minute"); return }
        lastAttempt = Date()
        busy = true
        error = ""
        Task {
            defer { busy = false; changed?() }
            var raw = [String: Data]()
            for name in ["forecast", "timeline", "feed"] {
                var request = URLRequest(url: URL(string: "https://codex-reset.com/api/" + name)!)
                request.timeoutInterval = 20
                request.setValue("ResetWatch/1.0.0 (macOS; https://github.com/laotangYyds/CodexResetWatch)", forHTTPHeaderField: "User-Agent")
                do {
                    let (data, response) = try await URLSession.shared.data(for: request)
                    guard (response as? HTTPURLResponse)?.statusCode == 200,
                          (try JSONSerialization.jsonObject(with: data)) is [String: Any] else { throw URLError(.badServerResponse) }
                    raw[name] = data
                } catch { }
            }
            partial = raw.count != 3
            let received = raw
            for name in ["forecast", "timeline", "feed"] where raw[name] == nil {
                raw[name] = try? Data(contentsOf: folder.appendingPathComponent(name + ".json"))
            }
            do {
                guard !received.isEmpty, let f = raw["forecast"], let t = raw["timeline"], let d = raw["feed"] else { throw URLError(.notConnectedToInternet) }
                let s = try Snapshot.parse(f, t, d)
                snapshot = s
                cached = false
                let new = ledger.apply(s)
                write(s, "snapshot.json")
                write(ledger, "ledger.json")
                for (key, data) in received { try? data.write(to: folder.appendingPathComponent(key + ".json"), options: .atomic) }
                if let e = new.first { notify?(e) }
            } catch {
                cached = snapshot != nil
                self.error = t("连接失败，稍后重试", "Offline · retrying")
            }
            nextRefresh = Date().addingTimeInterval(300)
        }
    }
}

// 语义主题颜色，三个布局共享内容与状态。@author GloryScience
struct Theme {
    var bg: Color
    var card: Color
    var ink: Color
    var muted: Color
    var accent: Color
    var line: Color
    static func color(_ hex: Int) -> Color { Color(nsColor: ns(hex)) }
    static func ns(_ h: Int) -> NSColor { NSColor(srgbRed: CGFloat(h >> 16 & 255) / 255, green: CGFloat(h >> 8 & 255) / 255, blue: CGFloat(h & 255) / 255, alpha: 1) }
    init(_ n: Int) {
        let a = n == 1 ? [0x161822,0x222532,0xf6f7ff,0xb2b8ce,0xb7a3ff,0x36394c] :
                n == 2 ? [0xe6f4ef,0xffffff,0x103c35,0x446962,0x007564,0xc6e3d9] :
                [0xffffff,0xf8f9fb,0x151d30,0x58667e,0x0765b4,0xe3e7ef]
        bg=Self.color(a[0]);card=Self.color(a[1]);ink=Self.color(a[2]);muted=Self.color(a[3]);accent=Self.color(a[4]);line=Self.color(a[5])
    }
}
func logo() -> NSImage {
    if let u = Bundle.main.url(forResource: "logo", withExtension: "png"), let image = NSImage(contentsOf: u) { return image }
    return NSImage(systemSymbolName: "terminal.fill", accessibilityDescription: "Reset Watch")!
}

struct PanelContent: View {
    @ObservedObject var m: Model
    var settings: () -> Void
    var close: () -> Void
    var p: Theme { Theme(m.theme) }
    func label(_ cn: String, _ en: String) -> String { m.t(cn, en) }
    var body: some View {
        VStack(spacing: 16) {
            HStack(spacing: 12) {
                Image(nsImage: logo()).resizable().frame(width: 38, height: 38)
                Text("Codex").font(.title2.bold())
                Text(label("重置", "Reset")).foregroundColor(p.muted)
                Spacer(minLength: 8)
                ForEach(0..<3) { i in
                    Button(m.english ? ["Light","Night","Mint"][i] : ["云白","星夜","青岚"][i]) {
                        m.theme=i;m.savePreferences()
                    }.buttonStyle(.plain).padding(.horizontal, 10).padding(.vertical, 7)
                        .background(m.theme==i ? p.accent : p.card).foregroundColor(m.theme==i ? p.bg : p.ink).cornerRadius(10)
                }
                Button(action: close) { Image(systemName: "xmark").frame(width: 26,height: 28) }.buttonStyle(.plain).help(label("收起", "Collapse"))
            }
            if m.trends { calendar }
            else if m.theme == 1 {
                HStack(alignment: .top, spacing: 18) {
                    VStack(spacing: 22) { gauge; odds48; Divider(); lastReset }.padding(18).frame(width: 170).frame(maxHeight: .infinity).background(p.card).cornerRadius(22)
                    announcements
                }
            } else {
                if m.theme == 2 {
                    HStack(alignment: .center) { lastReset;Spacer();VStack(spacing: 14) { odds24;odds48 }.frame(width: 190) }
                } else {
                    HStack { lastReset;Spacer();gauge.frame(width: 128) }.padding(18).background(p.card).cornerRadius(22)
                }
                announcements
            }
            Divider().background(p.line)
            HStack(spacing: 24) {
                tool("house.fill", label("近期公告", "Recent alerts"), selected: !m.trends) { m.trends=false }
                tool("chart.bar.fill", label("重置趋势", "Trends"), selected: m.trends) { m.trends=true }
                tool("clock.arrow.circlepath", label("网站历史", "Website history"), color: .orange) { open("https://tiboreset.com/tracker") }
                tool("checkmark.bubble", label("全部已读", "Mark all as read"), color: .green) { m.readAll() }
                tool("globe", label("切换语言", "Switch language"), color: .purple) { m.english.toggle();m.savePreferences() }
                Spacer()
                RefreshControl(model: m, feedback: m.feedback)
                tool("gearshape.fill", label("设置", "Settings"), action: settings)
            }
            HStack {
                Circle().fill(m.error.isEmpty ? (m.cached || m.partial || m.snapshot?.stale == true ? Color.orange : Color.green) : Color.red).frame(width: 6,height: 6)
                Text(m.age).font(.system(size: 11)).lineLimit(1)
                    .help((m.snapshot.map { m.format(ISO8601DateFormatter().string(from: $0.synced)) } ?? "") + " " + m.zone)
                Spacer()
                Button { open("https://tiboreset.com/") } label: { Image(systemName: "arrow.up.right.square") }
                    .buttonStyle(.plain).help("Data: codex-reset.com · Tibo Reset")
            }.foregroundColor(p.muted)
        }
        .padding(22).frame(maxWidth: .infinity,maxHeight: .infinity).foregroundColor(p.ink).background(p.bg)
        .clipShape(RoundedRectangle(cornerRadius: 26)).overlay(RoundedRectangle(cornerRadius: 26).stroke(p.line,lineWidth: 1))
        .preferredColorScheme(m.theme==1 ? .dark : .light)
    }
    func tool(_ symbol: String, _ hint: String, selected: Bool = false, color: Color? = nil, action: @escaping () -> Void) -> some View {
        Button(action: action) { Image(systemName: symbol).font(.system(size: 22,weight: .semibold)).frame(width: 27,height: 32)
                .overlay(alignment: .bottom) { if selected { Capsule().fill(p.accent).frame(width: 20,height: 3).offset(y: 5) } }
        }.buttonStyle(.plain).foregroundColor(selected ? p.accent : color ?? p.ink).help(hint)
    }
    var lastReset: some View {
        VStack(alignment: m.theme==1 ? .center : .leading, spacing: 12) {
            Text(label("最近统一重置", "Last global reset")).font(.system(size: 14)).foregroundColor(p.muted)
            Text(m.snapshot.map { m.format($0.last,short: true) } ?? "—").font(.system(size: 26,weight: .bold)).minimumScaleFactor(0.8)
            if let value = m.snapshot.flatMap({date($0.last)}) {
                Text(String(format: "%.1f",max(0,m.now.timeIntervalSince(value)/86400))+label(" 天前", " days ago")).foregroundColor(p.accent)
            }
        }
    }
    var gauge: some View {
        ZStack {
            Circle().stroke(p.line,lineWidth: 9)
            Circle().trim(from: 0,to: CGFloat(max(0,m.snapshot?.odds24 ?? 0))/100).stroke(p.accent,style: StrokeStyle(lineWidth: 9,lineCap: .round)).rotationEffect(.degrees(-90))
            VStack(spacing: 5) {
                Text(percentage(m.snapshot?.odds24)).font(.system(size: 30,weight: .bold))
                Text("24h "+label("预测", "odds")).font(.system(size: 12)).foregroundColor(p.muted)
            }
        }.frame(width: 122,height: 122).padding(5)
    }
    func percentage(_ n: Int?) -> String { guard let n=n,n>=0 else { return "—" };return "\(n)%" }
    var odds24: some View { oddsRow("24h",m.snapshot?.odds24) }
    var odds48: some View { oddsRow("48h",m.snapshot?.odds48) }
    func oddsRow(_ name: String,_ value: Int?) -> some View {
        VStack(spacing: 7) {
            HStack { Text(name+" "+label("预测","odds")).foregroundColor(p.muted);Spacer();Text(percentage(value)).bold().foregroundColor(p.accent) }
            ProgressView(value: Double(max(0,value ?? 0)), total: 100).tint(p.accent)
        }
    }
    var announcements: some View {
        VStack(alignment: .leading,spacing: 12) {
            HStack {
                Text(label("近期公告","Recent alerts")).font(.headline)
                if !m.ledger.unread.isEmpty { Text("\(m.ledger.unread.count)").font(.caption.bold()).padding(5).background(Color.orange.opacity(0.15)).cornerRadius(7) }
                Spacer()
                Button(m.zone, action: settings).buttonStyle(.plain).font(.system(size: 12)).foregroundColor(p.muted).help(label("显示时区","Time zone"))
            }
            ScrollView {
                LazyVStack(spacing: 12) {
                    if m.events.isEmpty { Text(label("等待公告同步","Waiting for alerts")).padding(30).foregroundColor(p.muted) }
                    ForEach(m.events) { e in
                        VStack(alignment: .leading,spacing: 11) {
                            HStack(alignment: .firstTextBaseline) {
                                Text(e.title(m.english)).font(.headline)
                                Spacer()
                                Button(label("原帖 ↗","Source ↗")) { open(e.link) }.buttonStyle(.plain).foregroundColor(p.accent).font(.caption)
                            }
                            Text(label("发布 ","Posted ")+m.format(e.at)).font(.system(size: 12)).foregroundColor(p.muted)
                            Text(e.summary).font(.system(size: 14)).fixedSize(horizontal: false,vertical: true).textSelection(.enabled)
                            Text(!e.effective.isEmpty ? label("生效 ","Effective ")+m.format(e.effective) : !e.observed.isEmpty ? label("观测 ","Observed ")+m.format(e.observed) : label("生效时间未公布","Effective time not provided"))
                                .font(.system(size: 11)).foregroundColor(p.muted)
                        }.padding(17).frame(maxWidth: .infinity,alignment: .leading).background(p.card).cornerRadius(17)
                            .overlay(RoundedRectangle(cornerRadius: 17).stroke(p.line,lineWidth: 0.7))
                    }
                }.padding(1)
            }
        }.frame(maxWidth: .infinity,maxHeight: .infinity)
    }
    var calendar: some View {
        VStack(alignment: .leading,spacing: 20) {
            HStack {
                metric(label("全球重置","Global resets"),String(m.snapshot?.total ?? 0))
                metric(label("额外发放","Banked"),String(m.snapshot?.grants ?? 0))
                metric(label("平均间隔","Average gap"),(m.snapshot?.pace ?? "—")+label(" 天"," days"))
            }
            Text(label("近 26 周","Last 26 weeks")).font(.headline)
            GeometryReader { geometry in
                HStack(alignment: .top,spacing: 3) {
                    ForEach(0..<26,id: \.self) { week in
                        VStack(spacing: 3) {
                            ForEach(0..<7,id: \.self) { day in
                                let d = calendarDay(week*7+day)
                                let mask = dayMask(d)
                                RoundedRectangle(cornerRadius: 3).fill(mask==0 ? p.line : mask==1 ? p.accent : Color.orange)
                                    .frame(width: max(5,(geometry.size.width-75)/26),height: 17)
                                    .help(dayLabel(d)+" · "+(mask==0 ? label("无记录","No events") : mask==1 ? label("全球重置","Global reset") : label("额外发放","Banked")))
                            }
                        }
                    }
                }
            }.frame(height: 140)
            Text("24h "+label("全球预测 ","global odds ")+percentage(m.snapshot?.global24)).font(.system(size: 13)).foregroundColor(p.muted)
            Text(label("蓝色为全球重置，橙色为额外额度。日期按当前时区显示。","Accent marks global resets; orange marks banked grants. Dates use the selected time zone.")).font(.caption).foregroundColor(p.muted)
            Spacer(minLength: 10)
        }.frame(maxHeight: .infinity)
    }
    func metric(_ name: String,_ value: String) -> some View {
        VStack(spacing: 14) { Text(name).font(.system(size: 12)).foregroundColor(p.muted);Text(value).font(.system(size: 22,weight: .bold)) }.frame(maxWidth: .infinity).padding(16).background(p.card).cornerRadius(16)
    }
    var cal: Calendar { var c=Calendar(identifier: .gregorian);c.timeZone=TimeZone(secondsFromGMT: m.offset*60)!;return c }
    func calendarDay(_ index: Int) -> Date { cal.date(byAdding: .day,value: index-181,to: cal.startOfDay(for: m.now))! }
    func dayMask(_ day: Date) -> Int { m.dayEvents[cal.startOfDay(for:day)] ?? 0 }
    func dayLabel(_ d: Date) -> String { let f=DateFormatter();f.timeZone=cal.timeZone;f.dateFormat="yyyy-MM-dd";return f.string(from:d) }
}
func open(_ text: String) { if let url=safeURL(text) { NSWorkspace.shared.open(url) } }
