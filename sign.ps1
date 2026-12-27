param([switch]$Init)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$p=New-Object System.Security.Cryptography.CspParameters(24)
$p.KeyContainerName='OrbitLAN-14zx-release-v1'
$p.Flags=[Security.Cryptography.CspProviderFlags]::UseNonExportableKey
if(!$Init){ $p.Flags= [Security.Cryptography.CspProviderFlags]::UseExistingKey}
$key=New-Object Security.Cryptography.RSACryptoServiceProvider(3072,$p)
if($Init){$key.ToXmlString($false);exit}
if(!(Get-Content Startup.cs -Raw).Contains($key.ToXmlString($false))){throw 'Wrong signing key'}
$v=(Get-Content version.txt -Raw).Trim()
$sha=(Get-FileHash build/OrbitLAN-Setup.exe).Hash
$body="$v|$sha"
$sig=$key.SignData([Text.Encoding]::ASCII.GetBytes($body),'SHA256')
[IO.File]::WriteAllText("$PSScriptRoot\build\update.txt","$body|"+[Convert]::ToBase64String($sig))


