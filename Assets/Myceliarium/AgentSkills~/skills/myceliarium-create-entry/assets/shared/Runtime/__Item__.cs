using System;
using UnityEngine;

namespace __Namespace__
{
    [Serializable]
    public class __Item__
    {
        public string displayName = string.Empty;
        public string description = string.Empty;
        public int price;
        public Sprite icon;

        public __Item__()
        {
        }

        /// <summary>
        /// Copies every field. One left out here would silently reset on load and save.
        /// </summary>
        public __Item__(__Item__ other)
        {
            displayName = other.displayName;
            description = other.description;
            price = other.price;
            icon = other.icon;
        }
    }
}
