# Regenerates Platforms/Android/Resources/drawable/tv_banner.png (320x180 Android TV banner).
Add-Type -AssemblyName System.Drawing
$out = Join-Path $PSScriptRoot '..\Platforms\Android\Resources\drawable\tv_banner.png'

$bmp = New-Object System.Drawing.Bitmap 320, 180
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = 'AntiAlias'
$g.TextRenderingHint = 'AntiAliasGridFit'
$g.Clear([System.Drawing.ColorTranslator]::FromHtml('#512BD4'))

$white  = [System.Drawing.Brushes]::White
$dark   = New-Object System.Drawing.SolidBrush ([System.Drawing.ColorTranslator]::FromHtml('#10102A'))
$yellow = New-Object System.Drawing.SolidBrush ([System.Drawing.ColorTranslator]::FromHtml('#FFD400'))
$violet = New-Object System.Drawing.SolidBrush ([System.Drawing.ColorTranslator]::FromHtml('#7B5CF0'))

# TV with calendar grid (left)
$g.FillRectangle($white, 20, 42, 104, 74)
$g.FillRectangle($dark, 25, 47, 94, 64)
$g.FillRectangle($yellow, 30, 52, 84, 10)
for ($r = 0; $r -lt 3; $r++) {
	for ($c = 0; $c -lt 4; $c++) {
		$brush = if ($r -eq 1 -and $c -eq 1) { $yellow } else { $violet }
		$g.FillRectangle($brush, 30 + $c * 22, 66 + $r * 15, 18, 11)
	}
}
$g.FillRectangle($white, 66, 116, 12, 8)
$g.FillRectangle($white, 50, 124, 44, 5)

# Name (right)
$font = New-Object System.Drawing.Font 'Segoe UI', 28, ([System.Drawing.FontStyle]::Bold), ([System.Drawing.GraphicsUnit]::Pixel)
$fmt = New-Object System.Drawing.StringFormat
$fmt.LineAlignment = 'Center'
$g.DrawString('FamilyWall', $font, $white, (New-Object System.Drawing.RectangleF 136, 0, 184, 180), $fmt)

$g.Dispose()
$bmp.Save((Resolve-Path (Split-Path $out)).Path + '\tv_banner.png', [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
Write-Host "Saved $out"
