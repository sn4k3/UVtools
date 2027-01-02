// Copyright (c) Wiesław Šoltés. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for details.

#nullable enable

using System;
using Avalonia.Collections;

namespace Avalonia.Controls
{
    /// <summary>
    /// Represents a read-only snapshot of a row group's slot metadata in a <see cref="DataGrid"/>.
    /// </summary>
#if !DATAGRID_INTERNAL
    public
#else
    internal
#endif
    readonly struct DataGridRowGroupSlotInfo : IEquatable<DataGridRowGroupSlotInfo>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="DataGridRowGroupSlotInfo"/> struct.
        /// </summary>
        /// <param name="group">The collection view group associated with the slot.</param>
        /// <param name="slot">The slot index of the group header.</param>
        /// <param name="lastSubItemSlot">The last slot index belonging to the group.</param>
        /// <param name="level">The zero-based nesting level of the group.</param>
        /// <param name="isExpanded">Whether the group is currently expanded.</param>
        /// <param name="isFooter">Whether the queried slot is the group's footer slot rather than its header slot.</param>
        public DataGridRowGroupSlotInfo(
            DataGridCollectionViewGroup? group,
            int slot,
            int lastSubItemSlot,
            int level,
            bool isExpanded,
            bool isFooter = false)
        {
            Group = group;
            Slot = slot;
            LastSubItemSlot = lastSubItemSlot;
            Level = level;
            IsExpanded = isExpanded;
            IsFooter = isFooter;
        }

        /// <summary>
        /// Gets an invalid/empty <see cref="DataGridRowGroupSlotInfo"/> instance.
        /// </summary>
        public static DataGridRowGroupSlotInfo Unset => new(null, -1, -1, -1, isExpanded: false, isFooter: false);

        /// <summary>
        /// Gets the collection view group associated with this slot.
        /// </summary>
        public DataGridCollectionViewGroup? Group { get; }

        /// <summary>
        /// Gets the slot index of the group header, or -1 if unset.
        /// </summary>
        public int Slot { get; }

        /// <summary>
        /// Gets the last slot index belonging to this group, or -1 if unset.
        /// </summary>
        public int LastSubItemSlot { get; }

        /// <summary>
        /// Gets the zero-based nesting level of this group, or -1 if unset.
        /// </summary>
        public int Level { get; }

        /// <summary>
        /// Gets a value indicating whether the group was expanded when this snapshot was captured.
        /// </summary>
        public bool IsExpanded { get; }

        /// <summary>
        /// Gets a value indicating whether this snapshot describes a group footer slot rather than a group header slot.
        /// </summary>
        public bool IsFooter { get; }

        /// <summary>
        /// Gets a value indicating whether this snapshot refers to a valid group slot.
        /// </summary>
        public bool IsValid => Group is not null && Slot >= 0;

        internal static DataGridRowGroupSlotInfo FromInternal(DataGridRowGroupInfo info, bool isFooter)
        {
            return new DataGridRowGroupSlotInfo(
                info.CollectionViewGroup,
                info.Slot,
                info.LastSubItemSlot,
                info.Level,
                info.IsVisible,
                isFooter);
        }

        /// <inheritdoc />
        public bool Equals(DataGridRowGroupSlotInfo other)
        {
            return ReferenceEquals(Group, other.Group)
                && Slot == other.Slot
                && LastSubItemSlot == other.LastSubItemSlot
                && Level == other.Level
                && IsExpanded == other.IsExpanded
                && IsFooter == other.IsFooter;
        }

        /// <inheritdoc />
        public override bool Equals(object? obj)
        {
            return obj is DataGridRowGroupSlotInfo other && Equals(other);
        }

        /// <inheritdoc />
        public override int GetHashCode()
        {
            return HashCode.Combine(Group, Slot, LastSubItemSlot, Level, IsExpanded, IsFooter);
        }

        public static bool operator ==(DataGridRowGroupSlotInfo left, DataGridRowGroupSlotInfo right) => left.Equals(right);

        public static bool operator !=(DataGridRowGroupSlotInfo left, DataGridRowGroupSlotInfo right) => !left.Equals(right);
    }
}
