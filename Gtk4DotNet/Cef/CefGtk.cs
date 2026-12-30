using System.Runtime.InteropServices;

namespace Gtk4DotNet.Cef;

public static partial class CefGtk
{
    public static bool Initialize()
    {
        string[] args = Environment.GetCommandLineArgs();

        nint argv = Marshal.AllocHGlobal(IntPtr.Size * (args.Length + 1));
        nint[] allocated = new nint[args.Length];

        try
        {
            for (int i = 0; i < args.Length; i++)
            {
                allocated[i] = Marshal.StringToCoTaskMemUTF8(args[i]);
                Marshal.WriteIntPtr(argv, i * IntPtr.Size, allocated[i]);
            }
            Marshal.WriteIntPtr(argv, args.Length * IntPtr.Size, nint.Zero);
            return InitializeNative(args.Length, argv);
        }
        finally
        {
            foreach (nint arg in allocated)
            {
                if (arg != 0)
                    Marshal.FreeCoTaskMem(arg);
            }

            Marshal.FreeHGlobal(argv);
        }
    }

    public static bool CreateBrowser(int width, int height, string url)
    {
        nint urlPointer = Marshal.StringToCoTaskMemUTF8(url);

        try
        {
            return CreateBrowserNative(width, height, urlPointer);
        }
        finally
        {
            Marshal.FreeCoTaskMem(urlPointer);
        }
    }

    public static int CopyFrame(
        nint destination,
        int capacity,
        out int width,
        out int height)
        => CopyFrameNative(destination, capacity, out width, out height);

    public static byte[]? CopyFrame(out int width, out int height)
    {
        width = 0;
        height = 0;

        // Zunächst Größe des aktuellen Frames ermitteln.
        int required = CopyFrameNative(
            nint.Zero,
            0,
            out width,
            out height);

        if (required <= 0)
            return null;

        byte[] buffer = new byte[required];

        unsafe
        {
            fixed (byte* pointer = buffer)
            {
                int copied = CopyFrameNative(
                    (nint)pointer,
                    buffer.Length,
                    out width,
                    out height);

                if (copied != required)
                    return null;
            }
        }

        return buffer;
    }        

    public static void Shutdown() => ShutdownNative();

    [LibraryImport("cefgtk", EntryPoint = "cefgtk_initialize")]
    [return: MarshalAs(UnmanagedType.I1)]
    internal static partial bool InitializeNative(int argc, nint argv);

    [LibraryImport("cefgtk", EntryPoint = "cefgtk_shutdown")]
    internal static partial void ShutdownNative();

    [LibraryImport("cefgtk", EntryPoint = "cefgtk_create_browser")]
    [return: MarshalAs(UnmanagedType.I1)]
    internal static partial bool CreateBrowserNative(
        int width,
        int height,
        nint url);

    [LibraryImport("cefgtk", EntryPoint = "cefgtk_copy_frame")]
    internal static partial int CopyFrameNative(
        nint destination,
        int capacity,
        out int width,
        out int height);    
}