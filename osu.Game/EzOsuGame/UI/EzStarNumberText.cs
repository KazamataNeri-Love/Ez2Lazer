// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Globalization;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Graphics.Textures;
using osu.Game.EzOsuGame.HUD;
using osu.Game.Graphics;
using osu.Game.Graphics.Sprites;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.EzOsuGame.UI
{
    /// <summary>
    /// Song Select 星级数字控件。
    /// 支持从 <c>GameTheme/{ThemeName}/combo/number/{字符}</c> 读取两位小数空格格式位图字形；
    /// 任一数字字符缺失纹理时整段回退普通数字字体，且不绘制星形图标。
    /// 不继承 EzSpriteText，不注册局内预热服务。
    /// </summary>
    public partial class EzStarNumberText : CompositeDrawable
    {
        private const float default_font_size = 14f;
        private const float space_width_ratio = 0.28f;

        private readonly Func<string, Texture?>? textureResolverOverride;

        [Resolved(canBeNull: true)]
        private EzResourceStore? ezResources { get; set; }

        [Resolved(canBeNull: true)]
        private OsuColour? colours { get; set; }

        private double starRating;
        private float fontSize = default_font_size;
        private Color4 baseColour = Color4.White;

        private readonly FillFlowContainer glyphFlow;
        private readonly OsuSpriteText fallbackText;

        /// <summary>
        /// 当前使用的主题名（读取 <c>GameTheme/{ThemeName}/combo/number/{字符}</c>）。
        /// </summary>
        public Bindable<string> ThemeName { get; } = new Bindable<string>(EzGameThemeNames.DEFAULT);

        /// <summary>
        /// 是否启用主题位图字形。
        /// </summary>
        public BindableBool UseThemeGlyphs { get; } = new BindableBool(true);

        /// <summary>
        /// 是否按原始星级值动态染色。
        /// </summary>
        public BindableBool UseDynamicColour { get; } = new BindableBool(true);

        /// <summary>
        /// 当前原始星级值。
        /// </summary>
        public double StarRating
        {
            get => starRating;
            set
            {
                double sanitized = SanitizeStarRating(value);
                if (Math.Abs(starRating - sanitized) < 1e-9)
                    return;

                starRating = sanitized;
                if (IsLoaded)
                    refreshContent();
            }
        }

        /// <summary>
        /// 目标字体 / 字形高度。
        /// </summary>
        public float FontSize
        {
            get => fontSize;
            set
            {
                float sanitized = Math.Max(1f, float.IsFinite(value) ? value : default_font_size);
                if (Math.Abs(fontSize - sanitized) < 1e-4f)
                    return;

                fontSize = sanitized;
                if (IsLoaded)
                    refreshContent();
            }
        }

        /// <summary>
        /// 关闭动态染色时的基准颜色。
        /// </summary>
        public Color4 BaseColour
        {
            get => baseColour;
            set
            {
                if (baseColour == value)
                    return;

                baseColour = value;
                if (IsLoaded)
                    applyColour();
            }
        }

        /// <summary>
        /// 当前是否正在使用主题位图字形渲染。
        /// </summary>
        public bool IsUsingThemeGlyphs { get; private set; }

        /// <summary>
        /// 当前格式化后的星级文本（两位小数并以空格替代小数点）。
        /// </summary>
        public string FormattedText { get; private set; } = FormatStarRating(0);

        /// <summary>
        /// 构造星级数字控件；可选传入纹理解析器用于测试或自定义资源注入。
        /// </summary>
        public EzStarNumberText(Func<string, Texture?>? textureResolver = null)
        {
            textureResolverOverride = textureResolver;
            AutoSizeAxes = Axes.Both;

            InternalChildren = new Drawable[]
            {
                glyphFlow = new FillFlowContainer
                {
                    AutoSizeAxes = Axes.Both,
                    Direction = FillDirection.Horizontal,
                    Anchor = Anchor.CentreLeft,
                    Origin = Anchor.CentreLeft,
                    Alpha = 0,
                },
                fallbackText = new OsuSpriteText
                {
                    Anchor = Anchor.CentreLeft,
                    Origin = Anchor.CentreLeft,
                    Font = OsuFont.Numeric.With(size: fontSize),
                    Text = FormattedText,
                },
            };
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            ThemeName.BindValueChanged(_ => refreshContent());
            UseThemeGlyphs.BindValueChanged(_ => refreshContent());
            UseDynamicColour.BindValueChanged(_ => applyColour());

            refreshContent();
        }

        /// <summary>
        /// 将星级格式化为两位小数并用空格替代小数点（例如 <c>2.92</c> → <c>2 92</c>）。
        /// </summary>
        public static string FormatStarRating(double starRating)
        {
            double sanitized = SanitizeStarRating(starRating);
            return sanitized.ToString("0.00", CultureInfo.InvariantCulture).Replace('.', ' ');
        }

        /// <summary>
        /// 规范化星级数值，确保非有限值与负数归零。
        /// </summary>
        public static double SanitizeStarRating(double starRating)
        {
            if (!double.IsFinite(starRating) || starRating < 0)
                return 0;

            return starRating;
        }

        private void refreshContent()
        {
            FormattedText = FormatStarRating(starRating);
            glyphFlow.Clear();

            bool glyphsResolved = false;

            if (UseThemeGlyphs.Value)
            {
                string theme = EzGameThemeNames.Normalize(ThemeName.Value);
                var textures = tryResolveAllGlyphs(theme, FormattedText);

                if (textures != null)
                {
                    for (int i = 0; i < FormattedText.Length; i++)
                    {
                        char ch = FormattedText[i];

                        if (ch == ' ')
                        {
                            glyphFlow.Add(new Container
                            {
                                Width = fontSize * space_width_ratio,
                                Height = fontSize,
                                Anchor = Anchor.CentreLeft,
                                Origin = Anchor.CentreLeft,
                            });
                            continue;
                        }

                        var texture = textures[i]!;
                        float scale = texture.Height > 0 ? fontSize / texture.Height : 1f;

                        glyphFlow.Add(new Sprite
                        {
                            Texture = texture,
                            Size = new Vector2(texture.Width * scale, fontSize),
                            Anchor = Anchor.CentreLeft,
                            Origin = Anchor.CentreLeft,
                        });
                    }

                    glyphsResolved = true;
                }
            }

            IsUsingThemeGlyphs = glyphsResolved;

            if (glyphsResolved)
            {
                glyphFlow.Alpha = 1;
                fallbackText.Alpha = 0;
            }
            else
            {
                glyphFlow.Alpha = 0;
                fallbackText.Font = OsuFont.Numeric.With(size: fontSize);
                fallbackText.Text = FormattedText;
                fallbackText.Alpha = 1;
            }

            applyColour();
        }

        private List<Texture?>? tryResolveAllGlyphs(string theme, string formatted)
        {
            var resolved = new List<Texture?>(formatted.Length);

            foreach (char ch in formatted)
            {
                if (ch == ' ')
                {
                    resolved.Add(null);
                    continue;
                }

                string path = $"GameTheme/{theme}/combo/number/{ch}";
                Texture? texture = textureResolverOverride != null
                    ? textureResolverOverride(path)
                    : ezResources?.Get(path, EzTextureUsage.Glyph);

                if (texture == null)
                    return null;

                resolved.Add(texture);
            }

            return resolved;
        }

        private void applyColour()
        {
            Color4 target = UseDynamicColour.Value && colours != null
                ? colours.ForStarDifficulty(starRating)
                : baseColour;

            glyphFlow.Colour = target;
            fallbackText.Colour = target;
        }
    }
}
