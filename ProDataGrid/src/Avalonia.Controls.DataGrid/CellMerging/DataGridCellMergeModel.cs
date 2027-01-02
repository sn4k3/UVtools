// Copyright (c) Wiesław Šoltés. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for details.

#nullable enable

using System;
using System.Collections.Generic;

namespace Avalonia.Controls
{
    /// <summary>
    /// Default mutable <see cref="IDataGridCellMergeProvider"/> storing disjoint rectangular cell spans.
    /// </summary>
#if !DATAGRID_INTERNAL
    public
#else
    internal
#endif
    class DataGridCellMergeModel : IDataGridCellMergeProvider, INotifyCellMergeChanged
    {
        private readonly List<DataGridCellSpan> _spans = new();
        private readonly Dictionary<int, List<int>> _rowIndexToSpanIndexes = new();
        private bool _indexDirty = true;

        /// <inheritdoc />
        public event EventHandler? CellMergesChanged;

        /// <summary>
        /// Gets a read-only view of the configured cell spans.
        /// </summary>
        public IReadOnlyList<DataGridCellSpan> Spans => _spans;

        /// <summary>
        /// Adds a merged cell span. Any existing spans that overlap with <paramref name="span"/> are removed first
        /// so that merged regions always remain disjoint.
        /// </summary>
        public void AddSpan(DataGridCellSpan span)
        {
            if (!span.IsMerged)
            {
                return;
            }

            for (int i = _spans.Count - 1; i >= 0; i--)
            {
                if (_spans[i].Intersects(span))
                {
                    _spans.RemoveAt(i);
                }
            }

            _spans.Add(span);
            _indexDirty = true;
            OnCellMergesChanged();
        }

        /// <summary>
        /// Adds a merged cell span specified by anchor row/column and row/column span counts.
        /// </summary>
        public void AddSpan(int startRowIndex, int startColumnIndex, int rowSpan, int columnSpan)
        {
            AddSpan(new DataGridCellSpan(startRowIndex, startColumnIndex, rowSpan, columnSpan));
        }

        /// <summary>
        /// Removes an exact span from the model.
        /// </summary>
        public bool RemoveSpan(DataGridCellSpan span)
        {
            if (_spans.Remove(span))
            {
                _indexDirty = true;
                OnCellMergesChanged();
                return true;
            }

            return false;
        }

        /// <summary>
        /// Removes any span containing (<paramref name="rowIndex"/>, <paramref name="columnIndex"/>).
        /// </summary>
        public bool RemoveSpanAt(int rowIndex, int columnIndex)
        {
            for (int i = _spans.Count - 1; i >= 0; i--)
            {
                if (_spans[i].Contains(rowIndex, columnIndex))
                {
                    _spans.RemoveAt(i);
                    _indexDirty = true;
                    OnCellMergesChanged();
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Removes all configured spans from the model.
        /// </summary>
        public void Clear()
        {
            if (_spans.Count == 0)
            {
                return;
            }

            _spans.Clear();
            _rowIndexToSpanIndexes.Clear();
            _indexDirty = false;
            OnCellMergesChanged();
        }

        /// <inheritdoc />
        public bool TryGetCellSpan(DataGrid grid, int rowIndex, int columnIndex, out DataGridCellSpan span)
        {
            if (_spans.Count == 0 || rowIndex < 0 || columnIndex < 0)
            {
                span = default;
                return false;
            }

            if (_indexDirty)
            {
                RebuildIndex();
            }

            if (_rowIndexToSpanIndexes.TryGetValue(rowIndex, out var candidates))
            {
                for (int i = 0; i < candidates.Count; i++)
                {
                    var candidate = _spans[candidates[i]];
                    if (candidate.Contains(rowIndex, columnIndex))
                    {
                        span = candidate;
                        return true;
                    }
                }
            }

            span = default;
            return false;
        }

        private void RebuildIndex()
        {
            _rowIndexToSpanIndexes.Clear();
            for (int spanIndex = 0; spanIndex < _spans.Count; spanIndex++)
            {
                var span = _spans[spanIndex];
                for (int row = span.StartRowIndex; row <= span.EndRowIndex; row++)
                {
                    if (!_rowIndexToSpanIndexes.TryGetValue(row, out var list))
                    {
                        list = new List<int>(2);
                        _rowIndexToSpanIndexes.Add(row, list);
                    }

                    list.Add(spanIndex);
                }
            }

            _indexDirty = false;
        }

        private void OnCellMergesChanged()
        {
            CellMergesChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
