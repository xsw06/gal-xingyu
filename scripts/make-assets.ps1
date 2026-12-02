$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$root=Split-Path -Parent $PSScriptRoot
$assets=Join-Path $root 'assets'
New-Item -ItemType Directory -Path $assets -Force | Out-Null
$bg=New-Object System.Drawing.Bitmap 1920,1080;$g=[System.Drawing.Graphics]::FromImage($bg);$g.SmoothingMode='AntiAlias'
$gradient=New-Object System.Drawing.Drawing2D.LinearGradientBrush ([System.Drawing.Point]::new(0,0)),([System.Drawing.Point]::new(1920,1080)),([System.Drawing.Color]::FromArgb(255,24,30,49)),([System.Drawing.Color]::FromArgb(255,56,39,63));$g.FillRectangle($gradient,0,0,1920,1080)
$orbit=New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(32,218,192,148)),2
$g.DrawEllipse($orbit,910,-440,1200,1200);$g.DrawEllipse($orbit,870,-480,1280,1280)
$rand=New-Object System.Random 407
$dot=New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(75,227,217,245))
for($n=0;$n -lt 75;$n++){$x=$rand.Next(1920);$y=$rand.Next(1080);$g.FillEllipse($dot,$x,$y,2,2)}
$bg.Save((Join-Path $assets 'background.png'),[System.Drawing.Imaging.ImageFormat]::Png)
$g.Dispose();$bg.Dispose();$gradient.Dispose();$orbit.Dispose();$dot.Dispose()
Write-Output 'Generated original geometric background; existing launcher icon preserved.'
