// Modified for Unity
using System;

namespace Unity.Scripting.LifecycleManagement
{
    // Stand-in for the static lifecycle attribute that Unity 6.5 added. This assembly has no engine
    // references, so it can't use Unity's own attribute. Unity's analyzer matches the attribute by name.
    // AutoStaticsCleanup is left out: its generated cleanup code needs UnityEngine.
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Event, AllowMultiple = true)]
    internal sealed class NoAutoStaticsCleanupAttribute : Attribute { }
}
