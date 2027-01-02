// Copyright (c) Wiesław Šoltés. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for details.

#nullable enable

using System.Runtime.CompilerServices;

namespace Avalonia.Controls
{
    partial class DataGridCell
    {
        // Kept outside DataGridCell so unmerged grids incur zero per-cell memory overhead.
        private static readonly ConditionalWeakTable<DataGridCell, MergedCellVisualState> s_mergedCellStates = new();

        private sealed class MergedCellVisualState
        {
            public int RowSpan = 1;
            public int ColumnSpan = 1;
            public bool IsCovered;
            public int AnchorRowIndex = -1;
            public int AnchorColumnIndex = -1;
            public bool HasAnchorDataContextOverride;
        }

        /// <summary>
        /// Gets the number of rows spanned by this cell (1 when not vertically merged).
        /// </summary>
        public int RowSpan => s_mergedCellStates.TryGetValue(this, out var state) ? state.RowSpan : 1;

        /// <summary>
        /// Gets the number of columns spanned by this cell (1 when not horizontally merged).
        /// </summary>
        public int ColumnSpan => s_mergedCellStates.TryGetValue(this, out var state) ? state.ColumnSpan : 1;

        /// <summary>
        /// Gets a value indicating whether this cell is currently rendered as a merged cell spanning multiple rows or columns.
        /// </summary>
        public bool IsMergedCell =>
            s_mergedCellStates.TryGetValue(this, out var state) &&
            !state.IsCovered &&
            (state.RowSpan > 1 || state.ColumnSpan > 1);

        /// <summary>
        /// Gets a value indicating whether this cell is currently covered (hidden) by another merged cell's span.
        /// </summary>
        public bool IsMergedCoveredCell =>
            s_mergedCellStates.TryGetValue(this, out var state) && state.IsCovered;

        /// <summary>
        /// Gets the zero-based anchor data row index of the merged span containing this cell,
        /// or this cell's own row index when not merged.
        /// </summary>
        public int MergedAnchorRowIndex =>
            s_mergedCellStates.TryGetValue(this, out var state) && state.AnchorRowIndex >= 0
                ? state.AnchorRowIndex
                : OwningRow?.Index ?? -1;

        /// <summary>
        /// Gets the zero-based anchor user column index of the merged span containing this cell,
        /// or this cell's own column index when not merged.
        /// </summary>
        public int MergedAnchorColumnIndex
        {
            get
            {
                if (s_mergedCellStates.TryGetValue(this, out var state) && state.AnchorColumnIndex >= 0)
                {
                    return state.AnchorColumnIndex;
                }

                return OwningGrid != null && OwningColumn != null
                    ? OwningGrid.GetUserColumnIndex(OwningColumn)
                    : -1;
            }
        }

        internal void SetMergedHostState(
            int rowSpan,
            int columnSpan,
            int anchorRowIndex,
            int anchorColumnIndex,
            object? anchorDataContextOverride,
            bool applyAnchorDataContextOverride)
        {
            var state = s_mergedCellStates.GetOrCreateValue(this);
            bool wasMerged = !state.IsCovered && (state.RowSpan > 1 || state.ColumnSpan > 1);
            bool wasCovered = state.IsCovered;

            state.RowSpan = rowSpan;
            state.ColumnSpan = columnSpan;
            state.IsCovered = false;
            state.AnchorRowIndex = anchorRowIndex;
            state.AnchorColumnIndex = anchorColumnIndex;

            if (applyAnchorDataContextOverride)
            {
                if (!state.HasAnchorDataContextOverride || !ReferenceEquals(DataContext, anchorDataContextOverride))
                {
                    DataContext = anchorDataContextOverride;
                }
                state.HasAnchorDataContextOverride = true;
            }
            else if (state.HasAnchorDataContextOverride)
            {
                state.HasAnchorDataContextOverride = false;
                ClearValue(DataContextProperty);
            }

            bool isMerged = rowSpan > 1 || columnSpan > 1;
            if (isMerged != wasMerged)
            {
                PseudoClasses.Set(":merged", isMerged);
            }

            if (wasCovered)
            {
                PseudoClasses.Set(":merged-covered", false);
                IsHitTestVisible = true;
            }
        }

        internal void SetMergedCoveredState(int anchorRowIndex, int anchorColumnIndex)
        {
            var state = s_mergedCellStates.GetOrCreateValue(this);
            bool wasMerged = !state.IsCovered && (state.RowSpan > 1 || state.ColumnSpan > 1);
            bool wasCovered = state.IsCovered;

            state.RowSpan = 1;
            state.ColumnSpan = 1;
            state.IsCovered = true;
            state.AnchorRowIndex = anchorRowIndex;
            state.AnchorColumnIndex = anchorColumnIndex;

            if (state.HasAnchorDataContextOverride)
            {
                state.HasAnchorDataContextOverride = false;
                ClearValue(DataContextProperty);
            }

            if (wasMerged)
            {
                PseudoClasses.Set(":merged", false);
            }

            if (!wasCovered)
            {
                PseudoClasses.Set(":merged-covered", true);
            }

            IsVisible = false;
            IsHitTestVisible = false;
        }

        internal void ClearMergedState()
        {
            if (!s_mergedCellStates.TryGetValue(this, out var state))
            {
                return;
            }

            bool wasMerged = !state.IsCovered && (state.RowSpan > 1 || state.ColumnSpan > 1);
            bool wasCovered = state.IsCovered;
            bool hadOverride = state.HasAnchorDataContextOverride;

            s_mergedCellStates.Remove(this);

            if (hadOverride)
            {
                ClearValue(DataContextProperty);
            }

            if (wasMerged)
            {
                PseudoClasses.Set(":merged", false);
            }

            if (wasCovered)
            {
                PseudoClasses.Set(":merged-covered", false);
                IsHitTestVisible = true;
            }
        }
    }
}
