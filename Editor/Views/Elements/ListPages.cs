using System.Collections.Generic;

namespace BetterInjectionSystem.Editor.Views.Elements
{
    /// <summary>
    /// How many rows each <see cref="CappedList"/> of a tab shows, by the list's key. Every new snapshot rebuilds the tab, so without this a list the user
    /// paged through would fall back to its first page on every change of the container. Only lists showing more than the first page are stored.
    /// </summary>
    internal sealed class ListPages
    {
        private readonly Dictionary<string, int> _shown = new();

        /// <summary>The rows the list named <paramref name="key"/> shows: <see cref="CappedList.PageSize"/> unless the user showed more.</summary>
        public int Shown(string key) => _shown.GetValueOrDefault(key, CappedList.PageSize);

        public void SetShown(string key, int shown)
        {
            if (shown <= CappedList.PageSize) _shown.Remove(key);
            else _shown[key] = shown;
        }
    }
}
