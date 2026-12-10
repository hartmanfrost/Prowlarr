using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using AngleSharp.Html.Parser;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Indexers.Exceptions;
using NzbDrone.Core.Indexers.Settings;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Indexers.Definitions
{
    public class Toloka : TorrentIndexerBase<TolokaSettings>
    {
        public override string Name => "Toloka.to";
        public override string[] IndexerUrls => new[] { "https://toloka.to/" };
        public override string Description => "Toloka.to is a Semi-Private Ukrainian torrent site with a thriving file-sharing community";
        public override string Language => "uk-UA";
        public override Encoding Encoding => Encoding.UTF8;
        public override IndexerPrivacy Privacy => IndexerPrivacy.SemiPrivate;
        public override IndexerCapabilities Capabilities => SetCapabilities();

        public Toloka(IIndexerHttpClient httpClient,
            IEventAggregator eventAggregator,
            IIndexerStatusService indexerStatusService,
            IConfigService configService,
            Logger logger)
            : base(httpClient, eventAggregator, indexerStatusService, configService, logger)
        {
        }

        protected override IList<ReleaseInfo> CleanupReleases(IEnumerable<ReleaseInfo> releases, SearchCriteriaBase searchCriteria)
        {
            // Adjacent-year queries share a tier, so one topic can come back from more than one of them
            return base.CleanupReleases(releases, searchCriteria).DistinctBy(r => r.Guid).ToList();
        }

        public override IIndexerRequestGenerator GetRequestGenerator()
        {
            return new TolokaRequestGenerator(Settings, Capabilities);
        }

        public override IParseIndexerResponse GetParser()
        {
            return new TolokaParser(Settings, Capabilities.Categories);
        }

        protected override async Task DoLogin()
        {
            var loginUrl = $"{Settings.BaseUrl}login.php";

            var requestBuilder = new HttpRequestBuilder(loginUrl)
            {
                LogResponseContent = true,
                AllowAutoRedirect = true
            };

            var authLoginRequest = requestBuilder.Post()
                .AddFormParameter("username", Settings.Username)
                .AddFormParameter("password", Settings.Password)
                .AddFormParameter("autologin", "on")
                .AddFormParameter("ssl", "on")
                .AddFormParameter("redirect", "")
                .AddFormParameter("login", "Вхід")
                .SetHeader("Content-Type", "application/x-www-form-urlencoded")
                .SetHeader("Referer", loginUrl)
                .Build();

            var response = await ExecuteAuth(authLoginRequest);

            if (CheckIfLoginNeeded(response))
            {
                var parser = new HtmlParser();
                using var dom = await parser.ParseDocumentAsync(response.Content);
                var errorMessage = dom.QuerySelector("table.forumline table span.gen")?.FirstChild?.TextContent;

                throw new IndexerAuthException(errorMessage ?? "Unknown error message, please report.");
            }

            var cookies = response.GetCookies();
            UpdateCookies(cookies, DateTime.Now.AddDays(30));

            _logger.Debug("Toloka.to authentication succeeded.");
        }

        protected override bool CheckIfLoginNeeded(HttpResponse httpResponse)
        {
            return !httpResponse.Content.Contains("logout=true");
        }

        private IndexerCapabilities SetCapabilities()
        {
            var caps = new IndexerCapabilities
            {
                TvSearchParams = new List<TvSearchParam>
                {
                    TvSearchParam.Q, TvSearchParam.Season, TvSearchParam.Ep
                },
                MovieSearchParams = new List<MovieSearchParam>
                {
                    MovieSearchParam.Q
                },
                MusicSearchParams = new List<MusicSearchParam>
                {
                    MusicSearchParam.Q
                },
                BookSearchParams = new List<BookSearchParam>
                {
                    BookSearchParam.Q
                },
                SupportsRawSearch = true
            };

            caps.Categories.AddCategoryMapping("117", NewznabStandardCategory.Movies, "Українське кіно");
            caps.Categories.AddCategoryMapping("84", NewznabStandardCategory.Movies, "|-Мультфільми і казки");
            caps.Categories.AddCategoryMapping("42", NewznabStandardCategory.Movies, "|-Художні фільми");
            caps.Categories.AddCategoryMapping("124", NewznabStandardCategory.TV, "|-Телесеріали");
            caps.Categories.AddCategoryMapping("125", NewznabStandardCategory.TV, "|-Мультсеріали");
            caps.Categories.AddCategoryMapping("129", NewznabStandardCategory.Movies, "|-АртХаус");
            caps.Categories.AddCategoryMapping("219", NewznabStandardCategory.Movies, "|-Аматорське відео");
            caps.Categories.AddCategoryMapping("118", NewznabStandardCategory.Movies, "Українське озвучення");
            caps.Categories.AddCategoryMapping("16", NewznabStandardCategory.Movies, "|-Фільми");
            caps.Categories.AddCategoryMapping("32", NewznabStandardCategory.TV, "|-Телесеріали");
            caps.Categories.AddCategoryMapping("19", NewznabStandardCategory.Movies, "|-Мультфільми");
            caps.Categories.AddCategoryMapping("44", NewznabStandardCategory.TV, "|-Мультсеріали");
            caps.Categories.AddCategoryMapping("127", NewznabStandardCategory.TVAnime, "|-Аніме");
            caps.Categories.AddCategoryMapping("55", NewznabStandardCategory.Movies, "|-АртХаус");
            caps.Categories.AddCategoryMapping("94", NewznabStandardCategory.MoviesOther, "|-Трейлери");
            caps.Categories.AddCategoryMapping("144", NewznabStandardCategory.Movies, "|-Короткометражні");

            caps.Categories.AddCategoryMapping("190", NewznabStandardCategory.Movies, "Українські субтитри");
            caps.Categories.AddCategoryMapping("70", NewznabStandardCategory.Movies, "|-Фільми");
            caps.Categories.AddCategoryMapping("192", NewznabStandardCategory.TV, "|-Телесеріали");
            caps.Categories.AddCategoryMapping("193", NewznabStandardCategory.Movies, "|-Мультфільми");
            caps.Categories.AddCategoryMapping("195", NewznabStandardCategory.TV, "|-Мультсеріали");
            caps.Categories.AddCategoryMapping("194", NewznabStandardCategory.TVAnime, "|-Аніме");
            caps.Categories.AddCategoryMapping("196", NewznabStandardCategory.Movies, "|-АртХаус");
            caps.Categories.AddCategoryMapping("197", NewznabStandardCategory.Movies, "|-Короткометражні");

            caps.Categories.AddCategoryMapping("225", NewznabStandardCategory.TVDocumentary, "Документальні фільми українською");
            caps.Categories.AddCategoryMapping("21", NewznabStandardCategory.TVDocumentary, "|-Українські наукові документальні фільми");
            caps.Categories.AddCategoryMapping("131", NewznabStandardCategory.TVDocumentary, "|-Українські історичні документальні фільми");
            caps.Categories.AddCategoryMapping("226", NewznabStandardCategory.TVDocumentary, "|-BBC");
            caps.Categories.AddCategoryMapping("227", NewznabStandardCategory.TVDocumentary, "|-Discovery");
            caps.Categories.AddCategoryMapping("228", NewznabStandardCategory.TVDocumentary, "|-National Geographic");
            caps.Categories.AddCategoryMapping("229", NewznabStandardCategory.TVDocumentary, "|-History Channel");
            caps.Categories.AddCategoryMapping("230", NewznabStandardCategory.TVDocumentary, "|-Інші іноземні документальні фільми");

            caps.Categories.AddCategoryMapping("119", NewznabStandardCategory.TVOther, "Телепередачі українською");
            caps.Categories.AddCategoryMapping("18", NewznabStandardCategory.TVOther, "|-Музичне відео");
            caps.Categories.AddCategoryMapping("132", NewznabStandardCategory.TVOther, "|-Телевізійні шоу та програми");

            caps.Categories.AddCategoryMapping("157", NewznabStandardCategory.TVSport, "Український спорт");
            caps.Categories.AddCategoryMapping("235", NewznabStandardCategory.TVSport, "|-Олімпіада");
            caps.Categories.AddCategoryMapping("170", NewznabStandardCategory.TVSport, "|-Чемпіонати Європи з футболу");
            caps.Categories.AddCategoryMapping("162", NewznabStandardCategory.TVSport, "|-Чемпіонати світу з футболу");
            caps.Categories.AddCategoryMapping("166", NewznabStandardCategory.TVSport, "|-Чемпіонат та Кубок України з футболу");
            caps.Categories.AddCategoryMapping("167", NewznabStandardCategory.TVSport, "|-Єврокубки");
            caps.Categories.AddCategoryMapping("168", NewznabStandardCategory.TVSport, "|-Збірна України");
            caps.Categories.AddCategoryMapping("169", NewznabStandardCategory.TVSport, "|-Закордонні чемпіонати");
            caps.Categories.AddCategoryMapping("54", NewznabStandardCategory.TVSport, "|-Футбольне відео");
            caps.Categories.AddCategoryMapping("158", NewznabStandardCategory.TVSport, "|-Баскетбол, хоккей, волейбол, гандбол, футзал");
            caps.Categories.AddCategoryMapping("159", NewznabStandardCategory.TVSport, "|-Бокс, реслінг, бойові мистецтва");
            caps.Categories.AddCategoryMapping("160", NewznabStandardCategory.TVSport, "|-Авто, мото");
            caps.Categories.AddCategoryMapping("161", NewznabStandardCategory.TVSport, "|-Інший спорт, активний відпочинок");

            // caps.Categories.AddCategoryMapping("136", NewznabStandardCategory.Other, "HD українською");
            caps.Categories.AddCategoryMapping("96", NewznabStandardCategory.MoviesHD, "|-Фільми в HD");
            caps.Categories.AddCategoryMapping("173", NewznabStandardCategory.TVHD, "|-Серіали в HD");
            caps.Categories.AddCategoryMapping("139", NewznabStandardCategory.MoviesHD, "|-Мультфільми в HD");
            caps.Categories.AddCategoryMapping("174", NewznabStandardCategory.TVHD, "|-Мультсеріали в HD");
            caps.Categories.AddCategoryMapping("140", NewznabStandardCategory.TVDocumentary, "|-Документальні фільми в HD");
            caps.Categories.AddCategoryMapping("120", NewznabStandardCategory.MoviesDVD, "DVD українською");
            caps.Categories.AddCategoryMapping("66", NewznabStandardCategory.MoviesDVD, "|-Художні фільми та серіали в DVD");
            caps.Categories.AddCategoryMapping("137", NewznabStandardCategory.MoviesDVD, "|-Мультфільми та мультсеріали в DVD");
            caps.Categories.AddCategoryMapping("137", NewznabStandardCategory.TV, "|-Мультфільми та мультсеріали в DVD");
            caps.Categories.AddCategoryMapping("138", NewznabStandardCategory.MoviesDVD, "|-Документальні фільми в DVD");

            caps.Categories.AddCategoryMapping("237", NewznabStandardCategory.Movies, "Відео для мобільних (iOS, Android, Windows Phone)");

            caps.Categories.AddCategoryMapping("33", NewznabStandardCategory.AudioVideo, "Звукові доріжки та субтитри");

            caps.Categories.AddCategoryMapping("8", NewznabStandardCategory.Audio, "Українська музика (lossy)");
            caps.Categories.AddCategoryMapping("23", NewznabStandardCategory.Audio, "|-Поп, Естрада");
            caps.Categories.AddCategoryMapping("24", NewznabStandardCategory.Audio, "|-Джаз, Блюз");
            caps.Categories.AddCategoryMapping("43", NewznabStandardCategory.Audio, "|-Етно, Фольклор, Народна, Бардівська");
            caps.Categories.AddCategoryMapping("35", NewznabStandardCategory.Audio, "|-Інструментальна, Класична та неокласична");
            caps.Categories.AddCategoryMapping("37", NewznabStandardCategory.Audio, "|-Рок, Метал, Альтернатива, Панк, СКА");
            caps.Categories.AddCategoryMapping("36", NewznabStandardCategory.Audio, "|-Реп, Хіп-хоп, РнБ");
            caps.Categories.AddCategoryMapping("38", NewznabStandardCategory.Audio, "|-Електронна музика");
            caps.Categories.AddCategoryMapping("56", NewznabStandardCategory.Audio, "|-Невидане");

            caps.Categories.AddCategoryMapping("98", NewznabStandardCategory.AudioLossless, "Українська музика (lossless)");
            caps.Categories.AddCategoryMapping("100", NewznabStandardCategory.AudioLossless, "|-Поп, Естрада");
            caps.Categories.AddCategoryMapping("101", NewznabStandardCategory.AudioLossless, "|-Джаз, Блюз");
            caps.Categories.AddCategoryMapping("102", NewznabStandardCategory.AudioLossless, "|-Етно, Фольклор, Народна, Бардівська");
            caps.Categories.AddCategoryMapping("103", NewznabStandardCategory.AudioLossless, "|-Інструментальна, Класична та неокласична");
            caps.Categories.AddCategoryMapping("104", NewznabStandardCategory.AudioLossless, "|-Рок, Метал, Альтернатива, Панк, СКА");
            caps.Categories.AddCategoryMapping("105", NewznabStandardCategory.AudioLossless, "|-Реп, Хіп-хоп, РнБ");
            caps.Categories.AddCategoryMapping("106", NewznabStandardCategory.AudioLossless, "|-Електронна музика");

            caps.Categories.AddCategoryMapping("11", NewznabStandardCategory.Books, "Друкована література");
            caps.Categories.AddCategoryMapping("134", NewznabStandardCategory.Books, "|-Українська художня література (до 1991 р.)");
            caps.Categories.AddCategoryMapping("177", NewznabStandardCategory.Books, "|-Українська художня література (після 1991 р.)");
            caps.Categories.AddCategoryMapping("178", NewznabStandardCategory.Books, "|-Зарубіжна художня література");
            caps.Categories.AddCategoryMapping("179", NewznabStandardCategory.Books, "|-Наукова література (гуманітарні дисципліни)");
            caps.Categories.AddCategoryMapping("180", NewznabStandardCategory.Books, "|-Наукова література (природничі дисципліни)");
            caps.Categories.AddCategoryMapping("183", NewznabStandardCategory.Books, "|-Навчальна та довідкова");
            caps.Categories.AddCategoryMapping("181", NewznabStandardCategory.BooksMags, "|-Періодика");
            caps.Categories.AddCategoryMapping("182", NewznabStandardCategory.Books, "|-Батькам та малятам");
            caps.Categories.AddCategoryMapping("184", NewznabStandardCategory.BooksComics, "|-Графіка (комікси, манґа, BD та інше)");

            caps.Categories.AddCategoryMapping("185", NewznabStandardCategory.AudioAudiobook, "Аудіокниги українською");
            caps.Categories.AddCategoryMapping("135", NewznabStandardCategory.AudioAudiobook, "|-Українська художня література");
            caps.Categories.AddCategoryMapping("186", NewznabStandardCategory.AudioAudiobook, "|-Зарубіжна художня література");
            caps.Categories.AddCategoryMapping("187", NewznabStandardCategory.AudioAudiobook, "|-Історія, біографістика, спогади");
            caps.Categories.AddCategoryMapping("189", NewznabStandardCategory.AudioAudiobook, "|-Сирий матеріал");

            caps.Categories.AddCategoryMapping("9", NewznabStandardCategory.PC, "Windows");
            caps.Categories.AddCategoryMapping("25", NewznabStandardCategory.PC, "|-Windows");
            caps.Categories.AddCategoryMapping("199", NewznabStandardCategory.PC, "|-Офіс");
            caps.Categories.AddCategoryMapping("200", NewznabStandardCategory.PC, "|-Антивіруси та безпека");
            caps.Categories.AddCategoryMapping("201", NewznabStandardCategory.PC, "|-Мультимедія");
            caps.Categories.AddCategoryMapping("202", NewznabStandardCategory.PC, "|-Утиліти, обслуговування, мережа");
            caps.Categories.AddCategoryMapping("239", NewznabStandardCategory.PC, "Linux, Mac OS");
            caps.Categories.AddCategoryMapping("26", NewznabStandardCategory.PC, "|-Linux");
            caps.Categories.AddCategoryMapping("27", NewznabStandardCategory.PCMac, "|-Mac OS");

            // caps.Categories.AddCategoryMapping("240", NewznabStandardCategory.PC, "Інші OS");
            caps.Categories.AddCategoryMapping("211", NewznabStandardCategory.PCMobileAndroid, "|-Android");
            caps.Categories.AddCategoryMapping("122", NewznabStandardCategory.PCMobileiOS, "|-iOS");
            caps.Categories.AddCategoryMapping("40", NewznabStandardCategory.PCMobileOther, "|-Інші мобільні платформи");

            // caps.Categories.AddCategoryMapping("241", NewznabStandardCategory.Other, "Інше");
            // caps.Categories.AddCategoryMapping("203", NewznabStandardCategory.Other, "|-Інфодиски, електронні підручники, відеоуроки");
            // caps.Categories.AddCategoryMapping("12", NewznabStandardCategory.Other, "|-Шпалери, фотографії та зображення");
            // caps.Categories.AddCategoryMapping("249", NewznabStandardCategory.Other, "|-Веб-скрипти");
            caps.Categories.AddCategoryMapping("10", NewznabStandardCategory.PCGames, "Ігри українською");
            caps.Categories.AddCategoryMapping("28", NewznabStandardCategory.PCGames, "|-PC ігри");
            caps.Categories.AddCategoryMapping("259", NewznabStandardCategory.PCGames, "|-Mac ігри");
            caps.Categories.AddCategoryMapping("29", NewznabStandardCategory.PCGames, "|-Українізації, доповнення, патчі...");
            caps.Categories.AddCategoryMapping("30", NewznabStandardCategory.PCGames, "|-Мобільні та консольні ігри");
            caps.Categories.AddCategoryMapping("41", NewznabStandardCategory.PCMobileiOS, "|-iOS");
            caps.Categories.AddCategoryMapping("212", NewznabStandardCategory.PCMobileAndroid, "|-Android");
            caps.Categories.AddCategoryMapping("205", NewznabStandardCategory.PCGames, "Переклад ігор українською");

            return caps;
        }
    }

    public class TolokaRequestGenerator : IIndexerRequestGenerator
    {
        private readonly TolokaSettings _settings;
        private readonly IndexerCapabilities _capabilities;

        public TolokaRequestGenerator(TolokaSettings settings, IndexerCapabilities capabilities)
        {
            _settings = settings;
            _capabilities = capabilities;
        }

        public IndexerPageableRequestChain GetSearchRequests(MovieSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();

            AddWithAdjacentYears(pageableRequests, $"{searchCriteria.SanitizedSearchTerm}", searchCriteria.Categories);

            return pageableRequests;
        }

        public IndexerPageableRequestChain GetSearchRequests(MusicSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();

            pageableRequests.Add(GetPagedRequests($"{searchCriteria.SanitizedSearchTerm}", searchCriteria.Categories));

            return pageableRequests;
        }

        public IndexerPageableRequestChain GetSearchRequests(TvSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();

            var term = $"{searchCriteria.SanitizedSearchTerm}";

            if (searchCriteria.Season is > 0)
            {
                term += $" Сезон {searchCriteria.Season}";
            }

            pageableRequests.Add(GetPagedRequests(term, searchCriteria.Categories));

            return pageableRequests;
        }

        public IndexerPageableRequestChain GetSearchRequests(BookSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();

            pageableRequests.Add(GetPagedRequests($"{searchCriteria.SanitizedSearchTerm}", searchCriteria.Categories));

            return pageableRequests;
        }

        public IndexerPageableRequestChain GetSearchRequests(BasicSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();

            AddWithAdjacentYears(pageableRequests, $"{searchCriteria.SanitizedSearchTerm}", searchCriteria.Categories);

            return pageableRequests;
        }

        private void AddWithAdjacentYears(IndexerPageableRequestChain pageableRequests, string term, int[] categories)
        {
            pageableRequests.Add(GetPagedRequests(term, categories));

            // Same tier as the exact year: a hit for one year must not hide releases tagged with the other
            foreach (var variant in AdjacentYearTerms.Variants(term))
            {
                pageableRequests.Add(GetPagedRequests(variant, categories));
            }
        }

        private IEnumerable<IndexerRequest> GetPagedRequests(string term, int[] categories)
        {
            var parameters = new List<KeyValuePair<string, string>>
            {
                { "o", "1" },
                { "s", "2" },
                { "nm", term.IsNotNullOrWhiteSpace() ? term.Replace("-", " ") : "" }
            };

            if (_settings.FreeleechOnly)
            {
                parameters.Add("sds", "1");
            }

            var queryCats = _capabilities.Categories.MapTorznabCapsToTrackers(categories);
            if (queryCats.Any())
            {
                queryCats.ForEach(cat => parameters.Add("f[]", $"{cat}"));
            }

            var searchUrl = $"{_settings.BaseUrl}tracker.php";

            if (parameters.Count > 0)
            {
                searchUrl += $"?{parameters.GetQueryString()}";
            }

            var request = new IndexerRequest(searchUrl, HttpAccept.Html);

            yield return request;
        }

        public Func<IDictionary<string, string>> GetCookies { get; set; }
        public Action<IDictionary<string, string>, DateTime?> CookiesUpdater { get; set; }
    }

    public class TolokaParser : IParseIndexerResponse
    {
        private readonly TolokaSettings _settings;
        private readonly IndexerCapabilitiesCategories _categories;

        private readonly TolokaTitleParser _titleParser = new();

        // Toloka files anime films inside the general "Аніме" forum (mapped to TVAnime), mixed with
        // series, so Radarr's movie search (Movies categories) never surfaces them. A theatrical
        // anime film carries a movie marker in its title — those releases are additionally tagged
        // Movies so Radarr can find and match them. Series lack the marker and stay TV-only.
        // "Ф[иі]льм" covers both the Russian (Фильм) and Ukrainian (Фільм) spellings — Toloka is a
        // Ukrainian tracker, RuTracker a Russian one, so both forms appear in the wild.
        private static readonly Regex AnimeMovieMarkerRegex = new(
            @"\bMovie\b|Gekijou[- ]?ban|劇場版|\bФ[иі]льм\b",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public TolokaParser(TolokaSettings settings, IndexerCapabilitiesCategories categories)
        {
            _settings = settings;
            _categories = categories;
        }

        public IList<ReleaseInfo> ParseResponse(IndexerResponse indexerResponse)
        {
            var releaseInfos = new List<ReleaseInfo>();

            var parser = new HtmlParser();
            using var dom = parser.ParseDocument(indexerResponse.Content);

            var rows = dom.QuerySelectorAll("table.forumline > tbody > tr[class*=prow]");
            foreach (var row in rows)
            {
                var downloadUrl = row.QuerySelector("td:nth-child(6) > a")?.GetAttribute("href");

                // Expects moderation
                if (downloadUrl == null)
                {
                    continue;
                }

                var infoUrl = _settings.BaseUrl + row.QuerySelector("td:nth-child(3) > a")?.GetAttribute("href");
                var title = row.QuerySelector("td:nth-child(3) > a")?.TextContent.Trim() ?? string.Empty;

                // The uploader (release author, column 4) identifies the dub studio for many
                // releases (e.g. anime dubs like "Amanogawa"); that studio is never present in the
                // topic title itself. Surface it as a release-group tag so it can be targeted by
                // Custom Formats / quality profiles downstream.
                var author = row.QuerySelector("td:nth-child(4)")?.TextContent.Trim();

                var categoryLink = row.QuerySelector("td:nth-child(2) > a")?.GetAttribute("href") ?? string.Empty;
                var cat = ParseUtil.GetArgumentFromQueryString(categoryLink, "f");
                var categories = _categories.MapTrackerCatToNewznab(cat);
                AddAnimeMovieCategory(title, categories);

                var seeders = ParseUtil.CoerceInt(row.QuerySelector("td:nth-child(10) > b")?.TextContent);
                var peers = seeders + ParseUtil.CoerceInt(row.QuerySelector("td:nth-child(11) > b")?.TextContent.Trim());

                // 2023-01-21
                var added = row.QuerySelector("td:nth-child(13)")?.TextContent.Trim() ?? string.Empty;

                var parsedTitle = _titleParser.Parse(title, categories, _settings.StripCyrillicLetters);

                if (!string.IsNullOrWhiteSpace(author))
                {
                    parsedTitle = $"{parsedTitle} [{author.Trim()}]";
                }

                parsedTitle = TolokaTitleParser.AppendUkrainianForDubGroups(parsedTitle);

                var release = new TorrentInfo
                {
                    Guid = infoUrl,
                    InfoUrl = infoUrl,
                    DownloadUrl = _settings.BaseUrl + downloadUrl,
                    Title = parsedTitle,
                    Description = title,
                    Categories = categories,
                    Seeders = seeders,
                    Peers = peers,
                    Size =  ParseUtil.GetBytes(row.QuerySelector("td:nth-child(7)")?.TextContent.Trim()),
                    Grabs = ParseUtil.CoerceInt(row.QuerySelector("td:nth-child(9)")?.TextContent),
                    PublishDate = DateTimeUtil.FromFuzzyTime(added),
                    DownloadVolumeFactor = 1,
                    UploadVolumeFactor = 1,
                    MinimumRatio = 1,
                    MinimumSeedTime = 0
                };

                if (row.QuerySelector("img[src=\"images/gold.gif\"], img[src=\"images/authors.gif\"]") != null)
                {
                    release.DownloadVolumeFactor = 0;
                }
                else if (row.QuerySelector("img[src=\"images/silver.gif\"]") != null)
                {
                    release.DownloadVolumeFactor = 0.5;
                }
                else if (row.QuerySelector("img[src=\"images/bronze.gif\"]") != null)
                {
                    release.DownloadVolumeFactor = 0.75;
                }

                releaseInfos.Add(release);
            }

            return releaseInfos.ToArray();
        }

        internal static void AddAnimeMovieCategory(string title, ICollection<IndexerCategory> categories)
        {
            if (string.IsNullOrEmpty(title) ||
                !categories.Contains(NewznabStandardCategory.TVAnime) ||
                categories.Contains(NewznabStandardCategory.Movies) ||
                !AnimeMovieMarkerRegex.IsMatch(title))
            {
                return;
            }

            categories.Add(NewznabStandardCategory.Movies);
        }

        public Action<IDictionary<string, string>, DateTime?> CookiesUpdater { get; set; }
    }

    public class TolokaTitleParser
    {
        private static readonly List<Regex> FindTagsInTitlesRegexList = new()
        {
            new Regex(@"\((?>\((?<c>)|[^()]+|\)(?<-c>))*(?(c)(?!))\)"),
            new Regex(@"\[(?>\[(?<c>)|[^\[\]]+|\](?<-c>))*(?(c)(?!))\]")
        };

        private readonly Regex _tvTitleCommaRegex = new(@"\s(\d+),(\d+)", RegexOptions.Compiled);
        private readonly Regex _tvTitleCyrillicXRegex = new(@"([\s-])Х+([\)\]])", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private readonly Regex _tvTitleMultipleSeasonsRegex = new(@"(?:Сезон|Seasons?)\s*[:]*\s+(\d+-\d+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private readonly Regex _tvTitleUkrSeasonEpisodeOfRegex = new(@"Сезон\s*[:]*\s+(\d+).+(?:Серії|Серія|Серій|Епізоди?)+\s*[:]*\s+(\d+(?:-\d+)?)\s*з\s*([\w?])", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private readonly Regex _tvTitleUkrSeasonEpisodeRegex = new(@"Сезон\s*[:]*\s+(\d+).+(?:Серії|Серія|Серій|Епізоди?)+\s*[:]*\s+(\d+(?:-\d+)?)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private readonly Regex _tvTitleUkrSeasonRegex = new(@"Сезон\s*[:]*\s+(\d+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private readonly Regex _tvTitleUkrEpisodeOfRegex = new(@"(?:Серії|Серія|Серій|Епізоди?)+\s*[:]*\s+(\d+(?:-\d+)?)\s*з\s*([\w?])", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private readonly Regex _tvTitleUkrEpisodeRegex = new(@"(?:Серії|Серія|Серій|Епізоди?)+\s*[:]*\s+(\d+(?:-\d+)?)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private readonly Regex _tvTitleEngSeasonEpisodeOfRegex = new(@"Seasons?\s*[:]*\s+(\d+).+(?:Episodes?)+\s*[:]*\s+(\d+(?:-\d+)?)\s*of\s*([\w?])", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private readonly Regex _tvTitleEngSeasonEpisodeRegex = new(@"Seasons?\s*[:]*\s+(\d+).+(?:Episodes?)+\s*[:]*\s+(\d+(?:-\d+)?)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private readonly Regex _tvTitleEngSeasonRegex = new(@"Seasons?\s*[:]*\s+(\d+(?:-\d+)?)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        // Number-first season notation common on Cyrillic trackers (e.g. "7 season", "7 сезон").
        private readonly Regex _tvTitleNumberFirstSeasonRegex = new(@"\b(\d+)\s+(?:season|сезон)\w*", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private readonly Regex _tvTitleEngEpisodeOfRegex = new(@"(?:Episodes?)+\s*[:]*\s+(\d+(?:-\d+)?)\s*of\s*([\w?])", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private readonly Regex _tvTitleEngEpisodeRegex = new(@"(?:Episodes?)+\s*[:]+\s*[:]*\s+(\d+(?:-\d+)?)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private readonly Regex _stripCyrillicRegex = new(@"(\([\p{IsCyrillic}\W]+\))|(^[\p{IsCyrillic}\W\d]+\/ )|([\p{IsCyrillic} \-]+,+)|([\p{IsCyrillic}]+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        // Words mixing Latin and Cyrillic letters are typos with look-alike glyphs ("Wаrden", "2хUkr", "Cерії").
        private static readonly Regex MixedScriptWordRegex = new(@"[\p{L}\p{Nd}]+", RegexOptions.Compiled);

        private static readonly Dictionary<char, char> CyrillicToLatinHomoglyphs = new()
        {
            ['а'] = 'a', ['е'] = 'e', ['о'] = 'o', ['р'] = 'p', ['с'] = 'c', ['х'] = 'x', ['у'] = 'y', ['і'] = 'i', ['к'] = 'k',
            ['А'] = 'A', ['В'] = 'B', ['Е'] = 'E', ['К'] = 'K', ['М'] = 'M', ['Н'] = 'H', ['О'] = 'O', ['Р'] = 'P', ['С'] = 'C', ['Т'] = 'T', ['Х'] = 'X', ['І'] = 'I'
        };

        private static readonly Dictionary<char, char> LatinToCyrillicHomoglyphs = CyrillicToLatinHomoglyphs.ToDictionary(kv => kv.Value, kv => kv.Key);

        // Resolution written with a Cyrillic "р" ("1080р") or without the "p" right after the source ("WEB-DL 1080").
        // Sonarr reads the bare number as a season/episode once the Cyrillic letter is stripped.
        private readonly Regex _resolutionCyrillicPRegex = new(@"\b(480|576|720|1080|2160)р(?![\p{L}\d])", RegexOptions.Compiled);
        private readonly Regex _resolutionBareRegex = new(@"\b((?:WEB-?DL|WEBRip|BDRip|BDRemux|HDTV|HDRip|DVDRip|TVRip)(?:-AVC)?(?:\s+(?:Ai\s+Rem|AI\s+Remaster))?\s+)(480|576|720|1080|2160)(?![\p{L}\d.])", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        // "(S1, 15 з 24)" / "(S2, 03 з 12-серій)": season, then episodes released so far out of the total.
        private readonly Regex _tvTitleSeasonProgressRegex = new(@"\bS(\d+)\s*,\s*(\d+)\s*(?:з|із|из|of)\s*(\d+)(?:\s*-?\s*\p{L}+)?(?=[)\]])", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        // "S1E1-3 of 12": Sonarr only reads a two-digit range ("S01E01-03") and ignores "of N".
        private readonly Regex _tvTitleEpisodeRangeOfRegex = new(@"\bS(\d+)E(\d+)(?:-(\d+))?\s+of\s+(\d+|XX|\?+)(?![\w])", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        // "[5/12]" / "[5 з 12]": episodes released so far out of the total, no season of its own.
        private readonly Regex _tvTitleBracketProgressRegex = new(@"[\[(]\s*(\d+)\s*(?:/|з|із|из)\s*(\d+)\s*[\])]", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private readonly Regex _tvTitleSeasonTokenRegex = new(@"\(S(\d+)\)", RegexOptions.Compiled);

        private readonly Regex _keptTokenRegex = new(@"\((?:S|E)[^)]+\)", RegexOptions.Compiled);
        private readonly Regex _segmentSeparatorRegex = new(@"\s/\s?", RegexOptions.Compiled);

        // Release groups whose releases always carry a Ukrainian dub but whose titles often omit the language token
        // ("... WEB-DL 1080p H.265 (S2) [FanVoxUA]"), so Sonarr parses the language as Unknown.
        // Built from Toloka search results: every title of these groups that names a language lists Ukr
        // (FanVoxUA: Ukr, Ukr/Jpn, Ukr/Jap; Kioto_anime: Ukr/Jpn, Ukr/Jap). Never add a group by category:
        // subtitle-only groups (e.g. panteliymas: "H.265 | sub Ukr") must stay Unknown.
        private static readonly HashSet<string> UkrainianDubGroups = new(StringComparer.OrdinalIgnoreCase)
        {
            "FanVoxUA",
            "Kioto_anime"
        };

        private static readonly Regex LanguageTokenRegex = new(@"(?<!\p{L})(?:\d+x)?(?:ukr|jap|jpn|eng|rus|pol|ger|fre|multi)(?!\p{L})", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex BracketGroupRegex = new(@"\[([^\[\]]+)\]", RegexOptions.Compiled);

        private readonly Regex _strandedTokenRegex = new(@"^[^a-zA-Z\[\(]*(\((?:S|E)[^)]+\))\s*/\s*", RegexOptions.Compiled);

        // Toloka writes "N з M" ("серії 10 з 12", "Сезон 3, серії 10 з 12", "Episodes 7 of 12") for the N episodes
        // that are inside the torrent right now of a season that has M. Uploaders keep one torrent per season and add
        // the new episodes to it, so the torrent holds 1..N, not only the Nth. Checked against the file lists of ~35
        // such releases (Amanogawa, DaliBudeDub, Okashi, rokiroki, ...): every one held exactly N episodes, including
        // the singular "Серія 2 з 12". A single episode is written without "з M" ("Серія 90", "Сезон 3, серія 10").
        // The season-less form is "(E10 of 12)"; it becomes a range once the season is known.
        private static readonly Regex SeasonlessProgressRegex = new(@"\(\s*E(\d+)\s+of\s+(\d+|X+|\?+)\s*\)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        // OVA/ONA/specials are not season 1 in Sonarr, so an assumed season must never be put on them.
        private static readonly Regex SpecialsMarkerRegex = new(@"(?<!\p{L})(?:OVA|OAD|ONA|Specials?|ОВА|ОАД|ОНА|Спец\w*)(?!\p{L})", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        // The year of the release ends the series name: "Name (2026) WEB-DL ...".
        private static readonly Regex ReleaseYearRegex = new(@"\((?:19|20)\d{2}(?:-(?:19|20)\d{2})?\)", RegexOptions.Compiled);

        // The only season/episode tokens that are safe to move: "(S1)", "(S02E05)", "(S01E01-10)".
        private static readonly Regex SimpleSeasonTokenRegex = new(@"\(S(?<s>\d+)(?:E(?<first>\d+)(?:-(?<last>\d+))?)?\)", RegexOptions.Compiled);
        private static readonly Regex AnySeasonTokenRegex = new(@"\(\s*S\d[^)]*\)", RegexOptions.Compiled);

        // "(S01E01-03 + )": the "+ specials" of a Cyrillic title with the letters stripped. It stops Sonarr reading the range.
        private static readonly Regex DanglingPlusRegex = new(@"\((S\d+E\d+(?:-\d+)?)\s*\+\s*\)", RegexOptions.Compiled);

        public string Parse(string title, ICollection<IndexerCategory> categories, bool stripCyrillicLetters = true)
        {
            // https://www.fileformat.info/info/unicode/category/Pd/list.htm
            title = Regex.Replace(title, @"\p{Pd}", "-", RegexOptions.Compiled | RegexOptions.IgnoreCase);

            // Looked up before the Cyrillic letters are stripped: "ОВА" would be gone afterwards.
            var isSpecials = SpecialsMarkerRegex.IsMatch(title);

            title = MixedScriptWordRegex.Replace(title, FixMixedScriptWord);
            title = _resolutionCyrillicPRegex.Replace(title, "$1p");
            title = _resolutionBareRegex.Replace(title, "$1$2p");

            if (IsAnyTvCategory(categories))
            {
                title = _tvTitleCommaRegex.Replace(title, " $1-$2");
                title = _tvTitleCyrillicXRegex.Replace(title, "$1XX$2");

                // special case for multiple seasons
                title = _tvTitleMultipleSeasonsRegex.Replace(title, "S$1");

                // number-first season notation (e.g. "7 season" / "7 сезон") -> "S7"
                title = _tvTitleNumberFirstSeasonRegex.Replace(title, "S$1");

                title = _tvTitleUkrSeasonEpisodeOfRegex.Replace(title, "S$1E$2 of $3");
                title = _tvTitleUkrSeasonEpisodeRegex.Replace(title, "S$1E$2");
                title = _tvTitleUkrSeasonRegex.Replace(title, "S$1");
                title = _tvTitleUkrEpisodeOfRegex.Replace(title, "E$1 of $2");
                title = _tvTitleUkrEpisodeRegex.Replace(title, "E$1");

                title = _tvTitleEngSeasonEpisodeOfRegex.Replace(title, "S$1E$2 of $3");
                title = _tvTitleEngSeasonEpisodeRegex.Replace(title, "S$1E$2");
                title = _tvTitleEngSeasonRegex.Replace(title, "S$1");
                title = _tvTitleEngEpisodeOfRegex.Replace(title, "E$1 of $2");
                title = _tvTitleEngEpisodeRegex.Replace(title, "E$1");

                title = _tvTitleSeasonProgressRegex.Replace(title, m => FormatSeasonEpisodes(m.Groups[1].Value, "1", m.Groups[2].Value, m.Groups[3].Value));
                title = _tvTitleEpisodeRangeOfRegex.Replace(title, m => m.Groups[3].Success
                    ? FormatSeasonEpisodes(m.Groups[1].Value, m.Groups[2].Value, m.Groups[3].Value, m.Groups[4].Value)
                    : FormatSeasonEpisodes(m.Groups[1].Value, "1", m.Groups[2].Value, m.Groups[4].Value, wholeSeasonAsRange: true));
                title = NormalizeBracketProgress(title);
            }

            if (stripCyrillicLetters)
            {
                title = DropCyrillicLeadingSegments(title);
                title = _stripCyrillicRegex.Replace(title, string.Empty).Trim(' ', '-');

                // When the stripped Cyrillic title contained converted season/episode tokens
                // they are left stranded before the foreign title (e.g. "' (S1) / Spy x Family ...",
                // "0 (S2E01-23 of 23) / Steins;Gate 0 ..."), relocate them to the end of the release title.
                var strandedMatch = _strandedTokenRegex.Match(title);
                if (strandedMatch.Success)
                {
                    title = $"{_strandedTokenRegex.Replace(title, string.Empty)} {strandedMatch.Groups[1].Value}".Trim();
                }
            }

            title = Regex.Replace(title, @"\b-Rip\b", "Rip", RegexOptions.Compiled | RegexOptions.IgnoreCase);
            title = Regex.Replace(title, @"\bHDTVRip\b", "HDTV", RegexOptions.Compiled | RegexOptions.IgnoreCase);
            title = Regex.Replace(title, @"\bWEB-DLRip\b", "WEB-DL", RegexOptions.Compiled | RegexOptions.IgnoreCase);
            title = Regex.Replace(title, @"\bWEBDLRip\b", "WEB-DL", RegexOptions.Compiled | RegexOptions.IgnoreCase);
            title = Regex.Replace(title, @"\bWEBDL\b", "WEB-DL", RegexOptions.Compiled | RegexOptions.IgnoreCase);

            title = MoveFirstTagsToEndOfReleaseTitle(title);

            title = Regex.Replace(title, @"\(\s*\/\s*", "(", RegexOptions.Compiled);
            title = Regex.Replace(title, @"\s*\/\s*\)", ")", RegexOptions.Compiled);

            title = Regex.Replace(title, @"[\[\(]\s*[\)\]]", "", RegexOptions.Compiled);

            title = title.Trim(' ', '&', ',', '.', '!', '?', '+', '-', '_', '|', '/', '\\', ':', ';', '\'', 'ʼ', '`');

            // replace multiple spaces with a single space
            title = Regex.Replace(title, @"\s+", " ");

            if (IsAnyTvCategory(categories))
            {
                title = PlaceSeasonEpisodeToken(title, isSpecials);
            }

            return title.Trim();
        }

        // Adds the missing language token for Ukrainian-dub release groups so that Sonarr detects Ukrainian.
        // Runs on the final release title, after the uploader was appended as a "[group]" tag.
        public static string AppendUkrainianForDubGroups(string title)
        {
            if (LanguageTokenRegex.IsMatch(title))
            {
                return title;
            }

            var isDubGroup = BracketGroupRegex.Matches(title).Any(m => UkrainianDubGroups.Contains(m.Groups[1].Value.Trim()));

            return isDubGroup ? $"{title} Ukr" : title;
        }

        // Sonarr reads languages only in the part of the title after the series name and its season/episode token
        // ("Name (2026) (S01E01-09) WEBRip 1080p Ukr/Jap" is Ukrainian, "Name (2026) WEBRip 1080p Ukr/Jap (S01E01-09)"
        // is Unknown). The tokens of the Cyrillic half end up at the end of the title, so this moves them in front of
        // the quality and languages, and turns the season-less "(E10 of 12)" into a range of the episodes that are in
        // the torrent. Titles it does not fully understand are returned as they were.
        //
        // The year keeps its place relative to the token. Sonarr takes everything before the token as the series
        // title, so "Hunter x Hunter (1999) (S01E01-07)" finds the library series "Hunter x Hunter (1999)" and
        // "Hunter x Hunter (S01E01-07) (1999)" finds none: a token that stood after the year goes right after it, a
        // token that stood in front of it ("Name (S1) (2026)") stays there.
        private static string PlaceSeasonEpisodeToken(string title, bool isSpecials)
        {
            if (!ReleaseYearRegex.IsMatch(title))
            {
                return title;
            }

            title = DanglingPlusRegex.Replace(title, "($1)");

            var tokens = SimpleSeasonTokenRegex.Matches(title);

            // "(S1-3)", "(S1, Part 2)", "(S1 + Specials)": several seasons or parts, nothing safe to move.
            if (AnySeasonTokenRegex.Matches(title).Count != tokens.Count)
            {
                return title;
            }

            var seasons = tokens.Select(m => int.Parse(m.Groups["s"].Value).ToString()).Distinct().ToList();
            if (seasons.Count > 1)
            {
                return title;
            }

            if (SeasonlessProgressRegex.IsMatch(title))
            {
                if (isSpecials)
                {
                    return title;
                }

                var season = seasons.Count == 1 ? seasons[0] : "1";
                title = SeasonlessProgressRegex.Replace(title, m => $"({FormatSeasonEpisodes(season, "1", m.Groups[1].Value, m.Groups[2].Value, wholeSeasonAsRange: true)})");
                tokens = SimpleSeasonTokenRegex.Matches(title);
            }

            var anchor = ReleaseYearRegex.Match(title);
            if (tokens.Count == 0 || !anchor.Success)
            {
                return title;
            }

            var best = ChooseSeasonEpisodeToken(tokens);
            if (best == null)
            {
                return title;
            }

            var builder = new StringBuilder();
            var position = 0;
            var placed = false;
            foreach (Match token in tokens)
            {
                builder.Append(title, position, token.Index - position);
                position = token.Index + token.Length;

                if (!placed && token.Index < anchor.Index)
                {
                    builder.Append(best);
                    placed = true;
                }
            }

            builder.Append(title, position, title.Length - position);
            var result = builder.ToString();

            // A title that is nothing but a year and a token has no series name for Sonarr to look up.
            var resultAnchor = ReleaseYearRegex.Match(result);
            if (!result.Substring(0, resultAnchor.Index).Any(c => c is >= 'A' and <= 'Z' or >= 'a' and <= 'z'))
            {
                return title;
            }

            if (!placed)
            {
                result = result.Insert(resultAnchor.Index + resultAnchor.Length, $" {best}");
            }

            return Regex.Replace(result, @"\s+", " ").Trim();
        }

        // The most informative token: the one whose episodes contain those of every other token ("(S01E01-10)" over
        // "(S1)" and over the "(S1E2)" that the English half of the title gave). Null when two tokens disagree.
        // Ranges are written with two digits, "(S1E1-8)" reads as the first episode only.
        private static string ChooseSeasonEpisodeToken(MatchCollection tokens)
        {
            Match best = null;
            int bestFirst = 0, bestLast = 0;

            foreach (Match token in tokens)
            {
                if (!token.Groups["first"].Success)
                {
                    continue;
                }

                var first = int.Parse(token.Groups["first"].Value);
                var last = token.Groups["last"].Success ? int.Parse(token.Groups["last"].Value) : first;
                if (best == null || (first <= bestFirst && last >= bestLast))
                {
                    best = token;
                    bestFirst = first;
                    bestLast = last;
                }
            }

            if (best == null)
            {
                return tokens[0].Value;
            }

            foreach (Match token in tokens)
            {
                if (!token.Groups["first"].Success)
                {
                    continue;
                }

                var first = int.Parse(token.Groups["first"].Value);
                var last = token.Groups["last"].Success ? int.Parse(token.Groups["last"].Value) : first;
                if (first < bestFirst || last > bestLast)
                {
                    return null;
                }
            }

            // A single episode is read as written.
            if (bestLast == bestFirst)
            {
                return best.Value;
            }

            return $"(S{int.Parse(best.Groups["s"].Value):00}E{bestFirst:00}-{bestLast:00})";
        }

        private static string FixMixedScriptWord(Match match)
        {
            var word = match.Value;
            var latin = word.Count(c => c is >= 'A' and <= 'Z' or >= 'a' and <= 'z');
            var cyrillic = word.Count(c => c is >= '\u0400' and <= '\u04FF');
            if (latin == 0 || cyrillic == 0)
            {
                return word;
            }

            // Convert the minority script to the majority one, but only when every stray letter has a look-alike.
            var toLatin = latin >= cyrillic;
            var map = toLatin ? CyrillicToLatinHomoglyphs : LatinToCyrillicHomoglyphs;
            var chars = word.ToCharArray();
            for (var i = 0; i < chars.Length; i++)
            {
                var isStray = toLatin ? chars[i] is >= '\u0400' and <= '\u04FF' : chars[i] is >= 'A' and <= 'Z' or >= 'a' and <= 'z';
                if (!isStray)
                {
                    continue;
                }

                if (!map.TryGetValue(chars[i], out var replacement))
                {
                    return word;
                }

                chars[i] = replacement;
            }

            return new string(chars);
        }

        // "S2", episodes first-last of total: a complete season has no episode token, a partial one is a two-digit range.
        // The bare "(S1)" is only read as a season next to a plain name: after "Black Jack 21" or before "(2012-2013)"
        // Sonarr takes the number for an absolute episode. A torrent that holds every episode of the season is the
        // range 1-total instead where "N з M" counted the episodes in it, which Sonarr reads in any title.
        private static string FormatSeasonEpisodes(string season, string first, string last, string total, bool wholeSeasonAsRange = false)
        {
            var seasonNumber = int.Parse(season);
            var firstNumber = int.Parse(first);
            var lastNumber = int.Parse(last);

            if (!wholeSeasonAsRange && firstNumber == 1 && int.TryParse(total, out var totalNumber) && lastNumber >= totalNumber)
            {
                return $"S{seasonNumber}";
            }

            return lastNumber == firstNumber
                ? $"S{seasonNumber:00}E{firstNumber:00}"
                : $"S{seasonNumber:00}E{firstNumber:00}-{lastNumber:00}";
        }

        // "[5/12]" only becomes an episode range when the title names its season, e.g. "(S2)".
        private string NormalizeBracketProgress(string title)
        {
            var seasonMatch = _tvTitleSeasonTokenRegex.Match(title);
            if (!seasonMatch.Success || Regex.IsMatch(title, @"\bS\d+E\d+", RegexOptions.IgnoreCase))
            {
                return title;
            }

            return _tvTitleBracketProgressRegex.Replace(title, m =>
            {
                var formatted = FormatSeasonEpisodes(seasonMatch.Groups[1].Value, "1", m.Groups[1].Value, m.Groups[2].Value);
                return formatted.Contains('E') ? $"({formatted})" : string.Empty;
            });
        }

        // Drops " / "-separated leading segments that are mostly Cyrillic, so that Latin crumbs of the
        // Ukrainian title ("IV / Full Metal Panic! IV ...", "OVA / Full Metal Panic! + OVA ...") do not survive
        // the letter stripping. Season/episode tokens of the dropped segments are kept for relocation.
        private string DropCyrillicLeadingSegments(string title)
        {
            var tokens = new List<string>();
            while (true)
            {
                var separator = _segmentSeparatorRegex.Match(title);
                if (!separator.Success)
                {
                    break;
                }

                var first = title.Substring(0, separator.Index);
                var rest = title.Substring(separator.Index + separator.Length);
                var latin = first.Count(c => c is >= 'A' and <= 'Z' or >= 'a' and <= 'z');
                var cyrillic = first.Count(c => c is >= '\u0400' and <= '\u04FF');
                if (cyrillic == 0 || cyrillic <= latin || !rest.Any(c => c is >= 'A' and <= 'Z' or >= 'a' and <= 'z'))
                {
                    break;
                }

                tokens.AddRange(_keptTokenRegex.Matches(first).Select(m => m.Value));
                title = rest;
            }

            return tokens.Count == 0 ? title : $"{string.Join(" ", tokens)} / {title}";
        }

        private static bool IsAnyTvCategory(ICollection<IndexerCategory> category)
        {
            return category.Contains(NewznabStandardCategory.TV) || NewznabStandardCategory.TV.SubCategories.Any(subCategory => category.Contains(subCategory));
        }

        private static string MoveFirstTagsToEndOfReleaseTitle(string input)
        {
            var output = input.Trim(' ', '&', ',', '.', '!', '?', '+', '-', '_', '|', '/', '\\', ':', ';', '\'', 'ʼ', '`');
            foreach (var findTagsRegex in FindTagsInTitlesRegexList)
            {
                var expectedIndex = 0;
                foreach (Match match in findTagsRegex.Matches(output))
                {
                    if (match.Index > expectedIndex)
                    {
                        var substring = output.Substring(expectedIndex, match.Index - expectedIndex);
                        if (string.IsNullOrWhiteSpace(substring))
                        {
                            expectedIndex = match.Index;
                        }
                        else
                        {
                            break;
                        }
                    }

                    var tag = match.ToString();
                    var regex = new Regex(Regex.Escape(tag));
                    output = $"{regex.Replace(output, string.Empty, 1)} {tag}".Trim();
                    expectedIndex += tag.Length;
                }
            }

            return output.Trim();
        }
    }

    public class TolokaSettings : UserPassTorrentBaseSettings
    {
        public TolokaSettings()
        {
            StripCyrillicLetters = true;
        }

        [FieldDefinition(4, Label = "Freeleech Only", HelpText = "Search Freeleech torrents only", Type = FieldType.Checkbox)]
        public bool FreeleechOnly { get; set; }

        [FieldDefinition(5, Label = "Strip Cyrillic Letters", Type = FieldType.Checkbox)]
        public bool StripCyrillicLetters { get; set; }
    }
}
