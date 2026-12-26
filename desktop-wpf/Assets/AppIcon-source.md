# 透明程序图标

- 原稿：[暨南大学官网 SVG](https://www.jnu.edu.cn/_upload/tpl/00/f5/245/template245/images/home/logo2.svg)，2026-10-08 下载，原文件保存为 `AppEmblem.svg`。
- `build-app-icon.ps1` 读取原稿第一个根分组中的校徽矢量路径，排除右侧校名。保留原始颜色和形状，在圆形校徽内部保留白色底色，圆形外部透明。
- `AppIcon.ico` 包含 16、20、24、32、40、48、64、128、256 像素共九种 32 位透明图标。矢量原稿直接按各尺寸渲染，外缘保留半像素以避免裁断。
- 程序文件、WPF 窗口和联网状态尚未确定时的托盘使用 `AppIcon.ico`。页眉继续使用已有官方 PNG。
- `TrayOnline.ico` 和 `TrayOffline.ico` 保留完整校徽，右下角分别是绿勾和红叉。脚本以 256 像素校徽为原稿，在六倍尺寸上绘制角标再缩小，生成 16 到 64 像素、间隔 4 像素的 13 个透明图层。程序直接按系统小图标尺寸选择，避免 GDI+ 重绘 PNG 图层时出现彩色噪点。
- 在仓库根目录运行 `pwsh -File ./desktop-wpf/build-app-icon.ps1` 可重新生成三份 ICO。日常构建直接使用仓库中的文件。
- 用 PowerShell 7 运行 `./desktop-wpf/tests/run-tray-icon-checks.ps1 -Executable <程序路径>`，检查两个角标的全部尺寸、颜色和透明背景，并比对 Windows 读取的图标像素。程序的 `--ui-config-checks <临时目录>` 会保存实际托盘使用的三种图标，给检查脚本加上 `-CaptureDirectory <临时目录>` 可比对绿勾和红叉的实际显示像素。
