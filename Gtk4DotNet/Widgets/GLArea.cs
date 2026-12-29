using System.Runtime.InteropServices;
using CsTools.Extensions;
using Gtk4DotNet.Internals;

namespace Gtk4DotNet;

public class GLArea : Widget
{
    public GLArea()
    {
        SetInternalHandle(New());
        CheckDiagnostics();
    }

    public GLArea(Builder builder, string? name = null)
        : base(builder, name) { }

    public GLArea(Builder builder, string name, Action<nint> replaceParent)
        : base(builder, name, replaceParent) { }

    public GLArea OnRender(Func<GLArea, nint, bool> render)
        => this.SideEffect(a =>
            SignalConnect<TwoPointerBoolRetDelegate>(
                "render",
                (nint area, nint context) => render(this, context)));

    public GLArea OnResize(Action<GLArea, int, int> resize)
        => this.SideEffect(a =>
            SignalConnect<DrawingAreaResizeDelegate>(
                "resize",
                (nint area, int width, int height, nint data)
                    => resize(this, width, height)));

    public void MakeCurrent()
        => MakeCurrent(this);

    public void QueueRender()
        => QueueRender(this);

    public void SetAutoRender(bool autoRender)
        => SetAutoRender(this, autoRender);

    public void SetHasDepthBuffer(bool hasDepthBuffer)
        => SetHasDepthBuffer(this, hasDepthBuffer);

    public void SetHasStencilBuffer(bool hasStencilBuffer)
        => SetHasStencilBuffer(this, hasStencilBuffer);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_gl_area_new", CallingConvention = CallingConvention.Cdecl)]
    extern static nint New();

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_gl_area_make_current", CallingConvention = CallingConvention.Cdecl)]
    extern static void MakeCurrent(GLArea area);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_gl_area_queue_render", CallingConvention = CallingConvention.Cdecl)]
    extern static void QueueRender(GLArea area);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_gl_area_set_auto_render", CallingConvention = CallingConvention.Cdecl)]
    extern static void SetAutoRender(GLArea area, [MarshalAs(UnmanagedType.Bool)] bool autoRender);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_gl_area_set_has_depth_buffer", CallingConvention = CallingConvention.Cdecl)]
    extern static void SetHasDepthBuffer(GLArea area, [MarshalAs(UnmanagedType.Bool)] bool hasDepthBuffer);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_gl_area_set_has_stencil_buffer", CallingConvention = CallingConvention.Cdecl)]
    extern static void SetHasStencilBuffer(GLArea area, [MarshalAs(UnmanagedType.Bool)] bool hasStencilBuffer);
}