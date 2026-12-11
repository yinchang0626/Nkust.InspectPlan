using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.WebEncoders;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.EntityFrameworkCore;
using Nkust.InspectPlan.Areas.BasicData.Defects;
using Nkust.InspectPlan.Areas.BasicData.Zones;
using Nkust.InspectPlan.Areas.Inspection.InspectionPoints;
using Nkust.InspectPlan.Areas.Inspection.PlanSheets;
using Nkust.InspectPlan.Areas.Inspection.Projects;
using Nkust.InspectPlan.Data;
using Nkust.InspectPlan.Services;

namespace Nkust.InspectPlan
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
            builder.Services.AddSingleton<AuditingInterceptor>();
            builder.Services.AddDbContext<ApplicationDbContext>((services, options) =>
                options.UseSqlServer(connectionString).AddInterceptors(services.GetRequiredService<AuditingInterceptor>()));
            builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
            builder.Services.AddDatabaseDeveloperPageExceptionFilter();

            builder.Services.AddDefaultIdentity<IdentityUser>(options => options.SignIn.RequireConfirmedAccount = true)
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>();

            // /api 下的請求未登入或沒有權限時回 401／403，不轉到登入頁。
            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.Events.OnRedirectToLogin = context => ApiAwareRedirect(context, StatusCodes.Status401Unauthorized);
                options.Events.OnRedirectToAccessDenied = context => ApiAwareRedirect(context, StatusCodes.Status403Forbidden);
            });

            // 每個聚合：Repository（寫入端）、Commands（寫入流程）、Queries（讀取投影）。MVC 與 API Controller 共用。
            builder.Services.AddScoped<CurrentCompany>();

            builder.Services.AddScoped<IDefectRepository, DefectRepository>();
            builder.Services.AddScoped<DefectCommands>();
            builder.Services.AddScoped<DefectQueries>();

            builder.Services.AddScoped<IZoneRepository, ZoneRepository>();
            builder.Services.AddScoped<ZoneCommands>();
            builder.Services.AddScoped<ZoneQueries>();

            builder.Services.AddScoped<IProjectRepository, ProjectRepository>();
            builder.Services.AddScoped<ProjectCommands>();
            builder.Services.AddScoped<ProjectQueries>();

            builder.Services.AddScoped<IPlanSheetRepository, PlanSheetRepository>();
            builder.Services.AddScoped<PlanSheetCommands>();
            builder.Services.AddScoped<PlanSheetQueries>();

            builder.Services.AddScoped<IInspectionPointRepository, InspectionPointRepository>();
            builder.Services.AddScoped<IBasicDataLookup, BasicDataLookup>();
            builder.Services.AddScoped<InspectionPointCommands>();
            builder.Services.AddScoped<InspectionPointQueries>();
            builder.Services.AddHttpContextAccessor();

            // 頁面輸出的中文不轉成 &#x...; 字元參照（預設只允許 Basic Latin）。
            builder.Services.Configure<WebEncoderOptions>(options =>
                options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));
            builder.Services.AddControllersWithViews();

            var app = builder.Build();

            // 開發環境示範資料（可用設定 SeedDemoData=false 關閉）。
            if (app.Environment.IsDevelopment() && app.Configuration.GetValue("SeedDemoData", true))
            {
                DevelopmentSeeder.SeedAsync(app.Services).GetAwaiter().GetResult();
            }

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseMigrationsEndPoint();
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseRouting();

            app.UseAuthorization();

            app.MapStaticAssets();
            app.MapControllerRoute(
                name: "areas",
                pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();
            app.MapRazorPages()
               .WithStaticAssets();

            app.Run();
        }

        private static Task ApiAwareRedirect(RedirectContext<CookieAuthenticationOptions> context, int statusCode)
        {
            if (context.Request.Path.StartsWithSegments("/api"))
            {
                context.Response.StatusCode = statusCode;
            }
            else
            {
                context.Response.Redirect(context.RedirectUri);
            }

            return Task.CompletedTask;
        }
    }
}
