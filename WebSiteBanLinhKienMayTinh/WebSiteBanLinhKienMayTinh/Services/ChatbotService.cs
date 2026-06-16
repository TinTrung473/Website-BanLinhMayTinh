using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using WebSiteBanLinhKienMayTinh.Models.Chat;

namespace WebSiteBanLinhKienMayTinh.Services;

public class ChatbotService : IChatbotService
{
    private readonly IRagRetrieverService _retriever;
    private readonly IConfiguration _configuration;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<ChatbotService> _logger;

    public ChatbotService(
        IRagRetrieverService retriever,
        IConfiguration configuration,
        IHttpClientFactory httpClientFactory,
        ILogger<ChatbotService> logger)
    {
        _retriever = retriever;
        _configuration = configuration;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task<ChatResponse> AskAsync(string message, List<ChatMessage> history)
    {
        var retrieved = await _retriever.RetrieveAsync(message);
        var context = string.Join("\n", retrieved.Select((d, i) =>
            $"[{i + 1}] {d.TenProduct} | {d.TenCategory} | {d.TenBrand} | Giá: {d.Gia:N0}đ | Còn: {d.SoLuongTon} | {d.MoTa} | Link: /Home/Product/{d.MaProduct}"));

        var apiKey = _configuration["Chatbot:OpenAI:ApiKey"];
        var useLlm = _configuration.GetValue("Chatbot:UseLlmWhenApiKeyConfigured", true)
                     && !string.IsNullOrWhiteSpace(apiKey);

        string reply;
        if (useLlm)
        {
            try
            {
                reply = await CallLlmAsync(message, context, history, apiKey!);
                return new ChatResponse
                {
                    Reply = reply,
                    SuggestedProducts = retrieved.Select(d => d.TenProduct).Distinct().Take(3).ToList(),
                    UsedLlm = true
                };
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "LLM call failed, using RAG fallback");
            }
        }

        reply = BuildRagReply(message, retrieved);
        return new ChatResponse
        {
            Reply = reply,
            SuggestedProducts = retrieved.Select(d => d.TenProduct).Distinct().Take(3).ToList(),
            UsedLlm = false
        };
    }

    private async Task<string> CallLlmAsync(string message, string context, List<ChatMessage> history, string apiKey)
    {
        var endpoint = _configuration["Chatbot:OpenAI:Endpoint"] ?? "https://api.openai.com/v1/chat/completions";
        var model = _configuration["Chatbot:OpenAI:Model"] ?? "gpt-4o-mini";

        var systemPrompt = """
            Bạn là trợ lý AI của cửa hàng LinhKienPC - chuyên tư vấn mua linh kiện máy tính (CPU, VGA, RAM, SSD, Mainboard...).
            CHỈ trả lời dựa trên ngữ cảnh sản phẩm được cung cấp bên dưới. Nếu không có thông tin, hãy nói rõ và gợi ý liên hệ hotline 1900 1234.
            Trả lời bằng tiếng Việt, ngắn gọn, thân thiện. Gợi ý sản phẩm kèm giá và link /Home/Product/{id}.
            Ngữ cảnh RAG:
            """ + context;

        var messages = new List<object> { new { role = "system", content = systemPrompt } };
        foreach (var h in history.TakeLast(6))
            messages.Add(new { role = h.Role, content = h.Content });
        messages.Add(new { role = "user", content = message });

        var payload = new { model, messages, temperature = 0.4, max_tokens = 600 };
        var client = _httpClientFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        var response = await client.PostAsync(endpoint,
            new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json"));
        response.EnsureSuccessStatusCode();

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString()
               ?? BuildRagReply(message, new List<ProductKnowledgeDoc>());
    }

    private static string BuildRagReply(string message, List<ProductKnowledgeDoc> products)
    {
        var lower = message.ToLowerInvariant();
        var sb = new StringBuilder();

        if (lower.Contains("chào") || lower.Contains("hello") || lower.Contains("xin chào"))
            sb.AppendLine("Xin chào! Tôi là trợ lý RAG của LinhKienPC, sẵn sàng tư vấn linh kiện máy tính cho bạn.");
        else
            sb.AppendLine("Dựa trên cơ sở tri thức sản phẩm (RAG), tôi gợi ý cho bạn:");

        if (products.Count == 0)
        {
            sb.AppendLine("\nHiện chưa tìm thấy sản phẩm phù hợp. Bạn thử hỏi cụ thể hơn, ví dụ: \"CPU gaming 5 triệu\", \"VGA RTX 4060\", \"RAM 16GB\".");
            sb.AppendLine("\nHotline hỗ trợ: **1900 1234**");
            return sb.ToString();
        }

        sb.AppendLine();
        for (int i = 0; i < products.Count; i++)
        {
            var p = products[i];
            var advice = GetAdvice(p, lower);
            sb.AppendLine($"**{i + 1}. {p.TenProduct}** ({p.TenBrand})");
            sb.AppendLine($"   - Danh mục: {p.TenCategory}");
            sb.AppendLine($"   - Giá: {p.Gia:N0} đ | Còn: {p.SoLuongTon} sp");
            if (!string.IsNullOrWhiteSpace(advice)) sb.AppendLine($"   - Gợi ý: {advice}");
            sb.AppendLine($"   - [Xem chi tiết](/Home/Product/{p.MaProduct})");
            sb.AppendLine();
        }

        sb.AppendLine("Bạn cần build PC theo ngân sách? Hãy cho tôi biết mục đích (gaming/văn phòng) và số tiền dự kiến.");
        return sb.ToString();
    }

    private static string GetAdvice(ProductKnowledgeDoc p, string query)
    {
        if (query.Contains("game") || query.Contains("gaming"))
        {
            if (p.TenCategory.Contains("VGA") || p.TenCategory.Contains("Card"))
                return "Phù hợp build PC gaming, cân nhắc kết hợp PSU đủ công suất.";
            if (p.TenCategory.Contains("CPU"))
                return "CPU tốt cho gaming, nên ghép VGA tương ứng ngân sách.";
        }
        if (query.Contains("văn phòng") || query.Contains("van phong"))
            return "Đủ dùng cho văn phòng, duyệt web và làm việc nhẹ.";
        if (query.Contains("rẻ") || query.Contains("giá tốt") || query.Contains("budget"))
            return "Mức giá tốt trong phân khúc, phù hợp tiết kiệm chi phí.";
        if (p.SoLuongTon <= 5)
            return "Số lượng còn ít, nên đặt sớm.";
        return p.MoTa.Length > 80 ? p.MoTa[..80] + "..." : p.MoTa;
    }
}