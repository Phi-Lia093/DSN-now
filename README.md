# DSN Now Wallpaper

把 [NASA/JPL DSN Now](https://eyes.nasa.gov/apps/dsn-now/dsn.html) 的实时深空网络状态复刻到 Windows 桌面壁纸。

> **非官方项目**，与 NASA / JPL 无关。数据来自 NASA/JPL-Caltech Deep Space Network 公开接口。

**v1.0** · Windows 单文件 exe + Lively 网页壁纸 · 全英文界面

![壁纸预览](docs/images/wallpaper-dashboard.png)

## 两种安装方式

### 1. 原生 EXE（推荐）

- 下载：[release/v1.0/DSNWallpaper-v1.0-win-x64.exe](release/v1.0/DSNWallpaper-v1.0-win-x64.exe)（单文件，72.6 MB）
- 校验和：[SHA256SUMS.txt](release/v1.0/SHA256SUMS.txt)
- 双击运行；前端资源已内嵌，无需 `wwwroot` 文件夹；
- self-contained，无需安装 .NET；只需要 WebView2 Runtime（Win10/11 通常已内置）；
- 英文界面（托盘菜单、设置、提示）；
- 直接点击壁纸上的天线即可切换目标（低级鼠标钩子，仅主屏）；
- 说明：[docs/04-原生EXE-使用说明.md](docs/04-原生EXE-使用说明.md)

### 2. Lively 网页壁纸

- 安装包：[release/v1.0/DSN-Wallpaper-v1.0-lively.zip](release/v1.0/DSN-Wallpaper-v1.0-lively.zip)（0.38 MB，拖进 Lively）
- 说明：[docs/03-Lively-使用说明.md](docs/03-Lively-使用说明.md)
- Lively 默认开启鼠标输入，壁纸上的天线可以直接点击。

## 功能

- 主屏 dashboard：左侧图标安全区，右侧完整信息栏，底部两行站点条；
- 官方天线线稿 + 官方收发信号 GIF，选中态切白色版本；
- 点击天线切换目标，多目标任务循环；
- 完整字段：SPACECRAFT（NAME / RANGE / RTLT）、ANTENNA（NAME / ACTIVITY / AZ / EL / WIND / MODE）、UP SIGNAL（SOURCE / BAND / POWER）、DOWN SIGNAL（SOURCE / BAND / RATE / POWER）；
- 5 秒刷新、`LIVE / STALE / OFFLINE` 降级、本地缓存；
- 原生版：英文界面、单文件 exe、托盘、设置、开机启动、全屏/锁屏暂停、Explorer 重启恢复、高 DPI 自适应、壁纸层鼠标转发（仅主屏）。

## 文档

| 文档 | 内容 |
|---|---|
| [01-DSN-Now-逆向分析](docs/01-DSN-Now-逆向分析.md) | 页面结构、数据接口、XML 字段、渲染逻辑、视觉规范、可复刻性评估 |
| [02-实现计划](docs/02-实现计划.md) | 技术选型、壁纸版式、数据层/渲染层设计、Win32 外壳、里程碑、风险与验收 |
| [03-Lively-使用说明](docs/03-Lively-使用说明.md) | Lively 安装、点击交互、设置项、降级行为、限制、构建 |
| [04-原生EXE-使用说明](docs/04-原生EXE-使用说明.md) | 原生版安装、托盘、交互面板、高 DPI、诊断、构建、卸载 |

## 核心结论

- 实时数据：`https://eyes.nasa.gov/dsn/data/dsn.xml`，5 秒轮询，约 7 KB，`Access-Control-Allow-Origin: *`；
- 静态字典：`https://eyes.nasa.gov/apps/dsn-now/config.xml`（3 站 / 15 天线 / 170 探测器）；
- 官网用 `?r=floor(epoch/5000)` 破 CDN 的 `max-age=3600` 缓存，复刻时必须保留；
- 版式：70% 三站天线阵列 + 30% 详情侧栏，选中态靠切换 blue/white 线稿图；
- 壁纸化需要重新排版（图标安全区、低亮度、5 秒增量更新），不能直接照搬网页；
- 原生外壳使用 WorkerW 挂载，找不到时回退 Progman 层 / HWND_BOTTOM。

## 目录

```text
docs/                 分析、计划、安装说明、预览图
release/v1.0/         v1.0 发布物（单文件 exe、Lively zip、校验和、发布说明）
src/wwwroot/          前端源码（HTML/CSS/JS + 官方素材）
src/lively/           LivelyInfo.json / LivelyProperties.json
src/shell-dotnet/     .NET 8 WinForms + WebView2 原生外壳
tools/                config 快照、demo 数据、Lively/原生打包脚本
dist/                 本地构建产物（gitignored）
_analysis/            分析期临时资料（gitignored）
```

## 构建

> 需要 .NET 8 SDK（本项目使用便携版 `tools/dotnet`）与 Python 3；Lively 缩略图需要 Pillow。

```powershell
# 前端数据
python tools/build_config.py
python tools/build_demo_feed.py     # 可选：?demo=1 预览

# Lively 包
python tools/build_lively.py

# 原生 exe（单文件，前端内嵌）
$env:DOTNET_ROOT = "D:\DSN-now\tools\dotnet"
$env:PATH = "$env:DOTNET_ROOT;$env:PATH"
python tools/build_wwwroot.py
dotnet publish src\shell-dotnet -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true
python tools/build_native.py
```

本地调试：直接用 Edge/Chrome 打开 `src/wwwroot/index.html`；`?demo=1` 使用内置示例数据，`?demo=1&probe=1` 输出布局矩形。

## 下一步

1. 多显示器支持（当前严格只渲染主屏）；
2. classic / minimal 主题；
3. 更细的鼠标转发策略（例如桌面图标避让）；
4. 可选：安装包 / 代码签名（当前明确不做，只发单文件 exe）。
