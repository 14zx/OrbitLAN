param([string]$Source = "$PSScriptRoot/build/porthole-src")
$ErrorActionPreference="Stop"
$patch=Join-Path $PSScriptRoot 'engine/orbit.patch'
if(!(Test-Path $Source)){throw 'Clone Porthole v4.0.0 with submodules into build/porthole-src first. See README.'}
if((git -C $Source rev-parse HEAD) -ne 'e4d688ea86fe8cbe60d858334f00e6cec7ff76c2'){throw 'Unexpected upstream version'}
if(!(git -C $Source diff --name-only)){
 git -C $Source apply $patch
 if($LASTEXITCODE){throw 'Patch failed'}
}
git -C $Source apply --reverse --check $patch
if($LASTEXITCODE){throw 'Source does not match Orbit patch'}
Push-Location $Source
try{
 $env:CARGO_PROFILE_RELEASE_LTO="false"
 $env:CARGO_PROFILE_RELEASE_DEBUG="0"
 $env:CARGO_PROFILE_RELEASE_OPT_LEVEL="1"
 $env:CARGO_PROFILE_RELEASE_CODEGEN_UNITS="64"
 cargo build --locked --release -p porthole-app
 if($LASTEXITCODE){throw 'Rust build failed'}
 Copy-Item target/release/porthole.exe "$PSScriptRoot/build/OrbitMesh.exe"
 Copy-Item crates/porthole-app/assets/third-party-licenses.txt "$PSScriptRoot/build/mesh-licenses.txt"
}finally{Pop-Location}
