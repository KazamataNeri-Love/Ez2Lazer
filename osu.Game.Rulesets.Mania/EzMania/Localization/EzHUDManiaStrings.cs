// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Localisation;
using osu.Game.EzOsuGame.Localization;

namespace osu.Game.Rulesets.Mania.EzMania.Localization
{
    public static class EzHUDManiaStrings
    {
        // EzHUDComboCounter & EzHUDComboTitle
        public static readonly LocalisableString ANIMATION_TEMPLATE_LABEL = new EzLocalizationManager.EzLocalisableString("动画模板", "Animation Template");

        public static readonly LocalisableString ANIMATION_TEMPLATE_DESCRIPTION = new EzLocalizationManager.EzLocalisableString(
            "默认内置，和另一个组件互不影响。切换全局主题时套用到这里，之后仍可单独改成内置或其他主题。",
            "Built-in by default, independent of the other component. Changing the global theme applies it here; it can still be set back to built-in or another theme afterwards.");

        public static readonly LocalisableString FONT_LABEL = new EzLocalizationManager.EzLocalisableString("字体", "Font");
        public static readonly LocalisableString FONT_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("加载来自EzResources的自定义资源", "Load custom resources from EzResources.");

        public static readonly LocalisableString EFFECT_TYPE_LABEL = new EzLocalizationManager.EzLocalisableString("动画效果", "Animation Effect");
        public static readonly LocalisableString EFFECT_TYPE_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("选择动画效果类型", "Select animation effect type.");

        public static readonly LocalisableString EFFECT_ORIGIN_LABEL = new EzLocalizationManager.EzLocalisableString("动效原点", "Effect Origin");
        public static readonly LocalisableString EFFECT_ORIGIN_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("设置动画效果的原点位置", "Set the origin position of the animation effect.");

        public static readonly LocalisableString EFFECT_START_FACTOR_LABEL = new EzLocalizationManager.EzLocalisableString("动效起始系数", "Effect Start Factor");
        public static readonly LocalisableString EFFECT_START_FACTOR_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("动画开始时的缩放或位移系数", "Scaling or displacement factor at animation start.");

        public static readonly LocalisableString EFFECT_END_FACTOR_LABEL = new EzLocalizationManager.EzLocalisableString("动效结束系数", "Effect End Factor");
        public static readonly LocalisableString EFFECT_END_FACTOR_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("动画结束时的缩放或位移系数", "Scaling or displacement factor at animation end.");

        public static readonly LocalisableString EFFECT_START_DURATION_LABEL = new EzLocalizationManager.EzLocalisableString("动效起始时长", "Effect Start Duration");
        public static readonly LocalisableString EFFECT_START_DURATION_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("动画开始阶段的持续时间（毫秒）", "Duration of the animation start phase (milliseconds).");

        public static readonly LocalisableString EFFECT_END_DURATION_LABEL = new EzLocalizationManager.EzLocalisableString("动效结束时长", "Effect End Duration");
        public static readonly LocalisableString EFFECT_END_DURATION_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("动画结束阶段的持续时间（毫秒）", "Duration of the animation end phase (milliseconds).");

        // NeriComboCounter
        public static readonly LocalisableString PEAK_SCALE_LABEL = new EzLocalizationManager.EzLocalisableString("峰值缩放", "Peak Scale");
        public static readonly LocalisableString PEAK_SCALE_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("连击变化时数字放大的峰值倍数，不随连打累积", "Peak scale applied to the combo digits; it does not accumulate during combos.");

        public static readonly LocalisableString TILT_HEIGHT_LABEL = new EzLocalizationManager.EzLocalisableString("峰值斜排高度", "Peak Tilt Height");
        public static readonly LocalisableString TILT_HEIGHT_DESCRIPTION = new EzLocalizationManager.EzLocalisableString(
            "峰值时数字沿斜线展开，最高位与最低位的绝对竖直偏移等于该值，单位为字高。静止时回到水平，位数变化时两端绝对值不变",
            "On the peak the digits spread on a tilt; the absolute vertical offset of the first and last digit equals this value, in glyph heights. They return to a level line at rest, and the absolute offset stays the same as the digit count changes.");

        public static readonly LocalisableString EXPAND_WIDTH_LABEL = new EzLocalizationManager.EzLocalisableString("峰值水平展开", "Peak Horizontal Spread");
        public static readonly LocalisableString EXPAND_WIDTH_DESCRIPTION = new EzLocalizationManager.EzLocalisableString(
            "峰值时数字额外拉开，最高位与最低位的绝对水平偏移等于该值，单位为字高。静止时回到原间距，位数变化时两端绝对值不变",
            "On the peak the digits spread horizontally; the absolute horizontal offset of the first and last digit equals this value, in glyph heights. They return to the resting spacing afterwards, and the absolute offset stays the same as the digit count changes.");

        public static readonly LocalisableString SHIFT_WIDTH_LABEL = new EzLocalizationManager.EzLocalisableString("峰值X轴位移", "Peak Horizontal Shift");
        public static readonly LocalisableString SHIFT_WIDTH_DESCRIPTION = new EzLocalizationManager.EzLocalisableString(
            "峰值时整组数字沿水平方向移动，单位为字高，正值向右。静止时回到原位",
            "On the peak the whole group of digits shifts horizontally, in glyph heights; positive values move right. It returns to the original position at rest.");

        public static readonly LocalisableString SHIFT_HEIGHT_LABEL = new EzLocalizationManager.EzLocalisableString("峰值Y轴位移", "Peak Vertical Shift");
        public static readonly LocalisableString SHIFT_HEIGHT_DESCRIPTION = new EzLocalizationManager.EzLocalisableString(
            "峰值时整组数字沿竖直方向移动，单位为字高，正值向下。仅当组件锚点位于顶部或底部时生效，静止时回到原位",
            "On the peak the whole group of digits shifts vertically, in glyph heights; positive values move down. It only applies when the anchor sits at the top or the bottom, and it returns to the original position at rest.");

        public static readonly LocalisableString ROLL_DURATION_LABEL = new EzLocalizationManager.EzLocalisableString("数字滚动时长", "Digit Rolling Duration");
        public static readonly LocalisableString ROLL_DURATION_DESCRIPTION = new EzLocalizationManager.EzLocalisableString(
            "数字变化时的滚动时长（毫秒），0 为瞬时切换",
            "Duration of the digit roll animation in milliseconds; 0 switches instantly.");

        // EzHUDHitTiming
        public static readonly LocalisableString OFFSET_NUMBER_FONT_LABEL = new EzLocalizationManager.EzLocalisableString("偏移数字字体", "Offset Number Font");
        public static readonly LocalisableString OFFSET_NUMBER_FONT_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("设置偏移数值的字体样式", "Set the font style for offset numbers.");

        public static readonly LocalisableString OFFSET_TEXT_FONT_LABEL = new EzLocalizationManager.EzLocalisableString("偏移文本字体", "Offset Text Font");
        public static readonly LocalisableString OFFSET_TEXT_FONT_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("设置偏移文本的字体样式", "Set the font style for offset text.");

        public static readonly LocalisableString SINGLE_SHOW_EL_LABEL = new EzLocalizationManager.EzLocalisableString("单独显示E/L", "Single Show E/L");
        public static readonly LocalisableString SINGLE_SHOW_EL_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("仅单独显示Early或Late", "Show only Early or Late separately.");

        public static readonly LocalisableString DISPLAYING_THRESHOLD_LABEL = new EzLocalizationManager.EzLocalisableString("显示阈值", "Displaying Threshold");
        public static readonly LocalisableString DISPLAYING_THRESHOLD_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("小于此阈值的判定将不显示", "Judgments below this threshold will not be displayed.");

        public static readonly LocalisableString DISPLAY_DURATION_LABEL = new EzLocalizationManager.EzLocalisableString("持续时间", "Display Duration");
        public static readonly LocalisableString DISPLAY_DURATION_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("判定显示的持续时间（毫秒）", "Duration before the display disappears (milliseconds).");

        public static readonly LocalisableString SYMMETRY_OFFSET_LABEL = new EzLocalizationManager.EzLocalisableString("对称间距", "Symmetrical Spacing");
        public static readonly LocalisableString SYMMETRY_OFFSET_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("左右文本之间的对称间距", "Symmetrical spacing between left and right text.");

        public static readonly LocalisableString TEXT_ALPHA_LABEL = new EzLocalizationManager.EzLocalisableString("文本透明度", "Text Alpha");
        public static readonly LocalisableString TEXT_ALPHA_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("偏移文本的透明度值", "The alpha value of the offset text.");

        public static readonly LocalisableString NUMBER_ALPHA_LABEL = new EzLocalizationManager.EzLocalisableString("数字透明度", "Number Alpha");
        public static readonly LocalisableString NUMBER_ALPHA_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("偏移数字的透明度值", "The alpha value of the offset number.");

        public static readonly LocalisableString MARKERS_HEIGHT_LABEL = new EzLocalizationManager.EzLocalisableString("标记高度", "Markers Height");
        public static readonly LocalisableString MARKERS_HEIGHT_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("判定标记的高度", "Height of the judgement markers.");

        public static readonly LocalisableString MOVE_HEIGHT_LABEL = new EzLocalizationManager.EzLocalisableString("移动高度", "Move Height");
        public static readonly LocalisableString MOVE_HEIGHT_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("标记移动的垂直范围", "Vertical range for marker movement.");

        public static readonly LocalisableString BACKGROUND_ALPHA_LABEL = new EzLocalizationManager.EzLocalisableString("背景透明度", "Background Alpha");
        public static readonly LocalisableString BACKGROUND_ALPHA_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("背景框的透明度", "Alpha value of the background box.");

        public static readonly LocalisableString BACKGROUND_COLOUR_LABEL = new EzLocalizationManager.EzLocalisableString("背景颜色", "Background Colour");
        public static readonly LocalisableString BACKGROUND_COLOUR_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("背景框的颜色", "Colour of the background box.");

        public static readonly LocalisableString BACKGROUND_GRADIENT_LABEL = new EzLocalizationManager.EzLocalisableString("背景渐变", "Background Gradient");
        public static readonly LocalisableString BACKGROUND_GRADIENT_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("背景由中间向上下渐变至透明", "Fade the background from the centre to transparent at the top and bottom.");

        public static readonly LocalisableString UNIFIED_MOVEMENT_LABEL = new EzLocalizationManager.EzLocalisableString("整体移动", "Unified Movement");
        public static readonly LocalisableString UNIFIED_MOVEMENT_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("所有标记按全键平均偏差一起移动", "Move all markers together based on the average deviation across all keys.");

        public static readonly LocalisableString STOP_MOVEMENT_LABEL = new EzLocalizationManager.EzLocalisableString("停止移动", "Stop Movement");
        public static readonly LocalisableString STOP_MOVEMENT_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("开启后判定标记不再移动", "When enabled, judgement markers stay fixed and no longer move.");

        public static readonly LocalisableString MATCH_PANEL_WIDTH_LABEL = new EzLocalizationManager.EzLocalisableString("关联Mania面板总宽", "Match Mania Stage Width");
        public static readonly LocalisableString MATCH_PANEL_WIDTH_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("开启后 HUD 列宽与 Mania 面板一致", "When enabled, HUD column widths match the Mania playfield panel.");

        public static readonly LocalisableString MATCH_HIT_POSITION_LABEL = new EzLocalizationManager.EzLocalisableString("关联判定线高度", "Match Hit Position Height");
        public static readonly LocalisableString MATCH_HIT_POSITION_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("开启后高度与 Ez 判定线高度设置一致", "When enabled, height follows the Ez HitPosition setting.");

        public static readonly LocalisableString MATCH_HIT_POSITION_LAYOUT_LABEL = new EzLocalizationManager.EzLocalisableString("关联判定线位置", "Match Hit Position Layout");

        public static readonly LocalisableString MATCH_HIT_POSITION_LAYOUT_DESCRIPTION = new EzLocalizationManager.EzLocalisableString(
            "开启后锚点为底部中心、原点为中心，纵坐标对齐判定线高度",
            "When enabled, uses bottom-centre anchor, centre origin, and aligns Y to the hit position.");

        // NeriHUDHitResultScore (1:1 IIDX Judge)
        public static readonly LocalisableString NERI_HIT_RESULT_SCORE_COMPONENT_NAME = new EzLocalizationManager.EzLocalisableString("IIDX 判定区", "IIDX Judge Display");

        public static readonly LocalisableString IIDX_JUDGE_THEME_LABEL = new EzLocalizationManager.EzLocalisableString("判定主题", "Judge Theme");
        public static readonly LocalisableString IIDX_JUDGE_THEME_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("独立加载 EzResources/GameTheme 下的判定与连击资源（不受全局主题覆写）", "Independently load judge and combo assets from EzResources/GameTheme.");

        public static readonly LocalisableString IIDX_JUDGE_DISPLAY_MODE_LABEL = new EzLocalizationManager.EzLocalisableString("显示模式", "Judge Display");
        public static readonly LocalisableString IIDX_JUDGE_DISPLAY_MODE_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("切换判定字+连击、仅居中连击或仅判定字", "Switch between Text + Combo, Combo Only (centered), or Text Only.");
        public static readonly LocalisableString IIDX_JUDGE_DISPLAY_TEXT_COMBO = new EzLocalizationManager.EzLocalisableString("判定字 + 连击", "Text + Combo");
        public static readonly LocalisableString IIDX_JUDGE_DISPLAY_COMBO_ONLY = new EzLocalizationManager.EzLocalisableString("仅连击（居中）", "Combo Only (Centered)");
        public static readonly LocalisableString IIDX_JUDGE_DISPLAY_TEXT_ONLY = new EzLocalizationManager.EzLocalisableString("仅判定字", "Text Only");

        public static readonly LocalisableString IIDX_JUDGE_FONT_SIZE_LABEL = new EzLocalizationManager.EzLocalisableString("判定缩放（%）", "Judge Font Size (%)");
        public static readonly LocalisableString IIDX_JUDGE_FONT_SIZE_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("按 IIDX 街机 10%–300% 档位缩放判定字与连击数", "Scale the judge word and combo digits from 10% to 300% in 10% steps.");

        public static readonly LocalisableString IIDX_JUDGE_WORD_GAP_LABEL = new EzLocalizationManager.EzLocalisableString("判定字与连击间距", "Word-Number Gap");
        public static readonly LocalisableString IIDX_JUDGE_WORD_GAP_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("微调判定字与右侧连击数字之间的像素间距（0 为街机默认）", "Adjust pixel gap between judge word and combo digits (0 = arcade default).");

        public static readonly LocalisableString IIDX_JUDGE_FLICKER_LABEL = new EzLocalizationManager.EzLocalisableString("判定闪烁", "Judge Flicker");
        public static readonly LocalisableString IIDX_JUDGE_FLICKER_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("开启时复刻 IIDX 120Hz PGREAT 三色彩闪与非 PGREAT 500ms 闪烁；关闭时常亮", "Replicates IIDX 120Hz PGREAT 3-colour cycle and non-PGREAT blink when enabled.");

        public static readonly LocalisableString IIDX_JUDGE_DURATION_LABEL = new EzLocalizationManager.EzLocalisableString("判定显示时长（ms）", "Display Duration (ms)");
        public static readonly LocalisableString IIDX_JUDGE_DURATION_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("单次判定的停留时长，IIDX 街机默认为 500ms", "Duration each judgement remains visible; arcade IIDX default is 500ms.");

        public static readonly LocalisableString IIDX_FAST_SLOW_POSITION_LABEL = new EzLocalizationManager.EzLocalisableString("FAST / SLOW 位置", "FAST / SLOW");
        public static readonly LocalisableString IIDX_FAST_SLOW_POSITION_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("对应 IIDX 街机 FAST / SLOW 位置预设（Type A 上方 / Type B 侧边 / Type C 下方 / 关闭）", "Arcade FAST / SLOW position preset (Type A above, Type B side, Type C below, or Off).");

        public static readonly LocalisableString IIDX_DETAIL_POS_OFF = new EzLocalizationManager.EzLocalisableString("关闭", "OFF");
        public static readonly LocalisableString IIDX_DETAIL_POS_TYPE_A = new EzLocalizationManager.EzLocalisableString("Type A（判定上方）", "Type A");
        public static readonly LocalisableString IIDX_DETAIL_POS_TYPE_B = new EzLocalizationManager.EzLocalisableString("Type B（判定外侧）", "Type B");
        public static readonly LocalisableString IIDX_DETAIL_POS_TYPE_C = new EzLocalizationManager.EzLocalisableString("Type C（判定下方）", "Type C");

        public static readonly LocalisableString IIDX_FAST_SLOW_TRIGGER_LABEL = new EzLocalizationManager.EzLocalisableString("FAST / SLOW 触发范围", "FAST / SLOW Trigger");
        public static readonly LocalisableString IIDX_FAST_SLOW_TRIGGER_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("选择仅非 PGREAT 显示、超过毫秒阈值显示或全部非 0 偏移显示", "Choose when FAST / SLOW appears.");
        public static readonly LocalisableString IIDX_FAST_SLOW_TRIGGER_NON_PERFECT = new EzLocalizationManager.EzLocalisableString("仅非 PGREAT（IIDX 标准）", "Non-PGREAT (IIDX Standard)");
        public static readonly LocalisableString IIDX_FAST_SLOW_TRIGGER_THRESHOLD = new EzLocalizationManager.EzLocalisableString("按偏移阈值（ms）", "Offset Threshold (ms)");
        public static readonly LocalisableString IIDX_FAST_SLOW_TRIGGER_ALL = new EzLocalizationManager.EzLocalisableString("全部非 0 偏移", "All Non-Zero Offsets");

        public static readonly LocalisableString IIDX_FAST_SLOW_THRESHOLD_LABEL = new EzLocalizationManager.EzLocalisableString("FAST / SLOW 阈值（ms）", "FAST / SLOW Threshold (ms)");
        public static readonly LocalisableString IIDX_FAST_SLOW_THRESHOLD_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("仅在触发范围为“按偏移阈值”时生效", "Minimum absolute offset in ms when using Threshold trigger.");

        public static readonly LocalisableString IIDX_SCRATCH_FS_LABEL = new EzLocalizationManager.EzLocalisableString("盘轨独立 FAST / SLOW", "Scratch FAST / SLOW");
        public static readonly LocalisableString IIDX_SCRATCH_FS_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("7K1S/14K2S 盘轨优先使用 SEarly / SLate 独立一行显示", "Displays separate S-FAST / S-SLOW for scratch lanes in 7K1S/14K2S.");

        public static readonly LocalisableString IIDX_FAST_SLOW_OFFSET_X_LABEL = new EzLocalizationManager.EzLocalisableString("FAST / SLOW X 偏移", "FAST / SLOW Offset X");
        public static readonly LocalisableString IIDX_FAST_SLOW_OFFSET_Y_LABEL = new EzLocalizationManager.EzLocalisableString("FAST / SLOW Y 偏移", "FAST / SLOW Offset Y");
        public static readonly LocalisableString IIDX_FAST_SLOW_SHOW_MS_LABEL = new EzLocalizationManager.EzLocalisableString("显示偏移毫秒数", "Show Offset (ms)");
        public static readonly LocalisableString IIDX_FAST_SLOW_SHOW_MS_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("在 FAST / SLOW 旁附带当前打击的 ±ms 偏移值", "Append the hit offset in ms beside FAST / SLOW.");

        public static readonly LocalisableString IIDX_GHOST_POSITION_LABEL = new EzLocalizationManager.EzLocalisableString("Ghost 实时分差位置", "Ghost Position");
        public static readonly LocalisableString IIDX_GHOST_POSITION_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("显示基于 EX Score（2×一级 + 二级）的实时分差，Type A 与 FAST/SLOW 自动并排错位", "Display live EX Score delta (2x Perfect + Great). Type A shifts beside FAST/SLOW.");

        public static readonly LocalisableString IIDX_GHOST_TARGET_LABEL = new EzLocalizationManager.EzLocalisableString("Ghost 对比来源", "Ghost Target");
        public static readonly LocalisableString IIDX_GHOST_TARGET_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("优先对比本谱最佳成绩（无记录时回退目标等级），或始终对比目标等级", "Compare against My Best (falling back to target rank) or Target Only.");
        public static readonly LocalisableString IIDX_GHOST_TARGET_MYBEST = new EzLocalizationManager.EzLocalisableString("My Best → 目标等级", "My Best -> Target");
        public static readonly LocalisableString IIDX_GHOST_TARGET_ONLY = new EzLocalizationManager.EzLocalisableString("仅目标等级", "Target Only");

        public static readonly LocalisableString IIDX_GHOST_RANK_LABEL = new EzLocalizationManager.EzLocalisableString("目标等级线", "Target Rank");
        public static readonly LocalisableString IIDX_GHOST_RANK_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("目标 EX 比例线（AAA=8/9、AA=7/9、A=6/9、MAX=满分）", "Target EX Score ratio (AAA=8/9, AA=7/9, A=6/9, MAX=100%).");

        public static readonly LocalisableString IIDX_GHOST_COLOUR_LABEL = new EzLocalizationManager.EzLocalisableString("Ghost 分差配色", "Ghost Colour");
        public static readonly LocalisableString IIDX_GHOST_COLOUR_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("正分差白色 / 负分差红色，或全程纯白", "White for positive and red for negative, or white only.");
        public static readonly LocalisableString IIDX_GHOST_COLOUR_WR = new EzLocalizationManager.EzLocalisableString("白 / 红", "White / Red");
        public static readonly LocalisableString IIDX_GHOST_COLOUR_W = new EzLocalizationManager.EzLocalisableString("纯白", "White Only");

        public static readonly LocalisableString IIDX_GHOST_OFFSET_X_LABEL = new EzLocalizationManager.EzLocalisableString("Ghost X 偏移", "Ghost Offset X");
        public static readonly LocalisableString IIDX_GHOST_OFFSET_Y_LABEL = new EzLocalizationManager.EzLocalisableString("Ghost Y 偏移", "Ghost Offset Y");

        public static readonly LocalisableString IIDX_TIMING_BAR_SHOW_LABEL = new EzLocalizationManager.EzLocalisableString("显示判定偏移条", "Show Timing Bar");
        public static readonly LocalisableString IIDX_TIMING_BAR_SHOW_DESCRIPTION = new EzLocalizationManager.EzLocalisableString("在判定区上/下方整合显示近期打击偏移分布条", "Show an integrated hit timing error bar above or below the judge area.");

        public static readonly LocalisableString IIDX_TIMING_BAR_POS_LABEL = new EzLocalizationManager.EzLocalisableString("偏移条位置", "Timing Bar Position");
        public static readonly LocalisableString IIDX_TIMING_BAR_POS_ABOVE = new EzLocalizationManager.EzLocalisableString("判定上方", "Above");
        public static readonly LocalisableString IIDX_TIMING_BAR_POS_BELOW = new EzLocalizationManager.EzLocalisableString("判定下方", "Below");

        public static readonly LocalisableString IIDX_TIMING_BAR_OFFSET_Y_LABEL = new EzLocalizationManager.EzLocalisableString("偏移条 Y 偏移", "Timing Bar Offset Y");
        public static readonly LocalisableString IIDX_TIMING_BAR_WIDTH_LABEL = new EzLocalizationManager.EzLocalisableString("偏移条宽度", "Timing Bar Width");
        public static readonly LocalisableString IIDX_TIMING_BAR_HEIGHT_LABEL = new EzLocalizationManager.EzLocalisableString("偏移条高度", "Timing Bar Height");
        public static readonly LocalisableString IIDX_TIMING_BAR_RANGE_LABEL = new EzLocalizationManager.EzLocalisableString("偏移条量程（±ms）", "Timing Bar Range (±ms)");
        public static readonly LocalisableString IIDX_TIMING_BAR_FADE_LABEL = new EzLocalizationManager.EzLocalisableString("刻度淡出时长（ms）", "Tick Fade Duration (ms)");
    }
}
