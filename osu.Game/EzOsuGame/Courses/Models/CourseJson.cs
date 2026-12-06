// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Text.Json;
using System.Text.Json.Serialization;

namespace osu.Game.EzOsuGame.Courses.Models
{
    /// <summary>
    /// Course 系模型的统一 JSON 序列化入口：System.Text.Json + 枚举按名存储，
    /// 避免跨版本枚举数值漂移污染历史存档。
    /// </summary>
    internal static class CourseJson
    {
        private static readonly JsonSerializerOptions options = new JsonSerializerOptions
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Converters = { new JsonStringEnumConverter() },
        };

        public static T Parse<T>(string? json) where T : new()
        {
            if (string.IsNullOrWhiteSpace(json))
                return new T();

            return JsonSerializer.Deserialize<T>(json, options) ?? new T();
        }

        public static string Serialize<T>(T value) => JsonSerializer.Serialize(value, options);
    }
}
