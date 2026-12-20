using System.Text.Json.Serialization;

namespace YMH219Chatbot.Models;

/// <summary>Ollama /api/chat isteğinin JSON gövdesi.</summary>
public class OllamaSohbetIstegi
{
    [JsonPropertyName("model")]
    public string Model { get; set; } = "";

    [JsonPropertyName("messages")]
    public List<Mesaj> Mesajlar { get; set; } = new();

    // Yanıtı parça parça değil, tek seferde almak için false
    [JsonPropertyName("stream")]
    public bool Stream { get; set; } = false;
}

/// <summary>Ollama /api/chat yanıtı.</summary>
public class OllamaSohbetYaniti
{
    [JsonPropertyName("model")]
    public string? Model { get; set; }

    [JsonPropertyName("message")]
    public Mesaj? Mesaj { get; set; }

    [JsonPropertyName("done")]
    public bool Bitti { get; set; }

    [JsonPropertyName("error")]
    public string? Hata { get; set; }
}

/// <summary>Ollama /api/tags yanıtı (yüklü modellerin listesi).</summary>
public class OllamaModelListesi
{
    [JsonPropertyName("models")]
    public List<OllamaModelBilgisi> Modeller { get; set; } = new();
}

public class OllamaModelBilgisi
{
    [JsonPropertyName("name")]
    public string Ad { get; set; } = "";
}
