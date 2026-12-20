namespace YMH219Chatbot;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        // Beklenmeyen hatalarda uygulama çökmesin, kullanıcıya mesaj gösterilsin
        Application.ThreadException += (_, e) =>
            MessageBox.Show("Beklenmeyen bir hata oluştu:\n" + e.Exception.Message, "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);

        Application.Run(new AnaForm());
    }
}
