#nullable enable

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using Hertzole.ScriptableValues.Helpers;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Assertions;
#if SCRIPTABLE_VALUES_PROPERTIES
using Unity.Properties;
#endif

namespace Hertzole.ScriptableValues
{
    /// <summary>
    ///     Base class for all <see cref="ScriptablePool{T}" />.
    /// </summary>
    /// <remarks>You should probably inherit from <see cref="ScriptablePool{T}" /> instead.</remarks>
#if UNITY_EDITOR
    [HelpURL(Documentation.SCRIPTABLE_POOL_URL)]
#endif
    public abstract class ScriptablePool : RuntimeScriptableObject
    {
        [NoAutoStaticsCleanup]
        public static readonly PropertyChangedEventArgs countAllChangedEventArgs = new PropertyChangedEventArgs(nameof(CountAll));
        [NoAutoStaticsCleanup]
        public static readonly PropertyChangedEventArgs countActiveChangedEventArgs = new PropertyChangedEventArgs(nameof(CountActive));
        [NoAutoStaticsCleanup]
        public static readonly PropertyChangedEventArgs countInactiveChangedEventArgs = new PropertyChangedEventArgs(nameof(CountInactive));
        [NoAutoStaticsCleanup]
        public static readonly PropertyChangingEventArgs countAllChangingEventArgs = new PropertyChangingEventArgs(nameof(CountAll));

        [NoAutoStaticsCleanup]
        public static readonly PropertyChangingEventArgs countActiveChangingEventArgs = new PropertyChangingEventArgs(nameof(CountActive));

        [NoAutoStaticsCleanup]
        public static readonly PropertyChangingEventArgs countInactiveChangingEventArgs = new PropertyChangingEventArgs(nameof(CountInactive));

        /// <summary>
        ///     How many total objects that the pool is keeping track of.
        /// </summary>
#if SCRIPTABLE_VALUES_PROPERTIES
#if SCRIPTABLE_VALUES_PROPERTIES_SUPPORTS_READONLY
        [CreateProperty(ReadOnly = true)]
#else
        [CreateProperty]
#endif // SCRIPTABLE_VALUES_PROPERTIES_SUPPORTS_READONLY
#endif // SCRIPTABLE_VALUES_PROPERTIES
        public abstract int CountAll { get; protected set; }

        /// <summary>
        ///     How many objects that are currently active.
        /// </summary>
#if SCRIPTABLE_VALUES_PROPERTIES
#if SCRIPTABLE_VALUES_PROPERTIES_SUPPORTS_READONLY
        [CreateProperty(ReadOnly = true)]
#else
        [CreateProperty]
#endif // SCRIPTABLE_VALUES_PROPERTIES_SUPPORTS_READONLY
#endif // SCRIPTABLE_VALUES_PROPERTIES
        public abstract int CountActive { get; protected set; }

        /// <summary>
        ///     How many objects that are currently inactive.
        /// </summary>
#if SCRIPTABLE_VALUES_PROPERTIES
#if SCRIPTABLE_VALUES_PROPERTIES_SUPPORTS_READONLY
        [CreateProperty(ReadOnly = true)]
#else
        [CreateProperty]
#endif // SCRIPTABLE_VALUES_PROPERTIES_SUPPORTS_READONLY
#endif // SCRIPTABLE_VALUES_PROPERTIES
        public abstract int CountInactive { get; protected set; }
    }

    /// <summary>
    ///     A <see cref="UnityEngine.ScriptableObject" /> that holds a pool of values.
    /// </summary>
    /// <typeparam name="T">The type of to pool. Must be a class.</typeparam>
    public abstract partial class ScriptablePool<T> : ScriptablePool, IPoolCallbacks<T> where T : class
    {
        private int countAll;
        private int countActive;
        private int countInactive;
        internal readonly List<T> activeObjects = new List<T>();
        internal readonly Stack<T> pool = new Stack<T>();

        /// <inheritdoc />
        public sealed override int CountAll
        {
            get { return countAll; }
            protected set
            {
                Assert.AreEqual(activeObjects.Count + pool.Count, value,
                    $"CountAll should be equal to the sum of active and inactive objects but was {value} instead.");

                SetField(ref countAll, value, countAllChangingEventArgs, countAllChangedEventArgs);
            }
        }

        /// <inheritdoc />
        public sealed override int CountActive
        {
            get { return countActive; }
            protected set
            {
                Assert.AreEqual(activeObjects.Count, value, $"CountActive should be equal to the number of active objects but was {value} instead.");
                SetField(ref countActive, value, countActiveChangingEventArgs, countActiveChangedEventArgs);
            }
        }

        /// <inheritdoc />
        public sealed override int CountInactive
        {
            get { return countInactive; }
            protected set
            {
                Assert.AreEqual(pool.Count, value, $"CountInactive should be equal to the number of inactive objects but was {value} instead.");
                SetField(ref countInactive, value, countInactiveChangingEventArgs, countInactiveChangedEventArgs);
            }
        }

#if UNITY_EDITOR
        internal const int ORDER = ScriptableList<object>.ORDER + 50;
#endif

        public event PoolChangedArgs<T>? OnPoolChanged;

        /// <summary>
        ///     Gets an object from the pool.
        /// </summary>
        /// <returns>The newly acquired object from the pool.</returns>
        public T Get()
        {
            T? item = null;
            // Objects may be destroyed when switching scenes, so we need to check if they are null.
            // If the returned object is null, just keep going until we find one that isn't.
            // If it's still null, we'll create a new one.
            while (EqualityHelper.IsNull(item))
            {
                if (pool.Count > 0)
                {
                    item = pool.Pop();
                }
                else
                {
                    item = CreateObject();
                    OnPoolChanged?.Invoke(PoolAction.CreatedObject, item);
                }
            }

            Assert.IsNotNull(item);

            activeObjects.Add(item);

            OnPoolChanged?.Invoke(PoolAction.RentedObject, item);
            OnGetInternal(item);

            UpdateCounts();

            AddStackTrace();

            return item;
        }

        /// <summary>
        ///     Returns an object to the pool.
        /// </summary>
        /// <param name="item">The item to return.</param>
        public void Release(T item)
        {
            Guard.IsNotNull(item, nameof(item));

            activeObjects.Remove(item);

            OnReturnInternal(item);
            OnPoolChanged?.Invoke(PoolAction.ReleasedObject, item);

            pool.Push(item);

            UpdateCounts();

            AddStackTrace();
        }

        /// <summary>
        ///     Clears the pool. All objects, both active and inactive, will be destroyed.
        /// </summary>
        public void Clear()
        {
            // Destroy all active objects.
            // Go in reverse order so that we don't mess up the list.
            for (int i = activeObjects.Count - 1; i >= 0; i--)
            {
                T item = activeObjects[i];

                DestroyObjectInternal(item);
                activeObjects.RemoveAt(i);
            }

            // Destroy all inactive objects.
            while (pool.TryPop(out T? item))
            {
                DestroyObjectInternal(item);
            }

            UpdateCounts();

            // Make sure that the pool is empty.
            Assert.AreEqual(0, CountAll, $"CountAll should be 0 after clearing the pool but was {CountAll}.");

            AddStackTrace();
        }

        private void UpdateCounts()
        {
            CountAll = activeObjects.Count + pool.Count;
            CountActive = activeObjects.Count;
            CountInactive = pool.Count;
        }

        /// <summary>
        ///     Internal method for getting objects.
        /// </summary>
        /// <param name="item">The object that was just received from the pool.</param>
        internal virtual void OnGetInternal(T item)
        {
            // If the item implements IPoolable, call OnUnpooled.
            if (item is IPoolable poolable)
            {
                poolable.OnUnpooled();
            }

            // Call the OnGet method.
            OnGet(item);
        }

        internal virtual void OnReturnInternal(T item)
        {
            // If the item implements IPoolable, call OmPooled.
            if (item is IPoolable poolable)
            {
                poolable.OnPooled();
            }

            // Call the OnReturn method.
            OnReturn(item);
        }

        internal virtual void DestroyObjectInternal(T item)
        {
            OnPoolChanged?.Invoke(PoolAction.DestroyedObject, item);
            DestroyObject(item);
        }

        /// <summary>
        ///     Called when a new object needs to be created.
        /// </summary>
        /// <returns></returns>
        protected abstract T CreateObject();

        /// <summary>
        ///     Called when an object needs to be destroyed.
        /// </summary>
        /// <param name="item">The object to be destroyed.</param>
        protected abstract void DestroyObject(T item);

        /// <summary>
        ///     Called when an object is retrieved from the pool.
        /// </summary>
        /// <param name="item">The object that was retrieved from the pool.</param>
        protected virtual void OnGet(T item) { }

        /// <summary>
        ///     Called when an object is returned to the pool.
        /// </summary>
        /// <param name="item">The object that was returned to the pool.</param>
        protected virtual void OnReturn(T item) { }

        protected override void OnPreStart()
        {
            // Remove any subscribers that are left over from play mode.
            // Don't warn if there are any subscribers left over because we already do that in OnExitPlayMode.
            ClearSubscribers();
        }

        /// <inheritdoc />
        protected override void OnDisabled()
        {
            WarnIfLeftOverSubscribers();

            Clear();
        }

        /// <summary>
        ///     Warns if there are any left-over subscribers to the events.
        /// </summary>
        /// <remarks>This will only be called in the Unity editor and builds with the DEBUG flag.</remarks>
        protected override void WarnIfLeftOverSubscribers()
        {
            base.WarnIfLeftOverSubscribers();
            EventHelper.WarnIfLeftOverSubscribers(OnPoolChanged, nameof(OnPoolChanged), this);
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

            OnPoolChanged = null;
        }

        #region Obsolete
#if UNITY_EDITOR
        /// <summary>
        ///     Called when an object is created.
        /// </summary>
        [Obsolete("Use 'OnPoolChanged' instead. This will be removed in build.", true)]
#pragma warning disable CS0067 // Event is never used
        public event Action<T>? OnCreateObject;
        /// <summary>
        ///     Called when an object is destroyed.
        /// </summary>
        [Obsolete("Use 'OnPoolChanged' instead. This will be removed in build.", true)]
        public event Action<T>? OnDestroyObject;
        /// <summary>
        ///     Called when an object is retrieved.
        /// </summary>
        [Obsolete("Use 'OnPoolChanged' instead. This will be removed in build.", true)]
        public event Action<T>? OnGetObject;
        /// <summary>
        ///     Called when an object is put back into the pool.
        /// </summary>
        [Obsolete("Use 'OnPoolChanged' instead. This will be removed in build.", true)]
        public event Action<T>? OnReturnObject;
#pragma warning restore CS0067 // Event is never used

        [Obsolete("Use 'Release' instead. This will be removed in build.", true)]
        [ExcludeFromCodeCoverage]
        public void Return(T item)
        {
            throw new NotSupportedException("'Return' is obsolete. Use 'Release' instead.");
        }
#endif
        #endregion
    }
}