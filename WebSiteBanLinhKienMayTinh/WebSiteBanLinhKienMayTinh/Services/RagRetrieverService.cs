using WebSiteBanLinhKienMayTinh.Models.Chat;

namespace WebSiteBanLinhKienMayTinh.Services;

public class RagRetrieverService : IRagRetrieverService
{
    private readonly IProductKnowledgeService _knowledge;
    private readonly IConfiguration _configuration;

    public RagRetrieverService(IProductKnowledgeService knowledge, IConfiguration configuration)
    {
        _knowledge = knowledge;
        _configuration = configuration;
    }

    public async Task<List<ProductKnowledgeDoc>> RetrieveAsync(string query, int topK = 5)
    {
        topK = _configuration.GetValue("Chatbot:MaxRetrievedDocs", topK);
        var index = await _knowledge.GetIndexAsync();
        var docs = index.Documents;
        if (docs.Count == 0) return new List<ProductKnowledgeDoc>();

        var queryTokens = RagTextHelper.Tokenize(query);
        var queryVec = RagTextHelper.BuildTfIdfVector(queryTokens, index.Idf, index.Vocabulary);

        var scored = docs
            .Where(d => d.MaProduct > 0)
            .Select(doc =>
            {
                var cosine = RagTextHelper.CosineSimilarity(queryVec, doc.Vector);
                var overlap = queryTokens.Count(t =>
                    doc.TenProduct.Contains(t, StringComparison.OrdinalIgnoreCase) ||
                    doc.TenCategory.Contains(t, StringComparison.OrdinalIgnoreCase) ||
                    doc.TenBrand.Contains(t, StringComparison.OrdinalIgnoreCase) ||
                    doc.MoTa.Contains(t, StringComparison.OrdinalIgnoreCase));
                var score = cosine + overlap * 0.15;
                return (doc, score);
            })
            .OrderByDescending(x => x.score)
            .Take(topK)
            .Select(x => x.doc)
            .ToList();

        if (scored.Count == 0)
            return docs.Where(d => d.MaProduct > 0).Take(topK).ToList();

        return scored;
    }
}