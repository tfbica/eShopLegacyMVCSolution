
    using System;
using Autofac;
using System.Data.Entity;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using eShopLegacyMVC.Models;
using eShopLegacyMVC.Models.Infrastructure;
using eShopLegacyMVC.Modules;

namespace eShopLegacyMVC
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Store configuration in static ConfigurationManager
            ConfigurationManager.Configuration = builder.Configuration;

            // Register the EF6 connection string from configuration
            System.Configuration.ConfigurationManager.ConnectionStrings["CatalogDBContext"]?.ToString();
            // Set the EF6 connection string so it can be resolved at runtime
            var catalogConnStr = builder.Configuration.GetConnectionString("CatalogDBContext");
            if (!string.IsNullOrEmpty(catalogConnStr))
            {
                System.Configuration.ConfigurationManager.AppSettings["CatalogDBContext"] = catalogConnStr;
            }

            // Add services to the container (formerly ConfigureServices)
            builder.Services.AddControllersWithViews();

            // Register logging
            builder.Services.AddLogging();

            // Read UseMockData from configuration
            var mockData = bool.Parse(builder.Configuration["UseMockData"] ?? "false");

// Register application services from ApplicationModule using Autofac
            builder.Host.UseServiceProviderFactory(new Autofac.Extensions.DependencyInjection.AutofacServiceProviderFactory());
            builder.Host.ConfigureContainer<ContainerBuilder>(containerBuilder =>
            {
                containerBuilder.RegisterModule(new ApplicationModule(mockData));
            });

// Register IDatabaseInitializer if not using mock data
            if (!mockData)
            {
                builder.Services.AddScoped<IDatabaseInitializer<CatalogDBContext>, CatalogDBInitializer>();
            }

            var app = builder.Build();

            // Configure the database initializer
            if (!mockData)
            {
using (var scope = app.Services.CreateScope())
                {
                    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
                    try
                    {
                        var initializer = scope.ServiceProvider.GetService<IDatabaseInitializer<CatalogDBContext>>();
                        Database.SetInitializer(initializer);

                        // Trigger initialization
using (var dbContext = scope.ServiceProvider.GetService<CatalogDBContext>())
                        {
                            dbContext?.Database.Initialize(force: false);
                        }
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "An error occurred while initializing the database.");
                    }
                }
            }

            // Configure the HTTP request pipeline (formerly Configure method)
            if (app.Environment.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseRouting();

            app.UseAuthorization();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            app.Run();
        }
    }

    public class ConfigurationManager
    {
        public static IConfiguration Configuration { get; set; }
    }
}
