using Gtk4DotNet;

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

var app = new Application("de.uriegel.gtk4dotnet");
app.WithDiagnostics(true);
app.OnActivate += () =>
{
    using var window = app.NewWindow();
    window.Title = "Hello World👍";





    uint program = 0;
    uint texture= 0;
    uint vao= 0;
    uint vbo= 0;
    bool initialized = false;

    byte[] updatePixels = new byte[64 * 64 * 4];
    int frame = 0;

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

        // Vertex buffer und Vertex Array
        GL.GenVertexArrays(1, out vao);
        GL.BindVertexArray(vao);

        GL.GenBuffers(1, out vbo);
        GL.BindBuffer(GL.ArrayBuffer, vbo);

        unsafe
        {
            fixed (float* p = vertices)
                GL.BufferData(
                    GL.ArrayBuffer,
                    vertices.Length * sizeof(float),
                    (nint)p,
                    GL.StaticDraw);
        }

        GL.EnableVertexAttribArray(0);
        GL.VertexAttribPointer(0, 2, GL.Float, false, 4 * sizeof(float), 0);

        GL.EnableVertexAttribArray(1);
        GL.VertexAttribPointer(1, 2, GL.Float, false, 4 * sizeof(float), 2 * sizeof(float));

        // Testtextur erzeugen
        GL.GenTextures(1, out texture);
        GL.BindTexture(GL.Texture2D, texture);

        GL.TexParameteri(GL.Texture2D, GL.TextureMinFilter, GL.Linear);
        GL.TexParameteri(GL.Texture2D, GL.TextureMagFilter, GL.Linear);

        var pixels = new byte[256 * 256 * 4];

        for (var y = 0; y < 256; y++)
        for (var x = 0; x < 256; x++)
        {
            var offset = (y * 256 + x) * 4;
            var light = ((x / 32 + y / 32) & 1) == 0;

            pixels[offset] = light ? (byte)255 : (byte)30;
            pixels[offset + 1] = light ? (byte)80 : (byte)180;
            pixels[offset + 2] = light ? (byte)30 : (byte)230;
            pixels[offset + 3] = 255;
        }

        unsafe
        {
            fixed (byte* p = pixels)
                GL.TexImage2D(
                    GL.Texture2D, 0, GL.Rgba,
                    256, 256, 0,
                    GL.Rgba, GL.UnsignedByte, (nint)p);
        }

        initialized = true;
    }


    var glArea = new GLArea();


    glArea.OnRender((area, context) =>
    {
        // OpenGL-Ressourcen einmalig erzeugen
        if (!initialized)
            InitializeGL();

        // Testdaten für das dynamische Rechteck erzeugen
        frame++;

        var color = (byte)(frame % 2 == 0 ? 255 : 0);

        for (var y = 0; y < 64; y++)
        {
            for (var x = 0; x < 64; x++)
            {
                var offset = (y * 64 + x) * 4;

                updatePixels[offset] = color;
                updatePixels[offset + 1] = 0;
                updatePixels[offset + 2] = 255;
                updatePixels[offset + 3] = 255;
            }
        }

        // Bestehende Textur aktualisieren
        GL.BindTexture(GL.Texture2D, texture);

        unsafe
        {
            fixed (byte* p = updatePixels)
            {
                GL.TexSubImage2D(
                    GL.Texture2D,
                    0,
                    96,
                    96,
                    64,
                    64,
                    GL.Rgba,
                    GL.UnsignedByte,
                    (nint)p);
            }
        }

        // Hintergrund löschen
        GL.ClearColor(0.1f, 0.1f, 0.1f, 1.0f);
        GL.Clear(GL.ColorBufferBit);

        // Textur zeichnen
        GL.UseProgram(program);

        GL.BindVertexArray(vao);
        GL.BindTexture(GL.Texture2D, texture);

        GL.DrawArrays(GL.Triangles, 0, 6);

        return true;
    });

    //     glArea.OnRender((area, context) =>
    //     {
    //         Console.WriteLine("GLArea Render");

    //         // var version = Marshal.PtrToStringAnsi(GL.GetString(GL.Version));
    //         // Console.WriteLine($"OpenGL Version: {version}");

    // //        GL.Viewport(0, 0, 1000, 700);

    //         GL.ClearColor(1.0f, 0.0f, 0.0f, 1.0f);
    //         GL.Clear(GL.ColorBufferBit);

    //         Console.WriteLine($"OpenGL Error: 0x{GL.GetError():X}");
    //         return true;
    //     });

    window.SetChild(glArea);

    window.SetDefaultSize(600, 200);
    window.Show();
};
app.Run();

