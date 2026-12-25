# ParselAtlas Pro PC Derleme Betiği (Windows .NET Framework 4.8 WPF - Ek Kurulum Gerektirmez)
$ErrorActionPreference = "Stop"

$projectDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$srcDir = Join-Path $projectDir "src"
$assetsDir = Join-Path $projectDir "assets"
$outDir = Join-Path $projectDir "dist"
$icoPath = Join-Path $assetsDir "parselatlas.ico"
$exePath = Join-Path $outDir "ParselAtlasPro-PC.exe"

if (!(Test-Path $assetsDir)) { New-Item -ItemType Directory -Path $assetsDir | Out-Null }
if (!(Test-Path $outDir)) { New-Item -ItemType Directory -Path $outDir | Out-Null }

# 1. Özel parsel harita ikonu (.ico) oluştur
Add-Type -AssemblyName System.Drawing
$bmp = New-Object System.Drawing.Bitmap(64, 64)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.Clear([System.Drawing.Color]::FromArgb(255, 11, 17, 32))

$poly = @(
    (New-Object System.Drawing.PointF(10, 18)),
    (New-Object System.Drawing.PointF(34, 10)),
    (New-Object System.Drawing.PointF(54, 22)),
    (New-Object System.Drawing.PointF(48, 50)),
    (New-Object System.Drawing.PointF(16, 54))
)
$fillBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(75, 56, 189, 248))
$pen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 56, 189, 248), 3.0)
$g.FillPolygon($fillBrush, $poly)
$g.DrawPolygon($pen, $poly)

$pinBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 16, 185, 129))
$g.FillEllipse($pinBrush, 24, 22, 16, 16)
$g.FillEllipse([System.Drawing.Brushes]::White, 29, 27, 6, 6)

$pngStream = New-Object System.IO.MemoryStream
$bmp.Save($pngStream, [System.Drawing.Imaging.ImageFormat]::Png)
$pngBytes = $pngStream.ToArray()

$fs = [System.IO.File]::Create($icoPath)
$bw = New-Object System.IO.BinaryWriter($fs)
$bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]1)
$bw.Write([byte]64); $bw.Write([byte]64); $bw.Write([byte]0); $bw.Write([byte]0)
$bw.Write([uint16]1); $bw.Write([uint16]32)
$bw.Write([uint32]$pngBytes.Length); $bw.Write([uint32]22)
$bw.Write($pngBytes)
$bw.Close(); $fs.Close(); $g.Dispose(); $bmp.Dispose()

# 2. C# WPF Uygulamasını Derle
$fxDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$wpfDir = Join-Path $fxDir "WPF"
$csc = Join-Path $fxDir "csc.exe"

$sources = @(
    (Join-Path $srcDir "Models.cs"),
    (Join-Path $srcDir "CoordinateEngine.cs"),
    (Join-Path $srcDir "GeoAndReportService.cs"),
    (Join-Path $srcDir "TileService.cs"),
    (Join-Path $srcDir "InteractiveMapControl.cs"),
    (Join-Path $srcDir "MainWindow.cs"),
    (Join-Path $srcDir "App.cs")
)

$refs = @(
    "System.dll",
    "System.Core.dll",
    "System.Web.Extensions.dll",
    "System.IO.Compression.dll",
    "System.IO.Compression.FileSystem.dll",
    "System.Xaml.dll",
    "System.Drawing.dll",
    (Join-Path $wpfDir "PresentationFramework.dll"),
    (Join-Path $wpfDir "PresentationCore.dll"),
    (Join-Path $wpfDir "WindowsBase.dll")
)

$argsList = @(
    "/nologo",
    "/target:winexe",
    "/platform:x64",
    "/optimize+",
    "/utf8output",
    "/win32icon:$icoPath",
    "/out:$exePath"
)
foreach ($r in $refs) { $argsList += "/reference:$r" }
foreach ($s in $sources) { $argsList += $s }

Write-Host "Derleniyor: $exePath"
& $csc @argsList
if ($LASTEXITCODE -ne 0) { throw "Derleme başarısız oldu! Çıkış kodu: $LASTEXITCODE" }

Copy-Item $exePath (Join-Path $projectDir "ParselAtlasPro-PC.exe") -Force
Write-Host "Derleme başarılı! Çıktı: $exePath"
