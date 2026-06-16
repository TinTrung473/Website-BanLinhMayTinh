using WebSiteBanLinhKienMayTinh.Models.Chat;

namespace WebSiteBanLinhKienMayTinh.Services;

public interface IRagRetrieverService
{
    Task<List<ProductKnowledgeDoc>> RetrieveAsync(string query, int topK = 5);
}