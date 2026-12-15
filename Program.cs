using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Services;

// Türkçe tarih ve sayı formatı (ondalık ayırıcı virgül: 750,50)
var turkce = new CultureInfo("tr-TR");
CultureInfo.DefaultThreadCurrentCulture = turkce;
CultureInfo.DefaultThreadCurrentUICulture = turkce;

var builder = WebApplication.CreateBuilder(args);

// ---------- Servisler ----------

// Veritabanı (SQLite)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Identity + roller (admin şifresi "sau" olabilsin diye şifre kuralları gevşetildi)
builder.Services.AddDefaultIdentity<IdentityUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.Password.RequiredLength = 3;
        options.Password.RequireDigit = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireNonAlphanumeric = false;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

// Token ile giriş (MCP istemcisi için): /api/token adresinden alınan anahtarla kimlik doğrulama
builder.Services.AddAuthentication().AddBearerToken(IdentityConstants.BearerScheme);

// Giriş ve yetkisiz erişim için kendi sayfalarımız kullanılsın
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.AccessDeniedPath = "/Hesap/ErisimEngellendi";

    // API isteklerinde sayfaya yönlendirmek yerine 401 (giriş yok) / 403 (yetki yok) döner
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

// İş kuralları servisleri (her istek için yeni bir nesne)
builder.Services.AddScoped<RandevuServisi>();
builder.Services.AddScoped<AsiServisi>();

// MVC + API; JSON çıktısında Türkçe karakterler olduğu gibi yazılsın
builder.Services.AddControllersWithViews()
    .AddJsonOptions(options => options.JsonSerializerOptions.Encoder = JavaScriptEncoder.Create(UnicodeRanges.All));

// MCP sunucusu: Mcp/KlinikMcpAraclari.cs içindeki araçlar, HTTP üzerinden (her istek bağımsız)
builder.Services.AddHttpContextAccessor();
builder.Services.AddMcpServer()
    .WithHttpTransport(options => options.Stateless = true)
    .WithToolsFromAssembly();

var app = builder.Build();

// Veritabanını güncelle, rolleri ve admin hesabını oluştur (yoksa)
await VeriBaslatici.CalistirAsync(app.Services);

// ---------- Middleware ----------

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
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

// MCP ucu: /mcp — sadece token ile giriş yapmış üyeler kullanabilir
app.MapMcp("/mcp").RequireAuthorization(new AuthorizeAttribute
{
    AuthenticationSchemes = IdentityConstants.BearerScheme,
    Roles = "Uye"
});

app.Run();
