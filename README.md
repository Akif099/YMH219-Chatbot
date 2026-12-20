# YMH219-Chatbot — LLM ile Sohbet Botu

Nesne Tabanlı Programlama (YMH 219) dersi ek uygulama ödevi.
Yerel olarak çalışan bir büyük dil modeline (**Ollama**) bağlanıp kullanıcıyla sohbet eden bir **Windows Forms** uygulamasıdır.
Konuşma geçmişi tutulduğu için bot önceki mesajların bağlamını korur.

**Öğrenci:** Ahmet Akif Yılmaz — Öğrenci No: 250542011

## Model tercihi

**Yerel model — Ollama (ücretsiz).** API anahtarı gerekmez, bu yüzden repoda gizli bilgi yoktur.
Varsayılan model `llama3.2`'dir; arayüzden Ollama'da yüklü herhangi bir model seçilebilir.

## Kullanılan teknolojiler

- C# / .NET 10 (`net10.0-windows`), Windows Forms
- `System.Net.Http.HttpClient` — Ollama `/api/chat` uç noktasına POST isteği
- `System.Text.Json` / `System.Net.Http.Json` — JSON serileştirme/çözümleme
- async/await — arayüz donmadan istek gönderme
- **Ek NuGet paketi kullanılmadı** (hepsi .NET ile birlikte gelir).

## Proje yapısı

```
YMH219Chatbot/
├── Program.cs                     // Giriş noktası, genel hata yakalama
├── AnaForm.cs                     // Arayüz (yalnızca kullanıcı etkileşimi)
├── Models/
│   ├── Mesaj.cs                   // Rol + içerik (konuşmadaki bir mesaj)
│   └── OllamaModelleri.cs         // İstek/yanıt JSON sınıfları
└── Services/
    ├── ChatServisi.cs             // Sohbet mantığı: HTTP, geçmiş, kaydet/yükle
    └── ChatServisiException.cs    // Anlaşılır hata mesajları için özel istisna
```

`ChatServisi` sınıfı sohbet mantığını kapsüller: geçmiş `private List<Mesaj>` içinde tutulur, dışarıya yalnızca `IReadOnlyList<Mesaj>` olarak açılır. Her istekte sistem talimatı + tüm geçmiş modele gönderilir; böylece bağlam korunur. Ağ, zaman aşımı ve JSON hataları `ChatServisiException`'a çevrilir ve form bunları kullanıcıya gösterir. Başarısız olan mesaj geçmişten çıkarılır.

## Kurulum ve çalıştırma

1. [Ollama](https://ollama.com/download)'yı kurun.
2. Bir model indirin:
   ```
   ollama pull llama3.2
   ```
3. Ollama'nın çalıştığından emin olun (genelde arka planda otomatik başlar; başlamazsa `ollama serve`).
4. `YMH219-Chatbot.slnx` dosyasını Visual Studio ile açın ve **F5** ile çalıştırın
   veya komut satırından:
   ```
   dotnet run --project YMH219Chatbot
   ```

## Özellikler

- Mesaj yazıp gönderme (Enter: gönder, Shift+Enter: yeni satır), yanıtın sohbet alanında renkli görünmesi
- Konuşma geçmişi ile bağlamın korunması
- **Sistem talimatı / rol** verme (varsayılan: ders asistanı)
- **Model seçimi** — Ollama'da yüklü modeller otomatik listelenir ("Modelleri Yenile")
- **Geçmişi temizleme** (onay sorar)
- **Geçmişi JSON dosyasına kaydetme ve dosyadan yükleme**
- Durum çubuğunda geri bildirim ("Bot düşünüyor...", mesaj sayısı vb.); istek sürerken butonlar devre dışı
- Ollama kapalıysa / model yoksa / zaman aşımında anlaşılır hata mesajı — uygulama çökmez

## Ekran görüntüleri

**Servise erişilemediğinde hata mesajı:**

![Hata mesajı](screenshots/hata-mesaji.png)

**Uygulamanın açılış ekranı (model seçimi, sistem talimatı, geçmiş butonları):**

![Ana ekran](screenshots/ana-ekran.png)

## Bilinen sınırlamalar / geliştirme notları

- Yanıtlar akış (stream) olarak değil, tamamlandığında tek seferde gelir; uzun yanıtlarda bekleme olabilir.
- Geçmiş sınırsız büyür; çok uzun sohbetlerde modelin bağlam penceresi aşılabilir.
- Yalnızca Ollama desteklenir; bulut API desteği eklenmedi.
- Sunucu adresi kodda `http://localhost:11434` olarak sabittir.
