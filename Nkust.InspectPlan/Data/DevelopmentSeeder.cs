using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Nkust.InspectPlan.Areas.BasicData.Defects;
using Nkust.InspectPlan.Areas.BasicData.Zones;
using Nkust.InspectPlan.Areas.Inspection.InspectionPoints;
using Nkust.InspectPlan.Areas.Inspection.PlanSheets;
using Nkust.InspectPlan.Areas.Inspection.Projects;
using Nkust.InspectPlan.Services;

namespace Nkust.InspectPlan.Data
{
    /// <summary>
    /// 開發環境示範資料：缺失定義、區域、驗屋廠商角色、示範帳號、案件、平面圖與標記點。
    /// 只新增不存在的資料，不修改或刪除既有資料，可重複執行。
    /// 平面圖與照片使用 wwwroot/samples 下的示範圖檔。
    /// </summary>
    public static class DevelopmentSeeder
    {
        public const string AdminPassword = "Admin@12345";
        public const string DemoPassword = "Demo@12345";

        private static readonly (string Code, string Name)[] Defects =
        [
            ("D001", "牆面裂縫"),
            ("D002", "油漆不均／污損"),
            ("D003", "磁磚空心（膨拱）"),
            ("D004", "磁磚破損／缺角"),
            ("D005", "磁磚填縫不足"),
            ("D006", "滲水／壁癌"),
            ("D007", "地坪不平"),
            ("D008", "木地板異音"),
            ("D009", "門片刮傷"),
            ("D010", "門扇開關不順"),
            ("D011", "窗框矽利康不足"),
            ("D012", "窗戶滲水"),
            ("D013", "鋁窗刮傷"),
            ("D014", "插座無電／極性錯誤"),
            ("D015", "開關面板歪斜"),
            ("D016", "排水不順"),
            ("D017", "給水管滲漏"),
            ("D018", "衛浴設備鬆動"),
            ("D019", "天花板裂痕"),
            ("D020", "洩水坡度不足"),
            ("D021", "櫥櫃門片不平"),
            ("D022", "踢腳板脫落"),
        ];

        private static readonly (string Code, string Name)[] Zones =
        [
            ("Z001", "玄關"),
            ("Z002", "客廳"),
            ("Z003", "餐廳"),
            ("Z004", "廚房"),
            ("Z005", "主臥"),
            ("Z006", "主臥浴室"),
            ("Z007", "次臥"),
            ("Z008", "小孩房"),
            ("Z009", "書房"),
            ("Z010", "客浴"),
            ("Z011", "衛浴"),
            ("Z012", "前陽台"),
            ("Z013", "後陽台"),
            ("Z014", "樓梯間"),
            ("Z015", "儲藏室"),
            ("Z016", "前院車庫"),
        ];

        private const string DemoCompany = AppRoles.CompanyPrefix + "示範驗屋";
        private const string SampleCompany = AppRoles.CompanyPrefix + "範例驗屋工作室";

        private sealed record DemoUser(string Email, string Password, params string[] Roles);

        private static readonly DemoUser[] Users =
        [
            new("admin@inspectplan.local", AdminPassword, AppRoles.Admin, DemoCompany),
            new("inspector1@inspectplan.local", DemoPassword, DemoCompany),
            new("inspector2@inspectplan.local", DemoPassword, DemoCompany),
            new("sample.inspector@inspectplan.local", DemoPassword, SampleCompany),
        ];

        // 標記點：區域名稱、比例座標、缺失代碼、備註、照片檔名（wwwroot/samples/photos）。
        private sealed record PointSeed(string Zone, double X, double Y, string[] Defects, string? Note = null, string[]? Photos = null);

        private sealed record SheetSeed(string Name, string Image, int Width, int Height, PointSeed[] Points);

        private sealed record ProjectSeed(
            string Company, string Code, string Name, string? Address, DateOnly? InspectionDate, string? Remark, SheetSeed[] Sheets);

        private const string Plans = "/samples/plans/";

        private static readonly ProjectSeed[] Projects =
        [
            new(DemoCompany, "DEMO-2026-001", "示範社區 A棟 12F 之 3", "示範市示範區示範路 100 號 12 樓之 3",
                new DateOnly(2026, 12, 10), "交屋前初驗，業主陪同。",
                [
                    new("12F 標準層", Plans + "unit-3br-12f.svg", 1200, 800,
                    [
                        new("客廳", 0.22, 0.12, ["D001", "D002"], "電視牆左上角斜向裂縫約 40 cm。", ["wall-crack.svg"]),
                        new("客廳", 0.45, 0.42, ["D003"], "地磚敲擊有空心聲，範圍約 3 片。", ["tile-hollow.svg"]),
                        new("前陽台", 0.10, 0.14, ["D020", "D016"], "落水頭周邊積水。"),
                        new("廚房", 0.92, 0.12, ["D021"], "上櫃右側門片高低差。"),
                        new("主臥", 0.06, 0.62, ["D011", "D012"], "窗框下緣矽利康斷續，雨後有水痕。", ["window-sealant.svg", "water-stain.svg"]),
                        new("主臥浴室", 0.36, 0.56, ["D018", "D005"]),
                        new("次臥", 0.52, 0.90, ["D009"], "房門下緣刮傷。"),
                        new("小孩房", 0.90, 0.88, ["D014"], "床頭插座無電。"),
                        new("後陽台", 0.72, 0.90, ["D006"], "牆角漆面起泡，疑似滲水。", ["water-stain.svg"]),
                    ]),
                ]),
            new(DemoCompany, "DEMO-2026-002", "示範華廈 B棟 5F", "示範市示範區示範路 25 號 5 樓",
                new DateOnly(2026, 12, 15), null,
                [
                    new("5F", Plans + "unit-2br.svg", 1000, 700,
                    [
                        new("玄關", 0.44, 0.92, ["D010"], "大門關閉時需用力推。"),
                        new("客廳", 0.10, 0.10, ["D019"], "天花板板縫明顯。"),
                        new("衛浴", 0.43, 0.58, ["D016", "D020"]),
                        new("次臥", 0.90, 0.90, ["D022", "D008"]),
                        new("前陽台", 0.80, 0.50, [], "草稿：尚未選缺失。"),
                    ]),
                ]),
            new(DemoCompany, "DEMO-2026-003", "示範透天 15 號", "示範市範例區示範街 15 號",
                null, "兩層樓透天，複驗日期待業主確認。",
                [
                    new("1F", Plans + "townhouse-1f.svg", 800, 1100,
                    [
                        new("前院車庫", 0.15, 0.08, ["D007"], "車庫地坪中央下陷。"),
                        new("客廳", 0.12, 0.62, ["D001"], null, ["wall-crack.svg"]),
                        new("客浴", 0.90, 0.53, ["D017"], "洗手台下方給水接頭滲水。", ["water-stain.svg"]),
                        new("廚房", 0.88, 0.70, ["D004", "D014"]),
                    ]),
                    new("2F", Plans + "townhouse-2f.svg", 800, 1100,
                    [
                        new("主臥", 0.12, 0.22, ["D013", "D011"], null, ["window-sealant.svg"]),
                        new("主臥浴室", 0.90, 0.42, ["D003", "D018"]),
                        new("書房", 0.90, 0.58, ["D015"]),
                        new("儲藏室", 0.55, 0.94, ["D006"], "外牆側壁癌。"),
                    ]),
                ]),
            new(SampleCompany, "SAMPLE-2026-001", "示範大樓 7F 之 2", "範例市範例區範例路 88 號 7 樓之 2",
                new DateOnly(2026, 12, 12), null,
                [
                    new("7F", Plans + "unit-2br.svg", 1000, 700,
                    [
                        new("廚房", 0.70, 0.10, ["D005", "D004"]),
                        new("主臥", 0.08, 0.60, ["D002"]),
                        new("餐廳", 0.70, 0.50, ["D007"], "餐桌區地磚高低差約 2 mm。"),
                    ]),
                ]),
            new(SampleCompany, "SAMPLE-2026-002", "示範新案 3F（尚未上傳平面圖）", "範例市範例區範例街 3 號 3 樓",
                new DateOnly(2027, 1, 5), null, []),
        ];

        public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
        {
            using var scope = services.CreateScope();
            var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DevelopmentSeeder));
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var pending = await db.Database.GetPendingMigrationsAsync(cancellationToken);
            if (pending.Any())
            {
                logger.LogWarning("資料庫尚有 {Count} 個移轉未套用，略過示範資料。請先執行 Update-Database。", pending.Count());
                return;
            }

            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

            var defects = await SeedDefectsAsync(db, cancellationToken);
            var zones = await SeedZonesAsync(db, cancellationToken);

            foreach (var role in Users.SelectMany(u => u.Roles).Distinct())
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    Check(await roleManager.CreateAsync(new IdentityRole(role)), $"建立角色 {role}");
                }
            }

            foreach (var demo in Users)
            {
                var user = await userManager.FindByEmailAsync(demo.Email);
                if (user is null)
                {
                    user = new IdentityUser { UserName = demo.Email, Email = demo.Email, EmailConfirmed = true };
                    Check(await userManager.CreateAsync(user, demo.Password), $"建立帳號 {demo.Email}");
                }

                foreach (var role in demo.Roles)
                {
                    if (!await userManager.IsInRoleAsync(user, role))
                    {
                        Check(await userManager.AddToRoleAsync(user, role), $"指派 {demo.Email} 到 {role}");
                    }
                }
            }

            var roleIds = await db.Roles.Where(r => r.Name != null).ToDictionaryAsync(r => r.Name!, r => r.Id, cancellationToken);
            var created = 0;
            foreach (var seed in Projects)
            {
                var companyRoleId = roleIds[seed.Company];

                // 案件已存在（含軟刪除）就整件略過，不補建或覆寫它的平面圖與標記點。
                if (await db.Projects.IgnoreQueryFilters().AnyAsync(p => p.CompanyRoleId == companyRoleId && p.Code == seed.Code, cancellationToken))
                {
                    continue;
                }

                var project = new Project(companyRoleId, seed.Code, seed.Name, seed.Address, seed.InspectionDate, seed.Remark);
                db.Projects.Add(project);

                foreach (var sheetSeed in seed.Sheets)
                {
                    var sheet = new PlanSheet(project.Id, sheetSeed.Name, sheetSeed.Image, sheetSeed.Width, sheetSeed.Height);
                    db.PlanSheets.Add(sheet);

                    foreach (var p in sheetSeed.Points)
                    {
                        var point = new InspectionPoint(sheet.Id, sheet.AllocatePointNumber(), p.X, p.Y);
                        if (zones.TryGetValue(ZoneCode(p.Zone), out var zone))
                        {
                            point.ChangeZone(new ZoneSnapshot(zone.Id, zone.Code, zone.Name));
                        }

                        var selected = p.Defects.Where(defects.ContainsKey).Select(code => defects[code]).ToList();
                        point.ReplaceDefects(
                            selected.Select(d => d.Id),
                            selected.Select(d => new DefectSnapshot(d.Id, d.Code, d.Name)));

                        point.SetNote(p.Note);
                        foreach (var photo in p.Photos ?? [])
                        {
                            point.AddPhoto(photo, "/samples/photos/" + photo);
                        }

                        db.InspectionPoints.Add(point);
                    }
                }

                created++;
            }

            await db.SaveChangesAsync(cancellationToken);
            logger.LogInformation("示範資料已就緒，本次新增 {Count} 件案件。", created);
        }

        private static string ZoneCode(string name) => Zones.Single(z => z.Name == name).Code;

        /// <summary>依代碼補上缺少的缺失定義（含軟刪除資料，避免撞唯一索引），回傳未刪除的，以代碼為鍵。</summary>
        private static async Task<Dictionary<string, Defect>> SeedDefectsAsync(ApplicationDbContext db, CancellationToken cancellationToken)
        {
            var existing = await db.Defects.IgnoreQueryFilters().ToListAsync(cancellationToken);
            foreach (var (code, name) in Defects)
            {
                if (!existing.Any(e => e.Code == code))
                {
                    var defect = new Defect(code, name);
                    db.Defects.Add(defect);
                    existing.Add(defect);
                }
            }

            await db.SaveChangesAsync(cancellationToken);
            return existing.Where(e => !e.IsDeleted).ToDictionary(e => e.Code);
        }

        /// <summary>依代碼補上缺少的區域（含軟刪除資料，避免撞唯一索引），回傳未刪除的，以代碼為鍵。</summary>
        private static async Task<Dictionary<string, Zone>> SeedZonesAsync(ApplicationDbContext db, CancellationToken cancellationToken)
        {
            var existing = await db.Zones.IgnoreQueryFilters().ToListAsync(cancellationToken);
            foreach (var (code, name) in Zones)
            {
                if (!existing.Any(e => e.Code == code))
                {
                    var zone = new Zone(code, name);
                    db.Zones.Add(zone);
                    existing.Add(zone);
                }
            }

            await db.SaveChangesAsync(cancellationToken);
            return existing.Where(e => !e.IsDeleted).ToDictionary(e => e.Code);
        }

        private static void Check(IdentityResult result, string action)
        {
            if (!result.Succeeded)
            {
                throw new InvalidOperationException($"{action}失敗：{string.Join("；", result.Errors.Select(e => e.Description))}");
            }
        }
    }
}
