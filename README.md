# MentoHUST For JNU

适用于暨南大学锐捷 6.61 认证环境的 Windows 校园网客户端。基于 [Hjdd14/mentohust-windows-jnu](https://github.com/Hjdd14/mentohust-windows-jnu) 开发，使用 WPF 界面，沿用原有认证核心和账号配置格式。

**[下载 Windows 正式版 v1.1（ZIP）](https://github.com/1nvincibleZz/JNU-MentoHUST-BetterExperience/releases/download/v1.1/MentoHUST4JNU-v1.1.zip)**　·　[发布说明](https://github.com/1nvincibleZz/JNU-MentoHUST-BetterExperience/releases/tag/v1.1)　·　[更新记录](CHANGELOG.md)

下载 `MentoHUST4JNU-v1.1.zip` 并解压，双击 **`MentoHUST4JNU.exe`**。压缩包里只有主程序和 `README.txt`，认证后台已内置。日常使用无需下载 GitHub 自动生成的 `Source code`。

## 第一次连接

1. 插好校园网网线，关闭其他正在认证的客户端。把 ZIP 解压到一个固定文件夹，打开主程序。
2. 进入 **设置 → 账号设置**，填写校园网账号和密码，点击 **添加 / 更新**，再点 **确定**。有旧版配置时也可以在首页点 **导入配置**，选择 `Config.ini`。
3. 回到首页，选择账号和实际接入校园网的网卡。使用网线时一般选择 **以太网**。
4. 点击 **开始认证**。**已认证** 表示通过校园网认证，旁边的 **互联网可用** 表示 Windows 检测到所选网卡已联网。右侧计时显示本次认证时长。

> **从旧版升级**　右键托盘校徽，选择 **退出**，再将新版解压到原文件夹。WPF 版会沿用本机账号和设置。若移动了程序，请在新位置取消勾选 **开机后自动运行**，再重新勾选并点 **确定**，以便更新启动路径。

| 首页 · 认证与联网状态 | 参数设置 · 启动与重连 |
| :---: | :---: |
| ![首页显示已认证、互联网可用和本次连接时长](docs/images/home.png) | ![参数设置中的自动认证、自动重连和托盘提醒](docs/images/settings.png) |

## v1.1 有哪些变化

- **首页** 将认证结果、联网状态和本次认证时长放在顶部，收起窗口后也能通过校徽角标查看连接状态。
- **断网重连** 显示等待时间和重试次数，网卡就绪后可点 **立即重试**。电脑唤醒后会重新检查连接。
- **环境检测和报错反馈** 可以帮你检查运行环境、查看本次错误、复制诊断或保存 TXT。
- 点击首页右下角的 **检查更新** 查询 GitHub 上的最新正式版。程序不会自动下载安装。

## 自动连接与托盘

建议先手动连接成功一次。进入 **设置 → 参数设置**，按需勾选以下选项，再点 **确定**。

| 想要的效果 | 需要勾选的选项 |
| --- | --- |
| 登录 Windows 后自动连校园网 | **开机后自动运行** 和 **运行后自动认证** |
| 手动打开程序时直接连接 | **运行后自动认证** |
| 开机时网卡还没准备好，稍后再试 | 在自动认证的基础上勾选 **首次自动认证暂时失败时继续重试** |
| 成功连接后掉线，自动尝试恢复 | **断网后自动重连** |
| 认证成功后停留半秒，再收起窗口 | **认证成功后最小化到托盘** |
| 程序收起后，持续断网 30 秒和恢复时各提醒一次 | **托盘提醒断网与恢复** |

**重连规则**　默认等待 30 秒，可以调整为 5–300 秒。拔掉网线后会等待网卡恢复，后台正在恢复时可能额外等待约 90 秒。连续失败会逐渐延长等待时间。遇到密码错误、区域限制或账号停用等明确拒绝时会暂停重试。手动断开、取消重连或退出程序后，本次重试停止。

**托盘校徽**　绿勾表示已认证且 Windows 检测到联网，红叉表示未连接、认证失败、断网或等待重连。等待认证、认证中或联网状态未知时只显示校徽。悬停可查看具体状态，双击可打开窗口。通知设置不影响图标变化。

**移动热点**　保留原有的可选功能，详情见设置里的问号。热点名称和密码沿用 Windows 设置，使用时请遵守所在校区的网络规定。

## 连接不上怎么办

先在首页点击 **环境检测**，检查所选网卡、认证后台和运行组件。按提示处理后点击 **重新检测**。

| 现象 | 建议操作 |
| --- | --- |
| 首次使用，提示抓包驱动不可用 | 从 [Npcap 官网](https://npcap.com/#download) 安装驱动并勾选 **Install Npcap in WinPcap API-compatible Mode**。已能正常认证的电脑无需重复安装。 |
| 提示缺少运行库或 DLL | 从 [微软官方下载页](https://learn.microsoft.com/en-us/cpp/windows/latest-supported-vc-redist) 安装 Visual C++ 运行库 **X86** 版。后台为 32 位，即使是 64 位 Windows 也需要 X86 版。 |
| 显示已认证，仍然无法上网 | 检查所选网卡和网线，尝试打开网页。Windows 联网检测可能会有延迟。 |
| 提示当前账号不允许在此区域接入网络 | 先保存反馈，再退出本程序，用同一账号、电脑和网口测试官方锐捷。若两边都提示相同错误，请联系校园网服务中心核实账号和接入区域。 |

### 如何提供报错信息

1. 在退出程序或清空日志前，点击首页的 **报错反馈**。可选填校区、接入地点和官方锐捷测试结果。
2. 点击 **查看详细诊断**，核对预览后选择 **复制完整诊断** 或 **保存为 TXT**。有新的错误时可点 **刷新日志**。
3. 分享前再次确认内容，切勿发送密码、配置文件或含真实账号的首页截图。报告在本机生成，程序不会自动上传。

`JNU-AUTH-005` 等编号用于客户端分类。诊断中的 `EAP RX` 记录实际收到的协议代码。具体接入权限需由学校确认。

<details>
<summary>查看环境检测和报错反馈示例</summary>

以下界面来自离线测试，校区、接入地点和错误场景为示例，不能据此判断某个校区的网络政策。

| 环境检测 | 报错反馈 |
| :---: | :---: |
| ![检测网卡、抓包驱动和运行组件](docs/images/environment.png) | ![区域接入提示及脱敏反馈预览](docs/images/feedback.png) |

</details>

## 从源码构建

普通用户直接下载 [最新正式版](https://github.com/1nvincibleZz/JNU-MentoHUST-BetterExperience/releases/latest) 即可，无需安装开发工具。

在 Windows 上准备 .NET Framework 4.x 编译器、Visual Studio C++ 工具链、MFC x86 和 Windows SDK。将下方的安装路径改为本机路径，在仓库根目录运行以下 PowerShell 命令。

```powershell
pwsh -File .\desktop-wpf\build-single-file.ps1 -VisualStudioRoot 'D:\MicrosoftVisualStudio'
```

构建脚本会先生成认证后台，再将它嵌入主程序。发布包输出到 `desktop-wpf\bin\SingleFile\MentoHUST4JNU-v1.1.zip`。已有同版本后台时，可通过 `-EngineExecutable` 指定文件。

开发时可单独运行 `build-preview.ps1` 与 `build-engine.ps1`。给前端传入 `--preview` 可在内存中预览界面。仓库另附 .NET 8 Windows 工程，可使用 `dotnet build .\desktop-wpf\MentoHUST.Desktop.csproj` 构建。本次发布使用 .NET Framework 构建路径。

- [WPF 构建、功能和检查命令](desktop-wpf/README.md)
- [认证后台桥接与迁移边界](desktop-wpf/MIGRATION.md)
- [界面素材来源](desktop-wpf/Assets/README.md)
- [更新记录](CHANGELOG.md)

原 `VS2012/MentoHUST` 工程与认证核心保留，`references/` 是历史参考。原 Windows MentoHUST 来源见 [Google Code 存档](https://code.google.com/archive/p/mentohust/issues/51)。

## 致谢❤

感谢 :octocat: [Hjdd14/mentohust-windows-jnu](https://github.com/Hjdd14/mentohust-windows-jnu) 的开源。
