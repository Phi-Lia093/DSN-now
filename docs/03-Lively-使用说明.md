# Lively 壁纸：安装与使用

> 交付物：`release/v1.0/DSN-Wallpaper-v1.0-lively.zip`（约 0.38 MB，31 个文件）
> 预览：[wallpaper-dashboard.png](./images/wallpaper-dashboard.png)
> 非官方项目，与 NASA / JPL 无关。
> 另见原生 EXE 版：[04-原生EXE-使用说明.md](./04-原生EXE-使用说明.md)。

---

## 1. 安装

1. 安装 **Lively Wallpaper**（Microsoft Store，或 [GitHub Releases](https://github.com/rocksdanister/lively/releases)）。
2. 打开 Lively，把 `dist/DSN-Wallpaper.zip` 直接拖进窗口；或点 `Add Wallpaper` 选择该 zip。
3. 在壁纸库中右键新条目 → **Set as Wallpaper**。
4. 多显示器：在 Lively 右上角把目标显示器切到**主屏**再应用；本项目只为主屏设计，应用到多屏会在每块屏重复同一内容。
5. 右键库条目 → **Customise**，可调刷新间隔、收发特效、轨道装饰。

> Lively 默认开启**鼠标输入**，因此底部天线可以直接点击；键盘方向键需要到 `Lively 设置 → Wallpaper → Interaction → Wallpaper Input` 打开 Keyboard（参考 [Lively Web Guide IV](https://github.com/rocksdanister/lively/wiki/Web-Guide-IV-:-Interaction)）。

---

## 2. 界面与交互

```text
┌────────────────────────────────────────────────────────────────────┐
│  DSN NOW  [Unofficial]                         ● LIVE · UTC 时间   │
│                                                                    │
│       （左侧留白：给桌面图标的安全区）                               │
│                                          ┌──────────────────────┐  │
│                                          │  FOCUS · 选中目标      │  │
│                                          │  SPACECRAFT 完整字段   │  │
│                                          │  ANTENNA   完整字段    │  │
│                                          │  UP SIGNAL / DOWN     │  │
│                                          │  SIGNAL 完整字段       │  │
│                                          └──────────────────────┘  │
│  MADRID / GOLDSTONE 两站天线（第一行）                               │
│  CANBERRA 天线 + 图例/更新时间（第二行）                             │
└────────────────────────────────────────────────────────────────────┘
```

- **点击任意天线**：右侧切换为该天线及其第一个目标；
- **再次点击同一天线**（多目标任务）：在目标之间循环；
- 右侧顶部的目标缩写也可以点击切换（多目标时出现）；
- 天线选中态：白色线稿 + 白色信号 GIF + 高亮编号，和官网一致；
- 信号特效：直接使用官网 `data_in.gif` / `data_out.gif`，上/下行分别叠在天线上方，选中时切白色版本；
- 空闲天线（`DSN` 占位 / 无目标）自动变暗。

### 右侧信息栏字段

选中真实链路时，按官网顺序完整显示：

- **SPACECRAFT**：NAME、RANGE、ROUND-TRIP LIGHT TIME
- **ANTENNA**：NAME、ACTIVITY、AZIMUTH / ELEVATION、WIND SPEED / MODE（MSPA / ARRAY / DDOR）
- **UP SIGNAL**：SOURCE、FREQUENCY BAND、POWER TRANSMITTED（kW）
- **DOWN SIGNAL**：SOURCE、FREQUENCY BAND、DATA RATE、POWER RECEIVED（dBm + kW 换算）

多目标/多信号时，SOURCE 会按目标分组；无信号时显示 `NO SIGNALS / Setup / Teardown / Tracking`。数值格式与官网一致（`97.90 thousand km`、`0.65 sec`、`2.500 Mb/sec`、`-110 dBm (1.0 × 10⁻¹⁷ kW)`）。

---

## 3. 设置项（Lively Customise）

| 键 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `pollInterval` | slider 5–60 | 5 秒 | 与官网一致；提高可省电 |
| `showSignals` | checkbox | 开 | 关闭后隐藏所有信号 GIF，降低 GPU/CPU |
| `showOrbits` | checkbox | 开 | 关闭左下轨道装饰 |

这些属性通过 `window.livelyPropertyListener(name, value)` 生效，并由 Lively 跨显示器持久化。

---

## 4. 数据与降级

| 情形 | 表现 |
|---|---|
| 正常 | 右上角 `● LIVE`，5 秒刷新 |
| 数据超过 5 分钟未更新 | `● STALE`，仍显示最后一帧 |
| 连续 3 次请求失败 | `● OFFLINE`，显示本地缓存；指数退避重试 |
| 无缓存且断网 | 面板显示 `No selection`，底部天线仍显示结构 |
| 全站无活动 | 目标显示 `NO LINK`，信息栏仍显示天线状态 |
| NASA 维护窗口 | 同上，不会白屏或崩溃 |

- 实时接口：`https://eyes.nasa.gov/dsn/data/dsn.xml?r=...`（5 秒，CORS `*`，带破 CDN 缓存的 `r`）；
- 配置快照：`assets/config.snapshot.xml`（3 站 / 15 天线 / 170 探测器）；
- 上一次成功数据缓存在 `localStorage`，断网时启动仍可显示；
- 配置会尝试从官网静默更新，失败则一直使用快照。

---

## 5. 已知限制

1. **仅主屏设计**：Lively 的多屏布局若选 Duplicate/Span，内容会重复或拉伸；请只应用到主屏。
2. **设计基准 1920×1080**：1366×768 会自动收紧字号并隐藏装饰波形，字段仍然完整；1280×800 也能用，但信息栏会比较紧凑。低于 1280×720 不建议。
3. **桌面图标区域会截获点击**：点击图标所在位置不会落到壁纸上，这是 Windows 桌面机制，不是失效。
4. **三维视图未复刻**：官网的 Java Applet 视图已不可用；本壁纸用天线照片/线稿和轨道装饰替代。
5. **接口非官方**：NASA 不承诺字段与路径稳定；若接口迁移，需要更新 `js/api.js` 中的 URL。
6. **Lively 输入**：鼠标默认可用；键盘左右切换需要手动开启 Keyboard input。
7. **亮度**：为壁纸场景整体压暗；若显示器亮度较低，可在 Lively 里叠加系统亮度/对比度，或改 `css/base.css` 的 `--ink` / `--panel`。

---

## 6. 素材与合规

- 天线线稿、信号 GIF、国旗、配置快照来自 NASA/JPL-Caltech DSN Now 公开资源；
- 不使用 NASA meatball、JPL、DSN 官方 logo 作为应用图标；
- 界面明确标注 `Unofficial`，页脚标注数据来源；
- 代码以仓库 GPL-3.0 发布；NASA 图像与数据遵循其公开使用规范，不暗示 NASA 背书。

---

## 7. 构建与二次开发

> 需要 Python 3；`build_lively.py` 另需 Pillow 生成缩略图。

```powershell
# 1) 从 config.xml 生成前端使用的配置快照
python tools/build_config.py

# 2)（可选）抓一份当前数据，生成 ?demo=1 预览数据
python tools/build_demo_feed.py

# 3) 打包 Lively zip（含 thumbnail.jpg）
python tools/build_lively.py
```

源码结构：

```text
src/wwwroot/
  index.html
  css/base.css        # 变量、外壳、背景、响应式
  css/deck.css        # 两行站点条、天线、官方信号 GIF
  css/panel.css       # 右侧完整信息栏
  js/api.js           # fetch + 超时 + localStorage 缓存
  js/parse.js         # config / dsn.xml → 领域模型
  js/format.js        # 官网同款数值/时间格式
  js/store.js         # 状态、选中、降级
  js/render.js        # keyed 增量渲染
  js/app.js           # 轮询、点击、Lively 属性
  js/config-snapshot.js  # 构建产物
```

调试：直接用 Edge/Chrome 打开 `src/wwwroot/index.html`；加 `?demo=1` 使用内置示例数据（不走网络），加 `?demo=1&probe=1` 会在 `<body data-probe>` 输出关键布局矩形，便于回归。

---

## 8. 更新壁纸

替换 `dist/DSN-Wallpaper/` 后重新拖入 Lively 即可；Lively 会保留同名条目的自定义属性。若更新了 `LivelyProperties.json` 的默认值，需要在 Customise 里点 **Restore Default** 才会同步。
