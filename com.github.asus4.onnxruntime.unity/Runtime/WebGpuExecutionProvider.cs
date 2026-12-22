using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Microsoft.ML.OnnxRuntime.Unity
{
    /// <summary>
    /// WebGPU Execution Provider for Windows
    /// https://onnxruntime.ai/docs/execution-providers/WebGPU-ExecutionProvider.html
    /// </summary>
    // OrtEnv keeps the library registered after Play mode
    [NoAutoStaticsCleanup]
    public static class WebGpuExecutionProvider
    {
        public const string EpName = "WebGpuExecutionProvider";

        const string RegistrationName = "webgpu_ep_registration";
        const string CorePackagePath = "Packages/com.github.asus4.onnxruntime";
        const string LibraryFileName = "onnxruntime_providers_webgpu.dll";

        public static readonly IReadOnlyDictionary<string, string> DefaultOptions = new Dictionary<string, string>()
        {
            { "powerPreference", "high-performance" },
        };

        public static bool IsSupported => Application.platform switch
        {
            RuntimePlatform.WindowsEditor => true,
            RuntimePlatform.WindowsPlayer => true,
            RuntimePlatform.WindowsServer => true,
            _ => false,
        };

        // A new OrtEnv needs the library registered again
        static OrtEnv registeredEnv;

        /// <summary>
        /// Add WebGPU to the session options
        /// </summary>
        /// <param name="options">Session options</param>
        /// <param name="epOptions">DefaultOptions if null</param>
        /// <param name="device">The best GPU if null</param>
        public static void Append(SessionOptions options, IReadOnlyDictionary<string, string> epOptions = null, OrtEpDevice device = null)
        {
            ThrowIfNotSupported();
            var env = OrtEnv.Instance();
            // WebGPU accepts only one device per session
            device ??= SelectDevice(GetDevices(env));
            Debug.Log($"WebGPU device: {Describe(device)}");
            options.AppendExecutionProvider(env, new[] { device }, epOptions ?? DefaultOptions);
        }

        /// <summary>
        /// Get the WebGPU devices. Registers the library on first use.
        /// </summary>
        public static IReadOnlyList<OrtEpDevice> GetDevices(OrtEnv env)
        {
            ThrowIfNotSupported();

            var devices = FindDevices(env);
            if (devices.Count == 0 && !ReferenceEquals(registeredEnv, env))
            {
                Register(env);
                devices = FindDevices(env);
                Debug.Log($"WebGPU devices: {string.Join(", ", devices.Select(Describe))}");
            }
            if (devices.Count == 0)
            {
                throw new NotSupportedException("No WebGPU device found. A Direct3D 12 GPU is required.");
            }
            return devices;
        }

        static void ThrowIfNotSupported()
        {
            if (!IsSupported)
            {
                throw new NotSupportedException($"WebGPU is not supported on {Application.platform}.");
            }
            if (IsDeveloperModeOn())
            {
                ThrowIfD3D12CoreIsMissing(ResolveLibraryPath());
            }
        }

        // In Developer Mode, the native library crashes without this file. Its license doesn't let us include it.
        internal static void ThrowIfD3D12CoreIsMissing(string libraryPath)
        {
            string path = Path.Combine(Path.GetDirectoryName(libraryPath), "D3D12", "D3D12Core.dll");
            if (!File.Exists(path))
            {
                throw new NotSupportedException(
                    $"WebGPU doesn't work in Windows Developer Mode. Turn it off, or add this file (see README.md): {path}");
            }
        }

        // Same check as the native library
        // https://github.com/google/dawn/blob/v20261013.193955/src/dawn/common/SystemUtils.cpp
        static bool IsDeveloperModeOn()
        {
            string[] keys =
            {
                @"SOFTWARE\Policies\Microsoft\Windows\AppModelUnlock",
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\AppModelUnlock",
            };
            foreach (string key in keys)
            {
                uint size = sizeof(uint);
                if (RegGetValueW(HKEY_LOCAL_MACHINE, key, "AllowDevelopmentWithoutDevLicense",
                    RRF_RT_REG_DWORD, IntPtr.Zero, out uint value, ref size) == 0)
                {
                    return value != 0;
                }
            }
            return false;
        }

        static readonly IntPtr HKEY_LOCAL_MACHINE = new IntPtr(unchecked((int)0x80000002));
        const uint RRF_RT_REG_DWORD = 0x10;

        // .NET Standard has no registry API
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern int RegGetValueW(IntPtr key, string subKey, string valueName, uint flags,
            IntPtr type, out uint data, ref uint dataSize);

        static void Register(OrtEnv env)
        {
            string path = ResolveLibraryPath();
            Debug.Log($"Registering WebGPU execution provider: {path}");
            try
            {
                env.RegisterExecutionProviderLibrary(RegistrationName, path);
            }
            catch (OnnxRuntimeException e) when (e.Message.Contains("already"))
            {
                // Registered before a domain reload
            }
            registeredEnv = env;
        }

        /// <summary>
        /// Select the best GPU
        /// </summary>
        public static OrtEpDevice SelectDevice(IReadOnlyList<OrtEpDevice> devices)
        {
            if (devices == null || devices.Count == 0)
            {
                throw new ArgumentException("No WebGPU device", nameof(devices));
            }
            return devices
                .Select(device => (device, meta: device.HardwareDevice.Metadata.Entries))
                .OrderBy(x => GetLong(x.meta, "DxgiHighPerformanceIndex", long.MaxValue))
                .ThenBy(x => GetLong(x.meta, "Discrete", 0) == 1 ? 0 : 1)
                .ThenByDescending(x => GetLong(x.meta, "DxgiVideoMemory", 0))
                .First()
                .device;
        }

        static IReadOnlyList<OrtEpDevice> FindDevices(OrtEnv env)
        {
            var all = env.GetEpDevices().Where(d => d.EpName == EpName).ToList();
            var gpus = all.Where(d => d.HardwareDevice.Type == OrtHardwareDeviceType.GPU).ToList();
            return gpus.Count > 0 ? gpus : all;
        }

        static long GetLong(IReadOnlyDictionary<string, string> meta, string key, long fallback)
        {
            if (!meta.TryGetValue(key, out string value))
            {
                return fallback;
            }
            // "12010 MB" -> 12010
            int end = 0;
            while (end < value.Length && char.IsDigit(value[end]))
            {
                end++;
            }
            return end > 0 && long.TryParse(value.Substring(0, end), out long result) ? result : fallback;
        }

        static string Describe(OrtEpDevice device)
        {
            var hw = device.HardwareDevice;
            string name = hw.Metadata.Entries.TryGetValue("Description", out string description) ? description : hw.Vendor;
            return $"{name} ({hw.Type}, vendor:0x{hw.VendorId:X4} device:0x{hw.DeviceId:X4})";
        }

        // Windows finds dxcompiler.dll in the same folder only if the path is absolute
        internal static string ResolveLibraryPath()
        {
            string arch = RuntimeInformation.ProcessArchitecture switch
            {
                Architecture.X64 => "x64",
                Architecture.Arm64 => "arm64",
                _ => throw new NotSupportedException($"WebGPU is not supported on {RuntimeInformation.ProcessArchitecture}."),
            };

#if UNITY_EDITOR
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(CorePackagePath);
            if (package != null)
            {
                string path = Path.Combine(package.resolvedPath, "Plugins", "Windows", arch, LibraryFileName);
                if (File.Exists(path))
                {
                    return Path.GetFullPath(path);
                }
            }
#else
            // <App>_Data/Plugins/<arch>/
            string pluginsDir = Path.Combine(Application.dataPath, "Plugins");
            string[] candidates =
            {
                Path.Combine(pluginsDir, arch == "x64" ? "x86_64" : "ARM64"),
                Path.Combine(pluginsDir, "x86_64"),
                Path.Combine(pluginsDir, "ARM64"),
                Path.Combine(pluginsDir, "arm64"),
                pluginsDir,
            };
            foreach (string dir in candidates)
            {
                string path = Path.Combine(dir, LibraryFileName);
                if (File.Exists(path))
                {
                    return Path.GetFullPath(path);
                }
            }
#endif
            Debug.LogWarning($"{LibraryFileName} not found. Using the default DLL search path.");
            return LibraryFileName;
        }
    }
}
