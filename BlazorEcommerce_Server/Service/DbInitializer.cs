using BlazorEcommerce_Common;
using BlazorEcommerce_DataAccessLayer.Data;
using BlazorEcommerce_Server.Service.IService;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BlazorEcommerce_Server.Service
{
    public class DbInitializer : IDbInitializer
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ApplicationDbContext _db;
        private readonly IConfiguration _configuration;
        private readonly ILogger<DbInitializer> _logger;
        public DbInitializer(UserManager<IdentityUser> userManager,
            RoleManager<IdentityRole> roleManager,
            ApplicationDbContext db,
            IConfiguration configuration,
            ILogger<DbInitializer> logger)
        {
            _configuration = configuration;
            _logger = logger;
            _db = db;
            _roleManager = roleManager;
            _userManager = userManager;
        }

        public void Initialize()
        {
            try
            {
                if (_db.Database.GetPendingMigrations().Count() > 0)
                {
                    _db.Database.Migrate();
                }
                CreateRoleIfMissing(StaticDetails.Role_Admin);
                CreateRoleIfMissing(StaticDetails.Role_Customer);
                CreateFirstAdminIfMissing();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "The database could not be prepared.");
            }
        }

        private void CreateRoleIfMissing(string role)
        {
            if (!_roleManager.RoleExistsAsync(role).GetAwaiter().GetResult())
            {
                _roleManager.CreateAsync(new IdentityRole(role)).GetAwaiter().GetResult();
            }
        }

        private void CreateFirstAdminIfMissing()
        {
            if (_userManager.GetUsersInRoleAsync(StaticDetails.Role_Admin).GetAwaiter().GetResult().Any())
            {
                return;
            }

            var email = _configuration["AdminUser:Email"]?.Trim();
            var password = _configuration["AdminUser:Password"];
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                _logger.LogWarning("There is no admin account. Set AdminUser:Email and AdminUser:Password, then restart the app.");
                return;
            }

            IdentityUser user = new()
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };
            var result = _userManager.CreateAsync(user, password).GetAwaiter().GetResult();
            if (!result.Succeeded)
            {
                _logger.LogError("The first admin account was not created: {Errors}", string.Join(" ", result.Errors.Select(e => e.Description)));
                return;
            }
            _userManager.AddToRoleAsync(user, StaticDetails.Role_Admin).GetAwaiter().GetResult();
        }
    }
}
