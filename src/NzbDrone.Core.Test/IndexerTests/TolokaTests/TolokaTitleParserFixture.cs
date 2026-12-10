using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Indexers.Definitions;

namespace NzbDrone.Core.Test.IndexerTests.TolokaTests
{
    [TestFixture]
    public class TolokaTitleParserFixture
    {
        private static readonly ICollection<IndexerCategory> TvCategories = new List<IndexerCategory> { NewznabStandardCategory.TVAnime };

        private readonly TolokaTitleParser _titleParser = new();

        [Test]
        public void should_relocate_stranded_season_token_after_stripping_apostrophe_title()
        {
            // "Сім'я шпигуна" leaves a stranded "' (S1) / " prefix after Cyrillic stripping
            _titleParser.Parse("Сім'я шпигуна (Сезон 1) / Spy x Family (2022) WEB-DL 1080p H.265 Ukr/Jap | sub Ukr", TvCategories, stripCyrillicLetters: true)
                .Should().Be("Spy x Family (2022) (S1) WEB-DL 1080p H.265 Ukr/Jap | sub Ukr");
        }

        [Test]
        public void should_relocate_stranded_season_token_after_stripping_title_with_digits()
        {
            // "Володар 2" leaves a stranded "2 (S2) / " prefix after Cyrillic stripping
            _titleParser.Parse("Володар 2 (Сезон 2) / Overlord II (2018) WEBRip 1080p H.265 Ukr/Jap | Sub Ukr", TvCategories, stripCyrillicLetters: true)
                .Should().Be("Overlord II (2018) (S2) WEBRip 1080p H.265 Ukr/Jap | Sub Ukr");
        }

        [Test]
        public void should_strip_plain_cyrillic_title_without_relocation()
        {
            _titleParser.Parse("Берсерк / Berserk (2016) WEB-DL 1080p Ukr/Jap", TvCategories, stripCyrillicLetters: true)
                .Should().Be("Berserk (2016) WEB-DL 1080p Ukr/Jap");
        }

        [Test]
        public void should_normalize_plural_seasons_with_single_number()
        {
            // "Seasons 8" (plural with a single number) breaks Sonarr's parser: it fails
            // language detection and falls back to the series default. Normalize to "S8".
            _titleParser.Parse("Futurama (Seasons 8) (2023) WEB-DL 1080p 2xUkr/Eng | Sub Eng", TvCategories, stripCyrillicLetters: false)
                .Should().Be("Futurama (S8) (2023) WEB-DL 1080p 2xUkr/Eng | Sub Eng");
        }

        [Test]
        public void should_normalize_number_first_season_notation()
        {
            // Cyrillic trackers often write the season number first ("7 season" / "7 сезон").
            _titleParser.Parse("The Simpsons (7 season) Ukr/Eng", TvCategories, stripCyrillicLetters: false)
                .Should().Be("The Simpsons (S7) Ukr/Eng");
        }

        [TestCase("Sousou no Frieren (S2) (2025) WEB-DL 1080p H.265 (S2) [FanVoxUA]", "Sousou no Frieren (S2) (2025) WEB-DL 1080p H.265 [FanVoxUA] Ukr")]
        [TestCase("Tensei shitara Slime Datta Ken (S3) (2024) WEB-DL 1080p H.265 (S3) [Kioto_anime]", "Tensei shitara Slime Datta Ken (S3) (2024) WEB-DL 1080p H.265 [Kioto_anime] Ukr")]
        [TestCase("Naruto Shippuuden (E221-230 of XX) (2007-2015) HDTV 720p Ukr/Jap [FanVoxUA]", "Naruto Shippuuden (E221-230 of XX) (2007-2015) HDTV 720p Ukr/Jap [FanVoxUA]")]
        [TestCase("Sousou no Frieren (S1) (2023) WEB-DL 1080p H.265 Ukr | sub Ukr (S1) [FanVoxUA]", "Sousou no Frieren (S1) (2023) WEB-DL 1080p H.265 Ukr | sub Ukr [FanVoxUA]")]
        [TestCase("Show (S1) (2023) WEB-DL 1080p 2xUkr/Jap [FanVoxUA]", "Show (S1) (2023) WEB-DL 1080p 2xUkr/Jap [FanVoxUA]")]
        [TestCase("Isekai Nonbiri Nouka (S1) (2023) WEBRip 1080p H.265 (S1) [panteliymas]", "Isekai Nonbiri Nouka (S1) (2023) WEBRip 1080p H.265 [panteliymas]")]
        [TestCase("Sousou no Frieren (S2) (2025) WEB-DL 1080p H.265 (S2)", "Sousou no Frieren (S2) (2025) WEB-DL 1080p H.265")]
        public void should_append_ukr_only_for_dub_groups_without_language_token(string title, string expected)
        {
            TolokaTitleParser.AppendUkrainianForDubGroups(_titleParser.Parse(title, TvCategories, stripCyrillicLetters: true)).Should().Be(expected);
        }

        [Test]
        public void should_normalize_cyrillic_p_resolution()
        {
            // FanVoxUA writes "1080р" with a Cyrillic "р" that the Cyrillic stripping would otherwise eat,
            // leaving a bare "1080" that Sonarr reads as season 10.
            _titleParser.Parse("Раґна Крімзон (S1) / Ragna Crimson (S1) (2023) WEB-DL 1080р H.265 [FanVoxUA]", TvCategories, stripCyrillicLetters: true)
                .Should().Be("Ragna Crimson (S1) (2023) WEB-DL 1080p H.265 [FanVoxUA]");
        }

        [TestCase("Mahou Shoujo ni Akogarete (S1) (2024) WEB-DL 1080 Jap | sub Ukr [Okashi]", "Mahou Shoujo ni Akogarete (S1) (2024) WEB-DL 1080p Jap | sub Ukr [Okashi]")]
        [TestCase("Valkyrie Drive: Mermaid (S1) (2015) HDTV 720 [FanVoxUA]", "Valkyrie Drive: Mermaid (S1) (2015) HDTV 720p [FanVoxUA]")]
        [TestCase("Sekai Saikyou no Majo (S1) (2026) WEBRip Ai Rem 1080 Ukr/Jap", "Sekai Saikyou no Majo (S1) (2026) WEBRip Ai Rem 1080p Ukr/Jap")]
        [TestCase("Mob Psycho 100 (S1) (2016) BDRip 1080p Ukr/Jap", "Mob Psycho 100 (S1) (2016) BDRip 1080p Ukr/Jap")]
        [TestCase("Sample (S1E720) (2016) BDRip 1080p", "Sample (S1E720) (2016) BDRip 1080p")]
        public void should_add_missing_p_to_bare_resolution_after_source(string title, string expected)
        {
            _titleParser.Parse(title, TvCategories, stripCyrillicLetters: true).Should().Be(expected);
        }

        [Test]
        public void should_drop_cyrillic_segment_with_latin_numeral_crumbs()
        {
            _titleParser.Parse("Сталева тривога! IV Невидима Перемога / Full Metal Panic! IV Invisible Victory (2018) WebRip 1080p Jap | Sub Ukr [AckiyBolt]", TvCategories, stripCyrillicLetters: true)
                .Should().Be("Full Metal Panic! IV Invisible Victory (2018) WebRip 1080p Jap | Sub Ukr [AckiyBolt]");
        }

        [Test]
        public void should_drop_cyrillic_segment_with_latin_abbreviation_crumbs()
        {
            _titleParser.Parse("Сталева тривога! (1, 2, S3) + OVA / Full Metal Panic! + OVA (2002-2006) BDRip 1080p Ukr/Jap [wrongfunction]", TvCategories, stripCyrillicLetters: true)
                .Should().Be("Full Metal Panic! + OVA (2002-2006) BDRip 1080p Ukr/Jap [wrongfunction]");
        }

        [Test]
        public void should_keep_season_token_of_dropped_cyrillic_segment()
        {
            _titleParser.Parse("Сутінкові мисливці OVA (Сезон 1) / Shadowhunters (2016) BDRemux 1080p Ukr/Eng", TvCategories, stripCyrillicLetters: true)
                .Should().Be("Shadowhunters (2016) (S1) BDRemux 1080p Ukr/Eng");
        }

        [Test]
        public void should_keep_latin_leading_segment()
        {
            _titleParser.Parse("Gakuen Mokushiroku / Highschool of the Dead (2010) BDRip 1080p Ukr/Jap", TvCategories, stripCyrillicLetters: true)
                .Should().Be("Gakuen Mokushiroku / Highschool of the Dead (2010) BDRip 1080p Ukr/Jap");
        }

        [Test]
        public void should_convert_progress_in_brackets_to_episode_range_when_season_is_named()
        {
            _titleParser.Parse("Ізекай (S2) / Isekai Nonbiri Nouka (S2) [5/12] (2026) WEB-DL 1080p H.265 [FanVoxUA]", TvCategories, stripCyrillicLetters: true)
                .Should().Be("Isekai Nonbiri Nouka (S02E01-05) (2026) WEB-DL 1080p H.265 [FanVoxUA]");
        }

        [Test]
        public void should_drop_complete_progress_in_brackets_when_season_is_named()
        {
            _titleParser.Parse("Isekai Nonbiri Nouka (S2) [12/12] (2026) WEB-DL 1080p H.265", TvCategories, stripCyrillicLetters: true)
                .Should().Be("Isekai Nonbiri Nouka (S2) (2026) WEB-DL 1080p H.265");
        }

        [Test]
        public void should_leave_progress_in_brackets_without_a_season()
        {
            // The season is unknown ("IV" is part of the name), an assumed one could grab the wrong season.
            _titleParser.Parse("Full Metal Panic! IV Invisible Victory [5/12] (2018) WebRip 1080p Jap", TvCategories, stripCyrillicLetters: true)
                .Should().Be("Full Metal Panic! IV Invisible Victory [5/12] (2018) WebRip 1080p Jap");
        }

        [TestCase("Мистецтво Меча Онлайн (S1, 15 з 24) / Sword Art Online (S1) (2012) WEB-DL 1080p Ukr/Jpn", "Sword Art Online (S01E01-15) (2012) WEB-DL 1080p Ukr/Jpn")]
        [TestCase("Мистецтво Меча Онлайн 2 (S2, 12 з 12) / Sword Art Online Alternative II (S2) (2024) WEB-DL 1080p", "Sword Art Online Alternative II (S2) (2024) WEB-DL 1080p")]
        [TestCase("Що, якщо рольова гра (S1, 03 з 12-серій) | Kyuukyoku Shinka shita Full Dive RPG (2021) Ukr [mamze]", "Kyuukyoku Shinka shita Full Dive RPG (2021) (S01E01-03) Ukr [mamze]")]
        public void should_convert_season_progress_to_episode_range(string title, string expected)
        {
            _titleParser.Parse(title, TvCategories, stripCyrillicLetters: true).Should().Be(expected);
        }

        [Test]
        public void should_write_partial_episode_range_with_two_digits_and_no_total()
        {
            _titleParser.Parse("Найсильніша відьма (S1E1-3 of XX) / Sekai Saikyou no Majo (S1) (2026) WEBRip 1080p Ukr/Jap", TvCategories, stripCyrillicLetters: true)
                .Should().Be("Sekai Saikyou no Majo (S01E01-03) (2026) WEBRip 1080p Ukr/Jap");
        }

        [Test]
        public void should_write_complete_season_without_episode_token()
        {
            _titleParser.Parse("Назва (Сезон 1, серії 1-12 з 12) / Some Anime (2022) WEB-DL 1080p", TvCategories, stripCyrillicLetters: true)
                .Should().Be("Some Anime (2022) (S1) WEB-DL 1080p");
        }

        [Test]
        public void should_fix_look_alike_cyrillic_letters_inside_latin_words()
        {
            // Cyrillic "а" in the group name and "х" in the dub count would otherwise be stripped ("Wrden", "2Ukr").
            _titleParser.Parse("Фермерське життя (S1) / Isekai Nonbiri Nouka (S1) (2023) BDRemux 1080p 2хUkr/Jap | Sub Eng [Wаrden]", TvCategories, stripCyrillicLetters: true)
                .Should().Be("Isekai Nonbiri Nouka (S1) (2023) BDRemux 1080p 2xUkr/Jap | Sub Eng [Warden]");
        }

        [Test]
        public void should_fix_look_alike_latin_letter_inside_cyrillic_word()
        {
            // "Cерії" starts with a Latin "C"; fixed so the episode range is recognised.
            _titleParser.Parse("Мисливець (Cерії 1-7 з 62) / Hunter x Hunter (1999) DVDRip 1080p", TvCategories, stripCyrillicLetters: true)
                .Should().Contain("(E1-7 of 62)");
        }

        // Toloka writes "N з M" for the N episodes that are inside the torrent: the uploader keeps one torrent per
        // season and adds episodes to it. Every title below is a real one; its torrent held episodes 1..N.
        [TestCase("Привіт, я відьма і мій краш хоче від мене зілля-привороту (Cерії 10 з 12) / Doumo, Suki na Hito ni Horegusuri wo Irai sareta Majo desu. (2026) WEBDLRip 1080p H.265 Ukr/Jap | sub Ukr",
            "Doumo, Suki na Hito ni Horegusuri wo Irai sareta Majo desu. (2026) (S01E01-10) WEB-DL 1080p H.265 Ukr/Jap | sub Ukr")]
        [TestCase("Весілля світлячків (Cерії 09 з 12) / Hotaru no Yomeiri (2026) WEBDLRip 1080p H.265 Ukr/Jap | sub Ukr",
            "Hotaru no Yomeiri (2026) (S01E01-09) WEB-DL 1080p H.265 Ukr/Jap | sub Ukr")]
        [TestCase("Острів скарбів (серії 4 з 26) / Takarajima (1978) BDRip-AVC Jap | Sub Ukr",
            "Takarajima (1978) (S01E01-04) BDRip-AVC Jap | Sub Ukr")]
        [TestCase("Зомбі-айдоли міста Саґа / Zombieland Saga (Серія 2 з 12) (2018) BDRip 720р Ukr/Jap | Sub Ukr",
            "Zombieland Saga (S01E01-02) (2018) BDRip 720p Ukr/Jap | Sub Ukr")]
        public void should_turn_seasonless_progress_into_a_range_from_the_first_episode(string title, string expected)
        {
            _titleParser.Parse(title, TvCategories, stripCyrillicLetters: true).Should().Be(expected);
        }

        [TestCase("Ніч дурнів (Сезон 1, серії 01 з 12) / Fool Night (Season 1) (2026) WEBDLRip 1080p H.265 Ukr/Jap | sub Ukr", "Fool Night (S01E01) (2026) WEB-DL 1080p H.265 Ukr/Jap | sub Ukr")]
        [TestCase("Ніч дурнів (Сезон 1, серії 06 з 12) / Fool Night (Season 1) (2026) WEBDLRip 1080p H.265 Ukr/Jap | sub Ukr", "Fool Night (S01E01-06) (2026) WEB-DL 1080p H.265 Ukr/Jap | sub Ukr")]
        [TestCase("Ніч дурнів (Сезон 1, серії 12 з 12) / Fool Night (Season 1) (2026) WEBDLRip 1080p H.265 Ukr/Jap | sub Ukr", "Fool Night (S01E01-12) (2026) WEB-DL 1080p H.265 Ukr/Jap | sub Ukr")]
        [TestCase("Монолог травниці (Сезон 3, серії 10 з 12) / Kusuriya no Hitorigoto (Season 3) (2026) WEBDLRip 1080p H.265 Ukr/Jap | sub Ukr", "Kusuriya no Hitorigoto (S03E01-10) (2026) WEB-DL 1080p H.265 Ukr/Jap | sub Ukr")]
        [TestCase("Атака титанів (Сезон 2, серії 09 з 12) / Shingeki no Kyojin (Season 2) (2017) BDRip 1080p H.265 Ukr/Jap | sub Ukr", "Shingeki no Kyojin (S02E01-09) (2017) BDRip 1080p H.265 Ukr/Jap | sub Ukr")]
        public void should_turn_progress_of_a_named_season_into_a_range_from_the_first_episode(string title, string expected)
        {
            _titleParser.Parse(title, TvCategories, stripCyrillicLetters: true).Should().Be(expected);
        }

        // A bare "(S1)" is read as an absolute episode after "Black Jack 21" and before "(2012-2013)".
        [TestCase("Чорний Джек 21 (Двадцять перше століття) (Серій 17 з 17)  / Black Jack 21 / ブラック・ジャック 21 (Episodes 17 of 17) (2006) IPTVRip-AVC", "Black Jack 21 / ブラック・ジャック 21 (S01E01-17) (2006) IPTVRip-AVC")]
        [TestCase("Химерні пригоди Джо Джо / JoJo's Bizarre Adventure (серії 26 з 26) (2012-2013) BDRip 1080p Jap | sub Ukr", "JoJo's Bizarre Adventure (S01E01-26) (2012-2013) BDRip 1080p Jap | sub Ukr")]
        public void should_write_a_complete_torrent_as_a_range_not_as_a_bare_season(string title, string expected)
        {
            _titleParser.Parse(title, TvCategories, stripCyrillicLetters: true).Should().Be(expected);
        }

        [Test]
        public void should_take_the_season_of_a_progress_without_one_from_the_season_token()
        {
            _titleParser.Parse("Some Show (S2) (2025) WEB-DL 1080p Ukr/Jap (E5 of 12)", TvCategories, stripCyrillicLetters: true)
                .Should().Be("Some Show (S02E01-05) (2025) WEB-DL 1080p Ukr/Jap");
        }

        [Test]
        public void should_keep_a_single_episode_without_total_as_a_single_episode()
        {
            // "серія 10" without "з 12" is one episode, not a count of the episodes in the torrent.
            _titleParser.Parse("Назва (Сезон 3, серія 10) / Some Anime (Season 3) (2026) WEB-DL 1080p Ukr/Jap", TvCategories, stripCyrillicLetters: true)
                .Should().Be("Some Anime (S3E10) (2026) WEB-DL 1080p Ukr/Jap");
        }

        [TestCase("Some Anime (2026) WEB-DL 1080p Ukr/Jap (E1-10 of 12)")]
        [TestCase("Naruto Shippuuden (E221-230 of XX) (2007-2015) HDTV 720p Ukr/Jap")]
        public void should_keep_explicit_episode_ranges(string title)
        {
            _titleParser.Parse(title, TvCategories, stripCyrillicLetters: true).Should().Be(title);
        }

        [TestCase("Переродження: Життя з нуля в іншому світі / Re: Zero kara Hajimeru Isekai Seikatsu (ОВА, епізоди 2 з 2) (2018) BDRip 720р Ukr/Jpn", "Re: Zero kara Hajimeru Isekai Seikatsu ( E2 of 2) (2018) BDRip 720p Ukr/Jpn")]
        [TestCase("Том і Джеррі: Ексклюзив (серії 2 з 2) / Tom and Jerry Special Shorts (2021) WEB-DL 1080p Eng | sub Ukr", "Tom and Jerry Special Shorts (2021) WEB-DL 1080p Eng | sub Ukr (E2 of 2)")]
        public void should_not_put_an_assumed_season_on_specials(string title, string expected)
        {
            _titleParser.Parse(title, TvCategories, stripCyrillicLetters: true).Should().Be(expected);
        }

        [Test]
        public void should_leave_progress_without_a_year_alone()
        {
            // Without the year there is no telling where the series name ends, and Sonarr reads the bare "2019" as S20E19.
            _titleParser.Parse("Another World! 2019 HDTV 1080p Jap | Sub Ukr (E12 of 12)", TvCategories, stripCyrillicLetters: true)
                .Should().Be("Another World! 2019 HDTV 1080p Jap | Sub Ukr (E12 of 12)");
        }

        // Sonarr reads the language only after the season/episode token.
        [Test]
        public void should_move_the_range_of_the_cyrillic_half_in_front_of_the_languages()
        {
            _titleParser.Parse("Любовне зілля для коханого (Сезон 1, серії 1-9 з 12) / Doumo, Suki na Hito ni Horegusuri wo Irai sareta Majo desu (Season 1) (2026) WEBRip 1080p H.265 Ukr/Jap | Sub Ukr", TvCategories, stripCyrillicLetters: true)
                .Should().Be("Doumo, Suki na Hito ni Horegusuri wo Irai sareta Majo desu (S01E01-09) (2026) WEBRip 1080p H.265 Ukr/Jap | Sub Ukr");
        }

        [Test]
        public void should_keep_the_year_in_front_of_a_token_that_followed_it()
        {
            // Sonarr takes everything before the token as the series title: "Hunter x Hunter (1999)" is a library
            // series, "Hunter x Hunter" followed by the token and the year is not.
            _titleParser.Parse("Мисливець (серії 7 з 62) / Hunter x Hunter (1999) DVDRip-UPscale 1080p", TvCategories, stripCyrillicLetters: true)
                .Should().Be("Hunter x Hunter (1999) (S01E01-07) DVDRip-UPscale 1080p");
        }

        [Test]
        public void should_write_episode_ranges_with_two_digits()
        {
            // "(S1E1-8)" is read as the first episode only.
            _titleParser.Parse("The Beauty (S1) (2026) WEBRip 1080p H.265 Ukr/Eng | Sub Ukr/Eng (S1E1-9)", TvCategories, stripCyrillicLetters: true)
                .Should().Be("The Beauty (S01E01-09) (2026) WEBRip 1080p H.265 Ukr/Eng | Sub Ukr/Eng");
        }

        [Test]
        public void should_drop_the_dangling_plus_of_stripped_specials_from_a_range()
        {
            _titleParser.Parse("Macross Frontier (S1 + Specials) (2008) BDRip 1080p Ukr/Jap | sub Ukr (S01E01-03 + )", TvCategories, stripCyrillicLetters: true)
                .Should().Be("Macross Frontier (S1 + Specials) (2008) BDRip 1080p Ukr/Jap | sub Ukr (S01E01-03)");
        }

        [TestCase("Kusuriya no Hitorigoto (S1-3) (2023-2026) WEB-DL 1080p H.265 Ukr/Jap | Sub Ukr (S01E01-10)")]
        [TestCase("Ranma 1/2 (S1-2,3) (2024-2026) WEB-DL 1080p H.265 (S1-2, S03E10)")]
        [TestCase("Dr. Stone: Science Future (S4, Part 1) (2025) WEBRip 1080p Ukr/Jap | Sub Ukr (S4, 1)")]
        [TestCase("Some Show (S1) (2020) WEB-DL 1080p Ukr/Jap | Sub Ukr (S2)")]
        [TestCase("Some Show (S01E05) (2020) WEB-DL 1080p Ukr/Jap | Sub Ukr (S01E07-09)")]
        public void should_leave_titles_with_several_seasons_or_disagreeing_tokens_alone(string title)
        {
            _titleParser.Parse(title, TvCategories, stripCyrillicLetters: true).Should().Be(title);
        }

        [Test]
        public void should_not_change_a_title_that_is_already_in_place()
        {
            var title = "Doumo, Suki na Hito ni Horegusuri wo Irai sareta Majo desu. (2026) (S01E01-10) WEB-DL 1080p H.265 Ukr/Jap | sub Ukr";

            _titleParser.Parse(title, TvCategories, stripCyrillicLetters: true).Should().Be(title);
        }

        [Test]
        public void should_not_touch_titles_of_other_categories()
        {
            var title = "Some Show (2026) WEB-DL 1080p Ukr/Jap (E5 of 12)";

            _titleParser.Parse(title, new List<IndexerCategory> { NewznabStandardCategory.Movies }, stripCyrillicLetters: true).Should().Be(title);
        }
    }
}
