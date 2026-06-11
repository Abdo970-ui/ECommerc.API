using ECommerc527.API.JwtFeatures;
using ECommerc527.API.Models;
using ECommerce527.API.Repositoreis;
using ECommerce527.API.Utilities;
using ECommerce527.API.Utilities.DbSeeder;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;

namespace ECommerc527.API
{
    public static class AppConfigiration
    {
        public static void RegisterConfig(this IServiceCollection services)
        {
            // Transient , Scoped , Singleton
           services.AddScoped<IRepository<Brand>, Repository<Brand>>();
           services.AddScoped<IRepository<ECommerce527.API.Models.Product>, Repository<ECommerce527.API.Models.Product>>();
           services.AddScoped<IRepository<Promotion>, Repository<Promotion>>();
           services.AddScoped<IRepository<Order>, Repository<Order>>();
           services.AddScoped<IJwtHandler, JwtHandler>();
           services.AddScoped<IRepository<OrderItem>, Repository<OrderItem>>();
           services.AddScoped<IRepository<PromotionUsage>, Repository<PromotionUsage>>();
           services.AddScoped<IRepository<Cart>, Repository<Cart>>();
           services.AddScoped<IRepository<ApplicationUserOtp>, Repository<ApplicationUserOtp>>();
           services.AddScoped<IProductSubImageRepository, ProductSubImageRepository>();
           services.AddScoped<IProductColorRepository, ProductColorRepository>();
           services.AddTransient<IEmailSender, EmailSender>();
           services.AddScoped<IDbInitializer, DbInitializer>();
           services.AddScoped<IRepository<Category>, Repository<Category>>();

        }
    }
}
