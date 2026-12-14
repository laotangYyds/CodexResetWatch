import AppKit
import SwiftUI
import UserNotifications
import Darwin

// 透明浮窗共用一个内容表面，避免独立边框残留。@author GloryScience
final class FloatingPanel: NSPanel {
    override var canBecomeKey: Bool { true }
    override var canBecomeMain: Bool { false }
}

// Retina 原生浮标，负责拖动和进入检测。@author GloryScience
@MainActor final class BadgeView: NSView {
    weak var owner: Controller?
    var tracking: NSTrackingArea?
    var down = NSPoint.zero
    var origin = NSPoint.zero
    var dragged = false
    override var isFlipped: Bool { true }
    override func updateTrackingAreas() {
        super.updateTrackingAreas()
        if let tracking = tracking { removeTrackingArea(tracking) }
        let item=NSTrackingArea(rect: bounds, options: [.activeAlways,.mouseEnteredAndExited,.inVisibleRect], owner: self, userInfo: nil)
        addTrackingArea(item);tracking=item
    }
    override func mouseEntered(with event: NSEvent) { if !dragged { owner?.showPanel() } }
    override func mouseDown(with event: NSEvent) {
        down=NSEvent.mouseLocation;origin=window?.frame.origin ?? .zero;dragged=false
    }
    override func mouseDragged(with event: NSEvent) {
        let point=NSEvent.mouseLocation
        if abs(point.x-down.x)+abs(point.y-down.y)>4 {
            dragged=true;owner?.panel.orderOut(nil)
            window?.setFrameOrigin(NSPoint(x: origin.x+point.x-down.x,y: origin.y+point.y-down.y))
        }
    }
    override func mouseUp(with event: NSEvent) {
        if dragged { owner?.snapDrag() };dragged=false
    }
    override func rightMouseDown(with event: NSEvent) {
        if let owner=owner { NSMenu.popUpContextMenu(owner.settingsMenu(),with: event,for: self) }
    }
    override func draw(_ dirtyRect: NSRect) {
        guard let c=owner else { return }
        let n=c.model.theme
        let background=Theme.ns(n==1 ? 0x161822 : n==2 ? 0xe6f4ef : 0xffffff)
        let ink=Theme.ns(n==1 ? 0xf6f7ff : n==2 ? 0x103c35 : 0x151d30)
        let muted=Theme.ns(n==1 ? 0xb2b8ce : n==2 ? 0x446962 : 0x58667e)
        let accent=Theme.ns(n==1 ? 0xb7a3ff : n==2 ? 0x007564 : 0x0765b4)
        let border=Theme.ns(n==1 ? 0x36394c : n==2 ? 0xc6e3d9 : 0xe3e7ef)
        let path=NSBezierPath(roundedRect: bounds.insetBy(dx: 0.7,dy: 0.7),xRadius: min(bounds.height,bounds.width)/2,yRadius: min(bounds.height,bounds.width)/2)
        background.setFill();path.fill();border.setStroke();path.lineWidth=1.2;path.stroke()
        if c.tucked {
            let p=NSBezierPath()
            if c.edge==1 { p.move(to: NSPoint(x: 8,y: bounds.midY-5));p.line(to: NSPoint(x: 4,y: bounds.midY));p.line(to: NSPoint(x: 8,y: bounds.midY+5)) }
            else { p.move(to: NSPoint(x: bounds.midX-5,y: 8));p.line(to: NSPoint(x: bounds.midX,y: 4));p.line(to: NSPoint(x: bounds.midX+5,y: 8)) }
            accent.setStroke();p.lineWidth=2;p.lineCapStyle = .round;p.stroke();return
        }
        NSGraphicsContext.current?.imageInterpolation = .high
        logo().draw(in: NSRect(x: 8,y: 8,width: 36,height: 36),from: .zero,operation: .sourceOver,fraction: 1,respectFlipped: true,hints: nil)
        func text(_ s: String,_ x: CGFloat,_ y: CGFloat,_ size: CGFloat,_ color: NSColor,_ bold: Bool) {
            s.draw(at: NSPoint(x:x,y:y),withAttributes: [.font:NSFont.systemFont(ofSize:size,weight:bold ? .bold : .medium),.foregroundColor:color])
        }
        let unread=c.model.ledger.unread.count
        text(unread>0 ? c.model.t("新公告","New") : "24h",53,7,12,muted,true)
        text(unread>0 ? String(unread) : c.model.snapshot.map { "\($0.odds24)%" } ?? "—",52,22,21,ink,true)
        (unread>0 ? NSColor.systemOrange : c.model.cached || !c.model.error.isEmpty ? NSColor.systemOrange : NSColor.systemGreen).setFill()
        NSBezierPath(ovalIn:NSRect(x:111,y:12,width:6,height:6)).fill()
    }
}

// macOS 浮标、菜单栏、提醒与贴边调度。@author GloryScience
@MainActor final class Controller: NSObject, NSApplicationDelegate, NSMenuDelegate, UNUserNotificationCenterDelegate {
    let model=Model()
    let badge=FloatingPanel(contentRect:NSRect(x:0,y:0,width:132,height:52),styleMask:[.borderless,.nonactivatingPanel],backing:.buffered,defer:false)
    let panel=FloatingPanel(contentRect:NSRect(x:0,y:0,width:490,height:560),styleMask:[.borderless,.nonactivatingPanel],backing:.buffered,defer:false)
    var badgeView=BadgeView()
    var status: NSStatusItem!
    var timer: Timer?
    var edge=UserDefaults.standard.integer(forKey:"edge")
    var tucked=false
    var menuOpen=false
    var leaveSince: Date?
    var grace=Date.distantPast
    var testMode=false
    var heldMenu: NSMenu?
    var performanceMouse: NSPoint?
    var panelPositionCalls=0
    var performanceResults=[[String:Any]]()
    var responsivenessResult=[String:Any]()
    func configure(_ window: NSPanel) {
        window.isOpaque=false;window.backgroundColor = .clear;window.hasShadow=true
        window.level = .floating;window.hidesOnDeactivate=false;window.isReleasedWhenClosed=false
        window.collectionBehavior=[.canJoinAllSpaces,.fullScreenAuxiliary]
    }
    func applicationDidFinishLaunching(_ notification: Notification) {
        configure(badge);configure(panel)
        badgeView.owner=self;badge.contentView=badgeView
        panel.contentView=NSHostingView(rootView:PanelContent(m:model,settings:{ [weak self] in self?.showSettings() },close:{ [weak self] in self?.panel.orderOut(nil) }))
        model.changed={ [weak self] in self?.appearance() }
        model.notify={ [weak self] e in self?.notify(e) }
        let frame=NSScreen.main?.visibleFrame ?? NSRect(x:0,y:0,width:1440,height:900)
        let defaults=UserDefaults.standard
        let x=defaults.object(forKey:"widgetX") as? Double ?? Double(frame.maxX-160)
        let y=defaults.object(forKey:"widgetY") as? Double ?? Double(frame.maxY-100)
        badge.setFrameOrigin(NSPoint(x:x,y:y))
        appearance();badge.orderFrontRegardless()
        status=NSStatusBar.system.statusItem(withLength:NSStatusItem.squareLength)
        status.button?.image=NSImage(systemSymbolName:"arrow.clockwise.circle",accessibilityDescription:"Reset Watch")
        status.button?.toolTip="Reset Watch";status.menu=statusMenu()
        testMode=CommandLine.arguments.contains("--render") || CommandLine.arguments.contains("--performance")
        if testMode { if CommandLine.arguments.contains("--performance") { performanceFixtures() } else { renderFixtures() };return }
        UNUserNotificationCenter.current().delegate=self
        UNUserNotificationCenter.current().requestAuthorization(options:[.alert,.sound]) { _,_ in }
        timer=Timer.scheduledTimer(withTimeInterval:0.1,repeats:true) { [weak self] _ in MainActor.assumeIsolated { self?.tick() } }
        model.refresh(manual:false)
    }
    func screen() -> NSRect {
        NSScreen.screens.first(where:{$0.frame.intersects(badge.frame)})?.visibleFrame ?? NSScreen.main!.visibleFrame
    }
    func appearance() {
        let area=screen()
        let size=tucked ? (edge==1 ? NSSize(width:12,height:44) : NSSize(width:54,height:12)) : NSSize(width:132,height:52)
        var point=badge.frame.origin
        if edge==1 { point.x=area.maxX-size.width }
        if edge==2 { point.y=area.minY }
        point.x=max(area.minX,min(point.x,area.maxX-size.width))
        point.y=max(area.minY,min(point.y,area.maxY-size.height))
        let target=NSRect(origin:point,size:size)
        if badge.frame != target { badge.setFrame(target,display:true) }
        badgeView.needsDisplay=true
        if status != nil { status.menu=statusMenu() }
        if panel.isVisible { positionPanel() }
    }
    func positionPanel() {
        panelPositionCalls += 1
        let area=screen()
        let width: CGFloat=min(model.theme==1 ? 700 : model.theme==2 ? 570 : 510,area.width-16)
        let height: CGFloat=min(600,area.height-16)
        let x=max(area.minX+8,min(badge.frame.maxX-width,area.maxX-width-8))
        var y=badge.frame.maxY+8
        if y+height>area.maxY { y=badge.frame.minY-height-8 }
        y=max(area.minY+8,min(y,area.maxY-height-8))
        let target=NSRect(x:x,y:y,width:width,height:height)
        if panel.frame != target { panel.setFrame(target,display:true) }
    }
    func expand() {
        if tucked { tucked=false;appearance() }
        leaveSince=nil
    }
    func showPanel(external: Bool=false) {
        expand();positionPanel();panel.orderFrontRegardless()
        grace=external ? Date().addingTimeInterval(1.5) : .distantPast
    }
    func snapDrag() {
        let area=screen()
        edge=abs(badge.frame.maxX-area.maxX)<25 ? 1 : abs(badge.frame.minY-area.minY)<25 ? 2 : 0
        UserDefaults.standard.set(edge,forKey:"edge");appearance();savePosition();leaveSince=nil
    }
    func setEdge(_ value: Int) {
        expand();edge=value;UserDefaults.standard.set(value,forKey:"edge");appearance();savePosition()
    }
    func savePosition() {
        UserDefaults.standard.set(Double(badge.frame.minX),forKey:"widgetX")
        UserDefaults.standard.set(Double(badge.frame.minY),forKey:"widgetY")
    }
    func tick() {
        model.feedback.visible=panel.isVisible
        if panel.isVisible && Int(model.now.timeIntervalSince1970/60) != Int(Date().timeIntervalSince1970/60) { model.now=Date() }
        if Date()>=model.nextRefresh && !model.busy { model.refresh(manual:false) }
        guard !menuOpen,!badgeView.dragged else { leaveSince=nil;return }
        let mouse=performanceMouse ?? NSEvent.mouseLocation
        if badge.isVisible && badge.frame.contains(mouse) {
            if !panel.isVisible { showPanel() } else { leaveSince=nil }
            return
        }
        let bridge=badge.frame.insetBy(dx:-8,dy:-8).intersection(panel.frame.insetBy(dx:-8,dy:-8))
        if panel.isVisible && (panel.frame.contains(mouse)||bridge.contains(mouse)) { leaveSince=nil;return }
        guard Date()>grace else { return }
        if leaveSince==nil { leaveSince=Date() }
        let idle=Date().timeIntervalSince(leaveSince!)
        if idle>0.15 && panel.isVisible { panel.orderOut(nil) }
        if idle>0.85,edge != 0,!tucked,badge.isVisible { tucked=true;appearance() }
    }
    func statusMenu() -> NSMenu {
        let menu=NSMenu();menu.delegate=self
        add(menu,model.t("查看公告","View alerts"),#selector(showFromMenu))
        add(menu,model.t("刷新","Refresh"),#selector(refresh))
        add(menu,model.t("显示／隐藏浮标","Show / hide widget"),#selector(toggleWidget))
        add(menu,model.t("设置","Settings"),#selector(settingsAction))
        menu.addItem(.separator())
        add(menu,model.t("退出","Quit"),#selector(quit))
        return menu
    }
    func add(_ menu:NSMenu,_ title:String,_ action:Selector,_ tag:Int=0,_ checked:Bool=false) {
        let item=NSMenuItem(title:title,action:action,keyEquivalent:"");item.target=self;item.tag=tag;item.state=checked ? .on : .off;menu.addItem(item)
    }
    func settingsMenu() -> NSMenu {
        let menu=NSMenu();menu.delegate=self
        let theme=NSMenu()
        for i in 0..<3 { add(theme,model.english ? ["Light","Night","Mint"][i] : ["云白","星夜","青岚"][i],#selector(changeTheme(_:)),i,model.theme==i) }
        submenu(menu,model.t("主题与布局","Theme and layout"),theme)
        let languages=NSMenu()
        add(languages,"简体中文",#selector(changeLanguage(_:)),0,!model.english);add(languages,"English",#selector(changeLanguage(_:)),1,model.english)
        submenu(menu,model.t("语言","Language"),languages)
        let zones=NSMenu()
        for offset in [480,0,-480,-300,60,330,345,540,570,600,720] {
            let sign=offset<0 ? "−" : "+"
            let title="UTC"+(offset==0 ? "" : sign+String(abs(offset)/60)+(offset%60==0 ? "" : String(format:":%02d",abs(offset)%60)))
            add(zones,title,#selector(changeZone(_:)),offset,model.offset==offset)
        }
        submenu(menu,model.t("显示时区","Time zone"),zones)
        let edges=NSMenu()
        for i in 0..<3 { add(edges,model.english ? ["Undock","Right edge","Bottom edge"][i] : ["取消贴边","屏幕右侧","屏幕底部"][i],#selector(changeEdge(_:)),i,edge==i) }
        submenu(menu,model.t("贴边收起","Edge docking"),edges)
        add(menu,model.t("全部已读","Mark all as read"),#selector(markRead))
        add(menu,model.t("预览公告提醒","Preview alert"),#selector(preview))
        return menu
    }
    func submenu(_ menu:NSMenu,_ title:String,_ sub:NSMenu) {
        sub.delegate=self;let item=NSMenuItem(title:title,action:nil,keyEquivalent:"");item.submenu=sub;menu.addItem(item)
    }
    func showSettings() {
        heldMenu=settingsMenu()
        heldMenu?.popUp(positioning:nil,at:NSEvent.mouseLocation,in:nil)
    }
    func menuWillOpen(_ menu:NSMenu) { menuOpen=true }
    func menuDidClose(_ menu:NSMenu) { menuOpen=false;grace=Date().addingTimeInterval(0.3) }
    @objc func showFromMenu() { badge.orderFrontRegardless();showPanel(external:true) }
    @objc func refresh() { model.refresh() }
    @objc func toggleWidget() { if badge.isVisible { badge.orderOut(nil);panel.orderOut(nil) } else { badge.orderFrontRegardless() } }
    @objc func settingsAction() { DispatchQueue.main.async { self.showSettings() } }
    @objc func quit() { NSApp.terminate(nil) }
    @objc func changeTheme(_ item:NSMenuItem) { model.theme=item.tag;model.savePreferences() }
    @objc func changeLanguage(_ item:NSMenuItem) { model.english=item.tag==1;model.savePreferences() }
    @objc func changeZone(_ item:NSMenuItem) { model.offset=item.tag;model.savePreferences() }
    @objc func changeEdge(_ item:NSMenuItem) { setEdge(item.tag) }
    @objc func markRead() { model.readAll() }
    @objc func preview() {
        let e=ResetEvent(id:"preview",stage:"confirmed",summary:model.t("这是提醒效果预览。实际收到新公告后会显示原文。","This is a preview. Real alerts show the original announcement."),at:ISO8601DateFormatter().string(from:Date()),effective:"",observed:"",link:"https://tiboreset.com/tracker",banked:false,grant:false,preview:true)
        notify(e)
    }
    func notify(_ e:ResetEvent) {
        badgeView.needsDisplay=true
        let content=UNMutableNotificationContent();content.title=e.title(model.english);content.body=e.summary;content.sound = .default
        UNUserNotificationCenter.current().add(UNNotificationRequest(identifier:e.key,content:content,trigger:nil))
        if !e.preview { showPanel(external:true) }
        else {
            let alert=NSAlert();alert.messageText=e.title(model.english);alert.informativeText=e.summary
            alert.addButton(withTitle:model.t("关闭预览","Dismiss"));alert.runModal()
        }
    }
    nonisolated func userNotificationCenter(_ center:UNUserNotificationCenter,willPresent notification:UNNotification,withCompletionHandler completionHandler:@escaping(UNNotificationPresentationOptions)->Void) { completionHandler([.banner,.sound]) }
    nonisolated func userNotificationCenter(_ center:UNUserNotificationCenter,didReceive response:UNNotificationResponse,withCompletionHandler completionHandler:@escaping()->Void) {
        Task { @MainActor in self.showFromMenu();completionHandler() }
    }
    // 真实进程 CPU 基准，使用夹具隔离网络并验证稳定悬停不再重排窗口。
    func performanceFixtures() {
        let args=CommandLine.arguments
        let at=args.firstIndex(of:"--performance")!
        let report=URL(fileURLWithPath:args[at+1])
        let folder=URL(fileURLWithPath:args[at+2])
        do {
            model.snapshot=try Snapshot.parse(Data(contentsOf:folder.appendingPathComponent("forecast.json")),Data(contentsOf:folder.appendingPathComponent("timeline.json")),Data(contentsOf:folder.appendingPathComponent("feed.json")))
            model.nextRefresh = .distantFuture
            edge=0
            timer=Timer.scheduledTimer(withTimeInterval:0.1,repeats:true) { [weak self] _ in MainActor.assumeIsolated { self?.tick() } }
            stressResponsiveness(folder,report)
        } catch { print(error);exit(1) }
    }
    // 加载放大数据时测量主线程心跳，覆盖界面假死而非只测加载后的空闲状态。
    func stressResponsiveness(_ folder:URL,_ report:URL) {
        model.trends=true;showPanel()
        performanceMouse=NSPoint(x:panel.frame.midX,y:panel.frame.midY)
        let baseline=model.snapshot
        Task {
            do {
                let f=try Data(contentsOf:folder.appendingPathComponent("forecast.json"))
                let t=try Data(contentsOf:folder.appendingPathComponent("timeline.json"))
                let d=try Data(contentsOf:folder.appendingPathComponent("feed.json"))
                let large=try await Task.detached(priority:.utility) { () throws -> Data in
                    var value=try JSONSerialization.jsonObject(with:t) as! [String:Any]
                    let rows=value["events"] as! [[String:Any]]
                    var expanded=[[String:Any]]()
                    for copy in 0..<128 {
                        for row in rows {
                            var e=row;e["id"]=string(row,"id")+"-"+String(copy);expanded.append(e)
                        }
                    }
                    value["events"]=expanded
                    return try JSONSerialization.data(withJSONObject:value)
                }.value
                var beats=0
                var lastBeat=ProcessInfo.processInfo.systemUptime
                var maxGap=0.0
                let heartbeat=Timer.scheduledTimer(withTimeInterval:0.02,repeats:true) { _ in
                    let now=ProcessInfo.processInfo.systemUptime
                    maxGap=max(maxGap,now-lastBeat);lastBeat=now;beats += 1
                }
                let started=ProcessInfo.processInfo.systemUptime
                model.busy=true
                let parsed=try await parseSnapshotOffMain(f,large,d)
                let elapsed=ProcessInfo.processInfo.systemUptime-started
                maxGap=max(maxGap,ProcessInfo.processInfo.systemUptime-lastBeat)
                heartbeat.invalidate()
                model.busy=false
                model.snapshot=baseline
                precondition(parsed.events.count<=100,"display event bound")
                precondition((beats>0 || elapsed<0.05) && maxGap<0.5,"main-thread stall during large parsing")
                responsivenessResult=["timelineBytes":large.count,"historyMultiplier":128,"loadSeconds":elapsed,"mainHeartbeatTicks":beats,"maxMainHeartbeatGapMs":maxGap*1000]
                print(String(format:"PASS main-thread responsiveness load=%.3fs heartbeat=%d maxGap=%.1fms bytes=%d",elapsed,beats,maxGap*1000,large.count))
                performancePhase(0,report)
            } catch { print(error);exit(1) }
        }
    }
    func performancePhase(_ index:Int,_ report:URL) {
        let names=["idle","announcements","calendar","hover","refresh"]
        if index==names.count {
            do {
                try JSONSerialization.data(withJSONObject:["environment":"GitHub Actions macos-15 arm64","responsiveness":responsivenessResult,"measurements":performanceResults],options:[.prettyPrinted,.sortedKeys]).write(to:report)
                print("PASS CPU and stable-window regression checks")
                NSApp.terminate(nil)
            } catch { exit(1) }
            return
        }
        model.busy=false
        model.trends=index>=2
        if index==0 {
            panel.orderOut(nil);performanceMouse=NSPoint(x:-10000,y:-10000)
        } else {
            showPanel()
            performanceMouse=index==3 ? NSPoint(x:badge.frame.midX,y:badge.frame.midY) : NSPoint(x:panel.frame.midX,y:panel.frame.midY)
        }
        if index==4 { model.busy=true }
        DispatchQueue.main.asyncAfter(deadline:.now()+1.5) {
            let cpuStart=Double(clock())/Double(CLOCKS_PER_SEC)
            let wallStart=ProcessInfo.processInfo.systemUptime
            let calls=self.panelPositionCalls
            let calendarBuilds=self.model.calendarRebuilds
            DispatchQueue.main.asyncAfter(deadline:.now()+8) {
                let elapsed=ProcessInfo.processInfo.systemUptime-wallStart
                let cpu=100*(Double(clock())/Double(CLOCKS_PER_SEC)-cpuStart)/elapsed
                let placements=self.panelPositionCalls-calls
                let calendarChanges=self.model.calendarRebuilds-calendarBuilds
                print(String(format:"CPU %@ %.2f%% windowPlacements=%d calendarRebuilds=%d",names[index],cpu,placements,calendarChanges))
                self.performanceResults.append(["mode":names[index],"cpuPercent":cpu,"windowPlacements":placements,"calendarRebuilds":calendarChanges,"elapsedSeconds":elapsed])
                precondition(placements==0 && calendarChanges==0,"idle UI must not relayout or reparse timestamps")
                precondition(cpu < (index==4 ? 50 : 35),"excessive steady-state CPU")
                self.performancePhase(index+1,report)
            }
        }
    }
    func renderFixtures() {
        let args=CommandLine.arguments
        guard let at=args.firstIndex(of:"--render"),args.count>at+2 else { exit(2) }
        let out=URL(fileURLWithPath:args[at+1]),fixtures=URL(fileURLWithPath:args[at+2])
        do {
            model.snapshot=try Snapshot.parse(Data(contentsOf:fixtures.appendingPathComponent("forecast.json")),Data(contentsOf:fixtures.appendingPathComponent("timeline.json")),Data(contentsOf:fixtures.appendingPathComponent("feed.json")))
            try FileManager.default.createDirectory(at:out,withIntermediateDirectories:true)
            renderStep(0,out)
        } catch { print("Render failed",error);exit(1) }
    }
    // 在真实 NSHostingView 中比较连续像素，并检查结束与长请求状态。
    func feedbackFrame(_ out:URL,_ name:String) -> Data {
        let view=panel.contentView!
        view.layoutSubtreeIfNeeded()
        let bitmap=view.bitmapImageRepForCachingDisplay(in:view.bounds)!
        view.cacheDisplay(in:view.bounds,to:bitmap)
        try! bitmap.representation(using:.png,properties:[:])!.write(to:out.appendingPathComponent(name+".png"))
        return Data(bytes:bitmap.bitmapData!,count:bitmap.bytesPerRow*bitmap.pixelsHigh)
    }
    func testRefreshFeedback(_ out:URL) {
        model.theme=1;appearance();showPanel()
        model.feedback.visible=true
        model.lastAttempt=Date()
        model.refresh()
        precondition(!model.busy && model.feedback.running,"cooldown click feedback")
        DispatchQueue.main.asyncAfter(deadline:.now()+0.1) {
            let first=self.feedbackFrame(out,"refresh-0")
            DispatchQueue.main.asyncAfter(deadline:.now()+0.15) {
                let second=self.feedbackFrame(out,"refresh-1")
                precondition(first != second,"native refresh frames must change")
                DispatchQueue.main.asyncAfter(deadline:.now()+0.8) {
                    precondition(!self.model.feedback.running && self.model.feedback.angle==0,"short feedback stops")
                    self.model.busy=true
                    DispatchQueue.main.asyncAfter(deadline:.now()+1.0) {
                        precondition(self.model.feedback.running && self.model.feedback.angle>0,"long request keeps rotating")
                        self.model.refresh()
                        self.model.error="offline";self.model.busy=false
                        DispatchQueue.main.asyncAfter(deadline:.now()+0.9) {
                            precondition(!self.model.feedback.running && self.model.feedback.angle==0,"error and repeated click stop")
                            print("PASS native refresh pixel frames, cooldown click, long request and error reset")
                            NSApp.terminate(nil)
                        }
                    }
                }
            }
        }
    }
    func renderStep(_ i:Int,_ out:URL) {
        if i==6 { print("PASS six native theme / language renders");testRefreshFeedback(out);return }
        model.theme=i%3;model.english=i>=3;model.trends=false;appearance();showPanel()
        DispatchQueue.main.asyncAfter(deadline:.now()+1) {
            guard let view=self.panel.contentView else { exit(1) }
            view.layoutSubtreeIfNeeded()
            guard let bitmap=view.bitmapImageRepForCachingDisplay(in:view.bounds) else { exit(1) }
            view.cacheDisplay(in:view.bounds,to:bitmap)
            do {
                guard let data=bitmap.representation(using:.png,properties:[:]) else { exit(1) }
                try data.write(to:out.appendingPathComponent("mac-theme-\(i).png"))
                self.renderStep(i+1,out)
            } catch { exit(1) }
        }
    }
}

if CommandLine.arguments.contains("--self-test") {
    let at=CommandLine.arguments.firstIndex(of:"--self-test")!
    let folder=URL(fileURLWithPath:CommandLine.arguments[at+1])
    do {
        let s=try Snapshot.parse(Data(contentsOf:folder.appendingPathComponent("forecast.json")),Data(contentsOf:folder.appendingPathComponent("timeline.json")),Data(contentsOf:folder.appendingPathComponent("feed.json")))
        precondition(s.events.count>20 && s.odds24==14 && s.total==64,"public fixtures")
        precondition(s.events.contains(where:{$0.linkedID=="2131602423676641488"}),"confirmation merging")
        precondition(safeURL("https://x.com.evil.example/")==nil,"safe URL")
        var ledger=Ledger()
        precondition(ledger.apply(s).isEmpty,"first run baseline")
        precondition(ledger.apply(s).isEmpty,"deduplication")
        print("PASS macOS parser, confirmation merge, URL allowlist, baseline and deduplication")
    } catch { print(error);exit(1) }
} else {
    MainActor.assumeIsolated {
    let app=NSApplication.shared
    app.setActivationPolicy(.accessory)
    let controller=Controller()
    app.delegate=controller
    app.run()
    }
}
