using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using WebSiteBanLinhKienMayTinh.Models.Chat;
using WebSiteBanLinhKienMayTinh.Services;

namespace WebSiteBanLinhKienMayTinh.Controllers;

[IgnoreAntiforgeryToken]
public class ChatbotController : Controller
{
    private const string SessionKey = "ChatHistory";
    private readonly IChatbotService _chatbot;
    private readonly IConfiguration _configuration;

    public ChatbotController(IChatbotService chatbot, IConfiguration configuration)
    {
        _chatbot = chatbot;
        _configuration = configuration;
    }

    [HttpPost]
    public async Task<IActionResult> Send([FromBody] ChatRequest request)
    {
        if (!_configuration.GetValue("Chatbot:Enabled", true))
            return Json(new ChatResponse { Reply = "Chatbot đang tắt." });

        if (string.IsNullOrWhiteSpace(request.Message))
            return Json(new ChatResponse { Reply = "Vui lòng nhập câu hỏi." });

        var history = GetHistory();
        var response = await _chatbot.AskAsync(request.Message.Trim(), history);

        history.Add(new ChatMessage { Role = "user", Content = request.Message.Trim() });
        history.Add(new ChatMessage { Role = "assistant", Content = response.Reply });
        SaveHistory(history);

        return Json(response);
    }

    [HttpPost]
    public IActionResult Clear()
    {
        HttpContext.Session.Remove(SessionKey);
        return Json(new { ok = true });
    }

    [HttpGet]
    public IActionResult Welcome()
    {
        var msg = _configuration["Chatbot:WelcomeMessage"]
            ?? "Xin chào! Tôi là trợ lý RAG của LinhKienPC. Hỏi tôi về CPU, VGA, RAM, SSD... để được tư vấn mua hàng!";
        return Json(new { message = msg });
    }

    private List<ChatMessage> GetHistory()
    {
        var json = HttpContext.Session.GetString(SessionKey);
        if (string.IsNullOrEmpty(json)) return new List<ChatMessage>();
        return JsonSerializer.Deserialize<List<ChatMessage>>(json) ?? new List<ChatMessage>();
    }

    private void SaveHistory(List<ChatMessage> history)
    {
        var trimmed = history.TakeLast(20).ToList();
        HttpContext.Session.SetString(SessionKey, JsonSerializer.Serialize(trimmed));
    }
}