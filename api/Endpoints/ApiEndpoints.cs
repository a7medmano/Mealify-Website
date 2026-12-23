using Mealify.Api.Data;
using Mealify.Api.Infrastructure;
using Mealify.Api.Models;
using Mealify.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace Mealify.Api.Endpoints;

public record ContactRequest(string? Name, string? Email, string? Subject, string? Message);
public record NewsletterRequest(string? Email);

public static class ApiEndpoints
{
    public static IEndpointRouteBuilder MapApiEndpoints(this IEndpointRouteBuilder app)
    {
        var menu = app.MapGroup("/api/menu").WithTags("Menu");

        menu.MapGet("/", async (AppDbContext db, CancellationToken ct) =>
        {
            var items = await db.MenuItems.AsNoTracking()
                .OrderBy(m => m.Id)
                .Select(m => new { slug = m.Slug, name = m.Name, description = m.Description, imageUrl = m.ImageUrl, category = m.Category })
                .ToListAsync(ct);
            return Results.Ok(new { count = items.Count, items });
        }).WithSummary("The dishes the gallery shows");

        menu.MapGet("/{slug}", async (string slug, AppDbContext db, CancellationToken ct) =>
        {
            var item = await db.MenuItems.AsNoTracking().FirstOrDefaultAsync(m => m.Slug == slug, ct);
            if (item is null)
                return Results.Problem(title: "Not found", detail: $"No dish with the slug '{slug}'.",
                    statusCode: StatusCodes.Status404NotFound);
            return Results.Ok(new { slug = item.Slug, name = item.Name, description = item.Description, imageUrl = item.ImageUrl, category = item.Category });
        }).WithSummary("One dish");

        app.MapPost("/api/contact", async (ContactRequest body, AppDbContext db, HttpContext ctx) =>
        {
            var errors = InputValidation.CheckContact(body.Name, body.Email, body.Subject, body.Message);
            if (errors.Count > 0)
            {
                await ErrorHandling.WriteProblem(ctx, StatusCodes.Status400BadRequest, "Bad request",
                    "The form has fields that need fixing.", errors);
                return Results.Empty;
            }

            var message = new Message
            {
                Name = body.Name!.Trim(),
                Email = InputValidation.NormaliseEmail(body.Email!),
                Subject = body.Subject!.Trim(),
                Body = body.Message!.Trim(),
                RemoteAddress = ctx.Connection.RemoteIpAddress?.ToString()
            };
            db.Messages.Add(message);
            await db.SaveChangesAsync();
            return Results.Created($"/api/contact/{message.Id}", new { id = message.Id, createdAt = message.CreatedAt });
        })
        .RequireRateLimiting("write")
        .WithSummary("Send a message from the contact form")
        .WithDescription("The message is stored, not thrown away. Every field is checked here as well as in the page.");

        app.MapPost("/api/newsletter", async (NewsletterRequest body, AppDbContext db, HttpContext ctx) =>
        {
            var emailError = InputValidation.CheckEmail(body.Email);
            if (emailError is not null)
            {
                await ErrorHandling.WriteProblem(ctx, StatusCodes.Status400BadRequest, "Bad request",
                    emailError, new Dictionary<string, string> { ["email"] = emailError });
                return Results.Empty;
            }

            var email = InputValidation.NormaliseEmail(body.Email!);
            var existing = await db.Subscribers.FirstOrDefaultAsync(s => s.Email == email);
            if (existing is not null)
                return Results.Ok(new { id = existing.Id, email = existing.Email, alreadySubscribed = true });

            var subscriber = new Subscriber { Email = email };
            db.Subscribers.Add(subscriber);
            try
            {
                await db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Two submissions at once: the unique index decides, and the answer is still "you are on the list".
                var winner = await db.Subscribers.AsNoTracking().FirstAsync(s => s.Email == email);
                return Results.Ok(new { id = winner.Id, email = winner.Email, alreadySubscribed = true });
            }
            return Results.Created($"/api/newsletter/{subscriber.Id}", new { id = subscriber.Id, email = subscriber.Email, alreadySubscribed = false });
        })
        .RequireRateLimiting("write")
        .WithSummary("Subscribe to the newsletter")
        .WithDescription("One row per address: submitting twice answers 'already subscribed' instead of adding a second row.");

        return app;
    }
}
