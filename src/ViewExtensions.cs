using System.Reflection;
using Terminal.Gui;
using Terminal.Gui.App;
using Terminal.Gui.Drawing;
using Terminal.Gui.Input;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;
using static Terminal.Gui.ViewBase.View;

namespace TerminalGuiDesigner;

/// <summary>
/// Extension methods for <see cref="View"/> <see langword="class"/>.
/// </summary>
public static class ViewExtensions
{
    /// <summary>Finds the deepest view at a screen position.</summary>
    public static View? FindDeepestView(IApplication app, Point screenPoint)
    {
        return View.GetViewsAtLocation(app.TopRunnableView, screenPoint).LastOrDefault(v=> v!= null);
    }
    /// <summary>
    /// Returns the sub-views of <paramref name="v"/> skipping out any
    /// public views used by the Terminal.Gui API e.g. the 'ContentView'
    /// invisible sub view of the 'Window' class.
    /// <para>
    /// </para>
    /// </summary>
    /// <param name="v"><see cref="View"/> whose children you want to find.</param>
    /// <returns>All <see cref="View"/> that user perceives as within <paramref name="v"/> skipping over
    /// any Terminal.Gui artifacts (e.g. ContentView).</returns>
    public static IReadOnlyCollection<View> GetActualSubviews(this View v)
    {
        return v.SubViews;
    }

    /// <summary>
    /// Returns the Text property.  This deals with some Views (e.g. Button, TextField)
    /// having two Text properties (use of <see langword="new"/> keyword).
    /// <code>
    /// See https://github.com/migueldeicaza/gui.cs/issues/1619
    /// </code>
    /// </summary>
    /// <param name="view"><see cref="View"/> you want to retrieve instance member Text for
    /// (effectively treating Terminal.Gui use of <see langword="new"/> as <see langword="virtual"/>
    /// on properties).</param>
    /// <returns>Text property declared on the underlying type of <paramref name="view"/> (E.g.
    /// Button.Text not View.Text).</returns>
    public static PropertyInfo GetActualTextProperty(this View view)
    {
        return view.GetType().GetProperty("Text") ?? typeof(View).GetProperty("Text") ?? throw new Exception("Expected property 'Text' on Type 'View' was missing");
    }

    /// <summary>
    /// Sets the Text property.  This deals with some Views (e.g. Button, TextField)
    /// having two Text properties (use of <see langword="new"/> keyword).
    /// <code>
    /// See https://github.com/migueldeicaza/gui.cs/issues/1619
    /// </code>
    /// </summary>
    /// <param name="view"><see cref="View"/> to set Text property on.</param>
    /// <param name="text">Value to set.</param>
    public static void SetActualText(this View view, string text)
    {
        if (view is TextField f)
        {
            f.Text = text;
        }
        else
        if (view is Button b)
        {
            b.Text = text;
        }
        else
        if (view is CheckBox cb)
        {
            cb.Text = text;
        }
        else
        if (view is FrameView fr)
        {
            fr.Title = text;
        }
        else
        if (view is Window w)
        {
            w.Title = text;
        }
        else
        {
            view.Text = text;
        }
    }

    /// <summary>
    /// <para>
    /// Returns the <see cref="View.Text"/> of <paramref name="view"/> in a way
    /// that avoids the Terminal.Gui casting issues around use of the <see langword="new"/>
    /// keyword on this property.
    /// </para>
    /// <para>
    /// See https://github.com/tui-cs/Terminal.Gui/issues/1619 for more info.
    /// </para>
    /// </summary>
    /// <param name="view">The <see cref="View"/> whose text you want.</param>
    /// <returns>Text of <paramref name="view"/>.</returns>
    public static string GetActualText(this View view)
    {
        if (view is TextField f)
        {
            return f.Text?.ToString() ?? string.Empty;
        }
        else
        if (view is Button b)
        {
            return b.Text?.ToString() ?? string.Empty;
        }
        else
        if (view is CheckBox cb)
        {
            return cb.Text?.ToString() ?? string.Empty;
        }
        else
        {
            return view.Text?.ToString() ?? string.Empty;
        }
    }

    /// <summary>
    /// <para>Some Views have hidden sub-views e.g. TabView, ComboBox etc
    /// Sometimes the most focused view is a sub element.  This method
    /// returns the <see cref="Design"/> for <paramref name="view"/> or goes up
    /// the hierarchy and finds the first parent that is designable.
    /// </para>
    /// <para>This method differs from <see cref="GetNearestContainerDesign(View)"/>
    /// because it will first check if <paramref name="view"/> itself has a
    /// <see cref="Design"/> and returns that if so.</para>
    /// </summary>
    /// <param name="view">The <see cref="View"/> you want the nearest <see cref="Design"/> to.</param>
    /// <returns><see cref="Design"/> associated with <paramref name="view"/> or its
    /// closest designed parent.</returns>
    public static Design? GetNearestDesign(this View? view)
    {
        if (view is null)
        {
            return null;
        }

        if (view.Data is Design d)
        {
            return d;
        }

        return GetNearestDesign(view.SuperView);
    }

    /// <summary>
    /// Travels up the nested views until it finds one that is
    /// <see cref="Design.IsContainerView"/> or returns null if
    /// none are.
    /// </summary>
    /// <param name="v">The <see cref="View"/> you want to find parent container of.</param>
    /// <returns>Wrapper for the nearest parental <see cref="View"/> that user added
    /// (i.e. not a Terminal.Gui internal artifact) view.</returns>
    public static Design? GetNearestContainerDesign(this View? v)
    {
        var d = GetNearestDesign(v);

        if (d == null)
        {
            return null;
        }

        if (d.IsContainerView)
        {
            return d;
        }

        return GetNearestContainerDesign(d.View.SuperView);
    }

    /// <summary>
    /// Returns true if <paramref name="v"/> is a Type that is designed to store other
    /// sub-views in it (<see cref="Window"/>, <see cref="FrameView"/> etc).
    /// </summary>
    /// <param name="v">The <see cref="View"/> to classify.</param>
    /// <returns>True if <paramref name="v"/> is designed to host sub-controls.</returns>
    public static bool IsContainerView(this View v)
    {
        var type = v.GetType();

        if (v.Data is Design d)
        {
            // The root class user is designing (e.g. MyView) could be inheriting from
            // Toplevel or View in which case we must allow dropping into it
            if (d.IsRoot)
            {
                return true;
            }
        }

        // TODO: are there any others?
        return
            v.GetType() == typeof(Runnable) ||
            v is FrameView ||
            v is Window ||
            type == typeof(View) || type.Name.Equals("ContentView");
    }

    /// <summary>
    /// True if <paramref name="v"/> has no visible border and is designed
    /// to contain other views.
    /// </summary>
    /// <param name="v"><see cref="View"/> to classify.</param>
    /// <returns>True if no visible border and <see cref="ViewExtensions.IsContainerView(View)"/>.</returns>
    public static bool IsBorderlessContainerView(this View v)
    {
        if (v.IsContainerView() && v.HasNoBorderProperty())
        {
            return true;
        }

        if(v.GetType().IsGenericType(typeof(TreeView<>)))
        {
            return TreeViewExtensions.IsEmpty(v);
        }

        return false;
    }


    /// <summary>
    /// The view is of a Type that should have enforced Height that should not be changed by user
    /// </summary>
    public static bool IsFixedHeightView(this View view)
    {
        return view is ProgressBar or TextField or TextValidateField or SpinnerView
            || view.GetType().IsGenericType(typeof(NumericUpDown<>));
    }

    /// <summary>
    /// The view is of a Type that should have enforced Width that should not be changed by user
    /// </summary>
    public static bool IsFixedWidthView(this View view)
    {
        return view is SpinnerView;
    }

    /// <summary>
    /// Finds the deepest view at <paramref name="m"/> screen coordinates.
    /// </summary>
    /// <param name="w">Any <see cref="View"/> which is visible and mounted below
    /// <see cref="IApplication.TopRunnableView"/>.</param>
    /// <param name="m">Screen coordinates.</param>
    /// <param name="isBorder">True if the click lands on the border of the returned <see cref="View"/>.</param>
    /// <param name="isLowerRight">True if the click lands in the lower right of the returned <see cref="View"/>.</param>
    /// <param name="app">The application instance.</param>
    /// <param name="ignoring">One or more <see cref="View"/> to ignore (click through) when performing the hit test.</param>
    /// <returns>The <see cref="View"/> at the given screen location or null if none found.</returns>
    public static View? HitTest(this View w, IApplication app, Mouse m, out bool isBorder, out bool isLowerRight, params View[] ignoring)
    {
        // hide the views while we perform the hit test
        foreach (View v in ignoring)
        {
            v.Visible = false;
        }

        var hit = ViewExtensions.FindDeepestView(app, m.Position ?? Point.Empty);

        hit = UnpackHitView(hit);

        int resizeBoxArea = 2;

        if (hit != null && m.Position.HasValue)
        {
            var screenFrame = hit.FrameToScreen();

            if (m.Position != new Point(screenFrame.X, screenFrame.Y))
            {
                isLowerRight = Math.Abs(screenFrame.X + screenFrame.Width - m.Position.Value.X) <= resizeBoxArea
                && Math.Abs(screenFrame.Y + screenFrame.Height - m.Position.Value.Y) <= resizeBoxArea;
            }
            else
            {
                isLowerRight = false;
            }

            isBorder =
                m.Position.Value.X == screenFrame.X + screenFrame.Width - 1 ||
                m.Position.Value.X == screenFrame.X ||
                m.Position.Value.Y == screenFrame.Y + screenFrame.Height - 1 ||
                m.Position.Value.Y == screenFrame.Y;
        }
        else
        {
            isLowerRight = false;
            isBorder = false;
        }

        // hide the views while we perform the hit test
        foreach (View v in ignoring)
        {
            v.Visible = true;
        }
        
        return hit is AdornmentView a ? a.SuperView : hit;
    }


    /// <summary>
    /// <para>
    /// Sometimes hit testing returns what the library considers
    /// the clicked View rather than what the user would expect.  For example clicking in
    /// the <see cref="Border"/> area of a <see cref="View"/>.
    /// </para>
    /// <para>This works out what the real view is.</para>
    /// </summary>
    /// <param name="hit"></param>
    /// <returns></returns>
    public static View? UnpackHitView(this View? hit)
    {
        
        if (hit != null && hit.GetType().Name.Equals("TabRowView"))
        {
            hit = hit.SuperView;
        }

        // Translate clicks in the border as the real View being clicked
        if (hit?.IsAdornment() ?? false)
        {
            hit = hit.GetAdornmentParent();
        }

        return hit;
    }

    /// <summary>
    /// Returns true if the current screen bounds of <paramref name="v"/> intersect
    /// with the <paramref name="screenRect"/> rectangle.
    /// </summary>
    /// <param name="v"><see cref="View"/> whose bounds will be intersected with <paramref name="screenRect"/>.</param>
    /// <param name="screenRect"><see cref="Rectangle"/> to intersect with <paramref name="v"/>.</param>
    /// <returns>True if the client area intersects.</returns>
    public static bool IntersectsScreenRect(this View v, Rectangle screenRect)
    {
        // TODO: maybe this should use Frame instead? Currently this will not let you drag box
        // selection over the border of a container to select it (e.g. FrameView).
        var p0 = v.ContentToScreen(new Point(0, 0));
        var p1 = v.ContentToScreen(new Point(v.GetContentSize().Width, v.GetContentSize().Height));

        return Rectangle.FromLTRB(p0.X, p0.Y, p1.X, p1.Y).IntersectsWith(screenRect);
    }

    /// <summary>
    /// <para>Returns the explicitly assigned <see cref="Scheme"/> on the view
    /// Or null if it inherits it from its parent or a global scheme.</para>
    /// <para>
    /// <see cref="View.GetScheme"/> returns an inherited/fallback scheme when none has been
    /// explicitly assigned, but we want to know if the <see cref="View"/> really has a
    /// 'user intended' scheme assigned, so <see cref="View.HasScheme"/> is checked first.
    /// </para>
    /// </summary>
    /// <param name="v">The <see cref="View"/> you want to get 'user intended' explicitly set
    /// <see cref="Scheme"/> for.</param>
    /// <returns>The value that was passed to <see cref="View.SetScheme"/> or null
    /// if never called (i.e. <see cref="View.GetScheme"/> would return an inherited/fallback value).</returns>
    public static Scheme? GetExplicitScheme(this View v)
    {
        return v.HasScheme ? v.GetScheme() : null;
    }

    /// <summary>
    /// Order the passed views from top left to bottom right
    /// (helps ensure a sensible Tab order).
    /// </summary>
    /// <param name="views">Collection of <see cref="View"/> to order.</param>
    /// <returns>Collection ordered by screen position.</returns>
    public static IEnumerable<View> OrderViewsByScreenPosition(IEnumerable<View> views)
    {
        // always put MenuBar last so that it appears top in z order
        // but order everything else top left to bottom right
        return views
            .OrderBy(v => v is MenuBar ? int.MaxValue : 0)
            .ThenBy(v => v.Frame.Y)
            .ThenBy(v => v.Frame.X);
    }

    /// <summary>
    /// Returns all SubViews that are not Designable.  Beware that designs can be nested
    /// e.g. calling this on a root view with return SubViews that belong to other designed
    /// components that were added to the root designed window.
    /// </summary>
    /// <param name="view"></param>
    /// <returns></returns>
    public static IEnumerable<View> GetAllNonDesignableSubviews(this View view)
    {
        var alsoIgnore = new List<View>();
        RecursivelyIgnoreAllNonDesignableSubviews(view, alsoIgnore);
        return alsoIgnore;
    }
    private static void RecursivelyIgnoreAllNonDesignableSubviews(View view, List<View> alsoIgnore)
    {
        // Menu headings and their internal views need native mouse input to open dropdowns.
        if (view is MenuBar)
        {
            return;
        }

        foreach (var sub in view.SubViews)
        {
            // If Data is string then it is likely a View that is going to
            // end up having a Design but we haven't gotten to it yet (i.e. method is being called mid-load)
            if (sub.Data is not Design and not string)
            {
                alsoIgnore.Add(sub);
            }



            RecursivelyIgnoreAllNonDesignableSubviews(sub, alsoIgnore);
        }
    }

    private static bool HasNoBorderProperty(this View v)
    {
        if (v.Border == null || v.BorderStyle == LineStyle.None)
        {
            return true;
        }

        if (v.Border.Thickness is { Top: 0, Left: 0, Right: 0, Bottom: 0 })
        {
            return true;}

        return false;
    }

    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="v"/> is part of
    /// an Adornment (either directly or embedded sub view of one - e.g. <see cref="ShadowView"/>).
    /// </summary>
    /// <param name="v"></param>
    /// <returns></returns>
    public static bool IsAdornment(this View v)
    {
        return v is AdornmentView || v.AnySuperViewIs<AdornmentView>();
    }

    /// <summary>
    /// Returns <see langword="true"/> if any <see cref="View.SuperView"/> of
    /// <paramref name="v"/> is of type T.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="v"></param>
    /// <returns></returns>
    public static bool AnySuperViewIs<T>(this View v) where T : View
    {
        var parent = v.SuperView;

        while (parent != null)
        {
            if (parent is T)
            {
                return true;
            }
            parent = parent.SuperView;
        }

        return false;
    }

    /// <summary>
    /// Returns the <see cref="IAdornment.Parent"/> of <paramref name="v"/>
    /// if it is an <see cref="AdornmentView"/>. Or if <paramref name="v"/> is not
    /// directly an adornment but <see cref="AnySuperViewIs{T}"/> then the method
    /// will traverse up <see cref="View.SuperView"/> hierarchy until parent is found.
    /// </summary>
    /// <param name="v"></param>
    /// <returns></returns>
    public static View? GetAdornmentParent(this View? v)
    {
        while (v != null)
        {
            if(v is AdornmentView av)
            {
                return av.Adornment?.Parent;
            }

            v = v.SuperView;
        }

        return null;
    }

    /// <summary>Removes the specified command from a view.</summary>
    public static void RemoveCommand(this View v,Command c)
    {
        var commands = typeof(View).GetField("_commandImplementations", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(v)
            ?? throw new Exception("Expected private field command implementations not found");

        if(commands is Dictionary<Command, CommandImplementation> commandDict)
        {
            commandDict.Remove(c);
        }
        else
        {
            throw new Exception($"Expected _commandImplementations to be a Dictionary<Command, CommandImplementation> but it was {commands.GetType().Name}");
        }
    }
}
