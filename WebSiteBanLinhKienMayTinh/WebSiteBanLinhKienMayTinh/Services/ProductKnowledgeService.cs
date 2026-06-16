using Microsoft.Data.SqlClient;
using WebSiteBanLinhKienMayTinh.Models.Chat;

namespace WebSiteBanLinhKienMayTinh.Services;

public class ProductKnowledgeService : IProductKnowledgeService
{
    private readonly string _connectionString;
    private readonly ILogger<ProductKnowledgeService> _logger;
    private RagIndex _index = new();
    private readonly SemaphoreSlim _lock = new(1, 1);
    private DateTime _lastRefresh = DateTime.MinValue;

    public ProductKnowledgeService(IConfiguration configuration, ILogger<ProductKnowledgeService> logger)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Server=DESKTOP-U98Q5F2;Database=WebsiteBanLinhKienMayTinh;Trusted_Connection=True;TrustServerCertificate=True;";
        _logger = logger;
    }

    public async Task<RagIndex> GetIndexAsync()
    {
        if (_index.Documents.Count == 0 || DateTime.UtcNow - _lastRefresh > TimeSpan.FromMinutes(10))
            await RefreshAsync();
        return _index;
    }

    public async Task RefreshAsync()
    {
        await _lock.WaitAsync();
        try
        {
            var docs = new List<ProductKnowledgeDoc>();

            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();

            const string sql = @"
                SELECT p.MaProduct, p.TenProduct, c.TenCategory, b.TenBrand,
                       p.Gia, p.SoLuongTon, ISNULL(p.MoTa, N'')
                FROM Products p
                INNER JOIN Categories c ON p.MaCategory = c.MaCategory
                INNER JOIN Brands b ON p.MaBrand = b.MaBrand
                WHERE p.TrangThai = N'Active'";

            await using var cmd = new SqlCommand(sql, conn);
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var doc = new ProductKnowledgeDoc
                {
                    MaProduct = reader.GetInt32(0),
                    TenProduct = reader.GetString(1),
                    TenCategory = reader.GetString(2),
                    TenBrand = reader.GetString(3),
                    Gia = reader.GetDecimal(4),
                    SoLuongTon = reader.GetInt32(5),
                    MoTa = reader.GetString(6)
                };
                doc.Content = $"Sản phẩm: {doc.TenProduct}. Danh mục: {doc.TenCategory}. Hãng: {doc.TenBrand}. " +
                              $"Giá: {doc.Gia:N0} VND. Tồn kho: {doc.SoLuongTon}. Mô tả: {doc.MoTa}";
                docs.Add(doc);
            }

            // Thêm tài liệu danh mục
            await reader.CloseAsync();
            await using var catCmd = new SqlCommand("SELECT TenCategory, ISNULL(MoTa,N'') FROM Categories", conn);
            await using var catReader = await catCmd.ExecuteReaderAsync();
            while (await catReader.ReadAsync())
            {
                docs.Add(new ProductKnowledgeDoc
                {
                    MaProduct = 0,
                    TenProduct = catReader.GetString(0),
                    TenCategory = catReader.GetString(0),
                    Content = $"Danh mục linh kiện: {catReader.GetString(0)}. {catReader.GetString(1)}"
                });
            }

            _index = BuildIndex(docs);
            _lastRefresh = DateTime.UtcNow;
            _logger.LogInformation("RAG knowledge index refreshed: {Count} documents", docs.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to refresh product knowledge");
            if (_index.Documents.Count == 0)
                _index = BuildIndex(GetFallbackDocs());
        }
        finally
        {
            _lock.Release();
        }
    }

    private static RagIndex BuildIndex(List<ProductKnowledgeDoc> docs)
    {
        var docCount = docs.Count;
        var df = new Dictionary<string, double>();
        foreach (var doc in docs)
        {
            foreach (var term in RagTextHelper.Tokenize(doc.Content).Distinct())
                df[term] = df.GetValueOrDefault(term) + 1;
        }

        var idf = df.ToDictionary(
            kv => kv.Key,
            kv => Math.Log((docCount + 1.0) / (kv.Value + 1.0)) + 1.0);

        var vocabulary = idf.Keys.OrderBy(k => k).ToList();

        foreach (var doc in docs)
        {
            var tokens = RagTextHelper.Tokenize(doc.Content);
            doc.Vector = RagTextHelper.BuildTfIdfVector(tokens, idf, vocabulary);
        }

        return new RagIndex { Documents = docs, Vocabulary = vocabulary, Idf = idf };
    }

    private static List<ProductKnowledgeDoc> GetFallbackDocs()
    {
        return new List<ProductKnowledgeDoc>
        {
            new() { MaProduct = 1, TenProduct = "CPU Intel Core i5", TenCategory = "CPU", TenBrand = "Intel",
                Gia = 4490000, SoLuongTon = 35, MoTa = "CPU tầm trung gaming",
                Content = "CPU Intel Core i5 gaming văn phòng giá 4490000" },
            new() { MaProduct = 11, TenProduct = "RTX 4060", TenCategory = "VGA", TenBrand = "ASUS",
                Gia = 8490000, SoLuongTon = 20, MoTa = "Card đồ họa RTX 4060",
                Content = "Card đồ họa RTX 4060 gaming 1080p" }
        };
    }
}