using Spottarr.Services.Parsers;

namespace Spottarr.Tests;

internal sealed class ReleaseTitleParserTests
{
    [Test]
    public async Task ParsesValidReleaseTitleSingleLine()
    {
        const string description =
            "Show Show.Title.S09E40.DUTCH.1080p.WEB.h264-POSTER is a great show.";
        var result = ReleaseTitleParser.Parse(string.Empty, description);

        await Assert.That(result).IsEqualTo("Show.Title.S09E40.DUTCH.1080p.WEB.h264-POSTER");
    }

    [Test]
    public async Task ParsesValidReleaseTitleMultiLine()
    {
        const string description = """
            Show
            Show.Title.S09E40.DUTCH.1080p.WEB.h264-POSTER
            is a great show.
            """;
        var result = ReleaseTitleParser.Parse(string.Empty, description);

        await Assert.That(result).IsEqualTo("Show.Title.S09E40.DUTCH.1080p.WEB.h264-POSTER");
    }

    [Test]
    public async Task IgnoresUrlsInReleaseTitle()
    {
        const string description =
            "Visit www.spot-net.nl for more information about Show.Title.S09E40.DUTCH.1080p.WEB.h264-POSTER";
        var result = ReleaseTitleParser.Parse(string.Empty, description);

        await Assert.That(result).IsEqualTo("Show.Title.S09E40.DUTCH.1080p.WEB.h264-POSTER");
    }

    [Test]
    public async Task PrefersTitleOverDescription()
    {
        const string title = "Show.Title.S09E40.DUTCH.1080p.WEB.h264-POSTER";
        const string description = "Show.Title.S10E40.DUTCH.1080p.WEB.h264-POSTER";
        var result = ReleaseTitleParser.Parse(title, description);

        await Assert.That(result).IsEqualTo("Show.Title.S09E40.DUTCH.1080p.WEB.h264-POSTER");
    }

    [Test]
    [Arguments("Movie.2026.1080p.WEB-DL.DDP5.1.H.264-GP-M-NLsubs")]
    [Arguments("Movie.2026.1080p.BluRay.DD+5.1.x264-POSTER")]
    [Arguments("Movie.2026.2160p.UHD.BluRay.HDR10+.HEVC-POSTER")]
    [Arguments("Movie.2026.WEB-DL.1080p-GP-M-NLsubs-Retail")]
    [Arguments("Some-Movie.2026.1080p.WEB.H264-POSTER")]
    [Arguments("1-2-3.S07E02.720p.HDTV.x264-POSTER")]
    [Arguments("Show.S01E03.Don't.Look.1080p.WEB-DL.H.264-POSTER")]
    [Arguments("Show.(2026).S01E02.720p.WEBRip.x264-POSTER")]
    [Arguments("1917.2019.1080p.BluRay.x264-POSTER")]
    public async Task KeepsCompleteReleaseTitle(string title)
    {
        var result = ReleaseTitleParser.Parse(title, string.Empty);

        await Assert.That(result).IsEqualTo(title);
    }

    [Test]
    [Arguments(
        "Movie. Part.Three.2026.1080P-GP-M-NLsubs",
        "Movie.Part.Three.2026.1080P-GP-M-NLsubs"
    )]
    [Arguments(
        "Movie.2026.1080p.WEB.H264-POSTER.nzb (NL subs)",
        "Movie.2026.1080p.WEB.H264-POSTER"
    )]
    [Arguments("Movie.2026.1080p.WEB.H264-POSTER.mkv", "Movie.2026.1080p.WEB.H264-POSTER")]
    [Arguments("Sports : Race.2026.1080p.WEB.H264-POSTER", "Race.2026.1080p.WEB.H264-POSTER")]
    [Arguments("REPOST The.Movie.2026.1080p.WEB-DL-POSTER", "The.Movie.2026.1080p.WEB-DL-POSTER")]
    public async Task CleansReleaseTitle(string title, string expected)
    {
        var result = ReleaseTitleParser.Parse(title, string.Empty);

        await Assert.That(result).IsEqualTo(expected);
    }

    [Test]
    [Arguments("The Long Movie.2026.1080p.WEB-DL.H264-POSTER")]
    [Arguments("Movie (2026) 1080p.WEB-DL.AC3 x264")]
    [Arguments("Movie 2026 1080p BluRay DTS-HD MA 5.1-POSTER")]
    [Arguments("Movie.2026.WEB DL.H264-GP-M-NLsubs")]
    [Arguments("Show S01E02.Name.1080p.WEB-DL.H.264-POSTER")]
    [Arguments("Show.S01E01.1080p.WEB.H264-POSTER tm Show.S01E04.1080p.WEB.H264-POSTER")]
    public async Task IgnoresIncompleteReleaseTitleInTitle(string title)
    {
        var result = ReleaseTitleParser.Parse(title, string.Empty);

        await Assert.That(result).IsNull();
    }

    [Test]
    [Arguments("Movie (2026)", "Encoded with ffmpeg 9.1-full_build")]
    [Arguments("Movie (2026)", "Audio: 5.1-ch")]
    [Arguments("Movie (2026)", "1080p.BluRay.x264-POSTER")]
    [Arguments("Movie (2026)", "Posted in alt.binaries.blu-ray")]
    [Arguments("Movie (2026)", "Codec.............AC-3")]
    [Arguments("Show - Seizoen 11 afl 9, 10 en 11", "11.1080p.WEB-DL.H.264-POSTER")]
    public async Task IgnoresFragmentsInDescription(string title, string description)
    {
        var result = ReleaseTitleParser.Parse(title, description);

        await Assert.That(result).IsNull();
    }

    [Test]
    [Arguments("Show S02E13", "Show.S02E14.1080p.WEB.H264-POSTER")]
    [Arguments("Show S01E08", "Show.S10E08.1080p.WEB.H264-POSTER")]
    [Arguments("Show Seizoen 1", "Show.S02E07.1080p.WEB.H264-POSTER")]
    public async Task IgnoresOtherEpisodeInDescription(string title, string description)
    {
        var result = ReleaseTitleParser.Parse(title, description);

        await Assert.That(result).IsNull();
    }

    [Test]
    public async Task KeepsEpisodeWithinRangeOfTitle()
    {
        const string description = "Show.S22E13.1080p.WEB.H264-POSTER";
        var result = ReleaseTitleParser.Parse("Show S22E12 - S22E15", description);

        await Assert.That(result).IsEqualTo(description);
    }

    [Test]
    public async Task SkipsFragmentBeforeReleaseTitleInDescription()
    {
        const string description = """
            Audio 5.1-ch
            Movie.2026.1080p.WEB.H264-POSTER
            """;
        var result = ReleaseTitleParser.Parse("Movie (2026)", description);

        await Assert.That(result).IsEqualTo("Movie.2026.1080p.WEB.H264-POSTER");
    }

    [Test]
    public async Task FallsBackToDescriptionWhenTitleHasFragment()
    {
        const string description = "Movie.2026.1080p.WEB-DL.DDP5.1.H.264-POSTER";
        var result = ReleaseTitleParser.Parse("Movie (2026) 1080p.WEB-DL.AC3 x264", description);

        await Assert.That(result).IsEqualTo(description);
    }

    [Test]
    public async Task KeepsReleaseTitleWithoutAttributesThatMatchesTitle()
    {
        const string description = "Some.Game.Deluxe-POSTER";
        var result = ReleaseTitleParser.Parse("Some Game Deluxe", description);

        await Assert.That(result).IsEqualTo(description);
    }
}
