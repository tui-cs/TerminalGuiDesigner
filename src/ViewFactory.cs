using System.Collections.ObjectModel;
using System.Data;
using Terminal.Gui;
using Terminal.Gui.App;
using Terminal.Gui.Drawing;
using Terminal.Gui.Input;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;
using TerminalGuiDesigner.Operations.MenuOperations;
using Attribute = Terminal.Gui.Drawing.Attribute;

namespace TerminalGuiDesigner;

/// <summary>
///   Creates new <see cref="View" /> instances configured to have sensible dimensions
///   and content for dragging/configuring in the designer.
/// </summary>
public static class ViewFactory
{
    /// <summary>
    ///   A constant defining the default text for a new menu item added via the <see cref="ViewFactory" />
    /// </summary>
    /// <remarks>
    ///   <see cref="AddMenuOperation" /> adds a new top level menu (e.g. File, Edit etc.).<br />
    ///   In the designer, all menus must have at least 1 <see cref="MenuItem" /> under them, so it will be
    ///   created with a single <see cref="MenuItem" /> in it, already.<br />
    ///   That item will bear this text.<br /><br />
    ///   This string should be used by any other areas of code that want to create new <see cref="MenuItem" /> under
    ///   a top/sub menu (e.g. <see cref="ViewFactory" />).
    /// </remarks>
    /// <value>The string "Edit Me"</value>
    /// <seealso cref="DefaultMenuBarItems" />
    internal const string DefaultMenuItemText = "Edit Me";

    internal static readonly Type[] KnownUnsupportedTypes =
    [
        typeof( Runnable ),
        typeof( Dialog ),
        typeof( FileDialog ),
        typeof( SaveDialog ),
        typeof( OpenDialog ),

        // BUG These seem to cause stack overflows in CreateSubControlDesigns (see TestAddView_RoundTrip)
        typeof( Wizard ),
        typeof( WizardStep ),

        // This is unstable when added directly as a view see https://github.com/tui-cs/Terminal.Gui/issues/3664
        typeof(Shortcut),

        typeof(CharMap),
        typeof(LegendAnnotation),
        typeof(ScrollBar),
        typeof(ScrollSlider),


        typeof(FlagSelector),
        typeof(FlagSelector<>),
        typeof(Dialog<>),
        typeof(Prompt<,>),
        typeof(FlagSelector<>),
        typeof(Runnable<>),

        // Could proably support later on
        typeof(OptionSelector<>),
        typeof(DropDownList<>),
        typeof(Popover<,>),
        typeof(ListView<>),
        typeof(ToolTipHost<>),
        typeof(RunnableWrapper<,>),
        typeof(MarginView),
        typeof(AttributePicker),


        typeof(BorderView),
        typeof(Bar),
        
        // Not looked at these yet
        typeof(Markdown),
        typeof(MarkdownCodeBlock),
        typeof(MarkdownTable),

        // All are MenuBar subcomponents
        typeof(Menu),
        typeof(MenuBarItem),
        typeof(MenuItem),
        typeof(MenuItem),
        typeof(PopoverMenu),


        typeof(PaddingView),

        typeof(ScrollButton),
        typeof(StatusBar),
        typeof(Tabs),
        typeof(TitleView),

        // Only point of this view is to have a regex validation on view but we don't have designer yet for regex type
        typeof(TextValidateField),

        typeof(LinearSelector<>),
        typeof(LinearMultiSelector<>)
    ];

    /// <summary>
    ///   Gets a new instance of a default <see cref="MenuBarItem" />[], to include as the default initial
    ///   <see cref="MenuBar.Menus" />
    ///   collection of a new <see cref="MenuBar" />
    /// </summary>
    /// <value>
    ///   A single menu bar item with default text.
    /// </value>
    internal static MenuBarItem[] DefaultMenuBarItems
    {
        get
        {
            return
            [
                new MenuBarItem( "_File",
                     [ new MenuItem( DefaultMenuItemText, string.Empty, static ( ) => { } )] ){
                    Key = Key.F9
                }
            ];
        }
    }

    /// <summary>
    ///   Gets all <see cref="View" /> Types that are supported by <see cref="ViewFactory" />.
    /// </summary>
    /// <value>An <see cref="IEnumerable{T}" /> of <see cref="Type" />s supported by <see cref="ViewFactory" />.</value>
    public static IEnumerable<Type> SupportedViewTypes { get; } =
        typeof(View).Assembly.GetTypes()
                    .Append(typeof(Terminal.Gui.Editor.Editor))
                    .Where(unfilteredType => unfilteredType is
                    {
                        IsInterface: false,
                        IsAbstract: false,
                        IsPublic: true,
                        IsValueType: false
                    })
                    .Where(filteredType => filteredType == typeof(View) || filteredType.IsSubclassOf(typeof(View))
                        && filteredType != typeof(AdornmentView))
                    .Except(KnownUnsupportedTypes)
                    // Slider is an alias of Slider<object> so don't offer that
                    .Where(vt => vt != typeof(LinearRange))
                    // Existing designs can still load obsolete controls.
                    .Where(vt => !vt.IsDefined(typeof(ObsoleteAttribute), inherit: false));

    private static bool IsSupportedType( this Type t )
    {
        return t == typeof( Window ) ||!KnownUnsupportedTypes.Contains( t );
    }

    /// <summary>
    ///   Creates a new instance of a <see cref="View" /> of Type <typeparamref name="T" /> with
    ///   size/placeholder values that make it easy to see and design in the editor.
    /// </summary>
    /// <typeparam name="T">
    ///   A concrete descendant type of <see cref="View" /> that does not exist in the
    ///   <see cref="KnownUnsupportedTypes" /> collection and which has a public constructor.
    /// </typeparam>
    /// <param name="width">
    ///   An optional width of the requested view. Default values are dependent on the requested
    ///   type, if not supplied.
    /// </param>
    /// <param name="height">
    ///   An optional height of the requested view. Default values are dependent on the requested
    ///   type, if not supplied.
    /// </param>
    /// <param name="text">Initial text for the new view. Only used if it is relevant.</param>
    /// <exception cref="NotSupportedException">If an unsupported type is requested</exception>
    /// <returns>
    ///   A new instance of <typeparamref name="T" /> with the specified dimensions or defaults, if not provided.
    /// </returns>
    /// <remarks>
    ///   <typeparamref name="T" /> must inherit from <see cref="View" />, must have a public constructor, and must
    ///   not exist in the <see cref="KnownUnsupportedTypes" /> collection, at run-time.
    /// </remarks>
    public static T Create<T>(int? width = null, int? height = null, string? text = null )
        where T : View, new( )
    {
        if ( !IsSupportedType( typeof( T ) ) )
        {
            throw new NotSupportedException( $"Requested type {typeof( T ).Name} is not supported" );
        }

        T newView = new( );



        switch ( newView )
        {
            case Button:
            case CheckBox:
            case Label:
            case Link:
                newView.SetActualText(text ?? "Heya");
                SetDefaultDimensionsDimAuto(newView);
                break;
            case ColorPicker:
                newView.Width = width ?? 20;
                newView.Height = Dim.Auto();
                break;

            // leave with default dimensions
            case ColorPicker16:
            case NumericUpDown<int>:
            case NumericUpDown<long>:
            case NumericUpDown<double>:
            case NumericUpDown<float>:
            case NumericUpDown<decimal>:
                break;
            case Terminal.Gui.Editor.Editor:
                SetDefaultDimensions(newView, width ?? 10, height ?? 4);
                break;
            case Line:
            case LinearRange:
                break;
            case TableView tv:
                var dt = new DataTable( );
                dt.Columns.Add( "Column 0" );
                dt.Columns.Add( "Column 1" );
                dt.Columns.Add( "Column 2" );
                dt.Columns.Add( "Column 3" );
                SetDefaultDimensions( newView, width ?? 50, height ?? 5 );
                tv.Table = new DataTableSource( dt );
                break;
            case TimeEditor te:
                SetDefaultDimensions(newView, width ?? 10, height ?? 1);
                break;
            case DateEditor de:
                SetDefaultDimensions(newView, width ?? 10, height ?? 1);
                break;
            case TextValidateField tvf:
                tvf.Provider = new TextRegexProvider( ".*" );
                tvf.Text = text ?? "Heya";
                SetDefaultDimensions( newView, width ?? 5, height ?? 1 );
                break;
            case TextField tf:
                tf.Text = text ?? "Heya";
                SetDefaultDimensions( newView, width ?? 5, height ?? 1 );
                break;
            case ProgressBar pb:
                pb.ProgressBarStyle = ProgressBarStyle.Blocks;
                pb.ProgressBarFormat = ProgressBarFormat.Simple;
                pb.SegmentCharacter = new System.Text.Rune('▌');
                pb.Fraction = 1f;
                SetDefaultDimensions( newView, width ?? 10, height ?? 1 );
                break;
            case MenuBar mb:
                mb.Menus = DefaultMenuBarItems;
                break;
            case StatusBar sb:
                sb.SetShortcuts(new[] { new Shortcut( Key.F1, "F1 - Edit Me", null ) });
                break;
            case OptionSelector rg:
                rg.Labels = new string[] { "Option 1", "Option 2" };
                SetDefaultDimensions( newView, width ?? 10, height ?? 2 );
                break;
            case GraphView gv:
                gv.GraphColor = new Attribute( Color.White, Color.Black );
                SetDefaultDimensions( newView, width ?? 20, height ?? 5 );
                break;
            case ListView lv:
                lv.SetSource( new ObservableCollection<string> { "Item1", "Item2", "Item3" } );
                SetDefaultDimensions( newView, width ?? 20, height ?? 3 );
                break;
            case FrameView:
            case HexView:
                newView.SetActualText( text ?? "Heya" );
                SetDefaultDimensions( newView, width ?? 10, height ?? 5 );
                break;
            case Window:
                SetDefaultDimensions( newView, width ?? 10, height ?? 5 );
                break;
            case TreeView:
                SetDefaultDimensions( newView, width ?? 16, height ?? 5 );
                break;
            case Bar:
                SetDefaultDimensions(newView,width?? 4, height?? 1);
                newView.SetActualText(text ?? "Heya");
                break;
            case TreeView<FileSystemInfo> fstv:
                fstv.TreeBuilder = new DelegateTreeBuilder<FileSystemInfo>((p) =>
                {
                    try
                    {
                        return p is DirectoryInfo d ? d.GetFileSystemInfos() : Enumerable.Empty<FileSystemInfo>();
                    }
                    catch (Exception)
                    {
                        return Enumerable.Empty<FileSystemInfo>();
                    }
                },(f)=>f is DirectoryInfo);

                SetDefaultDimensions(newView, width ?? 16, height ?? 5);
                break;
            case DatePicker:
                // Use defaults
                break;
            case SpinnerView sv:
                sv.AutoSpin = true;
                sv.Width = 1;
                sv.Height = 1;

                break;
            case not null when newView.GetType( ).IsSubclassOf( typeof(View) ):
                // Case for view inheritors
                SetDefaultDimensions( newView, width ?? 5, height ?? 1 );
                break;
            case { }:
                newView.SetActualText( text ?? "Heya" );
                SetDefaultDimensions(newView, 10, 5);
                break;
            case null:
                throw new InvalidOperationException( $"Unexpected null result from type {typeof( T ).Name} constructor." );
        }

        SetupLinearRangeOptions(newView);
         
        return newView;

        static void SetDefaultDimensions( T v, int width = 5, int height = 1 )
        {
            v.Width = v.Width is DimFill ? width : Math.Max(v.GetContentSize().Width, width);

            v.Height = v.Height is DimFill ? height : Math.Max( v.GetContentSize().Height, height );
        }
        static void SetDefaultDimensionsDimAuto(T v)
        {
            v.Width = Dim.Auto();
            v.Height = Dim.Auto();
        }
    }

    private static void SetupLinearRangeOptions<T>(T newView) where T : View, new()
    {
        if (newView is LinearRange<bool> lrb)
        {
            lrb.Options = new List<LinearRangeOption<bool>>([
                new LinearRangeOption<bool>("True", new System.Text.Rune('T'), true),
                new LinearRangeOption<bool>("False", new System.Text.Rune('F'), false),
            ]);
            lrb.Width = 10;
            lrb.Height = 2;
        }
        else if (newView is LinearRange<int> lri)
        {
            lri.Options = new List<LinearRangeOption<int>>([
                new LinearRangeOption<int>("One", new System.Text.Rune('1'), 1),
                new LinearRangeOption<int>("Two", new System.Text.Rune('2'), 2),
                new LinearRangeOption<int>("Three", new System.Text.Rune('3'), 3),
            ]);
            lri.Width = 10;
            lri.Height = 2;
        }
        else if (newView is LinearRange<double> lrd)
        {
            lrd.Options = new List<LinearRangeOption<double>>([
                new LinearRangeOption<double>("Low", new System.Text.Rune('L'), 0.0),
                new LinearRangeOption<double>("Mid", new System.Text.Rune('M'), 0.5),
                new LinearRangeOption<double>("High", new System.Text.Rune('H'), 1.0),
            ]);
            lrd.Width = 18;
            lrd.Height = 2;
        }
        else if (newView is LinearRange<string> lrs)
        {
            lrs.Options = new List<LinearRangeOption<string>>([
                new LinearRangeOption<string>("Option 1", new System.Text.Rune('1'), "Option 1"),
                new LinearRangeOption<string>("Option 2", new System.Text.Rune('2'), "Option 2"),
                new LinearRangeOption<string>("Option 3", new System.Text.Rune('3'), "Option 3"),
            ]);
            lrs.Width = 25;
            lrs.Height = 2;
        }
    }

    /// <summary>
    ///   Creates a new instance of <see cref="View" /> of <see cref="Type" /> <paramref name="requestedType" /> with
    ///   size/placeholder values that make it easy to see and design in the editor.
    /// </summary>
    /// <param name="requestedType">
    ///   A <see cref="Type" /> of <see cref="View" />.<br />
    ///   See <see cref="SupportedViewTypes" /> for the full list of allowed Types.
    /// </param>
    /// <returns>A new instance of <see cref="Type" /> <paramref name="requestedType" />.</returns>
    /// <exception cref="Exception">Thrown if <see cref="Type" /> is not a subclass of <see cref="View" />.</exception>
    /// <remarks>Delegates to <see cref="Create{T}" />, for types supported by that method.</remarks>
    [Obsolete("Use Create<T>() for known types or CreateForType(Type) for runtime types.")]
    public static View Create(Type requestedType) => CreateForType(requestedType);

    /// <summary>Creates a view when the requested type is determined at runtime.</summary>
    public static View CreateForType(Type requestedType)
    {
        if (requestedType.IsGenericType)
        {
            var method = typeof(ViewFactory).GetMethods().Single(m=>m.Name=="Create" && m.IsGenericMethodDefinition);
            method = method.MakeGenericMethod(requestedType) ?? throw new Exception("Could not find Create<T> method on ViewFactory");

            return (View)(method.Invoke(null, new object?[] { null, null, null }) ?? throw new Exception("ViewFactory.Create resulted in null"));
        }

        return requestedType switch
        {
            null => throw new ArgumentNullException( nameof( requestedType ) ),
            { } t when t == typeof( Button ) => Create<Button>( ),
            { } t when t == typeof( Line ) => Create<Line>( ),
            { } t when t == typeof( LinearRange ) => Create<LinearRange>( ),
            { } t when t == typeof(DateEditor) => Create<DateEditor>(),
            { } t when t == typeof(TimeEditor) => Create<TimeEditor>(),
            { } t when t == typeof(Label) => Create<Label>(),
            { } t when t == typeof(Terminal.Gui.Editor.Editor) => Create<Terminal.Gui.Editor.Editor>(),
            { } t when t == typeof(ColorPicker) => Create<ColorPicker>(),
            { } t when t.IsAssignableTo( typeof( CheckBox ) ) => Create<CheckBox>( ),
            { } t when t.IsAssignableTo( typeof( TableView ) ) => Create<TableView>( ),
{ } t when t.IsAssignableTo( typeof( OptionSelector ) ) => Create<OptionSelector>( ),
            { } t when t.IsAssignableTo( typeof( MenuBar ) ) => Create<MenuBar>( ),
            { } t when t.IsAssignableTo( typeof( StatusBar ) ) => Create<StatusBar>( ),
            { } t when t == typeof( TextValidateField ) => Create<TextValidateField>( ),
            { } t when t == typeof( ProgressBar ) => Create<ProgressBar>( ),
            { } t when t == typeof( View ) => Create<View>( ),
            { } t when t == typeof(ColorPicker) => Create<ColorPicker>(),
            { } t when t == typeof(ColorPicker16) => Create<ColorPicker16>(),
            { } t when t == typeof( Window ) => Create<Window>( ),
            { } t when t == typeof( TextField ) => Create<TextField>( ),
            { } t when t.IsAssignableTo( typeof( GraphView ) ) => Create<GraphView>( ),
            { } t when t.IsAssignableTo( typeof( ListView ) ) => Create<ListView>( ),
            { } t when t == typeof( Line ) => Create<Line>( ),
            { } t when t == typeof( TreeView ) => Create<TreeView>( ),
            { } t when t.IsAssignableTo( typeof( SpinnerView ) ) => Create<SpinnerView>( ),
            { } t when t.IsAssignableTo( typeof( FrameView ) ) => Create<FrameView>( ),
            { } t when t.IsAssignableTo( typeof( HexView ) ) => Create<HexView>( ),
{ } t when t.IsAssignableTo( typeof( LegendAnnotation ) ) => Create<LegendAnnotation>( ),
            { } t when t.IsAssignableTo( typeof( DatePicker ) ) => Create<DatePicker>( ),
            _ => ReflectionHelpers.GetDefaultViewInstance( requestedType )
        };
    }

    /// <summary>Creates a new view with the same generic type as the supplied view.</summary>
    public static T CreateAnother<T>( T oneOfThese )
        where T : View, new( )
    {
        return Create<T>( );
    }

}
