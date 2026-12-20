using System.Text.Json.Serialization;

namespace YMH219Chatbot.Models;

/// <summary>
/// Konuşmadaki tek bir mesajı temsil eder.
/// Rol: "system" (sistem talimatı), "user" (kullanıcı) veya "assistant" (bot).
/// </summary>
public class Mesaj
{
    [JsonPropertyName("role")]
    public string Rol { get; set; } = "user";

    [JsonPropertyName("content")]
    public string Icerik { get; set; } = "";

    public Mesaj() { }

    public Mesaj(string rol, string icerik)
    {
        Rol = rol;
        Icerik = icerik;
    }
}
