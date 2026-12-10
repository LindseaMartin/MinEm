# Renders all generated game art:
#   Art/treasures/<id>.png, <id>_quirky.png   treasures and their rare oddity twins
#   Art/dig/                                   dig wall stone, back wall, fault and gas overlays
#   Art/icons/<id>.png                         tool, supply and upgrade icons
#   Art/props/<id>.png                         mine objects (crate, shaft, lift, tent...)
#   Art/hats/<id>.png                          hats the player wears (drawn by Characters/hat.gd)
# Run from anywhere (Windows PowerShell):  .\Tools\pixelart\make_art.ps1
# Optional: -Preview <path.png> also saves zoomed contact sheets next to that path.
# Recipes: Treasures.cs, Quirky.cs, Props.cs, Hats.cs; shared helpers in PixelArt.cs and Styles.cs.
param([string]$Preview = "")

$here = $PSScriptRoot
$sources = "PixelArt.cs", "Treasures.cs", "Styles.cs", "Quirky.cs", "Props.cs", "Hats.cs" | ForEach-Object { Join-Path $here $_ }
Add-Type -Path $sources -ReferencedAssemblies System.Drawing
$art = Join-Path $here "..\..\Art"
$png = [System.Drawing.Imaging.ImageFormat]::Png

function Save-All($folder, $items) {
  $dir = Join-Path $art $folder
  New-Item -ItemType Directory -Force $dir | Out-Null
  foreach ($pair in $items) { $pair[1].Save((Join-Path $dir ($pair[0] + ".png")), $png) }
}

function Save-Sheet($items, $name, $scale) {
  if ($Preview -eq "") { return }
  $bitmaps = @($items | ForEach-Object { $_[1] })
  $labels = @($items | ForEach-Object { $_[0] })
  $path = $Preview -replace '\.png$', "_$name.png"
  [PixelArt]::Sheet($path, $bitmaps, $labels, $scale)
}

# Treasures and oddities
$treasures = @([PixelArt]::TreasureIds() | ForEach-Object { ,@($_, [PixelArt]::Treasure($_)) })
$quirky = @([PixelArt]::QuirkyIds() | ForEach-Object { ,@("${_}_quirky", [PixelArt]::Quirky($_)) })
Save-All "treasures" ($treasures + $quirky)

# Dig wall
$dig = @()
foreach ($layer in "tan", "dark", "rock") { foreach ($v in 0..3) { $dig += ,@("${layer}_$v", [PixelArt]::StoneTile($layer, $v)) } }
foreach ($v in 0..3) { $dig += ,@("back_$v", [PixelArt]::BackTile($v)) }
foreach ($v in 0..2) { $dig += ,@("fault_$v", [PixelArt]::FaultOverlay($v)) }
$dig += ,@("gas", [PixelArt]::GasOverlay())
Save-All "dig" $dig

# Icons and mine objects
$icons = @([PixelArt]::IconIds() | ForEach-Object { ,@($_, [PixelArt]::Icon($_)) })
Save-All "icons" $icons
$props = @([PixelArt]::PropIds() | ForEach-Object { ,@($_, [PixelArt]::Prop($_)) })
Save-All "props" $props

# Hats
$hats = @([PixelArt]::HatIds() | ForEach-Object { ,@($_, [PixelArt]::Hat($_)) })
Save-All "hats" $hats

"Wrote $($treasures.Count + $quirky.Count) treasures, $($dig.Count) dig tiles, $($icons.Count) icons, $($props.Count) props, $($hats.Count) hats"

Save-Sheet $dig "dig" 4
Save-Sheet $icons "icons" 6
Save-Sheet $props "props" 5
Save-Sheet $hats "hats" 8
