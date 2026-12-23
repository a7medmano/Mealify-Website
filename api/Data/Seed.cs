using Mealify.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Mealify.Api.Data;

/// <summary>
/// The dishes the page already shows in its gallery. Names, descriptions and images are taken from
/// the page itself; nothing here is invented.
/// </summary>
public static class Seed
{
    public static readonly MenuItem[] Dishes =
    [
        new() { Slug = "hawaiian-pizza", Name = "Pizza", Description = "Hawaiian pizza with ham and pineapple", ImageUrl = "image/meal-1.jpg", Category = "Pizza" },
        new() { Slug = "bison-burger", Name = "Burger", Description = "Grass fed bison hamburger with chips & beer", ImageUrl = "image/meal-3.jpg", Category = "Burger" },
        new() { Slug = "levitation-pizza", Name = "Levitation pizza", Description = "Levitation pizza on black background", ImageUrl = "image/meal-4.jpg", Category = "Pizza" },
        new() { Slug = "frittata", Name = "Frittata", Description = "Frittata or potato pie in a ceramic plate", ImageUrl = "image/meal-7.jpg", Category = "Plate" },
        new() { Slug = "beef-steaks", Name = "Beef steaks", Description = "Tasty beef steaks flying above cast iron grate with fire flames", ImageUrl = "image/meal-2.jpg", Category = "Grill" },
        new() { Slug = "crispy-fried-chicken", Name = "Crispy Fried Chicken", Description = "Crispy fried chicken, golden and hot from the fryer", ImageUrl = "image/meal-5.jpg", Category = "Chicken" },
        new() { Slug = "lyulya-kebab", Name = "Lyulya kebab", Description = "Lyulya kebab, grilled and served with flatbread", ImageUrl = "image/meal-6.jpg", Category = "Grill" }
    ];

    public static async Task InitialiseAsync(AppDbContext db, ILogger logger)
    {
        if (await db.MenuItems.AnyAsync()) return;
        db.MenuItems.AddRange(Dishes.Select(d => new MenuItem
        {
            Slug = d.Slug,
            Name = d.Name,
            Description = d.Description,
            ImageUrl = d.ImageUrl,
            Category = d.Category
        }));
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} dishes", Dishes.Length);
    }
}
