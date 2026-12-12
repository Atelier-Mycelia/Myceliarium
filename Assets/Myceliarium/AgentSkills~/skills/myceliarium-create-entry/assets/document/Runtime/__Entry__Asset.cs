using UnityEngine;

namespace __Namespace__
{
    /// <summary>
    /// The saved data. Edit it through the control panel.
    /// </summary>
    public class __Entry__Asset : ScriptableObject
    {
        [SerializeField] private __Item__ _content = new __Item__();
        public __Item__ Content => _content;

        /// <summary>
        /// Takes a copy, so later edits to the original don't reach the saved data.
        /// </summary>
        public void ReplaceContent(__Item__ newContent)
        {
            _content = new __Item__(newContent);
        }
    }
}
