# 随拍单 · FieldLink

Windows 照片库、Android 应用和 iPhone 离线网页应用。手机在现场按单据拍照、添加标注和水印，回到原局域网后回传照片。电脑支持查看底图、标签、筛选和批量导出。

## 安装和更新

[最新正式版](https://github.com/wl1685542867-afk/FieldLink/releases/latest) · [安卓安装包](https://github.com/wl1685542867-afk/FieldLink/releases/latest/download/FieldLink.apk)

请选择版本附件中的 FieldLink-版本号.zip，GitHub 自动生成的 Source code 压缩包只包含源码。

Windows 解压整个版本包后启动 FieldLink.exe。安卓安装 FieldLink.apk。iPhone 使用电脑端配对菜单中的专用入口，核对证书并添加到主屏幕。iPhone 不使用 APK。配置说明见压缩包内的使用说明。

- 电脑端和安卓从 GitHub Releases 获取 release.json。更新清单使用独立 RSA 密钥签名，程序内仅保存公钥。安装需要用户确认。
- Android 还支持从已配对电脑升级，安装前核对包名、签名、版本和文件摘要。
- iPhone 从原电脑获取新离线资源。请勿在同步前删除主屏幕入口或清空网站数据。
- 发布渠道只提供软件。个人单据、标注照片、设备配对信息和签名私钥不在仓库中。

## 本地构建

使用 Windows、PowerShell 7、.NET Framework 4.8、JDK 17（目录 jdk17*）、Android API 34 的 android-34/android.jar 和 android-14/ 下的构建工具（aapt、zipalign、lib/d8.jar 和 lib/apksigner.jar）。纯桌面构建用 ./build.ps1 -StageOnly -DesktopOnly。完整构建需要发布者保管的 sign.p12 与 sign.pass。

修改 AndroidManifest.xml 的 versionCode、versionName，并同步修改 ReleaseUpdate.cs 的 DesktopVersion。执行 ./build.ps1 -StageOnly，准备 stage/使用说明.txt，执行 ./pack.ps1、./tests/CheckRelease.ps1。发布清单签名文件 release-signing.key 由 Windows 当前用户保护，请单独备份，勿提交。派生项目须更换仓库地址与两端公钥，独立签名。不要替换已发布应用的密钥。

./test.ps1 -IPhone 使用临时数据库。需要本地 vmtest 下的 roof-base.jpg、roof-marked.jpg、exported14.jpg 三张测试图片和 Playwright、WebKit、Chrome 等依赖。详见 tools/iphone/README.md。仓库不含拍摄素材和本地开发工具。

## 发布和验收

在原签名电脑上使用 GitHub CLI 登录发布者账号，核对已提交的 main 分支，运行 `./publish.ps1` 推送源码并创建正式版。发布后运行 `./tests/CheckRelease.ps1 -Online`，用桌面端的下载逻辑匿名获取最新清单、ZIP 和 APK，核对签名与本地文件，并测试篡改拦截和失败回滚。
