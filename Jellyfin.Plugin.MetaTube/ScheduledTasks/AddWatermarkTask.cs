using System.Text.RegularExpressions;
using Jellyfin.Plugin.MetaTube.Extensions;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.Tasks;
#if __EMBY__
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Model.Logging;

#else
using MediaBrowser.Controller.Sorting;
using Microsoft.Extensions.Logging;
using Jellyfin.Data.Enums;
#endif

namespace Jellyfin.Plugin.MetaTube.ScheduledTasks;

public class AddWatermarkTask : IScheduledTask
{
    private readonly ILibraryManager _libraryManager;
    private readonly ILogger _logger;

#if __EMBY__
    public AddWatermarkTask(ILogManager logManager, ILibraryManager libraryManager)
    {
        _logger = logManager.CreateLogger<AddWatermarkTask>();
        _libraryManager = libraryManager;
    }
#else
    public AddWatermarkTask(ILogger<AddWatermarkTask> logger, ILibraryManager libraryManager)
    {
        _logger = logger;
        _libraryManager = libraryManager;
    }
#endif

    public string Key => $"{Plugin.ProviderName}AddWatermark";

    public string Name => "Add Watermark";

    public string Description =>
        $"Adds watermarks (badges) to primary images provided by {Plugin.ProviderName} in library.";

    public string Category => Plugin.ProviderName;

    public IEnumerable<TaskTriggerInfo> GetDefaultTriggers()
    {
        return Enumerable.Empty<TaskTriggerInfo>();
    }

#if __EMBY__
    public async Task Execute(CancellationToken cancellationToken, IProgress<double> progress)
#else
    public async Task ExecuteAsync(IProgress<double> progress, CancellationToken cancellationToken)
#endif
    {
        await Task.Yield();

        progress?.Report(0);

        var items = _libraryManager.GetItemList(new InternalItemsQuery
        {
            MediaTypes = new[] { MediaType.Video },
#if __EMBY__
            HasAnyProviderId = new[] { Plugin.ProviderId },
            IncludeItemTypes = new[] { nameof(Movie) },
#else
            HasAnyProviderId = new Dictionary<string, string> { { Plugin.ProviderId, string.Empty } },
            IncludeItemTypes = new[] { BaseItemKind.Movie }
#endif
        }).ToList();

        var config = Plugin.Instance.Configuration;
        var testMode = config.EnableWatermarkTestMode;
        var processedBadges = new HashSet<BadgeTag>();
        if (testMode)
            _logger.Info("Watermark test mode enabled: process one item per badge type (C/U/UC)");

        var chineseSubtitle = config.GetChineseSubtitleKeyword();
        var uncensored = config.GetUncensoredKeyword();
        var chineseUncensored = config.GetChineseUncensoredKeyword();
        var chineseSubtitleTags = config.GetChineseSubtitleTags();
        var uncensoredTags = config.GetUncensoredTags();
        var chineseUncensoredTags = config.GetChineseUncensoredTags();

        foreach (var (idx, item) in items.WithIndex())
        {
            cancellationToken.ThrowIfCancellationRequested();
            progress?.Report((double)idx / items.Count * 100);

            if (testMode && processedBadges.Count >= 3)
                break;

            var badge = DetectBadgeTag(item, chineseSubtitle, uncensored, chineseUncensored,
                chineseSubtitleTags, uncensoredTags, chineseUncensoredTags, config.IsLtxPath(item.Path));

            if (testMode)
            {
                if (badge == BadgeTag.None || processedBadges.Contains(badge))
                    continue;
            }

            var genres = item.Genres?.ToList() ?? new List<string>();
            var imageUpdated = false;

            try
            {
                if (badge != BadgeTag.None)
                {
                    var gener = GetGenreName(badge, chineseSubtitle, uncensored, chineseUncensored);
                    if (!genres.Contains(gener))
                        genres.Add(gener);

                    await SetPrimaryImage(item, GetBadgeUrl(badge), cancellationToken);
                    imageUpdated = true;
                }
                else
                {
                    genres.RemoveAll(s =>
                        s.Equals(chineseSubtitle) || s.Equals(chineseUncensored) || s.Equals(uncensored));
                    await SetPrimaryImage(item, string.Empty, cancellationToken);
                    imageUpdated = true;
                }
            }
            catch (Exception e)
            {
                _logger.Error("Add watermark for video {0}: {1}", item.Name, e.Message);
                continue;
            }

            var orderedGenres =
                (config.EnableGenreSubstitution
                    ? config.GetGenreSubstitutionTable().Substitute(genres)
                    : genres).Distinct().OrderByString(genre => genre).ToList();

            var currentGenres = item.Genres ?? Array.Empty<string>();
            var genresChanged = !currentGenres.SequenceEqual(orderedGenres, StringComparer.OrdinalIgnoreCase);

            if (!genresChanged && !imageUpdated)
                continue;

            if (genresChanged)
                item.Genres = orderedGenres.ToArray();

            if (testMode)
            {
                processedBadges.Add(badge);
                _logger.Info("Add watermark (test mode) for video: {0}, badge={1}", item.Name, badge);
            }
            else
            {
                _logger.Info("Add watermark for video: {0}", item.Name);
            }

#if __EMBY__
            _libraryManager.UpdateItem(item, item, ItemUpdateType.MetadataEdit, null);
#else
            await _libraryManager
                .UpdateItemAsync(item, item, ItemUpdateType.MetadataEdit, cancellationToken)
                .ConfigureAwait(false);
#endif
        }

        if (testMode)
            _logger.Info("Watermark test mode finished, processed badges: {0}",
                string.Join(",", processedBadges));

        progress?.Report(100);
    }

    #region Helper

    private static bool HasTag(string filename, string tag)
    {
        if (string.IsNullOrWhiteSpace(filename) || string.IsNullOrWhiteSpace(tag))
            return false;

        var r = new Regex(@"[-_\s]", RegexOptions.Compiled);
        // 跳过开头分段，避免把番号前缀（如 LTX-001）误判为标签
        var parts = r.Split(filename).Where(s => s.Length > 0).Skip(1);
        return parts.Contains(tag, StringComparer.OrdinalIgnoreCase);
    }

    private static bool HasTag(string filename, params string[] tags)
    {
        return tags.Any(tag => HasTag(filename, tag));
    }

    private static bool HasExternalChineseSubtitle(string path)
    {
        return HasExternalChineseSubtitle(Path.GetFileNameWithoutExtension(path),
            Directory.GetParent(path)?.GetFiles().Select(info => info.Name));
    }

    private static bool HasExternalChineseSubtitle(string basename, IEnumerable<string> files)
    {
        var r = new Regex(@"\.(ch[ist]|zho?(-(cn|hk|sg|tw))?)\.(ass|srt|ssa|smi|sub|idx|psb|vtt)$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);
        return files.Any(name => r.IsMatch(name) &&
                                 r.Replace(name, string.Empty)
                                     .Equals(basename, StringComparison.OrdinalIgnoreCase));
    }

    private static async Task SetPrimaryImage(BaseItem item, string badge, CancellationToken cancellationToken)
    {
        var pid = item.GetPid(Plugin.ProviderId);
        if (string.IsNullOrWhiteSpace(pid.Id) || string.IsNullOrWhiteSpace(pid.Provider))
            return;

        var m = await ApiClient.GetMovieInfoAsync(pid.Provider, pid.Id, cancellationToken);
        item.SetImage(new ItemImageInfo
        {
            Path = ApiClient.GetPrimaryImageApiUrl(m.Provider, m.Id, pid.Position ?? -1, badge),
            Type = ImageType.Primary
        }, 0);
    }

    enum BadgeTag
    {
        C,
        UC,
        U,
        None,
    }

    /// <summary>
    /// 检测BadgeTag
    /// </summary>
    private static BadgeTag DetectBadgeTag(BaseItem item, string chineseSubtitle, string uncensored,
        string chineseUncensored, string[] chineseSubtitleTags, string[] uncensoredTags,
        string[] chineseUncensoredTags, bool isLtxPath)
    {
        var filename = item.FileNameWithoutExtension ?? string.Empty;
        if (string.IsNullOrWhiteSpace(filename) && !isLtxPath)
            return BadgeTag.None;

        bool hasSubtitleFile = HasExternalChineseSubtitle(item.Path);

        var hasChineseUncensoredTag = HasTag(filename, chineseUncensoredTags);
        // 路径命中 LTX 目录时与 -U/-LTX 后缀等效
        var hasUncensoredTag = isLtxPath || HasTag(filename, uncensoredTags);
        var hasChineseSubtitleTag = HasTag(filename, chineseSubtitleTags);

        if (hasChineseUncensoredTag || (hasUncensoredTag && hasSubtitleFile) ||
            filename.Contains(chineseUncensored))
        {
            return BadgeTag.UC;
        }

        if (hasUncensoredTag || filename.Contains(uncensored))
        {
            return BadgeTag.U;
        }

        if (hasSubtitleFile || hasChineseSubtitleTag || filename.Contains(chineseSubtitle))
        {
            return BadgeTag.C;
        }

        return BadgeTag.None;
    }

    private static string GetGenreName(BadgeTag tag, string chineseSubtitle, string uncensored,
        string chineseUncensored)
    {
        return tag switch
        {
            BadgeTag.UC => chineseUncensored,
            BadgeTag.U => uncensored,
            BadgeTag.C => chineseSubtitle,
            BadgeTag.None => string.Empty,
            _ => string.Empty
        };
    }

    private static string GetBadgeUrl(BadgeTag tag)
    {
        return tag switch
        {
            BadgeTag.UC => Plugin.Instance.Configuration.UCBadgeUrl,
            BadgeTag.U => Plugin.Instance.Configuration.UBadgeUrl,
            BadgeTag.C => Plugin.Instance.Configuration.BadgeUrl,
            _ => string.Empty
        };
    }

    #endregion
}
