// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Globalization;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Localisation;
using osu.Game.Configuration;
using osu.Game.EzOsuGame.Localization;
using osu.Game.Rulesets.Scoring;
using osu.Game.Skinning;
using osuTK;

namespace osu.Game.EzOsuGame.HUD
{
    /// <summary>
    /// 跨规则集数字血量 HUD：复用皮肤编辑器可选主题的 <c>combo/number/{digit}</c> 字形，把当前血量显示成 0–100 的整数。
    /// 与连击组件完全独立：不参与 Combo 动画、变色与 0 值隐藏，失败动画期间保持可见并显示 0。
    /// </summary>
    [LocalisableDescription(typeof(EzHUDStrings), nameof(EzHUDStrings.HEALTH_COMPONENT_NAME))]
    public partial class NeriHUDHealth : CompositeDrawable, ISerialisableDrawable, IEzHudThemeTarget
    {
        private const int full_health = 100;

        public bool UsesFixedAnchor { get; set; }

        EzHudThemeSlot IEzHudThemeTarget.Slot => EzHudThemeSlot.Health;

        Bindable<string> IEzHudThemeTarget.Theme => ThemeName;

        // 皮肤编辑器预览层没有血量处理器，此时固定显示满血。
        [Resolved(canBeNull: true)]
        private HealthProcessor? healthProcessor { get; set; }

        [SettingSource(typeof(EzHUDStrings), nameof(EzHUDStrings.HEALTH_THEME_LABEL), nameof(EzHUDStrings.HEALTH_THEME_DESCRIPTION), SettingControlType = typeof(EzSelectorEnumList))]
        public Bindable<string> ThemeName { get; } = new Bindable<string>(EzSelectorEnumList.DEFAULT_NAME);

        // 血量绑定按字段持有：局部变量会被回收，绑定随之失效。
        private IBindable<double>? boundHealth;

        private readonly Bindable<string> numberThemeName = new Bindable<string>(EzSelectorEnumList.DEFAULT_NAME);
        private readonly EzSpriteText numberText;

        // -1 表示还没有写入任何文本，首次写入总是生效。
        private int lastDisplayedHealth = -1;

        public NeriHUDHealth()
        {
            RelativeSizeAxes = Axes.None;
            AutoSizeAxes = Axes.Both;

            numberText = new NeriHealthSpriteText(numberThemeName);
            updateDisplayedHealth(full_health);
            AddInternal(numberText);
        }

        /// <summary>测试用：当前显示的整数血量。</summary>
        internal int LastDisplayedHealth => lastDisplayedHealth;

        /// <summary>测试用：承载数字的内部文本。</summary>
        internal EzSpriteText NumberText => numberText;

        protected override void LoadComplete()
        {
            base.LoadComplete();

            // 组件级主题单向驱动内部文本；不订阅全局 Ez2Setting.GameThemeName，避免全局切换覆写组件持久化的主题。
            ThemeName.BindValueChanged(e =>
            {
                numberThemeName.Value = EzGameThemeNames.Normalize(e.NewValue);
                numberText.Invalidate();
            }, true);

            if (healthProcessor == null)
                return;

            boundHealth = healthProcessor.Health.GetBoundCopy();
            boundHealth.BindValueChanged(e => updateDisplayedHealth(GetDisplayHealth(e.NewValue)), true);
        }

        protected override void UpdateAfterChildren()
        {
            // 量的是子文本未缩放的自然高度，缩放不会反过来改变它，因此逐帧计算不会自我反馈。
            applyGlyphScale();
            base.UpdateAfterChildren();
        }

        protected override void Dispose(bool isDisposing)
        {
            boundHealth?.UnbindAll();
            base.Dispose(isDisposing);
        }

        private void applyGlyphScale()
        {
            float height = numberText.Height;
            float scale = height <= 0 ? 1 : EzComboText.GLYPH_TARGET_HEIGHT / height;

            if (Math.Abs(numberText.Scale.Y - scale) < 0.0001f)
                return;

            numberText.Scale = new Vector2(scale);
        }

        private void updateDisplayedHealth(int health)
        {
            if (!NeedsRefresh(lastDisplayedHealth, health))
                return;

            lastDisplayedHealth = health;
            numberText.Text = health.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// 归一化血量换算成展示整数：失败或未开始（≤ 0，含 <see cref="double.NaN"/>）为 0，满血及以上为 100，
        /// 其余正值先按 6 位小数抹掉浮点误差再向上取整，落在 1–100。
        /// </summary>
        internal static int GetDisplayHealth(double normalizedHealth)
        {
            if (double.IsNaN(normalizedHealth) || normalizedHealth <= 0)
                return 0;

            if (normalizedHealth >= 1)
                return full_health;

            return Math.Clamp((int)Math.Ceiling(Math.Round(normalizedHealth * 100.0, 6)), 1, full_health);
        }

        /// <summary>
        /// 整数没变化就不重写文本：血量回调在一帧里可能连续触发，字形重建不必跟着刷新。
        /// </summary>
        internal static bool NeedsRefresh(int displayedHealth, int currentHealth) => currentHealth != displayedHealth;

        private partial class NeriHealthSpriteText : EzSpriteText
        {
            public NeriHealthSpriteText(Bindable<string> themeName)
                : base(c => c.ToString(), themeName)
            {
            }

            // 只取连击数字字形：血量没有 Early / Late / Title 这类特殊字符。
            protected override string[] GetPossiblePaths(string themeName, string lookup, char character)
                => new[] { $"GameTheme/{themeName}/combo/number/{lookup}" };
        }
    }
}
