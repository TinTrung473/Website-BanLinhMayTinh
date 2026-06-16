using WebSiteBanLinhKienMayTinh.Models.Chat;

namespace WebSiteBanLinhKienMayTinh.Services;

public interface IChatbotService
{
    Task<ChatResponse> AskAsync(string message, List<ChatMessage> history);
}