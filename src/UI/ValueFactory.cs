using System.Collections;
using System.Text;
using Terminal.Gui;
using Terminal.Gui.App;
using Terminal.Gui.Drawing;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;
using TerminalGuiDesigner.ToCode;
using TerminalGuiDesigner.UI.Windows;
using Attribute = Terminal.Gui.Drawing.Attribute;

namespace TerminalGuiDesigner.UI
{
    static class ValueFactory
    {
        public static readonly Type[] ConvertChangeTypeSupports = new Type[]
        {
            typeof(byte),
            typeof(sbyte),
            typeof(short),
            typeof(ushort),
            typeof(int),
            typeof(uint),
            typeof(long),
            typeof(ulong),
            typeof(float),
            typeof(double),
            typeof(decimal),
            typeof(bool),
            typeof(char),
            typeof(string),
            typeof(DateTime),

            typeof(byte?),
            typeof(sbyte?),
            typeof(short?),
            typeof(ushort?),
            typeof(int?),
            typeof(uint?),
            typeof(long?),
            typeof(ulong?),
            typeof(float?),
            typeof(double?),
            typeof(decimal?),
            typeof(bool?),
            typeof(char?),
            typeof(DateTime?)
        };

        internal static bool GetNewValue(IApplication app, string propertyName, Design design, Type type, object? oldValue, out object? newValue, bool allowMultiLine)
        {
            newValue = null;
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(LinearRangeOption<>))
            {
                return RunEditor(app, new SliderOptionEditor(app, type.GetGenericArguments()[0], oldValue), out newValue);
            }
            if (type == typeof(Pos))
            {
                return RunEditor(app, new PosEditor(app, design, (Pos?)oldValue ?? throw new Exception("Pos property was unexpectedly null")), out newValue);
            }
            if (type == typeof(Size))
            {
                return RunEditor(app, new SizeEditor(app, (Size)(oldValue ?? throw new Exception($"Property {propertyName} is of Type Size but its current value is null"))), out newValue);
            }
            if (type == typeof(Point))
            {
                var oldPoint = (Point)(oldValue ?? throw new Exception($"Property {propertyName} is of Type Point but its current value is null"));
                var result = RunEditor(app, new PointEditor(app, oldPoint.X, oldPoint.Y), out newValue);

                if (newValue != null)
                {
                    newValue = new Point((int)((PointF)newValue).X, (int)((PointF)newValue).Y);
                }
                return result;

            }
            if (type == typeof(PointF))
            {
                var oldPointF = (PointF)(oldValue ?? throw new Exception($"Property {propertyName} is of Type PointF but its current value is null"));
                return RunEditor(app, new PointEditor(app, oldPointF.X, oldPointF.Y), out newValue);
            }
            if (type == typeof(Dim))
            {
                return RunEditor(app, new DimEditor(app, design, (Dim?)oldValue ?? throw new InvalidOperationException("Dim property was unexpectedly null")), out newValue);
            }
            if (type == typeof(bool))
            {
                int answer = ChoicesDialog.Query(app, propertyName, $"New value for {type}", "Yes", "No");
                newValue = answer == 0 ? true : false;
                return answer != -1;
            }

            if (
                type != typeof(string) &&
                (type.IsGenericType(typeof(IEnumerable<>)) ||
                type.IsAssignableTo(typeof(IList)))
                )
            {
                var elementType = type.GetElementTypeEx()
                    ?? throw new Exception($"Property {propertyName} was array but had no element type"); ;

                if (elementType.IsValueType || elementType == typeof(string))
                {
                    if (Modals.GetArray(
                        app,
                        propertyName,
                        "New Array Value",
                        elementType,
                        (Array?)oldValue,
                        out Array? resultArray))
                    {
                        newValue = resultArray;
                        return true;
                    }
                }
                else
                {
                    var designer = new ArrayEditor(app, design, type.GetElementTypeEx(), (IList?)oldValue ?? Array.Empty<object>());
                    app.Run(designer);

                    if (!designer.Cancelled)
                    {
                        newValue = designer.ResultAsList;
                        return true;
                    }
                    else
                    {
                        // user cancelled designing the Dim
                        newValue = null;
                        return false;
                    }
                }
            }
            else
            if (type == typeof(IListDataSource))
            {
                // TODO : Make this work with non strings e.g.
                // if user types a bunch of numbers in or dates
                var oldValueAsArrayOfStrings = oldValue == null ?
                        Array.Empty<string>() :
                        ((IListDataSource)oldValue).ToList()
                                                   .Cast<object>()
                                                   .Select(o => o?.ToString())
                                                   .ToArray();

                if (Modals.TryGetArray<string>(
                    app,
                    propertyName,
                    "New List Value",
                    oldValueAsArrayOfStrings,
                    out Array? resultArray))
                {
                    newValue = resultArray;
                    return true;
                }
            }
            else
            if (IsEnumOrNullableEnum(type, oldValue, out var enumValue))
            {
                if (Modals.GetEnum(app, propertyName, "New Enum Value", type, enumValue, out var resultEnum))
                {
                    newValue = resultEnum;
                    return true;
                }
            }
            else
            if (ConvertChangeTypeSupports.Contains(type))
            {
                var oldValueConverted = oldValue == null ? null : Convert.ChangeType(oldValue, type);
                if (Modals.GetString(app, propertyName, $"New {type.Name} Value", oldValueConverted?.ToString(), out var result, allowMultiLine))
                {
                    newValue = string.IsNullOrWhiteSpace(result) ? null : Convert.ChangeType(result, type);
                    return true;
                }
            }
            else
            if (type== typeof(Rune)
                || type== typeof(Rune?))
            {
                if (Modals.GetChar(app, propertyName, "New Single Character", oldValue is null ? null : (char?)oldValue.ToPrimitive() ?? null, out var resultChar))
                {
                    newValue = resultChar == null ? null : new Rune(resultChar.Value);
                    return true;
                }
            }
            else
            if (type == typeof(FileSystemInfo))
            {
                var fd = new FileDialog();
                fd.AllowsMultipleSelection = false;
                fd.Layout();

                int answer = ChoicesDialog.Query(app, propertyName, $"Directory or File?", "Directory", "File", "Cancel");

                if (answer < 0 || answer >= 2)
                {
                    return false;
                }
                bool pickDir = answer == 0;

                fd.OpenMode = pickDir ? OpenMode.Directory : OpenMode.File;

                app.Run(fd);
                if (fd.Canceled || string.IsNullOrWhiteSpace(fd.Path))
                {
                    return false;
                }
                else
                {
                    newValue = pickDir ?
                        new DirectoryInfo(fd.Path) : new FileInfo(fd.Path);
                    return true;
                }
            }
            else
            if (Modals.GetString(app, propertyName, "New String Value", oldValue?.ToString(), out var result, allowMultiLine))
            {
                newValue = result;
                return true;
            }

            newValue = null;
            return false;
        }

        private static bool IsEnumOrNullableEnum(Type type, object? oldValue, out Enum? enumValue)
        {
            if(type.IsEnum)
            {
                enumValue = (Enum?)oldValue;
                return true;
            }

            if(Nullable.GetUnderlyingType(type) is Type underlying && underlying.IsEnum)
            {
                enumValue = (Enum?)oldValue;
                return true;
            }

            enumValue = null;
            return false;
        }

        private static bool RunEditor<T>(IApplication app, T editor, out object? result) where T : Dialog, IValueGetterDialog
        {
            app.Run(editor);
            if (editor.Cancelled)
            {
                result = null;
                return false;
            }

            result = editor.ActualResult;
            return true;
        }

        internal static bool GetNewValue(IApplication app, Design design, Property property, object? oldValue, out object? newValue)
        {
            if (property is InstanceOfProperty inst)
            {
                if (Modals.Get<Type>(
                    app,
                    property.PropertyInfo.Name,
                    "New Value",
                    typeof(Label).Assembly.GetTypes()
                        .Where(t=>inst.MustBeDerivedFrom.IsAssignableFrom(t) && !t.IsAbstract && !t.IsInterface).ToArray(),
                    inst.GetValue()?.GetType(),
                    out Type? typeChosen))
                {
                    if (typeChosen == null)
                    {
                        newValue = null;
                        return false;
                    }

                    newValue = Activator.CreateInstance(typeChosen);
                    return true;
                }

                // User cancelled dialog
                newValue = null;
                return false;
            }
            else
            {
                return GetNewValue(app, property.PropertyInfo.Name, design, property.PropertyInfo.PropertyType, oldValue, out newValue, ValueFactory.AllowMultiLine(property));
            }

        }
        public static bool AllowMultiLine(Property property)
        {
            // for the text editor control let them put multiple lines in
            if (property.PropertyInfo.Name.Equals("Text") && property.Design.View is Terminal.Gui.Editor.Editor { Multiline: true })
            {
                return true;
            }

            return false;
        }
    }
}
