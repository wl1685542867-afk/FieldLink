param([switch]$IPhone)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
(Get-Content src\Desk.cs -Raw).Replace("port=38571","port=38681") | Set-Content obj\Desk.cs -Encoding utf8
(Get-Content src\Wire.java -Raw).Replace("PORT=38571","PORT=38681") | Set-Content obj\Wire.java -Encoding utf8
[xml]$mobile=Get-Content -Raw src\AndroidManifest.xml
if((Get-Content iphone/version.txt -Raw).Trim() -ne $mobile.manifest.versionName){throw 'Run build.ps1 -StageOnly to sync iPhone and Android versions'}
$jdk=(Get-Item .\jdk17*\ | Select-Object -First 1).FullName
& C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /codepage:65001 /main:Check /define:PHONE_TEST /out:obj\check.exe /win32icon:src\cloud-camera.ico "/resource:src\res\drawable-nodpi\cloud_camera.png,cloud.png" /r:System.Web.Extensions.dll tests\PhoneNetwork.cs obj\Desk.cs src\ReleaseUpdate.cs src\ReleaseKey.cs /r:System.IO.Compression.dll src\ScrollSurface.cs src\Catalog.cs src\Viewer.cs src\Library.cs src\FolderMenu.cs src\Views.cs src\Selection.cs src\PhotoBatch.cs src\Watermark.cs src\Previews.cs src\StampIndex.cs src\StampPanel.cs src\IPhone.cs src\PhoneQr.cs src\PhoneTls.cs /r:System.Security.dll "/resource:iphone\sw.js,iphone.worker" "/resource:iphone\manifest.webmanifest,iphone.manifest" "/resource:iphone\index.html,iphone.html" "/resource:iphone\app.js,app.js" "/resource:iphone\app.css,app.css" "/resource:iphone\crypto.js,crypto.js" "/resource:iphone\version.txt,iphone.version" "/resource:iphone\LICENSE.txt,iphone.license" "/resource:src\res\drawable-nodpi\huashi.png,huashi.png" tests\Check.cs
if($LASTEXITCODE){throw 'compile'}
& "$jdk\bin\javac" -encoding UTF-8 -d obj obj\Wire.java tests\Check.java src\SheetProgress.java tests\CheckProgress.java src\Watermark.java
if($LASTEXITCODE){throw "compile"}
& "$jdk\bin\java" -cp obj cn.fieldlink.snap.CheckProgress
if($LASTEXITCODE){throw 'compile'}
# Host-side regression for the Android save path. Use Java2D in place of Android Bitmap.
$main=Get-Content src/Main.java -Raw
$sync=Get-Content src/Sync.java -Raw
$methods=$main.Substring($main.IndexOf(' byte[] encode('),$main.IndexOf(' public void onBackPressed()')-$main.IndexOf(' byte[] encode('))
$save=$sync.Substring($sync.IndexOf(' static void save('),$sync.IndexOf(' static boolean enabled(')-$sync.IndexOf(' static void save('))
# Windows File.renameTo cannot replace an existing destination as Android does.
$save=$save.Replace('if(!t.renameTo(f))throw new IOException();','Files.move(t.toPath(),f.toPath(),StandardCopyOption.REPLACE_EXISTING,StandardCopyOption.ATOMIC_MOVE);')
$check=(Get-Content tests/SaveCheck.java.in -Raw).Replace('/*SYNC_SAVE*/',$save).Replace('/*MAIN_SAVE*/',$methods)
[IO.File]::WriteAllText((Join-Path (Get-Location) 'obj/SaveCheck.java'),$check)
& "$jdk\bin\javac" -encoding UTF-8 -d obj obj\SaveCheck.java src\Watermark.java
if($LASTEXITCODE){throw "compile save"}
& "$jdk\bin\java" '-Dfile.encoding=UTF-8' '-Djava.awt.headless=true' -cp obj cn.fieldlink.snap.SaveCheck
if($LASTEXITCODE){throw 'Android save check failed'}

$p=Start-Process .\obj\check.exe -WindowStyle Hidden -RedirectStandardOutput obj\root.txt -PassThru
try {
 for($i=0;$i -lt 650;$i++){
  Start-Sleep -Milliseconds 100
  if($p.HasExited){if(Test-Path obj/test-failure.txt){Get-Content obj/test-failure.txt};if($folder -and (Test-Path (Join-Path $folder checks113))){Get-Content (Join-Path $folder checks113)};throw "test process exited $($p.ExitCode)"}
  $folder=Get-Content obj\root.txt -First 1
  if($folder -and (Test-Path (Join-Path $folder ready))) {break}
 }
 if($folder -and (Test-Path (Join-Path $folder checks113))){Get-Content (Join-Path $folder checks113)}
 if($folder -and (Test-Path (Join-Path $folder checks116))){Get-Content (Join-Path $folder checks116)}
 if($folder -and (Test-Path (Join-Path $folder checks120))){Get-Content (Join-Path $folder checks120)}
 if($folder -and (Test-Path (Join-Path $folder checks119))){Get-Content (Join-Path $folder checks119)}
 if($folder -and (Test-Path (Join-Path $folder checks115))){Get-Content (Join-Path $folder checks115)}
 if($folder -and (Test-Path (Join-Path $folder checks114))){Get-Content (Join-Path $folder checks114)}
 if($folder -and (Test-Path (Join-Path $folder checks110))){Get-Content (Join-Path $folder checks110)}
 if(!$folder -or !(Test-Path (Join-Path $folder ready))){throw "desktop tests did not finish"}
 $folder=Get-Content obj\root.txt -First 1
 if(!$folder){throw 'server failed'}
 & "$jdk\bin\java" -cp obj cn.fieldlink.snap.Check $folder
 if($LASTEXITCODE){throw 'test failed'}
 if($IPhone){
  $oldNodePath=$env:NODE_PATH
  $oldBrowserPath=$env:PLAYWRIGHT_BROWSERS_PATH
  try{
   $env:NODE_PATH="$(Join-Path $PSScriptRoot 'obj\webdeps\node_modules');$oldNodePath;$env:USERPROFILE\.cache\codex-runtimes\codex-primary-runtime\dependencies\node\node_modules"
   if(Test-Path obj\webkit){$env:PLAYWRIGHT_BROWSERS_PATH=Join-Path $PSScriptRoot 'obj\webkit'}
   & node.exe tests/CheckPhone.cjs $folder
   if($LASTEXITCODE){throw 'iPhone legacy check failed'}
   & node.exe tests/CheckOffline.cjs $folder
  }finally{$env:NODE_PATH=$oldNodePath;$env:PLAYWRIGHT_BROWSERS_PATH=$oldBrowserPath}
  if($LASTEXITCODE){throw 'WebKit iPhone check failed'}
 }
} finally {
 if($folder){New-Item -ItemType File -Path (Join-Path $folder stop) | Out-Null}
 if(!$p.WaitForExit(3000)){$p.Kill()}
}





