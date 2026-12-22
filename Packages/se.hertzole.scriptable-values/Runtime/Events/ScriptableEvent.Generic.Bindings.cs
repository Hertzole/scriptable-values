#if SCRIPTABLE_VALUES_RUNTIME_BINDING && SCRIPTABLE_VALUES_UITOOLKIT
#nullable enable

using System.Collections.Generic;

namespace Hertzole.ScriptableValues
{
    partial class ScriptableEvent<T>
    {
        /// <inheritdoc />
        protected override long GetViewHashCode()
        {
            unchecked
            {
                long hash = 17;
                hash = hash * 23 + base.GetViewHashCode();
                hash = hash * 23 + (PreviousArgs == null ? 0 : EqualityComparer<T?>.Default.GetHashCode(PreviousArgs));
                return hash;
            }
        }
    }
}
#endif