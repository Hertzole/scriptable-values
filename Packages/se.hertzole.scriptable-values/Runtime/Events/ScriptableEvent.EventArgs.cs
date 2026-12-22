using System.ComponentModel;
using Unity.Scripting.LifecycleManagement;

namespace Hertzole.ScriptableValues
{
    partial class ScriptableEvent
    {
        [NoAutoStaticsCleanup]
        public static readonly PropertyChangedEventArgs previousArgsChanged = new PropertyChangedEventArgs(nameof(ScriptableEvent<object>.PreviousArgs));
        [NoAutoStaticsCleanup]
        public static readonly PropertyChangingEventArgs previousArgsChanging = new PropertyChangingEventArgs(nameof(ScriptableEvent<object>.PreviousArgs));
    }
}