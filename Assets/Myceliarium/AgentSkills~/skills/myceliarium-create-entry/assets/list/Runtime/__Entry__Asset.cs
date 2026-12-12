using System.Collections.Generic;
using UnityEngine;

namespace __Namespace__
{
    /// <summary>
    /// The saved data. Edit it through the control panel.
    /// </summary>
    public class __Entry__Asset : ScriptableObject
    {
        [SerializeField] private List<__Item__> _items = new List<__Item__>();
        public IReadOnlyList<__Item__> Items => _items;

        /// <summary>
        /// Takes copies, so later edits to the originals don't reach the saved data.
        /// </summary>
        public void ReplaceItems(IEnumerable<__Item__> newItems)
        {
            var copies = new List<__Item__>();
            foreach (var item in newItems)
            {
                var copy = new __Item__(item);
                copies.Add(copy);
            }
            _items = copies;
        }
    }
}
