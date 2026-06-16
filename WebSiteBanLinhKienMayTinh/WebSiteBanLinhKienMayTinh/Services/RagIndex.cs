using WebSiteBanLinhKienMayTinh.Models.Chat;

namespace WebSiteBanLinhKienMayTinh.Services;

public class RagIndex
{
    public List<ProductKnowledgeDoc> Documents { get; set; } = new();
    public List<string> Vocabulary { get; set; } = new();
    public Dictionary<string, double> Idf { get; set; } = new();
}