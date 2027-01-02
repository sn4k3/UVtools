// (c) Copyright Microsoft Corporation.
// This source is subject to the Microsoft Public License (Ms-PL).
// Please see http://go.microsoft.com/fwlink/?LinkID=131993 for details.
// All other rights reserved.

#nullable disable

using Avalonia.Collections;
using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.ComponentModel.DataAnnotations;
using Avalonia.Utilities;
using Avalonia.Controls.Utils;

namespace Avalonia.Controls
{
    internal class DataGridDataConnection
    {

        private int _backupSlotForCurrentChanged;
        private int _columnForCurrentChanged;
        private PropertyInfo[] _dataProperties;
        private DataGridItemPropertyDescriptor[] _dataDescriptors;
        private IEnumerable _dataSource;
        private Type _dataType;
        private bool _expectingCurrentChanged;
        private object _itemToSelectOnCurrentChanged;
        private DataGrid _owner;
        private bool _scrollForCurrentChanged;
        private DataGridSelectionAction _selectionActionForCurrentChanged;
        private bool _onCollectionAddRemoveNewRowPlaceholder;
        private int? _placeholderRowIndexDuringAdd;
        private DataGridCollectionView _groupingCollectionView;
        private bool _pendingGroupingRefresh;
        private bool _skipPagedProjectionSelectionTransaction;
        private IList _referenceIndexLookupList;
        private Dictionary<object, int> _referenceIndexLookup;
        private int _referenceIndexNullIndex = -1;
        private int _referenceIndexLinearLookups;
        private object _lastReferenceItem;
        private int _lastReferenceIndex = -1;

        public DataGridDataConnection(DataGrid owner)
        {
            _owner = owner;
        }

        public bool AllowEdit
        {
            get
            {
                if (List == null)
                {
                    return true;
                }
                else
                {
                    return !List.IsReadOnly;
                }
            }
        }

        /// <summary>
        /// True if the collection view says it can sort.
        /// </summary>
        public bool AllowSort
        {
            get
            {
                if (CollectionView == null ||
                    (EditableCollectionView != null && (EditableCollectionView.IsAddingNew || EditableCollectionView.IsEditingItem)))
                {
                    return false;
                }
                else
                {
                    return CollectionView.CanSort;
                }
            }
        }

        public bool CommittingEdit
        {
            get;
            private set;
        }

        public int Count => TryGetCount(true, false, out var count) ? count : 0;

        public bool DataIsPrimitive
        {
            get
            {
                return DataTypeIsPrimitive(DataType);
            }
        }

        public PropertyInfo[] DataProperties
        {
            get
            {
                if (_dataProperties == null)
                {
                    UpdateDataProperties();
                }
                return _dataProperties;
            }
        }

        public DataGridItemPropertyDescriptor[] DataDescriptors
        {
            get
            {
                if (_dataDescriptors == null)
                {
                    UpdateDataProperties();
                }

                return _dataDescriptors;
            }
        }

        public IEnumerable DataSource
        {
            get
            {
                return _dataSource;
            }
            set
            {
                _dataSource = value;
                InvalidateReferenceIndexLookup();
                _owner?.OnRowsChangedForSelectionOverlay(NotifyCollectionChangedAction.Reset);
                // Because the DataSource is changing, we need to reset our cached values for DataType and DataProperties,
                // which are dependent on the current DataSource
                _dataType = null;
                UpdateDataProperties();
            }
        }

        public Type DataType
        {
            get
            {
                // We need to use the raw ItemsSource as opposed to DataSource because DataSource
                // may be the ItemsSource wrapped in a collection view, in which case we wouldn't
                // be able to take T to be the type if we're given IEnumerable<T>
                if (_dataType == null && _owner.ItemsSource != null)
                {
                    _dataType = _owner.ItemsSource.GetItemType();
                }
                return _dataType;
            }
        }

        public bool EventsWired
        {
            get;
            private set;
        }

        private bool IsGrouping
        {
            get
            {
                return (CollectionView != null)
                    && CollectionView.CanGroup
                    && CollectionView.IsGrouping
                    && (CollectionView.GroupingDepth > 0);
            }
        }

        public IList List
        {
            get
            {
                return DataSource as IList;
            }
        }

        public bool ShouldAutoGenerateColumns
        {
            get
            {
                return _owner?.AutoGenerateColumns == true;
            }
        }

        public IDataGridCollectionView CollectionView
        {
            get
            {
                return DataSource as IDataGridCollectionView;
            }
        }
        public IDataGridEditableCollectionView EditableCollectionView
        {
            get
            {
                return DataSource as IDataGridEditableCollectionView;
            }
        }

        public DataGridSortDescriptionCollection SortDescriptions
        {
            get
            {
                if (CollectionView != null && CollectionView.CanSort)
                {
                    return CollectionView.SortDescriptions;
                }
                else
                {
                    return null;
                }
            }
        }

        private bool CanAddNew
        {
            get
            {
                return _owner.CanUserAddRows
                    && !_owner.IsReadOnly
                    && _owner.IsEnabled
                    && (EditableCollectionView?.CanAddNew ?? false)
                    && !(EditableCollectionView?.IsAddingNew ?? false);
            }
        }

        public bool CanRemove
        {
            get
            {
                if (!_owner.CanUserDeleteRows || _owner.IsReadOnly || !_owner.IsEnabled)
                {
                    return false;
                }

                return (EditableCollectionView?.CanRemove ?? false) ||
                       (List != null && !List.IsReadOnly);
            }
        }

        /// <summary>Try get number of DataSource items.</summary>
        /// <param name="allowSlow">When "allowSlow" is false, method will not use Linq.Count() method and will return 0 or 1 instead.</param>
        /// <param name="getAny">If "getAny" is true, method can use Linq.Any() method to speedup.</param>
        /// <param name="count">number of DataSource items.</param>
        /// <returns>true if able to retrieve number of DataSource items; otherwise, false.</returns>
        internal bool TryGetCount(bool allowSlow, bool getAny, out int count)
        {
            if (IsHierarchicalItemsSource() && _owner?.HierarchicalModel is { } model)
            {
                if (DataSource is DataGridCollectionView filteredView && filteredView.Filter != null)
                {
                    count = filteredView.Count;
                }
                else
                {
                    count = model.Count;
                }

                if (CanAddNew)
                {
                    count++;
                }
                return true;
            }

            bool result;
            (result, count) = DataSource switch
            {
                ICollection collection => (true, collection.Count),
                IEnumerable enumerable when allowSlow && !getAny => (true, enumerable.Cast<object>().Count()),
                IEnumerable enumerable when getAny => (true, enumerable.Cast<object>().Any() ? 1 : 0),
                _ => (false, 0)
            };
            if (result && CanAddNew)
            {
                count++;
            }
            return result;
        }

        internal bool Any()
        {
            return TryGetCount(false, true, out var count) && count > 0;
        }

        /// <summary>
        /// Puts the entity into editing mode if possible
        /// </summary>
        /// <param name="dataItem">The entity to edit</param>
        /// <returns>True if editing was started</returns>
        public bool BeginEdit(object dataItem)
        {
            if (dataItem == null)
            {
                return false;
            }

            IDataGridEditableCollectionView editableCollectionView = EditableCollectionView;
            if (editableCollectionView != null)
            {
                if (editableCollectionView.IsEditingItem && (dataItem == editableCollectionView.CurrentEditItem))
                {
                    return true;
                }

                if (dataItem == DataGridCollectionView.NewItemPlaceholder)
                {
                    if (!CanAddNew)
                    {
                        return false;
                    }

                    var placeholderIndex = Count > 0 ? Count - 1 : (int?)null;
                    _onCollectionAddRemoveNewRowPlaceholder = true;
                    _placeholderRowIndexDuringAdd = placeholderIndex;
                    try
                    {
                        editableCollectionView.AddNew();
                    }
                    finally
                    {
                        _onCollectionAddRemoveNewRowPlaceholder = false;
                        _placeholderRowIndexDuringAdd = null;
                    }
                }
                else
                {
                    editableCollectionView.EditItem(dataItem);
                }

                return editableCollectionView.IsEditingItem || editableCollectionView.IsAddingNew;
            }

            if (dataItem is IEditableObject editableDataItem)
            {
                editableDataItem.BeginEdit();
                return true;
            }

            return true;
        }

        /// <summary>
        /// Cancels the current entity editing and exits the editing mode.
        /// </summary>
        /// <param name="dataItem">The entity being edited</param>
        /// <returns>True if a cancellation operation was invoked.</returns>
        public bool CancelEdit(object dataItem)
        {
            IDataGridEditableCollectionView editableCollectionView = EditableCollectionView;
            if (editableCollectionView != null)
            {
                if (editableCollectionView.CanCancelEdit)
                {
                    editableCollectionView.CancelEdit();
                    return true;
                }
                else if (editableCollectionView.IsAddingNew)
                {
                    CommittingEdit = true;
                    try
                    {
                        editableCollectionView.CancelNew();
                    }
                    finally
                    {
                        CommittingEdit = false;
                    }

                    AddNewItemRow();
                    return true;
                }
                return false;
            }

            if (dataItem is IEditableObject editableDataItem)
            {
                editableDataItem.CancelEdit();
                return true;
            }

            return true;
        }

        public static bool CanEdit(Type type)
        {
            Debug.Assert(type != null);

            type = type.GetNonNullableType();

            return
                type.IsEnum
                || type == typeof(System.String)
                || type == typeof(System.Char)
                || type == typeof(System.DateTime)
                || type == typeof(System.TimeSpan)
                || type == typeof(System.DateTimeOffset)
                || type == typeof(System.Boolean)
                || type == typeof(System.Byte)
                || type == typeof(System.SByte)
                || type == typeof(System.Single)
                || type == typeof(System.Double)
                || type == typeof(System.Decimal)
                || type == typeof(System.Int16)
                || type == typeof(System.Int32)
                || type == typeof(System.Int64)
                || type == typeof(System.UInt16)
                || type == typeof(System.UInt32)
                || type == typeof(System.UInt64);
        }

        /// <summary>
        /// Commits the current entity editing and exits the editing mode.
        /// </summary>
        /// <param name="dataItem">The entity being edited</param>
        /// <returns>True if a commit operation was invoked.</returns>
        public bool EndEdit(object dataItem)
        {
            IDataGridEditableCollectionView editableCollectionView = EditableCollectionView;
            if (editableCollectionView != null)
            {
                // IEditableCollectionView.CommitEdit can potentially change currency. If it does,
                // we don't want to attempt a second commit inside our CurrentChanging event handler.
                _owner.NoCurrentCellChangeCount++;
                CommittingEdit = true;
                bool wasAddingNew = editableCollectionView.IsAddingNew;
                try
                {
                    if (wasAddingNew)
                    {
                        editableCollectionView.CommitNew();
                    }
                    else
                    {
                        editableCollectionView.CommitEdit();
                    }                    
                }
                finally
                {
                    _owner.NoCurrentCellChangeCount--;
                    CommittingEdit = false;
                }
                if (wasAddingNew)
                {
                    AddNewItemRow();
                }
                return true;
            }

            if (dataItem is IEditableObject editableDataItem)
            {
                editableDataItem.EndEdit();
            }

            return true;
        }

        // Assumes index >= 0, returns null if index >= Count
        public object GetDataItem(int index)
        {
            Debug.Assert(index >= 0);

            if (IsHierarchicalItemsSource() && _owner?.HierarchicalModel is { } model)
            {
                if (DataSource is DataGridCollectionView filteredView && filteredView.Filter != null)
                {
                    if (index < filteredView.Count)
                    {
                        return filteredView.GetItemAt(index);
                    }

                    return CanAddNew && index == filteredView.Count
                        ? DataGridCollectionView.NewItemPlaceholder
                        : null;
                }

                if (index < model.Count)
                {
                    return model.GetNode(index);
                }

                return CanAddNew && index == model.Count
                    ? DataGridCollectionView.NewItemPlaceholder
                    : null;
            }

            if (DataSource is DataGridCollectionView collectionView)
            {
                if (index < collectionView.Count)
                {
                    return collectionView.GetItemAt(index);
                }

                if (collectionView.PageSize > 0 && index < collectionView.ItemCount)
                {
                    return collectionView.GetGlobalItemAt(index);
                }

                return CanAddNew && index == collectionView.Count
                    ? DataGridCollectionView.NewItemPlaceholder
                    : null;
            }

            IList list = List;
            if (list != null)
            {
                if (index < list.Count)
                {
                    return list[index];
                }

                return CanAddNew && index == list.Count
                    ? DataGridCollectionView.NewItemPlaceholder
                    : null;
            }

            IEnumerable enumerable = DataSource;
            if (enumerable != null)
            {
                int i = 0;
                foreach (object dataItemTmp in enumerable)
                {
                    if (i == index)
                    {
                        return dataItemTmp;
                    }

                    i++;
                }

                if (CanAddNew && index == i)
                {
                    return DataGridCollectionView.NewItemPlaceholder;
                }
            }
            return null;
        }

        public bool GetPropertyIsReadOnly(string propertyName)
        {
            if (!String.IsNullOrEmpty(propertyName))
            {
                var descriptorReadOnly = GetDescriptorReadOnly(propertyName);
                if (descriptorReadOnly.HasValue)
                {
                    return descriptorReadOnly.Value;
                }
            }

            if (DataType != null && DataGridReflectionFeature.IsEnabled)
            {
                return GetReflectedPropertyIsReadOnly(propertyName);
            }
            return !AllowEdit;
        }

        [RequiresUnreferencedCode(TypeHelper.UnreferencedCodeMessage)]
        private bool GetReflectedPropertyIsReadOnly(string propertyName)
        {
            if (!String.IsNullOrEmpty(propertyName))
            {
                Type propertyType = DataType;
                PropertyInfo propertyInfo = null;
                List<string> propertyNames = TypeHelper.SplitPropertyPath(propertyName);
                for (int i = 0; i < propertyNames.Count; i++)
                {
                    propertyInfo = propertyType.GetPropertyOrIndexer(propertyNames[i], out _);
                    if (propertyInfo == null || propertyType.GetIsReadOnly() || propertyInfo.GetIsReadOnly())
                    {
                        // Either the data type is read-only, the property doesn't exist, or it does exist but is read-only
                        return true;
                    }

                    // Check if EditableAttribute is defined on the property and if it indicates uneditable
                    var attributes = propertyInfo.GetCustomAttributes(typeof(EditableAttribute), true);
                    if (attributes != null && attributes.Length > 0)
                    {
                        var editableAttribute = (EditableAttribute)attributes[0];
                        if (!editableAttribute.AllowEdit)
                        {
                            return true;
                        }
                    }
                    propertyType = propertyInfo.PropertyType.GetNonNullableType();
                }
                return propertyInfo == null || !propertyInfo.CanWrite || !AllowEdit || !CanEdit(propertyType);
            }
            else if (DataType.GetIsReadOnly())
            {
                return true;
            }
            return !AllowEdit;
        }

        public int IndexOf(object dataItem)
        {
            bool isNewItemPlaceholder = dataItem == DataGridCollectionView.NewItemPlaceholder;

            if (!isNewItemPlaceholder && IsHierarchicalItemsSource())
            {
                if (DataSource is DataGridCollectionView filteredView && filteredView.Filter != null)
                {
                    if (dataItem is Avalonia.Controls.DataGridHierarchical.HierarchicalNode filteredNodeItem)
                    {
                        return filteredView.IndexOf(filteredNodeItem);
                    }

                    if (dataItem is Avalonia.Controls.DataGridHierarchical.IHierarchicalNodeItem nodeItem)
                    {
                        dataItem = nodeItem.Item;
                    }

                    if (dataItem != null && _owner?.HierarchicalModel is { } filteredModel)
                    {
                        var filteredNode = filteredModel.FindNode(dataItem);
                        if (filteredNode != null)
                        {
                            return filteredView.IndexOf(filteredNode);
                        }
                    }
                }

                var model = _owner.HierarchicalModel;
                if (dataItem is Avalonia.Controls.DataGridHierarchical.HierarchicalNode node)
                {
                    var hierarchicalIndex = model.IndexOf(node);
                    if (hierarchicalIndex >= 0)
                    {
                        return hierarchicalIndex;
                    }
                }
                else if (dataItem != null)
                {
                    var hierarchicalIndex = model.IndexOf(dataItem);
                    if (hierarchicalIndex >= 0)
                    {
                        return hierarchicalIndex;
                    }
                }
            }

            if (!isNewItemPlaceholder && DataSource is IList referenceList && dataItem is object)
            {
                var referenceIndex = ResolveReferenceIndex(referenceList, dataItem);
                if (referenceIndex >= 0)
                {
                    return referenceIndex;
                }
            }

            if (DataSource is DataGridCollectionView cv)
            {
                if (isNewItemPlaceholder)
                {
                    return CanAddNew ? cv.Count : -1;
                }

                int index = cv.IndexOf(dataItem);
                if (index == -1 && cv.PageSize > 0)
                {
                    index = cv.GetGlobalIndexOf(dataItem);
                }

                return index;
            }

            IList list = List;
            if (list != null)
            {
                if (isNewItemPlaceholder)
                {
                    return CanAddNew ? list.Count : -1;
                }

                return list.IndexOf(dataItem);
            }

            IEnumerable enumerable = DataSource;
            if (enumerable != null)
            {
                int index = 0;
                foreach (object dataItemTmp in enumerable)
                {
                    if ((!isNewItemPlaceholder && dataItem == null && dataItemTmp == null) ||
                        (!isNewItemPlaceholder && dataItem != null && dataItem.Equals(dataItemTmp)))
                    {
                        return index;
                    }
                    index++;
                }

                if (isNewItemPlaceholder && CanAddNew)
                {
                    return index;
                }
            }
            return -1;
        }

        private bool IsHierarchicalItemsSource()
        {
            if (_owner?.HierarchicalRowsEnabled != true)
            {
                return false;
            }

            var model = _owner.HierarchicalModel;
            if (model == null)
            {
                return false;
            }

            var itemsSource = _owner.ItemsSource;
            return ReferenceEquals(itemsSource, model.Flattened) ||
                   ReferenceEquals(itemsSource, model.ObservableFlattened);
        }

        internal bool UsesHierarchicalItemsSource => IsHierarchicalItemsSource();

        private int ResolveReferenceIndex(IList list, object dataItem)
        {
            var resolver = _owner?.ReferenceIndexResolver;
            if (resolver != null)
            {
                var resolved = resolver(list, dataItem);
                if ((uint)resolved < (uint)list.Count && ReferenceEquals(list[resolved], dataItem))
                {
                    return resolved;
                }
            }

            if (TryGetFastReferenceIndex(list, dataItem, out var fastIndex))
            {
                return fastIndex;
            }

            var cachedIndex = FindReferenceIndexWithCache(list, dataItem, out bool scanned);
            if (cachedIndex >= 0 || scanned)
            {
                return cachedIndex;
            }

            return FindReferenceIndexLinear(list, dataItem);
        }

        private bool TryGetFastReferenceIndex(IList list, object dataItem, out int index)
        {
            if (TryResolveFastReferenceIndex(list as IDataGridIndexOf, list, dataItem, out index))
            {
                return true;
            }

            if (!ReferenceEquals(_owner?.ItemsSource, list) &&
                _owner?.ItemsSource is IDataGridIndexOf sourceFastIndex &&
                TryResolveFastReferenceIndex(sourceFastIndex, list, dataItem, out index))
            {
                return true;
            }

            index = -1;
            return false;
        }

        private static bool TryResolveFastReferenceIndex(
            IDataGridIndexOf fastIndexSource,
            IList list,
            object dataItem,
            out int index)
        {
            index = -1;
            if (fastIndexSource == null || !fastIndexSource.TryGetReferenceIndex(dataItem, out var resolved))
            {
                return false;
            }

            if (resolved < 0 || resolved >= list.Count)
            {
                return false;
            }

            if (!ReferenceEquals(list[resolved], dataItem))
            {
                return false;
            }

            index = resolved;
            return true;
        }

        private int FindReferenceIndexWithCache(IList list, object dataItem, out bool scanned)
        {
            scanned = false;
            if (!ReferenceEquals(_referenceIndexLookupList, list))
            {
                InvalidateReferenceIndexLookup();
                _referenceIndexLookupList = list;
            }

            // Most live-source mutations are followed by only a handful of lookups.
            // Delay the full table until repeated distinct queries justify its allocation.
            if (_referenceIndexLookup == null && _referenceIndexLinearLookups < 16)
            {
                scanned = true;
                if (_lastReferenceIndex >= 0 && ReferenceEquals(_lastReferenceItem, dataItem))
                {
                    return _lastReferenceIndex;
                }

                _referenceIndexLinearLookups++;
                _lastReferenceItem = dataItem;
                _lastReferenceIndex = FindReferenceIndexLinear(list, dataItem);
                return _lastReferenceIndex;
            }

            EnsureReferenceIndexLookup(list);
            if (dataItem == null)
            {
                return _referenceIndexNullIndex;
            }

            return _referenceIndexLookup != null &&
                   _referenceIndexLookup.TryGetValue(dataItem, out var cachedIndex)
                ? cachedIndex
                : -1;
        }

        private void EnsureReferenceIndexLookup(IList list)
        {
            if (ReferenceEquals(_referenceIndexLookupList, list) &&
                (_referenceIndexLookup != null || _referenceIndexNullIndex >= 0))
            {
                return;
            }

            var lookup = new Dictionary<object, int>(list.Count, ReferenceEqualityComparer.Instance);
            var nullIndex = -1;
            for (var i = 0; i < list.Count; i++)
            {
                var item = list[i];
                if (item == null)
                {
                    if (nullIndex < 0)
                    {
                        nullIndex = i;
                    }

                    continue;
                }

                if (!lookup.ContainsKey(item))
                {
                    lookup.Add(item, i);
                }
            }

            _referenceIndexLookupList = list;
            _referenceIndexLookup = lookup;
            _referenceIndexNullIndex = nullIndex;
        }

        private static int FindReferenceIndexLinear(IList list, object dataItem)
        {
            for (var i = 0; i < list.Count; i++)
            {
                if (ReferenceEquals(list[i], dataItem))
                {
                    return i;
                }
            }

            return -1;
        }

        internal void ClearDataProperties()
        {
            _dataProperties = null;
            _dataDescriptors = null;
        }

        private void InvalidateReferenceIndexLookup()
        {
            _referenceIndexLookupList = null;
            _referenceIndexLookup = null;
            _referenceIndexNullIndex = -1;
            _referenceIndexLinearLookups = 0;
            _lastReferenceItem = null;
            _lastReferenceIndex = -1;
        }

        /// <summary>
        /// Creates a collection view around the DataGrid's source. ICollectionViewFactory is
        /// used if the source implements it. Otherwise a PagedCollectionView is returned.
        /// </summary>
        /// <param name="source">Enumerable source for which to create a view</param>
        /// <returns>ICollectionView view over the provided source</returns>
        internal static IDataGridCollectionView CreateView(IEnumerable source)
        {
            Debug.Assert(source != null, "source unexpectedly null");
            Debug.Assert(!(source is IDataGridCollectionView), "source is an ICollectionView");

            IDataGridCollectionView collectionView = null;

            if (source is IDataGridCollectionViewFactory collectionViewFactory)
            {
                // If the source is a collection view factory, give it a chance to produce a custom collection view.
                collectionView = collectionViewFactory.CreateView();
                // Intentionally not catching potential exception thrown by ICollectionViewFactory.CreateView().
            }
            if (collectionView == null)
            {
                // If we still do not have a collection view, default to a PagedCollectionView.
                collectionView = new DataGridCollectionView(source);
            }
            return collectionView;
        }

        internal static bool DataTypeIsPrimitive(Type dataType)
        {
            if (dataType != null)
            {
                Type type = TypeHelper.GetNonNullableType(dataType);  // no-opt if dataType isn't nullable
                return type.IsPrimitive || type == typeof(string) || type == typeof(DateTime) || type == typeof(Decimal);
            }
            else
            {
                return false;
            }
        }

        internal void MoveCurrentTo(object item, int backupSlot, int columnIndex, DataGridSelectionAction action, bool scrollIntoView)
        {
            if (CollectionView != null)
            {
                _expectingCurrentChanged = true;
                _columnForCurrentChanged = columnIndex;
                _itemToSelectOnCurrentChanged = item;
                _selectionActionForCurrentChanged = action;
                _scrollForCurrentChanged = scrollIntoView;
                _backupSlotForCurrentChanged = backupSlot;

                if (item == DataGridCollectionView.NewItemPlaceholder)
                {
                    CollectionView_CurrentChanged(this, EventArgs.Empty);
                }
                else
                {
                    CollectionView.MoveCurrentTo(item is DataGridCollectionViewGroup ? null : item);
                }

                _expectingCurrentChanged = false;
            }
        }

        internal void UnWireEvents(IEnumerable value)
        {
            if (value is INotifyCollectionChanged notifyingDataSource)
            {
                WeakEventHandlerManager.Unsubscribe<NotifyCollectionChangedEventArgs, DataGridDataConnection>(
                    notifyingDataSource,
                    nameof(INotifyCollectionChanged.CollectionChanged),
                    NotifyingDataSource_CollectionChanged);
            }

            if (SortDescriptions != null)
            {
                WeakEventHandlerManager.Unsubscribe<NotifyCollectionChangedEventArgs, DataGridDataConnection>(
                    SortDescriptions,
                    nameof(INotifyCollectionChanged.CollectionChanged),
                    CollectionView_SortDescriptions_CollectionChanged);
            }

            if (CollectionView != null)
            {
                WeakEventHandlerManager.Unsubscribe<EventArgs, DataGridDataConnection>(
                    CollectionView,
                    nameof(IDataGridCollectionView.CurrentChanged),
                    CollectionView_CurrentChanged);
                WeakEventHandlerManager.Unsubscribe<DataGridCurrentChangingEventArgs, DataGridDataConnection>(
                    CollectionView,
                    nameof(IDataGridCollectionView.CurrentChanging),
                    CollectionView_CurrentChanging);
                if (CollectionView is DataGridCollectionView builtInView)
                {
                    builtInView.SourceMutationStarting -= CollectionView_SourceMutationStarting;
                    builtInView.SourceMutationCompleted -= CollectionView_SourceMutationCompleted;
                }
            }

            UnWireGroupingEvents();

            EventsWired = false;
        }

        internal void WireEvents(IEnumerable value)
        {
            if (value is INotifyCollectionChanged notifyingDataSource)
            {
                WeakEventHandlerManager.Subscribe<INotifyCollectionChanged, NotifyCollectionChangedEventArgs, DataGridDataConnection>(
                    notifyingDataSource,
                    nameof(INotifyCollectionChanged.CollectionChanged),
                    NotifyingDataSource_CollectionChanged);
            }

            if (SortDescriptions != null)
            {
                WeakEventHandlerManager.Subscribe<INotifyCollectionChanged, NotifyCollectionChangedEventArgs, DataGridDataConnection>(
                    SortDescriptions,
                    nameof(INotifyCollectionChanged.CollectionChanged),
                    CollectionView_SortDescriptions_CollectionChanged);
            }

            if (CollectionView != null)
            {
                if (CollectionView is DataGridCollectionView builtInView)
                {
                    builtInView.SourceMutationStarting += CollectionView_SourceMutationStarting;
                    builtInView.SourceMutationCompleted += CollectionView_SourceMutationCompleted;
                }
                WeakEventHandlerManager.Subscribe<IDataGridCollectionView, EventArgs, DataGridDataConnection>(
                    CollectionView,
                    nameof(IDataGridCollectionView.CurrentChanged),
                    CollectionView_CurrentChanged);
                WeakEventHandlerManager.Subscribe<IDataGridCollectionView, DataGridCurrentChangingEventArgs, DataGridDataConnection>(
                    CollectionView,
                    nameof(IDataGridCollectionView.CurrentChanging),
                    CollectionView_CurrentChanging);
            }

            WireGroupingEvents();

            EventsWired = true;
        }

        private void CollectionView_SourceMutationStarting(
            object sender,
            DataGridCollectionViewSourceMutationEventArgs e)
        {
            if (IsHierarchicalItemsSource())
            {
                return;
            }

            if (!e.IsViewProjectionStable)
            {
                return;
            }

            if (CollectionView is DataGridCollectionView { PageSize: > 0 } &&
                e.CollectionChange.Action == NotifyCollectionChangedAction.Reset)
            {
                _skipPagedProjectionSelectionTransaction = true;
                return;
            }

            _owner.PrepareBuiltInCollectionViewMutationPreflight(
                _owner.CaptureSelectionSnapshot(),
                e.ProspectiveSource,
                e.CollectionChange.Action switch
                {
                    NotifyCollectionChangedAction.Add => Array.Empty<object>(),
                    NotifyCollectionChangedAction.Remove or NotifyCollectionChangedAction.Replace => e.CollectionChange.OldItems,
                    _ => null
                },
                e.CollectionChange);
        }

        private void CollectionView_SourceMutationCompleted(
            object sender,
            DataGridCollectionViewSourceMutationEventArgs e)
        {
            if (_skipPagedProjectionSelectionTransaction)
            {
                _skipPagedProjectionSelectionTransaction = false;
                return;
            }

            if (IsHierarchicalItemsSource() || !e.IsViewProjectionStable)
            {
                return;
            }

            _owner.CompleteBuiltInCollectionViewMutationPreflight();
        }

        private void WireGroupingEvents()
        {
            if (CollectionView is not DataGridCollectionView view)
            {
                return;
            }

            _groupingCollectionView = view;

            var groupDescriptions = view.GroupDescriptions;
            if (groupDescriptions == null)
            {
                return;
            }

            WeakEventHandlerManager.Subscribe<INotifyCollectionChanged, NotifyCollectionChangedEventArgs, DataGridDataConnection>(
                groupDescriptions,
                nameof(INotifyCollectionChanged.CollectionChanged),
                GroupDescriptions_CollectionChanged);

            foreach (var description in groupDescriptions)
            {
                if (description is INotifyPropertyChanged inpc)
                {
                    WeakEventHandlerManager.Subscribe<INotifyPropertyChanged, PropertyChangedEventArgs, DataGridDataConnection>(
                        inpc,
                        nameof(INotifyPropertyChanged.PropertyChanged),
                        GroupDescription_PropertyChanged);
                }
            }
        }

        private void UnWireGroupingEvents()
        {
            if (_groupingCollectionView == null)
            {
                return;
            }

            var groupDescriptions = _groupingCollectionView.GroupDescriptions;
            if (groupDescriptions != null)
            {
                WeakEventHandlerManager.Unsubscribe<NotifyCollectionChangedEventArgs, DataGridDataConnection>(
                    groupDescriptions,
                    nameof(INotifyCollectionChanged.CollectionChanged),
                    GroupDescriptions_CollectionChanged);

                foreach (var description in groupDescriptions)
                {
                    if (description is INotifyPropertyChanged inpc)
                    {
                        WeakEventHandlerManager.Unsubscribe<PropertyChangedEventArgs, DataGridDataConnection>(
                            inpc,
                            nameof(INotifyPropertyChanged.PropertyChanged),
                            GroupDescription_PropertyChanged);
                    }
                }
            }

            _groupingCollectionView = null;
        }

        private void GroupDescriptions_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            _pendingGroupingRefresh = true;
            if (e.OldItems != null)
            {
                foreach (var item in e.OldItems)
                {
                    if (item is INotifyPropertyChanged inpc)
                    {
                        WeakEventHandlerManager.Unsubscribe<PropertyChangedEventArgs, DataGridDataConnection>(
                            inpc,
                            nameof(INotifyPropertyChanged.PropertyChanged),
                            GroupDescription_PropertyChanged);
                    }
                }
            }

            if (e.NewItems != null)
            {
                foreach (var item in e.NewItems)
                {
                    if (item is INotifyPropertyChanged inpc)
                    {
                        WeakEventHandlerManager.Subscribe<INotifyPropertyChanged, PropertyChangedEventArgs, DataGridDataConnection>(
                            inpc,
                            nameof(INotifyPropertyChanged.PropertyChanged),
                            GroupDescription_PropertyChanged);
                    }
                }
            }

            _owner.OnGroupingChangedForSummaries();
        }

        private void GroupDescription_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            _pendingGroupingRefresh = true;
            _owner.OnGroupingChangedForSummaries();
        }

        private void CollectionView_CurrentChanged(object sender, EventArgs e)
        {
            if (!_expectingCurrentChanged && _owner.NoCurrentCellChangeCount > 0)
            {
                return;
            }

            if (_expectingCurrentChanged)
            {
                // Committing Edit could cause our item to move to a group that no longer exists.  In
                // this case, we need to update the item.
                if (_itemToSelectOnCurrentChanged is DataGridCollectionViewGroup collectionViewGroup)
                {
                    DataGridRowGroupInfo groupInfo = _owner.RowGroupInfoFromCollectionViewGroup(collectionViewGroup);
                    if (groupInfo == null)
                    {
                        // Move to the next slot if the target slot isn't visible                        
                        if (!_owner.IsSlotVisible(_backupSlotForCurrentChanged))
                        {
                            _backupSlotForCurrentChanged = _owner.GetNextVisibleSlot(_backupSlotForCurrentChanged);
                        }
                        // Move to the next best slot if we've moved past all the slots.  This could happen if multiple
                        // groups were removed.
                        if (_backupSlotForCurrentChanged >= _owner.SlotCount)
                        {
                            _backupSlotForCurrentChanged = _owner.GetPreviousVisibleSlot(_owner.SlotCount);
                        }
                        // Update the itemToSelect
                        int newCurrentPosition = -1;
                        _itemToSelectOnCurrentChanged = _owner.ItemFromSlot(_backupSlotForCurrentChanged, ref newCurrentPosition);
                    }
                }

                _owner.ProcessSelectionAndCurrency(
                    _columnForCurrentChanged,
                    _itemToSelectOnCurrentChanged,
                    _backupSlotForCurrentChanged,
                    _selectionActionForCurrentChanged,
                    _scrollForCurrentChanged);
            }
            else if (CollectionView != null)
            {
                _owner.UpdateStateOnCurrentChanged(CollectionView.CurrentItem, CollectionView.CurrentPosition);
            }
        }

        private void CollectionView_CurrentChanging(object sender, DataGridCurrentChangingEventArgs e)
        {
            if (_owner.NoCurrentCellChangeCount == 0 &&
                !_expectingCurrentChanged &&
                !CommittingEdit &&
                !_owner.CommitEdit())
            {
                // If CommitEdit failed, then the user has most likely input invalid data.
                // We should cancel the current change if we can, otherwise we have to abort the edit.
                if (e.IsCancelable)
                {
                    e.Cancel = true;
                }
                else
                {
                    _owner.CancelEdit(DataGridEditingUnit.Row, false);
                }
            }
        }

        private void CollectionView_SortDescriptions_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            _owner.RefreshColumnSortStates();
        }

        private void NotifyingDataSource_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            InvalidateReferenceIndexLookup();
            _owner.OnRowsChangedForSelectionOverlay(e.Action);
            if (IsHierarchicalItemsSource())
            {
                if (CollectionView?.Filter != null)
                {
                    _owner.RecordFilteredHierarchicalViewChange(e);
                }

                return;
            }

            bool isPageProjectionReset =
                e.Action == NotifyCollectionChangedAction.Reset &&
                CollectionView is DataGridCollectionView
                {
                    PageSize: > 0,
                    IsPageProjectionChanging: true
                };
            List<int> pageSelectionIndexes = isPageProjectionReset
                ? _owner.Selection?.SelectedIndexes?.ToList()
                : null;
            bool updateSnapshotAfterChange = e.Action == NotifyCollectionChangedAction.Reset;
            var snapshotSuppression = _owner.BeginSelectionSnapshotSuppression();
            try
            {
                using var _ = _owner.BeginSelectionChangeScope(
                    DataGridSelectionChangeSource.ItemsSourceChange,
                    guarantee: DataGridSelectionChangingGuarantee.PostChangeReconciliation);

                if (_owner.LoadingOrUnloadingRow)
                {
                    throw DataGridError.DataGrid.CannotChangeItemsWhenLoadingRows();
                }

                List<object> selectionSnapshot = _owner.CaptureSelectionSnapshot();
                DataGrid.ItemsSourceSelectionTransaction selectionTransaction =
                    isPageProjectionReset || _skipPagedProjectionSelectionTransaction
                        ? null
                        : _owner.TakeItemsSourceSelectionTransaction(
                            selectionSnapshot,
                            CollectionView,
                            e);
                using var selectionCommit = selectionTransaction != null
                    ? _owner.BeginSelectionCommit()
                    : default;
                using var sourceMutationDeferral = selectionTransaction != null
                    ? _owner.BeginItemsSourceMutationDeferral()
                    : default;
                if (_owner.HierarchicalRowsEnabled && _owner.HierarchicalModel != null)
                {
                    _owner.CacheHierarchicalSelectionSnapshot(selectionSnapshot);
                    _owner.CacheHierarchicalSelectionIndexes(_owner.Selection?.SelectedIndexes);
                }
                if (e.Action == NotifyCollectionChangedAction.Reset && !isPageProjectionReset)
                {
                    var previousSelectionSync = _owner.PushSelectionSync();
                    try
                    {
                        _owner.ClearInvalidSelectionIndexes();
                    }
                    finally
                    {
                        _owner.PopSelectionSync(previousSelectionSync);
                    }
                }
                bool restoreSyncingSelectionModel = false;
                bool previousSyncingSelectionModel = false;

                switch (e.Action)
                {
                    case NotifyCollectionChangedAction.Add:
                        Debug.Assert(e.NewItems != null, "Unexpected NotifyCollectionChangedAction.Add notification");
                        if (ShouldAutoGenerateColumns && !_owner.HasAutoGeneratedColumns())
                        {
                            // The first item of an untyped source can reveal the schema, so initialize
                            // everything only when there are no generated columns to preserve.
                            _onCollectionAddRemoveNewRowPlaceholder = false;
                            _placeholderRowIndexDuringAdd = null;
                            _owner.InitializeElements(false /*recycleRows*/);
                        }
                        else if (!IsGrouping)
                        {
                            // If we're grouping then we handle this through the CollectionViewGroup notifications
                            if (_onCollectionAddRemoveNewRowPlaceholder)
                            {
                                var placeholderIndex = _placeholderRowIndexDuringAdd;
                                _placeholderRowIndexDuringAdd = null;
                                _onCollectionAddRemoveNewRowPlaceholder = false;

                                if (placeholderIndex.HasValue &&
                                    e.NewItems != null &&
                                    e.NewItems.Count == 1 &&
                                    e.NewStartingIndex == placeholderIndex.Value)
                                {
                                    _owner.TryReplacePlaceholderRow(placeholderIndex.Value, e.NewItems[0]);
                                    break;
                                }

                                if (placeholderIndex.HasValue)
                                {
                                    _owner.RemoveRowAt(placeholderIndex.Value, DataGridCollectionView.NewItemPlaceholder);
                                }
                            }
                            if (e.NewStartingIndex < 0)
                            {
                                _owner.InitializeElements(false /*recycleRows*/);
                            }
                            else
                            {
                                for (var i = 0; i < e.NewItems.Count; i++)
                                {
                                    _owner.InsertRowAt(e.NewStartingIndex + i);
                                }
                            }
                        }
                        else
                        {
                            _onCollectionAddRemoveNewRowPlaceholder = false;
                            _placeholderRowIndexDuringAdd = null;
                        }
                        break;
                    case NotifyCollectionChangedAction.Remove:
                        IList removedItems = e.OldItems;
                        if (removedItems == null || e.OldStartingIndex < 0)
                        {
                            Debug.Assert(false, "Unexpected NotifyCollectionChangedAction.Remove notification");
                            return;
                        }
                        if (!IsGrouping)
                        {
                            // If we're grouping then we handle this through the CollectionViewGroup notifications
                            // According to WPF, Remove is a single item operation
                            foreach (object item in e.OldItems)
                            {
                                Debug.Assert(item != null);
                                _owner.RemoveRowAt(e.OldStartingIndex, item);
                            }
                        }
                        break;
                    case NotifyCollectionChangedAction.Move:
                        if (!IsGrouping && e.OldItems != null && e.NewItems != null)
                        {
                            Debug.Assert(e.OldItems.Count == e.NewItems.Count);

                            for (int i = 0; i < e.OldItems.Count; i++)
                            {
                                var oldIndex = e.OldStartingIndex + i;
                                var newIndex = e.NewStartingIndex + i;

                                if (oldIndex == newIndex)
                                {
                                    continue;
                                }

                                var item = e.OldItems[i];
                                _owner.RemoveRowAt(oldIndex, item);

                                if (oldIndex < newIndex)
                                {
                                    newIndex--;
                                }

                                _owner.InsertRowAt(newIndex);
                            }
                        }
                        break;
                    case NotifyCollectionChangedAction.Replace:
                        throw new NotSupportedException(); // 

                    case NotifyCollectionChangedAction.Reset:
                        previousSyncingSelectionModel = _owner.PushSelectionSync();
                        restoreSyncingSelectionModel = true;

                        // Did the data type change during the reset?  If not, we can recycle
                        // the existing rows instead of having to clear them all.  We still need to clear our cached
                        // values for DataType and DataProperties, though, because the collection has been reset.
                        Type previousDataType = _dataType;
                        _dataType = null;
                        if (previousDataType != DataType)
                        {
                            ClearDataProperties();
                            _owner.InitializeElements(false /*recycleRows*/);
                        }
                        else
                        {
                            _owner.InitializeElements(!ShouldAutoGenerateColumns /*recycleRows*/);
                        }
                        break;
                }

                if (selectionSnapshot != null &&
                    e.Action == NotifyCollectionChangedAction.Reset &&
                    !isPageProjectionReset)
                {
                    _owner.RestoreSelectionFromSnapshot(selectionSnapshot);
                }

                _owner.UpdatePseudoClasses();
                if (selectionTransaction == null &&
                    !_owner.IsSelectionModelSourceResetPreflightPending)
                {
                    _owner.RefreshSelectedColumnsFromCounts();
                }

                // Notify the summary service about the collection change
                _owner.OnCollectionChangedForSummaries(e);
                _owner.OnCollectionChangedForValidation(e);

                if (e.Action == NotifyCollectionChangedAction.Reset)
                {
                    if (_pendingGroupingRefresh || IsGrouping)
                    {
                        _pendingGroupingRefresh = false;
                        _owner.RefreshGroupingAfterDescriptionsChange();
                    }
                    else
                    {
                        _pendingGroupingRefresh = false;
                    }
                }

                // Ensure the visual selection state matches the restored selection after mutations
                _owner.RefreshVisibleSelection();

                if (_owner.Selection == null)
                {
                    _owner.ResyncSelectionModelFromGridSelection();
                }
                else
                {
                    if (pageSelectionIndexes != null)
                    {
                        _owner.RestoreSelectionModelIndexes(pageSelectionIndexes);
                        _owner.ApplyVisibleSelectionFromSelectionModel();
                        _owner.RestoreSelectionModelIndexes(pageSelectionIndexes);
                    }
                    else if (!_owner.SourceMutationKeepsRows)
                    {
                        _owner.RefreshSelectionFromModel();
                    }
                }

                if (selectionTransaction == null &&
                    !_owner.IsSelectionModelSourceResetPreflightPending)
                {
                    _owner.RemapSelectedCellsToCurrentRows(e);
                }
                _owner.RequestSelectionOverlayRefresh();

                _owner.CompleteItemsSourceSelectionTransaction(selectionTransaction);
                _owner.RetargetSelectedCellColumns();

                if (restoreSyncingSelectionModel)
                {
                    _owner.PopSelectionSync(previousSyncingSelectionModel);
                }

                _owner.InvalidateMeasure();
                _owner.RaiseAutomationStructureChanged();
            }
            finally
            {
                snapshotSuppression.Dispose();
                if (updateSnapshotAfterChange)
                {
                    _owner.UpdateSelectionSnapshot();
                }
            }
        }

        private void AddNewItemRow()
        {
            if (!CanAddNew)
            {
                return;
            }

            int placeholderIndex = Count - 1;
            if (placeholderIndex >= 0)
            {
                _owner.InsertRowAt(placeholderIndex);
            }

            _owner.UpdatePseudoClasses();
        }

        /// <summary>
        /// Remove an item from the underlying <see cref="DataSource"/>.
        /// </summary>
        internal void Remove(object item)
        {
            InvalidateReferenceIndexLookup();
            if (EditableCollectionView != null)
            {
                EditableCollectionView.Remove(item);
            }
            else if (List != null && !List.IsReadOnly)
            {
                List.Remove(item);
            }
            else
            {
                throw new NotSupportedException("Underlying data source does not support modifications");
            }
        }

        private void UpdateDataProperties()
        {
            if (!DataGridReflectionFeature.IsEnabled)
            {
                _dataDescriptors = null;
                _dataProperties = null;
                return;
            }

            UpdateReflectedDataProperties(DataType);
        }

        [RequiresUnreferencedCode("Discovering item properties uses reflection and TypeDescriptor.")]
        private void UpdateReflectedDataProperties(Type dataType)
        {
            _dataDescriptors = DataGridItemPropertyDescriptor.CreateDescriptors(_owner?.ItemsSource as IEnumerable, dataType);

            if (DataSource != null && dataType != null && !DataTypeIsPrimitive(dataType))
            {
                _dataProperties = dataType.GetProperties(BindingFlags.Public | BindingFlags.Instance);
                Debug.Assert(_dataProperties != null);
            }
            else
            {
                _dataProperties = null;
            }
        }

        private bool? GetDescriptorReadOnly(string propertyName)
        {
            var descriptors = DataDescriptors;
            if (descriptors == null || descriptors.Length == 0)
            {
                return null;
            }

            var propertyNames = TypeHelper.SplitPropertyPath(propertyName);
            if (propertyNames.Count == 0)
            {
                return null;
            }

            // Only the first segment is relevant for descriptor lookup.
            var first = propertyNames[0];
            first = TypeHelper.RemoveDefaultMemberName(first);
            if (!string.IsNullOrEmpty(first) && first[0] == TypeHelper.LeftIndexerToken && first[first.Length - 1] == TypeHelper.RightIndexerToken)
            {
                first = first.Substring(1, first.Length - 2);
            }

            if (string.IsNullOrEmpty(first))
            {
                return null;
            }

            var descriptor = descriptors.FirstOrDefault(d => string.Equals(d.Name, first, StringComparison.Ordinal));
            if (descriptor != null)
            {
                return descriptor.IsReadOnly || !AllowEdit || !CanEdit(descriptor.PropertyType);
            }

            return null;
        }

    }
}
