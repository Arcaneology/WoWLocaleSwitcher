param(
    [string]$OutExe = ""
)

$ErrorActionPreference = 'Stop'

$root = $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($OutExe)) {
    $OutExe = Join-Path $root 'WoWLocaleSwitcher.exe'
}

$cscCandidates = @(
    'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe',
    'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
)
$csc = $null
foreach ($c in $cscCandidates) {
    if (Test-Path -LiteralPath $c) { $csc = $c; break }
}
if (-not $csc) {
    throw '未找到 .NET Framework 4.x 编译器 (csc.exe)。'
}

# ---------------------------------------------------------------- 生成多尺寸 PNG-in-ICO 应用图标
$assetsDir = Join-Path $root 'assets'
if (-not (Test-Path -LiteralPath $assetsDir)) { New-Item -ItemType Directory -Path $assetsDir | Out-Null }
$icoPath = Join-Path $assetsDir 'app.ico'

Add-Type -AssemblyName System.Drawing

function New-AppIconFile {
    param([string]$TargetPath)
    $sizes = @(256, 64, 48, 32, 16)
    $pngList = New-Object System.Collections.Generic.List[byte[]]

    foreach ($sz in $sizes) {
        $bmp = New-Object System.Drawing.Bitmap($sz, $sz, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
        $g   = [System.Drawing.Graphics]::FromImage($bmp)
        $g.SmoothingMode     = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
        $g.Clear([System.Drawing.Color]::Transparent)

        $pad = [float]($sz * 0.06)
        $w   = [float]($sz - $pad * 2)
        $r   = [float]($w * 0.22)

        # 圆角深蓝渐变底板
        $gp = New-Object System.Drawing.Drawing2D.GraphicsPath
        $gp.AddArc($pad, $pad, $r * 2, $r * 2, 180, 90)
        $gp.AddArc($pad + $w - $r * 2, $pad, $r * 2, $r * 2, 270, 90)
        $gp.AddArc($pad + $w - $r * 2, $pad + $w - $r * 2, $r * 2, $r * 2, 0, 90)
        $gp.AddArc($pad, $pad + $w - $r * 2, $r * 2, $r * 2, 90, 90)
        $gp.CloseFigure()

        $rectF = New-Object System.Drawing.RectangleF($pad, $pad, $w, $w)
        $bgBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
            $rectF,
            [System.Drawing.Color]::FromArgb(255, 16, 42, 82),
            [System.Drawing.Color]::FromArgb(255, 10, 22, 42),
            45.0)
        $g.FillPath($bgBrush, $gp)

        # 金色细描边
        $borderWidth = [Math]::Max(1.0, [float]($sz * 0.04))
        $goldPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 224, 178, 84), $borderWidth)
        $g.DrawPath($goldPen, $gp)

        # 左上“文”（亮青白），右下“A”（战网金）
        $sf = New-Object System.Drawing.StringFormat
        $sf.Alignment     = [System.Drawing.StringAlignment]::Center
        $sf.LineAlignment = [System.Drawing.StringAlignment]::Center

        $fontSizeCn = [Math]::Max(6.0, [float]($sz * 0.36))
        $fontSizeEn = [Math]::Max(6.0, [float]($sz * 0.38))
        $fontCn = New-Object System.Drawing.Font('Microsoft YaHei UI', $fontSizeCn, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
        $fontEn = New-Object System.Drawing.Font('Segoe UI', $fontSizeEn, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)

        $brCn = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 110, 208, 255))
        $brEn = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 245, 204, 106))

        $rectCn = New-Object System.Drawing.RectangleF(([float]($sz * 0.08)), ([float]($sz * 0.10)), ([float]($sz * 0.56)), ([float]($sz * 0.56)))
        $rectEn = New-Object System.Drawing.RectangleF(([float]($sz * 0.38)), ([float]($sz * 0.38)), ([float]($sz * 0.54)), ([float]($sz * 0.54)))
        $g.DrawString('中', $fontCn, $brCn, $rectCn, $sf)
        $g.DrawString('A',  $fontEn, $brEn, $rectEn, $sf)

        $ms = New-Object System.IO.MemoryStream
        $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
        $pngList.Add($ms.ToArray())

        $ms.Dispose(); $brCn.Dispose(); $brEn.Dispose(); $fontCn.Dispose(); $fontEn.Dispose()
        $sf.Dispose(); $goldPen.Dispose(); $bgBrush.Dispose(); $gp.Dispose(); $g.Dispose(); $bmp.Dispose()
    }

    # 写出标准 ICO 头 + 目录 + PNG 数据
    $outMs = New-Object System.IO.MemoryStream
    $bw    = New-Object System.IO.BinaryWriter($outMs)
    $bw.Write([UInt16]0)
    $bw.Write([UInt16]1)
    $bw.Write([UInt16]$sizes.Count)

    $offset = 6 + 16 * $sizes.Count
    for ($i = 0; $i -lt $sizes.Count; $i++) {
        $dim = if ($sizes[$i] -ge 256) { [byte]0 } else { [byte]$sizes[$i] }
        $png = $pngList[$i]
        $bw.Write($dim)
        $bw.Write($dim)
        $bw.Write([byte]0)
        $bw.Write([byte]0)
        $bw.Write([UInt16]1)
        $bw.Write([UInt16]32)
        $bw.Write([UInt32]$png.Length)
        $bw.Write([UInt32]$offset)
        $offset += $png.Length
    }
    for ($i = 0; $i -lt $pngList.Count; $i++) {
        $bw.Write($pngList[$i])
    }
    $bw.Flush()
    [IO.File]::WriteAllBytes($TargetPath, $outMs.ToArray())
    $bw.Dispose(); $outMs.Dispose()
}

Write-Host "生成图标: $icoPath"
New-AppIconFile -TargetPath $icoPath

# ---------------------------------------------------------------- 编译单文件 WinForms EXE
$srcFiles = @(
    (Join-Path $root 'src\AssemblyInfo.cs'),
    (Join-Path $root 'src\Core.cs'),
    (Join-Path $root 'src\MainForm.cs'),
    (Join-Path $root 'src\Program.cs')
)
$manifest = Join-Path $root 'src\app.manifest'

$rspPath = Join-Path $env:TEMP ("wow_locale_switcher_" + [Guid]::NewGuid().ToString("N") + ".rsp")
$rspLines = @(
    '/nologo',
    '/target:winexe',
    '/optimize+',
    '/platform:anycpu',
    '/utf8output',
    ('/win32icon:"' + $icoPath + '"'),
    ('/win32manifest:"' + $manifest + '"'),
    ('/out:"' + $OutExe + '"'),
    '/r:System.dll',
    '/r:System.Core.dll',
    '/r:System.Drawing.dll',
    '/r:System.Windows.Forms.dll',
    '/r:System.Management.dll'
) + ($srcFiles | ForEach-Object { '"' + $_ + '"' })

[IO.File]::WriteAllLines($rspPath, $rspLines, [Text.UTF8Encoding]::new($true))

Write-Host "使用编译器: $csc"
try {
    & $csc ("@" + $rspPath)
    $exitCode = $LASTEXITCODE
} finally {
    Remove-Item -LiteralPath $rspPath -ErrorAction SilentlyContinue
}
if ($exitCode -ne 0) {
    throw "编译失败，退出码: $exitCode"
}

$fi = Get-Item -LiteralPath $OutExe
$sha = (Get-FileHash -LiteralPath $OutExe -Algorithm SHA256).Hash
Write-Host ""
Write-Host ("编译成功 : {0}" -f $fi.FullName) -ForegroundColor Green
Write-Host ("文件大小 : {0:N1} KB ({1} bytes)" -f ($fi.Length / 1KB), $fi.Length)
Write-Host ("SHA256   : {0}" -f $sha)
