using System;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace __Namespace__.Editor
{
    /// <summary>
    /// Shows a value in a field without the field raising a change event, which
    /// Myceliarium would record as a new edit by the user.
    /// </summary>
    public static class UitkFieldValues
    {
        public static void SetWithoutNotify(VisualElement field, object value)
        {
            switch (field)
            {
                case TextField textField:
                    textField.SetValueWithoutNotify((string)value);
                    break;
                case IntegerField integerField:
                    integerField.SetValueWithoutNotify((int)value);
                    break;
                case LongField longField:
                    longField.SetValueWithoutNotify((long)value);
                    break;
                case FloatField floatField:
                    floatField.SetValueWithoutNotify((float)value);
                    break;
                case DoubleField doubleField:
                    doubleField.SetValueWithoutNotify((double)value);
                    break;
                case Toggle toggle:
                    toggle.SetValueWithoutNotify((bool)value);
                    break;
                case EnumField enumField:
                    enumField.SetValueWithoutNotify((Enum)value);
                    break;
                case DropdownField dropdownField:
                    dropdownField.SetValueWithoutNotify((string)value);
                    break;
                case ObjectField objectField:
                    objectField.SetValueWithoutNotify(value as UnityEngine.Object);
                    break;
                default:
                    string fieldDescription = field == null ?
                        "a field that isn't in the uxml" :
                        $"{field.GetType().Name} '{field.name}'";
                    string logMessage = $"UitkFieldValues: can't show a value in " +
                        $"{fieldDescription}.";
                    UnityEngine.Debug.LogWarning(logMessage);
                    break;
            }
        }
    }
}
