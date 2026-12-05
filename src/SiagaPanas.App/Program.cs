namespace SiagaPanas.App;

static class Program
{
    /// <summary>Titik masuk aplikasi desktop SiagaPanas.</summary>
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new Form { Text = "SiagaPanas", Width = 1100, Height = 720, StartPosition = FormStartPosition.CenterScreen });
    }
}
