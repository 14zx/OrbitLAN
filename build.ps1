$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force build | Out-Null
if(!(Test-Path build/OrbitMesh.exe)){& ./build-engine.ps1}
$env:VC=(& "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -find "VC\Auxiliary\Build\vcvars64.bat"|Select-Object -First 1)
& ./adapter-build.cmd
if($LASTEXITCODE){throw 'Adapter compilation failed'}
$v=(Get-Content version.txt -Raw).Trim()
if($v -notmatch '^\d+\.\d+\.\d+$'){throw 'Invalid version'}
"[assembly:System.Reflection.AssemblyVersion(""$v.0"")]"|Set-Content build/Version.cs
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /platform:x64 /target:winexe /r:System.Management.dll /r:System.Security.dll /r:System.Web.Extensions.dll /r:System.IO.Compression.FileSystem.dll /win32icon:Orbit.ico /out:build\OrbitLAN.exe Orbit.cs Startup.cs Instance.cs Network.cs Mesh.cs Dashboard.cs Community.cs Discovery.cs Graphite.cs Orbits.cs SteamSync.cs build\Version.cs
if($LASTEXITCODE){throw 'Compilation failed'}
$iscc="$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
if(!(Test-Path $iscc)){$iscc="${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"}
& $iscc /Qp Orbit.iss
if($LASTEXITCODE){throw 'Setup failed'}
