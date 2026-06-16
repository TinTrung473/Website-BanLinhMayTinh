using WebSiteBanLinhKienMayTinh.Models.Chat;

namespace WebSiteBanLinhKienMayTinh.Services;

public interface IProductKnowledgeService
{
    Task<RagIndex> GetIndexAsync();
    Task RefreshAsync();
}