using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ÖğrenciBilgiSistemi.Models;
using System;


namespace ÖğrenciBilgiSistemi.Data
{
  
    public class AppDbContext : IdentityDbContext<AppUser>
    {
        public AppDbContext()
        {
        }

        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

      

        // 1. Mesajlaşma Sistemi (Gelen/Giden Kutusu)
        public DbSet<Mesajlar> Mesajlar { get; set; }

        // 2. Duyuru Sistemi (Adminin yayınladığı duyurular)
        public DbSet<Duyurular> Duyurular { get; set; }

        // 3. Ders Yönetimi (Hangi hoca hangi dersi veriyor)
        public DbSet<Dersler> Dersler { get; set; }

        // 4. Not Sistemi (Vize, Final, Harf Notu)
        public DbSet<Notlar> Notlar { get; set; }

        public DbSet<Etkinlik> Etkinlikler { get; set; }
    }
}