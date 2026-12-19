using LibrarieOnline.Data;
using LibrarieOnline.Repositories;
using LibrarieOnline.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ApplicationUser = LibrarieOnline.Models.ApplicationUser;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Identity cu ApplicationUser.
// Nu solicitam confirmarea adresei de email.
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
})
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

// Repository Pattern
builder.Services.AddScoped<IBookRepository, BookRepository>();
builder.Services.AddScoped<IAuthorRepository, AuthorRepository>();
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<IPublisherRepository, PublisherRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();

// Services
builder.Services.AddScoped<IBookService, BookService>();
builder.Services.AddScoped<IAuthorService, AuthorService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IPublisherService, PublisherService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IAuthService, AuthService>();

// Serviciul pentru evaluarile cartilor.
builder.Services.AddScoped<BookRatingService>();

// Serviciul pentru calcularea popularitatii cartilor.
builder.Services.AddScoped<BookPopularityService>();

// Serviciul pentru recomandari personalizate.
builder.Services.AddScoped<PersonalizedRecommendationService>();

// Serviciul pentru gestionarea si calcularea reducerilor.
builder.Services.AddScoped<DiscountService>();

// Serviciul pentru incarcarea si procesarea copertilor.
builder.Services.AddScoped<BookCoverService>();

// Pornirea automata a serverului Python AI.
builder.Services.AddHostedService<PythonAIHostedService>();

// Pornirea automata a serverului Ollama.
builder.Services.AddHostedService<OllamaHostedService>();

// Pornirea automata a serviciului audio Piper TTS.
builder.Services.AddHostedService<PiperTTSHostedService>();
builder.Services.AddHostedService<WhisperSTTHostedService>();

// Client HTTP pentru comunicarea cu serviciul AI Python.
builder.Services.AddHttpClient("LibrarieOnlineAI", client =>
{
    client.BaseAddress = new Uri("http://127.0.0.1:8000/");
    client.Timeout = TimeSpan.FromMinutes(2);
});

// Client HTTP pentru comunicarea cu serverul Ollama.
builder.Services.AddHttpClient("Ollama", client =>
{
    client.BaseAddress = new Uri("http://127.0.0.1:11434/");
    client.Timeout = TimeSpan.FromMinutes(2);
});

// Client HTTP pentru serviciul de accesibilitate audio.
builder.Services.AddHttpClient("LibrarieOnlineTTS", client =>
{
    client.BaseAddress = new Uri("http://127.0.0.1:8001/");
    client.Timeout = TimeSpan.FromSeconds(30);
});

// Client HTTP pentru serviciul de recunoastere vocala Whisper.
builder.Services.AddHttpClient("LibrarieOnlineSTT", client =>
{
    client.BaseAddress = new Uri("http://127.0.0.1:8002/");
    client.Timeout = TimeSpan.FromMinutes(2);
});

// Serviciul AI pentru cautare semantica.
builder.Services.AddScoped<SemanticSearchService>();

// Serviciul AI conversational.
builder.Services.AddScoped<OllamaService>();

builder.Services.AddDistributedMemoryCache();

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(2);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// Permite afisarea fisierelor statice, inclusiv
// a copertilor incarcate in timpul rularii aplicatiei.
app.UseStaticFiles();

app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages();

// Configurarea rolurilor utilizatorilor.
using (var scope = app.Services.CreateScope())
{
    var roleManager =
        scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

    var userManager =
        scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

    string[] roles = { "Admin", "User" };

    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            var roleResult =
                await roleManager.CreateAsync(new IdentityRole(role));

            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Nu s-au putut crea rolul: " + role);
            }
        }
    }

    // Identificam administratorul dupa ID-ul unic al contului.
    string? personalAdminUserId =
        app.Configuration["PersonalAdminUserId"];

    if (string.IsNullOrWhiteSpace(personalAdminUserId))
    {
        throw new InvalidOperationException(
            "PersonalAdminUserId nu este configurat in appsettings.json.");
    }

    var personalAdmin =
        await userManager.FindByIdAsync(personalAdminUserId);

    if (personalAdmin == null)
    {
        throw new InvalidOperationException(
            "Contul administratorului nu exista in baza de date.");
    }

    // Verificam toate conturile existente.
    var users = await userManager.Users.ToListAsync();

    foreach (var user in users)
    {
        bool isPersonalAdmin = user.Id == personalAdmin.Id;

        string assignedRole = isPersonalAdmin ? "Admin" : "User";

        var currentRoles = await userManager.GetRolesAsync(user);

        // Eliminam doar rolurile care nu sunt corecte.
        var rolesToRemove = currentRoles
            .Where(role => role != assignedRole)
            .ToList();

        if (rolesToRemove.Count > 0)
        {
            var removeResult =
                await userManager.RemoveFromRolesAsync(user, rolesToRemove);

            if (!removeResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Nu s-au putut actualiza rolurile contului: " + user.Email);
            }
        }

        // Adaugam rolul corect numai daca lipseste.
        if (!await userManager.IsInRoleAsync(user, assignedRole))
        {
            var addResult =
                await userManager.AddToRoleAsync(user, assignedRole);

            if (!addResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Nu s-a putut atribui rolul pentru: " + user.Email);
            }
        }
    }
}

app.Run();