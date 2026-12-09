using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace BetterInjectionSystem.Editor.Views.Elements
{
    /// <summary>
    /// The rows of a details section, one per item, built only for the first <see cref="MaxRows"/> items, followed by a line saying how many were left out.
    /// The details panes are plain scroll views, not virtualized lists: every row is a real element with its own labels, links and chips, created on each
    /// refresh. A large game can easily have thousands of injected objects or resolved types on one layer, and building a row for each of them would make
    /// every refresh slow. Shows <c>emptyText</c> instead when there are no items.
    /// </summary>
    internal class CappedList : VisualElement
    {
        public const string UssClassName = "bis-capped-list";
        public const string MoreUssClassName = UssClassName + "__more";

        /// <summary>The most rows a list builds. The Injections tab's tree uses the same limit for the objects under one type.</summary>
        public const int MaxRows = 100;

        private CappedList() => AddToClassList(UssClassName);

        /// <summary>A list with a row from <paramref name="makeRow"/> for each of the first <see cref="MaxRows"/> <paramref name="items"/>.</summary>
        public static CappedList Create<T>(IReadOnlyCollection<T> items, Func<T, VisualElement> makeRow, string emptyText = null)
        {
            var list = new CappedList();
            if (items.Count == 0)
            {
                if (emptyText != null) list.Add(new MutedLabel(emptyText));
                return list;
            }

            foreach (var item in items.Take(MaxRows)) list.Add(makeRow(item));
            if (items.Count > MaxRows)
            {
                var more = new MutedLabel($"+ {items.Count - MaxRows} more not shown");
                more.AddToClassList(MoreUssClassName);
                list.Add(more);
            }

            return list;
        }
    }
}
