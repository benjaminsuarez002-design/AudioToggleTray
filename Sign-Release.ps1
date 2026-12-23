param([string]$Directory = (Join-Path $PSScriptRoot '..\..\outputs'))
$ErrorActionPreference='Stop'
$cp=[Security.Cryptography.CspParameters]::new(24); $cp.KeyContainerName='AudioToggleTrayRelease2026'; $cp.Flags=[Security.Cryptography.CspProviderFlags]::UseExistingKey
$key=[Security.Cryptography.RSACryptoServiceProvider]::new(3072,$cp)

if($key.ToXmlString($false) -ne (Get-Content "$PSScriptRoot\public.xml" -Raw).Trim()){throw 'Clave incorrecta'}
$exe=Join-Path $Directory 'AudioToggleTray.exe'
$version=[Reflection.AssemblyName]::GetAssemblyName($exe).Version
$hash=[Convert]::ToBase64String([Security.Cryptography.SHA256]::Create().ComputeHash([IO.File]::ReadAllBytes($exe)))
$manifest=[Text.Encoding]::ASCII.GetBytes("$version $hash")
[IO.File]::WriteAllBytes((Join-Path $Directory 'version.txt'),$manifest)
[IO.File]::WriteAllBytes((Join-Path $Directory 'version.sig'),$key.SignData($manifest,'SHA256'))
