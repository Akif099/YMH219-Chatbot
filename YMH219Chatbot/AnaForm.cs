using YMH219Chatbot.Models;
using YMH219Chatbot.Services;

namespace YMH219Chatbot;

/// <summary>
/// Sohbet arayüzü. Sohbet mantığı burada değil, ChatServisi sınıfındadır;
/// form yalnızca kullanıcı etkileşiminden sorumludur.
/// </summary>
public class AnaForm : Form
{
    private readonly ChatServisi _servis = new();

    private readonly RichTextBox rtbSohbet = new();
    private readonly TextBox txtMesaj = new();
    private readonly Button btnGonder = new();
    private readonly ComboBox cmbModel = new();
    private readonly Button btnModelYenile = new();
    private readonly TextBox txtSistem = new();
    private readonly Button btnTemizle = new();
    private readonly Button btnKaydet = new();
    private readonly Button btnYukle = new();
    private readonly StatusStrip durumCubugu = new();
    private readonly ToolStripStatusLabel lblDurum = new();

    public AnaForm()
    {
        ArayuzuOlustur();
        Load += async (_, _) => await ModelleriYukleAsync();
        Shown += (_, _) => txtMesaj.Focus();
        FormClosed += (_, _) => _servis.Dispose();
    }

    private void ArayuzuOlustur()
    {
        Text = "YMH219 Chatbot - LLM ile Sohbet";
        Size = new Size(820, 640);
        MinimumSize = new Size(600, 450);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10F);

        // --- Üst panel: model seçimi ve sistem talimatı ---
        var ust = new TableLayoutPanel { Dock = DockStyle.Top, Height = 76, ColumnCount = 4, Padding = new Padding(6) };
        ust.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        ust.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
        ust.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        ust.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        cmbModel.DropDownStyle = ComboBoxStyle.DropDown; // listede yoksa elle yazılabilir
        cmbModel.Dock = DockStyle.Fill;
        cmbModel.Text = _servis.Model;
        btnModelYenile.Text = "Modelleri Yenile";
        btnModelYenile.AutoSize = true;
        btnModelYenile.Click += async (_, _) => await ModelleriYukleAsync();

        txtSistem.Text = _servis.SistemTalimati;
        txtSistem.Dock = DockStyle.Fill;

        ust.Controls.Add(new Label { Text = "Model:", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
        ust.Controls.Add(cmbModel, 1, 0);
        ust.Controls.Add(btnModelYenile, 2, 0);
        ust.Controls.Add(new Label { Text = "Sistem talimatı:", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
        ust.Controls.Add(txtSistem, 1, 1);
        ust.SetColumnSpan(txtSistem, 3);

        // --- Alt panel: mesaj kutusu ve butonlar ---
        var alt = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = 90, ColumnCount = 2, Padding = new Padding(6) };
        alt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        alt.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));

        txtMesaj.Multiline = true;
        txtMesaj.Dock = DockStyle.Fill;
        txtMesaj.PlaceholderText = "Mesajınızı yazın... (Enter: gönder, Shift+Enter: yeni satır)";
        txtMesaj.KeyDown += TxtMesaj_KeyDown;

        btnGonder.Text = "Gönder";
        btnGonder.Dock = DockStyle.Fill;
        btnGonder.Click += async (_, _) => await GonderAsync();

        alt.Controls.Add(txtMesaj, 0, 0);
        alt.Controls.Add(btnGonder, 1, 0);

        var butonlar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 38, Padding = new Padding(4, 2, 4, 0) };
        btnTemizle.Text = "Geçmişi Temizle"; btnTemizle.AutoSize = true;
        btnKaydet.Text = "Geçmişi Kaydet"; btnKaydet.AutoSize = true;
        btnYukle.Text = "Geçmişi Yükle"; btnYukle.AutoSize = true;
        btnTemizle.Click += (_, _) => GecmisiTemizle();
        btnKaydet.Click += async (_, _) => await KaydetAsync();
        btnYukle.Click += async (_, _) => await YukleAsync();
        butonlar.Controls.AddRange(new Control[] { btnTemizle, btnKaydet, btnYukle });

        // --- Sohbet alanı ---
        rtbSohbet.Dock = DockStyle.Fill;
        rtbSohbet.ReadOnly = true;
        rtbSohbet.BackColor = Color.White;
        rtbSohbet.BorderStyle = BorderStyle.None;

        durumCubugu.Items.Add(lblDurum);
        lblDurum.Text = "Hazır";

        // Sıra önemli: Fill olan en son eklenir
        Controls.Add(rtbSohbet);
        Controls.Add(ust);
        Controls.Add(butonlar);
        Controls.Add(alt);
        Controls.Add(durumCubugu);
        rtbSohbet.BringToFront();

        AcceptButton = null;
    }

    private async void TxtMesaj_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter && !e.Shift)
        {
            e.SuppressKeyPress = true;
            await GonderAsync();
        }
    }

    private async Task GonderAsync()
    {
        var mesaj = txtMesaj.Text.Trim();
        if (mesaj.Length == 0)
        {
            DurumYaz("Lütfen bir mesaj yazın.");
            return;
        }
        if (string.IsNullOrWhiteSpace(cmbModel.Text))
        {
            MessageBox.Show("Lütfen bir model seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _servis.Model = cmbModel.Text.Trim();
        _servis.SistemTalimati = txtSistem.Text;

        MesajEkle("Siz", mesaj, Color.SteelBlue);
        txtMesaj.Clear();
        Mesgul(true);

        try
        {
            var cevap = await _servis.MesajGonderAsync(mesaj);
            MesajEkle("Bot", cevap, Color.SeaGreen);
            DurumYaz($"Yanıt alındı · geçmişte {_servis.Gecmis.Count} mesaj var");
        }
        catch (ChatServisiException ex)
        {
            MesajEkle("Hata", ex.Message, Color.Firebrick);
            DurumYaz("Hata oluştu");
            txtMesaj.Text = mesaj; // kullanıcı tekrar deneyebilsin
        }
        finally
        {
            Mesgul(false);
            txtMesaj.Focus();
        }
    }

    private async Task ModelleriYukleAsync()
    {
        DurumYaz("Modeller alınıyor...");
        try
        {
            var modeller = await _servis.ModelleriGetirAsync();
            var secili = cmbModel.Text;
            cmbModel.Items.Clear();
            foreach (var m in modeller) cmbModel.Items.Add(m);

            if (modeller.Count == 0)
                DurumYaz("Ollama'da yüklü model yok. Örn: ollama pull llama3.2");
            else
            {
                cmbModel.Text = modeller.Contains(secili) ? secili : modeller[0];
                DurumYaz($"{modeller.Count} model bulundu. Hazır.");
            }
        }
        catch (ChatServisiException ex)
        {
            DurumYaz(ex.Message);
        }
    }

    private void GecmisiTemizle()
    {
        if (MessageBox.Show("Konuşma geçmişi silinsin mi?", "Onay",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        _servis.GecmisiTemizle();
        rtbSohbet.Clear();
        DurumYaz("Geçmiş temizlendi.");
    }

    private async Task KaydetAsync()
    {
        using var dlg = new SaveFileDialog { Filter = "JSON dosyası|*.json", FileName = "sohbet.json" };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            await _servis.GecmisiKaydetAsync(dlg.FileName);
            DurumYaz("Geçmiş kaydedildi: " + Path.GetFileName(dlg.FileName));
        }
        catch (ChatServisiException ex)
        {
            MessageBox.Show(ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task YukleAsync()
    {
        using var dlg = new OpenFileDialog { Filter = "JSON dosyası|*.json" };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            await _servis.GecmisiYukleAsync(dlg.FileName);
            rtbSohbet.Clear();
            foreach (var m in _servis.Gecmis)
            {
                if (m.Rol == "user") MesajEkle("Siz", m.Icerik, Color.SteelBlue);
                else MesajEkle("Bot", m.Icerik, Color.SeaGreen);
            }
            DurumYaz($"Geçmiş yüklendi ({_servis.Gecmis.Count} mesaj).");
        }
        catch (ChatServisiException ex)
        {
            MessageBox.Show(ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void MesajEkle(string kimden, string metin, Color renk)
    {
        rtbSohbet.SelectionStart = rtbSohbet.TextLength;
        rtbSohbet.SelectionFont = new Font(Font, FontStyle.Bold);
        rtbSohbet.SelectionColor = renk;
        rtbSohbet.AppendText($"{kimden} ({DateTime.Now:HH:mm}):{Environment.NewLine}");
        rtbSohbet.SelectionFont = Font;
        rtbSohbet.SelectionColor = Color.Black;
        rtbSohbet.AppendText(metin + Environment.NewLine + Environment.NewLine);
        rtbSohbet.ScrollToCaret();
    }

    private void Mesgul(bool mesgul)
    {
        btnGonder.Enabled = btnTemizle.Enabled = btnYukle.Enabled = cmbModel.Enabled = !mesgul;
        txtMesaj.ReadOnly = mesgul;
        UseWaitCursor = mesgul;
        if (mesgul) DurumYaz("Bot düşünüyor...");
    }

    private void DurumYaz(string metin) => lblDurum.Text = metin;
}
