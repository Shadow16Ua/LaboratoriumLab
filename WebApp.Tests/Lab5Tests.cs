using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WebApp.Gravity.Data;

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
    }
}
