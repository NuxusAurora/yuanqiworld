$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$folder = Join-Path $root 'Blender/Characters/PortGuard/References'
New-Item -ItemType Directory -Force -Path $folder | Out-Null
$source = Join-Path $folder 'turnaround.png'
$sheet = [System.Drawing.Bitmap]::new($source)
Write-Output "Sheet $($sheet.Width) x $($sheet.Height)"
# Mechanical extraction only: keep pixels and alpha, preserving the generated source sheet.
$bounds = @(0, 505, 1015, 1390, $sheet.Width)
$names = @('front','back','left','right')
for ($i = 0; $i -lt 4; $i++) {
    $rect = [System.Drawing.Rectangle]::new($bounds[$i], 0, $bounds[$i+1]-$bounds[$i], $sheet.Height)
    $crop = $sheet.Clone($rect, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $canvas = [System.Drawing.Bitmap]::new(1024,1024)
    $graphics = [System.Drawing.Graphics]::FromImage($canvas)
    $graphics.Clear([System.Drawing.Color]::Transparent)
    $scale = 960.0 / $sheet.Height
    $width = [int]($crop.Width*$scale)
    $graphics.DrawImage($crop, [int]((1024-$width)/2),32,$width,960)
    $canvas.Save((Join-Path $folder ($names[$i]+'.png')),[System.Drawing.Imaging.ImageFormat]::Png)
    $graphics.Dispose(); $canvas.Dispose(); $crop.Dispose()
}
$sheet.Dispose()
