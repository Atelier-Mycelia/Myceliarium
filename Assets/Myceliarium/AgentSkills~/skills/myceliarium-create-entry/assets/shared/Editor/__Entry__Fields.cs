using System;
using System.Collections.Generic;
using UnityEngine;

namespace __Namespace__.Editor
{
    /// <summary>
    /// Ties the names of the fields in the subwindow's uxml to the values they edit, so
    /// the subwindow (showing values) and the logic (applying edits, undos and redos)
    /// agree on what each field means.
    /// </summary>
    public static class __Entry__Fields
    {
        private static readonly Dictionary<string, Accessor> _accessors =
            new Dictionary<string, Accessor>
        {
            ["NameField"] = new Accessor(i => i.displayName, (i, v) => i.displayName = (string)v),
            ["DescriptionField"] = new Accessor(i => i.description, (i, v) => i.description = (string)v),
            ["PriceField"] = new Accessor(i => i.price, (i, v) => i.price = (int)v),
            ["IconField"] = new Accessor(i => i.icon, (i, v) => i.icon = v as Sprite),
        };

        private readonly struct Accessor
        {
            public Accessor(Func<__Item__, object> get, Action<__Item__, object> set)
            {
                Get = get;
                Set = set;
            }

            public Func<__Item__, object> Get { get; }
            public Action<__Item__, object> Set { get; }
        }

        public static IEnumerable<string> Names => _accessors.Keys;

        public static object Get(__Item__ item, string fieldName)
        {
            return _accessors[fieldName].Get(item);
        }

        /// <summary>
        /// Returns false (logging a warning) if nothing goes with the field's name.
        /// </summary>
        public static bool TrySet(__Item__ item, string fieldName, object value)
        {
            bool isMapped = fieldName != null && _accessors.ContainsKey(fieldName);
            if (!isMapped)
            {
                string logMessage = $"__Entry__Fields: nothing is mapped to '{fieldName}', " +
                    $"so the edit to it was ignored.";
                Debug.LogWarning(logMessage);
                return false;
            }

            _accessors[fieldName].Set(item, value);
            return true;
        }
    }
}
