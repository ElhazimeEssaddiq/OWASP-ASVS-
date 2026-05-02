using System.Text;
using System.Text.RegularExpressions;
using ExcelDataReader;
using Microsoft.EntityFrameworkCore;
using SecurityNorms.Models;

namespace SecurityNorms.Data;

public static class ASVSDataSeeder
{
    // Sheet index → (CategoryCode, CategoryName)
    private static readonly Dictionary<int, (string Code, string Name)> SheetMap = new()
    {
        { 1,  ("V1",  "Architecture, Design and Threat Modeling") },
        { 2,  ("V2",  "Authentication") },
        { 3,  ("V3",  "Session Management") },
        { 4,  ("V4",  "Access Control") },
        { 5,  ("V5",  "Validation, Sanitization and Encoding") },
        { 6,  ("V6",  "Stored Cryptography") },
        { 7,  ("V7",  "Error Handling and Logging") },
        { 8,  ("V8",  "Data Protection") },
        { 9,  ("V9",  "Communication") },
        { 10, ("V10", "Malicious Code") },
        { 11, ("V11", "Business Logic") },
        { 12, ("V12", "Files and Resources") },
        { 13, ("V13", "API and Web Service") },
        { 14, ("V14", "Configuration") },
    };

    public static async Task SeedASVSAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        // Skip if already seeded
        if (await db.Standards.AnyAsync())
            return;

        var xlsxPath = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Data", "asvs-checklist.xlsx");
        xlsxPath = Path.GetFullPath(xlsxPath);

        if (!File.Exists(xlsxPath))
        {
            Console.WriteLine($"[ASVSSeeder] XLSX not found at: {xlsxPath} — skipping ASVS seed.");
            return;
        }

        Console.WriteLine("[ASVSSeeder] Seeding OWASP ASVS 4.0.3 data from XLSX...");

        var standard = new Standard
        {
            Name = "OWASP ASVS",
            Version = "4.0.3",
            Description = "OWASP Application Security Verification Standard 4.0.3",
            ImportedAt = DateTime.UtcNow,
            ImportedByUserId = null
        };
        db.Standards.Add(standard);
        await db.SaveChangesAsync();

        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        using var stream = File.OpenRead(xlsxPath);
        using var reader = ExcelReaderFactory.CreateReader(stream);

        int sheetIndex = 0;
        int totalItems = 0;

        do
        {
            if (!SheetMap.TryGetValue(sheetIndex, out var catInfo))
            {
                sheetIndex++;
                continue;
            }

            var category = new Category
            {
                StandardId = standard.Id,
                CategoryCode = catInfo.Code,
                Name = catInfo.Name,
                SortOrder = sheetIndex
            };
            db.Categories.Add(category);
            await db.SaveChangesAsync();

            SubCategory? currentSub = null;
            int subSort = 0;
            int itemSort = 0;
            bool headerSkipped = false;

            while (reader.Read())
            {
                var col0 = reader.GetValue(0)?.ToString()?.Trim() ?? "";
                var col1 = reader.GetValue(1)?.ToString()?.Trim() ?? "";
                var col2 = reader.GetValue(2)?.ToString()?.Trim() ?? "";
                var col3 = reader.GetValue(3)?.ToString()?.Trim() ?? "";

                // Skip header row
                if (!headerSkipped && col0.Equals("Item", StringComparison.OrdinalIgnoreCase))
                {
                    headerSkipped = true;
                    continue;
                }

                // SubCategory row: code is empty, description starts with "V{n}.{n} "
                if (string.IsNullOrEmpty(col0) && Regex.IsMatch(col3, @"^V\d+\.\d+\s"))
                {
                    subSort++;
                    // Extract sub code and name: "V1.1 Secure Software Development..."
                    var match = Regex.Match(col3, @"^(V\d+\.\d+)\s+(.*)$");
                    var subCode = match.Success ? match.Groups[1].Value : $"{catInfo.Code}.{subSort}";
                    var subName = match.Success ? match.Groups[2].Value : col3;

                    currentSub = new SubCategory
                    {
                        CategoryId = category.Id,
                        SubCategoryCode = subCode,
                        Name = subName,
                        SortOrder = subSort
                    };
                    db.SubCategories.Add(currentSub);
                    await db.SaveChangesAsync();
                    itemSort = 0;
                    continue;
                }

                // Item row: col0 looks like "1.1.1"
                if (string.IsNullOrEmpty(col0)) continue;
                if (!Regex.IsMatch(col0, @"^\d+\.\d+\.\d+")) continue;

                // Auto-create subcategory if missing
                if (currentSub == null)
                {
                    var parts = col0.Split('.');
                    var subCode = $"{catInfo.Code}.{parts[1]}";
                    subSort++;
                    currentSub = new SubCategory
                    {
                        CategoryId = category.Id,
                        SubCategoryCode = subCode,
                        Name = subCode,
                        SortOrder = subSort
                    };
                    db.SubCategories.Add(currentSub);
                    await db.SaveChangesAsync();
                    itemSort = 0;
                }

                // Parse level: 1=L1+L2+L3, 2=L2+L3, 3=L3 only
                int.TryParse(col2, out var level);
                var cwe = CleanCWE(col1);

                itemSort++;
                totalItems++;

                db.VerificationItems.Add(new VerificationItem
                {
                    SubCategoryId = currentSub.Id,
                    ItemCode = $"V{col0}",
                    Description = col3,
                    Level1 = level == 1,
                    Level2 = level <= 2 && level > 0,
                    Level3 = level >= 1 && level <= 3,
                    CWE = cwe,
                    SortOrder = itemSort
                });

                if (totalItems % 50 == 0)
                    await db.SaveChangesAsync();
            }

            await db.SaveChangesAsync();
            Console.WriteLine($"[ASVSSeeder] {catInfo.Code} {catInfo.Name}: done");
            sheetIndex++;
        } while (reader.NextResult());

        Console.WriteLine($"[ASVSSeeder] Done. Total items seeded: {totalItems}");
    }

    private static string? CleanCWE(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var cleaned = Regex.Replace(value, @"CWE[-\s]?", "", RegexOptions.IgnoreCase).Trim();
        return string.IsNullOrEmpty(cleaned) ? null : cleaned;
    }
}
