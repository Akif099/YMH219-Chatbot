using System.Net.Http.Json;
using System.Text.Json;
using YMH219Chatbot.Models;

namespace YMH219Chatbot.Services;

/// <summary>
/// Sohbet mantığını kapsülleyen servis sınıfı.
/// - Ollama'ya HttpClient ile POST isteği gönderir (async/await)
/// - Konuşma geçmişini List&lt;Mesaj&gt; içinde tutar (bağlam yönetimi)
/// - Geçmişi dosyaya kaydeder / dosyadan okur
/// - Hataları ChatServisiException'a çevirir
/// </summary>
public class ChatServisi : IDisposable
{
    private readonly HttpClient _http;
    private readonly List<Mesaj> _gecmis = new();
    private static readonly JsonSerializerOptions JsonAyar = new() { WriteIndented = true };

    public string Model { get; set; }
    public string SistemTalimati { get; set; }

    /// <summary>Geçmişin dışarıdan sadece okunabilir görünümü.</summary>
    public IReadOnlyList<Mesaj> Gecmis => _gecmis.AsReadOnly();

    public ChatServisi(string sunucuAdresi = "http://localhost:11434",
                       string model = "llama3.2",
                       string sistemTalimati = "Sen yardımsever bir ders asistanısın. Türkçe ve kısa cevap ver.")
    {
        _http = new HttpClient
        {
            BaseAddress = new Uri(sunucuAdresi),
            Timeout = TimeSpan.FromMinutes(3) // yerel modeller yavaş olabilir
        };
        Model = model;
        SistemTalimati = sistemTalimati;
    }

    /// <summary>
    /// Kullanıcı mesajını geçmişe ekler, tüm geçmişi modele gönderir
    /// ve botun yanıtını döndürür.
    /// </summary>
    public async Task<string> MesajGonderAsync(string kullaniciMesaji, CancellationToken iptal = default)
    {
        if (string.IsNullOrWhiteSpace(kullaniciMesaji))
            throw new ArgumentException("Mesaj boş olamaz.", nameof(kullaniciMesaji));

        var kullanici = new Mesaj("user", kullaniciMesaji.Trim());
        _gecmis.Add(kullanici);

        // Sistem talimatı + tüm geçmiş => modelin bağlamı
        var istek = new OllamaSohbetIstegi { Model = Model, Stream = false };
        if (!string.IsNullOrWhiteSpace(SistemTalimati))
            istek.Mesajlar.Add(new Mesaj("system", SistemTalimati));
        istek.Mesajlar.AddRange(_gecmis);

        try
        {
            using var yanit = await _http.PostAsJsonAsync("/api/chat", istek, iptal);
            var govde = await yanit.Content.ReadAsStringAsync(iptal);

            if (!yanit.IsSuccessStatusCode)
            {
                string detay = govde;
                try { detay = JsonSerializer.Deserialize<OllamaSohbetYaniti>(govde)?.Hata ?? govde; } catch { }
                throw new ChatServisiException($"Sunucu hata döndürdü ({(int)yanit.StatusCode}): {detay}");
            }

            var sonuc = JsonSerializer.Deserialize<OllamaSohbetYaniti>(govde);
            var cevap = sonuc?.Mesaj?.Icerik;
            if (string.IsNullOrWhiteSpace(cevap))
                throw new ChatServisiException("Modelden boş yanıt geldi.");

            _gecmis.Add(new Mesaj("assistant", cevap.Trim()));
            return cevap.Trim();
        }
        catch (Exception ex)
        {
            // Başarısız mesajı geçmişten çıkar ki bağlam bozulmasın
            _gecmis.Remove(kullanici);

            throw ex switch
            {
                ChatServisiException => ex,
                HttpRequestException => new ChatServisiException(
                    "Ollama servisine bağlanılamadı. Ollama'nın kurulu ve çalışır durumda olduğundan emin olun " +
                    "(komut satırında: ollama serve).", ex),
                TaskCanceledException when !iptal.IsCancellationRequested => new ChatServisiException(
                    "İstek zaman aşımına uğradı. Model çok yavaş olabilir.", ex),
                TaskCanceledException or OperationCanceledException => new ChatServisiException("İstek iptal edildi.", ex),
                JsonException => new ChatServisiException("Sunucudan gelen yanıt çözümlenemedi.", ex),
                _ => new ChatServisiException("Beklenmeyen hata: " + ex.Message, ex)
            };
        }
    }

    /// <summary>Ollama'da yüklü modellerin adlarını getirir.</summary>
    public async Task<List<string>> ModelleriGetirAsync()
    {
        try
        {
            var liste = await _http.GetFromJsonAsync<OllamaModelListesi>("/api/tags");
            return liste?.Modeller.Select(m => m.Ad).ToList() ?? new List<string>();
        }
        catch (Exception ex)
        {
            throw new ChatServisiException("Model listesi alınamadı. Ollama çalışıyor mu?", ex);
        }
    }

    /// <summary>Konuşma geçmişini temizler.</summary>
    public void GecmisiTemizle() => _gecmis.Clear();

    /// <summary>Geçmişi JSON dosyasına kaydeder.</summary>
    public async Task GecmisiKaydetAsync(string dosyaYolu)
    {
        try
        {
            await using var akis = File.Create(dosyaYolu);
            await JsonSerializer.SerializeAsync(akis, _gecmis, JsonAyar);
        }
        catch (Exception ex)
        {
            throw new ChatServisiException("Geçmiş kaydedilemedi: " + ex.Message, ex);
        }
    }

    /// <summary>Geçmişi JSON dosyasından yükler (mevcut geçmişin yerine geçer).</summary>
    public async Task GecmisiYukleAsync(string dosyaYolu)
    {
        try
        {
            await using var akis = File.OpenRead(dosyaYolu);
            var liste = await JsonSerializer.DeserializeAsync<List<Mesaj>>(akis)
                        ?? throw new ChatServisiException("Dosya boş.");
            _gecmis.Clear();
            _gecmis.AddRange(liste.Where(m => m.Rol is "user" or "assistant"));
        }
        catch (ChatServisiException) { throw; }
        catch (Exception ex)
        {
            throw new ChatServisiException("Geçmiş yüklenemedi: " + ex.Message, ex);
        }
    }

    public void Dispose() => _http.Dispose();
}
