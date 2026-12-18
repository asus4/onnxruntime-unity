// Added for Unity
using System;

namespace Microsoft.ML.OnnxRuntime
{
    // IL2CPP needs this on native callbacks. It finds the attribute by name, so UnityEngine isn't needed.
    [AttributeUsage(AttributeTargets.Method)]
    internal sealed class MonoPInvokeCallbackAttribute : Attribute
    {
        public MonoPInvokeCallbackAttribute(Type type) { }
    }
}
