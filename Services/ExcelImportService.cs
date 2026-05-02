using System.Data;
using System.Text;
using ExcelDataReader;
using SecurityNorms.Data;
using SecurityNorms.Models;

namespace SecurityNorms.Services;

public class ExcelImportService
{
    private readonly ApplicationDbContext _db;

    public ExcelImportService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<XmlImportResult> ImportAsync(Stream stream, string standardName, string version, string? description, string userId)
    {
        try
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            using var reader = ExcelReaderFactory.CreateReader(stream);
            var dataSet = reader.AsDataSet(new ExcelDataSetConfiguration
            {
                ConfigureDataTable = _ => new ExcelDataTableConfiguration { UseHeaderRow = false }
            });

            var standard = new Standard
            {
                Name = standardName,
                Version = version,
                Description = description,
                ImportedAt = DateTime.UtcNow,
                ImportedByUserId = userId
            };
            _db.Standards.Add(standard);
            await _db.SaveChangesAsync();

            int catCount = 0, subCount = 0, itemCount = 0;

            // Try each sheet to find ASVS data
            foreach (DataTable sheet in dataSet.Tables)
            {
                var result = await TryImportSheet(sheet, standard.Id);
                if (result.itemCount > 0)
                {
                    catCount += result.catCount;
                    subCount += result.subCount;
                    itemCount += result.itemCount;
                    break; // use first sheet with data
                }
            }

            if (itemCount == 0)
                return new XmlImportResult { Success = false, ErrorMessage = "No ASVS data found in the Excel file. Expected columns: item code (e.g., V1.1.1), description, L1, L2, L3." };

            return new XmlImportResult
            {
                Success = true,
                CategoriesImported = catCount,
                SubCategoriesImported = subCount,
                ItemsImported = itemCount
            };
        }
        catch (Exception ex)
        {
            return new XmlImportResult { Success = false, ErrorMessage = ex.Message };
        }
    }

    private async Task<(int catCount, int subCount, int itemCount)> TryImportSheet(DataTable sheet, int standardId)
    {
        // Find the column indices for code, description, L1, L2, L3, CWE
        int codeCol = -1, descCol = -1, l1Col = -1, l2Col = -1, l3Col = -1, cweCol = -1;

        // Scan first 10 rows to find header row
        int headerRow = -1;
        for (int r = 0; r < Math.Min(10, sheet.Rows.Count); r++)
        {
            var row = sheet.Rows[r];
            for (int c = 0; c < sheet.Columns.Count; c++)
            {
                var cell = row[c]?.ToString()?.Trim().ToLower() ?? "";
                if (cell is "#" or "ref" or "item" or "requirement" || (cell.StartsWith("v") && cell.Contains(".")))
                {
                    headerRow = r;
                    break;
                }
            }
            if (headerRow >= 0) break;
        }

        // Try to identify columns from header row
        if (headerRow >= 0)
        {
            var hrow = sheet.Rows[headerRow];
            for (int c = 0; c < sheet.Columns.Count; c++)
            {
                var cell = hrow[c]?.ToString()?.Trim().ToLower() ?? "";
                if (codeCol < 0 && (cell is "#" or "ref" or "item" or "id" || cell.Contains("requirement") && cell.Length < 20))
                    codeCol = c;
                else if (descCol < 0 && (cell.Contains("description") || cell.Contains("requirement") || cell.Contains("desc")))
                    descCol = c;
                else if (l1Col < 0 && (cell == "l1" || cell == "level 1" || cell == "level1" || cell == "1"))
                    l1Col = c;
                else if (l2Col < 0 && (cell == "l2" || cell == "level 2" || cell == "level2" || cell == "2"))
                    l2Col = c;
                else if (l3Col < 0 && (cell == "l3" || cell == "level 3" || cell == "level3" || cell == "3"))
                    l3Col = c;
                else if (cweCol < 0 && cell.Contains("cwe"))
                    cweCol = c;
            }
        }

        // Fallback: assume ASVS standard column order: code, description, L1, L2, L3, CWE
        if (codeCol < 0) codeCol = 0;
        if (descCol < 0) descCol = 1;
        if (l1Col < 0 && sheet.Columns.Count > 2) l1Col = 2;
        if (l2Col < 0 && sheet.Columns.Count > 3) l2Col = 3;
        if (l3Col < 0 && sheet.Columns.Count > 4) l3Col = 4;
        if (cweCol < 0 && sheet.Columns.Count > 5) cweCol = 5;

        int catCount = 0, subCount = 0, itemCount = 0;
        Category? currentCategory = null;
        SubCategory? currentSubCat = null;

        int startRow = headerRow >= 0 ? headerRow + 1 : 0;

        for (int r = startRow; r < sheet.Rows.Count; r++)
        {
            var row = sheet.Rows[r];
            var code = row[codeCol]?.ToString()?.Trim() ?? "";
            var desc = descCol >= 0 && descCol < sheet.Columns.Count ? row[descCol]?.ToString()?.Trim() ?? "" : "";

            if (string.IsNullOrWhiteSpace(code)) continue;

            // Skip rows where code doesn't look like a V-code
            if (!System.Text.RegularExpressions.Regex.IsMatch(code, @"^V\d+"))
                continue;

            var parts = code.Split('.');

            if (parts.Length == 1)
            {
                // Category (e.g., V1)
                catCount++;
                currentCategory = new Category
                {
                    StandardId = standardId,
                    CategoryCode = code,
                    Name = string.IsNullOrEmpty(desc) ? GetCategoryName(code) : desc,
                    SortOrder = catCount
                };
                _db.Categories.Add(currentCategory);
                await _db.SaveChangesAsync();
                currentSubCat = null;
            }
            else if (parts.Length == 2)
            {
                // SubCategory (e.g., V1.1)
                if (currentCategory == null)
                {
                    catCount++;
                    var catCode = parts[0];
                    currentCategory = new Category
                    {
                        StandardId = standardId,
                        CategoryCode = catCode,
                        Name = GetCategoryName(catCode),
                        SortOrder = catCount
                    };
                    _db.Categories.Add(currentCategory);
                    await _db.SaveChangesAsync();
                }
                subCount++;
                currentSubCat = new SubCategory
                {
                    CategoryId = currentCategory.Id,
                    SubCategoryCode = code,
                    Name = string.IsNullOrEmpty(desc) ? code : desc,
                    SortOrder = subCount
                };
                _db.SubCategories.Add(currentSubCat);
                await _db.SaveChangesAsync();
            }
            else if (parts.Length >= 3)
            {
                // Item (e.g., V1.1.1)
                if (currentCategory == null)
                {
                    catCount++;
                    var catCode = parts[0];
                    currentCategory = new Category
                    {
                        StandardId = standardId,
                        CategoryCode = catCode,
                        Name = GetCategoryName(catCode),
                        SortOrder = catCount
                    };
                    _db.Categories.Add(currentCategory);
                    await _db.SaveChangesAsync();
                }
                if (currentSubCat == null || currentSubCat.SubCategoryCode != $"{parts[0]}.{parts[1]}")
                {
                    subCount++;
                    currentSubCat = new SubCategory
                    {
                        CategoryId = currentCategory.Id,
                        SubCategoryCode = $"{parts[0]}.{parts[1]}",
                        Name = $"{parts[0]}.{parts[1]}",
                        SortOrder = subCount
                    };
                    _db.SubCategories.Add(currentSubCat);
                    await _db.SaveChangesAsync();
                }

                itemCount++;
                var vi = new VerificationItem
                {
                    SubCategoryId = currentSubCat.Id,
                    ItemCode = code,
                    Description = string.IsNullOrEmpty(desc) ? code : desc,
                    Level1 = l1Col >= 0 && IsTruthy(row[l1Col]?.ToString()),
                    Level2 = l2Col >= 0 && IsTruthy(row[l2Col]?.ToString()),
                    Level3 = l3Col >= 0 && IsTruthy(row[l3Col]?.ToString()),
                    CWE = cweCol >= 0 && cweCol < sheet.Columns.Count ? CleanCWE(row[cweCol]?.ToString()) : null,
                    SortOrder = itemCount
                };
                _db.VerificationItems.Add(vi);

                if (itemCount % 50 == 0)
                    await _db.SaveChangesAsync();
            }
        }
        await _db.SaveChangesAsync();
        return (catCount, subCount, itemCount);
    }

    private static bool IsTruthy(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        return value.Trim() is "1" or "X" or "x" or "✓" or "true" or "yes" or "TRUE" or "YES";
    }

    private static string? CleanCWE(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var cleaned = value.Replace("CWE-", "").Replace("CWE ", "").Trim();
        return string.IsNullOrEmpty(cleaned) ? null : cleaned;
    }

    private static string GetCategoryName(string code) => code switch
    {
        "V1" => "Architecture, Design and Threat Modeling",
        "V2" => "Authentication",
        "V3" => "Session Management",
        "V4" => "Access Control",
        "V5" => "Validation, Sanitization and Encoding",
        "V6" => "Stored Cryptography",
        "V7" => "Error Handling and Logging",
        "V8" => "Data Protection",
        "V9" => "Communication",
        "V10" => "Malicious Code",
        "V11" => "Business Logic",
        "V12" => "Files and Resources",
        "V13" => "API and Web Service",
        "V14" => "Configuration",
        _ => code
    };
}
