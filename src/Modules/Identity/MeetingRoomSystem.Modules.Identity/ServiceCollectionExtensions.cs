using FluentValidation;
using MediatR;
using MeetingRoomSystem.Modules.Identity.Data;
using MeetingRoomSystem.Modules.Identity.DTOs;
using MeetingRoomSystem.Modules.Identity.Entities;
using MeetingRoomSystem.Modules.Identity.Options;
using MeetingRoomSystem.Modules.Identity.Services.Implementations;
using MeetingRoomSystem.Modules.Identity.Services.Interfaces;
using MeetingRoomSystem.Shared.Behaviors;
using MeetingRoomSystem.Shared.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Text;

namespace MeetingRoomSystem.Modules.Identity
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddIdentityModule(this IServiceCollection services, IConfiguration configuration)
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

            services.AddDbContext<IdentityDbContext>(options =>
                options.UseSqlServer(connectionString, sql =>
                {
                    sql.MigrationsHistoryTable("__EFMigrationsHistory", DbSchemas.Identity);
                }));

            services.AddScoped<IIdentityDbContext>(sp => sp.GetRequiredService<IdentityDbContext>());

            services.AddIdentity<AppUser, IdentityRole>(options =>
            {
                options.Password.RequiredLength = 6;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequireUppercase = false;
                options.User.RequireUniqueEmail = true;
            })
            .AddEntityFrameworkStores<IdentityDbContext>()
            .AddDefaultTokenProviders();


            services.Configure<JwtOptions>(configuration.GetSection("Jwt"));

            var jwtOptions = configuration.GetSection("Jwt").Get<JwtOptions>()
                ?? throw new InvalidOperationException("Jwt configuration section not found.");

            if (string.IsNullOrWhiteSpace(jwtOptions.SecretKey)
                || jwtOptions.SecretKey.Length < 32
                || jwtOptions.SecretKey.StartsWith("REPLACE-THIS", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "Jwt:SecretKey təyin edilməyib və ya etibarsızdır");
            }

            services.Configure<DefaultAdminOptions>(configuration.GetSection("DefaultAdmin"));

            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwtOptions.Issuer,
                    ValidAudience = jwtOptions.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SecretKey)),
                };

                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        var userId = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                        if (string.IsNullOrEmpty(userId))
                        {
                            context.Fail("Token etibarsızdır.");
                            return;
                        }

                        var userManager = context.HttpContext.RequestServices.GetRequiredService<UserManager<AppUser>>();
                        var user = await userManager.FindByIdAsync(userId);

                        if (user == null || user.IsDeleted || UserBlocking.IsBlocked(user))
                        {
                            context.Fail("Hesab bloklanıb və ya mövcud deyil.");
                        }
                    }
                };
            });

            services.AddScoped<IAuthenticationService, AuthenticationService>();
            services.Configure<RegistrationOptions>(options =>
            {
                configuration.GetSection(RegistrationOptions.SectionName).Bind(options);
                options.WebBaseUrl = configuration["WebClientUrl"] ?? options.WebBaseUrl;
            });
            services.AddScoped<IRegistrationService, RegistrationService>();

            services.Configure<PasswordResetOptions>(configuration.GetSection(PasswordResetOptions.SectionName));
            services.Configure<DataProtectionTokenProviderOptions>(options =>
            {
                var reset = configuration.GetSection(PasswordResetOptions.SectionName).Get<PasswordResetOptions>();
                options.TokenLifespan = TimeSpan.FromMinutes(reset?.ExpiresInMinutes ?? 60);
            });
            services.AddMemoryCache();
            services.AddScoped<IPasswordResetService, PasswordResetService>();
            services.AddHostedService<PendingRegistrationCleanupService>();
            services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(ServiceCollectionExtensions).Assembly));
            services.AddValidatorsFromAssembly(typeof(ServiceCollectionExtensions).Assembly);

            return services;
        }


        public static async Task SeedIdentityRolesAsync(this IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            foreach (var role in new[] { AppRoles.Employee, AppRoles.Admin })
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }
        }

        public static async Task SeedDefaultAdminAsync(this IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var options = scope.ServiceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<DefaultAdminOptions>>().Value;

            if (string.IsNullOrWhiteSpace(options.Password))
                return;

            var existingAdmin = await userManager.FindByNameAsync(options.Username);
            if (existingAdmin != null) return;

            var adminUser = new AppUser
            {
                Name = options.Name,
                Surname = options.Surname,
                UserName = options.Username,
                Email = options.Email,
                EmailConfirmed = true,
            };

            var result = await userManager.CreateAsync(adminUser, options.Password);

            if (!result.Succeeded)
                throw new InvalidOperationException(
                    "Default admin yaradıla bilmədi: " + string.Join(", ", result.Errors.Select(e => e.Description)));

            await userManager.AddToRoleAsync(adminUser, AppRoles.Admin);
        }
    }
}