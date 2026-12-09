using Jellyfin.Plugin.MetaTube.Helpers;
using Jellyfin.Plugin.MetaTube.Translation;
#if __EMBY__
using System.ComponentModel;
using Emby.Web.GenericEdit;
using MediaBrowser.Model.Attributes;

#else
using MediaBrowser.Model.Plugins;
#endif

namespace Jellyfin.Plugin.MetaTube.Configuration;

#if __EMBY__
public class PluginConfiguration : EditableOptionsBase
{
    public override string EditorTitle => Plugin.ProviderName;
#else
public class PluginConfiguration : BasePluginConfiguration
{
#endif

#if __EMBY__
    [DisplayName("Server")]
    [Description("Full url of the MetaTube Server, HTTPS protocol is recommended.")]
    [Required]
#endif
    public string Server { get; set; } = string.Empty;

#if __EMBY__
    [DisplayName("Token")]
    [Description("Access token for the MetaTube Server, or blank if no token is set by the backend.")]
#endif
    public string Token { get; set; } = string.Empty;

#if __EMBY__
    [DisplayName("Enable auto update")]
    [Description("Automatically update the plugin through scheduled tasks.")]
    public bool EnableAutoUpdate { get; set; } = true;
#endif

#if __EMBY__
    [DisplayName("Enable collections")]
    [Description("Automatically create collections by series.")]
#endif
    public bool EnableCollections { get; set; } = false;

#if __EMBY__
    [DisplayName("Enable directors")]
    [Description("Add directors to corresponding video metadata.")]
#endif
    public bool EnableDirectors { get; set; } = true;

#if __EMBY__
    [DisplayName("Enable ratings")]
    [Description("Display community ratings from the original website.")]
#endif
    public bool EnableRatings { get; set; } = true;

#if __EMBY__
    [DisplayName("Enable trailers")]
    [Description("Generate online video trailers in strm format.")]
#endif
    public bool EnableTrailers { get; set; } = false;

#if __EMBY__
    [DisplayName("Enable real actor names")]
    [Description("Search and replace with real actor names from AVBASE.")]
#endif
    public bool EnableRealActorNames { get; set; } = false;

#if __EMBY__
    [DisplayName("Enable badges")]
    [Description("Add Chinese subtitle badges to primary images.")]
#endif
    public bool EnableBadges { get; set; } = false;

#if __EMBY__
    [DisplayName("Enable watermark test mode")]
    [Description(
        "When enabled, Add Watermark task processes only one item for each badge type (C / U / UC).")]
#endif
    public bool EnableWatermarkTestMode { get; set; } = false;

#if __EMBY__
    [DisplayName("Badge url")]
    [Description("Custom badge url, PNG format is recommended. (default: zimu.png)")]
#endif
    public string BadgeUrl { get; set; } = "zimu.png";

#if __EMBY__
    [DisplayName("UC Badge url")]
    [Description("Custom badge url, PNG format is recommended. (default: uc.png)")]
#endif
    public string UCBadgeUrl { get; set; } = "uc.png";

#if __EMBY__
    [DisplayName("U Badge url")]
    [Description("Custom badge url, PNG format is recommended. (default: u.png)")]
#endif
    public string UBadgeUrl { get; set; } = "u.png";

#if __EMBY__
    [DisplayName("Chinese subtitle keyword")]
    [Description("Genre keyword for Chinese subtitle badge. (default: 中文字幕)")]
#endif
    public string ChineseSubtitleKeyword { get; set; } = "中文字幕";

#if __EMBY__
    [DisplayName("Uncensored keyword")]
    [Description("Genre keyword for uncensored badge. (default: 无码破解)")]
#endif
    public string UncensoredKeyword { get; set; } = "无码破解";

#if __EMBY__
    [DisplayName("Chinese uncensored keyword")]
    [Description("Genre keyword for Chinese subtitle + uncensored badge. (default: 中文无码)")]
#endif
    public string ChineseUncensoredKeyword { get; set; } = "中文无码";

    public string GetChineseSubtitleKeyword()
    {
        return string.IsNullOrWhiteSpace(ChineseSubtitleKeyword) ? "中文字幕" : ChineseSubtitleKeyword.Trim();
    }

    public string GetUncensoredKeyword()
    {
        return string.IsNullOrWhiteSpace(UncensoredKeyword) ? "无码破解" : UncensoredKeyword.Trim();
    }

    public string GetChineseUncensoredKeyword()
    {
        return string.IsNullOrWhiteSpace(ChineseUncensoredKeyword)
            ? "中文无码"
            : ChineseUncensoredKeyword.Trim();
    }

#if __EMBY__
    [DisplayName("Chinese subtitle extra tags")]
    [Description(
        "Extra filename tags for Chinese subtitle, merged with defaults (C). Case-insensitive, separated by commas.")]
#endif
    public string ChineseSubtitleExtraTags { get; set; } = string.Empty;

#if __EMBY__
    [DisplayName("Uncensored extra tags")]
    [Description(
        "Extra filename tags for uncensored, merged with defaults (U, LTX). Case-insensitive, separated by commas.")]
#endif
    public string UncensoredExtraTags { get; set; } = string.Empty;

#if __EMBY__
    [DisplayName("Chinese uncensored extra tags")]
    [Description(
        "Extra filename tags for Chinese subtitle + uncensored, merged with defaults (UC). Case-insensitive, separated by commas.")]
#endif
    public string ChineseUncensoredExtraTags { get; set; } = string.Empty;

#if __EMBY__
    [DisplayName("LTX path directories")]
    [Description(
        "Directory names in the file path treated as LTX (same as -U/-LTX). Case-insensitive, separated by commas. e.g. LTX,无码破解")]
#endif
    public string LtxPathDirectories { get; set; } = string.Empty;

    private static readonly string[] DefaultChineseSubtitleTags = { "C" };

    // LTX 与 U 等效；文件名可同时带 -LTX 与 -U，合并去重后仍按无码处理
    private static readonly string[] DefaultUncensoredTags = { "U", "LTX" };

    private static readonly string[] DefaultChineseUncensoredTags = { "UC" };

    public string[] GetChineseSubtitleTags()
    {
        return MergeTags(DefaultChineseSubtitleTags, ChineseSubtitleExtraTags);
    }

    public string[] GetUncensoredTags()
    {
        return MergeTags(DefaultUncensoredTags, UncensoredExtraTags);
    }

    public string[] GetChineseUncensoredTags()
    {
        return MergeTags(DefaultChineseUncensoredTags, ChineseUncensoredExtraTags);
    }

    public string[] GetLtxPathDirectories()
    {
        return (LtxPathDirectories ?? string.Empty)
            .Split(new[] { ',', ';', '|' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim())
            .Where(s => s.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    /// <summary>
    /// 路径中任一目录名命中配置时，视为 LTX（与 -U/-LTX 相同）。
    /// </summary>
    public bool IsLtxPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return false;

        var directories = GetLtxPathDirectories();
        if (directories.Length == 0)
            return false;

        var segments = path.Split(
            new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
            StringSplitOptions.RemoveEmptyEntries);
        return segments.Any(segment =>
            directories.Any(dir => segment.Equals(dir, StringComparison.OrdinalIgnoreCase)));
    }

    private static string[] MergeTags(string[] defaults, string extraTags)
    {
        var extras = (extraTags ?? string.Empty)
            .Split(new[] { ',', ';', '|', ' ' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim())
            .Where(s => s.Length > 0);
        return defaults.Concat(extras).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }

#if __EMBY__
    [DisplayName("Primary image ratio")]
    [Description("Aspect ratio for primary images, set a negative value to use the default.")]
#endif
    public double PrimaryImageRatio { get; set; } = -1;

#if __EMBY__
    [DisplayName("Default image quality")]
    [Description("Default compression quality for JPEG images, set between 0 and 100. (default: 90)")]
    [MinValue(0)]
    [MaxValue(100)]
    [Required]
#endif
    public int DefaultImageQuality { get; set; } = 90;

#if __EMBY__
    [DisplayName("Enable movie provider filter")]
    [Description("Filter and reorder search results from movie providers.")]
#endif
    public bool EnableMovieProviderFilter { get; set; } = false;

#if __EMBY__
    [DisplayName("Movie provider filter")]
    [Description(
        "Provider names are case-insensitive, with decreasing precedence from left to right, separated by commas.")]
#endif
    public string RawMovieProviderFilter
    {
        get => _movieProviderFilter?.Any() == true ? string.Join(',', _movieProviderFilter) : string.Empty;
        set => _movieProviderFilter = value?.Split(',').Select(s => s.Trim()).Where(s => s.Any())
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    public List<string> GetMovieProviderFilter()
    {
        return _movieProviderFilter;
    }

    private List<string> _movieProviderFilter;

#if __EMBY__
    [DisplayName("Enable template")]
#endif
    public bool EnableTemplate { get; set; } = false;

#if __EMBY__
    [DisplayName("Name template")]
#endif
    public string NameTemplate { get; set; } = DefaultNameTemplate;

#if __EMBY__
    [DisplayName("Tagline template")]
#endif
    public string TaglineTemplate { get; set; } = DefaultTaglineTemplate;

    public static string DefaultNameTemplate => "{number} {title}";

    public static string DefaultTaglineTemplate => "配信開始日 {date}";

#if __EMBY__
    [DisplayName("Translation mode")]
#endif
    public TranslationMode TranslationMode { get; set; } = TranslationMode.Disabled;

#if __EMBY__
    [DisplayName("Translation engine")]
#endif
    public TranslationEngine TranslationEngine { get; set; } = TranslationEngine.Baidu;

#if __EMBY__
    [DisplayName("Baidu app id")]
    [VisibleCondition(nameof(TranslationEngine), ValueCondition.IsEqual, TranslationEngine.Baidu)]
#endif
    public string BaiduAppId { get; set; } = string.Empty;

#if __EMBY__
    [DisplayName("Baidu app key")]
    [VisibleCondition(nameof(TranslationEngine), ValueCondition.IsEqual, TranslationEngine.Baidu)]
#endif
    public string BaiduAppKey { get; set; } = string.Empty;

#if __EMBY__
    [DisplayName("Google api key")]
    [VisibleCondition(nameof(TranslationEngine), ValueCondition.IsEqual, TranslationEngine.Google)]
#endif
    public string GoogleApiKey { get; set; } = string.Empty;

#if __EMBY__
    [DisplayName("Google api url")]
    [Description("Custom Google translate api url. (optional)")]
    [VisibleCondition(nameof(TranslationEngine), ValueCondition.IsEqual, TranslationEngine.Google)]
#endif
    public string GoogleApiUrl { get; set; } = string.Empty;

#if __EMBY__
    [DisplayName("DeepL api key")]
    [VisibleCondition(nameof(TranslationEngine), ValueCondition.IsEqual, TranslationEngine.DeepL)]
#endif
    public string DeepLApiKey { get; set; } = string.Empty;

#if __EMBY__
    [DisplayName("DeepL api url")]
    [Description("Custom DeepL-compatible api url. (optional)")]
    [VisibleCondition(nameof(TranslationEngine), ValueCondition.IsEqual, TranslationEngine.DeepL)]
#endif
    public string DeepLApiUrl { get; set; } = string.Empty;

#if __EMBY__
    [DisplayName("OpenAI api key")]
    [VisibleCondition(nameof(TranslationEngine), ValueCondition.IsEqual, TranslationEngine.OpenAi)]
#endif
    public string OpenAiApiKey { get; set; } = string.Empty;

#if __EMBY__
    [DisplayName("OpenAI api url")]
    [Description("Custom OpenAI-compatible api url. (optional)")]
    [VisibleCondition(nameof(TranslationEngine), ValueCondition.IsEqual, TranslationEngine.OpenAi)]
#endif
    public string OpenAiApiUrl { get; set; } = string.Empty;

#if __EMBY__
    [DisplayName("OpenAI model")]
    [Description("Custom OpenAI-compatible api model. (optional)")]
    [VisibleCondition(nameof(TranslationEngine), ValueCondition.IsEqual, TranslationEngine.OpenAi)]
#endif
    public string OpenAiModel { get; set; } = string.Empty;

#if __EMBY__
    [DisplayName("Enable title substitution")]
#endif
    public bool EnableTitleSubstitution { get; set; } = false;

#if __EMBY__
    [DisplayName("Title substitution table")]
    [Description(
        "One record per line, separated by equal signs. Leave the target substring blank to delete the source substring.")]
    [EditMultiline(5)]
#endif
    public string TitleRawSubstitutionTable
    {
        get => _titleSubstitutionTable?.ToString();
        set => _titleSubstitutionTable = SubstitutionTable.Parse(value);
    }

    public SubstitutionTable GetTitleSubstitutionTable()
    {
        return _titleSubstitutionTable;
    }

    private SubstitutionTable _titleSubstitutionTable;

#if __EMBY__
    [DisplayName("Enable actor substitution")]
#endif
    public bool EnableActorSubstitution { get; set; } = false;

#if __EMBY__
    [DisplayName("Actor substitution table")]
    [Description(
        "One record per line, separated by equal signs. Leave the target actor blank to delete the source actor.")]
    [EditMultiline(5)]
#endif
    public string ActorRawSubstitutionTable
    {
        get => _actorSubstitutionTable?.ToString();
        set => _actorSubstitutionTable = SubstitutionTable.Parse(value);
    }

    public SubstitutionTable GetActorSubstitutionTable()
    {
        return _actorSubstitutionTable;
    }

    private SubstitutionTable _actorSubstitutionTable;

#if __EMBY__
    [DisplayName("Enable genre substitution")]
#endif
    public bool EnableGenreSubstitution { get; set; } = false;

#if __EMBY__
    [DisplayName("Title substitution table")]
    [Description(
        "One record per line, separated by equal signs. Leave the target genre blank to delete the source genre.")]
    [EditMultiline(5)]
#endif
    public string GenreRawSubstitutionTable
    {
        get => _genreSubstitutionTable?.ToString();
        set => _genreSubstitutionTable = SubstitutionTable.Parse(value);
    }

    public SubstitutionTable GetGenreSubstitutionTable()
    {
        return _genreSubstitutionTable;
    }

    private SubstitutionTable _genreSubstitutionTable;
}