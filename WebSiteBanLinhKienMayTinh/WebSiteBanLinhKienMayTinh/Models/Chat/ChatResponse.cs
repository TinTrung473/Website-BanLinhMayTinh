namespace WebSiteBanLinhKienMayTinh.Models.Chat;

public class ChatResponse
{
    public string Reply { get; set; } = string.Empty;
    public List<string> SuggestedProducts { get; set; } = new();
    public bool UsedLlm { get; set; }
}