using System.ComponentModel;
using Unity.Scripting.LifecycleManagement;

namespace Hertzole.ScriptableValues
{
    partial class ScriptableValue
    {
        [NoAutoStaticsCleanup]
        public static readonly PropertyChangingEventArgs isReadOnlyChangingArgs = new PropertyChangingEventArgs(nameof(IsReadOnly));
        [NoAutoStaticsCleanup]
        public static readonly PropertyChangedEventArgs isReadOnlyChangedArgs = new PropertyChangedEventArgs(nameof(IsReadOnly));

        [NoAutoStaticsCleanup]
        public static readonly PropertyChangingEventArgs resetValueOnStartChangingArgs = new PropertyChangingEventArgs(nameof(ResetValueOnStart));
        [NoAutoStaticsCleanup]
        public static readonly PropertyChangedEventArgs resetValueOnStartChangedArgs = new PropertyChangedEventArgs(nameof(ResetValueOnStart));

        [NoAutoStaticsCleanup]
        public static readonly PropertyChangingEventArgs setEqualityCheckChangingArgs = new PropertyChangingEventArgs(nameof(SetEqualityCheck));
        [NoAutoStaticsCleanup]
        public static readonly PropertyChangedEventArgs setEqualityCheckChangedArgs = new PropertyChangedEventArgs(nameof(SetEqualityCheck));

        [NoAutoStaticsCleanup]
        public static readonly PropertyChangingEventArgs valueChangingArgs = new PropertyChangingEventArgs(nameof(ScriptableValue<object>.Value));
        [NoAutoStaticsCleanup]
        public static readonly PropertyChangedEventArgs valueChangedArgs = new PropertyChangedEventArgs(nameof(ScriptableValue<object>.Value));

        [NoAutoStaticsCleanup]
        public static readonly PropertyChangingEventArgs previousValueChangingArgs =
            new PropertyChangingEventArgs(nameof(ScriptableValue<object>.PreviousValue));
        [NoAutoStaticsCleanup]
        public static readonly PropertyChangedEventArgs previousValueChangedArgs = new PropertyChangedEventArgs(nameof(ScriptableValue<object>.PreviousValue));

        [NoAutoStaticsCleanup]
        public static readonly PropertyChangingEventArgs defaultValueChangingArgs = new PropertyChangingEventArgs(nameof(ScriptableValue<object>.DefaultValue));
        [NoAutoStaticsCleanup]
        public static readonly PropertyChangedEventArgs defaultValueChangedArgs = new PropertyChangedEventArgs(nameof(ScriptableValue<object>.DefaultValue));
    }
}