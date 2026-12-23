using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System;
using System.Linq;
using System.Threading.Tasks;
using NexStore.DataAccess.Data;
using NexStore.Entities.Models;
using NexStore.Utilities;

namespace NexStore.DataAccess.DbInitializer
{
    public class DbInitializer : IDbInitializer
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IConfiguration _configuration;

        public DbInitializer(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            ApplicationDbContext context,
            IConfiguration configuration)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
            _configuration = configuration;
        }

        public async Task InitializeAsync()
        {
            try
            {
                var pendingMigrations = await _context.Database.GetPendingMigrationsAsync();
                if (pendingMigrations.Any())
                {
                    await _context.Database.MigrateAsync();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"An error occurred during database initialization: {ex.Message}");
                return;
            }

            foreach (var role in new[] { SD.AdminRole, SD.EditorRole, SD.CustomerRole, SD.SellerRole })
            {
                if (!await _roleManager.RoleExistsAsync(role))
                {
                    await _roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            var adminEmail = _configuration["AdminSettings:Email"] ?? "admin@nexstore.com";
            var adminPassword = _configuration["AdminSettings:Password"] ?? "Admin@123456";
            var adminName = _configuration["AdminSettings:Name"] ?? "مدير المتجر";
            var adminCity = _configuration["AdminSettings:City"] ?? "القاهرة";
            var adminAddress = _configuration["AdminSettings:Address"] ?? "القاهرة";

            var existingAdmin = await _userManager.FindByEmailAsync(adminEmail);
            if (existingAdmin == null)
            {
                var newAdmin = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    Name = adminName == "Admin" ? "مدير المتجر" : adminName,
                    City = adminCity,
                    Address = adminAddress,
                    PhoneNumber = "01000000000",
                    EmailConfirmed = true
                };

                var result = await _userManager.CreateAsync(newAdmin, adminPassword);
                if (result.Succeeded)
                {
                    await _userManager.AddToRoleAsync(newAdmin, SD.AdminRole);
                    existingAdmin = newAdmin;
                }
                else
                {
                    var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                    Console.WriteLine($"Failed to create seed admin user: {errors}");
                }
            }
            else
            {
                if (!existingAdmin.EmailConfirmed)
                {
                    existingAdmin.EmailConfirmed = true;
                    await _userManager.UpdateAsync(existingAdmin);
                }
                if (!await _userManager.IsInRoleAsync(existingAdmin, SD.AdminRole))
                {
                    await _userManager.AddToRoleAsync(existingAdmin, SD.AdminRole);
                }
            }

            try
            {
                var seeder = new DemoDataSeeder(_context, _userManager);
                await seeder.SeedAsync(existingAdmin);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"An error occurred during demo data seeding: {ex.Message}");
            }
        }
    }
}
