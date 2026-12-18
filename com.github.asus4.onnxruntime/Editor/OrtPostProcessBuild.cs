using System.IO;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

#if UNITY_IOS
using UnityEditor.iOS.Xcode;
using UnityEditor.iOS.Xcode.Extensions;
#endif // UNITY_IOS

namespace Microsoft.ML.OnnxRuntime.Editor
{
    /// <summary>
    /// Custom post-process build for ONNX Runtime
    /// </summary>
    public sealed class OrtPostProcessBuild : IPostprocessBuildWithReport
    {
        const string PACKAGE_PATH = "Packages/com.github.asus4.onnxruntime";
        const string FRAMEWORK_SRC = "Plugins/iOS~/onnxruntime.xcframework";
        const string FRAMEWORK_DST = "Libraries/onnxruntime.xcframework";

        public int callbackOrder => 0;

        public void OnPostprocessBuild(BuildReport report)
        {
            switch (report.summary.platform)
            {
                case BuildTarget.iOS:
                    CopyOrtXCFramework(report,
                    PACKAGE_PATH,
                    FRAMEWORK_SRC,
                    FRAMEWORK_DST);
                    break;
            }
        }

        /// <summary>
        /// A common method that copies and sets options for ONNX Runtime XCFramework in iOS
        /// </summary>
        /// <param name="report">A build report</param>
        /// <param name="packagePath">A package path starting from "Packages/com.domain.package"</param>
        /// <param name="frameworkSrcPath">A source XCFramework path</param>
        /// <param name="frameworkDstPath">A destination XCFramework path</param>
        public static void CopyOrtXCFramework(
            BuildReport report,
            string packagePath,
            string frameworkSrcPath,
            string frameworkDstPath)
        {
#if UNITY_IOS
            string pbxProjectPath = PBXProject.GetPBXProjectPath(report.summary.outputPath);
            PBXProject pbxProject = new();
            pbxProject.ReadFromFile(pbxProjectPath);

            // Copy XCFramework to the Xcode project folder
            string frameworkSrcAbsPath = Path.Combine(packagePath, frameworkSrcPath);
            string frameworkDstAbsPath = Path.Combine(report.summary.outputPath, frameworkDstPath);
            CopyDirectory(frameworkSrcAbsPath, frameworkDstAbsPath);

            // Then add to Xcode project
            string frameworkGuid = pbxProject.AddFile(frameworkDstAbsPath, frameworkDstPath, PBXSourceTree.Source);
            string unityTargetGuid = pbxProject.GetUnityFrameworkTargetGuid();
            string targetBuildPhaseGuid = pbxProject.AddFrameworksBuildPhase(unityTargetGuid);
            pbxProject.AddFileToBuildSection(unityTargetGuid, targetBuildPhaseGuid, frameworkGuid);

            // ONNX Runtime >= 1.29.0 references Network.framework
            const string NETWORK_FRAMEWORK = "Network.framework";
            if (!pbxProject.ContainsFramework(unityTargetGuid, NETWORK_FRAMEWORK))
            {
                pbxProject.AddFrameworkToProject(unityTargetGuid, NETWORK_FRAMEWORK, false);
            }
            // ONNX Runtime >= 1.31.0 references zlib and SQLite
            AddSystemLibrary(pbxProject, unityTargetGuid, "libz.tbd");
            AddSystemLibrary(pbxProject, unityTargetGuid, "libsqlite3.tbd");

#if ORT_GENAI_ENABLED
            // NOTE: Required only when GenAI package is installed
            // GenAI loads the dynamic library in runtime. need to embed in the main target
            string mainTargetGuid = pbxProject.GetUnityMainTargetGuid();
            pbxProject.AddFileToEmbedFrameworks(mainTargetGuid, frameworkGuid);
#endif // ORT_GENAI_ENABLED

            pbxProject.WriteToFile(pbxProjectPath);
#endif // UNITY_IOS
        }

#if UNITY_IOS
        // AddFrameworkToProject can't add files from usr/lib
        static void AddSystemLibrary(PBXProject pbxProject, string targetGuid, string library)
        {
            string projectPath = "Frameworks/" + library;
            string fileGuid = pbxProject.FindFileGuidByProjectPath(projectPath)
                ?? pbxProject.AddFile("usr/lib/" + library, projectPath, PBXSourceTree.Sdk);
            pbxProject.AddFileToBuild(targetGuid, fileGuid);
        }
#endif // UNITY_IOS

        static void CopyDirectory(string source, string dest)
        {
            if (Directory.Exists(dest) && !FileUtil.DeleteFileOrDirectory(dest))
            {
                throw new IOException($"Failed to delete directory '{dest}'.");
            }
            FileUtil.CopyFileOrDirectoryFollowSymlinks(source, dest);
        }
    }
}
