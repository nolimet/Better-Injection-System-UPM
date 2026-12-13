using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace BetterInjectionSystem.Editor.Views.Elements
{
    /// <summary>
    /// The rows of a details section, one per item, built a page of <see cref="PageSize"/> rows at a time. A list with more items ends in a line saying how
    /// many are shown, with a button that adds the next page and one that goes back to the first page. The details panes are plain scroll views, not
    /// virtualized lists: every row is a real element with its own labels, links and chips, created on each refresh. A large game can easily have thousands
    /// of injected objects or resolved types on one layer, and building a row for each of them would make every refresh slow, so only the rows the user
    /// asked for are built. How many rows a list shows is kept in <see cref="ListPages"/> under the list's key, so a new snapshot redraws it with the same
    /// rows. Shows <c>emptyText</c> instead when there are no items.
    /// </summary>
    internal sealed class CappedList : VisualElement
    {
        public const string UssClassName = "bis-capped-list";
        public const string MoreUssClassName = UssClassName + "__more";

        /// <summary>The rows a list builds at first and adds per "Show more". The Injections tab's tree uses the same limit for the objects under one type.</summary>
        public const int PageSize = 100;

        private CappedList() => AddToClassList(UssClassName);

        /// <summary>
        /// A list with a row from <paramref name="makeRow"/> for as many <paramref name="items"/> as <paramref name="pages"/> holds for <paramref name="key"/>,
        /// the first <see cref="PageSize"/> unless the user showed more. <paramref name="key"/> names the list within its tab and must be the same for the
        /// same list in every snapshot (e.g. built from the type or layer it is about).
        /// </summary>
        public static CappedList Create<T>(IReadOnlyCollection<T> items, Func<T, VisualElement> makeRow, ListPages pages, string key, string emptyText = null)
        {
            var list = new CappedList();
            if (items.Count == 0)
            {
                if (emptyText != null) list.Add(new MutedLabel(emptyText));
                return list;
            }

            var all = items as IReadOnlyList<T> ?? items.ToArray();
            var shown = Math.Min(all.Count, pages.Shown(key));
            for (var i = 0; i < shown; i++) list.Add(makeRow(all[i]));
            if (all.Count <= PageSize) return list;

            var footer = new Line();
            footer.AddToClassList(MoreUssClassName);
            list.Add(footer);
            UpdateFooter();
            return list;

            //Rows are added and removed in place, so the rest of the pane (and its scroll position) stays as it is
            void ShowMore()
            {
                var more = Math.Min(all.Count, shown + PageSize);
                for (var i = shown; i < more; i++) list.Insert(i, makeRow(all[i]));
                shown = more;
                pages.SetShown(key, shown);
                UpdateFooter();
            }

            void ShowFirstPage()
            {
                for (var i = shown - 1; i >= PageSize; i--) list.RemoveAt(i);
                shown = PageSize;
                pages.SetShown(key, shown);
                UpdateFooter();
            }

            void UpdateFooter()
            {
                footer.Clear();
                var remaining = all.Count - shown;
                footer.Add(new MutedLabel(remaining == 0 ? $"All {all.Count} shown" : $"{shown} of {all.Count} shown"));
                if (remaining > 0) footer.Add(new LinkButton($"Show {Math.Min(remaining, PageSize)} more", ShowMore, $"Adds the next {PageSize} rows"));
                if (shown > PageSize) footer.Add(new LinkButton("Show fewer", ShowFirstPage, $"Goes back to the first {PageSize} rows"));
            }
        }
    }
}
