# DSN Now 逆向分析

> 目标页面：<https://eyes.nasa.gov/apps/dsn-now/dsn.html>
> 分析时间：2026-12-03（UTC）／取样时页面数据时间 10:53 UTC
> 结论只基于公开可访问的页面、脚本与数据接口；未做任何侵入式测试。

---

## 0. 一句话结论

DSN Now 是一个**纯前端静态页**（jQuery + 手写 DOM 模板）：

1. 启动时拉一次 `config.xml`，拿到 3 个站点、15 面天线、170 个探测器的名称/类型/缩略图开关；
2. 之后**每 5 秒**串行轮询 `https://eyes.nasa.gov/dsn/data/dsn.xml`（带 `?r=` 时间戳破缓存），整份 XML 只有 ~7 KB；
3. 用 XML 里的 `station / dish / upSignal / downSignal / target` 重建三行天线阵列和右侧详情面板；
4. 天线图、信号波纹都是静态 PNG + 循环 GIF；选中态只是换一张白色的图；
5. 缩略图另有后端接口 `/dsn/dish/DSSxx_{az}_{el}_{minutes}.png`，按方位角 15°、仰角 10°、UTC 日内分钟 15 分钟量化取图。

因此"复刻"的难点不在数据，而在**版式、状态机与壁纸场景下的功耗/遮挡处理**。

---

## 1. 页面与静态资源结构

主文档 `dsn.html`（约 9 KB）只包含骨架，内容全部由 JS 注入：

```text
dsn.html
├── config.js                # 4 行配置：config.xml / dsn.xml / 地图 / 缩略图 的 URL
├── javascripts/
│   ├── jquery-3.7.1.min.js
│   ├── sites.js             # 数据层：加载 config.xml + dsn.xml、解析、选择状态
│   ├── main.js              # 渲染层：拼 HTML、格式化、缩略图、详情面板
│   ├── mb_utils.js          # touch/click 兼容、移动端判断
│   ├── timeformat.js        # 站点本地时间格式化（12 小时制）
│   └── prefixfree / respond / modernzr ...
├── stylesheets/
│   ├── reset.css
│   ├── main.css             # 全部视觉规范（23 KB）
│   └── google_fonts.css     # Dosis 字体（本地 woff）
└── images/                  # 天线线稿、信号 GIF、国旗、NASA/JPL/DSN logo、探测器照片
```

`config.js` 的实际内容（全部接口都在这里）：

```js
var config = {
  configurationXmlUrl: "config.xml",
  dsnXmlUrl: "/dsn/data/dsn.xml",
  mapUrl: "/assets/dynamic/dsn-now-map/mapLarge.png",
  dishThumbnailsUrl: "/dsn/dish/",
}
```

页面里还有一个默认隐藏的 `#maintenance` 公告层——它是"数据连续失败"时才显示的降级 UI，不代表站点下线。

---

## 2. 数据接口

### 2.1 实时数据：`GET /dsn/data/dsn.xml`

| 项目 | 实测值 |
|---|---|
| URL | `https://eyes.nasa.gov/dsn/data/dsn.xml` |
| 状态 | 200，`text/xml`，`Content-Length: 7269`（随内容小幅变化） |
| CORS | **`Access-Control-Allow-Origin: *`** |
| 缓存 | `Cache-Control: max-age=3600, must-revalidate`，有 `ETag` / `Last-Modified` |
| 更新 | 页面每 5 s 请求一次，URL 追加 `?r=floor(epochMs/5000)` 强制绕过 CDN |
| 来源 | AmazonS3 + CloudFront（`x-amz-*`、`X-Cache`） |
| 失败判定 | 连续 3 次请求失败，或 XML 内时间戳比本地时间旧 300 s 以上 → "data not available" |

> 关键点：`max-age=3600` 意味着**不能裸请求**，必须像官网一样加 `?r=` 之类的 cache buster，否则会拿到 1 小时内的旧缓存。

一次真实响应（2026-12-03T10:52:34Z，节选）：

```xml
<dsn>
  <station name="gdscc" friendlyName="Goldstone" timeUTC="1796295139000" timeZoneOffset="-28800000.0"/>
  <dish name="DSS24" azimuthAngle="115" elevationAngle="49" windSpeed="0"
        isMSPA="false" isArray="false" isDDOR="false"
        activity="Spacecraft Telemetry, Tracking, and Command">
    <upSignal   active="true" signalType="data" dataRate="0"       frequency="0" band="X" power="5"    spacecraft="MRO"  spacecraftID="-74"/>
    <downSignal active="true" signalType="data" dataRate="3000000" frequency="0" band="X" power="-120" spacecraft="MRO"  spacecraftID="-74"/>
    <target name="MRO" id="74" uplegRange="173000000" downlegRange="173000000" rtlt="1150"/>
  </dish>
  ...
  <timestamp>1796295149000</timestamp>
</dsn>
```

#### 字段语义

| 层级 | 字段 | 含义 / 单位 |
|---|---|---|
| `station` | `name` | `gdscc`(Goldstone) / `mdscc`(Madrid) / `cdscc`(Canberra) |
| | `friendlyName` | 显示名 |
| | `timeUTC` | 该站数据时间，epoch **毫秒** |
| | `timeZoneOffset` | 该站相对 UTC 的偏移，**毫秒**（实测 −8h / +1h / +11h） |
| `dish` | `name` | `DSS14`…`DSS65`；后两位即显示的天线编号 |
| | `azimuthAngle` / `elevationAngle` | 度；指向天顶时 `az=0, el=90` |
| | `windSpeed` | km/h，可为空串 |
| | `isMSPA` / `isArray` / `isDDOR` | 多天线组阵 / 阵列 / DDOR 测轨标志，字符串 `"true"`/`"false"` |
| | `activity` | 自由文本，如 `Spacecraft Telemetry, Tracking, and Command`、`Antenna Preventative Maintenance` |
| `upSignal` / `downSignal` | `active` | 字符串 `"true"` / `"false"` |
| | `signalType` | `data` / `carrier` / `none` |
| | `dataRate` | bit/s（上行通常 0） |
| | `frequency` | 实测恒为 0（官网未展示） |
| | `band` | `S` / `X` / `K` / `Ka` |
| | `power` | 上行：kW；下行：**dBm**（页面按 `10^((dBm-60)/10)` 换算 kW） |
| | `spacecraft` / `spacecraftID` | 目标名 / 负的航天器 ID |
| `target` | `name` / `id` | 目标名 / 航天器 ID（`DSN`+`99` 表示占位/测试/维护） |
| | `uplegRange` / `downlegRange` | km；`-1` 表示无数据 |
| | `rtlt` | 往返光行时，秒；`-1` 表示无数据 |
| 根 | `timestamp` | 整份数据的生成时间，epoch **毫秒** |

观测到的事实：

- 每次都会返回**全部 15 面天线**，即使没有任务；空闲/维护天线带一个 `<target name="DSN" id="99" .../>`，页面据此把它标灰。
- 一面天线可同时有多个 `<target>`（多目标跟踪），`upSignal/downSignal` 通过 `spacecraft` 名字与 `target` 关联。
- 一条天线可有 0…N 个上/下行信号，`DSS36`（JWST）就同时有两个下行（K 波段与 S 波段）。
- 数值全为字符串，解析时要注意空串、`-1`、科学计数法。

### 2.2 配置：`GET /apps/dsn-now/config.xml`

| 项目 | 实测值 |
|---|---|
| URL | `https://eyes.nasa.gov/apps/dsn-now/config.xml` |
| 大小 | 19 148 B，CORS `*`，`max-age=3600` |
| 加载 | 页面启动时**只加载一次**，不随数据刷新 |
| 内容 | `sites`（含经纬度、天线清单、类型）+ `spacecraftMap`（170 条） |

```xml
<config>
  <sites>
    <site name="mdscc" friendlyName="Madrid" longitude="-4.2480085" latitude="40.2413554">
      <dish name="DSS63" friendlyName="DSS 63" type="70M"/>
      <dish name="DSS65" friendlyName="DSS 65" type="34MHEF"/>
      ...
    </site>
    ...
  </sites>
  <spacecraftMap>
    <spacecraft name="mro"  explorerName="sc_mro"  friendlyName="Mars Reconnaissance Orbiter" thumbnail="true"/>
    <spacecraft name="dsn"  explorerName=""        friendlyName="Testing"/>
    ...
  </spacecraftMap>
</config>
```

站点/天线清单（决定版式）：

| 站点 | 显示名 | 天线（按页面顺序） |
|---|---|---|
| `mdscc` | Madrid | 63(70M), 65(34MHEF), 53, 54, 55, 56 |
| `gdscc` | Goldstone | 14(70M), 23, 24, 25, 26 |
| `cdscc` | Canberra | 43(70M), 34, 35, 36 |

`type` 决定线稿图与尺寸：`70M` → `dish-70-*.png`（更大），`34MHEF` → `dish-34HEF-*.png`，其余 → `dish-34-*.png`。

`spacecraftMap` 的 key 是**小写**目标名；`thumbnail="true"` 才允许显示探测器照片，否则显示占位图。未收录的目标（测试名、新任务）会原样显示大写缩写、无友好名。

### 2.3 缩略图接口：`GET /dsn/dish/DSS{num}_{az}_{el}_{minutes}.png`

- 方位角按 **15°** 向下取整，仰角按 **10°** 向下取整，UTC 当日分钟按 **15 分钟**向下取整；
- 实测 `DSS63_0_90_1050.png` → 200，`image/png`，约 228 KB；
- 官网对 3 面"新天线"做了映射 hack，因为它们还没有对应角度的照片：
  `DSS56→DSS55`、`DSS53→DSS54`、`DSS23→DSS26`；
- 探测器照片在 `images/spacecraft/{friendlyName.toLowerCase()}.jpg`，如 `voyager 1.jpg`；无照片时用 `images/spacecraft/testing.png`。

对壁纸应用来说这个接口**不划算**：图片大、每 15 分钟才变一次、还会增加延迟；建议只缓存少量常用角度，或干脆不用、改用自绘/静态图。

### 2.4 其他

- 世界地图页 `map.html`：不请求 DSN 数据，只加载一张 1.5 MB 的 `mapLarge.png`，叠加三个站点的时钟；站点/时区通过 URL 参数传入。
- `VIEW ANTENNA` / `VIEW SPACECRAFT` 按钮会启动一个 **Java Applet**（`jarlaunch` + Explorer 3D 引擎）来显示三维天线/探测器。该技术早已被浏览器淘汰，属于**不可复刻也无需复刻**的部分，可用静态照片/自绘示意图替代。
- 页面混入了 Google Analytics / 联邦统计脚本；复刻时不需要。

---

## 3. 显示逻辑

### 3.1 版式骨架

桌面宽屏（≥1100 px）为 **70% 主区 + 30% 侧栏**，主区从上到下是三行站点：

```text
┌──────────────────────────────────────────────────────────────┬──────────────────────┐
│ NASA  JPL·Caltech  DEEP SPACE NETWORK NOW      LAST UPDATED … │ TARGET               │
├──────────────────────────────────────────────────────────────┤ TESTING / MRO / …    │
│ 🇪🇸 MADRID      DSC 3            [DSS]  [CHDR] [STA] …       │  ┌────────────────┐  │
│    11:54 AM    63(70m)  65      53     54    55    56         │  │  天线/探测器照片 │  │
│                                                              │  └────────────────┘  │
├──────────────────────────────────────────────────────────────┤  [VIEW ANTENNA]      │
│ 🇺🇸 GOLDSTONE   DEC 3   [DSN] [M01O] [MRO] [M01O] [DSN]      │  [VIEW SPACECRAFT]   │
│    2:54 AM      14(70m) 23    24    25    26                  │  [VIEW WORLD MAP]    │
├──────────────────────────────────────────────────────────────┤  [MRO]               │
│ 🇦🇺 CANBERRA    DEC 3   [VGR2] [RST] [MMS4] [JWST]           │  ANTENNA / 数据读数   │
│    9:54 PM      43(70m) 34    35    36                        │  NAME / ACTIVITY …   │
└──────────────────────────────────────────────────────────────┴──────────────────────┘
```

- 每行 = 一个 `.dish_menu`：左侧日期时间块（宽 150 px）、中间每面天线一个 `.figure`、右下方天线编号条；
- 天线区不是 CSS Grid，而是浮动 + JS 按窗口高度反算：`每行高度 = (窗口高 − banner − 行内边距 − 表头) / 3`，保证三行正好铺满一屏；
- 每面天线内部三层：`.dish_spacecraft`（目标缩写，叠在天线上方）→ `.dish_signals`（GIF 波纹）→ `.dish_graphic`（线稿图）；
- 桌面端 CSS 把大天线定到容器宽度的 16%（约 100/715），≥1100 px 时收紧到 13.99%；小屏（<700 px）改为横向滚动式单站卡片。

### 3.2 选中与交互

- 页面默认选中 **Madrid 的 DSS63**；若该天线无目标，自动跳到第一个有目标的天线。
- 点击天线或编号：`sites.selectDish()` → 若无目标则同时选第一个目标 → 刷新右侧面板。
- 点击目标缩写：`sites.selectSpacecraft()`，并同步选中它所在的天线。
- 选中态：
  - 天线线稿由 `dish-34-blue.png` 切换为 `dish-34-white.png`；
  - 信号 GIF 由蓝色版切白色版；
  - 天线编号加灰底（`#cdcdcd` + 深色字）；
  - 目标缩写加粗变白。
- 右侧按钮：
  - `VIEW ANTENNA` / `VIEW SPACECRAFT`：切换缩略图（天线照片 ↔ 探测器照片；无照片则 `testing.png`）；
  - `VIEW WORLD MAP`：打开 `map.html`；
  - `+ more detail`：展开 `MODE`（MSPA/ARRAY/DDOR）与 `UP SIGNAL` / `DOWN SIGNAL` 的 SOURCE、FREQUENCY BAND、DATA RATE、POWER 明细。
- 键盘 `s` 可隐藏/显示侧栏（官网遗留的彩蛋）；<700 px 时出现 "VIEW DATA PANEL / BACK TO TOP" 折叠导航。
- 每 5 秒数据刷新后，官网会**整段重写 innerHTML**：`#spacecraft_*`、`#signals_*`、`#data_readout` 全部重建。功能没问题，但 GIF 会每 5 秒从头播放，且功耗/闪烁都偏高——复刻时应当只更新文本节点（见实现计划）。

### 3.3 视觉规范（可直接复用的设计变量）

| 用途 | 值 |
|---|---|
| 页面/主区背景 | `#000` / `.interface #111` |
| 站点行背景 | `#000` |
| Banner 渐变 | `#161617 51% → #333535 100%`，下边框 `#2c2f32` |
| 表头渐变 | `to right, #1a1a1a 1%, #292929 60%, #181818 100%` |
| 侧栏背景 | `#1a1c1d`，分隔线 `#2c2f32` |
| 正文 | `#e4e4e4`，Helvetica/Arial，100%/1.4 |
| 弱化文字/天线编号 | `#87a8c9`（蓝灰） |
| 分组标题 | `#919191` 字 + `#333` 底，Dosis 300，`letter-spacing: .2em` |
| 数值 | `#E0E0E0`，21 px，字重 300 |
| 选中按钮 | 背景 `#cdcdcd`，文字 `#2c2c2c` |
| 信号不透明度 | data `.8`，carrier `.4` |
| 详情滚动区 | `linear-gradient(to top, #161617 31%, #2A2B2B 100%)` |
| 细节字号 | 天线缩写 11 px、编号 1.4 em、站点名大写字距略宽 |

实拍（1600×1000，2026-12-03 10:53 UTC）：

![DSN Now 桌面版截图](../_analysis/dsn-desktop.png)

### 3.4 数值格式化规则（照抄即可）

| 函数 | 规则 | 示例 |
|---|---|---|
| `angleToString` | `parseFloat + " deg"`；空 → `-` | `115 deg` |
| `speedToString` | `km/hr`；空 → `-` | `6 km/hr` |
| `dataRateToString` | <1k `b/sec`；<1M `kb/sec`；<1G `Mb/sec`；否则 `>= 1 Tb/sec`；均 4 位有效数字 | `3000000 → 3.000 Mb/sec` |
| `distanceToString` | <1e3 km、<1e6 千 km、<1e9 百万 km、<1e12 十亿 km、<1e15 万亿 km；两位小数；`-1` → `-` | `173000000 → 173.00 million km` |
| `lightTimeToString` | <60 s、<3600 分、<86400 小时、<604800 天；否则 `>= 1 week`；两位小数 | `1150 → 19.17 minutes` |
| `powerToString` | 上行 `kW`；下行 `dBm` + 换算 `10^((dBm-60)/10) kW` | `-120 → -120 dBm (1 x 10^-18 kW)` |
| `numberToString` | 绝对值 ≥1e4 或 <1e-3 用科学计数法 + 上标 | — |
| 时间 | 站点本地时间：`new Date(now + timeZoneOffset)` 后取 UTC 字段；**12 小时制、无秒**；顶部 `LAST UPDATED: DEC 3 10:53 AM (UTC)` | `DEC 3 / 11:54 AM` |

值得注意的官网小问题（复刻时不必复制）：

- `timeZoneOffset` 是**固定偏移**，官网不处理夏令时；壁纸应用建议改用 IANA 时区（`Europe/Madrid`、`America/Los_Angeles`、`Australia/Sydney`），失败再回退到偏移。
- `signal.active` 在 `updateInfoSection()` 里被当作布尔值使用，而它实际是字符串 `"false"`，所以永远为真——详情区可能列出未激活信号。我们应严格比较 `=== 'true'`。
- `formatDate()` 里 `dateText` 未声明就先 `+=`，依赖全局变量，多站并发时存在污染风险。
- 每 5 秒重建 DOM，导致 GIF 重新开始、缩略图偶发闪烁。

---

## 4. 复刻可行性判断

| 项 | 结论 |
|---|---|
| 数据可获取性 | ✅ `dsn.xml` / `config.xml` 均 `ACAO:*`，可从本地 HTML、WebView2、Lively 直接 `fetch`，无需代理 |
| 数据稳定性 | ⚠️ 非官方承诺接口，无 SLA；字段可能增加；站点会进入维护窗口；需快照 + 降级 |
| 视觉复刻 | ✅ 线稿、GIF、国旗、地图均可下载或重绘；CSS 变量化即可 |
| 三维视图 | ❌ 原实现为 Java Applet，已不可用；用静态照片/自绘 SVG 替代 |
| 壁纸场景 | ⚠️ 原版是"全屏网页"，直接搬到壁纸会**图标压字、亮度太高、功耗偏大**，必须重新排版 |
| 法律/品牌 | ⚠️ 数据公开，但 NASA/JPL/DSN 标志受商标与使用规范约束，应明确"非官方"并避免在图标/商店素材中使用官方 logo |

---

## 5. 对实现计划的关键输入

1. **数据层很薄**：`fetch XML → DOMParser → 规范化对象`，5 秒一次，7 KB，CORS 直连可行。
2. **配置是静态字典**：应随应用打包一份 `config.xml` 快照，启动即用，后台再静默更新。
3. **渲染应按 key 做增量更新**，不要每 5 秒重建 DOM；GIF/动画不应被打断。
4. **壁纸不是网页**：需要重新设计"图标安全区"、亮度、信息密度与交互入口（托盘/热键/独立面板）。
5. **外壳有两种落地方式**：Lively Wallpaper 网页壁纸包（零编译、当天可用）与 .NET + WebView2 的 WorkerW 原生外壳（体验最好，但需要工具链与实机验证）。
