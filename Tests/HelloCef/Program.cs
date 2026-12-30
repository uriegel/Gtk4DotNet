using Gtk4DotNet;
using Gtk4DotNet.Cef;

Console.WriteLine("Initializing CEF...");

if (!CefGtk.Initialize())
{
    Console.WriteLine("CEF initialization failed!");
    return;
}

Console.WriteLine("CEF initialized successfully.");

Console.WriteLine("Creating browser...");

if (!CefGtk.CreateBrowser(800, 600, "https://www.google.com"))
{
    Console.WriteLine("Browser creation failed!");
    CefGtk.Shutdown();
    return;
}

Console.WriteLine("Browser creation requested.");


Console.WriteLine("Press Enter to shutdown CEF...");
Console.ReadLine();

CefGtk.Shutdown();

Console.WriteLine("CEF shutdown complete.");

var app = new Application("de.uriegel.gtk4dotnet");
app.WithDiagnostics(true);
app.OnActivate += () =>
{
    using var window = app.NewWindow();
    window.Title = "Hello Cef👍";
    window.SetDefaultSize(600, 200);
    window.Show();
};
app.Run();


