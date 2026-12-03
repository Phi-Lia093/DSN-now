# 原生 EXE：安装与使用

> 交付物：`release/v1.0/DSNWallpaper-v1.0-win-x64.exe`（单文件，72.6 MB）
> 校验和：`release/v1.0/SHA256SUMS.txt`
> 预览：[native-wallpaper.png](./images/native-wallpaper.png)
> 非官方项目，与 NASA / JPL 无关。

---

## 1. 快速开始

1. 下载 `DSNWallpaper-v1.0-win-x64.exe`，放到任意目录。
2. 双击 `DSNWallpaper-v1.0-win-x64.exe`。
3. 程序没有主窗口，会驻留在系统托盘（天线图标）。
4. 壁纸出现在主屏桌面图标下层；约 1–2 秒后加载实时数据。
5. 直接点击壁纸上的天线即可切换目标；也可以右键托盘 → **Open Interactive Panel** 打开交互面板。

> 这是 **self-contained 单文件** 发布：目标机不需要安装 .NET，也不需要 `wwwroot` 文件夹。唯一外部依赖是 **WebView2 Runtime**（Windows 10/11 通常已内置）。

---

## 2. 文件说明

```text
DSNWallpaper.exe      唯一的程序文件（约 72 MB，self-contained）
README.txt            本说明
LICENSE               GPL-3.0
ATTRIBUTION.txt       数据与图像归属
```

前端资源以 zip 形式嵌入 exe，首次运行解压到：

```text
%LOCALAPPDATA%\DSNWallpaper\web\
```

设置、日志、WebView2 缓存位于：

```text
%LOCALAPPDATA%\DSNWallpaper\
  settings.json
  DSNWallpaper.log
  WebView2\
```

---

## 3. 托盘菜单

菜单为英文：

| 菜单项 | 作用 |
|---|---|
| Open Interactive Panel | 打开可点击的交互面板（15 面天线、完整信息栏） |
| Show Wallpaper | 临时移除 / 恢复壁纸层 |
| Pause Refresh | 停止 5 秒轮询；恢复后立即刷新 |
| Settings… | 刷新间隔、收发特效、轨道装饰、开机启动、开发者工具 |
| Start with Windows | 写入/删除 `HKCU\...\Run\DSNWallpaper` |
| Open NASA DSN Now | 跳转官网 |
| Open Data Folder / View Log | 排查问题 |
| About / Exit | 退出后壁纸层移除，桌面恢复原壁纸 |

退出不会修改系统壁纸设置；本项目不调用 `SystemParametersInfo(SPI_SETDESKWALLPAPER)`。

---

## 4. 交互说明

原生壁纸层挂在 `WorkerW` 下、桌面图标层 `SHELLDLL_DefView` 之下，Windows 的图标层会截获鼠标。为此原生版安装了一个**低级鼠标钩子**：

- 页面会把所有可交互元素（15 面天线按钮、目标切换按钮）的 CSS 矩形通过 `chrome.webview.postMessage` 发给宿主；
- 点击时，宿主把屏幕坐标换算成 CSS 坐标，命中这些矩形就把点击转发给 WebView，并吞掉该次点击，避免 Explorer 开始桌面框选；
- 点击 UI 之外（桌面空白、图标、任务栏）会正常放行；
- 只处理**主显示器**内的点击；全屏应用/暂停状态下不转发；
- 因此可以直接在壁纸上点击天线；交互面板作为更完整的替代方案保留。

如果某个点击没有命中，检查 `DSNWallpaper.log` 中的 `Hitmap updated` 和 `Forwarded click` 记录。

---

## 5. 数据与降级

与 Lively 版共用同一套前端资源（已内嵌进 exe）：

- `https://eyes.nasa.gov/dsn/data/dsn.xml`，5 秒轮询，带 `?r=` 破缓存；
- 内置 `config.snapshot.xml`（3 站 / 15 天线 / 170 探测器）；
- 断网时读 `localStorage` 最后一次成功数据；
- 超过 5 分钟显示 `STALE`；连续 3 次失败显示 `OFFLINE`；
- 全屏应用、锁屏/演示模式自动 `pause`（隐藏 WebView + 停止轮询），退出后恢复；
- 启动时后台静默更新配置，失败则一直用快照。

---

## 6. 原生外壳实现要点

| 能力 | 实现 |
|---|---|
| 桌面挂载 | 优先找含 `SHELLDLL_DefView` 的 `WorkerW` 的**下一个** `WorkerW`（本机为 `0xD0026`）；找不到则回退 `Progman` 层，最后回退 `HWND_BOTTOM` 顶层窗口 |
| 窗口 | `WS_CHILD` + `WS_EX_NOACTIVATE` + `WS_EX_TOOLWINDOW`，2 秒校准一次位置 |
| 高 DPI | PerMonitorV2；按 CSS 视口宽度设置 WebView2 `ZoomFactor`，保证 1600px 设计宽度 |
| WebView2 | 虚拟主机 `https://dsn.local/` 映射到解压出的 `%LOCALAPPDATA%\DSNWallpaper\web`；关闭右键菜单/状态栏；禁用遮挡降频 |
| 单文件 | `wwwroot.zip` 作为嵌入资源，启动时按 SHA256 版本解压到 `web\`；发布目录只有 exe |
| 鼠标转发 | `WH_MOUSE_LL` 低级钩子 + 前端 hitmap；命中天线按钮则转发点击并吞掉事件，其余点击放行；仅主屏 |
| Explorer 重启 | 每 2 秒检查父窗口；失效则销毁并重建壁纸窗口 |
| 全屏/锁屏 | `SHQueryUserNotificationState` 检测全屏/演示，暂停轮询 |
| 开机启动 | HKCU Run，值带 `--autostart` |
| 单实例 | `Local\DSNWallpaper` 互斥量 |
| 诊断 | `DSNWallpaper.exe --diagnose` 输出窗口层级到 `diagnose.txt` |
| 挂载测试 | `DSNWallpaper.exe --attach-test` 显示测试层并截图到 `attach-test.png` |
| 交互面板 | `DSNWallpaper.exe --panel` 直接打开面板 |

---

## 7. 本机实测记录

测试机：Windows 10 Pro 22H2 (19045)，2560×1600 @ 200% 缩放，WebView2 156。

- `--diagnose`：`Progman 0x1012E`，DefView 在 `WorkerW 0x802E2` 下，壁纸宿主为下一个 `WorkerW 0xD0026`；
- `--attach-test`：`Strategy=WorkerW`，`Parent=0xD0026`，窗口 `0,0 2560x1600`；显示桌面后可见测试层与桌面图标分层正确；
- 完整壁纸：WebView2 加载 `https://dsn.local/index.html`，实时数据 `LIVE`，5 秒刷新；托盘图标出现；
- 高 DPI：`dpi=192, client=2560, css=1280, zoom=0.80`，页面按 1600 CSS 宽排版，无横向溢出；
- 交互面板：`--panel` 打开，标题栏暗色，布局完整，可点击；
- 鼠标转发：点击壁纸上的 DSS 23 后，Focus 面板切换到 THEMIS C / DSS 23；
- 单文件发布：只有一个 72 MB exe，首次运行自动解压内置前端，无需安装 .NET。

---

## 8. 已知限制

1. **仅主屏**：窗口固定主屏；副屏不渲染，也不转发点击。
2. **“显示桌面”会隐藏壁纸**：WIN+D 会隐藏 WorkerW 子窗口，再按一次恢复；这是系统行为。
3. **接口非官方**：NASA 不承诺字段稳定；迁移时更新内嵌前端后重新发布。
4. **未签名**：首次运行可能触发 SmartScreen，选择“更多信息 → 仍要运行”。
5. **.NET 8 已 EOL**：选择它是为了 Windows 10 Pro 22H2 兼容性；程序 self-contained，不依赖系统 .NET。

---

## 9. 卸载

1. 托盘 → 退出；
2. 删除程序文件夹；
3. 若开过开机启动：设置里关闭，或删除注册表值
   `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\DSNWallpaper`；
4. 可选删除 `%LOCALAPPDATA%\DSNWallpaper`。

---

## 10. 构建

```powershell
# 便携 SDK
$env:DOTNET_ROOT = "D:\DSN-now\tools\dotnet"
$env:PATH = "$env:DOTNET_ROOT;$env:PATH"

# 1) 把前端打包成 embed 资源
python tools\build_wwwroot.py

# 2) 发布 self-contained 单文件
cd src\shell-dotnet
dotnet publish -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true

# 3) 打包：只复制 exe 和四个说明文件
python tools\build_native.py
```

工程结构：

```text
src/shell-dotnet/
  Program.cs            入口、单实例、诊断/测试/面板参数、内嵌资源解压
  TrayAppContext.cs     托盘、菜单、监督器、暂停策略
  WallpaperForm.cs      壁纸层窗口 + WebView2 + hitmap + 点击派发
  MouseForwarder.cs     WH_MOUSE_LL 鼠标转发钩子
  PanelForm.cs          交互面板
  SettingsForm.cs       设置窗口（英文）
  DesktopHost.cs        WorkerW / Progman / HWND_BOTTOM 挂载
  WebViewHost.cs        虚拟主机、设置下发、DPI 缩放
  EmbeddedAssets.cs     wwwroot.zip 解压与版本管理
  NativeMethods.cs      Win32 P/Invoke
  Settings.cs / Autostart.cs / AppIcon.cs / Log.cs
```
