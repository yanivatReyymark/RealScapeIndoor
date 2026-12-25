param([string]$Terrain="$PSScriptRoot/../../../../outputs/Terrain_v2",[string]$Root="$PSScriptRoot/../../../..",[string]$Output="$PSScriptRoot/../../../../outputs/MultiView")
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
$rootPath=(Resolve-Path $Root).Path
$out=(New-Item -ItemType Directory -Force $Output).FullName
$baseline=(New-Item -ItemType Directory -Force "$out/BaseGrid").FullName
& "$PSScriptRoot/../BakeBaseline.ps1" -Terrain $Terrain -Destination $baseline
Add-Type -Path "$PSScriptRoot/MultiView.cs" -CompilerOptions '/optimize'
$ortho=Read-GridPixels "$Terrain/Ortho.png" 2400 1952
$model=New-Object MultiView
$model.Run($PSScriptRoot,$rootPath,$baseline,$out,$ortho)
Copy-Item "$out/Agreement.bin" "$out/AgreementENU.bin" -Force
foreach($name in 'Material','Confidence','Source','Views','Agreement'){
 if((Get-Item "$out/${name}ENU.bin").Length -ne 4684800){throw "Invalid grid $name"}
}
foreach($name in 'Material','Confidence','Source','Views','Agreement'){
 Copy-Item "$out/${name}ENU.bin" "$PSScriptRoot/../../Assets/StreamingAssets" -Force
}
