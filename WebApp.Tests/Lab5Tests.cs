using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WebApp.Gravity.Data;
using WebApp.Services;

namespace WebApp.Tests;

public class Lab5Tests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public Lab5Tests(WebApplicationFactory<Program> factory) => _factory = factory;

    [Theory]
    [InlineData("/Gravity")]
    [InlineData("/Gravity/Books")]
    [InlineData("/Gravity/Authors")]
    [InlineData("/Gravity/Publishers")]
    [InlineData("/Gravity/BookLanguages")]
    [InlineData("/Gravity/BookLanguages/Create")]
    [InlineData("/Gravity/Books/Create")]
    public async Task GravityArea_Routes_ReturnOk(string url)
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Gravity_BookLanguagesCreate_HasNoIdField()
    {
        var client = _factory.CreateClient();
        var html = await client.GetStringAsync("/Gravity/BookLanguages/Create");

        Assert.DoesNotContain("name=\"LanguageId\"", html);
        Assert.Contains("name=\"LanguageCode\"", html);
        Assert.Contains("name=\"LanguageName\"", html);
    }

    [Fact]
    public async Task Gravity_BooksCreate_HasPolishMetadataLabels()
    {
        var client = _factory.CreateClient();
        var html = WebUtility.HtmlDecode(await client.GetStringAsync("/Gravity/Books/Create"));

        Assert.Contains("Tytuł", html);
        Assert.Contains("ISBN-13", html);
        Assert.Contains("Liczba stron", html);
        Assert.DoesNotContain("name=\"BookId\"", html);
        // Part E: SelectList shows language names (e.g. English), not raw IDs
        Assert.Contains("English", html);
    }

    [Fact]
    public async Task Gravity_BooksIndex_PaginatesAndSearches()
    {
        var client = _factory.CreateClient();

        var page1 = await client.GetStringAsync("/Gravity/Books?page=1");
        Assert.Contains("1 / 557", page1);

        var search = await client.GetStringAsync("/Gravity/Books?search=tolkien");
        Assert.Contains("Tolkien", search);
    }

    [Fact]
    public async Task Gravity_BookDetails_LoadsAuthorsAndOtherBooks()
    {
        int bookId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<GravityContext>();
            bookId = await db.Books
                .Where(b => b.Authors.Any(a => a.Books.Count > 1))
                .Select(b => b.BookId)
                .FirstAsync();
        }

        var client = _factory.CreateClient();
        var html = WebUtility.HtmlDecode(await client.GetStringAsync($"/Gravity/Books/Details/{bookId}"));

        Assert.Contains("Autorzy", html);
        Assert.Contains("Inne książki autora", html);
        Assert.Contains("Zamówienia", html);
    }

    [Fact]
    public async Task Gravity_AuthorsAndPublishers_PaginateSearchAndShowBookCounts()
    {
        var client = _factory.CreateClient();

        var authors = WebUtility.HtmlDecode(await client.GetStringAsync("/Gravity/Authors?search=tolkien"));
        Assert.Contains("Liczba książek", authors);
        Assert.Contains("Tolkien", authors);

        var publishers = WebUtility.HtmlDecode(await client.GetStringAsync("/Gravity/Publishers?search=harpercollins"));
        Assert.Contains("Liczba książek", publishers);
        Assert.Contains("HarperCollins", publishers, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Gravity_BookEdit_ShowsAssignedAuthorsWithUnlinkButton()
    {
        var client = _factory.CreateClient();
        var html = WebUtility.HtmlDecode(await client.GetStringAsync("/Gravity/Books/Edit/1"));

        Assert.Contains("Autorzy przypisani do książki", html);
        Assert.Contains("Odepnij", html);
    }

    [Fact]
    public async Task Gravity_Reports_ReturnsStatsAndBlocksSqlInjection()
    {
        var client = _factory.CreateClient();

        var html = WebUtility.HtmlDecode(await client.GetStringAsync("/Gravity/Reports?search=harpercollins&top=20"));
        Assert.Contains("HarperCollins", html, StringComparison.OrdinalIgnoreCase);

        var injectionHtml = WebUtility.HtmlDecode(
            await client.GetStringAsync("/Gravity/Reports?search=" + Uri.EscapeDataString("' OR 1=1 --")));
        Assert.Contains("Brak wyników.", injectionHtml);
    }

    [Fact]
    public async Task PublisherReportRepository_MergePublishers_CommitsAndRollsBackOnMissing()
    {
        var tempDb = Path.Combine(Path.GetTempPath(), $"gravity_test_{Guid.NewGuid():N}.db");
        try
        {
            var connStr = $"Data Source={tempDb};Pooling=False";
            await using (var conn = new SqliteConnection(connStr))
            {
                await conn.OpenAsync();
                await using var cmd = conn.CreateCommand();
                cmd.CommandText = """
                    CREATE TABLE publisher (publisher_id INTEGER PRIMARY KEY, publisher_name TEXT);
                    CREATE TABLE book (book_id INTEGER PRIMARY KEY, title TEXT, publisher_id INTEGER, publication_date TEXT, num_pages INTEGER);
                    INSERT INTO publisher VALUES (884, 'HarperCollins A'), (885, 'HarperCollins B');
                    INSERT INTO book VALUES (1, 'Book 1', 884, '2001-01-01', 200), (2, 'Book 2', 885, '2005-01-01', 300), (3, 'Book 3', 885, '2010-01-01', 400);
                    """;
                await cmd.ExecuteNonQueryAsync();
            }

            var repo = new PublisherReportRepository(connStr);

            // First merge: 885 -> 884 moves 2 books and deletes publisher 885
            int moved = await repo.MergePublishersAsync(885, 884);
            Assert.Equal(2, moved);

            // Second merge with same IDs: 885 no longer exists -> throws & rolls back
            await Assert.ThrowsAsync<InvalidOperationException>(() => repo.MergePublishersAsync(885, 884));

            var stats = await repo.GetStatsAsync("HarperCollins", 10);
            Assert.Single(stats);
            Assert.Equal(884, stats[0].Id);
            Assert.Equal(3, stats[0].BookCount);
        }
        finally
        {
            if (File.Exists(tempDb)) File.Delete(tempDb);
        }
    }
}
