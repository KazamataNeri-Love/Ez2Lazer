// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Game.Beatmaps;
using osu.Game.Configuration;
using osu.Game.EzOsuGame.Configuration;
using osu.Game.EzOsuGame.Skills;
using osu.Game.EzOsuGame.Skills.Dan;
using osu.Game.Scoring;
using osu.Game.Skinning;
using osuTK.Graphics;

namespace osu.Game.EzOsuGame.HUD.SongSelectCard
{
    /// <summary>
    /// 真实选歌面板向卡片 HUD 组件下发谱面与成绩数据的轻量接口。
    /// 预览屏与组件库缩略图不调用时，组件自动展示内存游离示例数据。
    /// </summary>
    public interface IEzCardDataReceiver
    {
        void ApplySetData(BeatmapSetInfo beatmapSet);

        void ApplyBeatmapData(BeatmapInfo beatmap, WorkingBeatmap? workingBeatmap, double starRating, double pp, double avgKps, double maxKps, EzChartDanVerdict? chartDan, EzSkillTag[]? skillTags);

        void ApplyRank(ScoreRank? rank);

        void ApplyDifficultyTint(Color4? accentColour, double starRating);
    }

    /// <summary>
    /// 选歌谱面卡片原装 HUD 组件基类。
    /// 严格通过 <see cref="EzCardAnchor"/>（9 宫格枚举）暴露锚点/原点设置，禁止裸绑 <see cref="Anchor"/>。
    /// 固定 <see cref="Drawable.Depth"/> 分桶保证渲染层级恒定：
    /// Background(-40) &lt; Cover(-30) &lt; Image(-20) &lt; Lamp(-10) &lt; Info(0)。
    /// </summary>
    public abstract partial class EzCardComponentBase : CompositeDrawable, ISerialisableDrawable, IEzCardDataReceiver
    {
        public const float DEPTH_BACKGROUND = -40f;
        public const float DEPTH_COVER = -30f;
        public const float DEPTH_IMAGE = -20f;
        public const float DEPTH_LAMP = -10f;
        public const float DEPTH_INFO = 0f;

        public const float DEFAULT_CARD_HEIGHT_SET = 80f;
        public const float DEFAULT_CARD_HEIGHT_DIFFICULTY = 60f;
        public const float DEFAULT_CARD_HEIGHT_STANDALONE = 80f;

        public bool UsesFixedAnchor { get; set; }

        [SettingSource("锚点 (Anchor)", "组件相对卡片容器的 9 宫格锚点。")]
        public Bindable<EzCardAnchor> CardAnchor { get; } = new Bindable<EzCardAnchor>(EzCardAnchor.TopLeft);

        [SettingSource("原点 (Origin)", "组件自身的 9 宫格定位原点。")]
        public Bindable<EzCardAnchor> CardOrigin { get; } = new Bindable<EzCardAnchor>(EzCardAnchor.TopLeft);

        private bool suppressAnchorSync;

        protected EzCardComponentBase(float layerDepth = DEPTH_INFO)
        {
            Depth = layerDepth;
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            // 反序列化后先从 Drawable.Anchor / Origin 同步至 9 宫格 Bindable，避免默认值覆盖已保存位置。
            SyncBindablesFromFrameworkAnchor();

            CardAnchor.BindValueChanged(e =>
            {
                if (suppressAnchorSync)
                    return;

                Anchor = EzSongSelectCardConfig.ToFrameworkAnchor(e.NewValue);
            });

            CardOrigin.BindValueChanged(e =>
            {
                if (suppressAnchorSync)
                    return;

                Origin = EzSongSelectCardConfig.ToFrameworkAnchor(e.NewValue);
            });
        }

        /// <summary>
        /// 将当前框架 <see cref="Drawable.Anchor"/> / <see cref="Drawable.Origin"/> 同步到 9 宫格设置项。
        /// </summary>
        public void SyncBindablesFromFrameworkAnchor()
        {
            suppressAnchorSync = true;

            try
            {
                CardAnchor.Value = EzSongSelectCardConfig.FromFrameworkAnchor(Anchor);
                CardOrigin.Value = EzSongSelectCardConfig.FromFrameworkAnchor(Origin);
            }
            finally
            {
                suppressAnchorSync = false;
            }
        }

        public virtual void ApplySetData(BeatmapSetInfo beatmapSet)
        {
        }

        public virtual void ApplyBeatmapData(BeatmapInfo beatmap, WorkingBeatmap? workingBeatmap, double starRating, double pp, double avgKps, double maxKps, EzChartDanVerdict? chartDan, EzSkillTag[]? skillTags)
        {
        }

        public virtual void ApplyRank(ScoreRank? rank)
        {
        }

        public virtual void ApplyDifficultyTint(Color4? accentColour, double starRating)
        {
        }
    }
}
