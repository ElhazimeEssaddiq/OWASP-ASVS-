using System.Xml.Linq;
using SecurityNorms.Data;
using SecurityNorms.Models;

namespace SecurityNorms.Services;

public class XmlImportResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public int CategoriesImported { get; set; }
    public int SubCategoriesImported { get; set; }
    public int ItemsImported { get; set; }
}

public class XmlImportService
{
    private readonly ApplicationDbContext _db;

    public XmlImportService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<XmlImportResult> ImportAsync(Stream xmlStream, string standardName, string version, string? description, string userId)
    {
        try
        {
            var doc = XDocument.Load(xmlStream);
            var root = doc.Root!;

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

            // Try ASVS 4.x format: <ASVS><Requirements><Requirement chapter="V1" ...>
            var chapters = root.Descendants("Requirement")
                .Where(e => e.Attribute("chapter") != null || e.Attribute("section") == null)
                .ToList();

            // Try hierarchical chapter/section/item format
            var chapterElements = root.Descendants()
                .Where(e => e.Name.LocalName.Equals("chapter", StringComparison.OrdinalIgnoreCase) ||
                            e.Name.LocalName.Equals("Chapter", StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (chapterElements.Count > 0)
            {
                (catCount, subCount, itemCount) = await ImportHierarchicalFormat(standard.Id, chapterElements);
            }
            else
            {
                (catCount, subCount, itemCount) = await ImportFlatFormat(standard.Id, root);
            }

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

    private async Task<(int cats, int subs, int items)> ImportHierarchicalFormat(int standardId, List<XElement> chapterElements)
    {
        int cats = 0, subs = 0, items = 0;

        foreach (var chapterEl in chapterElements)
        {
            cats++;
            var category = new Category
            {
                StandardId = standardId,
                CategoryCode = chapterEl.Attribute("id")?.Value ?? chapterEl.Attribute("ref")?.Value ?? $"V{cats}",
                Name = chapterEl.Attribute("name")?.Value ?? chapterEl.Element("name")?.Value ?? $"Category {cats}",
                Description = chapterEl.Attribute("description")?.Value,
                SortOrder = cats
            };
            _db.Categories.Add(category);
            await _db.SaveChangesAsync();

            var sectionElements = chapterEl.Elements()
                .Where(e => e.Name.LocalName.Equals("section", StringComparison.OrdinalIgnoreCase) ||
                            e.Name.LocalName.Equals("Section", StringComparison.OrdinalIgnoreCase))
                .ToList();

            foreach (var sectionEl in sectionElements)
            {
                subs++;
                var subCat = new SubCategory
                {
                    CategoryId = category.Id,
                    SubCategoryCode = sectionEl.Attribute("id")?.Value ?? sectionEl.Attribute("ref")?.Value ?? $"{category.CategoryCode}.{subs}",
                    Name = sectionEl.Attribute("name")?.Value ?? sectionEl.Element("name")?.Value ?? $"SubCategory {subs}",
                    Description = sectionEl.Attribute("description")?.Value,
                    SortOrder = subs
                };
                _db.SubCategories.Add(subCat);
                await _db.SaveChangesAsync();

                var itemElements = sectionEl.Elements()
                    .Where(e => e.Name.LocalName.Equals("requirement", StringComparison.OrdinalIgnoreCase) ||
                                e.Name.LocalName.Equals("item", StringComparison.OrdinalIgnoreCase) ||
                                e.Name.LocalName.Equals("Requirement", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                foreach (var itemEl in itemElements)
                {
                    items++;
                    var vi = BuildVerificationItem(subCat.Id, itemEl, items);
                    _db.VerificationItems.Add(vi);
                }
                await _db.SaveChangesAsync();
            }
        }

        return (cats, subs, items);
    }

    private async Task<(int cats, int subs, int items)> ImportFlatFormat(int standardId, XElement root)
    {
        int cats = 0, subs = 0, items = 0;

        var allReqs = root.Descendants()
            .Where(e => e.Name.LocalName.Equals("requirement", StringComparison.OrdinalIgnoreCase) ||
                        e.Name.LocalName.Equals("item", StringComparison.OrdinalIgnoreCase))
            .ToList();

        var grouped = allReqs
            .Select(e => new
            {
                Element = e,
                Ref = e.Attribute("ref")?.Value ?? e.Attribute("id")?.Value ?? string.Empty,
                Desc = e.Attribute("description")?.Value ?? e.Attribute("name")?.Value ?? e.Value,
                L1 = ParseBool(e.Attribute("level1")?.Value),
                L2 = ParseBool(e.Attribute("level2")?.Value),
                L3 = ParseBool(e.Attribute("level3")?.Value),
                CWE = e.Attribute("cwe")?.Value ?? e.Attribute("CWE")?.Value,
                ChapterCode = GetChapterCode(e.Attribute("ref")?.Value ?? e.Attribute("id")?.Value ?? ""),
                SectionCode = GetSectionCode(e.Attribute("ref")?.Value ?? e.Attribute("id")?.Value ?? "")
            })
            .GroupBy(x => x.ChapterCode)
            .ToList();

        foreach (var chapterGroup in grouped)
        {
            cats++;
            var category = new Category
            {
                StandardId = standardId,
                CategoryCode = chapterGroup.Key,
                Name = GetCategoryName(chapterGroup.Key),
                SortOrder = cats
            };
            _db.Categories.Add(category);
            await _db.SaveChangesAsync();

            foreach (var sectionGroup in chapterGroup.GroupBy(x => x.SectionCode))
            {
                subs++;
                var subCat = new SubCategory
                {
                    CategoryId = category.Id,
                    SubCategoryCode = sectionGroup.Key,
                    Name = sectionGroup.Key,
                    SortOrder = subs
                };
                _db.SubCategories.Add(subCat);
                await _db.SaveChangesAsync();

                foreach (var req in sectionGroup)
                {
                    items++;
                    var vi = new VerificationItem
                    {
                        SubCategoryId = subCat.Id,
                        ItemCode = req.Ref,
                        Description = string.IsNullOrWhiteSpace(req.Desc) ? req.Ref : req.Desc,
                        Level1 = req.L1,
                        Level2 = req.L2,
                        Level3 = req.L3,
                        CWE = req.CWE,
                        SortOrder = items
                    };
                    _db.VerificationItems.Add(vi);
                }
                await _db.SaveChangesAsync();
            }
        }

        return (cats, subs, items);
    }

    private static VerificationItem BuildVerificationItem(int subCatId, XElement el, int sort)
    {
        return new VerificationItem
        {
            SubCategoryId = subCatId,
            ItemCode = el.Attribute("ref")?.Value ?? el.Attribute("id")?.Value ?? $"Item{sort}",
            Description = el.Attribute("description")?.Value ?? el.Attribute("name")?.Value ?? el.Value,
            Level1 = ParseBool(el.Attribute("level1")?.Value),
            Level2 = ParseBool(el.Attribute("level2")?.Value),
            Level3 = ParseBool(el.Attribute("level3")?.Value),
            CWE = el.Attribute("cwe")?.Value ?? el.Attribute("CWE")?.Value,
            SortOrder = sort
        };
    }

    private static bool ParseBool(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        return value.Equals("true", StringComparison.OrdinalIgnoreCase) ||
               value.Equals("1", StringComparison.OrdinalIgnoreCase) ||
               value.Equals("X", StringComparison.OrdinalIgnoreCase) ||
               value.Equals("yes", StringComparison.OrdinalIgnoreCase);
    }

    private static string GetChapterCode(string itemCode)
    {
        if (string.IsNullOrWhiteSpace(itemCode)) return "V0";
        var parts = itemCode.Split('.');
        return parts.Length >= 1 ? parts[0] : "V0";
    }

    private static string GetSectionCode(string itemCode)
    {
        if (string.IsNullOrWhiteSpace(itemCode)) return "V0.0";
        var parts = itemCode.Split('.');
        return parts.Length >= 2 ? $"{parts[0]}.{parts[1]}" : parts[0];
    }

    private static string GetCategoryName(string code)
    {
        return code switch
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
}
