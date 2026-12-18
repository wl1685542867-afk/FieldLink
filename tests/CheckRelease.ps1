param([switch]$Online)
$ErrorActionPreference='Stop'
Set-Location (Split-Path $PSScriptRoot)
& C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /codepage:65001 /r:System.Web.Extensions.dll /out:obj\checkrelease.exe tests\CheckRelease.cs
if($LASTEXITCODE){throw "release test compile failed"}
if($Online){ & .\obj\checkrelease.exe --online }else{ & .\obj\checkrelease.exe }
if($LASTEXITCODE){throw "release test failed"}
