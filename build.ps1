param([switch]$StageOnly,[switch]$DesktopOnly)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$env:JAVA_HOME=(Get-Item .\jdk17*\ | Select-Object -First 1).FullName.TrimEnd('\')
$env:Path="$env:JAVA_HOME\bin;$env:Path"
# Keep the iPhone payload in the desktop executable on the same mobile release as the APK.
[xml]$mobile=Get-Content -Raw src\AndroidManifest.xml
$mobileVersion=[string]$mobile.manifest.versionName
if($mobileVersion -notmatch '^\d+\.\d+(\.\d+)?$'){throw 'Invalid mobile version'}
if(!(Test-Path iphone\version.txt) -or (Get-Content iphone\version.txt -Raw).Trim() -ne $mobileVersion){
 [IO.File]::WriteAllText((Join-Path $PSScriptRoot 'iphone\version.txt'),$mobileVersion,[Text.Encoding]::ASCII)
}
if(!$DesktopOnly -and (Test-Path release\update.json)){
 $previousMobile=Get-Content release\update.json -Raw | ConvertFrom-Json
 if(([version]$mobileVersion -lt [version]$previousMobile.version) -or ($mobileVersion -ne $previousMobile.version -and [int]$mobile.manifest.versionCode -le $previousMobile.code)){throw 'Increment Android versionCode with each mobile release'}
}
function Invoke-BuildStep($exe) { & $exe @args; if($LASTEXITCODE){throw "$exe failed"} }
New-Item -ItemType Directory -Force stage,obj,obj\classes14 | Out-Null
if(!(Test-Path stage\FieldLink.exe) -or (Get-ChildItem src\*.cs,iphone\* -File | Sort-Object LastWriteTime -Descending | Select-Object -First 1).LastWriteTime -gt (Get-Item stage\FieldLink.exe).LastWriteTime){
 Invoke-BuildStep C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /codepage:65001 /target:winexe /out:stage\FieldLink.exe /win32icon:src\cloud-camera.ico "/resource:src\res\drawable-nodpi\cloud_camera.png,cloud.png" /r:System.Web.Extensions.dll src\Desk.cs src\ReleaseUpdate.cs src\ReleaseKey.cs /r:System.IO.Compression.dll src\ScrollSurface.cs src\Catalog.cs src\Viewer.cs src\Library.cs src\FolderMenu.cs src\Views.cs src\Selection.cs src\PhotoBatch.cs src\Watermark.cs src\Previews.cs src\StampIndex.cs src\StampPanel.cs src\IPhone.cs src\PhoneQr.cs src\PhoneTls.cs /r:System.Security.dll "/resource:iphone\sw.js,iphone.worker" "/resource:iphone\manifest.webmanifest,iphone.manifest" "/resource:iphone\index.html,iphone.html" "/resource:iphone\app.js,app.js" "/resource:iphone\app.css,app.css" "/resource:iphone\crypto.js,crypto.js" "/resource:iphone\version.txt,iphone.version" "/resource:iphone\LICENSE.txt,iphone.license" "/resource:src\res\drawable-nodpi\huashi.png,huashi.png"
}
if($DesktopOnly){
 if(!$StageOnly){Copy-Item stage\FieldLink.exe -Destination release -Force}
 return
}
$jar="android-34\android.jar"
Invoke-BuildStep javac -encoding UTF-8 -source 8 -target 8 -bootclasspath "$jar;android-14\core-lambda-stubs.jar" -d obj\classes14 (Get-ChildItem src\*.java).FullName
Invoke-BuildStep jar cf obj\classes14.jar -C obj\classes14 .
Invoke-BuildStep java -cp android-14\lib\d8.jar com.android.tools.r8.D8 --min-api 26 --lib $jar --output obj obj\classes14.jar
Invoke-BuildStep .\android-14\aapt.exe package -f -M src\AndroidManifest.xml -S src\res -I $jar -F obj\raw.apk
Invoke-BuildStep jar uf obj\raw.apk -C obj classes.dex
Invoke-BuildStep .\android-14\zipalign.exe -f 4 obj\raw.apk obj\aligned.apk
if(!(Test-Path sign.p12)){throw 'Original signing key required'}
Invoke-BuildStep java -jar android-14\lib\apksigner.jar sign --ks sign.p12 --ks-pass file:sign.pass --out stage\FieldLink.apk obj\aligned.apk
Invoke-BuildStep java -jar android-14\lib\apksigner.jar verify --verbose stage\FieldLink.apk
[xml]$manifest=Get-Content -Raw src\AndroidManifest.xml
@{code=[int]$manifest.manifest.versionCode;version=$manifest.manifest.versionName;sha256=(Get-FileHash stage\FieldLink.apk).Hash} | ConvertTo-Json -Compress | Set-Content stage\update.tmp -Encoding ascii
Move-Item -Force stage\update.tmp stage\update.json



if(!$StageOnly){
 New-Item -ItemType Directory -Force release | Out-Null
 if(!(Test-Path release\FieldLink.exe) -or (Get-FileHash stage\FieldLink.exe).Hash -ne (Get-FileHash release\FieldLink.exe).Hash){
  Copy-Item stage\FieldLink.exe -Destination release -Force
 }
 Copy-Item stage\FieldLink.apk,stage\FieldLink.apk.idsig,stage\update.json -Destination release -Force
}


