# Upgrading ONNX Runtime

Run one script, review the diff, test in Unity, then release.

```bash
./scripts/upgrade-onnxruntime.sh --check   # show the current and latest versions
./scripts/upgrade-onnxruntime.sh           # upgrade to the latest versions
```

## 1. Pick the versions

`--check` shows the current and the latest version of each library on nuget.org.

Read the release notes first, mainly the "Announcements & Compatibility" part:
[ONNX Runtime](https://github.com/microsoft/onnxruntime/releases),
[Extensions](https://github.com/microsoft/onnxruntime-extensions/releases),
[GenAI](https://github.com/microsoft/onnxruntime-genai/releases).

Use versions that match:

- GenAI needs the ONNX Runtime version it was built with. The script warns when they differ.
- Each ONNX Runtime release names its WebGPU EP version.

To pin a version, set it before the command:

```bash
ORT_VERSION=1.31.1 ORT_GENAI_VERSION=0.19.0 ./scripts/upgrade-onnxruntime.sh
```

## 2. Upgrade

The script does three things:

1. Downloads the native libraries from nuget.org.
2. Merges the upstream C# changes into `Runtime/`. Our Unity changes stay.
3. Updates the version numbers in the workflow, the scripts and the READMEs.

If it reports a conflict, search the file for `<<<<<<<` and fix it by hand.

If it stops with an error, the version numbers have not changed. Undo the changes, fix the cause, and run it again.

## 3. Review

Read `git diff` and look for:

- C# syntax that Unity can't compile, such as `return [];`.
- Native files added to or removed from the NuGet packages. Update the `download-onnx-*.sh` scripts.
- New C# methods that native code calls. Each one needs `[MonoPInvokeCallback]`, or it throws in IL2CPP players.
  `NativeCallbackTest` in the EditMode tests finds the ones without it.
- New iOS system libraries. Xcode fails to link without them. Add them in `OrtPostProcessBuild.cs`.

## 4. Bump the package version

Change `version` and the dependency on `com.github.asus4.onnxruntime` in every `package.json`.
Change the versions in the README install example too.

## 5. Test

Use [onnxruntime-unity-examples](https://github.com/asus4/onnxruntime-unity-examples) next to this folder.

1. Run `./switch-local-package.sh local`.
2. Restart the Editor. It keeps the old native libraries loaded.
3. Check that the Console has no errors or warnings.
4. Run the EditMode tests.
5. Play the `UnitTestAdd` scene and a few vision samples.
6. Build `UnitTestAdd` as a development player and read its log.
   Build for macOS (CoreCLR and IL2CPP), iOS and Android.
7. Run `./scripts/check-package-size.sh`. npm documents no size limit, so the script uses an estimate of about 189 MB.
   A warning for the Linux GPU package is expected.

You can't test the Windows and Linux libraries on a Mac.

## 6. Release

1. Merge the pull request.
2. Run `./scripts/sign-upm.sh` with `UPM_ORG_ID` set. It creates a draft GitHub release with all packages.
3. Check the draft, then run `./scripts/release-npm.sh`. If it stops, fix the error and run it again.
   It tries the Linux GPU package last, because npm may reject it as too large.
4. Publish the draft.
5. If npm accepted the Linux GPU package, remove the notes from `README.md` that say it isn't on NPM.
   If not, users download it from the GitHub release.
