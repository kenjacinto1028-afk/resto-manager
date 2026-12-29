# Cuts the coffee cup out of the logo and saves it as the app's icon.
Add-Type -AssemblyName System.Drawing
$root = (Resolve-Path "$PSScriptRoot\..\..").Path
$logo = [System.Drawing.Image]::FromFile("$root\Assets\_Game\Resources\UI\Logo\logo.png")
$icon = New-Object System.Drawing.Bitmap 600, 600
$g = [System.Drawing.Graphics]::FromImage($icon)
$g.DrawImage($logo, (New-Object System.Drawing.Rectangle 0, 0, 600, 600), (New-Object System.Drawing.Rectangle 1244, 372, 600, 600), [System.Drawing.GraphicsUnit]::Pixel)
# the last letters of "Isometric" reach into the top left corner: wipe them
$g.CompositingMode = [System.Drawing.Drawing2D.CompositingMode]::SourceCopy
$g.FillRectangle((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::Transparent)), 0, 0, 222, 199)
$g.FillRectangle((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::Transparent)), 0, 370, 19, 150)
$g.Dispose()
$icon.Save("$root\Assets\_Game\Editor\AppIcon.png", [System.Drawing.Imaging.ImageFormat]::Png)
$icon.Dispose(); $logo.Dispose()
