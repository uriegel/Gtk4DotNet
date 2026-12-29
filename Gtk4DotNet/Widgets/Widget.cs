using System.ComponentModel;
using System.Reflection;
using System.Runtime.InteropServices;
using CsTools.Extensions;
using Gtk4DotNet.Extensions;
using Gtk4DotNet.Internals;

namespace Gtk4DotNet;

/// <summary>
/// Base class for all Gtk4 Widgets
/// </summary>
public class Widget : GObject
{
    #region Properties

    /// <summary>
    /// When built from a template.ui, then this is the name this object is given in the template
    /// </summary>
    public string? Name
    {
        get;
        internal set;
    }

    public string WidgetName
    {
        get => GetWidgetName(this).PtrToString(false) ?? "";
        internal set => SetWidgetName(this, value);
    }

    public int Width { get => GetWidth(this); }
    public int Height { get => GetHeight(this); }

    /// <summary>
    /// Sets all 4 Margins at once
    /// </summary>
    public int Margin
    {
        set
        {
            SetMarginStart(this, value);
            SetMarginEnd(this, value);
            SetMarginTop(this, value);
            SetMarginBottom(this, value);
        }
    }

    public int MarginStart
    {
        get => GetMarginStart(this);
        set => SetMarginStart(this, value);
    }

    public int MarginEnd
    {
        get => GetMarginEnd(this);
        set => SetMarginEnd(this, value);
    }

    public int MarginTop
    {
        get => GetMarginTop(this);
        set => SetMarginTop(this, value);
    }

    public int MarginBottom
    {
        get => GetMarginBottom(this);
        set => SetMarginBottom(this, value);
    }

    public Align HAlign
    {
        get => GetHAlign(this);
        set => SetHAlign(this, value);
    }

    public Align VAlign
    {
        get => GetVAlign(this);
        set => SetVAlign(this, value);
    }

    public bool HExpand
    {
        get => GetHExpand(this);
        set => SetHExpand(this, value);
    }

    public bool VExpand
    {
        get => GetVExpand(this);
        set => SetVExpand(this, value);
    }

    public bool Visible
    {
        get => GetVisible(this);
        set => SetVisible(this, value);
    }

    public bool Sensitive
    {
        get => GetSensitive(this);
        set => SetSensitive(this, value);
    }

    public double Opacity
    {
        get => GetOpacity(this);
        set => SetOpacity(this, value);
    }

    public string TooltipText
    {
        get => GetTooltipText(this).PtrToString(true) ?? "";
        set => SetTooltipText(this, value);
    }

    /// <summary>
    /// A DataContext object that can be used for bindings
    /// </summary>
    public INotifyPropertyChanged? DataContext
    {
        get
        {
            var w = this;
            while (true)
            {
                var val = w.GetManagedData<INotifyPropertyChanged>(DATA_CONTEXT);
                if (val != null)
                    return val;
                w = w.GetParent();
                if (w == null)
                    return null;
            }
        }
        set => SetManagedData(DATA_CONTEXT, value);
    }

    #endregion

    #region Events

    public event Action OnRealize
    {
        add
        {
            TwoPointerDelegate unmanagedDelegate = (_, __) => value();
            var id = SignalConnectForEvent("realize", unmanagedDelegate);
            eventDatas.TryAdd(value, new(id, value, unmanagedDelegate));
        }
        remove
        {
            if (eventDatas.Remove(value, out var data))
                SignalDisconnectEvent(data.Id);
        }
    }

    public event Action OnUnrealize
    {
        add
        {
            TwoPointerDelegate unmanagedDelegate = (_, __) => value();
            var id = SignalConnectForEvent("unrealize", unmanagedDelegate);
            eventDatas.TryAdd(value, new(id, value, unmanagedDelegate));
        }
        remove
        {
            if (eventDatas.Remove(value, out var data))
                SignalDisconnectEvent(data.Id);
        }
    }

    public event Action OnTick
    {
        add
        {
            ThreePointerDelegate unmanagedDelegate = (_, __, ___) => value();
            var id = AddTickCallback(this, Marshal.GetFunctionPointerForDelegate((Delegate)unmanagedDelegate), 0, 0);
            eventDatas.TryAdd(value, new(id, value, unmanagedDelegate));
        }
        remove
        {
            if (eventDatas.Remove(value, out var data))
                RemoveTickCallback(this, (int)data.Id);
        }
    }

    #endregion

    #region Methods

    public void Show() => Show(this);
    public void Hide() => Hide(this);

    public Widget? GetParent() 
    {
        var ptr = GetParent(this);
        if (ptr == 0)
            return null;
        var res = new Widget();
        res.SetInternalHandle(ptr);
        res.CheckDiagnostics();
        return res;
    }

    /// <summary>
    /// Adds (or removes if add = false) a css class to this widget
    /// </summary>
    /// <param name="cssClass"></param>
    /// <param name="add">Adds the css class if true, otherwise removes the css class</param>
    public void AddCssClass(string cssClass, bool add = true)
    {
        if (add)
            AddCssClass(this, cssClass);
        else
            RemoveCssClass(this, cssClass);
    }

    public void GrabFocus() => GrabFocus(this);

    /// <summary>
    /// Sets a binding between this widget and a value in a given and attached DataContext. The DataContext can be set in a parent widget
    /// </summary>
    /// <param name="targetProperty"></param>
    /// <param name="property"></param>
    /// <param name="bindingFlags"></param>
    /// <param name="converter"></param>
    public void SetBinding(string targetProperty, string property,
        BindingFlags bindingFlags = BindingFlags.Default, Func<object?, object?>? converter = null)
    {
        var lifetime = Interlocked.Increment(ref bindingLifetime);
        var dataContext = DataContext;
        if (dataContext != null)
        {
            bool inChange = false;
            SetProperty(targetProperty, GetValue());

            var delegates = BindingsDelegates;
            if (delegates == null)
            {
                delegates = [];
                BindingsDelegates = delegates;
            }
            delegates.Add(targetProperty, OnChanged);
            dataContext.PropertyChanged += OnChanged;
            AddWeakRef(() =>
            {
                delegates.Remove(targetProperty);
                dataContext.PropertyChanged -= OnChanged;
            });

            if (bindingFlags.HasFlag(BindingFlags.Bidirectional))
                this[targetProperty].OnNotify += SetValue;

            void OnChanged(object? sender, PropertyChangedEventArgs e)
            {
                if (!inChange && e.PropertyName == property)
                    Gtk.BeginInvoke(200, () =>
                    {
                        if (lifetime != Volatile.Read(ref bindingLifetime))
                            return;
                        SetProperty(targetProperty, GetValue());
                    });
            }

            object? GetValue()
            {
                var type = dataContext.GetType();
                var propInfo = type?.GetProperty(property);
                var res = propInfo?.GetValue(dataContext);
                return converter?.Invoke(res) ?? res;
            }

            void SetValue()
            {
                inChange = true;
                var type = dataContext.GetType();
                var propInfo = type?.GetProperty(property);
                if (propInfo?.PropertyType != null)
                {
                    var val = GetProperty(targetProperty, propInfo.PropertyType);
                    propInfo?.SetValue(dataContext, val);
                }
                inChange = false;
            }
        }
        else
            Console.Error.WriteLine("Binding not possible: DataContext not set");
    }
    public void UnsetBinding(string targetProperty)
    {
        Interlocked.Increment(ref bindingLifetime);
        var delegates = BindingsDelegates;
        if (delegates != null && delegates.Remove(targetProperty, out var delegat))
            DataContext?.PropertyChanged -= delegat;
    }

    /// <summary>
    /// Sets a binding from a value in a given and attached DataContext to a css class of this object. 
    /// The DataContext can be set in a parent widget
    /// </summary>
    /// <param name="cssClass"></param>
    /// <param name="property"></param>
    /// <param name="converter"></param>
    public void SetBindingToCss(string cssClass, string property, Func<object?, bool>? converter = null)
    {
        var dataContext = DataContext;
        if (dataContext != null)
        {
            AddCssClass(cssClass, GetValue());

            var delegates = BindingsDelegates;
            if (delegates == null)
            {
                delegates = [];
                BindingsDelegates = delegates;
            }
            delegates.Add("css:" + cssClass, OnChanged);
            dataContext.PropertyChanged += OnChanged;
            AddWeakRef(() =>
            {
                delegates.Remove("css:" + cssClass);
                dataContext.PropertyChanged -= OnChanged;
        }   );

            void OnChanged(object? sender, PropertyChangedEventArgs e)
            {
                if (e.PropertyName == property)
                    AddCssClass(cssClass, GetValue());
            }

            bool GetValue()
            {
                var type = dataContext.GetType();
                var propInfo = type?.GetProperty(property);
                var res = propInfo?.GetValue(dataContext);
                return converter?.Invoke(res) ?? (bool?)res == true;
            }
        }
        else
            Console.Error.WriteLine($"Binding to css not possible: DataContext not set");
    }

    public void UnsetBindingToCss(string cssClass)
    {
        var delegates = BindingsDelegates;
        if (delegates != null && delegates.Remove("css:" + cssClass, out var delegat))
            DataContext?.PropertyChanged -= delegat;
    }

    /// <summary>
    /// Gets the style Context of this widget
    /// </summary>
    /// <returns></returns>
    public StyleContext GetStyleContext()
    {
        var res = GetStyleContext(this);
        res.AutoDestroyed = true;
        return res;
    }

    public void SetSizeRequest(int width, int height) => SetSizeRequest(this, width, height);

    public void QueueDraw() => QueueDraw(this);

    /// <summary>
    /// Inserts a <see cref="SimpleActionGroup"/> to this Widgets to attach Actions to it.
    /// </summary>
    /// <param name="name">The name of the group</param>
    /// <param name="group">The <see cref="SimpleActionGroup"/> to be included</param>
    public void InsertActionGroup(string name, SimpleActionGroup group) => InsertActionGroup(this, name, group);

    /// <summary>
    /// Adds an event controller to this widget
    /// </summary>
    /// <param name="controller"></param>
    public void AddController(EventController controller)
    {
        controller.AutoDestroyed = true;
        AddController(this, controller);
    }

    public void RemoveController(EventController controller)
        => RemoveController(this, controller);

    /// <summary>
    /// Adds shotcuts to this widget. It attaches a ShortcutController to achieve this
    /// </summary>
    /// <param name="shortcuts"></param>
    public void AddShortcuts(params Shortcut[] shortcuts)
    {
        var shortcutController = new ShortcutController();
        foreach (var shortcut in shortcuts)
            shortcutController.AddShortcut(shortcut);
        AddController(shortcutController);
    }

    /// <summary>
    /// Used to register a widget so it can be found by its Gtk handle value. Used for example in a ListBox, when callbacks delivering handles
    /// </summary>
    public void Register()
    {
        widgets.TryAdd(handle, this);
        AddWeakRef(() => widgets.Remove(handle));
    }

    /// <summary>
    /// Gets a registered widget by its Gtk handle
    /// </summary>
    /// <typeparam name="TWidget"></typeparam>
    /// <param name="widgetKey"></param>
    /// <returns></returns>
    public static TWidget? GetRegistered<TWidget>(nint widgetKey) where TWidget : Widget
        => widgets.TryGetValue(widgetKey, out var val) ? val as TWidget : null;

    /// <summary>
    /// Returns the root like a Window, or null if the widget is not contained inside a widget tree with a root widget
    /// </summary>
    /// <returns></returns>
    public Widget? GetRoot()
    {
        var ptr = GetRoot(this);
        if (ptr == 0)
            return null;
        var res = new Widget();
        res.SetInternalHandle(ptr);
        res.CheckDiagnostics();
        return res;
    }

    public Widget? GetFirstChild()
    {
        var p = GetFirstChild(this);
        if (p == 0)
            return null;
        var res = new Widget();
        res.SetInternalHandle(p);
        res.AutoDestroyed = true;
        return res;
    }

    public Widget? GetNextSibling()
    {
        var p = GetNextSibling(this);
        if (p == 0)
            return null;
        var res = new Widget();
        res.SetInternalHandle(p);
        res.AutoDestroyed = true;
        return res;
    }

    public IEnumerable<Widget> GetChildren()
    {
        var w = GetFirstChild();
        if (w == null)
            yield break; 
        yield return w;
        while (true)
        {
            w = w.GetNextSibling();
            if (w == null)
                yield break;
            yield return w;
        }
    }

    public bool IsFocus() => IsFocus(this);

    #endregion

    #region Constructor

    public Widget() : base() => AutoDestroyed = true;

    public Widget(Builder builder, string? name, Action<nint> replaceParent)
        : this(builder, name)
    {
        replaceParent(GetInternalHandle());
    }

    public Widget(Builder builder, string? name = null) : this()
    {
        if (name != null)
        {
            SetInternalHandle(builder.GetWidgetPtr(name));
            Name = name;
            CheckDiagnostics();
        }

        var widgetFields = GetType()
            .GetFields(System.Reflection.BindingFlags.Instance |
               System.Reflection.BindingFlags.NonPublic |
               System.Reflection.BindingFlags.Public)
            .Select(f => new
            {
                Field = f,
                Attribute = f.GetCustomAttribute<WidgetAttribute>()
            })
            .Where(x => x.Attribute != null);
        foreach (var field in widgetFields)
        {
            var templateElementName = field.Attribute!.Name ?? field.Field.Name;
            var p = builder.GetWidgetPtr(templateElementName);
            if (p != 0)
            {
                var widgetType = field.Field.FieldType;
                var ctor = widgetType.GetConstructor([typeof(Builder), typeof(string)]);
                if (ctor != null)
                {
                    var instance = (ctor != null
                        ? field.Attribute.Template != null
                        ? CreateInnerWidget(ctor, builder, field.Attribute.Template, templateElementName)
                        : ctor.Invoke([builder, templateElementName])
                        : Activator.CreateInstance(widgetType)) as Widget;
                    if (field.Attribute.Template == null)
                        instance?.SetInternalHandle(p);
                    field.Field.SetValue(this, instance);
                }
                else
                {
                    ctor = widgetType.GetConstructor([typeof(Builder), typeof(string), typeof(nint)]);
                    if (ctor == null)
                    {
                        Console.Error.WriteLine(
    @$"===================================================
    W A R N I N G
    {templateElementName} could not be built from template, ctor(Builder, string) is missing
                        
    ===================================================");
                        continue;
                    }
                    else
                    {
                        var instance = (ctor != null
                            ? field.Attribute.Template != null
                            ? CreateAndReplaceInnerWidget(ctor, builder, field.Attribute.Template, templateElementName)
                            : ctor.Invoke([builder, templateElementName])
                            : Activator.CreateInstance(widgetType)) as Widget;
                        if (field.Attribute.Template == null)
                            instance?.SetInternalHandle(p);
                        field.Field.SetValue(this, instance);
                    }
                }
            }
        }

        object CreateInnerWidget(ConstructorInfo ctor, Builder builder, string innerTemplate, string name)
        {
            using var innerBuilder = Builder.FromDotNetResource(innerTemplate);

            var container = new Box();
            container.SetInternalHandle(builder.GetWidgetPtr(name));
            container.CheckDiagnostics();
            var obj = ctor.Invoke([innerBuilder, name]);
            if (obj is Widget w)
                container.Append(w);
            return obj;
        }

        object CreateAndReplaceInnerWidget(ConstructorInfo ctor, Builder builder, string innerTemplate, string name)
        {
            using var innerBuilder = Builder.FromDotNetResource(innerTemplate);
            var container = new Box();
            container.SetInternalHandle(builder.GetWidgetPtr(name));
            container.CheckDiagnostics();
            var obj = ctor.Invoke([innerBuilder, name, GetParent(container)]);
            return obj;
        }
    }

    #endregion

    #region Internals

    Dictionary<string, PropertyChangedEventHandler>? BindingsDelegates
    {
        get => GetManagedData<Dictionary<string, PropertyChangedEventHandler>>(BINDINGS_DELEGATES);
        set => SetManagedData(BINDINGS_DELEGATES, value);
    }

    protected override void OnDiagnostics()
        => Console.WriteLine(Name != null ? $"{GetType().Name} {Name} finalized" : $"{GetType().Name} finalized");

    internal const string DATA_CONTEXT = "DATA_CONTEXT";
    internal const string BINDINGS_DELEGATES = "BINDINGS_DELEGATES";

    internal static int GetRegisteredWidgetCount() => widgets.Count;

    static readonly Dictionary<nint, Widget> widgets = [];

    long bindingLifetime;

    #endregion

    #region P/Invoke

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_insert_after", CallingConvention = CallingConvention.Cdecl)]
    internal extern static void InsertAfter(Widget widget, Widget parent, Widget? previous);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_set_name", CallingConvention = CallingConvention.Cdecl)]
    internal extern static void SetWidgetName(Widget widget, string name);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_get_name", CallingConvention = CallingConvention.Cdecl)]
    extern static IntPtr GetWidgetName(Widget widget);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_show", CallingConvention = CallingConvention.Cdecl)]
    extern static void Show(Widget widget);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_set_margin_start", CallingConvention = CallingConvention.Cdecl)]
    extern static void SetMarginStart(Widget widget, int margin);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_set_margin_end", CallingConvention = CallingConvention.Cdecl)]
    extern static void SetMarginEnd(Widget widget, int margin);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_set_margin_top", CallingConvention = CallingConvention.Cdecl)]
    extern static void SetMarginTop(Widget widget, int margin);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_set_margin_bottom", CallingConvention = CallingConvention.Cdecl)]
    extern static void SetMarginBottom(Widget widget, int margin);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_get_margin_start", CallingConvention = CallingConvention.Cdecl)]
    extern static int GetMarginStart(Widget widget);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_get_margin_end", CallingConvention = CallingConvention.Cdecl)]
    extern static int GetMarginEnd(Widget widget);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_get_margin_top", CallingConvention = CallingConvention.Cdecl)]
    extern static int GetMarginTop(Widget widget);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_get_margin_bottom", CallingConvention = CallingConvention.Cdecl)]
    extern static int GetMarginBottom(Widget widget);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_set_tooltip_text", CallingConvention = CallingConvention.Cdecl)]
    extern static void SetTooltipText(Widget widget, string text);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_get_tooltip_text", CallingConvention = CallingConvention.Cdecl)]
    extern static nint GetTooltipText(Widget widget);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_get_parent", CallingConvention = CallingConvention.Cdecl)]
    extern static nint GetParent(Widget widget);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_add_css_class", CallingConvention = CallingConvention.Cdecl)]
    extern static void AddCssClass(Widget widget, string cssClass);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_remove_css_class", CallingConvention = CallingConvention.Cdecl)]
    extern static void RemoveCssClass(Widget widget, string cssClass);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_get_style_context", CallingConvention = CallingConvention.Cdecl)]
    extern static StyleContext GetStyleContext(Widget widget);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_queue_draw", CallingConvention = CallingConvention.Cdecl)]
    extern static void QueueDraw(Widget widget);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_grab_focus", CallingConvention = CallingConvention.Cdecl)]
    extern static void GrabFocus(Widget widget);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_set_visible", CallingConvention = CallingConvention.Cdecl)]
    extern static void SetVisible(Widget widget, bool visible);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_get_visible", CallingConvention = CallingConvention.Cdecl)]
    extern static bool GetVisible(Widget widget);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_insert_action_group", CallingConvention = CallingConvention.Cdecl)]
    extern static void InsertActionGroup(Widget widget, string name, SimpleActionGroup group);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_add_controller", CallingConvention = CallingConvention.Cdecl)]
    extern static void AddController(Widget widget, EventController controller);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_remove_controller", CallingConvention = CallingConvention.Cdecl)]
    extern static void RemoveController(Widget widget, EventController controller);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_set_halign", CallingConvention = CallingConvention.Cdecl)]
    extern static void SetHAlign(Widget widget, Align align);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_set_valign", CallingConvention = CallingConvention.Cdecl)]
    extern static void SetVAlign(Widget widget, Align align);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_get_halign", CallingConvention = CallingConvention.Cdecl)]
    extern static Align GetHAlign(Widget widget);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_get_valign", CallingConvention = CallingConvention.Cdecl)]
    extern static Align GetVAlign(Widget widget);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_set_hexpand", CallingConvention = CallingConvention.Cdecl)]
    extern static void SetHExpand(Widget widget, bool value);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_set_vexpand", CallingConvention = CallingConvention.Cdecl)]
    extern static void SetVExpand(Widget widget, bool value);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_get_hexpand", CallingConvention = CallingConvention.Cdecl)]
    extern static bool GetHExpand(Widget widget);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_get_vexpand", CallingConvention = CallingConvention.Cdecl)]
    extern static bool GetVExpand(Widget widget);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_get_opacity", CallingConvention = CallingConvention.Cdecl)]
    extern static double GetOpacity(Widget widget);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_set_opacity", CallingConvention = CallingConvention.Cdecl)]
    extern static void SetOpacity(Widget widget, double opacity);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_hide", CallingConvention = CallingConvention.Cdecl)]
    extern static void Hide(Widget widget);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_set_size_request", CallingConvention = CallingConvention.Cdecl)]
    extern static void SetSizeRequest(Widget widget, int width, int height);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_get_sensitive", CallingConvention = CallingConvention.Cdecl)]
    extern static bool GetSensitive(Widget widget);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_set_sensitive", CallingConvention = CallingConvention.Cdecl)]
    extern static void SetSensitive(Widget widget, bool value);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_get_first_child", CallingConvention = CallingConvention.Cdecl)]
    extern static nint GetFirstChild(Widget widget);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_get_next_sibling", CallingConvention = CallingConvention.Cdecl)]
    extern static nint GetNextSibling(Widget widget);

    [DllImport(Libs.LibGtk, EntryPoint = "gtk_widget_get_root", CallingConvention = CallingConvention.Cdecl)]
    extern static nint GetRoot(Widget widget);

    [DllImport(Libs.LibGtk, CallingConvention = CallingConvention.Cdecl, EntryPoint = "gtk_widget_get_height")]
    public static extern int GetHeight(Widget widget);

    [DllImport(Libs.LibGtk, CallingConvention = CallingConvention.Cdecl, EntryPoint = "gtk_widget_get_width")]
    static extern int GetWidth(Widget widget);

    [DllImport(Libs.LibGtk, CallingConvention = CallingConvention.Cdecl, EntryPoint = "gtk_paned_set_start_child")]
    internal static extern int PanedSetStartChild(nint widget, nint child);

    [DllImport(Libs.LibGtk, CallingConvention = CallingConvention.Cdecl, EntryPoint = "gtk_paned_set_end_child")]
    internal static extern int PanedSetEndChild(nint widget, nint child);

    [DllImport(Libs.LibGtk, CallingConvention = CallingConvention.Cdecl, EntryPoint = "gtk_widget_add_tick_callback")]
    static extern int AddTickCallback(Widget widget, nint cb, nint _, nint __);

    [DllImport(Libs.LibGtk, CallingConvention = CallingConvention.Cdecl, EntryPoint = "gtk_widget_remove_tick_callback")]
    static extern void RemoveTickCallback(Widget widget, int id);

    [DllImport(Libs.LibGtk, CallingConvention = CallingConvention.Cdecl, EntryPoint = "gtk_widget_is_focus")]
    static extern bool IsFocus(Widget widget);
        
    #endregion
}

public static class WidgetExtensions
{
    public static THandle SetName<THandle>(this THandle widget, string name)
        where THandle : Widget
        => widget.SideEffect(w => Widget.SetWidgetName(w, name));

    /// <summary>
    /// Sets all 4 Margins at once
    /// </summary>
    public static THandle Margin<THandle>(this THandle widget, int margin)
        where THandle : Widget
        => widget.SideEffect(w => w.Margin = margin);

    public static THandle MarginStart<THandle>(this THandle widget, int margin)
        where THandle : Widget
        => widget.SideEffect(w => w.MarginStart = margin);

    public static THandle MarginEnd<THandle>(this THandle widget, int margin)
        where THandle : Widget
        => widget.SideEffect(w => w.MarginEnd = margin);

    public static THandle MarginTop<THandle>(this THandle widget, int margin)
        where THandle : Widget
        => widget.SideEffect(w => w.MarginTop = margin);
    public static THandle MarginBottom<THandle>(this THandle widget, int margin)
        where THandle : Widget
        => widget.SideEffect(w => w.MarginBottom = margin);
    public static THandle HAlign<THandle>(this THandle widget, Align align)
        where THandle : Widget
        => widget.SideEffect(w => w.HAlign = align);

    public static THandle VAlign<THandle>(this THandle widget, Align align)
        where THandle : Widget
        => widget.SideEffect(w => w.VAlign = align);

    public static THandle Tooltip<THandle>(this THandle widget, string text)
        where THandle : Widget
        => widget.SideEffect(w => w.TooltipText = text);

    public static THandle Visible<THandle>(this THandle widget, bool value = true)
        where THandle : Widget
        => widget.SideEffect(w => w.Visible = value);

    /// <summary>
    /// Sets a binding between this widget and a value in a given and attached DataContext. The DataContext can be set in a parent widget
    /// </summary>
    public static THandle Binding<THandle>(this THandle target, string targetProperty, string property, BindingFlags bindingFlags = BindingFlags.Default,
         Func<object?, object?>? converter = null)
             where THandle : Widget
         => target.SideEffect(t => t.SetBinding(targetProperty, property, bindingFlags, converter));

    /// <summary>
    /// Adds a css class to this widget
    /// </summary>
    public static THandle CssClass<THandle>(this THandle widget, string cssClass)
        where THandle : Widget
        => widget.SideEffect(w => w.AddCssClass(cssClass));

    /// <summary>
    /// Used to register a widget so it can be found by its Gtk handle value. Used for example in a ListBox, when callbacks delivering handles
    /// </summary>
    /// <typeparam name="THandle"></typeparam>
    /// <param name="widget"></param>
    /// <returns></returns>
    public static THandle RegisterWidget<THandle>(this THandle widget)
        where THandle : Widget
        => widget.SideEffect(w => w.Register());

    public static THandle SizeRequest<THandle>(this THandle widget, int width, int height)
        where THandle : Widget
        => widget.SideEffect(w => w.SetSizeRequest(width, height));

    public static THandle InsertAfter<THandle>(this THandle widget, Widget child, Widget? previous = null)
        where THandle : Widget
        => widget.SideEffect(w => Widget.InsertAfter(child, w, previous ?? new Widget()));

    public static void PanedSetStartChild(this nint paned, nint child) => Widget.PanedSetStartChild(paned, child);
    public static void PanedSetEndChild(this nint paned, nint child) => Widget.PanedSetEndChild(paned, child);
}

