param()
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$owner='wl1685542867-afk'
$source="$owner/FieldLink"
$downloads=$source
$gh=if(Test-Path obj/githubcli/bin/gh.exe){(Resolve-Path obj/githubcli/bin/gh.exe).Path}else{(Get-Command gh.exe).Source}
$env:GH_NO_UPDATE_NOTIFIER=1
function Invoke-GitHubCli { & $gh @args; if($LASTEXITCODE){throw "GitHub command failed: $($args[0])"} }
function Ensure-FieldLinkRepo($name,$visibility){
 $record=& $gh repo view $name --json nameWithOwner,visibility 2>$null
 if($LASTEXITCODE){
  Invoke-GitHubCli repo create $name --public --description "随拍单 · 工程现场拍照标注、单据归档及局域网自动回传。Windows / Android / iPhone"
  $record=Invoke-GitHubCli repo view $name --json nameWithOwner,visibility
 }
 $meta=$record|ConvertFrom-Json
 if($meta.nameWithOwner -ne $name -or $meta.visibility -ne $visibility){throw "Unexpected owner or visibility: $name"}
}
if((Invoke-GitHubCli api user --jq .login) -ne $owner){throw 'Sign in to the correct GitHub account first'}
if(git status --porcelain){throw 'Commit the reviewed sources before publishing'}
if($LASTEXITCODE){throw 'Git status failed'}
$files=git ls-tree -r HEAD --name-only
if($LASTEXITCODE -or !$files -or ($files|Where-Object {$_ -match '(?i)\.(pass|key|p12|jks|pfx|cer|pem|jpg|jpeg|exe|zip|apk)$|^(obj|release|stage|vmtest)/'})){throw 'Review source tree before push'}
$version=(Get-Content stage/update.json -Raw|ConvertFrom-Json).version
& .\tests\CheckRelease.ps1
Ensure-FieldLinkRepo $source PUBLIC
$remote="https://github.com/$source.git"
$origin=git remote get-url origin 2>$null
if(!$origin){git remote add origin $remote}elseif($origin -ne $remote){throw 'Unexpected remote'}
$helper='!"'+$gh.Replace('\','/')+'" auth git-credential'
git -c credential.helper= -c "credential.helper=$helper" push -u origin main
if($LASTEXITCODE){throw 'Source push failed'}
$tag="v$version"
Invoke-GitHubCli release create $tag --target (git rev-parse HEAD) -R $downloads --title "随拍单 $version" --notes "Windows 解压完整 ZIP 使用。安卓安装 FieldLink.apk，iPhone 从电脑端扫码添加到主屏幕。更新清单由发布者签名。" --latest "FieldLink-$version.zip" stage/FieldLink.apk stage/release.json
Invoke-GitHubCli release view $tag -R $downloads --json url,assets
