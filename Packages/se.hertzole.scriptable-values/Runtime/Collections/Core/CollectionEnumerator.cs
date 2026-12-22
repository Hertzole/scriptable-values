#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using Hertzole.ScriptableValues.Helpers;
using Unity.Scripting.LifecycleManagement;
using UnityEngine.Pool;

namespace Hertzole.ScriptableValues
{
    internal static partial class CollectionEnumeratorPool
    {
        [NoAutoStaticsCleanup]
        internal static readonly Dictionary<Type, ObjectPool<object>> enumeratorPool = new Dictionary<Type, ObjectPool<object>>();

#if UNITY_6000_5_OR_NEWER
        [OnCodeDeinitializing]
#endif
        private static void OnCodeDeinitializing()
        {
            foreach (ObjectPool<object> pool in enumeratorPool.Values)
            {
                pool.Dispose();
            }

            enumeratorPool.Clear();
        }

        public static CollectionEnumerator<T> Get<T>()
        {
            if (!enumeratorPool.TryGetValue(typeof(T), out ObjectPool<object>? pool))
            {
                pool = new ObjectPool<object>(static () => new CollectionEnumerator<T>());
                enumeratorPool.Add(typeof(T), pool);
            }

            return (CollectionEnumerator<T>) pool.Get();
        }

        public static void Release<T>(CollectionEnumerator<T> enumerator)
        {
            enumeratorPool[typeof(T)].Release(enumerator);
        }
    }

    /// <summary>
    ///     Internal reusable collection enumerator for collections.
    /// </summary>
    /// <typeparam name="T">The type of hte items in the collection.</typeparam>
    internal sealed class CollectionEnumerator<T> : ICollection<T>, IDisposable
    {
        private T[]? currentArray;

        public int Count { get; private set; }
        public bool IsReadOnly
        {
            get { return true; }
        }

        public void SetArray(T[] newArray, int newCount)
        {
            currentArray = newArray;
            Count = newCount;
        }

        public void Dispose()
        {
            currentArray = null;
            Count = 0;
            CollectionEnumeratorPool.Release(this);
        }

        public IEnumerator<T> GetEnumerator()
        {
            if (currentArray == null || Count == 0)
            {
                yield break;
            }

            for (int i = 0; i < Count; i++)
            {
                yield return currentArray[i];
            }
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        public void Add(T item)
        {
            throw new NotSupportedException();
        }

        public void Clear()
        {
            throw new NotSupportedException();
        }

        public bool Contains(T item)
        {
            throw new NotSupportedException();
        }

        public void CopyTo(T[] array, int arrayIndex)
        {
            Guard.IsNotNull(currentArray, nameof(currentArray));

            Array.Copy(currentArray, 0, array, arrayIndex, Count);
        }

        public bool Remove(T item)
        {
            throw new NotSupportedException();
        }
    }
}