using Gtk4DotNet;

var app = new Application("de.uriegel.gtk4dotnet");

WebView? webView = null;

app.WithDiagnostics(true);
app.OnActivate += () =>
{
    using var window = app.NewWindow();
    window.Title = "Hello Loadable WebView👍";
    window.SetDefaultSize(800, 800);
    var box = new Box(Orientation.Vertical, 10);
    var btn = CheckButton.NewWithLabel("WebView on");
    var content = new Box(Orientation.Horizontal);
    box.Append(btn);
    box.Append(content);
    
    btn.OnToggled += on =>
    {
        if (on)
            ShowWebView();
        else
            HideWebView();
    };
    window.SetChild(box);
    window.Show();

    void ShowWebView()
    {
        if (webView != null)
            return;

        webView = new WebView
        {
            HExpand = true,
            VExpand = true
        };
        content.Append(webView);
        webView.GetSettings().EnableDeveloperExtras = true;
        webView.LoadUri("http://localhost:9882/test/index.html");
        
    }

    void HideWebView()
    {
        if (webView == null)
            return;
        webView.TerminateWebProcess();
        content.Remove(webView);
        webView.Dispose();
        webView = null;
    }
};
app.Run();


