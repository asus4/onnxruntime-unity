// Modified for Unity
#if !UNITY_6000_5_OR_NEWER
using System;

namespace Unity.Scripting.LifecycleManagement
{
    // Stand-ins for the static lifecycle attributes that Unity 6.5 added, so the same source
    // compiles on older Unity. They have no effect there.

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Event, AllowMultiple = true)]
    internal sealed class AutoStaticsCleanupAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Event, AllowMultiple = true)]
    internal sealed class NoAutoStaticsCleanupAttribute : Attribute { }
}
#endif // !UNITY_6000_5_OR_NEWER
