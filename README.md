# Ez2Lazer Neri_Edge

基于 [SK-la/Ez2Lazer](https://github.com/SK-la/Ez2Lazer) 的 `Edge` 分支。上游功能（HUD 体系、Mod、皮肤、Ez Pro、BMS 等）全部保留；本页只记录**本分支相对上游 `skla/master` 的差异**，上游共有的功能请查 [上游 Wiki](https://github.com/SK-la/Ez2Lazer/wiki)。

> 对账基线：2026-12-03 的 `skla/master`（`7fe7310841`）。上游继续前进后，以 `git diff skla/master Edge` 的实际结果为准。

---

## 一、设置

### 设置预设

把一整组 Ez 设置保存为可命名的预设，随时加载、覆盖或删除。入口在「设置 → 通用 → 快捷设置」。

- 预设字段由 `EzSettingsPresetCatalog` 定义，序列化为 `EzSettingsPresetDocument` 落到 `EzSettingsPresetStore`
- `EzSettingsPresetControl` 提供保存 / 加载 / 编辑 / 删除界面，`EditSettingsPresetPopover` 负责命名与覆盖确认
- `EzSettingsPresetBridge` 把预设值写回 `Ez2ConfigManager` 与 `OsuConfigManager`
- Mania 的规则集设置经 `EzSettingsPresetRulesets` 单独桥接（规则集设置类型定义在规则集程序集，这里只走 `IRulesetConfigCache` 通用通道），因此预设可以跨规则集保存与恢复

**涉及文件：**
- `osu.Game/EzOsuGame/Presets/`（`EzSettingsPresetControl` / `Bridge` / `Catalog` / `Document` / `Store` / `Rulesets` / `EditSettingsPresetPopover`）
- `osu.Game/Overlays/Settings/Sections/General/QuickActionSettings.cs`

### 从头播放音频

选歌预览从音频开头（0ms）播放，忽略谱面的 `PreviewTime`。开关位于「设置 → 自定义」。

- 切难度时用 `BeatmapInfo.AudioEquals` 判断音频是否真的变化：同音频不打断当前播放，只重建判定音调度表；音频变化才 seek 到 0
- 全屏预览会铺满屏幕，此时隐藏游戏级 Ez 布局层的选歌 HUD，避免被遮挡

**涉及文件：**
- `osu.Game/Screens/Select/SongSelect.cs`
- `osu.Game/EzOsuGame/Audio/EzPreviewTrackManager.cs`

### 设置页「自定义」栏目

设置侧栏最底部新增独立的「自定义」页（`EzCustomSection` → `EzCustomSettings`），收纳不属于任何上游分组的 Ez 开关，目前承载「从头播放音频」。

**涉及文件：**
- `osu.Game/EzOsuGame/Overlays/EzCustomSection.cs`
- `osu.Game/EzOsuGame/Overlays/EzCustomSettings.cs`
- `osu.Game/Overlays/Settings/EzSettingsSectionDivider.cs`
- `osu.Game/Overlays/SettingsOverlay.cs`

### 背景缩放 / 位置

图形设置的布局选项新增「背景缩放」总开关及可折叠的三项滑块，独立调节游玩背景画面（背景图 / 故事板 / 视频）的缩放与位移：

| 设置项 | 默认 / 范围 | 说明 |
|---|---|---|
| 背景缩放 (Background scale) | 默认关闭 | 总开关；关闭时走零开销原生路径，开启后（含 1.00 满屏）统一走独立缩放容器路径 |
| 缩放值 (Scale) | 0.10 ~ 1.00 | 以屏幕中心为基准缩放 |
| 水平位置 (Horizontal position) | 0% ~ 100% | 缩放后的水平偏移百分比 |
| 垂直位置 (Vertical position) | 0% ~ 100% | 缩放后的垂直偏移百分比 |

- 独立响应式组件 `EzScaledBackgroundContainer` 托管黑底、背景层与 `DimmableStoryboard` 共享缩放包装层；暂停打开设置页切换开关或拖动滑块实时生效
- 同步响应官方背景暗化、背景模糊（`BlurLevel`）、休息段提亮、故事板替代背景及极速模式停绘；`BackgroundScaleEnabled` 纳入布局设置预设
- 同步移除上游重复的「故事板视频自适应填满」（`StoryboardAutoVideoSize`）设置项与视频层每帧更新逻辑

**涉及文件：**
- `osu.Game/EzOsuGame/Background/EzScaledBackgroundContainer.cs`
- `osu.Game/EzOsuGame/Overlays/EzBackgroundScalingPreview.cs`
- `osu.Game/Screens/Play/Player.cs`
- `osu.Game/Screens/Play/DimmableStoryboard.cs`
- `osu.Game/Storyboards/Drawables/DrawableStoryboard.cs`
- `osu.Game/Storyboards/StoryboardVideoLayer.cs`
- `osu.Game/Overlays/Settings/Sections/Graphics/LayoutSettings.cs`
- `osu.Game/EzOsuGame/Configuration/Ez2ConfigManager.cs`
- `osu.Game/EzOsuGame/Presets/EzSettingsPresetCatalog.cs`
- `osu.Game/EzOsuGame/Localization/EzSettingsStrings.cs`

---

## 二、身份与成绩

### 本地账户名接管

开关打开后，一切「我是谁」以本地账户名为准：成绩署名、HUD 与结算显示名、本地档案分区都用这个名字；在线连接只保留下载等只读用途，不上传成绩、不做在线拉取。

- 刻意不影响：API 鉴权与请求身份、在线排行榜、聊天与好友、在线状态、联机、收藏——那些属于网络会话身份
- 关闭时完全按登录的在线账号走，与上游一致

**涉及文件：**
- `osu.Game/EzOsuGame/Identity/EzLocalIdentity.cs`
- `osu.Game/EzOsuGame/Identity/EzLocalIdentitySection.cs`
- `osu.Game/EzOsuGame/Identity/EzLocalAccountNameDialog.cs`
- `osu.Game/Overlays/Login/LoginPanel.cs`

### 成绩重算

Mania 成绩以 Session 重算后写回 Realm；非 Mania 或无 replay 时回退上游 `ScoreManager.Recalculate`。这是产品层 Session → Realm 的**唯一**入口。

- 游戏结束入库写的是 `ScoreProcessor` 当场统计，不经 Session；重算用于让已存成绩与拓展分析的 Now 对齐
- 触发点：选歌排行里的分数卡片；后台处理已存成绩（`BackgroundDataStoreProcessor`）
- 奖励分计算、时间线重建、Replay 会话与判定模式固定各有独立组件

**涉及文件：**
- `osu.Game/EzOsuGame/Scoring/EzScoreRecalculationService.cs`
- `osu.Game/EzOsuGame/Scoring/EzScoreTimelineBuilder.cs`
- `osu.Game/EzOsuGame/Scoring/EzReplaySession.cs`、`EzReplaySessionRouter.cs`、`IEzReplaySession.cs`
- `osu.Game/EzOsuGame/Scoring/Bonus/EzScoreBonusCalculator.cs`
- `osu.Game/Scoring/ScoreManager.Ez.cs`、`osu.Game/Scoring/ScoreInfo.cs`
- `osu.Game/Database/BackgroundDataStoreProcessor.cs`
- `osu.Game/Screens/Select/BeatmapLeaderboardScore.cs`

### 结算：布局层与卡片背景

- 结算 HUD 与背景作为独立场景进入 Ez 布局体系（`EzEditorSceneType.ResultsHud`、`EzLayoutFiles.RESULTS` → `GlobalSkinnableContainers.Results`），结算面板列表是可布局的 Ez HUD 组件
- 结算卡片背景按**显示序位**取图，固定从 `EzResources/Modify/Results` 读取，配置变化即时生效；目前只有 Mania 提供卡片映射
- 卡片背景的配置侧栏（模式选择、开关、每张卡的图 / 染色 / 填充方式）为 `EzEditorSectionResultsSidebar`

**涉及文件：**
- `osu.Game/EzOsuGame/Statistics/EzResultsCardBackground.cs`
- `osu.Game/EzOsuGame/HUD/Results/EzResultsScorePanelList.cs`
- `osu.Game/EzOsuGame/Screens/EzEditorSectionResultsSidebar.cs`
- `osu.Game/EzOsuGame/Layout/EzLayoutFiles.cs`

---

## 三、Mania 机制

### 多同型号手台设备唯一识别与按键 / 转盘轴隔离

同时连接多台同型号手柄模式手台（例如 DP 双台相同 SDL GUID）时，底层通过 `GUID + Serial/Path` 派生稳定设备键（`DeviceKey`）并透传设备级按键事件，彻底隔离 1P/2P 按键与转盘轴。

- Mania 键位设置每列右侧的控制器绑定槽升级为**按键 / 转盘轴二合一设备槽**：按手台键绑定设备按键（如 `[2FE9] B1`），转转盘绑定设备轴（如 `[2FE9] 轴1`），左侧键盘主绑定保持共存
- 当前键型配置了设备级手台按键时，游玩期自动屏蔽旧版无设备号 `JoystickButton` 防串台/双打；设备热拔断线自动补发释放事件防卡键
- 兼容单台旧版纯 `guid|axis` 配置；修复 L/R 转盘绑定完成后停留在监听态的问题

**涉及文件：**
- `Ez2Lazer.Dependencies.props`（`ez2lazer.Framework` `2026.1215.1-neri.1`）
- `osu.Game/EzOsuGame/Input/ScratchAxisDeviceTracker.cs`、`ScratchAxisBinding.cs`、`ManiaTurntableBindingStore.cs`
- `osu.Game/Overlays/Settings/Sections/Input/ManiaAnalogInputBindingControl.cs`、`osu.Game/EzOsuGame/Overlays/EzScratchAxisSettings.cs`
- `osu.Game.Rulesets.Mania/ManiaInputManager.cs`、`ManiaInputManager.ScratchAxis.cs`

### 伪 3D 斜轨（皮肤级）

皮肤级设置 `Ez2Setting.ManiaPseudo3DRotation`（0 ~ 75，步进 1）把 Mania 游玩区向远处倾斜，判定线与输入不变，只改变渲染。

- 可在 Ez 布局编辑器的「舞台设置」与「列」选项卡里调，也可写入皮肤 JSON（`EzSkinJsonBridge` / `EzSkinJsonSettingCatalog` 已收录该键）
- 投影锚定底边：判定线保持原位，只压缩其上区域，光效走预乘 alpha 合成以免叠加被压暗

**涉及文件：**
- `osu.Game.Rulesets.Mania/UI/ManiaPlayfieldAdjustmentContainer.cs`
- `osu.Game/EzOsuGame/Edit/Settings/Sections/EzSkinEditorStageSettingsSection.cs`
- `osu.Game/EzOsuGame/Screens/EzColumnTab.cs`

### 斜轨下的 note / hold 外观

斜轨视角下按深度缩放 note 高度，长条中段与尾部遮罩单独处理，Legacy / Ez Pro / SbI 三套皮肤各自适配。

**涉及文件：**
- `osu.Game.Rulesets.Mania/Skinning/EzStylePro/EzHoldNoteMiddle.cs`
- `osu.Game.Rulesets.Mania/Skinning/ManiaHoldTailMask.cs`
- `osu.Game.Rulesets.Mania/Skinning/Legacy/LegacyBodyPiece.cs`
- `osu.Game.Rulesets.Mania/Skinning/Legacy/LegacyHitExplosion.cs`
- `osu.Game.Rulesets.Mania/Skinning/SbI/SbIHoldBodyPiece.cs`
- `osu.Game.Rulesets.Mania/Resources/Shaders/sh_SineWave.fs`

### Mania HUD：逐字连击与字形流

`NeriComboCounter` 逐字符渲染连击数，峰值时整体缩放，数字沿对称斜线按限定宽度展开，全部字符同一时间轴；`EzGlyphFlow` 提供同一套逐字数字流的通用实现。

- 字形贴图与缓存：`EzGlyphStore`；文字渲染基座为改造后的 `EzSpriteText`
- 可以作为 Ez HUD 组件进入布局编辑器，并受 Ez HUD 主题（`IEzHudThemeTarget`）控制

**涉及文件：**
- `osu.Game.Rulesets.Mania/EzMania/HUD/NeriComboCounter.cs`
- `osu.Game.Rulesets.Mania/EzMania/HUD/EzGlyphFlow.cs`
- `osu.Game/EzOsuGame/HUD/EzGlyphStore.cs`
- `osu.Game/EzOsuGame/HUD/EzSpriteText.cs`
- `osu.Game.Rulesets.Mania/EzMania/Localization/EzHUDManiaStrings.cs`

### Mania HUD：IIDX EX 分数对比柱

`NeriHUDScoreCompareBars` 为 Mania 专属分数对比柱，在 `IIDX_HD` / `LR2_HD` / `Raja_NM` 判定模式下按 `EX = 2 × Perfect + Great` 实时比较当前游玩与 Ghost（其他判定模式保留常规总分比较）。

- 支持跨组件背景层 A / AA / AAA（`ceil(6/7/8 × MaxEX / 9)`）DJ LEVEL 门槛线与颜色透明度调节、柱间距调节以及上下左右四方向增长
- ScoreRace 开启时复用时间线实时重放 EX 与终态框高，关闭或未注册时自动走分母校验的静态回退

**涉及文件：**
- `osu.Game.Rulesets.Mania/EzMania/HUD/NeriHUDScoreCompareBars.cs`
- `osu.Game/EzOsuGame/Scoring/EzScoreRaceService.cs`、`EzScoreTimeline.cs`、`EzScoreTimelineSnapshot.cs`、`EzScoreRaceTimelineScoreProcessor.cs`

### Mania 底层 Dan 血量：IIDX 段位扣血表

血量体系新增底层段位开关 `DanHealthMode`（随环境快照经 `.osr` 回放 JSON 原生存储，默认 `false`）：Course（段位）等快照驱动路径开启后，`IIDX_HD` 自动切换 IIDX 段位扣血表（Perfect/Great +0.16%、Good +0.04%、Ok 0、Meh/Bad −1.5%、Miss −2.5%、Poor/KPoor −1.5%），血量 ≤30% 扣血减半与归零 Fail 沿用常规规则；血量图表仿真同步支持，其余血量档暂回退各自常规表。

**涉及文件：**
- `osu.Game.Rulesets.Mania/EzMania/Helper/HealthModeHelper.cs`、`osu.Game.Rulesets.Mania/Scoring/ManiaHealthProcessor.cs`、`osu.Game.Rulesets.Mania/EzMania/Statistics/EzScoreGraphMania.cs`
- `osu.Game/EzOsuGame/Scoring/GameplayEnvironment.cs`、`IGameplayEnvironment.cs`、`EzReplaySession.cs`

---

## 四、Mod

### NeriMod 列

Mod 选择界面新增 **NeriMod** 分类列（橙色标识）。

#### Mania

| Mod | 说明 |
|---|---|
| **ManiaModNeriBarrelRoll** | Barrel Roll — 谱面水平翻转滚动 |
| **ManiaModNeriDance** | Dance — 谱面舞蹈式左右摆动 |
| **ManiaModOjamaEarthquake** | Ojama Earthquake — 游玩区沿固定折线路径平移，幅度随 Hi-Speed 增大，纯视觉不参与判定 |
| **ManiaModSpinNotes** | Spin Notes — 音符下落全程绕自身中心自转，长条拆成普通音符 |

#### Osu

| Mod | 说明 |
|---|---|
| **OsuModBarrelRoll** | Barrel Roll — 谱面水平翻转滚动 |
| **OsuModFasterBarrelRoll** | 加速版 Barrel Roll |
| **OsuModNeriHidden** | Neri 版 Hidden（隐球） |
| **OsuModPolytone** | 棱锥透视 — 见下 |

#### 基础架构

- `ModType.cs` 新增 `NeriMod = 8` 枚举，`OsuColour.cs` 映射为橙色（`Orange1`），`ModSelectOverlay` 新增该列

**涉及文件：**
- `osu.Game.Rulesets.Mania/EzMania/Mods/LAsMods/ManiaModNeri*.cs`
- `osu.Game.Rulesets.Mania/EzMania/Mods/LAsMods/ManiaModOjamaEarthquake.cs`
- `osu.Game.Rulesets.Mania/EzMania/Mods/LAsMods/ManiaModSpinNotes.cs`
- `osu.Game.Rulesets.Osu/Mods/OsuModBarrelRoll.cs`、`OsuModFasterBarrelRoll.cs`、`OsuModNeriHidden.cs`
- `osu.Game.Rulesets.Mania/ManiaRuleset.cs`、`osu.Game.Rulesets.Osu/OsuRuleset.cs`
- `osu.Game/Rulesets/Mods/ModType.cs`、`osu.Game/Graphics/OsuColour.cs`、`osu.Game/Overlays/Mods/ModSelectOverlay.cs`

### Polytone（Osu）

物件世界坐标的 X/Y 不变，只沿 +Z 推进；屏幕上等价于从远端矩形等比放大到近端的击打层，并径向收敛到中央消失点。

- 滑条带几何合并了单带与多带实现（`PolytoneGeometry`），隧道效果单独一层（`PolytoneTunnel`）
- 几何有非可视化测试：`PolytoneGeometryTest`

**涉及文件：**
- `osu.Game.Rulesets.Osu/Mods/OsuModPolytone.cs`
- `osu.Game.Rulesets.Osu/Mods/PolytoneGeometry.cs`
- `osu.Game.Rulesets.Osu/Mods/PolytoneTunnel.cs`
- `osu.Game.Rulesets.Osu/UI/OsuPlayfield.cs`
- `osu.Game.Rulesets.Osu.Tests/PolytoneGeometryTest.cs`

### Mod 选择界面默认竖直与卡片尺寸微调

保留上游动态列倾斜滑块（`EzModLayoutShearControl`），仅将新安装默认倾斜角设为 `0`（竖直），同时微调 Mod 卡片高度、开关宽度与内外间距。

**涉及文件：**
- `osu.Game/EzOsuGame/Mods/EzModLayout.cs`、`osu.Game/EzOsuGame/Overlays/EzModLayoutShearControl.cs`
- `osu.Game/Overlays/Mods/ModColumn.cs`、`ModPanel.cs`、`ModSelectColumn.cs`、`ModSelectPanel.cs`、`ModPresetPanel.cs`、`AddPresetButton.cs`

---

## 五、容器与皮肤

### Background 皮肤容器

`EzGameplayBackgroundLayer` 挂在 Player underlay 中，位于背景缩放层、休息段黑边与 Kiai 喷泉之上，并紧贴 Ruleset Stage 之下。背景分为全屏 HUD 坐标系与舞台对齐坐标系：

- `GlobalBackground`（`GlobalBackground.json`）包含 `SkinGlobalBackground` 与 `EzGlobalBackground`，全屏显示并响应 `ScaleSkinElements`，对标 `MainHUDComponents`
- `Background`（`Background.json`）包含全局与 ruleset Skin/Ez 四层，全部按每帧 Playfield 屏幕四边形与旋转对齐，位于 Stage 背后
- Skin 背景容器正常挂载并参与编辑器发现与 HUD 显隐；Ez 布局组件投射到各自全屏或 Stage 宿主
- 编辑器可分别编辑全屏 `GlobalBackground` 和舞台 `Background`，并保存到对应 JSON 布局文件

**涉及文件：**
- `osu.Game/Skinning/GlobalSkinnableContainers.cs`
- `osu.Game/Skinning/SkinnableContainer.cs`、`TrianglesSkin.cs`
- `osu.Game/Rulesets/UI/DrawableRuleset.cs`
- `osu.Game/EzOsuGame/Layout/EzLayoutFiles.cs`

### 皮肤编辑器层

编辑器层的定义、可用性和目标查找集中到 `EzSkinEditorLayerOptions`：HUD / 规则集 HUD / 游玩区 / 背景各有全局与规则集版本，`EzLayoutStore` 持久化的层与只读层分开标识。

- 场景：`SongSelectHud`、`ResultsHud`、`MusicPlayerHud` 及游玩场景；结算与播放器只有 Ez JSON 布局
- 层按钮、组件库按层过滤（`EzEditorLayerButton`、`EzSkinEditorComponentLibrarySection`）

**涉及文件：**
- `osu.Game/EzOsuGame/Edit/EzSkinEditorLayerOptions.cs`
- `osu.Game/EzOsuGame/Edit/EzEnumHUDLayer.cs`
- `osu.Game/EzOsuGame/Layout/EzLayoutLayer.cs`
- `osu.Game/EzOsuGame/Edit/Components/EzEditorLayerButton.cs`

### 谱面卡片与谱面布局编辑器

Ez Skin 编辑器选歌分组新增两个独立场景，直连全局 `SongSelectCardConfig.json`（不写入 per-skin `EzSkin.json`）：

- **谱面卡片**（`EzEditorSceneType.SongSelectCard`）：独立空背景放大预览 `GroupedSet` / `GroupedDifficulty` / `FlatStandalone` 三类完全独立卡片，原地刷新不触发 `BeatmapCarousel.FilterAsync`；内置 **组件布局**（当前卡片类型、按卡片类型严格过滤的多实例组件库、Z-order 实例列表与真删、复刻 HUD 蓝图的拖拽/8 向缩放/旋转/9 宫格 `EzCardAnchor` 右键菜单与 `AnchorOriginVisualiser`、`StarRating` 星级数字专属主题字形开关与主题下拉）、**背景布局**（`EzResources/SongSelect` 去前缀相对子路径 PNG 下拉与路径穿越防御、统一的底图/封面 `X/Y/ScaleX/ScaleY/Rotation/Anchor/Origin` 变换、圆角与带 Alpha 取色）与 **点灯样式**（左侧灯带宽度、F/D/C/B/A/S/SH/X/XH 九级灯色，以及可选 IIDX 参考闪灯模式和可调基础周期）。
- **谱面布局**（`EzEditorSceneType.SongSelectLayout`）：联动真实 Song Select 列表与「谱面卡片」预览屏，实时调整三类卡片高度（`SetCardHeight` / `DifficultyCardHeight` / `SingleCardHeight`）、5 组相邻间距，以及 `Grouped Set`、`Grouped Difficulty`、`Flat Standalone` 各自独立的 X 轴偏移公式与选中动画偏移；卡片布局重载后会重新下发当前谱面数据，切出卡片编辑场景前会捕获当前布局草稿，封面读取完整背景并支持独立圆角。
- 两个场景内全部下拉控件均采用 ~80ms 快速下拉（`EzFastSettingsDropdown` 系列），全部颜色控件采用支持 `#RRGGBBAA` 的 `EzSettingsColour`。

**涉及文件：**
- `osu.Game/EzOsuGame/Edit/Scenes/SongSelectCardSceneStrategy.cs`、`SongSelectLayoutSceneStrategy.cs`
- `osu.Game/EzOsuGame/Edit/Screens/EzSkinEditorSongSelectCardPreviewScreen.cs`
- `osu.Game/EzOsuGame/Edit/Components/EzSongSelectCardBlueprintContainer.cs`
- `osu.Game/EzOsuGame/Edit/Settings/Sections/EzSkinEditorSongSelectCardSections.cs`

### NeriHUDSpritePlus

在保持与上游 `EzHUDSpritePlus` 完全同源的资源目录、混合模式与 BPM 推进原设（`UseBeatmapBPM` / `BeatDivision`）前提下，新增独立 HUD 组件 `NeriHUDSpritePlus`：

- 游玩期在首条红线（`TimingPoints[0].Time`）之前停在第 0 帧静止不动，到达红线后按歌曲时钟推进；暂停时同步暂停，重开回到红线前自动归位第 0 帧；皮肤编辑器与非游玩场景正常预览
- 内部自带与选择器规则一致的序列帧模板解析，兼容 `{0}` / `{00}` / `{000}`、无连接符与 1 起始序列帧

**涉及文件：**
- `osu.Game/EzOsuGame/HUD/NeriHUDSpritePlus.cs`
- `osu.Game.Tests/EzOsuGame/HUD/NeriHUDSpritePlusTest.cs`

### 跨规则集数字血量：NeriHUDHealth

`NeriHUDHealth` 用独立可选主题的 `combo/number/{digit}` 字形把当前血量显示成 `0–100` 整数，所有规则集通用：`1%` 以下的正值显示 `1`，失败动画期间保持可见并显示 `0`。血量主题经组件设置「血量主题」单独挑选，不再跟随全局主题；Ez Pro Skin 侧栏新增 `血量` 标签页，以数字 `1`、`2`、`3` 并排预览各主题字形并一键切换。
**涉及文件：** `osu.Game/EzOsuGame/HUD/NeriHUDHealth.cs`

### 脚本皮肤游玩时序与失败演出协议

面向 `.csx` 脚本皮肤开放纯 `IScriptedSkin.GetConfig<string, T>` 基础类型字符串只读协议（零新增接口/枚举，不新增全局设置，非脚本皮肤与谱面自带皮肤零开销保持原版行为；同一 `.csx` 放回官版可零报错平滑降级），进局一次性读取并安全钳制：

| 协议键 | 类型 | 缺省 / 钳制范围 | 说明 |
|---|---|---|---|
| `ez/gameplay/intro_lead_in_ms` | `double` | `0`（`0..15000`） | 开局最小真实墙钟缓冲（按模组倍率折算进负时间 `StartTime`；自动保护缓冲窗不被 `QuickRestart` / `SkipWithGameplayKeys` 掐断，跳过联机/观战/编辑器） |
| `ez/gameplay/outro_delay_ms` | `double` | `1000`（`1000..30000`） | 普通通关最小尾场停顿墙钟 ms（通关瞬间并行启动成绩导入，与长 Storyboard 尾场取并集；停顿期 600ms 尾杀冷却后支持 `SkipCutscene` / 左键点击 / 触屏 / Esc 直达结算，禁用轨道键跳过；跳过联机/编辑器/心流/快速轮换） |
| `ez/gameplay/outro_fc_delay_ms` | `double` | 回退 `outro_delay_ms`（`1000..30000`） | Full Combo 最小尾场停顿墙钟 ms（兼容 Mania `StableClassic` 与 `IsComboHit = false` 断连及回放倒退重置） |
| `ez/gameplay/disable_fail_animation` | `bool` | `false` | 消除原生失败缩放、旋转倾斜、变灰、Masking、红闪、背景压暗与 Note 散落 |
| `ez/gameplay/fail_duration_ms` | `double` | `2500`（`0..15000`） | 失败演出持续时长 ms，到期照常停表并弹出 `FailOverlay`（期间按 Esc 仍经 `FinishTransforms(true)` 立即弹出） |
| `ez/gameplay/fail_audio_mode` | `string` | `"default"` | 失败音轨控制：`"default"`（原生黑胶降速滤波）、`"stop"`（立即停轨静音无滤波）、`"fade"`（短淡出无滤波） |

**涉及文件：**
- `osu.Game/EzOsuGame/ScriptedSkin/EzScriptedSkinGameplayPolicy.cs`、`EzScriptedOutroSkipHandler.cs`
- `osu.Game/Screens/Play/MasterGameplayClockContainer.cs`、`FailAnimationContainer.cs`、`Player.cs`
- `osu.Game.Tests/Skins/ScriptedSkinGameplayPolicyTest.cs`

---

## 六、选歌与 BMS

### 选歌面板

- 谱面面板 / 分组**回退旧 UI**：`Panel*` 系列净删约 700 行，回到本地更紧凑的排版
- 面板背景纹理限制最大宽度，避免超宽图把面板撑变形
- 筛选栏新增「有视频 / 故事板」开关，只显示带视频或故事板的谱面，可与其它条件叠加（OR 语义，区别于单独的 `HasVideo` / `HasStoryboard`）

**涉及文件：**
- `osu.Game/Screens/Select/Panel.cs`、`PanelBeatmap.cs`、`PanelBeatmapSet.cs`、`PanelGroup.cs`、`PanelSetBackground.cs`
- `osu.Game/Beatmaps/BeatmapPanelBackgroundTextureLoaderStore.cs`
- `osu.Game/Screens/Select/FilterControl.cs`、`FilterCriteria.cs`

### BMS 背景音驱动

BMS 的 BGM / 自动轨事件没有携带它们的 hit object，皮肤管线管不到。现在每条播放路径都会在 `Overlays` 上挂一个显式的 `BmsBackgroundSoundDriver`，不再只依赖 BMS 自有播放器。

- 背景音驱动同时处理 BGM 与自动轨事件；BMS 谱面缓存、库同步与索引仓库一并扩展

**涉及文件：**
- `osu.Game.Rulesets.BMS/UI/BmsBackgroundSoundDriver.cs`
- `osu.Game.Rulesets.BMS/BMSRuleset.cs`
- `osu.Game.Rulesets.BMS/Beatmaps/BMSBeatmapManager.cs`、`BMSOsuLibrarySynchronizer.cs`、`BMSBeatmapCache.cs`

---

## 七、其它

### 规则集循环切换

`Ctrl+Tab` 循环切换规则集（最后一个之后回到第一个），与工具栏 `Ctrl+数字` 直选共用同一份规则集列表和音效行为；游玩 / 编辑中不响应。

**涉及文件：**
- `osu.Game/EzOsuGame/Input/EzRulesetCycleHelper.cs`
- `osu.Game/Input/Bindings/GlobalActionContainer.cs`
- `osu.Game.Tests/NonVisual/EzRulesetCycleTest.cs`

### 规则集配置原始 bindable

`IRulesetConfigManager` / `RulesetConfigManager` 开放原始 bindable 查询，规则集外（设置预设、编辑器桥接）可直接读写 Mania 等规则集设置，无需反射。

**涉及文件：**
- `osu.Game/Rulesets/Configuration/IRulesetConfigManager.cs`
- `osu.Game/Rulesets/Configuration/RulesetConfigManager.cs`
- `osu.Game.Tests/NonVisual/RulesetConfigManagerRawBindableTest.cs`

### 自定义开场音乐

在「设置 → 用户界面 → 主菜单 → 启动动画」下方可自选开场音乐（MP3 / OGG / WAV）。开启后启动动画固定为 Welcome，忽略随机与节日开场；音频复制到数据目录 `EzResources/Intro/` 并只保存相对路径，跨重启生效。文件缺失或无法解码时回退内置 Welcome 音乐；「恢复默认」回到原「启动动画」选择。

**涉及文件：**
- `osu.Game/EzOsuGame/Startup/EzIntroLoader.cs`
- `osu.Game/EzOsuGame/Overlays/EzIntroMusicSettings.cs`

### 主菜单 Logo 配色

在「设置 → 用户界面 → Logo 设置」可调整主菜单 Logo。圆形背景支持单色、亚克力、透明与双色垂直渐变，默认渐变为 `#ff66ab → #b6346f`；内部三角形粒子支持关闭、单色与双色渐变，默认渐变为 `#1A2B6B → #3A6BB8`。两者颜色都可独立调整并即时保存。另可隐藏边框、关闭 Logo 音乐缩放抖动、在单色或渐变圆盘上设置透明落日切纹（关闭、静止、从上而下、从下而上；滚动时顶部切纹平滑淡入淡出），以及配置圆形外发光；Synthwave 预设可一键填写金黄到品红渐变、从上而下的切纹与品红光晕、关闭音乐抖动，并保留中心文字和 Logo 贴图选择。以上新设置默认关闭，不改动现有默认值。

**涉及文件：**
- `osu.Game/EzOsuGame/Screens/Menu/EzMenuLogoParticles.cs`
- `osu.Game/EzOsuGame/Screens/Menu/EzMenuLogoBackdrop.cs`
- `osu.Game/EzOsuGame/Screens/Menu/EzMenuLogoSunStripes.cs`
- `osu.Game/EzOsuGame/Screens/Menu/EzMenuLogoGlow.cs`
- `osu.Game/EzOsuGame/Screens/Menu/EzMenuLogoThemePresets.cs`
- `osu.Game/EzOsuGame/Configuration/EzEnumDisplay.cs`
- `osu.Game/EzOsuGame/Configuration/Ez2ConfigManager.cs`
- `osu.Game/EzOsuGame/Localization/EzEnumStrings.cs`
- `osu.Game/EzOsuGame/Localization/EzSettingsStrings.cs`
- `osu.Game/EzOsuGame/Overlays/EzLogoSettings.cs`
- `osu.Game/Overlays/Settings/Sections/UserInterfaceSection.cs`
- `osu.Game/Overlays/Settings/Sections/UserInterface/MainMenuSettings.cs`
- `osu.Game/Screens/Menu/OsuLogo.cs`
- `osu.Game.Tests/NonVisual/EzMenuLogoParticlesConfigTest.cs`

### 独立 Course（自定义段位）模式

支持自由组合本地 Mania 谱面为固定顺序段位卡组（支持自选组内封面与编辑调序），并在跨曲血量继承机制下连续通关：

- **存储与关系闭环**：卡组定义以独立 JSON 文件落盘于数据目录 `EzCourses/Definitions/`，通过 `ContentHash` 做卡组版本对齐；单曲 Pass 经原生 `Player.ImportScore` 写入唯一真实 Realm `ScoreInfo`（标记 `DanMode = true`）与回放，并由 `DanCourseRelationStore` / `CourseStore` 在 Local Profile 关系库中关联运行状态（`Cleared` / `Failed` / `Aborted` / `Invalid`）、轨道 `StartHealth` / `EndHealth` 与 `EnvironmentSnapshotJson` 证据（校验前执行 `r.Refresh()` 防主线程旧视图）；已移除 `CourseScoreInfoHydrator` 内存水合替代方案
- **状态机与跨曲血量**：`CourseCoordinator` / `CourseSession` / `CoursePlayer` 在开局前冻结判定/血槽环境与合法 Mod（硬拦截 NoFail / Autoplay / Cinema / Relax 等禁用 Mod），逐曲继承上一曲末余血、禁用局内 Retry，并在新开局前、全曲通关落盘后、中途 Fail 与主动退出四个节点统一归位血量 `1.0`
- **段位固定环境预设**：卡组定义可绑定 `CourseDanPreset` 固定组合（首批 `IIDX` = `IIDX HitMode` + `IIDX Dan Health`；`跟随全局` 为兼容默认，落盘时省略字段），开局经 `CourseDanPresetResolver.ApplyTo` 冻结进 `CourseSession.FrozenEnvironment`，局内判定窗口、KPoor 路由与 IIDX 段位扣血按预设自动生效，不触碰内容哈希；编组器在备注框下方提供预设循环切换按钮
- **专属结算、历史与真实回放**：`CourseTrackResultsScreen`、`CourseResultsScreen` 与 `CourseHistoryScreen` 直接消费经关系核验的真实 Realm `ScoreInfo`（缺失/不匹配/无效关系投影为可诊断的 `Unavailable` 状态且不计入通关数或 Ghost 候选）；`CourseScorePanelContainer` 按曲序 `1..N` 展示真实成绩卡，并支持通过 `OsuGame.PresentScore` → `ReplayPlayerLoader` → `ReplayPlayer` 携带冻结环境与 `StartHealth` 观看真实回放

**涉及文件：**
- `osu.Game/EzOsuGame/Courses/Models/`（`CourseDefinition` / `CourseDanPreset` / `CourseDanPresetResolver` / `CourseTrackEntry` / `CourseBeatmapSnapshot` / `CourseRunResult` / `CourseTrackResult` / `CourseAggregateStatistics` / `CourseJson`）
- `osu.Game/EzOsuGame/Courses/Storage/`（`CourseStore` / `CourseContentHash` / `CourseResultAggregator`）、`osu.Game/EzOsuGame/LocalProfile/DanCourseRelationStore.cs`
- `osu.Game/EzOsuGame/Courses/Gameplay/`（`CourseCoordinator` / `CourseSession` / `CoursePlayer` / `CourseModValidator`）
- `osu.Game/EzOsuGame/Courses/Screens/`（`CourseSelectScreen` / `CourseBuilderScreen` / `CourseStageScreen` / `CourseTrackResultsScreen` / `CourseResultsScreen` / `CourseHistoryScreen` / `CourseScorePanelContainer`）
- `osu.Game/OsuGame.cs`、`osu.Game/Screens/Play/Player.cs`、`osu.Game/Screens/Play/ReplayPlayerLoader.cs`、`osu.Game/Screens/Play/ReplayPlayer.cs`、`osu.Game/Screens/Play/HUD/HealthDisplay.cs`

### 选歌主题宿主扩展（`ISongSelectThemeHost`）

面向脚本皮肤与自定义选歌主题提供最小宿主桥接契约，允许在不破坏原生筛选/排序/分组引擎与顶栏模式切换的前提下完整接管选歌主视觉：

- **独占视觉租约**：通过 `ISongSelectThemeHost.BeginThemeTakeover()` 隐藏默认斜切主界面与底栏并屏蔽默认卡片输入抢占，同时保活后台 `BeatmapCarousel` / `FilterControl` 筛选与防抖试听；离开、切换皮肤或打开皮肤编辑器时自动完整还原
- **CSX 私有 HUD 组件**：脚本皮肤可向原生可编辑布局目标注册稳定 HUD 代理；编辑器按目标、规则集和自定义布局文件隔离组件，布局仍由原生 JSON 持久化，动态属性沿用原生设置控件生成器
- **本地成绩与 Lamp 缓存**：`EzSongSelectLocalScoreCache` 按规则集与用户单次批查并缓存每张谱面的最佳 Clear Lamp、EX Score、DJ Level、Miss Count 与 Total DJ Point，从游玩/结算返回时自动失效刷新
- **SK-la 兼容策略**：`Beatmania IIDX` 脚本皮肤主入口通过运行时探针检测宿主能力，在 Edge 上动态加载独立脚本 `SongSelectBeatmaniaIidx.csx` 呈现 1:1 IIDX 33rd Sparkle Shower 选歌界面，在原生 `SK-la/Ez2Lazer` 环境下零报错自动回退默认选歌
- **IIDX 列表等级字形** 支持五种难度颜色的 1–15 级原生数字，13–15 复用现有列表字形组合，普通行与选中行采用相同的 48×30 布局
- **CSX 私有 HUD 组件编辑**：Song Select 脚本可将私有 HUD 区域注册为稳定代理，在原生 HUD 编辑器中调整布局并持久化到皮肤布局文件；组件专属属性显示在 HUD override 设置中

**涉及文件：**
- `osu.Game/EzOsuGame/Screens/Select/ISongSelectThemeHost.cs`
- `osu.Game/EzOsuGame/Screens/Select/EzSongSelectLocalScoreCache.cs`
- `osu.Game/Screens/Select/SongSelect.cs`、`osu.Game/Screens/Select/FilterControl.cs`
- `osu.Game/EzOsuGame/ScriptedSkin/ScriptedHudComponentHost.cs`
- `osu.Game.Tests/NonVisual/EzSongSelectThemeHostTest.cs`

---

## 八、已移除

### 桌宠（Live2D）

本分支**不包含**桌宠子系统：`osu.Game/EzOsuGame/Pets/` 全部源码与测试、`EzPetSettings.cs`、`EzSettings.DesktopPet.cs`、`Live2DCSharpSDK` 依赖均已移除。纯净侧 [Ez2Lazer](https://github.com/SK-la/Ez2Lazer) 保留桌宠。

- 上游未改动桌宠路径时，merge 会保留这份删除；上游若改动则产生 modify/delete 冲突，按「保留删除」解析
- `docs/Pets/` 四份文档仍保留在仓库中（与上游一致，不参与编译）

---

## 🔧 构建与运行

```bash
# SDK 11.0.100 / net11.0（见 global.json、osu.Desktop.csproj）
dotnet build osu.Desktop/osu.Desktop.csproj -c Release

# 直接运行
./osu.Desktop/bin/Release/net11.0/Ez2osu!.exe
```

- 不要构建 `osu.sln`：它引用仓库外的 `ez2lazer-framework` 与 `ez2lazer-resources`，两者必须与本仓库同级（`Ez2Lazer.Dependencies.props` 用 `..\ez2lazer-framework\…` 相对探测）
- 需要本地联调 Framework / Resources 时，分别打开 `UseEz2LazerLocalFrameworkProject` / `UseEz2LazerLocalResourcesProject`

## 📚 文档索引

| 文档 | 内容 |
|---|---|
| [docs/UI-SCREEN-MAP.md](docs/UI-SCREEN-MAP.md) | 界面 → 绘制代码映射（改界面前先查这里） |
| [docs/README.md](docs/README.md) | 仓库内文档总索引 |
| [docs/scoring/session.md](docs/scoring/session.md) | 成绩 Session 与重算口径 |
| [docs/mania/stable-classic-hold-note.md](docs/mania/stable-classic-hold-note.md) | Stable 判定下的长条行为 |
| [docs/EZ-UPSTREAM-MERGE.md](docs/EZ-UPSTREAM-MERGE.md) | 上游合并流程 |
| [docs/EzSkinSystemNotes.md](docs/EzSkinSystemNotes.md) | 皮肤系统笔记 |
| [docs/ScriptedSkin-Security.md](docs/ScriptedSkin-Security.md) | 脚本皮肤的信任边界 |

相对上游，本分支删除了 `docs/Ez2ScriptedSkin/`、`docs/EzProScriptedSkin/`、`docs/TestScriptedSkin/` 下的示例 `.csx` 与 `skin.ini`；`docs/Pets/` 保留但与代码无关（见「八、已移除」）。

## 🌐 仓库

- **上游主仓库：** [SK-la/Ez2Lazer](https://github.com/SK-la/Ez2Lazer)
- **本分支：** [KazamataNeri-Love/Ez2Lazer/tree/Edge](https://github.com/KazamataNeri-Love/Ez2Lazer/tree/Edge)
- **配套仓库：** [ez2lazer-framework](https://github.com/SK-la/ez2lazer-framework) / [ez2lazer-resources](https://github.com/SK-la/ez2lazer-resources)

---

# Ez2Lazer 介绍

<p align="center">
  <img width="1280" alt="ez2lazer logo" src="assets/Ez2Lazer-previewr.png">
</p>

<div align="center">
    <a href="https://github.com/SK-la/Ez2Lazer/releases" target="_blank"><img src="https://img.shields.io/badge/Releases-d73a49.svg?logo=github" height="22px" alt="Releases"></a>  
    <a href="https://github.com/SK-la/Ez2Lazer/wiki" target="_blank"><img src="https://img.shields.io/badge/Wiki-0366d6.svg?logo=github" height="22px" alt="Wiki"></a>
    <a href="https://github.com/SK-la/Ez2Lazer" target="_blank"><img src="https://img.shields.io/badge/Game-181717.svg?logo=github" height="22px" alt="Game"></a>
    <a href="https://github.com/SK-la/ez2lazer-framework" target="_blank"><img src="https://img.shields.io/badge/Framework-black.svg?logo=github" height="22px" alt="Framework"></a>
    <a href="https://github.com/SK-la/ez2lazer-resources" target="_blank"><img src="https://img.shields.io/badge/Resources-2ea44f.svg?logo=github" height="22px" alt="Resources"></a>
    <a href="https://space.bilibili.com/4100834" target="_blank"><img src="https://img.shields.io/badge/Bilibili-00A1D6.svg?logo=bilibili&logoColor=white" height="22px" alt="Bilibili"></a>

</div>

<div align="center">

[**English**](README.md) | [中文](README.zh-CN.md)

</div>

# Ez2Lazer

Ez2Lazer is a heavily customized branch based on osu! lazer, focused on Mania/BMS workflows, configurable HUD, switchable judgement systems and analysis tools.

## Licence

Ez2Lazer is based on [osu!](https://github.com/ppy/osu), licensed under the [MIT licence](https://opensource.org/licenses/MIT).  
See [LICENCE](LICENCE) for details. Upstream copyright remains with ppy Pty Ltd; Ez2Lazer modifications are by SK-la.

This does not cover usage of "osu!" or "ppy" branding, which is protected by trademark law.  
Game resources are covered by a separate licence in [ppy/osu-resources](https://github.com/ppy/osu-resources).

## Download and Run

- Latest releases: [SK-la/Ez2Lazer Releases](https://github.com/SK-la/Ez2Lazer/releases)
- Resource pack: [EzResources (OneDrive)](https://1drv.ms/f/c/f3cc2de32b3b7226/IgBk_21pXWxGS68n3ucCBC5lAappj0tXAeQAUBnNG1eWki0?e=nTkpPz)
- Runtime: [.NET 11 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/11.0)

**Auto-update (recommended)**  
- Windows: use `ez2lazer-win-Setup.exe` from Releases (requires [.NET 11 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/11.0)); in-game updates download deltas afterward.  
- For manual installs use `Ez2Lazer_release_*.zip`; zip installs cannot receive delta updates until you switch to Setup once.

> Without EzResources, Ez Pro Skin and Ez HUD widgets will miss textures.

## Documentation

The full documentation now lives in Wiki; this README stays as a quick index.

- Home: [Ez2Lazer Wiki](https://github.com/SK-la/Ez2Lazer/wiki)
- Overview: [Feature Overview](https://github.com/SK-la/Ez2Lazer/wiki/Feature-Overview-English)

### Feature Areas
- [Song Select](https://github.com/SK-la/Ez2Lazer/wiki/Song-Select-English)
- [Game Settings](https://github.com/SK-la/Ez2Lazer/wiki/Game-Settings-English)
- [Skin System](https://github.com/SK-la/Ez2Lazer/wiki/Skin-System-English)
- [Mod System](https://github.com/SK-la/Ez2Lazer/wiki/Mod-System-English)
- [HUD Widgets](https://github.com/SK-la/Ez2Lazer/wiki/HUD-Widgets-English)
- [Editor](https://github.com/SK-la/Ez2Lazer/wiki/Editor-English)
- [Judgement and Health](https://github.com/SK-la/Ez2Lazer/wiki/Judgement-and-Health-English)

## Quick Setup

1. Download the program and extract it to any folder.
2. In settings, use `Change folder location` to point at your data path.
3. Download and extract EzResources into that path (so it sits at `.../EzResources`).

Full steps: [Installation Guide](https://github.com/SK-la/Ez2Lazer/wiki/Installation-Guide-(English))

## Build Instructions

```bash
git clone https://github.com/SK-la/Ez2Lazer
git clone https://github.com/SK-la/ez2lazer-framework
git clone https://github.com/SK-la/ez2lazer-resources
```

Versions of `ez2lazer.Framework` and `ez2lazer.Game.Resources` are maintained in [Ez2Lazer.Dependencies.props](Ez2Lazer.Dependencies.props).

To use local sibling projects during development, toggle the two switches independently:
- `<UseEz2LazerLocalFrameworkProject>true</UseEz2LazerLocalFrameworkProject>` / `-p:UseEz2LazerLocalFrameworkProject=true`
- `<UseEz2LazerLocalResourcesProject>true</UseEz2LazerLocalResourcesProject>` / `-p:UseEz2LazerLocalResourcesProject=true`

Set the matching switch back to `false` to return to the NuGet reference.

Self-built copies hide in-game update settings and do not check SK-la/Ez2Lazer Releases for updates.

---

## Special Thanks
- [osu!](https://github.com/ppy/osu): The original game and framework.
- [YuLiangSSS](https://osu.ppy.sh/users/15889644): Contributed many fun mods.
- [g0v0](https://github.com/GooGuTeam/g0v0-server): Private server support.
- [mania-hub](https://github.com/aleju03/mania-hub): Data display inspiration.
- [MinaCalc](https://github.com/etternagame/etterna): Skill algorithm.
- [Syriiin/osu](https://github.com/Syriiin/osu): PP Plus (PPP) difficulty formulas.

---


## Beyond the Event Horizon

<img src="https://img.shields.io/badge/Beyond_the_Event_Horizon-Archive-4B0082?style=for-the-badge" />

[//]: # (<img src="https://img.shields.io/badge/Ether_Record-001-8A2BE2?style=flat-square" />)

- Thanks to the ether of [zhyzx35607](https://github.com/zhyzx35607), 
the light of the EZ Worldline gained exceptionally abundant evolutionary momentum.



