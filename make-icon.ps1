# Draws picker.ico: a smiling snowy mountain at dusk. Run again after changing the drawing.
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,WindowsBase
function Brush($c){$b=[Windows.Media.SolidColorBrush]::new([Windows.Media.ColorConverter]::ConvertFromString($c));$b.Freeze();$b}
function Shape($d){[Windows.Media.Geometry]::Parse($d)}
function Render([int]$size){
    $v=[Windows.Media.DrawingVisual]::new(); $c=$v.RenderOpen()
    $c.PushTransform([Windows.Media.ScaleTransform]::new($size/64,$size/64))
    $tile=[Windows.Media.RectangleGeometry]::new([Windows.Rect]::new(2,2,60,60),17,17)
    $sky=[Windows.Media.LinearGradientBrush]::new([Windows.Media.ColorConverter]::ConvertFromString('#B9A7FF'),[Windows.Media.ColorConverter]::ConvertFromString('#FFC4DD'),90)
    $c.DrawGeometry($sky,$null,$tile); $c.PushClip($tile)
    $c.DrawEllipse((Brush '#FFF0B8'),$null,[Windows.Point]::new(49,15),6.5,6.5)
    $c.DrawGeometry((Brush '#8F7BE8'),$null,(Shape 'M34,64 L50,36 Q53,32 56,36 L72,64 Z'))
    $c.DrawGeometry((Brush '#6C57CF'),$null,(Shape 'M-4,64 L24,17 Q28,11 32,17 L60,64 Z'))
    $c.DrawGeometry((Brush '#FFFFFF'),$null,(Shape 'M16.5,29.6 L24,17 Q28,11 32,17 L39.5,29.6 Q36.5,34 33.5,30 Q30.8,36 28,31 Q25.2,36 22.5,30 Q19.5,34 16.5,29.6 Z'))
    if($size -ge 24){
        $ink=Brush '#2B1F63'
        $c.DrawEllipse($ink,$null,[Windows.Point]::new(20.5,43),2.7,3.2); $c.DrawEllipse($ink,$null,[Windows.Point]::new(35.5,43),2.7,3.2)
        $c.DrawEllipse((Brush '#FF9CC4'),$null,[Windows.Point]::new(15,49),3.4,2.2); $c.DrawEllipse((Brush '#FF9CC4'),$null,[Windows.Point]::new(41,49),3.4,2.2)
        $pen=[Windows.Media.Pen]::new($ink,2.2); $pen.StartLineCap='Round'; $pen.EndLineCap='Round'
        $c.DrawGeometry($null,$pen,(Shape 'M24.5,47.5 Q28,51.8 31.5,47.5'))
        if($size -ge 40){$c.DrawEllipse((Brush '#FFFFFF'),$null,[Windows.Point]::new(21.4,41.8),.9,.9); $c.DrawEllipse((Brush '#FFFFFF'),$null,[Windows.Point]::new(36.4,41.8),.9,.9)}
    }
    $c.Pop(); $c.Pop(); $c.Close()
    $b=[Windows.Media.Imaging.RenderTargetBitmap]::new($size,$size,96,96,[Windows.Media.PixelFormats]::Pbgra32); $b.Render($v)
    $e=[Windows.Media.Imaging.PngBitmapEncoder]::new(); $e.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($b))
    $m=[IO.MemoryStream]::new(); $e.Save($m); ,$m.ToArray()
}
$sizes=16,20,24,32,40,48,64,128,256
$pngs=@{}; foreach($n in $sizes){$pngs[$n]=Render $n}
$out=[IO.MemoryStream]::new(); $w=[IO.BinaryWriter]::new($out)
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
$at=6+16*$sizes.Count
foreach($n in $sizes){
    $w.Write([byte]($n%256)); $w.Write([byte]($n%256)); $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]32)
    $w.Write([uint32]$pngs[$n].Length); $w.Write([uint32]$at); $at+=$pngs[$n].Length
}
foreach($n in $sizes){$w.Write([byte[]]$pngs[$n])}
[IO.File]::WriteAllBytes((Join-Path $PSScriptRoot 'picker.ico'),$out.ToArray())
