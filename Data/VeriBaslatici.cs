using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
namespace VeterinerKlinigi.Data;

// Uygulama açılırken rolleri ve admin hesabını oluşturur (zaten varsa dokunmaz)
public static class VeriBaslatici
{
    public static async Task CalistirAsync(IServiceProvider servisler)
    {
        using var scope = servisler.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await context.Database.MigrateAsync();
        var rolYoneticisi = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var kullaniciYoneticisi = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

        string[] roller = { "Admin", "Veteriner", "Uye" };
        foreach (var rol in roller)
        {
            if (!await rolYoneticisi.RoleExistsAsync(rol))
            {
                await rolYoneticisi.CreateAsync(new IdentityRole(rol));
            }
        }

        const string adminEmail = "b241200302@sakarya.edu.tr";
        var admin = await kullaniciYoneticisi.FindByEmailAsync(adminEmail);
        if (admin == null)
        {
            admin = new IdentityUser { UserName = adminEmail, Email = adminEmail, EmailConfirmed = true };
            await kullaniciYoneticisi.CreateAsync(admin, "sau");
            await kullaniciYoneticisi.AddToRoleAsync(admin, "Admin");
        }
    }
}
