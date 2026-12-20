namespace YMH219Chatbot.Services;

/// <summary>
/// ChatServisi içinde oluşan hataları kullanıcıya anlaşılır bir mesajla
/// iletmek için kullanılan özel istisna sınıfı.
/// </summary>
public class ChatServisiException : Exception
{
    public ChatServisiException(string mesaj, Exception? icHata = null)
        : base(mesaj, icHata) { }
}
