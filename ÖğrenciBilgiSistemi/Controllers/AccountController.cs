    using Microsoft.AspNetCore.Identity;
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.EntityFrameworkCore;
    using ÖğrenciBilgiSistemi.Data;
    using ÖğrenciBilgiSistemi.Models;

    using System;
    using System.Linq;
    using System.Threading.Tasks;

    namespace ÖğrenciBilgiSistemi.Controllers 
    {
        public class AccountController : Controller
        {
            private readonly SignInManager<AppUser> _signInManager;
            private readonly UserManager<AppUser> _userManager;
            private readonly RoleManager<IdentityRole> _roleManager;
            private readonly AppDbContext _context;

            public AccountController(SignInManager<AppUser> signInManager, UserManager<AppUser> userManager, RoleManager<IdentityRole> roleManager, AppDbContext context)
            {
                _signInManager = signInManager;
                _userManager = userManager;
                _roleManager = roleManager;
                _context = context;
            }
       

            public IActionResult Login()
            {
                return View();
            }
            [HttpPost]
            // 1. AŞAMA: Kullanıcı kimliğini doğrula
            [HttpPost]
            public IActionResult KimlikDogrula(string no, string email)
            {
                var user = _userManager.Users.FirstOrDefault(x => x.OgrenciNo == no && x.Email == email);

                if (user != null)
                {
                    // Kullanıcı bulundu! 
                    // Öğrenci numarasını diğer sayfaya güvenli şekilde gönderiyoruz
                    ViewBag.OgrenciNo = user.OgrenciNo;

                    // Yeni şifre belirleme sayfasına gönder
                    return View("SifreSifirla");
                }
                else
                {
                    ViewBag.Hata = "HATA: Öğrenci numarası veya E-Posta yanlış!";
                    return View("SifremiUnuttum");
                }
            }

            // 2. AŞAMA: Yeni şifreyi veritabanına kaydet
            [HttpPost]
            public async Task<IActionResult> SifreGuncelleSon(string ogrNo, string yeniSifre, string yeniSifreTekrar)
            {
                if (yeniSifre != yeniSifreTekrar)
                {
                    ViewBag.Hata = "Şifreler uyuşmuyor, tekrar dene.";
                    ViewBag.OgrenciNo = ogrNo; // Numarayı kaybetmemek için geri gönder
                    return View("SifreSifirla");
                }

                var user = _userManager.Users.FirstOrDefault(x => x.OgrenciNo == ogrNo);

                if (user != null)
                {
                    // Şifreyi güncelle 
                    user.PasswordHash = yeniSifre;

                    // Veritabanına kaydet
                    await _userManager.UpdateAsync(user);

                    // Giriş ekranına başarı mesajıyla gönder
                    TempData["Mesaj"] = "Şifreniz başarıyla değiştirildi! Yeni şifrenizle giriş yapabilirsiniz.";
                    return RedirectToAction("Login");
                }

                return RedirectToAction("Login");
            }

            [HttpPost]
            public async Task<IActionResult> Login(string username, string password)
            {
                AppUser user = null;

                if (long.TryParse(username, out long ogrenciNo))
                {
                    user = _userManager.Users.FirstOrDefault(x => x.OgrenciNo == username);
                }
                else
                {
                    user = await _userManager.FindByNameAsync(username);
                }

                if (user != null && user.PasswordHash == password)
                {
                    await _signInManager.SignInAsync(user, isPersistent: false);

                    // --- DOĞRU SIRALAMA: Önce rolleri kontrol et, hiçbiri değilse Home'a git ---
                    if (await _userManager.IsInRoleAsync(user, "Admin")) return RedirectToAction("Index", "Admin");
                    if (await _userManager.IsInRoleAsync(user, "Ogretmen")) return RedirectToAction("Index", "Ogretmen");
                    if (await _userManager.IsInRoleAsync(user, "Ogrenci")) return RedirectToAction("Index", "Ogrenci");

                    return RedirectToAction("Index", "Home");
                }

                ViewBag.Hata = "Kullanıcı adı/No veya şifre yanlış!";
                return View();
            }

        // --- YENİ EKLENEN BOŞ SAYFALAR ) ---
        // --- KAYIT OL (REGISTER) İŞLEMLERİ ---

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(AppUser model, string password, string confirmPassword)
        {
            // 1. Şifreler eşleşiyor mu?
            if (password != confirmPassword)
            {
                ViewBag.Hata = "Girdiğiniz şifreler birbiriyle uyuşmuyor.";
                return View(model);
            }

            // 2. Bu öğrenci numarası zaten var mı?
            var varMi = await _userManager.FindByNameAsync(model.OgrenciNo); // Username olarak Öğrenci No kullanıyoruz
            if (varMi != null)
            {
                ViewBag.Hata = "Bu öğrenci numarası ile zaten bir kayıt var.";
                return View(model);
            }

            // 3. Kullanıcı nesnesini hazırla
            var user = new AppUser
            {
                UserName = model.OgrenciNo, // Kullanıcı adı öğrenci no olsun
                OgrenciNo = model.OgrenciNo,
                Email = model.Email,
                Ad = model.Ad,
                Soyad = model.Soyad,
                Sinif = 1, // Varsayılan sınıf, sonra admin değiştirebilir
                EmailConfirmed = true // Mail onayını şimdilik pas geçiyoruz
            };

            // 4. Veritabanına kaydet
            var result = await _userManager.CreateAsync(user, password);

            if (result.Succeeded)
            {
                // 5. EN ÖNEMLİ KISIM: Rol Ataması
                // Kullanıcıya otomatik olarak 'Ogrenci' rolünü veriyoruz.
                // Eğer veritabanında 'Ogrenci' rolü yoksa hata verebilir, Admin panelinde oluşturduğuna emin ol.
                await _userManager.AddToRoleAsync(user, "Ogrenci");

                TempData["Mesaj"] = "Kaydınız başarıyla oluşturuldu. Giriş yapabilirsiniz.";
                return RedirectToAction("Login");
            }
            else
            {
                // Şifre kurallarına uymazsa (örn: çok kısa, büyük harf yok) hata mesajlarını göster
                foreach (var item in result.Errors)
                {
                    ViewBag.Hata += item.Description + " ";
                }
                return View(model);
            }
        }

        public IActionResult SifremiUnuttum()
            {
                return View();
            }

       

            public async Task<IActionResult> Logout()
            {
                await _signInManager.SignOutAsync();
                return RedirectToAction("Login");
            }

            [HttpPost]
    public async Task<IActionResult> OgrenciDuzenle(AppUser model)
    {
        var user = await _userManager.FindByIdAsync(model.Id);
        if (user != null)
        {
            user.Ad = model.Ad;
            user.Soyad = model.Soyad;
            user.OgrenciNo = model.OgrenciNo;
        
            // Şifreyi veritabanında  güncellenen
            user.PasswordHash = model.PasswordHash; 

            await _userManager.UpdateAsync(user); // SQL UPDATE komutunu çalıştırır
            return RedirectToAction("OgrenciListesi");
        }
        return View(model);
    }

            public async Task<IActionResult> RolleriDuzet()
            {
                if (!await _roleManager.RoleExistsAsync("Admin")) await _roleManager.CreateAsync(new IdentityRole("Admin"));
                if (!await _roleManager.RoleExistsAsync("Ogretmen")) await _roleManager.CreateAsync(new IdentityRole("Ogretmen"));
                if (!await _roleManager.RoleExistsAsync("Ogrenci")) await _roleManager.CreateAsync(new IdentityRole("Ogrenci"));

                string mesaj = "İŞLEM SONUCU: ";

                var adminUser = await _userManager.FindByNameAsync("admin");
                if (adminUser != null)
                {
                    await _userManager.AddToRoleAsync(adminUser, "Admin");
                    mesaj += "✔ Admin yetkisi verildi. ";
                }

                var ogretmenUser = await _userManager.FindByNameAsync("ogretmen");
                if (ogretmenUser != null)
                {
                    await _userManager.AddToRoleAsync(ogretmenUser, "Ogretmen");
                    mesaj += "✔ Ogretmen yetkisi verildi. ";
                }

                var ogrenciUser = await _userManager.FindByNameAsync("ogrenci");
                if (ogrenciUser != null)
                {
                    await _userManager.AddToRoleAsync(ogrenciUser, "Ogrenci");
                    mesaj += "✔ Ogrenci yetkisi verildi. ";
                }

                return Content(mesaj + "\nŞimdi geri dönüp giriş yapabilirsin.");
            }
        }
    }