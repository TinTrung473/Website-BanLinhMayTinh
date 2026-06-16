using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace WebSiteBanLinhKienMayTinh.Services;

public static class RagTextHelper
{
    private static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "va", "và", "la", "là", "cua", "của", "cho", "mot", "một", "cai", "cái",
        "co", "có", "khong", "không", "nào", "gi", "gì", "bao", "nhieu", "nhiêu",
        "the", "thế", "này", "đó", "nên", "mua", "can", "cần", "tu", "tư", "vấn",
        "san", "sản", "pham", "phẩm", "xin", "chao", "hello", "hi", "ban", "bạn",
        "toi", "tôi", "muon", "muốn", "tim", "tìm", "giup", "giúp", "ve", "về",
        "the", "theo", "nhu", "như", "hay", "hoac", "hoặc", "voi", "với", "duoc", "được"
    };

    public static string Normalize(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;
        var lower = text.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var c in lower)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        }
        return Regex.Replace(sb.ToString(), @"[^a-z0-9àáạảãâầấậẩẫăằắặẳẵèéẹẻẽêềếệểễìíịỉĩòóọỏõôồốộổỗơờớợởỡùúụủũưừứựửữỳýỵỷỹđ\s]", " ");
    }

    public static List<string> Tokenize(string text)
    {
        var normalized = Normalize(text);
        return normalized
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(t => t.Length > 1 && !StopWords.Contains(t))
            .ToList();
    }

    public static double[] BuildTfIdfVector(List<string> tokens, Dictionary<string, double> idf, List<string> vocabulary)
    {
        var vec = new double[vocabulary.Count];
        if (tokens.Count == 0) return vec;

        var tf = tokens.GroupBy(t => t).ToDictionary(g => g.Key, g => (double)g.Count() / tokens.Count);
        for (int i = 0; i < vocabulary.Count; i++)
        {
            var term = vocabulary[i];
            if (tf.TryGetValue(term, out var tfVal) && idf.TryGetValue(term, out var idfVal))
                vec[i] = tfVal * idfVal;
        }
        return vec;
    }

    public static double CosineSimilarity(double[] a, double[] b)
    {
        if (a.Length != b.Length || a.Length == 0) return 0;
        double dot = 0, magA = 0, magB = 0;
        for (int i = 0; i < a.Length; i++)
        {
            dot += a[i] * b[i];
            magA += a[i] * a[i];
            magB += b[i] * b[i];
        }
        if (magA == 0 || magB == 0) return 0;
        return dot / (Math.Sqrt(magA) * Math.Sqrt(magB));
    }
}