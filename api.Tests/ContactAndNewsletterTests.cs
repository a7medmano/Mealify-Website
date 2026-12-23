using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Mealify.Api.Data;
using Xunit;

namespace Mealify.Api.Tests;

/// <summary>
/// The two endpoints that write to the database. Each test names the failure it would catch: a form
/// that answers 201 without storing anything, a row that stores something other than what was sent,
/// a validation rule that is not enforced on the server, and a duplicate that becomes a second row.
/// </summary>
public sealed class ContactAndNewsletterTests : IDisposable
{
    private readonly ApiFactory _factory = new();
    private readonly HttpClient _client;

    /// <summary>Starts a host with its own empty database.</summary>
    public ContactAndNewsletterTests() => _client = _factory.CreateClient();

    /// <inheritdoc />
    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    /// <summary>Protects the contact form's whole purpose: the message lands, with the fields that were sent.</summary>
    [Fact]
    public async Task A_contact_message_is_stored_with_the_fields_that_were_sent()
    {
        var answer = await _client.PostAsJsonAsync("/api/contact", new
        {
            name = "Test Person",
            email = "Person@Example.com",
            subject = "Booking a table",
            message = "A table for four on Friday, please."
        });

        Assert.Equal(HttpStatusCode.Created, answer.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var stored = await db.Messages.SingleAsync();

        Assert.Equal("Test Person", stored.Name);
        Assert.Equal("person@example.com", stored.Email);
        Assert.Equal("Booking a table", stored.Subject);
        Assert.Equal("A table for four on Friday, please.", stored.Body);
    }

    /// <summary>
    /// Protects against stored markup becoming a live script for whoever reads the messages: the text
    /// is stored as text and the API answers, rather than choking on it or mangling the request.
    /// </summary>
    [Fact]
    public async Task A_message_carrying_markup_is_stored_as_text_and_answered()
    {
        const string hostile = "<script>alert('x')</script> '; DROP TABLE Messages;--";
        var answer = await _client.PostAsJsonAsync("/api/contact", new
        {
            name = "Test Person",
            email = "hostile@example.com",
            subject = "Hello",
            message = hostile
        });

        Assert.Equal(HttpStatusCode.Created, answer.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var stored = await db.Messages.SingleAsync();

        Assert.Equal(hostile, stored.Body);
        Assert.Equal(1, await db.Messages.CountAsync());
    }

    /// <summary>Protects the server-side rules: an empty form is refused with per-field errors.</summary>
    [Fact]
    public async Task An_empty_contact_form_is_refused_with_field_errors()
    {
        var answer = await _client.PostAsJsonAsync("/api/contact", new { name = "", email = "", subject = "", message = "" });

        Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode);
        var body = await answer.Content.ReadAsStringAsync();
        Assert.Contains("errors", body);
        Assert.Contains("email", body);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(0, await db.Messages.CountAsync());
    }

    /// <summary>Protects the address rule: a bad address never reaches the table.</summary>
    [Theory]
    [InlineData("not-an-email")]
    [InlineData("a@b")]
    [InlineData("two@@example.com")]
    [InlineData("with space@example.com")]
    public async Task A_bad_address_is_refused(string email)
    {
        var answer = await _client.PostAsJsonAsync("/api/contact", new
        {
            name = "Test Person",
            email,
            subject = "Hello",
            message = "Body"
        });

        Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode);
    }

    /// <summary>Protects the newsletter's one-row-per-address promise.</summary>
    [Fact]
    public async Task Subscribing_twice_keeps_one_row_and_says_so()
    {
        var first = await _client.PostAsJsonAsync("/api/newsletter", new { email = "news@example.com" });
        var second = await _client.PostAsJsonAsync("/api/newsletter", new { email = "NEWS@example.com" });

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Contains("alreadySubscribed", await second.Content.ReadAsStringAsync());

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(1, await db.Subscribers.CountAsync());
    }

    /// <summary>Protects the menu read the page depends on, and the 404 for a slug that is not there.</summary>
    [Fact]
    public async Task The_menu_answers_and_an_unknown_slug_is_a_404()
    {
        var menu = await _client.GetAsync("/api/menu");
        Assert.Equal(HttpStatusCode.OK, menu.StatusCode);

        var missing = await _client.GetAsync("/api/menu/no-such-dish");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    /// <summary>
    /// Protects the security headers: they are set on the response, not merely configured somewhere.
    /// If the middleware were dropped or ordered wrongly, this test fails.
    /// </summary>
    [Fact]
    public async Task Every_response_carries_the_security_headers()
    {
        var answer = await _client.GetAsync("/api/menu");

        Assert.Equal("nosniff", answer.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", answer.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("no-referrer", answer.Headers.GetValues("Referrer-Policy").Single());
    }

    /// <summary>
    /// Protects CORS: the configured origin is allowed and any other origin gets no allow header.
    /// A wildcard would pass the first half of this test and fail the second.
    /// </summary>
    [Fact]
    public async Task Cors_allows_the_site_and_refuses_every_other_origin()
    {
        using var allowed = new HttpRequestMessage(HttpMethod.Get, "/api/menu");
        allowed.Headers.Add("Origin", "https://mealify-ng.onrender.com");
        var allowedAnswer = await _client.SendAsync(allowed);
        Assert.Equal("https://mealify-ng.onrender.com", allowedAnswer.Headers.GetValues("Access-Control-Allow-Origin").Single());

        using var stranger = new HttpRequestMessage(HttpMethod.Get, "/api/menu");
        stranger.Headers.Add("Origin", "https://evil.example");
        var strangerAnswer = await _client.SendAsync(stranger);
        Assert.False(strangerAnswer.Headers.Contains("Access-Control-Allow-Origin"));
    }

    /// <summary>Protects the health contract: it names the storage, so a blind 200 would be caught.</summary>
    [Fact]
    public async Task Health_reports_its_storage()
    {
        var answer = await _client.GetAsync("/api/health");
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);

        using var doc = JsonDocument.Parse(await answer.Content.ReadAsStringAsync());
        Assert.True(doc.RootElement.TryGetProperty("storage", out _));
    }

    /// <summary>
    /// Protects the table from a script filling it: the write policy is ten in ten minutes per
    /// address, so the eleventh is refused with 429 and the refused request stores nothing. The two
    /// write endpoints share one bucket, which is why the count below is the whole table.
    /// </summary>
    [Fact]
    public async Task The_eleventh_write_in_ten_minutes_is_refused_and_stores_nothing()
    {
        for (var i = 0; i < 10; i++)
        {
            var created = await _client.PostAsJsonAsync("/api/contact", new
            {
                name = $"Person {i}",
                email = $"person{i}@example.com",
                subject = "A table",
                message = "A table for two on Saturday, please."
            });
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        }

        var refused = await _client.PostAsJsonAsync("/api/contact", new
        {
            name = "Eleventh Person",
            email = "eleventh@example.com",
            subject = "A table",
            message = "One more, from a script."
        });

        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.True(refused.Headers.Contains("Retry-After"));

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(10, await db.Messages.CountAsync());
        Assert.DoesNotContain(await db.Messages.Select(m => m.Email).ToListAsync(),
            email => email == "eleventh@example.com");
    }

    /// <summary>
    /// Protects visitors from each other: the write limit is per caller, not one bucket for everyone.
    /// Keyed on the socket address, which is the edge proxy in production, one person's ten writes
    /// refused everybody else for ten minutes.
    /// </summary>
    [Fact]
    public async Task One_caller_exhausting_the_limit_does_not_refuse_another()
    {
        for (var i = 0; i < 10; i++)
        {
            var created = await PostAs("198.51.100.1", $"first{i}@example.com");
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        }

        var refused = await PostAs("198.51.100.1", "eleventh@example.com");
        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);

        var someoneElse = await PostAs("198.51.100.2", "another@example.com");
        Assert.Equal(HttpStatusCode.Created, someoneElse.StatusCode);
    }

    /// <summary>Sends one contact message as a particular visitor, by the header the edge sets.</summary>
    private Task<HttpResponseMessage> PostAs(string caller, string email)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/contact")
        {
            Content = JsonContent.Create(new
            {
                name = "Test Person",
                email,
                subject = "A table",
                message = "A table for two on Saturday, please."
            })
        };
        request.Headers.Add("CF-Connecting-IP", caller);
        return _client.SendAsync(request);
    }
}
