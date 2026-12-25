param([string]$Terrain="$PSScriptRoot/../../../outputs/Terrain_v2",[string]$Destination="$PSScriptRoot/../Temp/BaseGrid")
$ErrorActionPreference="Stop"
Add-Type -AssemblyName System.Drawing
function Read-GridPixels([string]$File,[int]$w,[int]$h) {
 $src=[Drawing.Image]::FromFile($File)
 try{
  if($src.Width%$w -or $src.Height%$h){throw "Unexpected dimensions $File"}
  $bmp=[Drawing.Bitmap]::new($src,$w,$h)
  $lock=$bmp.LockBits([Drawing.Rectangle]::new(0,0,$w,$h),[Drawing.Imaging.ImageLockMode]::ReadOnly,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
  $bytes=[byte[]]::new(4*$w*$h)
  [Runtime.InteropServices.Marshal]::Copy($lock.Scan0,$bytes,0,$bytes.Length)
  $bmp.UnlockBits($lock)
  $bmp.Dispose()
  return ,$bytes
 }finally{$src.Dispose()}
}
$assets=(Resolve-Path "$PSScriptRoot/../Assets").Path
$t=(Resolve-Path $Terrain).Path
Add-Type -Path "$PSScriptRoot/SurfaceGrid.cs"
$manual=[byte[]]::new(2400*1952)
[SurfaceGrid]::Path($manual,5.0,@(0,177,34,178,67,192,128,201,207,211,286,218,348,225,411,214,462,214,530,228,617,251))
[SurfaceGrid]::Path($manual,3.1,@(36,178,35,156,40,105,51,0))
[SurfaceGrid]::Path($manual,4.2,@(210,209,216,158,222,94,235,63,258,52,288,49,342,59,408,70,427,83,427,139,421,213))
[SurfaceGrid]::Path($manual,3.0,@(338,229,336,255,341,315,338,345))
[SurfaceGrid]::Path($manual,3.1,@(471,216,451,267,436,311,421,362,405,392,387,419))
[SurfaceGrid]::Path($manual,4.3,@(387,419,387,452,378,487,374,516,366,558,367,578,361,612,347,648))
[SurfaceGrid]::Path($manual,2.4,@(375,520,400,552,405,588,394,610,348,649))
[SurfaceGrid]::Path($manual,2.1,@(391,440,430,368,462,316,516,246))
$dest=(New-Item -ItemType Directory -Force $Destination).FullName
[SurfaceGrid]::Bake($t,$assets,$dest,$manual,(Read-GridPixels "$t/Ortho.png" 2400 1952),(Read-GridPixels "$t/Angle.png" 600 488),(Read-GridPixels "$t/Support.png" 601 489))
