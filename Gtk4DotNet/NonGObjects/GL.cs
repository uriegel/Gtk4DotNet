using System.Runtime.InteropServices;

namespace Gtk4DotNet;

public static class GL
{
    public const uint Version = 0x1F02;
    public const uint ColorBufferBit = 0x00004000;
    public const uint Texture2D = 0x0DE1;
    public const uint TextureMinFilter = 0x2801;
    public const uint TextureMagFilter = 0x2800;
    public const int Linear = 0x2601;
    public const int Rgba = 0x1908;
    public const uint UnsignedByte = 0x1401;

    public const uint VertexShader = 0x8B31;
    public const uint FragmentShader = 0x8B30;
    public const uint CompileStatus = 0x8B81;
    public const uint LinkStatus = 0x8B82;
    public const uint Float = 0x1406;
    public const uint Triangles = 0x0004;
    public const uint ArrayBuffer = 0x8892;
    public const uint StaticDraw = 0x88E4;

    [DllImport(Libs.LibGL, EntryPoint = "glGenTextures")]
    public static extern void GenTextures(int count, out uint texture);

    [DllImport(Libs.LibGL, EntryPoint = "glBindTexture")]
    public static extern void BindTexture(uint target, uint texture);

    [DllImport(Libs.LibGL, EntryPoint = "glTexParameteri")]
    public static extern void TexParameteri(uint target, uint name, int value);

    [DllImport(Libs.LibGL, EntryPoint = "glTexImage2D")]
    public static extern void TexImage2D(
        uint target, int level, int internalFormat,
        int width, int height, int border,
        uint format, uint type, nint pixels);

    [DllImport(Libs.LibGL, EntryPoint = "glClearColor")]
    public static extern void ClearColor(float r, float g, float b, float a);

    [DllImport(Libs.LibGL, EntryPoint = "glClear")]
    public static extern void Clear(uint mask);

    [DllImport(Libs.LibGL, EntryPoint = "glViewport", CallingConvention = CallingConvention.Cdecl)]
    public static extern void Viewport(int x, int y, int width, int height);

    [DllImport(Libs.LibGL, EntryPoint = "glGetError")]
    public static extern uint GetError();

    [DllImport(Libs.LibGL, EntryPoint = "glGetString", CallingConvention = CallingConvention.Cdecl)]
    public static extern nint GetString(uint name);


    [DllImport(Libs.LibGL, EntryPoint = "glCreateShader")]
    public static extern uint CreateShader(uint type);

    [DllImport(Libs.LibGL, EntryPoint = "glShaderSource")]
    public static extern void ShaderSource(uint shader, int count, nint strings, nint lengths);

    [DllImport(Libs.LibGL, EntryPoint = "glCompileShader")]
    public static extern void CompileShader(uint shader);

    [DllImport(Libs.LibGL, EntryPoint = "glGetShaderiv")]
    public static extern void GetShaderiv(uint shader, uint name, out int value);

    [DllImport(Libs.LibGL, EntryPoint = "glCreateProgram")]
    public static extern uint CreateProgram();

    [DllImport(Libs.LibGL, EntryPoint = "glAttachShader")]
    public static extern void AttachShader(uint program, uint shader);

    [DllImport(Libs.LibGL, EntryPoint = "glLinkProgram")]
    public static extern void LinkProgram(uint program);

    [DllImport(Libs.LibGL, EntryPoint = "glGetProgramiv")]
    public static extern void GetProgramiv(uint program, uint name, out int value);

    [DllImport(Libs.LibGL, EntryPoint = "glUseProgram")]
    public static extern void UseProgram(uint program);

    [DllImport(Libs.LibGL, EntryPoint = "glGenBuffers")]
    public static extern void GenBuffers(int count, out uint buffer);

    [DllImport(Libs.LibGL, EntryPoint = "glBindBuffer")]
    public static extern void BindBuffer(uint target, uint buffer);

    [DllImport(Libs.LibGL, EntryPoint = "glBufferData")]
    public static extern void BufferData(uint target, nint size, nint data, uint usage);

    [DllImport(Libs.LibGL, EntryPoint = "glEnableVertexAttribArray")]
    public static extern void EnableVertexAttribArray(uint index);

    [DllImport(Libs.LibGL, EntryPoint = "glVertexAttribPointer")]
    public static extern void VertexAttribPointer(
        uint index, int size, uint type, [MarshalAs(UnmanagedType.I1)] bool normalized,
        int stride, nint pointer);

    [DllImport(Libs.LibGL, EntryPoint = "glDrawArrays")]
    public static extern void DrawArrays(uint mode, int first, int count);    

    [DllImport(Libs.LibGL, EntryPoint = "glGetShaderInfoLog")]
    public static extern void GetShaderInfoLog(
        uint shader, int maxLength, out int length,
        nint infoLog);

    [DllImport(Libs.LibGL, EntryPoint = "glDeleteShader")]
    public static extern void DeleteShader(uint shader);    

    [DllImport(Libs.LibGL, EntryPoint = "glGenVertexArrays")]
    public static extern void GenVertexArrays(int count, out uint array);

    [DllImport(Libs.LibGL, EntryPoint = "glBindVertexArray")]
    public static extern void BindVertexArray(uint array);

    [DllImport(Libs.LibGL, EntryPoint = "glGetUniformLocation")]
    public static extern int GetUniformLocation(uint program, string name);

    [DllImport(Libs.LibGL, EntryPoint = "glUniform1i")]
    public static extern void Uniform1i(int location, int value);

    [DllImport(Libs.LibGL, EntryPoint = "glTexSubImage2D")]
    public static extern void TexSubImage2D(uint target, int level, int xOffset, int yOffset, int width, int height,
        uint format, uint type, nint pixels);    
}