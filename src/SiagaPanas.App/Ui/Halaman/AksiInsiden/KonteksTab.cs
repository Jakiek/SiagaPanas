namespace SiagaPanas.App.Ui.Halaman.AksiInsiden;

/// <summary>
/// Yang dibutuhkan tab dari halaman induk: konteks aplikasi dan jalur aman untuk menjalankan aksi async
/// (<c>HalamanBasis.JalankanAmanAsync</c> bersifat protected) serta snackbar.
/// </summary>
public sealed record KonteksTab(
    KonteksAplikasi Konteks,
    Func<Func<Task>, string, Task> Jalankan,
    Action<string> Info,
    Action<string> Peringatan,
    Action<string> Galat);
