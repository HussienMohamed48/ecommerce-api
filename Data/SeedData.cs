using EcommerceApi.Models;
using EcommerceApi.Services;
using Microsoft.EntityFrameworkCore;

namespace EcommerceApi.Data;

/// <summary>Creates the demo catalogue and accounts the first time the database is empty.</summary>
public static class SeedData
{
    public const string DemoEmail = "demo@shop.test";
    public const string DemoPassword = "Demo1234!";
    public const string AdminEmail = "admin@shop.test";
    public const string AdminPassword = "Admin1234!";

    public static void EnsureSeeded(AppDbContext db)
    {
        if (db.Categories.Any())
        {
            return;
        }

        var hasher = new PasswordHasher();

        var admin = new User
        {
            FullName = "Store Admin",
            Email = AdminEmail,
            Role = Roles.Admin,
            PasswordHash = hasher.Hash(AdminPassword)
        };
        var demo = new User
        {
            FullName = "Nour Hassan",
            Email = DemoEmail,
            Role = Roles.Customer,
            PasswordHash = hasher.Hash(DemoPassword)
        };
        db.Users.AddRange(admin, demo);

        var audio = new Category { Name = "Audio", Slug = "audio", Description = "Headphones, earbuds and speakers." };
        var computing = new Category { Name = "Computing", Slug = "computing", Description = "Keyboards, mice and desk gear." };
        var home = new Category { Name = "Home", Slug = "home", Description = "Lighting, coffee and small appliances." };
        var mobile = new Category { Name = "Mobile", Slug = "mobile", Description = "Power banks, chargers and cases." };
        var fitness = new Category { Name = "Fitness", Slug = "fitness", Description = "Trackers and training gear." };
        var office = new Category { Name = "Office", Slug = "office", Description = "Bags, notebooks and desk accessories." };
        db.Categories.AddRange(audio, computing, home, mobile, fitness, office);
        db.SaveChanges();

        var products = new List<Product>
        {
            New("Aura Studio Headphones", "aura-studio-headphones", audio, 4299m, 18, "Over-ear wireless headphones with 40-hour battery, active noise cancelling and a replaceable headband."),
            New("Aura Buds Air", "aura-buds-air", audio, 1899m, 42, "Compact true wireless earbuds with a pocketable charging case and IPX5 water resistance."),
            New("Nile Bookshelf Speaker", "nile-bookshelf-speaker", audio, 3150m, 9, "Pair of two-way bookshelf speakers in walnut veneer, 60 W each, Bluetooth and line input."),
            New("Kite Podcast Microphone", "kite-podcast-microphone", audio, 2450m, 15, "USB-C condenser microphone with a mute pad, headphone monitoring and a desk stand."),

            New("Flatkey 65 Mechanical Keyboard", "flatkey-65-keyboard", computing, 2790m, 26, "65% hot-swappable keyboard, gasket mount, brown tactile switches, wired and Bluetooth."),
            New("Glide Ergonomic Mouse", "glide-ergonomic-mouse", computing, 1190m, 34, "Vertical wireless mouse with a 4000 dpi sensor and a rechargeable battery."),
            New("Lumen 27 4K Monitor", "lumen-27-4k-monitor", computing, 12400m, 6, "27-inch 4K IPS display with USB-C power delivery and a height-adjustable stand."),
            New("Stack Laptop Stand", "stack-laptop-stand", computing, 640m, 51, "Aluminium laptop riser with six height positions and a folding hinge."),
            New("Port 8-in-1 Hub", "port-8-in-1-hub", computing, 1350m, 22, "USB-C hub with HDMI 4K, two USB-A ports, SD reader and 100 W pass-through charging."),

            New("Ember Pour-Over Kettle", "ember-pour-over-kettle", home, 1680m, 17, "1 L gooseneck kettle with a variable temperature dial and a 60-minute hold."),
            New("Clay Ceramic Mug Set", "clay-ceramic-mug-set", home, 420m, 60, "Set of four stoneware mugs, 300 ml each, dishwasher and microwave safe."),
            New("Dawn Desk Lamp", "dawn-desk-lamp", home, 890m, 29, "Adjustable LED lamp with three colour temperatures and a USB charging port in the base."),
            New("Filter Coffee Grinder", "filter-coffee-grinder", home, 2150m, 11, "Burr grinder with 18 settings, from espresso to French press."),

            New("Volt 20K Power Bank", "volt-20k-power-bank", mobile, 1150m, 44, "20,000 mAh battery with 65 W USB-C output, enough to charge a laptop once."),
            New("Volt 65W GaN Charger", "volt-65w-gan-charger", mobile, 990m, 38, "Two USB-C ports and one USB-A in a charger the size of a matchbox."),
            New("Shield Phone Case", "shield-phone-case", mobile, 350m, 74, "Reinforced clear case with raised camera edges and a matte back."),
            New("Braided USB-C Cable 2m", "braided-usb-c-cable", mobile, 260m, 120, "240 W rated braided cable with a reinforced strain relief."),

            New("Pace Fitness Band", "pace-fitness-band", fitness, 1450m, 23, "Heart rate, sleep and step tracking with a two-week battery."),
            New("Grip Adjustable Dumbbell", "grip-adjustable-dumbbell", fitness, 3400m, 8, "Single dumbbell adjustable from 2 to 20 kg in 2 kg steps."),
            New("Flow Yoga Mat", "flow-yoga-mat", fitness, 520m, 40, "6 mm natural rubber mat with a non-slip top layer and a carry strap."),

            New("Carry 22L Daypack", "carry-22l-daypack", office, 1750m, 19, "Water-resistant commuter backpack with a padded 16-inch laptop sleeve."),
            New("Line A5 Notebook", "line-a5-notebook", office, 180m, 95, "192-page dot grid notebook, 100 gsm paper, lay-flat binding."),
            New("Desk Cable Tray", "desk-cable-tray", office, 310m, 33, "Powder-coated steel tray that clamps under the desk to hold cables and a power strip."),
            New("Slim Leather Wallet", "slim-leather-wallet", office, 750m, 27, "Vegetable-tanned leather card wallet with four slots and a cash pocket.")
        };

        db.Products.AddRange(products);
        db.SaveChanges();
    }

    private static Product New(string name, string slug, Category category, decimal price, int stock, string description) => new()
    {
        Name = name,
        Slug = slug,
        CategoryId = category.Id,
        Price = price,
        Stock = stock,
        Description = description,
        ImageUrl = $"https://picsum.photos/seed/{slug}/640/480"
    };
}
