$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$root=Split-Path -Parent $PSScriptRoot
$assets=Join-Path $root 'assets'
New-Item -ItemType Directory -Path $assets -Force | Out-Null
function RoundedPath([single]$x,[single]$y,[single]$width,[single]$height,[single]$radius){
 $p=New-Object System.Drawing.Drawing2D.GraphicsPath
 $d=$radius*2
 $p.AddArc($x,$y,$d,$d,180,90);$p.AddArc($x+$width-$d,$y,$d,$d,270,90)
 $p.AddArc($x+$width-$d,$y+$height-$d,$d,$d,0,90);$p.AddArc($x,$y+$height-$d,$d,$d,90,90);$p.CloseFigure();return ,$p
}
$icon=New-Object System.Drawing.Bitmap 256,256
$g=[System.Drawing.Graphics]::FromImage($icon);$g.SmoothingMode='AntiAlias';$g.Clear([System.Drawing.Color]::Transparent)
$shape=RoundedPath 6 6 244 244 56
$brush=New-Object System.Drawing.Drawing2D.LinearGradientBrush ([System.Drawing.Point]::new(0,0)),([System.Drawing.Point]::new(256,256)),([System.Drawing.Color]::FromArgb(255,49,43,80)),([System.Drawing.Color]::FromArgb(255,18,25,44))
$g.FillPath($brush,$shape)
$edge=New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(170,224,202,158)),2
$g.DrawPath($edge,$shape)
$star=[System.Drawing.PointF[]]@([System.Drawing.PointF]::new(128,43),[System.Drawing.PointF]::new(143,94),[System.Drawing.PointF]::new(194,110),[System.Drawing.PointF]::new(143,126),[System.Drawing.PointF]::new(128,177),[System.Drawing.PointF]::new(113,126),[System.Drawing.PointF]::new(62,110),[System.Drawing.PointF]::new(113,94))
$gold=New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255,241,219,174));$g.FillPolygon($gold,$star)
$line=New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(255,178,166,224)),5
$g.DrawArc($line,65,171,126,34,10,160)
$g.FillEllipse($gold,198,48,8,8);$g.FillEllipse($gold,53,62,5,5)
$icon.Save((Join-Path $assets 'launcher.png'),[System.Drawing.Imaging.ImageFormat]::Png)
$stream=New-Object System.IO.MemoryStream;$icon.Save($stream,[System.Drawing.Imaging.ImageFormat]::Png);$png=$stream.ToArray()
$out=[System.IO.File]::Create((Join-Path $assets 'launcher.ico'));$writer=New-Object System.IO.BinaryWriter $out
$writer.Write([uint16]0);$writer.Write([uint16]1);$writer.Write([uint16]1)
$writer.Write([byte]0);$writer.Write([byte]0);$writer.Write([byte]0);$writer.Write([byte]0);$writer.Write([uint16]1);$writer.Write([uint16]32);$writer.Write([uint32]$png.Length);$writer.Write([uint32]22);$writer.Write($png);$writer.Dispose();$stream.Dispose()
$g.Dispose();$icon.Dispose();$shape.Dispose();$brush.Dispose();$edge.Dispose();$gold.Dispose();$line.Dispose()
$bg=New-Object System.Drawing.Bitmap 1920,1080;$g=[System.Drawing.Graphics]::FromImage($bg);$g.SmoothingMode='AntiAlias'
$gradient=New-Object System.Drawing.Drawing2D.LinearGradientBrush ([System.Drawing.Point]::new(0,0)),([System.Drawing.Point]::new(1920,1080)),([System.Drawing.Color]::FromArgb(255,24,30,49)),([System.Drawing.Color]::FromArgb(255,56,39,63));$g.FillRectangle($gradient,0,0,1920,1080)
$orbit=New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(32,218,192,148)),2
$g.DrawEllipse($orbit,910,-440,1200,1200);$g.DrawEllipse($orbit,870,-480,1280,1280)
$rand=New-Object System.Random 407
$dot=New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(75,227,217,245))
for($n=0;$n -lt 75;$n++){$x=$rand.Next(1920);$y=$rand.Next(1080);$g.FillEllipse($dot,$x,$y,2,2)}
$bg.Save((Join-Path $assets 'background.png'),[System.Drawing.Imaging.ImageFormat]::Png)
$g.Dispose();$bg.Dispose();$gradient.Dispose();$orbit.Dispose();$dot.Dispose()
Write-Output 'Generated original geometric icon and background.'
