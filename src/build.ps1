# Rebuilds Similaun.exe from this folder. Uses only tools that come with Windows.
# -Sealed: for Setup. The text about the author is then only taken from inside the program and cannot be edited any more.
param([string]$Out = "$(Split-Path $PSScriptRoot)\Similaun.exe", [switch]$Sealed)
$ErrorActionPreference = 'Stop'
$src = $PSScriptRoot
Add-Type -AssemblyName System.Drawing

function New-IconImage([int]$size, [switch]$Classic) {
    $bmp = New-Object Drawing.Bitmap $size, $size
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.ScaleTransform($size / 64, $size / 64)
    $p = New-Object Drawing.Drawing2D.GraphicsPath
    $p.AddArc(2, 2, 26, 26, 180, 90); $p.AddArc(36, 2, 26, 26, 270, 90)
    $p.AddArc(36, 36, 26, 26, 0, 90); $p.AddArc(2, 36, 26, 26, 90, 90); $p.CloseFigure()
    # The app's dark teal surface with its accent colour as a fine edge
    $g.FillPath((New-Object Drawing.Drawing2D.LinearGradientBrush (New-Object Drawing.PointF 0, 0), (New-Object Drawing.PointF 0, 64), ([Drawing.Color]::FromArgb(30, 58, 58)), ([Drawing.Color]::FromArgb(9, 14, 15))), $p)
    if ($size -ge 32) { $g.DrawPath((New-Object Drawing.Pen ([Drawing.Color]::FromArgb(92, 196, 187)), 1.6), $p) }
    # The S of the wordmark in six hard rainbow bands: hollow like in the app, solid at small sizes so it stays readable
    $t = [Drawing.PointF[]](@(36, 7), @(33, 17), @(19, 17), @(16.8, 17.6), @(16, 19.5), @(16.8, 21.4), @(19, 22), @(25, 22), @(31, 23), @(35.5, 27), @(37, 34), @(35.5, 41), @(31, 45.5), @(24, 47), @(4, 47), @(7, 37), @(22, 37), @(24.2, 36.4), @(25, 34.5), @(24.2, 32.6), @(22, 32), @(17, 32), @(11, 30.8), @(6.6, 26.5), @(5, 19.5), @(6.8, 12.5), @(11.5, 8.4), @(18, 7) | ForEach-Object { New-Object Drawing.PointF ($_[0] * 0.9 + 3.3), ($_[1] * 0.95 + 6.4) })
    # The plus of Similaun+, next to the S
    $plus = [Drawing.PointF[]](@(44.7, 30), @(50.9, 30), @(50.9, 35.5), @(56.4, 35.5), @(56.4, 41.7), @(50.9, 41.7), @(50.9, 47.2), @(44.7, 47.2), @(44.7, 41.7), @(39.2, 41.7), @(39.2, 35.5), @(44.7, 35.5) | ForEach-Object { New-Object Drawing.PointF $_[0], $_[1] })
    $top = 10.7; $band = 7.2; $n = 0
    foreach ($c in 'FF3B47', 'FF9A1F', 'FFE81F', '2BD45A', '3D8BFF', 'B45CFF') {
        $color = [Drawing.ColorTranslator]::FromHtml("#$c")
        $g.SetClip((New-Object Drawing.RectangleF 0, ($top + $n * $band), 64, $band))
        if ($size -lt 48) { $g.FillPolygon((New-Object Drawing.SolidBrush $color), $t) }
        $pen = New-Object Drawing.Pen $color, $(if ($size -ge 48) { 4.2 } else { 2 }); $pen.LineJoin = 'Miter'
        $g.DrawPolygon($pen, $t); $g.FillPolygon((New-Object Drawing.SolidBrush $color), $plus); $n++
    }
    $g.ResetClip()
    $g.Dispose()
    $m = New-Object IO.MemoryStream
    if ($Classic) {
        # Classic icon bitmap: header, pixels from bottom to top, empty mask
        $d = $bmp.LockBits((New-Object Drawing.Rectangle 0, 0, $size, $size), 'ReadOnly', 'Format32bppArgb')
        $px = New-Object byte[] ($size * $size * 4); [Runtime.InteropServices.Marshal]::Copy($d.Scan0, $px, 0, $px.Length); $bmp.UnlockBits($d)
        $b = New-Object IO.BinaryWriter $m
        $b.Write([int]40); $b.Write([int]$size); $b.Write([int]($size * 2)); $b.Write([int16]1); $b.Write([int16]32); 1..6 | ForEach-Object { $b.Write([int]0) }
        for ($y = $size - 1; $y -ge 0; $y--) { $b.Write($px, $y * $size * 4, $size * 4) }
        $b.Write((New-Object byte[] ([Math]::Ceiling($size / 32) * 4 * $size))); $b.Flush()
    } else { $bmp.Save($m, [Drawing.Imaging.ImageFormat]::Png) }
    $bmp.Dispose()
    , $m.ToArray()
}

$sizes = 16, 20, 24, 32, 40, 48, 64, 96, 128, 256
$images = @{}
foreach ($s in $sizes) { $images[$s] = New-IconImage $s -Classic:($s -lt 256) }
[IO.File]::WriteAllBytes("$src\icon.png", $images[256])
$w = New-Object IO.BinaryWriter ([IO.File]::Create("$src\similaun.ico"))
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
foreach ($s in $sizes) {
    $w.Write([byte]($s % 256)); $w.Write([byte]($s % 256)); $w.Write([uint16]0)
    $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$images[$s].Length); $w.Write([uint32]$offset)
    $offset += $images[$s].Length
}
foreach ($s in $sizes) { $w.Write([byte[]]$images[$s]) }
$w.Close()

# About the author: on the laptop where Similaun+ is built, the personal files next to Similaun.exe go into the program.
# This folder holds the public version (name, links, a short introduction): it goes into Setup and onto GitHub. The photo stays local.
$author = foreach ($n in 'About-the-author.txt', 'About-the-author.jpg') { $f = Join-Path (Split-Path $PSScriptRoot) $n; if (-not $Sealed -and (Test-Path $f)) { "/resource:$f,$n" } elseif (Test-Path "$src\$n") { "/resource:$src\$n,$n" } }
$define = if ($Sealed) { '/define:SEALED' } else { '/define:LOCAL' }

$net = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"; $meta = "$env:WINDIR\System32\WinMetadata"
& "$net\csc.exe" /nologo /target:winexe /optimize+ /codepage:65001 $define $author `
    "/out:$Out.new" "/win32icon:$src\similaun.ico" "/resource:$src\index.html,index.html" "/resource:$src\icon.png,icon.png" `
    "/resource:$src\panels.js,panels.js" "/resource:$src\google.js,google.js" "/resource:$src\gmail.js,gmail.js" "/resource:$src\motion.js,motion.js" /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Security.dll /r:System.Xml.dll /r:System.Xml.Linq.dll `
    /r:System.IO.Compression.dll "/r:$net\System.Runtime.WindowsRuntime.dll" "/r:$net\System.Runtime.dll" "/r:$net\System.Runtime.InteropServices.WindowsRuntime.dll" "/r:$net\System.Threading.Tasks.dll" `
    "/r:$meta\Windows.Foundation.winmd" "/r:$meta\Windows.Data.winmd" "/r:$meta\Windows.Graphics.winmd" "/r:$meta\Windows.Media.winmd" "/r:$meta\Windows.Storage.winmd" "/r:$meta\Windows.Globalization.winmd" `
    "$src\Similaun.cs" "$src\Consent.cs" "$src\Load.cs" "$src\Files.cs" "$src\Office.cs" "$src\Google.cs" "$src\Gmail.cs" "$src\Album.cs" "$src\Pictures.cs" "$src\Performance.cs" "$src\AboutMe.cs"
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
# A running Similaun.exe cannot be overwritten, but it can be moved aside.
if (Test-Path $Out) { Move-Item $Out "$Out.old-$(Get-Date -Format yyyyMMddHHmmss)" }
Move-Item "$Out.new" $Out
Get-ChildItem "$Out.old-*" | ForEach-Object { try { $_.Delete() } catch { } }
# The desktop shortcut shows this file, so a changed icon appears there too
Copy-Item "$src\similaun.ico" "$(Split-Path $Out)\Similaun-plus.ico" -Force
"Built $Out"
