import AppKit
import Foundation

// 从原生路径生成每一种尺寸的 Retina 图标。@author GloryScience
let directory=URL(fileURLWithPath:CommandLine.arguments[1]).appendingPathComponent("ResetWatch.iconset")
try FileManager.default.createDirectory(at:directory,withIntermediateDirectories:true)
for size in [16,32,64,128,256,512] {
    for scale in [1,2] where size != 64 {
        let pixels=size*scale
        let bitmap=NSBitmapImageRep(bitmapDataPlanes:nil,pixelsWide:pixels,pixelsHigh:pixels,bitsPerSample:8,samplesPerPixel:4,hasAlpha:true,isPlanar:false,colorSpaceName:.deviceRGB,bytesPerRow:0,bitsPerPixel:0)!
        NSGraphicsContext.saveGraphicsState()
        NSGraphicsContext.current=NSGraphicsContext(bitmapImageRep:bitmap)
        let context=NSGraphicsContext.current!.cgContext
        context.scaleBy(x:CGFloat(pixels)/40,y:CGFloat(pixels)/40)
        let shape=NSBezierPath(roundedRect:NSRect(x:0,y:0,width:40,height:40),xRadius:12,yRadius:12)
        NSGradient(starting:NSColor(srgbRed:0.45,green:0.38,blue:0.98,alpha:1),ending:NSColor(srgbRed:0.07,green:0.27,blue:0.75,alpha:1))!.draw(in:shape,angle:80)
        let mark=NSBezierPath();mark.move(to:NSPoint(x:9,y:27));mark.line(to:NSPoint(x:16,y:20));mark.line(to:NSPoint(x:9,y:13));mark.move(to:NSPoint(x:20,y:13));mark.line(to:NSPoint(x:30,y:13))
        mark.lineWidth=3.7;mark.lineCapStyle = .round;mark.lineJoinStyle = .round;NSColor.white.setStroke();mark.stroke()
        let star=NSBezierPath();let points=[NSPoint(x:27,y:35),NSPoint(x:29,y:29),NSPoint(x:35,y:27),NSPoint(x:29,y:25),NSPoint(x:27,y:19),NSPoint(x:25,y:25),NSPoint(x:19,y:27),NSPoint(x:25,y:29)]
        star.move(to:points[0]);for p in points.dropFirst(){star.line(to:p)};star.close()
        NSColor(srgbRed:0.46,green:1,blue:0.93,alpha:1).setFill();star.fill()
        NSGraphicsContext.restoreGraphicsState()
        let suffix=scale==2 ? "@2x" : ""
        try bitmap.representation(using:.png,properties:[:])!.write(to:directory.appendingPathComponent("icon_\(size)x\(size)\(suffix).png"))
    }
}
