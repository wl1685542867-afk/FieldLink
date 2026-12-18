param([switch]$InitKey)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$keyPath=Join-Path $PSScriptRoot 'release-signing.key'
$rsa=[Security.Cryptography.RSACryptoServiceProvider]::new(3072)
$rsa.PersistKeyInCsp=$false
try{
 if($InitKey){
  if((Test-Path $keyPath) -or (Test-Path src/ReleaseKey.cs)){throw 'Release key already configured'}
  [IO.File]::WriteAllBytes($keyPath,[Security.Cryptography.ProtectedData]::Protect($rsa.ExportCspBlob($true),$null,'CurrentUser'))
  $public=$rsa.ToXmlString($false)
  [IO.File]::WriteAllText((Join-Path $pwd 'src/ReleaseKey.cs'),'partial class Desk {const string ReleaseKey="'+$public+'";}')
  return
 }
 $rsa.ImportCspBlob([Security.Cryptography.ProtectedData]::Unprotect([IO.File]::ReadAllBytes($keyPath),$null,'CurrentUser'))
 if(!(Get-Content src/ReleaseKey.cs -Raw).Contains($rsa.ToXmlString($false))){throw 'Wrong release key'}
 $mobile=Get-Content stage/update.json -Raw|ConvertFrom-Json
 $v=$mobile.version
 if($v -notmatch '^\d+\.\d+(\.\d+)?$' -or (Get-Content iphone/version.txt -Raw).Trim() -ne $v -or !(Get-Content src/ReleaseUpdate.cs -Raw).Contains('DesktopVersion="'+$v+'"')){throw 'Versions must match'}
 if((Get-FileHash stage/FieldLink.apk).Hash -ne $mobile.sha256){throw 'Android checksum mismatch'}
 $zip="FieldLink-$v.zip"
 Compress-Archive -Path stage/FieldLink.exe,stage/FieldLink.apk,stage/update.json,stage/使用说明.txt -DestinationPath $zip -Force
 $info=[ordered]@{version=$v;code=$mobile.code;sha256=$mobile.sha256;archive=(Get-FileHash $zip).Hash}
 $payload=[Text.Encoding]::UTF8.GetBytes(($info|ConvertTo-Json -Compress))
 $signature=$rsa.SignData($payload,'SHA256')
 $envelope=@{payload=[Convert]::ToBase64String($payload);signature=[Convert]::ToBase64String($signature)}
 [IO.File]::WriteAllText((Join-Path $pwd 'stage/release.json'),($envelope|ConvertTo-Json -Compress),[Text.Encoding]::ASCII)
 $info
}finally{$rsa.Dispose()}
