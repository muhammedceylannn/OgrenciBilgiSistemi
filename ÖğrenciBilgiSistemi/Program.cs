using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ÖðrenciBilgiSistemi.Data;
using ÖðrenciBilgiSistemi.Models;

var builder = WebApplication.CreateBuilder(args);

// 1. Veritabaný Baðlantýsý
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// 2. Identity (Giriþ/Rol) Ayarlarý
builder.Services.AddIdentity<AppUser, IdentityRole>(options => {
    // Þifre kurallarýný esnetiyoruz ki "31206" gibi kýsa þifreleri kabul etsin
    options.Password.RequireDigit = false;
    options.Password.RequiredLength = 3;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
})
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();


builder.Services.AddScoped<IPasswordHasher<AppUser>, PlainTextPasswordHasher>();
// --------------------------------------------------

builder.Services.AddControllersWithViews();

var app = builder.Build();

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// 3. Yetkilendirme Sýrasý
app.UseAuthentication();
app.UseAuthorization();

// 4. Varsayýlan Rota
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}");


// --- AZURE ÝÇÝN OTOMATÝK VERÝTABANI OLUÞTURMA KODU ---
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        // "AppDbContext" yerine senin context adýn neyse onu yaz!
        var context = services.GetRequiredService<AppDbContext>();

        // Bu komut veritabaný yoksa oluþturur, varsa günceller.
        context.Database.Migrate();
    }
    catch (Exception ex)
    {
        // Hata olursa loglayalým ama siteyi çökertmeyelim
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Veritabaný oluþturulurken hata çýktý.");
    }
}
// -------------------------------------------------------

app.Run(); // Bu satýr zaten var, kodlarý bunun üstüne ekle.
app.Run();


public class PlainTextPasswordHasher : IPasswordHasher<AppUser>
{
    // Þifreyi veritabanýna kaydederken HASHLEME YAPMA, olduðu gibi yaz
    public string HashPassword(AppUser user, string password) => password;

    // Giriþ yaparken veritabanýndaki yazý ile kutuya yazýlaný direkt karþýlaþtýr
    public PasswordVerificationResult VerifyHashedPassword(AppUser user, string hashedPassword, string providedPassword)
    {
        return hashedPassword == providedPassword
            ? PasswordVerificationResult.Success
            : PasswordVerificationResult.Failed;
    }
}