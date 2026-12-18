# 丢丢工具 — CAD 插件源码工程（AutoCAD 2022 / net48）

需求与设计见同目录《CAD工具箱-需求开发文档.md》。
v1 已在用户机器（AutoCAD 2022）编译通过并部署验证；
v2 已在本机（AutoCAD 2022 + dotnet build -c Release）编译通过（0 警告 0 错误）并部署到
`%APPDATA%\Autodesk\ApplicationPlugins\CadToolbox.bundle`，**尚未在 CAD 内实际启动验证**。
v3（图层预设 + 一键布置插座）由 Muse 经 GitHub 连接器开发并推送，
**尚未实机编译**，本机拉取后编译部署自测，报错回传逐条改。
v4（SVG 图标 + 灯具布置/回路 + 插座 24h/380V/用途）同样经连接器推送，
未实机编译。本机拉取后先跑 `python tools/render_icons.py`
（需 `pip install cairosvg`）生成图标 PNG，再编译部署，
并重跑 `python tools/build_cuix.py` 更新菜单。
v5（两栏 UI + 正交避重叠连线 + 自定义模块/连续放置/替换 + 快捷键 +
图层首字母命名与 CTB 对齐 + 预置打印样式）经连接器推送，未实机编译。

## v5 变更（2026-12-18）

1. **UI 两栏布局**：灯具/插座参数页左右两栏（左布置定义、右回路统计），
   图层分类两栏排列，窗口加宽至 900。
2. **连线优化**：正交走线（横平竖直），每段在两种 L 形中选与已画连线
   重叠/交叉最少的一条，平行重叠自动错开通道；图中无配电箱块时
   线尾引出标注「接配电箱 {编号}」，编号在参数页定义（默认 AL1）。
3. **自定义模块**：灯具可存自定义模块（名称+功率，存
   %AppData%\DiudiuTool\custom-modules.json 跨图纸），下拉选中即用；
   框选已有灯具/插座可一键替换为当前模块（保留位置与回路）。
4. **连续点击放置**：灯具/插座选好参数后在图中连续点击添加，Esc 结束。
5. **快捷键**：DDT 工具箱 / DLAY 图层 / DSKT 插座 / DLGT 灯具 /
   DPLT 打印样式 / DZ0 / DHAT / DRQD / DGEN 全图生成插座 /
   DWIR 插座连线 / DLWR 灯具连线 / DSTA 统计。
6. **图层命名与线宽**：首字母前缀（JZ/P/J/D/T/Q/L/E/B/G-名称，
   如 P-平面尺寸标注、J-洁具落地）；颜色层次对齐 Trendzone CTB
   （黄>白>绿>红>蓝>洋红>灰），图层线宽封顶 0.35 防过粗。
7. **预置打印样式**（图层工具→打印样式）：用户 5 个 CTB 改名内置
   （丢丢-A1细线推荐/丢丢-A1/丢丢-A3/丢丢-A3加强/丢丢-极简），
   一键安装到 CAD 打印样式目录并设为当前图纸打印线型。
   注：本次上传的是 .ctb 打印样式而非 .pat 填充图案；
   .pat 文件发来后同样改名内置。

## v4 变更（2026-12-18）

1. **工具图标改 SVG**：9 个工具图标真矢量源文件在
   `src/CadToolbox/Resources/svg/`，`tools/render_icons.py` 渲染
   16/32/64 PNG 供 UI 嵌入与 CUIx 菜单（CAD/WPF 不直接吃 SVG）。
2. **灯具布置与回路**（机电工具）：8 种灯具模块（内嵌射灯/轨道射灯/
   明装筒灯/内嵌筒灯/吊灯/吸顶灯/灯带/面板灯）可设功率与区域；
   两线中心线 / 区域网格 / 沿单线三种一键部署（间距/边距/偏移mm）；
   按区域或框选一键连线到配电箱，标回路编号与线序（WL1-1…）；
   按类型统计数量与功率。设计见 `docs/灯具与回路设计.md`。
3. **插座回路升级**：需求可定义用途、电压（220/380）、24 小时回路、
   离地高度，符号标注如「平冷冰箱插座 24h / H:500mm」；
   一键连线自动分回路（380V=TP、24h=WP24、普通=WP）标线序；
   统计按用途分组。默认规则表按店铺场景更新（收银机/冷柜/蒸箱等）。

## v3 变更（2026-12-18）

1. **图层预设**（新分类「图层工具」）：109 个施工图标准图层，
   9 大类（建筑底图/平面布置/地面/天花/墙体拆改/立面/机电点位/
   标注文字/图纸管理），每层固定 ACI 颜色、线型、打印线宽、是否打印；
   一键全部生成或按分类生成，已有图层可同步属性，点图层名切换当前层，
   可导出图层表 CSV。完整表与颜色→线宽约定见 `docs/图层预设规范.md`。
   模块绘图统一经 `LayerService.EnsureAndSetCurrent` 自动落层。
2. **一键布置插座**（新分类「机电工具」）：为设备块定义插座需求
   （类型/数量/高度，存块定义扩展字典，同名块共用，随图纸走），
   全图扫描或框选设备一键生成插座符号（带类型/高度/所属设备/回路属性），
   按类型+高度统计并导出 CSV。未定义设备按块名套默认
   （`bundle/Contents/Config/socket-defaults.json` 可改）。
   设计见 `docs/插座布置设计.md`。
3. 菜单同步：CUIx 与 COM 兜底菜单新增「图层工具/机电工具」子菜单
   （图标暂复用已有，正式图标待补）；本机需重跑 `python tools/build_cuix.py`
   重新生成 Diudiu.cuix 后再部署。

## v2 变更（2026-12-18）

1. **改名「丢丢工具」**：菜单、弹窗标题、命令行提示全部改名
   （程序集名/bundle 目录名仍为 CadToolbox，避免部署路径变动）。
2. **入口移到经典菜单栏**：文件/绘图/工具/帮助那一行新增「丢丢工具」
   下拉菜单（含分类子菜单），不再占 Ribbon 选项卡行；
   启动时确保 MENUBAR=1。菜单每次启动重建刷新，不重复堆叠。
3. **UI 现代化紧凑版**：左侧分类导航 + 顶部搜索 + 工具行列表
   （28px 图标 + 名称 + 一行说明），不再巨大化卡片。
4. **工具详情页**：每个工具带使用说明，**折叠显示**（点「使用说明」展开），
   参数区在下；外部插件清单新增 `longDescription` 字段。
5. **填充工具改模板式交互**：生成模板框 → 框内绘制 →
   预览四周 3×3 平铺效果 → 保存 .pat。
   存储路径二选一并明确显示当前路径：
   默认 = CAD 支持文件目录（HATCH「用户自定义」立即可见）；
   自定义 = 自选目录（自动写入支持文件搜索路径，重启 CAD 后可见）。
6. **集成 RQDIST 等距排布**：新分类「排布工具」→「等距排布 RQD」，
   lsp 随 bundle 放在 `Contents\Lisp\RQDIST.lsp`，静默加载后调 RQD。
   同步升级到 **v2.5 标注精度修复版**（见下）。

### RQDIST v2.5 标注精度修复

- 组模式单元宽不再用界面里四舍五入到 0.1 的 W/H，
  生成时按图块包框全精度重算——这是标注与实际几何累积偏差的主因。
- 独立模式 + 不旋转 + 斜线时，单元宽按沿线投影 W|cosθ|+H|sinθ| 修正。
- 包框改四角变换，UCS 旋转时宽高不再算错。
- 标注时 DIMDEC 至少 2 位小数；DIMLFAC≠1 时命令行提醒；
  链式标注外加一道总长标注便于核对（各段之和应等于总长）。
- 界面预演与实际生成用同一套宽度修正，预演数字即生成数字。

### 同步 v1 实机修复（用户机器已验证）

- Spline 取样改 `GetPointAtParameter` 等分（`GetSamplePoints` 不存在）。
- 弹窗/工具条按钮不在命令上下文，执行统一转发 `TB_*_RUN` 命令
  （`AcadHelper.ExecuteCommand` + `Commands.RunCommandByToolId`）。
- 示例插件补 `HelloPlugin.csproj`，已实机编译通过。

### 实机反馈修复（V2 第二次部署）

- 经典菜单宏：ActiveX `AddMenuItem` 不解析 `"^C^C"` 写法（会原样送到命令行，
  报「未知命令 ^C^C_TB_TOOLBOX」），已按官方 VBA 文档改为
  `Chr(3)+Chr(3)`（即 `"\x03\x03"`）+ `"_TB_xxx "`。
- 菜单创建失败时写 `%TEMP%\DiudiuToolbox.log`，并可用 `TB_MENU` 手动重建。
- `HatchPatternTool.cs` 两处编译错误修复（`Application` 歧义、全限定 WPF 画刷）。

### 第三次修订：工具小卡片 + 菜单图标（CUIx）

- 弹窗工具列表由横条行改为**小卡片**（WrapPanel 自动换行：32px 图标 + 标题 + 最多两行说明）。
- 经典菜单下拉项加图标：COM 的 `AcadPopupMenuItem` 没有图标接口，改为随 bundle 分发
  **局部 CUIx** `Contents\Cui\Diudiu.cuix`（MenuGroup `DIUDIU`，6 个 MenuMacro 各带
  `SmallImage`/`LargeImage`，嵌入 12 张 16/32px PNG），启动时用
  `MenuGroups.Load(path, false)`（等同 CUILOAD）+ `InsertInMenuBar` 插入「帮助」之前；
  `PackageContents.xml` 的 `RuntimeRequirements` 增加 `SupportPath="./Contents/Cui"`，
  保证局部菜单下次启动按文件名找得到。CUIx 加载失败才退回 COM 纯文字菜单并写日志。
- 菜单项图标源文件是 `src/CadToolbox/Resources/*.png`（由 SVG 渲染）；改了图标后
  运行 `python tools/build_cuix.py` 重新生成 `Diudiu.cuix`。

## 目录结构

```
cad-toolbox/
├─ CAD工具箱-需求开发文档.md
├─ src/
│  ├─ Directory.Build.props        ← AutoCAD 安装目录（默认 2022）
│  ├─ CadToolbox.Sdk/              ← 插件 SDK（接口 + 清单模型）
│  └─ CadToolbox/                  ← 插件主体
│     ├─ Host/                     ← 入口（经典菜单栏）、命令
│     ├─ Ui/                       ← 丢丢工具弹窗、分类工具条
│     ├─ Plugins/                  ← 插件管理器（扫描登记 + 懒加载）
│     ├─ Tools/                    ← 内置工具（含 RQD 集成）
│     └─ Resources/                ← 图标
├─ bundle/                         ← Autoloader 包模板
│  ├─ PackageContents.xml
│  └─ Contents/
│     ├─ net48/                    ← 编译产物放这里
│     ├─ Cui/Diudiu.cuix           ← 经典菜单栏「丢丢工具」局部菜单（带图标的 CUIx）
│     ├─ Lisp/RQDIST.lsp           ← 等距排布（v2.5）
│     └─ Plugins/                  ← 外部插件目录
├─ tools/build_cuix.py             ← 生成 Diudiu.cuix（改菜单/图标后重跑）
├─ installer/setup.iss             ← Inno Setup 安装脚本
└─ samples/HelloPlugin/            ← 外部插件示例
```

## 编译与部署

1. 确认 `src/Directory.Build.props` 的 `AcadDir` 指向 AutoCAD 2022。
2. `dotnet build -c Release src/CadToolbox/CadToolbox.csproj`
   （或 VS2022 打开工程生成；引用 Copy Local = False 不要改）。
3. 把 `CadToolbox.dll`、`CadToolbox.Sdk.dll` 拷到 `bundle/Contents/net48/`，
   确认 `bundle/Contents/Lisp/RQDIST.lsp` 在位。
4. 整个 bundle 改名 `CadToolbox.bundle` 拷到
   `%APPDATA%\Autodesk\ApplicationPlugins\`（覆盖旧版）。
5. 重启 AutoCAD 2022：经典菜单栏应出现「丢丢工具」。

## v2 自测清单

- [ ] 菜单栏（文件/绘图/工具/帮助那一行）有「丢丢工具」，下拉各菜单项左侧带小图标，
      子菜单（清理/填充/排布）同样带图标；Ribbon 无工具箱选项卡
      （注：v1 的 Ribbon 选项卡若残留，是旧版写入的 CUI 记录，
      在 CUI 编辑器里删掉「工具箱」选项卡即可，不影响功能；
      若菜单没出现，命令行执行 `TB_MENU` 可手动重建，失败原因会写到
      `%TEMP%\DiudiuToolbox.log`）
- [ ] 弹窗为小卡片网格（图标 + 标题 + 说明），搜索能过滤；点工具进详情页，说明折叠可展开
- [ ] Z 归 0 / 还原视角 / UCS 回归世界正常
- [ ] 填充：生成模板 → 框内画线 → 预览四周平铺 → 保存（默认路径）→
      HATCH「用户自定义」能选到新图案；切自定义路径保存，界面显示路径正确，
      重启 CAD 后 HATCH 可见
- [ ] 等距排布 RQD：打开对话框，排布生成后链式标注与实际尺寸一致，
      各段之和等于总长标注
- [ ] 分类工具条可停靠；示例插件懒加载正常

## 已知边界

- 只编 net48（2020–2024，目标验证 2022）；2025 需 net8 双目标，后续加。
- 填充图案转换有损：直线精确，圆弧/样条折线逼近；
  图形超出模板框时平铺接缝可能错位，说明里已提示不要超出。
- 自定义存储路径写注册表加入支持搜索路径，重启 CAD 后生效；
  写失败时命令行会提示手动添加位置。
- 未做代码签名；正式分发建议补签名证书。
