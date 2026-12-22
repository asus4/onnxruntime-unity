using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using NUnit.Framework;

namespace Microsoft.ML.OnnxRuntime.Unity.Tests
{
    public class NativeCallbackTest
    {
        // IL2CPP needs [MonoPInvokeCallback] on native callbacks. The upstream sources don't have it.
        [Test]
        public void NativeCallbacksHaveMonoPInvokeCallback()
        {
            var callbacks = FindNativeCallbacks(typeof(OrtEnv).Assembly);
            Assert.IsNotEmpty(callbacks);
            var missing = callbacks
                .Where(m => m.GetCustomAttributes().All(a => a.GetType().Name != "MonoPInvokeCallbackAttribute"))
                .Select(m => $"{m.DeclaringType}.{m.Name}");
            Assert.IsEmpty(missing, "Add [MonoPInvokeCallback] to these methods");
        }

        // Finds static methods that take an IntPtr first and are used as a delegate.
        // Skips generic delegates, because native code can't call them.
        static HashSet<MethodBase> FindNativeCallbacks(Assembly assembly)
        {
            const BindingFlags ALL = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic
                | BindingFlags.Static | BindingFlags.Instance;
            var callbacks = new HashSet<MethodBase>();
            foreach (Type type in assembly.GetTypes())
            {
                foreach (MethodBase method in type.GetMethods(ALL).Concat<MethodBase>(type.GetConstructors(ALL)))
                {
                    byte[] il = method.GetMethodBody()?.GetILAsByteArray() ?? Array.Empty<byte>();
                    MethodBase Resolve(int offset) => method.Module.ResolveMethod(BitConverter.ToInt32(il, offset),
                        type.IsGenericType ? type.GetGenericArguments() : null,
                        method.IsGenericMethod ? method.GetGenericArguments() : null);
                    // A new delegate is: ldftn <method>, newobj <constructor>
                    for (int i = 0; i + 10 < il.Length; i++)
                    {
                        if (il[i] != 0xFE || il[i + 1] != 0x06 || il[i + 6] != OpCodes.Newobj.Value)
                        {
                            continue;
                        }
                        MethodBase target = Resolve(i + 2);
                        if (target.IsStatic
                            && target.GetParameters().FirstOrDefault()?.ParameterType == typeof(IntPtr)
                            && !Resolve(i + 7).DeclaringType.IsGenericType)
                        {
                            callbacks.Add(target);
                        }
                    }
                }
            }
            return callbacks;
        }
    }
}
