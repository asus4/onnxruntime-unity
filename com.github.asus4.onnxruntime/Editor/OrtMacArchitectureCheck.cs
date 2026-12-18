// UserBuildSettings needs the macOS build target
#if UNITY_STANDALONE_OSX
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.OSXStandalone;
using UnityEngine;

namespace Microsoft.ML.OnnxRuntime.Editor
{
    /// <summary>
    /// Warns when a macOS build includes Intel
    /// </summary>
    public sealed class OrtMacArchitectureCheck : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform == BuildTarget.StandaloneOSX
                && UserBuildSettings.architecture != OSArchitecture.ARM64)
            {
                Debug.LogWarning("ONNX Runtime supports only Apple silicon on macOS. Set Architecture to Apple silicon.");
            }
        }
    }
}
#endif // UNITY_STANDALONE_OSX
