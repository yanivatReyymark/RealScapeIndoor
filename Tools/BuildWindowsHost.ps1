param([string]$Editor="C:/Program Files/Unity/Hub/Editor/6000.3.16f1/Editor",[string]$Output="$PSScriptRoot/../Temp/ExitPlayer")
$ErrorActionPreference="Stop"
$source="$Editor/Data/PlaybackEngines/windowsstandalonesupport/Source/WindowsPlayer"
$msbuild="C:/Program Files/Microsoft Visual Studio/2022/Community/MSBuild/Current/Bin/MSBuild.exe"
New-Item -ItemType Directory -Force $Output|Out-Null
Copy-Item "$source/*" $Output -Recurse -Force
$main="$Output/WindowsPlayer/Main.cpp"
$text=Get-Content $main -Raw
$original="return UnityMain2(hInstance, customDataFolder, lpCmdLine, nShowCmd);"
if(!$text.Contains($original)){throw "Unexpected Unity Windows entry point"}
$replacement=@"
    HHOOK local = SetWindowsHookExW(WH_CBT,OnCreate,nullptr,GetCurrentThreadId());
    const int result = UnityMain2(hInstance, customDataFolder, lpCmdLine, nShowCmd);
    if(local) UnhookWindowsHookEx(local);
    return result;
"@
$include=Get-Content "$PSScriptRoot/ClosingWindow.inl" -Raw
$text.Replace($original,$replacement).Replace('int WINAPI wWinMain',($include+[Environment]::NewLine+'int WINAPI wWinMain'))|Set-Content $main -Encoding ASCII
if(!(Test-Path "$Output/UnityCommon.props")){'<Project xmlns="http://schemas.microsoft.com/developer/msbuild/2003" />' | Set-Content "$Output/UnityCommon.props"}
$project="$Output/WindowsPlayer/WindowsPlayer.vcxproj"
(Get-Content $project -Raw).Replace('<GenerateDebugInformation>true','<GenerateDebugInformation>false')|Set-Content $project
& $msbuild "$Output/WindowsPlayer.sln" /p:Configuration=Master /p:Platform=x64 /v:quiet /nologo
if($LASTEXITCODE){throw "Windows player compilation failed"}
Get-ChildItem "$Output/build/bin" -Recurse -Filter WindowsPlayer.exe




