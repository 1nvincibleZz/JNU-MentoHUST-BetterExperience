# WPF 桌面客户端

`MainWindow.xaml` 与 `Theme.xaml` 定义首页、账号／参数页和控件样式。`Program.cs` 管理交互、页面动画、认证状态与托盘，`ProcessEngineClient.cs` 通过私有匿名管道连接独立 C++ 后台。前端不使用 MFC 界面；认证后台保留 MFC 兼容层。

## 配置与行为

首页「报错反馈」展示本次运行的最近一次错误与最近 40 个关键事件。识别出的错误归纳成固定文案，未知系统提示不复制原文，避免转发账号、网络地址和配置。校区、接入地点、官方锐捷测试结果均为本次运行选填项。复制和保存 TXT 使用同一份预览，点击「刷新日志」才更新事件。清空运行日志或退出程序会清除内存记录，另存的文件不受影响。区域接入提示只描述观察到的错误，无法据此确认校区策略。

正常运行使用 `%LOCALAPPDATA%\MentoHUST.Wpf\Config.ini`，首次没有示例账号。旧配置导入为工作副本，未知项、附加账号字段及无法解码的原密码保留。保存为 UTF-16 LE，保留 `Config.ini.previous`，外部修改冲突时拒绝覆盖。账号编辑只需账号与密码，已有 IP 保留，新账号默认 `0.0.0.0`。

选择已保存的有效账号与 pcap 网卡，后台和驱动就绪后才启用开始认证。旧客户端正在运行时拒绝新认证；退出 WPF 窗口结束本窗口的私有后台，不发送 EAP Logoff，断开按钮才调用原停止流程。

开机登录运行使用当前用户独立的 `MentoHUST.Wpf` Run 值，登记带引号的当前 EXE 绝对路径和 `--startup`。两页复选框同步，确定时写入，取消不写；启动项失败不保存配置，配置失败尝试恢复原启动项及类型，回滚异常明确报告。

“运行后自动认证”在下一次正常启动时生效。程序最多等待 60 秒，确认后台和保存的网卡都已就绪，无需提前获得 IP 或连接互联网。首次启动调用与手动认证相同的 `ToggleAuthenticationAsync`。缺少账号或网卡配置、密码不可读、后台未准备好时会记录原因。手动操作、打开设置、更换选择、关闭窗口会取消等待。检测到另一份客户端时不自动认证。预览和检查入口均禁用真实自动认证。

保存普通设置不改写 Windows 启动路径。只有用户操作过开机运行复选框才同步启动项。若移动了程序，取消勾选后重新勾选，再点击确定即可刷新路径。

认证成功后可等待 500 毫秒再收起到托盘；期间断开、状态改变或手动恢复会取消待执行的收起。手动托盘按钮立即执行。

热点选项默认关闭，保存在 `[WpfOptions] HotspotAfterSuccess`。首次认证成功后等待选定网卡联网，检查热点能力，使用有限查询、结束及等待权限核对 `8021x.exe`，在同一个句柄上结束一次并等待退出，再启动 Windows 移动热点。保留 `RJSuService` 与 MentoHUST 后台，SSID／密码沿用系统设置；自动重连、重复成功或动作失败不重复尝试。关闭和断开取消未完成流程，已经完成的系统动作保留。

## 断网自动重连

`[WpfOptions] AutoReconnect` 默认关闭，`ReconnectDelaySeconds` 默认 30，范围 5–300 秒。首次 Connected 之后启动独立监测，沿用当前会话的账号键和 pcap 网卡键。每 5 秒读取所选适配器的物理链路和 Windows Network List Manager 状态；不探测外部网站，不依据其他网卡的联网状态。只在该网卡曾报告 Internet 后使用 Internet 丢失信号，三次连续失联才进入等待；未知状态和从未报告 Internet 的环境不因 NCSI 而反复重连。

自动重连在网卡链路就绪后才尝试。原引擎恢复时额外保留 90 秒。连续失败后，WPF 重试的等待部分逐步翻倍，最多 300 秒，恢复后重置。立即重试会先复核网卡。手动断开和退出取消监测。首次自动认证后的等待超时或临时失败还可以通过独立的 RetryStartup 选项重试。明确拒绝时暂停并开放手动修改配置。唤醒后只恢复当前会话已有的监测。

## 1.0.4-preview.3 连接状态与排查

首页使用统一浅色界面，顶部展示认证状态、所选网卡联网状态和本次认证时长。环境检测读取所选网卡的 Windows 状态、后台就绪情况、Npcap 和 x86 运行组件版本，并给出排查建议。点击检查更新时才请求独立仓库 GitHub Releases 最新正式版，不上传报告。系统联网状态可能滞后，仅作提示。

托盘保留完整校徽。已认证且 Windows 确认所选网卡联网时显示绿勾，未连接、断网、等待重连或认证失败时显示红叉。等待自动认证、认证进行中或联网状态未知时只显示校徽。鼠标悬停可看具体状态，双击可恢复窗口。图标随检测结果切换，独立于通知设置。勾选 `NotifyChanges` 后，收起到托盘时连续掉线 30 秒才提醒，恢复后提醒一次。系统通知策略可能影响显示。

详细报告保留最近 100 条技术事件和最近错误发生时最多 10 条上下文。Seq 是后台事件序号，State 为客户端状态，EAP RX 为观测到的协议码，Elapsed 是客户端侧耗时，不代表纯网络延迟。JNU-AUTH-005 表示识别到区域拒绝提示，未知原因使用 JNU-AUTH-999。异常只展示类型、HRESULT 与最多五个本程序栈帧。未识别的服务器文本不进入分享内容。原始消息可能包含敏感信息，反馈时请使用预览而非主页截图。

原 `CertFlag` 的 `Reconnect` 字段仍按原格式保存，界面改称“后台探测（分）”，与新选项独立。

维护者在 v1.0.3 上测试过禁用后恢复网卡，自动重新认证成功，状态显示“已认证”，按钮显示“断开认证”。这一结果仅对应当时的电脑和校园网。v1.0.4-preview.2 为显示收到的 EAP 码重新构建了后台，保留原协议源码和认证判断，尚需在校园网实测。

运行 `pwsh -File .\desktop-wpf\tests\run-reconnection-checks.ps1 -OutputDirectory C:\Temp\mentohust-reconnect` 检查策略和取消；单文件程序的 `--ui-reconnect-checks C:\Temp\mentohust-ui-reconnect` 使用模拟后台验证共享 STOP／START 路径与取消按钮，无真实认证或断网。`ReconnectionChecks.exe --probe` 只读显示本机适配器的 Windows 状态。

## 单文件发布

`EmbeddedEngine.cs` 将嵌入的原后台释放到 `%LOCALAPPDATA%\MentoHUST.Wpf\Engine\<SHA256>\MentoHUST.Engine.exe`，先核对已有缓存，损坏时用临时文件原子替换。有效缓存复用，后台字节保持不变；首次准备在工作线程执行。主程序仍通过私有管道调用独立后台，认证核心无需迁移。后台工作目录保持为主程序目录，兼容相对数据包路径。开发构建未嵌入后台时使用同目录 EXE。

运行 `pwsh -File .\desktop-wpf\build-single-file.ps1 -VisualStudioRoot 'D:\MicrosoftVisualStudio'` 即可构建单文件版；也可用 `-EngineExecutable <已构建后台路径>`。输出 ZIP 只包含 `MentoHUST4JNU.exe` 和 `README.txt`，校验清单保留在 ZIP 外。使用者说明来自 `README-user.txt`。

可用 `pwsh -File .\desktop-wpf\tests\run-embedded-engine-checks.ps1 -OutputDirectory C:\Temp\mentohust-embedded -EngineExecutable <后台路径>` 验证释放、字节一致、复用、损坏修复及并发。单文件前端的 `--ui-engine-checks` 使用隔离缓存，不启动真实认证。

## 构建

```powershell
pwsh -File .\desktop-wpf\build-preview.ps1
pwsh -File .\desktop-wpf\build-engine.ps1 -VisualStudioRoot 'D:\MicrosoftVisualStudio'
.\desktop-wpf\bin\EngineTrial\MentoHUST4JNU.exe
```

两个 EXE 位于同一输出目录。前端使用系统 .NET Framework 编译器，不需要 .NET SDK；后台需要 Visual Studio 的 C++／MFC x86 工具链、Windows SDK 和兼容 pcap 驱动。支持通过 `-OutputDirectory` 指定开发输出目录。

`.NET 8 Windows` 工程可通过 `-p:EngineExecutable=<后台绝对路径>` 嵌入已构建后台，可用 `dotnet build desktop-wpf/MentoHUST.Desktop.csproj` 构建，尚未在本机验证。

程序文件、窗口和托盘共用 `Assets/AppIcon.ico`。它包含九种尺寸，从校方 SVG 原稿生成，校徽外部透明。日常构建直接使用已提交的 ICO；重新生成可运行 `pwsh -File .\desktop-wpf\build-app-icon.ps1`。来源与处理方式见 [图标说明](Assets/AppIcon-source.md)。

## 检查

```powershell
.\desktop-wpf\bin\EngineTrial\MentoHUST4JNU.exe --ui-checks C:\Temp\mentohust-ui
.\desktop-wpf\bin\EngineTrial\MentoHUST4JNU.exe --ui-config-checks C:\Temp\mentohust-ui-config
.\desktop-wpf\bin\EngineTrial\MentoHUST4JNU.exe --ui-engine-checks C:\Temp\mentohust-ui-engine
.\desktop-wpf\bin\EngineTrial\MentoHUST4JNU.exe --ui-animation-checks C:\Temp\mentohust-ui-animation
.\desktop-wpf\bin\EngineTrial\MentoHUST4JNU.exe --ui-auto-auth-checks C:\Temp\mentohust-ui-auto-auth
pwsh -File .\desktop-wpf\tests\run-auto-auth-checks.ps1 -OutputDirectory C:\Temp\mentohust-auto-auth
pwsh -File .\desktop-wpf\tests\run-configuration-checks.ps1 -OutputDirectory C:\Temp\mentohust-config -VisualStudioRoot 'D:\MicrosoftVisualStudio'
pwsh -File .\desktop-wpf\tests\run-engine-checks.ps1 -OutputDirectory C:\Temp\mentohust-engine
pwsh -File .\desktop-wpf\tests\run-startup-checks.ps1 -OutputDirectory C:\Temp\mentohust-startup
pwsh -File .\desktop-wpf\tests\run-hotspot-checks.ps1 -OutputDirectory C:\Temp\mentohust-hotspot
```

检查单文件构建产生的后台时，给 `run-engine-checks.ps1` 追加 `-EngineExecutable .\desktop-wpf\bin\SingleFile\native\MentoHUST.Engine.exe`；未指定时检查原开发输出 `bin/EngineTrial`。.NET Framework 检查目录建议使用 `C:\Temp\mentohust-*` 等短路径，避免嵌套缓存路径超过 Windows 的传统长度限制。

UI 检查使用内存或独立临时配置，导出虚构账号的截图，验证编辑、取消、保存、焦点、布局、动画、半秒收起和启动选项。配置兼容性检查使用 68 组虚构密码与原 C++ 函数双向对照，并用旧版 INI 接口读取保存结果。

自动认证检查使用模拟认证客户端与虚拟网卡探测，验证开关关闭、延迟就绪、只执行一次、重复请求、取消、超时、阻塞探测、无效配置与启动失败；界面检查覆盖保存账号／网卡、共享启动路径、打开设置取消等待及手动开始接管。没有真实 START、实际认证包、真实开机登记或热点动作。另据维护者 2026-10-09 的实际使用反馈，Windows 登录后的开机自启动与自动认证已验证通过；此实测结论对应维护者的电脑与校园网环境。

后台检查强制离线，验证配置、无效请求、START 拒绝、状态顺序、停止、正常和异常退出、Job 清理及 stdin EOF。UI 后台检查只连接、验证请求和空闲停止，不发送 START。

启动检查仅写 HKCU 私有 GUID 测试分支，不登记真实开机启动，结束后清理；覆盖路径引号、登记／取消、保存失败回滚、权限失败和其他值保留。热点检查使用模拟动作及独立受限子进程，核对一次执行、取消、结束权限与等待，不操作真实认证或热点。只读热点探测需要显式调用 `HotspotChecks.exe --probe <网卡 GUID>`。

连续 16 次页面往返检查完成后无残留动画变换、变换对象复用，静止时释放页面位图缓存。RenderingTime 间隔是本机观察，不能作为其他机器的帧率保证。自动检查不代替实际认证、DHCP、重连、系统登录启动及热点设备联网验收。

## 文件

- `SessionDraft.cs`、`LegacyConfigurationStore.cs`、`LegacyCodec.cs`：草稿与兼容配置。
- `AdapterCatalog.cs`、`EngineContract.cs`、`ProcessEngineClient.cs`：设备、认证接口和私有后台通信。
- `StartupRegistration.cs`：启动项登记、回滚和内存测试实现。
- `HotspotAfterAuthentication.cs`、`StartHotspot.ps1`：认证后单次热点流程与嵌入式辅助脚本。
- `native/EngineHost.cpp/.h`：原认证核心的隐藏窗口、线程与定时兼容层。
- `Assets/`：高清页眉和素材说明；正式校徽位于 `VS2012/MentoHUST/res/`。

[返回项目说明](../README.md)
