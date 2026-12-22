#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Hertzole.ScriptableValues.Helpers;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Assertions;
using Debug = UnityEngine.Debug;
#if SCRIPTABLE_VALUES_PROPERTIES
using Unity.Properties;
#endif

namespace Hertzole.ScriptableValues
{
    /// <summary>
    ///     Base class for all <see cref="ScriptableDictionary{TKey,TValue}" />.
    /// </summary>
    /// <remarks>You should probably inherit from <see cref="ScriptableDictionary{TKey,TValue}" /> instead.</remarks>
#if UNITY_EDITOR
    [HelpURL(Documentation.SCRIPTABLE_DICTIONARY_URL)]
#endif
    public abstract class ScriptableDictionary : RuntimeScriptableObject, ICanBeReadOnly, INotifyCollectionChanged
    {
        [NoAutoStaticsCleanup]
        public static readonly PropertyChangedEventArgs isReadOnlyChangedEventArgs = new PropertyChangedEventArgs(nameof(IsReadOnly));

        [NoAutoStaticsCleanup]
        public static readonly PropertyChangedEventArgs setEqualityCheckChangedEventArgs = new PropertyChangedEventArgs(nameof(SetEqualityCheck));

        [NoAutoStaticsCleanup]
        public static readonly PropertyChangedEventArgs clearOnStartChangedEventArgs = new PropertyChangedEventArgs(nameof(ClearOnStart));

        [NoAutoStaticsCleanup]
        public static readonly PropertyChangedEventArgs countChangedEventArgs = new PropertyChangedEventArgs(nameof(Count));
        [NoAutoStaticsCleanup]
        public static readonly PropertyChangingEventArgs isReadOnlyChangingEventArgs = new PropertyChangingEventArgs(nameof(IsReadOnly));
        [NoAutoStaticsCleanup]
        public static readonly PropertyChangingEventArgs setEqualityCheckChangingEventArgs = new PropertyChangingEventArgs(nameof(SetEqualityCheck));
        [NoAutoStaticsCleanup]
        public static readonly PropertyChangingEventArgs clearOnStartChangingEventArgs = new PropertyChangingEventArgs(nameof(ClearOnStart));
        [NoAutoStaticsCleanup]
        public static readonly PropertyChangingEventArgs countChangingEventArgs = new PropertyChangingEventArgs(nameof(Count));

        /// <summary>
        ///     If <c>true</c>, an equality check will be run before setting an item through the indexer to make sure the new
        ///     object is not the same as the old one.
        /// </summary>
#if SCRIPTABLE_VALUES_PROPERTIES
        [CreateProperty]
#endif
        public abstract bool SetEqualityCheck { get; set; }

        /// <summary>
        ///     If <c>true</c>, the <see cref="ScriptableDictionary{TKey,TValue}" /> will be cleared on play mode start/game boot.
        /// </summary>
#if SCRIPTABLE_VALUES_PROPERTIES
        [CreateProperty]
#endif
        public abstract bool ClearOnStart { get; set; }

        /// <summary>
        ///     Gets the number of key/value pairs contained in the <see cref="ScriptableDictionary{TKey,TValue}" />.
        /// </summary>
#if SCRIPTABLE_VALUES_PROPERTIES
#if SCRIPTABLE_VALUES_PROPERTIES_SUPPORTS_READONLY
        [CreateProperty(ReadOnly = true)]
#else
        [CreateProperty]
#endif // SCRIPTABLE_VALUES_PROPERTIES_SUPPORTS_READONLY
#endif // SCRIPTABLE_VALUES_PROPERTIES
        public abstract int Count { get; protected set; }

        /// <summary>
        ///     If read only, the <see cref="ScriptableDictionary{TKey,TValue}" /> cannot be changed at runtime and won't be
        ///     cleared on start.
        /// </summary>
#if SCRIPTABLE_VALUES_PROPERTIES
        [CreateProperty]
#endif
        public abstract bool IsReadOnly { get; set; }

        // Internal event for the INotifyCollectionChanged interface as we don't want to expose that event directly.
        private event NotifyCollectionChangedEventHandler? OnInternalCollectionChanged;

        /// <inheritdoc />
        event NotifyCollectionChangedEventHandler? INotifyCollectionChanged.CollectionChanged
        {
            add { OnInternalCollectionChanged += value; }
            remove { OnInternalCollectionChanged -= value; }
        }

        internal virtual bool IsValid()
        {
            return false;
        }

        internal virtual bool IsIndexUnique(int index)
        {
            return false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal bool IsCollectionChangedNull()
        {
            return OnInternalCollectionChanged == null;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void InvokeCollectionChangedBase(NotifyCollectionChangedEventArgs args)
        {
            Assert.IsNotNull(OnInternalCollectionChanged, "Need to check for null before invoking the event using " + nameof(IsCollectionChangedNull) + ".");

            // The event should already be checked for null here.
            OnInternalCollectionChanged!.Invoke(this, args);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void ClearBaseSubscribers()
        {
            OnInternalCollectionChanged = null;
        }

        /// <inheritdoc />
        protected override void WarnIfLeftOverSubscribers()
        {
            base.WarnIfLeftOverSubscribers();
            EventHelper.WarnIfLeftOverSubscribers(OnInternalCollectionChanged, "INotifyCollectionChanged.CollectionChanged", this);
        }

        /// <summary>
        ///     Removes all keys and values from the <see cref="ScriptableDictionary{TKey,TValue}" />.
        /// </summary>
        /// <exception cref="System.Data.ReadOnlyException">If the object is read-only and the application is playing.</exception>
        public abstract void Clear();

        /// <summary>
        ///     Ensures that the dictionary can hold up to a specified number of entries without any further expansion of its
        ///     backing storage.
        /// </summary>
        /// <param name="capacity">The number of entries.</param>
        /// <returns>The current capacity of the <see cref="ScriptableDictionary{TKey,TValue}" />.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="capacity" /> is less than 0.</exception>
        public abstract int EnsureCapacity(int capacity);

        /// <summary>
        ///     Sets the capacity of this <see cref="ScriptableDictionary{TKey,TValue}" /> to what it would be if it had been
        ///     originally initialized with all its entries.
        /// </summary>
        public abstract void TrimExcess();

        /// <summary>
        ///     Sets the capacity of this <see cref="ScriptableDictionary{TKey,TValue}" /> to hold up a specified number of entries
        ///     without any further expansion of its
        ///     backing storage.
        /// </summary>
        /// <param name="capacity">The new capacity.</param>
        /// <exception cref="ArgumentOutOfRangeException">
        ///     <paramref name="capacity" /> is less than the number of items in the
        ///     <see cref="ScriptableDictionary{TKey,TValue}" />.
        /// </exception>
        public abstract void TrimExcess(int capacity);
    }

    /// <summary>
    ///     A <see cref="ScriptableObject" /> that holds a <see cref="System.Collections.Generic.Dictionary{TKey, TValue}" />.
    /// </summary>
    /// <typeparam name="TKey">The key of the dictionary.</typeparam>
    /// <typeparam name="TValue">The value of the dictionary.</typeparam>
    public abstract partial class ScriptableDictionary<TKey, TValue> : ScriptableDictionary,
        ISerializationCallbackReceiver,
        IDictionary<TKey, TValue?>,
        IReadOnlyDictionary<TKey, TValue?>,
        INotifyScriptableCollectionChanged<KeyValuePair<TKey, TValue?>>,
        IDictionary where TKey : notnull
    {
        [SerializeField]
        [EditorTooltip("If read only, the dictionary cannot be changed at runtime and won't be cleared on start.")]
#if SCRIPTABLE_VALUES_PROPERTIES
        [DontCreateProperty]
#endif
        internal bool isReadOnly = false;
        [SerializeField]
        [EditorTooltip(
            "If true, an equality check will be run before setting an item through the indexer to make sure the new object is not the same as the old one.")]
#if SCRIPTABLE_VALUES_PROPERTIES
        [DontCreateProperty]
#endif
        internal bool setEqualityCheck = true;
        [SerializeField]
        [EditorTooltip("If true, the dictionary will be cleared on play mode start/game boot.")]
#if SCRIPTABLE_VALUES_PROPERTIES
        [DontCreateProperty]
#endif
        internal bool clearOnStart = true;

        [SerializeField]
#if SCRIPTABLE_VALUES_PROPERTIES
        [DontCreateProperty]
#endif
        internal List<TKey> keys = new List<TKey>();
        [SerializeField]
#if SCRIPTABLE_VALUES_PROPERTIES
        [DontCreateProperty]
#endif
        internal List<TValue?> values = new List<TValue?>();

        private int count = 0;

        internal Dictionary<TKey, TValue?> dictionary = new Dictionary<TKey, TValue?>();

        /// <summary>
        ///     Gets or sets the <see cref="IEqualityComparer{T}" /> that is used to determine equality of keys for the
        ///     <see cref="ScriptableDictionary{TKey,TValue}" />.
        /// </summary>
        public IEqualityComparer<TKey> Comparer
        {
            get { return dictionary.Comparer; }
            set
            {
                // If you update the comparer, we need to re-create the whole dictionary.
                // Make sure it's a new comparer than the old one.
                if (!EqualityComparer<IEqualityComparer<TKey>>.Default.Equals(dictionary.Comparer, value))
                {
                    Dictionary<TKey, TValue?> newDictionary = new Dictionary<TKey, TValue?>(dictionary, value);

                    dictionary = newDictionary;
                }
            }
        }

        /// <inheritdoc />
        public override bool SetEqualityCheck
        {
            get { return setEqualityCheck; }
            set { SetField(ref setEqualityCheck, value, setEqualityCheckChangingEventArgs, setEqualityCheckChangedEventArgs); }
        }

        /// <inheritdoc />
        public override bool ClearOnStart
        {
            get { return clearOnStart; }
            set { SetField(ref clearOnStart, value, clearOnStartChangingEventArgs, clearOnStartChangedEventArgs); }
        }

        /// <summary>
        ///     Gets a collection containing the keys in the dictionary.
        /// </summary>
        public Dictionary<TKey, TValue?>.KeyCollection Keys
        {
            get { return dictionary.Keys; }
        }

        /// <summary>
        ///     Gets a collection containing the values in the <see cref="ScriptableDictionary{TKey,TValue}" />.
        /// </summary>
        public Dictionary<TKey, TValue?>.ValueCollection Values
        {
            get { return dictionary.Values; }
        }

        bool IDictionary.IsFixedSize
        {
            get { return isReadOnly; }
        }
        bool ICollection.IsSynchronized
        {
            get { return false; }
        }
        object ICollection.SyncRoot
        {
            get { return this; }
        }
        ICollection IDictionary.Values
        {
            get { return dictionary.Values; }
        }
        ICollection IDictionary.Keys
        {
            get { return dictionary.Keys; }
        }

        /// <inheritdoc cref="ScriptableDictionary.Count" />
        public sealed override int Count
        {
            get
            {
                Assert.AreEqual(dictionary.Count, count, "Dictionary count is not the same as the internal count.");
                return count;
            }
            protected set
            {
                SetField(ref count, value, countChangingEventArgs, countChangedEventArgs);
                Assert.AreEqual(dictionary.Count, count);
            }
        }

        /// <inheritdoc cref="ScriptableDictionary.IsReadOnly" />
        public override bool IsReadOnly
        {
            get { return isReadOnly; }
            set { SetField(ref isReadOnly, value, isReadOnlyChangingEventArgs, isReadOnlyChangedEventArgs); }
        }
        ICollection<TKey> IDictionary<TKey, TValue?>.Keys
        {
            get { return dictionary.Keys; }
        }

        ICollection<TValue?> IDictionary<TKey, TValue?>.Values
        {
            get { return dictionary.Values; }
        }

        IEnumerable<TKey> IReadOnlyDictionary<TKey, TValue?>.Keys
        {
            get { return dictionary.Keys; }
        }
        IEnumerable<TValue?> IReadOnlyDictionary<TKey, TValue?>.Values
        {
            get { return dictionary.Values; }
        }

        object? IDictionary.this[object key]
        {
            get { return EqualityHelper.IsSameType(key, out TKey? newKey) ? dictionary[newKey] : null; }
            set
            {
                Guard.IsNotNull(key, nameof(key));
                Guard.ThrowIfNullAndNullsAreIllegal<TValue>(value, nameof(value));

                try
                {
                    TKey tempKey = (TKey) key;
                    try
                    {
                        SetValue(tempKey, (TValue) value!);
                    }
                    catch (InvalidCastException)
                    {
                        ThrowHelper.ThrowWrongExpectedValueType<TValue>(value);
                    }
                }
                catch (InvalidCastException)
                {
                    ThrowHelper.ThrowWrongExpectedValueType<TKey>(key);
                }
            }
        }

        public TValue? this[TKey key]
        {
            get { return dictionary[key]; }
            set { SetValue(key, value); }
        }

        /// <summary>
        ///     Occurs when an item is added, removed, replaced, or the entire <see cref="ScriptableDictionary{TKey, TValue}" /> is
        ///     refreshed.
        /// </summary>
        public event CollectionChangedEventHandler<KeyValuePair<TKey, TValue?>>? OnCollectionChanged;

        /// <summary>
        ///     Checks if the dictionary is a valid dictionary by checking the keys and values.
        /// </summary>
        /// <returns><c>true</c> if the dictionary is valid; otherwise, <c>false</c>.</returns>
        internal override bool IsValid()
        {
            // If the keys and values are not the same length, the dictionary is invalid.
            if (keys.Count != values.Count)
            {
                return false;
            }

            // Check for duplicate keys.
            for (int i = 0; i < keys.Count; i++)
            {
                for (int j = i; j < keys.Count; j++)
                {
                    // Ignore the same index.
                    if (i == j)
                    {
                        continue;
                    }

                    // There's a duplicate key, the dictionary is invalid.
                    if (Comparer.Equals(keys[i], keys[j]))
                    {
                        return false;
                    }
                }
            }

            // The dictionary was valid.
            return true;
        }

        /// <summary>
        ///     Checks if a key at a specific index is unique.
        /// </summary>
        /// <param name="index">The index to check.</param>
        /// <returns><c>true</c> if the index is unique; otherwise, <c>false</c>.</returns>
        internal override bool IsIndexUnique(int index)
        {
            // Check for duplicate keys with the key at index.
            for (int i = 0; i < keys.Count; i++)
            {
                // Ignore the same index.
                if (i == index)
                {
                    continue;
                }

                // A duplicate key was found, the index is invalid.
                if (Comparer.Equals(keys[i], keys[index]))
                {
                    return false;
                }
            }

            // The index was valid.
            return true;
        }

        /// <exception cref="ArgumentNullException"><paramref name="key" /> is <c>null</c>.</exception>
        /// <exception cref="System.Data.ReadOnlyException">If the object is read-only and the application is playing.</exception>
        /// <exception cref="ArgumentException">
        ///     An element with the same key already exists in the
        ///     <see cref="ScriptableDictionary{TKey,TValue}" />
        /// </exception>
        private void AddInternal(TKey key, TValue? value)
        {
            Guard.IsNotReadOnly(this, name);

            dictionary.Add(key, value);

            keys.Add(key);
            values.Add(value);

            Count = dictionary.Count;

            Assert.AreEqual(dictionary.Keys.Count, keys.Count);
            Assert.AreEqual(dictionary.Values.Count, values.Count);

            InvokeCollectionChanged(CollectionChangedArgs<KeyValuePair<TKey, TValue?>>.Add(new KeyValuePair<TKey, TValue?>(key, value), -1));

            AddStackTrace(1);
        }

        /// <summary>
        ///     Determines whether the <see cref="ScriptableDictionary{TKey,TValue}" /> contains a specific value.
        /// </summary>
        /// <param name="value">
        ///     The value to locate in the <see cref="ScriptableDictionary{TKey,TValue}" />. The value can be
        ///     <c>null</c> for reference types.
        /// </param>
        /// <returns>
        ///     <c>true</c> if the <see cref="ScriptableDictionary{TKey,TValue}" /> contains the value; otherwise,
        ///     <c>false</c>.
        /// </returns>
        public bool ContainsValue(TValue value)
        {
            return dictionary.ContainsValue(value);
        }

        /// <inheritdoc />
        public sealed override int EnsureCapacity(int capacity)
        {
            int result = dictionary.EnsureCapacity(capacity);
            if (keys.Capacity < capacity)
            {
                keys.Capacity = capacity;
            }

            if (values.Capacity < capacity)
            {
                values.Capacity = capacity;
            }

            return result;
        }

        /// <summary>
        ///     Returns an enumerator that iterates through the <see cref="ScriptableDictionary{TKey,TValue}" />.
        /// </summary>
        /// <returns>
        ///     A <see cref="Dictionary{TKey, TValue}.Enumerator" /> structure for the
        ///     <see cref="ScriptableDictionary{TKey,TValue}" />.
        /// </returns>
        public Dictionary<TKey, TValue?>.Enumerator GetEnumerator()
        {
            return dictionary.GetEnumerator();
        }

        /// <summary>
        ///     Removes the value with the specified key from the <see cref="ScriptableDictionary{TKey,TValue}" />, and copies the
        ///     element to the <paramref name="value" /> parameter.
        /// </summary>
        /// <param name="key">The key of the element to remove.</param>
        /// <param name="value">
        ///     When this method returns, contains the value associated with the specified key, if the key is found;
        ///     otherwise, the default value for the type of the <paramref name="value" /> parameter. This parameter is passed
        ///     uninitialized.
        /// </param>
        /// <returns><c>true</c> if the element is successfully found and removed; otherwise, <c>false</c>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="key" /> is <c>null</c>.</exception>
        /// <exception cref="System.Data.ReadOnlyException">If the object is read-only and the application is playing.</exception>
        public bool Remove(TKey key, out TValue? value)
        {
            return RemoveInternal(key, out value);
        }

        /// <exception cref="ArgumentNullException"><c>key</c> is <c>null</c>.</exception>
        /// <exception cref="System.Data.ReadOnlyException">If the object is read-only and the application is playing.</exception>
        private bool RemoveInternal(TKey key, out TValue? value)
        {
            Guard.IsNotReadOnly(this, name);

            bool removed = dictionary.Remove(key, out value);
            if (removed)
            {
                keys.Remove(key);
                values.Remove(value);

                Count = dictionary.Count;

                Assert.AreEqual(dictionary.Keys.Count, keys.Count);
                Assert.AreEqual(dictionary.Values.Count, values.Count);

                InvokeCollectionChanged(CollectionChangedArgs<KeyValuePair<TKey, TValue?>>.Remove(new KeyValuePair<TKey, TValue?>(key, value), -1));

                AddStackTrace(1);
            }

            return removed;
        }

        /// <summary>
        ///     Sets or adds a value to the dictionary.
        /// </summary>
        /// <param name="key">The key of the element to set.</param>
        /// <param name="value">The new value to set.</param>
        /// <exception cref="System.Data.ReadOnlyException">If the object is read-only and the application is playing.</exception>
        private void SetValue(TKey key, TValue? value)
        {
            Guard.IsNotReadOnly(this, name);

            // Try to add it first. If it fails, we update the value.
            if (!TryAddInternal(key, value))
            {
                // Get the old value from the dictionary.
                TValue? oldValue = dictionary[key];

                // If the equality check is enabled, we don't want to set the value if it's the same as the current value.
                if (setEqualityCheck && EqualityHelper.Equals(oldValue, value))
                {
                    return;
                }

                // Get the index of the value.
                int valueIndex = values.IndexOf(oldValue);
                Assert.AreNotEqual(-1, valueIndex, "The value was not found in the values list.");

                // Update the value in the values list.
                values[valueIndex] = value;

                // Update the value in the dictionary.
                dictionary[key] = value;

                KeyValuePair<TKey, TValue?> oldItem = new KeyValuePair<TKey, TValue?>(key, oldValue);
                KeyValuePair<TKey, TValue?> newItem = new KeyValuePair<TKey, TValue?>(key, value);

                InvokeCollectionChanged(CollectionChangedArgs<KeyValuePair<TKey, TValue?>>.Replace(oldItem, newItem, -1));

                AddStackTrace();
            }
        }

        /// <inheritdoc />
        public sealed override void TrimExcess()
        {
            dictionary.TrimExcess();

            keys.TrimExcess();
            values.TrimExcess();

            AddStackTrace();
        }

        /// <inheritdoc />
        public sealed override void TrimExcess(int capacity)
        {
            dictionary.TrimExcess(capacity);

            keys.TrimExcess();
            values.TrimExcess();

            AddStackTrace();
        }

        /// <summary>
        ///     Attempts to add the specified key and value to the <see cref="ScriptableDictionary{TKey,TValue}" />.
        /// </summary>
        /// <param name="key">The key of the element to add.</param>
        /// <param name="value">The value of the element to add. The value can be <c>null</c> for reference types.</param>
        /// <returns>
        ///     <c>true</c> if the key/value pair was added to the <see cref="ScriptableDictionary{TKey,TValue}" />
        ///     successfully; <c>false</c> if the key already exists.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="key" /> is <c>null</c>.</exception>
        /// <exception cref="System.Data.ReadOnlyException">If the object is read-only and the application is playing.</exception>
        public bool TryAdd(TKey key, TValue value)
        {
            Guard.IsNotReadOnly(this, name);

            return TryAddInternal(key, value);
        }

        private bool TryAddInternal(TKey key, TValue? value)
        {
            Assert.IsFalse(isReadOnly, "Trying to add to a read-only dictionary.");

            bool result = dictionary.TryAdd(key, value);

            if (result)
            {
                // We must update the lists too so they are in sync with the dictionary.
                keys.Add(key);
                values.Add(value);

                Count = dictionary.Count;

                Assert.AreEqual(dictionary.Keys.Count, keys.Count);
                Assert.AreEqual(dictionary.Values.Count, values.Count);

                InvokeCollectionChanged(CollectionChangedArgs<KeyValuePair<TKey, TValue?>>.Add(new KeyValuePair<TKey, TValue?>(key, value), -1));

                AddStackTrace(1);
            }

            return result;
        }

        /// <summary>
        ///     Tries to find a key in the <see cref="ScriptableDictionary{TKey,TValue}" /> that matches the specified predicate.
        /// </summary>
        /// <param name="predicate">The <see cref="Predicate{T}" /> to check against.</param>
        /// <param name="key">
        ///     When this method returns, contains the key if it was found. Will be the default value if it wasn't
        ///     found.
        /// </param>
        /// <returns><c>true</c> if a key matching the predicate was found; otherwise, <c>false</c>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="predicate" /> is <c>null</c>.</exception>
        public bool TryFindKey(Predicate<TKey> predicate, [NotNullWhen(true)] out TKey? key)
        {
            Guard.IsNotNull(predicate, nameof(predicate));

            foreach (TKey dictionaryKey in dictionary.Keys)
            {
                if (predicate(dictionaryKey))
                {
                    key = dictionaryKey;
                    return true;
                }
            }

            key = default;
            return false;
        }

        /// <summary>
        ///     Tries to find a value in the <see cref="ScriptableDictionary{TKey,TValue}" /> that matches the specified predicate.
        /// </summary>
        /// <param name="predicate">The <see cref="Predicate{T}" /> to check against.</param>
        /// <param name="value">
        ///     When this method returns, contains the value if it was found. Will be the default value if it
        ///     wasn't found.
        /// </param>
        /// <returns><c>true</c> if a value matching the predicate was found; otherwise, <c>false</c>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="predicate" /> is <c>null</c>.</exception>
        public bool TryFindValue(Predicate<TValue?> predicate, out TValue? value)
        {
            Guard.IsNotNull(predicate, nameof(predicate));

            foreach (TValue? dictionaryValue in dictionary.Values)
            {
                if (predicate(dictionaryValue))
                {
                    value = dictionaryValue;
                    return true;
                }
            }

            value = default;
            return false;
        }

        private void InvokeCollectionChanged(CollectionChangedArgs<KeyValuePair<TKey, TValue?>> args)
        {
            OnCollectionChanged?.Invoke(args);
            if (!IsCollectionChangedNull())
            {
                InvokeCollectionChangedBase(args.ToNotifyCollectionChangedEventArgs());
            }
        }

        /// <inheritdoc />
        protected override void OnPreStart()
        {
            ClearSubscribers();

            if (!isReadOnly && clearOnStart)
            {
                dictionary.Clear();
                keys.Clear();
                values.Clear();
                Count = 0;
            }
        }

        /// <summary>
        ///     Warns if there are any left-over subscribers to the events.
        /// </summary>
        /// <remarks>This will only be called in the Unity editor and builds with the DEBUG flag.</remarks>
        protected override void WarnIfLeftOverSubscribers()
        {
            base.WarnIfLeftOverSubscribers();
            EventHelper.WarnIfLeftOverSubscribers(OnCollectionChanged, nameof(OnCollectionChanged), this);
        }

        /// <summary>
        ///     Warns if there are any left-over objects in the dictionary.
        /// </summary>
        /// <remarks>This will only be called in the Unity editor and builds with the DEBUG flag.</remarks>
        [Conditional("DEBUG")]
        protected void WarnIfLeftOverObjects()
        {
            if (!isReadOnly && clearOnStart && dictionary.Count > 0)
            {
                Debug.LogWarning($"There are left over objects in the scriptable dictionary {name}. You should clear the dictionary before leaving play mode.");
            }
        }

        /// <summary>
        ///     Removes any subscribers from the event.
        /// </summary>
        /// <param name="warnIfLeftOver">
        ///     If true, a warning will be printed in the console if there are any subscribers.
        ///     The warning will only be printed in the editor and debug builds.
        /// </param>
        public void ClearSubscribers(bool warnIfLeftOver = false)
        {
#if DEBUG
            if (warnIfLeftOver)
            {
                WarnIfLeftOverSubscribers();
            }
#endif

            OnCollectionChanged = null;
            ClearBaseSubscribers();
        }

        /// <inheritdoc />
        protected override void OnDisabled()
        {
            WarnIfLeftOverObjects();
            WarnIfLeftOverSubscribers();

            dictionary.TrimExcess();
        }

        /// <summary>
        ///     Adds the specified key and value to the <see cref="ScriptableDictionary{TKey, TValue}" />.
        /// </summary>
        /// <param name="key">The key of the element to add.</param>
        /// <param name="value">The value of the element to add.</param>
        /// <exception cref="ArgumentNullException"><paramref name="key" /> is <c>null</c>.</exception>
        /// <exception cref="ArgumentException">
        ///     An element with the same key already exists in the
        ///     <see cref="ScriptableDictionary{TKey,TValue}" />
        /// </exception>
        /// <exception cref="ArgumentException">
        ///     <paramref name="key" /> does not match <typeparamref name="TKey" /> or
        ///     <paramref name="value" /> does not match <typeparamref name="TValue" />
        /// </exception>
        /// <exception cref="System.Data.ReadOnlyException">If the object is read-only and the application is playing.</exception>
        void IDictionary.Add(object key, object? value)
        {
            Guard.ThrowIfNullAndNullsAreIllegal<TKey>(key, nameof(key));
            Guard.ThrowIfNullAndNullsAreIllegal<TValue>(value, nameof(value));

            try
            {
                TKey tempKey = (TKey) key;

                try
                {
                    AddInternal(tempKey, (TValue) value!);
                }
                catch (InvalidCastException)
                {
                    ThrowHelper.ThrowWrongExpectedValueType<TValue>(value);
                }
            }
            catch (InvalidCastException)
            {
                ThrowHelper.ThrowWrongExpectedValueType<TKey>(key);
            }
        }

        /// <summary>
        ///     Determines whether the <see cref="ScriptableDictionary{TKey,TValue}" /> contains an element with the specified key.
        /// </summary>
        /// <param name="key">The key to locate in the <see cref="ScriptableDictionary{TKey,TValue}" />.</param>
        /// <returns>
        ///     <c>true</c> if the key type is the same as <typeparamref name="TKey" /> and the
        ///     <see cref="ScriptableDictionary{TKey,TValue}" /> contains the key; otherwise, <c>false</c>.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="key" /> is <c>null</c>.</exception>
        bool IDictionary.Contains(object key)
        {
            return EqualityHelper.IsSameType(key, out TKey? newKey) && ContainsKey(newKey);
        }

        /// <summary>
        ///     Copies the elements of the <see cref="ScriptableDictionary{TKey,TValue}" /> to an <see cref="Array" />, starting at
        ///     the specified array index.
        /// </summary>
        /// <param name="array">The destination array.</param>
        /// <param name="index">The index at which copying beings.</param>
        void ICollection.CopyTo(Array array, int index)
        {
            Guard.IsNotNull(array, nameof(array));

            ((ICollection) dictionary).CopyTo(array, index);
        }

        /// <summary>
        ///     Returns an enumerator that iterates through the dictionary.
        /// </summary>
        /// <returns>A <see cref="Dictionary{TKey, TValue}.Enumerator" /> for the dictionary.</returns>
        IDictionaryEnumerator IDictionary.GetEnumerator()
        {
            return ((IDictionary) dictionary).GetEnumerator();
        }

        /// <summary>
        ///     Removes the value with the specified key from the dictionary.
        /// </summary>
        /// <param name="key">The key of the element to remove.</param>
        /// <exception cref="System.Data.ReadOnlyException">If the object is read-only and the application is playing.</exception>
        void IDictionary.Remove(object key)
        {
            if (EqualityHelper.IsSameType(key, out TKey? newKey))
            {
                RemoveInternal(newKey, out _);
            }
        }

        /// <summary>
        ///     Adds the specified key and value to the <see cref="ScriptableDictionary{TKey, TValue}" />.
        /// </summary>
        /// <param name="key">The key of the element to add.</param>
        /// <param name="value">The value of the element to add. The value can be <c>null</c> for reference types.</param>
        /// <exception cref="ArgumentNullException"><paramref name="key" /> is <c>null</c>.</exception>
        /// <exception cref="ArgumentException">
        ///     An element with the same key already exists in the
        ///     <see cref="ScriptableDictionary{TKey,TValue}" />
        /// </exception>
        /// <exception cref="System.Data.ReadOnlyException">If the object is read-only and the application is playing.</exception>
        public void Add(TKey key, TValue? value)
        {
            AddInternal(key, value);
        }

        /// <summary>
        ///     Adds a key/value pair to the <see cref="ScriptableDictionary{TKey, TValue}" />.
        /// </summary>
        /// <param name="keyValuePair">The key/value pair to add.</param>
        /// <exception cref="ArgumentNullException">The key of <paramref name="keyValuePair" /> is <c>null</c>.</exception>
        /// <exception cref="ArgumentException">
        ///     An element with the same key already exists in the
        ///     <see cref="ScriptableDictionary{TKey,TValue}" />
        /// </exception>
        /// <exception cref="System.Data.ReadOnlyException">If the object is read-only and the application is playing.</exception>
        void ICollection<KeyValuePair<TKey, TValue?>>.Add(KeyValuePair<TKey, TValue?> keyValuePair)
        {
            AddInternal(keyValuePair.Key, keyValuePair.Value);
        }

        /// <inheritdoc cref="ScriptableDictionary.Clear" />
        public sealed override void Clear()
        {
            Guard.IsNotReadOnly(this, name);

            if (Count == 0)
            {
                return;
            }

            using (CollectionScope<KeyValuePair<TKey, TValue?>> scope = new CollectionScope<KeyValuePair<TKey, TValue?>>(dictionary))
            {
                dictionary.Clear();

                keys.Clear();
                values.Clear();

                Count = 0;

                InvokeCollectionChanged(CollectionChangedArgs<KeyValuePair<TKey, TValue?>>.Clear(scope.Span, -1, -1));

                AddStackTrace();
            }
        }

        /// <summary>
        ///     Determines whether the <see cref="ScriptableDictionary{TKey,TValue}" /> contains the specified key.
        /// </summary>
        /// <param name="key">The key to locate in the <see cref="ScriptableDictionary{TKey,TValue}" />.</param>
        /// <returns>
        ///     <c>true</c> if the <see cref="ScriptableDictionary{TKey,TValue}" /> contains an element with the specified
        ///     key; otherwise, <c>false</c>.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="key" /> is <c>null</c>.</exception>
        public bool ContainsKey(TKey key)
        {
            return dictionary.ContainsKey(key);
        }

        /// <summary>
        ///     Determines whether the <see cref="ScriptableDictionary{TKey,TValue}" /> contains a specific key and value.
        /// </summary>
        /// <param name="item">
        ///     The <see cref="KeyValuePair{TKey,TValue}" /> structure to locate in the
        ///     <see cref="ScriptableDictionary{TKey,TValue}" />
        /// </param>
        /// <returns><c>true</c> if the key and value both exist in the dictionary; otherwise, <c>false</c>.</returns>
        bool ICollection<KeyValuePair<TKey, TValue?>>.Contains(KeyValuePair<TKey, TValue?> item)
        {
            return dictionary.ContainsKey(item.Key) && dictionary.ContainsValue(item.Value);
        }

        /// <summary>
        ///     Copies the elements of the dictionary to an <see cref="Array" />, starting at a particular array index.
        /// </summary>
        /// <param name="array">The destination array.</param>
        /// <param name="arrayIndex">The index at which copying beings.</param>
        void ICollection<KeyValuePair<TKey, TValue?>>.CopyTo(KeyValuePair<TKey, TValue?>[] array, int arrayIndex)
        {
            Guard.IsNotNull(array, nameof(array));

            ((ICollection<KeyValuePair<TKey, TValue?>>) dictionary).CopyTo(array, arrayIndex);
        }

        /// <summary>
        ///     Returns an enumerator that iterates through the dictionary.
        /// </summary>
        /// <returns>A <see cref="Dictionary{TKey, TValue}.Enumerator" /> for the dictionary.</returns>
        IEnumerator<KeyValuePair<TKey, TValue?>> IEnumerable<KeyValuePair<TKey, TValue?>>.GetEnumerator()
        {
            return ((IEnumerable<KeyValuePair<TKey, TValue?>>) dictionary).GetEnumerator();
        }

        /// <summary>
        ///     Returns an enumerator that iterates through the dictionary.
        /// </summary>
        /// <returns>A <see cref="Dictionary{TKey, TValue}.Enumerator" /> for the dictionary.</returns>
        IEnumerator IEnumerable.GetEnumerator()
        {
            return ((IEnumerable) dictionary).GetEnumerator();
        }

        /// <summary>
        ///     Removes the value with the specified key from the <see cref="ScriptableDictionary{TKey,TValue}" />.
        /// </summary>
        /// <param name="key">The key of the element to remove.</param>
        /// <returns>
        ///     <c>true</c> if the element is successfully found and removed; otherwise, <c>false</c>.
        ///     This method returns <c>false</c> if the key is not found in the <see cref="ScriptableDictionary{TKey,TValue}" />.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="key" /> is <c>null</c>.</exception>
        /// <exception cref="System.Data.ReadOnlyException">If the object is read-only and the application is playing.</exception>
        public bool Remove(TKey key)
        {
            return RemoveInternal(key, out _);
        }

        /// <summary>
        ///     Removes a key/value pair from the dictionary.
        /// </summary>
        /// <param name="item">The key/value pair to remove.</param>
        /// <returns><c>true</c> if the key/value pair was found and removed; otherwise, <c>false</c>.</returns>
        /// <exception cref="System.Data.ReadOnlyException">If the object is read-only and the application is playing.</exception>
        bool ICollection<KeyValuePair<TKey, TValue?>>.Remove(KeyValuePair<TKey, TValue?> item)
        {
            if (dictionary.TryGetValue(item.Key, out TValue? value) && EqualityHelper.Equals(item.Value, value))
            {
                return RemoveInternal(item.Key, out _);
            }

            return false;
        }

        /// <summary>
        ///     Gets the value associated with the specified key.
        /// </summary>
        /// <param name="key">The key of the value to get.</param>
        /// <param name="value">
        ///     When this method returns, contains the value associated with the specified key, if the key is
        ///     found; otherwise, the default value for the type of the <paramref name="value" /> parameter. This parameter is
        ///     passed uninitialized.
        /// </param>
        /// <returns>
        ///     <c>true</c> if the <see cref="ScriptableDictionary{TKey,TValue}" /> contains an element with the specified
        ///     key; otherwise, <c>false</c>.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="key" /> is <c>null</c>.</exception>
        public bool TryGetValue(TKey key, out TValue? value)
        {
            return dictionary.TryGetValue(key, out value);
        }

        void ISerializationCallbackReceiver.OnBeforeSerialize()
        {
            // Does nothing.
        }

        /// <summary>
        ///     Called after Unity has deserialized this type.
        /// </summary>
        void ISerializationCallbackReceiver.OnAfterDeserialize()
        {
#if DEBUG
            // If the dictionary is invalid, stop here.
            if (!IsValid())
            {
                return;
            }
#endif

            // Update the dictionary with the serialized keys and values.
            dictionary.Clear();
            dictionary.EnsureCapacity(keys.Count);

            for (int i = 0; i < keys.Count; i++)
            {
                dictionary.Add(keys[i], values[i]);
            }

            Count = dictionary.Count;
        }

        #region Obsolete
#if UNITY_EDITOR // Don't include in builds.
        /// <summary>
        ///     Called when an item was added. Gives you the key and value of the newly added item.
        /// </summary>
        [Obsolete("Use 'OnCollectionChanged' instead. This will be removed in build.", true)]
#pragma warning disable CS0067 // Event is never used
        public event Action<TKey, TValue>? OnAdded;
        /// <summary>
        ///     Called when an item was set. Gives you the key, the old value, and the new value of the item.
        /// </summary>
        [Obsolete("Use 'OnCollectionChanged' instead. This will be removed in build.", true)]
        public event Action<TKey, TValue, TValue>? OnSet;
        /// <summary>
        ///     Called when an item was removed. Gives you the key and value of the removed item.
        /// </summary>
        [Obsolete("Use 'OnCollectionChanged' instead. This will be removed in build.", true)]
        public event Action<TKey, TValue>? OnRemoved;
        /// <summary>
        ///     Called when the dictionary is cleared.
        /// </summary>
        [Obsolete("Use 'OnCollectionChanged' instead. This will be removed in build.", true)]
        public event Action? OnCleared;
        /// <summary>
        ///     Called when the dictionary is changed in any way.
        /// </summary>
        [Obsolete("Use 'OnCollectionChanged' instead. This will be removed in build.", true)]
        public event Action<DictionaryChangeType>? OnChanged;
#pragma warning restore CS0067 // Event is never used
#endif // UNITY_EDITOR
        #endregion
    }
}