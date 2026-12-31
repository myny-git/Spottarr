using Spottarr.Configuration.Options;
using Spottarr.Services.Parsers;

namespace Spottarr.Tests;

internal sealed class QueryExclusionParserTests
{
    [Test]
    public async Task ReplacesExclusionsSqlite()
    {
        const string query =
            "--exclude1 include these keywords --exclude2  --exclude3 another keyword";
        var result = QueryExclusionParser.Parse(query, DatabaseProvider.Sqlite);
        await Assert
            .That(result)
            .IsEqualTo(
                "\"include\" \"these\" \"keywords\" \"another\" \"keyword\" NOT \"exclude1\" NOT \"exclude2\" NOT \"exclude3\""
            );
    }

    [Test]
    public async Task ReplacesExclusionsPostgreSql()
    {
        const string query =
            "--exclude1 include these keywords --exclude2  --exclude3 another keyword";
        var result = QueryExclusionParser.Parse(query, DatabaseProvider.Postgres);
        await Assert
            .That(result)
            .IsEqualTo(
                "include & these & keywords & another & keyword & !exclude1 & !exclude2 & !exclude3"
            );
    }

    [Test]
    public async Task SplitsWordsOnPunctuationSqlite()
    {
        const string query = "Gooische.Vrouwen h264-TRIPEL";
        var result = QueryExclusionParser.Parse(query, DatabaseProvider.Sqlite);
        await Assert.That(result).IsEqualTo("\"Gooische\" \"Vrouwen\" \"h264\" \"TRIPEL\"");
    }

    [Test]
    public async Task SplitsWordsOnPunctuationPostgreSql()
    {
        const string query = "Gooische.Vrouwen h264-TRIPEL";
        var result = QueryExclusionParser.Parse(query, DatabaseProvider.Postgres);
        await Assert.That(result).IsEqualTo("Gooische & Vrouwen & h264 & TRIPEL");
    }

    [Test]
    public async Task ExcludesEveryTermOfAnExcludedWordSqlite()
    {
        const string query = "show --h264-TRIPEL";
        var result = QueryExclusionParser.Parse(query, DatabaseProvider.Sqlite);
        await Assert.That(result).IsEqualTo("\"show\" NOT \"h264\" NOT \"TRIPEL\"");
    }

    [Test]
    public async Task ExcludesEveryTermOfAnExcludedWordPostgreSql()
    {
        const string query = "show --h264-TRIPEL";
        var result = QueryExclusionParser.Parse(query, DatabaseProvider.Postgres);
        await Assert.That(result).IsEqualTo("show & !h264 & !TRIPEL");
    }

    [Test]
    public async Task QuotesSqliteSearchOperators()
    {
        const string query = "Ready.Or.Not.2019";
        var result = QueryExclusionParser.Parse(query, DatabaseProvider.Sqlite);
        await Assert.That(result).IsEqualTo("\"Ready\" \"Or\" \"Not\" \"2019\"");
    }

    [Test]
    public async Task OnlyTreatsLeadingDashesAsExclusion()
    {
        const string query = "keyword --excluded other--word";
        var result = QueryExclusionParser.Parse(query, DatabaseProvider.Postgres);
        await Assert.That(result).IsEqualTo("keyword & other & word & !excluded");
    }

    [Test]
    [Arguments("Salt and Pepper 2020", "\"Salt\" \"Pepper\" \"2020\"")]
    [Arguments("Salt.And.Pepper", "\"Salt\" \"Pepper\"")]
    [Arguments("Salt & Pepper", "\"Salt\" \"Pepper\"")]
    [Arguments("\"Salt and Pepper\"", "\"Salt\" \"Pepper\"")]
    [Arguments("Sand Anderson", "\"Sand\" \"Anderson\"")]
    [Arguments("Salt --and", "\"Salt\" NOT \"and\"")]
    [Arguments("and", "\"and\"")]
    [Arguments("and --Salt", "\"and\" NOT \"Salt\"")]
    public async Task DoesNotRequireConjunctionSqlite(string query, string expected)
    {
        var result = QueryExclusionParser.Parse(query, DatabaseProvider.Sqlite);
        await Assert.That(result).IsEqualTo(expected);
    }

    [Test]
    public async Task DoesNotRequireConjunctionPostgreSql()
    {
        const string query = "Salt and Pepper --sugar";
        var result = QueryExclusionParser.Parse(query, DatabaseProvider.Postgres);
        await Assert.That(result).IsEqualTo("Salt & Pepper & !sugar");
    }
}
