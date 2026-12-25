$ErrorActionPreference="Stop"
Add-Type -AssemblyName System.Drawing
Add-Type -Path "$PSScriptRoot/Bake.cs" -ReferencedAssemblies System.Drawing.Common,System.Drawing.Primitives,System.Private.Windows.Core,System.Private.Windows.GdiPlus,System.Runtime.InteropServices -CompilerOptions '/optimize'
[TrackBake]::Run((Resolve-Path "$PSScriptRoot/../../Assets/RealScapeIndoor/sitebase.jpg").Path,(Resolve-Path "$PSScriptRoot/../../Assets/StreamingAssets/Gravel").Path)
