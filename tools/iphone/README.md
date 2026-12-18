# 随拍单移动版发布

手机功能更新时一起检查 Android 原生界面和 iPhone 主屏幕网页的实现。两端共用桌面接收器的单据、标注底图、版本修订号和水印格式。两套界面独立实现，新增功能需要分别修改与验证。

在 FieldLink 目录执行以下步骤。

1. 修改 src/AndroidManifest.xml 的 versionName 和递增的 versionCode。build.ps1 会把移动版本号同步写入 iphone/version.txt，电脑端内嵌 iPhone 静态资源。电脑版本标题在 src/Desk.cs。
2. 执行 .\build.ps1 -StageOnly 生成电脑端、已签名 APK 和 update.json。不要把签名密钥加入发布包。
3. 执行 .\test.ps1 -IPhone 验证手机到电脑的真实本机通信、二维码、WebKit、断开局域网、照片重传、桌面分类和水印。测试使用临时照片库和端口 38681、38682、38683。CheckOffline.cjs 验证本机证书链、WebKit 与 Chrome 在服务停止时两次冷启动、标注保存、恢复后自动上传及去重。用 JPEG 注入相机输入，另需在 iPhone 实测证书指纹、相机权限、局域网访问、主屏幕安装、飞行模式重启及后台恢复。每次发布前递增版本号以切换离线缓存。
4. 关闭电脑端后将 stage 下的 FieldLink.exe、FieldLink.apk 和 update.json 连同更新后的说明一起部署。原地址不变时 iPhone 可从侧栏检查更新，Android 可按原流程内升级。

## 依赖

正常构建无需联网。iphone/crypto.js 为打包后的 @noble/ciphers 和 @noble/hashes，MIT 许可嵌入桌面端 /license。tools/iphone 保留 bundle.js 和锁文件。如需重建依赖，在 Windows 工程目录将 tools/iphone 的 package.json、package-lock.json、bundle.js 复制到 obj/webdeps，执行 npm ci --prefix obj/webdeps --ignore-scripts。再执行 obj\webdeps\node_modules\@esbuild\win32-x64\esbuild.exe obj/webdeps/bundle.js --bundle --minify --target=safari15 --outfile=iphone/crypto.js，更新相应 LICENSE。测试额外使用本机 Playwright 和其 WebKit 浏览器，可通过 NODE_PATH 指定 Playwright 模块，测试会优先使用 obj/webkit 内已安装的浏览器。
