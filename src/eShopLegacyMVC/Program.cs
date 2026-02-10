
    using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using eShopLegacyMVC.Models;
using eShopLegacyMVC.Models.Infrastructure;
using eShopLegacyMVC.Modules;
using eShopLegacyMVC.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpsPolicy;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

    namespace eShopLegacyMVC
    {
        public class Program
        {
            public static void Main(string[] args)
            {
                var builder = WebApplication.CreateBuilder(args);

                // Add connection string configuration
                builder.Configuration.AddInMemoryCollection(new Dictionary<string, string>
                {
                    ["ConnectionStrings:CatalogDBContext"] = builder.Configuration.GetConnectionString("CatalogDBContext")
                        ?? "Data Source=(localdb)\\MSSQLLocalDB; Initial Catalog=Microsoft.eShopOnContainers.Services.CatalogDb; Integrated Security=True; MultipleActiveResultSets=True;"
                });

                // Store configuration in static ConfigurationManager
                ConfigurationManager.Configuration = builder.Configuration;

                // Add services to the container (formerly ConfigureServices)
                builder.Services.AddControllersWithViews();

                // Register application services
                var mockData = bool.Parse(builder.Configuration["UseMockData"] ?? "false");

                if (mockData)
                {
                    builder.Services.AddScoped<ICatalogService, CatalogServiceMock>();
                }
                else
                {
                    builder.Services.AddScoped<ICatalogService, CatalogService>();
                    builder.Services.AddScoped<IDatabaseInitializer<CatalogDBContext>, CatalogDBInitializer>();
                }

                // Add HttpContextAccessor for accessing HttpContext in services
                builder.Services.AddHttpContextAccessor();

                //Added Services

                var app = builder.Build();

                // Configure Entity Framework Database Initializer
                var mockDataRuntime = bool.Parse(app.Configuration["UseMockData"] ?? "false");
                if (!mockDataRuntime)
                {
using (var scope = app.Services.CreateScope())
                    {
                        var initializer = scope.ServiceProvider.GetService<IDatabaseInitializer<CatalogDBContext>>();
                        Database.SetInitializer(initializer);
                    }
                }

                // Configure the HTTP request pipeline (formerly Configure method)

                // Add request logging middleware
                app.Use(async (context, next) =>
                {
                    var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();

                    // Set activity ID for correlation
                    if (Trace.CorrelationManager.ActivityId == Guid.Empty)
                    {
                        Trace.CorrelationManager.ActivityId = Guid.NewGuid();
                    }

                    var requestInfo = $"{context.Request.Path}, {context.Request.Headers["User-Agent"]}";
                    logger.LogDebug("WebApplication_BeginRequest - ActivityId: {ActivityId}, RequestInfo: {RequestInfo}",
                        Trace.CorrelationManager.ActivityId, requestInfo);

                    await next();
                });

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

                //Added Middleware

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