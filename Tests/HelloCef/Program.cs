using Gtk4DotNet;
using Gtk4DotNet.Cef;

unsafe uint CompileShader(uint type, string source)
{
    var shader = GL.CreateShader(type);

    var sourceBytes = System.Text.Encoding.UTF8.GetBytes(source + '\0');

    fixed (byte* pSource = sourceBytes)
    {
        nint sourcePointer = (nint)pSource;
        GL.ShaderSource(shader, 1, (nint)(&sourcePointer), 0);
    }

    GL.CompileShader(shader);

    GL.GetShaderiv(shader, GL.CompileStatus, out var status);

    if (status == 0)
    {
        byte[] log = new byte[4096];

        fixed (byte* pLog = log)
            GL.GetShaderInfoLog(shader, log.Length, out _, (nint)pLog);

        Console.WriteLine(System.Text.Encoding.UTF8.GetString(log));
    }
    else
        Console.WriteLine($"Shader {shader} erfolgreich kompiliert.");

    return shader;
}

const int browserWidth = 800;
const int browserHeight = 600;

byte[]? browserPixels = null;

Console.WriteLine("Initializing CEF...");

if (!CefGtk.Initialize())
{
    Console.WriteLine("CEF initialization failed!");
    return;
}

Console.WriteLine("CEF initialized successfully.");

object frameLock = new();

var app = new Application("de.uriegel.gtk4dotnet");
app.WithDiagnostics(true);

app.OnActivate += () =>
{
    using var window = app.NewWindow();
    window.Title = "CEF Browser";

    uint program = 0;
    uint texture = 0;
    uint vao = 0;
    uint vbo = 0;

    bool initialized = false;

    float[] vertices =
    [
        // Position       // Texture coordinates
        -1, -1,            0, 0,
         1, -1,            1, 0,
         1,  1,            1, 1,

        -1, -1,            0, 0,
         1,  1,            1, 1,
        -1,  1,            0, 1
    ];

    void InitializeGL()
    {
        var vertexShader = CompileShader(GL.VertexShader, """
            #version 300 es
            layout(location = 0) in vec2 position;
            layout(location = 1) in vec2 texCoord;
            out vec2 uv;

            void main() {
                gl_Position = vec4(position, 0.0, 1.0);
                uv = texCoord;
            }
            """);

        var fragmentShader = CompileShader(GL.FragmentShader, """
            #version 300 es
            precision mediump float;
            in vec2 uv;
            uniform sampler2D image;
            out vec4 color;

            void main() {
                color = texture(image, uv);
            }
            """);

        program = GL.CreateProgram();
        GL.AttachShader(program, vertexShader);
        GL.AttachShader(program, fragmentShader);
        GL.LinkProgram(program);

        GL.GetProgramiv(program, GL.LinkStatus, out var linked);

        Console.WriteLine($"Shader program linked: {linked != 0}");

        GL.DeleteShader(vertexShader);
        GL.DeleteShader(fragmentShader);

        GL.GenVertexArrays(1, out vao);
        GL.BindVertexArray(vao);

        GL.GenBuffers(1, out vbo);
        GL.BindBuffer(GL.ArrayBuffer, vbo);

        unsafe
        {
            fixed (float* p = vertices)
            {
                GL.BufferData(
                    GL.ArrayBuffer,
                    vertices.Length * sizeof(float),
                    (nint)p,
                    GL.StaticDraw);
            }
        }

        GL.EnableVertexAttribArray(0);
        GL.VertexAttribPointer(0, 2, GL.Float, false, 4 * sizeof(float), 0);

        GL.EnableVertexAttribArray(1);
        GL.VertexAttribPointer(1, 2, GL.Float, false, 4 * sizeof(float), 2 * sizeof(float));

        // Leere Textur für das CEF-Browserbild
        GL.GenTextures(1, out texture);
        GL.BindTexture(GL.Texture2D, texture);

        GL.TexParameteri(GL.Texture2D, GL.TextureMinFilter, GL.Linear);
        GL.TexParameteri(GL.Texture2D, GL.TextureMagFilter, GL.Linear);

        GL.TexImage2D(
            GL.Texture2D,
            0,
            GL.Rgba,
            browserWidth,
            browserHeight,
            0,
            GL.Rgba,
            GL.UnsignedByte,
            0);

        initialized = true;
    }

    var glArea = new GLArea();

    glArea.OnRender((area, context) =>
    {
        if (!initialized)
            InitializeGL();

        Console.WriteLine("Render: nach TexSubImage2D");

        // Hintergrund löschen
        GL.ClearColor(0.1f, 0.1f, 0.1f, 1.0f);
        GL.Clear(GL.ColorBufferBit);

        // Neue CEF-Bilddaten in die Textur übertragen
        if (browserPixels != null)
        {
            GL.BindTexture(GL.Texture2D, texture);

            unsafe
            {
                fixed (byte* p = browserPixels)
                {
                    GL.TexSubImage2D(
                        GL.Texture2D,
                        0,
                        0,
                        0,
                        browserWidth,
                        browserHeight,
                        GL.Rgba,
                        GL.UnsignedByte,
                        (nint)p);
                }
            }
        }

        // Textur zeichnen
        GL.UseProgram(program);

        GL.BindVertexArray(vao);
        GL.BindTexture(GL.Texture2D, texture);

        GL.DrawArrays(GL.Triangles, 0, 6);

        Console.WriteLine("Render: Ende");

        return true;
    });

    Gtk.TimeoutAdd(TimeSpan.FromMilliseconds(16), () =>
    {
        var frame = CefGtk.CopyFrame(out int width, out int height);

        if (frame == null)
            return true;

        if (width != browserWidth || height != browserHeight)
            return true;

        Console.WriteLine("Timer: vor Konvertierung");

        var rgba = new byte[frame.Length];

        for (int i = 0; i < frame.Length; i += 4)
        {
            rgba[i] = frame[i + 2];
            rgba[i + 1] = frame[i + 1];
            rgba[i + 2] = frame[i];
            rgba[i + 3] = frame[i + 3];
        }

        browserPixels = rgba;

        Console.WriteLine("Timer: vor QueueRender");
        glArea.QueueRender();

        return true;
    });
    window.SetChild(glArea);
    window.SetDefaultSize(browserWidth, browserHeight);
    window.Show();

    Console.WriteLine("Creating browser...");

    if (!CefGtk.CreateBrowser(
        browserWidth,
        browserHeight,
        "https://www.google.com"))
    {
        Console.WriteLine("Browser creation failed!");
        return;
    }

    Console.WriteLine("Browser creation requested.");
};

app.Run();

CefGtk.Shutdown();

Console.WriteLine("CEF shutdown complete.");