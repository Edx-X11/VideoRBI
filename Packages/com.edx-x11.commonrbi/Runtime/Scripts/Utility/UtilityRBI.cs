// CommonRBI - shared building blocks for RBI's VRChat packages.
// Copyright (c) 2026 Maddie/Matta (E_DX). MIT licence: see LICENSE.md in this package.

using System;
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace RBI
{
    /// <summary>
    /// Array helpers that work inside Udon, where List&lt;T&gt; isn't available.
    /// Every method returns the array to use from now on (the same one if nothing had to change).
    /// </summary>
    public abstract class UtilityRBI : UdonSharpBehaviour
    {
        /// <summary>Sorts ascending in place (insertion sort: arrays here are small).</summary>
        public static void ArraySort(int[] values)
        {
            if (values == null)
                return;

            for (int next = 1; next < values.Length; next++)
            {
                int item = values[next];
                int slot = next - 1;
                while (slot >= 0 && values[slot] > item)
                {
                    values[slot + 1] = values[slot];
                    slot--;
                }
                values[slot + 1] = item;
            }
        }

        /// <summary>Returns a copy of the array, one longer, with the value on the end. A null array gives a one-item array.</summary>
        public static Array ArrayAddElement(Array source, object value, Type elementType)
        {
            int length = Utilities.IsValid(source) ? source.Length : 0;
            Array grown = Array.CreateInstance(elementType, length + 1);
            if (length > 0)
                Array.Copy(source, grown, length);
            grown.SetValue(value, length);
            return grown;
        }

        /// <summary>Returns a copy without the item at the index. An index out of range returns the array unchanged.</summary>
        public static Array ArrayRemoveElement(Array source, int index, Type elementType)
        {
            if (!Utilities.IsValid(source) || index < 0 || index >= source.Length)
                return source;

            Array shrunk = Array.CreateInstance(elementType, source.Length - 1);
            if (index > 0)
                Array.Copy(source, 0, shrunk, 0, index);
            int after = source.Length - index - 1;
            if (after > 0)
                Array.Copy(source, index + 1, shrunk, index, after);
            return shrunk;
        }

        /// <summary>Returns an array of exactly the given size, keeping as many items as fit. A null array stays null.</summary>
        public static Array ArraySetSize(Array source, int size, Type elementType)
        {
            if (!Utilities.IsValid(source) || source.Length == size)
                return source;

            Array resized = Array.CreateInstance(elementType, size);
            Array.Copy(source, resized, Mathf.Min(source.Length, size));
            return resized;
        }

        /// <summary>
        /// Grows the array to at least the given size, and turns a null array into a new one. Never shrinks it.
        /// Use it for inspector lists that must line up with another list: a scene can end up with one shorter
        /// than the other, and reading past the end halts the whole Udon script.
        /// </summary>
        public static Array ArrayAtLeast(Array source, int size, Type elementType)
        {
            if (!Utilities.IsValid(source))
                return Array.CreateInstance(elementType, size);
            return ArrayMinSize(source, size, elementType);
        }

        /// <summary>Grows the array to at least the given size. Never shrinks it.</summary>
        public static Array ArrayMinSize(Array source, int size, Type elementType)
        {
            if (!Utilities.IsValid(source) || source.Length >= size)
                return source;
            return ArraySetSize(source, size, elementType);
        }

        /// <summary>Shrinks the array to at most the given size. Never grows it.</summary>
        public static Array ArrayMaxSize(Array source, int size, Type elementType)
        {
            if (!Utilities.IsValid(source) || source.Length <= size)
                return source;
            return ArraySetSize(source, size, elementType);
        }

        /// <summary>Returns the array with its null items taken out, or null if nothing is left.</summary>
        public static Array ArrayCompact(Array source)
        {
            if (!Utilities.IsValid(source))
                return null;

            int kept = 0;
            Type elementType = null;
            for (int i = 0; i < source.Length; i++)
            {
                object item = source.GetValue(i);
                if (item == null)
                    continue;
                kept++;
                if (elementType == null)
                    elementType = item.GetType();
            }

            if (kept == source.Length)
                return source;
            if (kept == 0)
                return null;

            Array packed = Array.CreateInstance(elementType, kept);
            int write = 0;
            for (int i = 0; i < source.Length; i++)
            {
                object item = source.GetValue(i);
                if (item != null)
                    packed.SetValue(item, write++);
            }
            return packed;
        }
    }
}
