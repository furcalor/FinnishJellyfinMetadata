using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.FinnishMetadata.Configuration;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.MediaEncoding;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.Dlna;
using MediaBrowser.Model.Dto;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.MediaInfo;
using MediaBrowser.Model.Providers;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.FinnishMetadata.Helpers;

/// <summary>
/// Decides whether an automatic match may be used. Foreign shows are also listed on Finnish services under
/// the same title, so the title alone does not tell that the user's copy is Finnish.
/// </summary>
public sealed class FinnishContentFilter
{
    private const string TmdbProviderName = "TheMovieDb";
    private const int MaxFilesToProbe = 3;

    private static readonly HashSet<string> VideoExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mkv", ".mp4", ".m4v", ".avi", ".ts", ".m2ts", ".mov", ".webm", ".wmv", ".mpg", ".mpeg", ".flv"
    };

    private readonly IMediaEncoder _mediaEncoder;
    private readonly IProviderManager _providerManager;
    private readonly ILogger _logger;

    public FinnishContentFilter(IMediaEncoder mediaEncoder, IProviderManager providerManager, ILogger logger)
    {
        _mediaEncoder = mediaEncoder;
        _providerManager = providerManager;
        _logger = logger;
    }

    /// <summary>
    /// Allows items with a Finnish audio track, items whose audio language is not tagged, and items that TMDB does not know.
    /// </summary>
    public async Task<bool> IsAllowedAsync<TItem, TInfo>(string title, string? path, CancellationToken cancellationToken)
        where TItem : BaseItem, new()
        where TInfo : ItemLookupInfo, new()
    {
        var config = Plugin.Instance?.Configuration ?? new PluginConfiguration();
        if (!config.OnlyFinnishContent)
        {
            return true;
        }

        var languages = await GetAudioLanguagesAsync(path, cancellationToken).ConfigureAwait(false);
        if (languages.Count == 0 || languages.Any(IsFinnish))
        {
            return true;
        }

        if (!await IsOnTmdbAsync<TItem, TInfo>(title, cancellationToken).ConfigureAwait(false))
        {
            return true;
        }

        _logger.LogInformation(
            "[FinnishMetadata] Skipping '{Title}': no Finnish audio track (found: {Languages}) and it is not exclusive to Finnish services",
            title,
            string.Join(", ", languages));
        return false;
    }

    private static bool IsFinnish(string language)
    {
        return language.Equals("fin", StringComparison.OrdinalIgnoreCase) ||
            language.Equals("fi", StringComparison.OrdinalIgnoreCase) ||
            language.StartsWith("fi-", StringComparison.OrdinalIgnoreCase);
    }

    // Probes the files itself: on a first scan Jellyfin fetches metadata before it has read any audio tracks.
    private async Task<HashSet<string>> GetAudioLanguagesAsync(string? path, CancellationToken cancellationToken)
    {
        var languages = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string file in FindVideoFiles(path))
        {
            try
            {
                var request = new MediaInfoRequest
                {
                    MediaType = DlnaProfileType.Video,
                    ExtractChapters = false,
                    MediaSource = new MediaSourceInfo { Path = file, Protocol = MediaProtocol.File }
                };
                var info = await _mediaEncoder.GetMediaInfo(request, cancellationToken).ConfigureAwait(false);
                languages.UnionWith((info.MediaStreams ?? Array.Empty<MediaStream>())
                    .Where(s => s.Type == MediaStreamType.Audio)
                    .Select(s => s.Language)
                    .Where(l => !string.IsNullOrWhiteSpace(l) && !l.Equals("und", StringComparison.OrdinalIgnoreCase))!);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogDebug(ex, "[FinnishMetadata] Could not read audio tracks of '{File}'", file);
            }

            if (languages.Any(IsFinnish))
            {
                break;
            }
        }

        return languages;
    }

    private static List<string> FindVideoFiles(string? path)
    {
        try
        {
            if (File.Exists(path))
            {
                return VideoExtensions.Contains(Path.GetExtension(path)) ? new List<string> { path } : new List<string>();
            }

            if (Directory.Exists(path))
            {
                var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true };
                return Directory.EnumerateFiles(path, "*", options)
                    .Where(f => VideoExtensions.Contains(Path.GetExtension(f)))
                    .Take(MaxFilesToProbe)
                    .ToList();
            }
        }
        catch (IOException)
        {
            // Treated like files without language tags
        }

        return new List<string>();
    }

    private async Task<bool> IsOnTmdbAsync<TItem, TInfo>(string title, CancellationToken cancellationToken)
        where TItem : BaseItem, new()
        where TInfo : ItemLookupInfo, new()
    {
        try
        {
            var query = new RemoteSearchQuery<TInfo>
            {
                SearchInfo = new TInfo { Name = title },
                SearchProviderName = TmdbProviderName,
                IncludeDisabledProviders = true
            };
            var results = await _providerManager.GetRemoteSearchResults<TItem, TInfo>(query, cancellationToken).ConfigureAwait(false);
            return results.Any(r => TitleMatcher.IsSameTitle(r.Name, title));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The audio is known not to be Finnish, so do not guess
            _logger.LogWarning(ex, "[FinnishMetadata] TMDB lookup failed for '{Title}'", title);
            return true;
        }
    }
}
