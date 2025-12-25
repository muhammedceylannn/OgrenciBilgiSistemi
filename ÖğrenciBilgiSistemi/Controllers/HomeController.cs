using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ÖğrenciBilgiSistemi.Models;

[Authorize] // Sadece giriş yapmış kişiler görebilir
public class HomeController : Controller
{
    private readonly UserManager<AppUser> _userManager;

    public HomeController(UserManager<AppUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        // Kullanıcı bilgisini alıp View'a gönderelim, belki adını kullanırız
        var user = await _userManager.FindByNameAsync(User.Identity.Name);
        return View(user);
    }

    // Bu boş Action'lar şimdilik dursun, butonlar bunlara gidecek
    
    public IActionResult TeacherDashboard() => View();
    public IActionResult StudentDashboard() => View();
}