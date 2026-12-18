# onnxruntime-unity

ONNX Runtime packages for Unity, with native libraries from nuget.org.
Test them in [onnxruntime-unity-examples](https://github.com/asus4/onnxruntime-unity-examples).

## Layout

- `com.github.asus4.onnxruntime/`: core package. C# bindings in `Runtime/`, native libraries in `Plugins/`.
- `com.github.asus4.onnxruntime.unity/`: Unity utilities and the EditMode tests.
- `com.github.asus4.onnxruntime-extensions/`: ONNX Runtime Extensions.
- `com.github.asus4.onnxruntime-genai/`: ONNX Runtime GenAI.
- `com.github.asus4.onnxruntime.*-gpu/`: optional CUDA and TensorRT providers.
- `scripts/`: download, upgrade and release scripts.

## Native libraries

- Only their `.meta` files are committed. Get the libraries with `scripts/download-onnx*-libs.sh <version>`.
- The current versions are in `.github/workflows/publish-packages.yml`.

## C# sources

- `Runtime/` in the core and GenAI packages is upstream code with small Unity changes.
  Mark each change `// Modified for Unity` and keep it small, so the next upgrade can merge.
- Don't add static lifecycle attributes to these two packages. The `.globalconfig` file next to each `.asmdef`
  turns off Unity's warnings about static fields.
- Unity compiles C# 9. Don't use newer syntax.

## Upgrade and release

- Follow [UPGRADE.md](UPGRADE.md).
- Keep the versions in all `package.json` files the same.
- The package READMEs are copies of the root README. `scripts/sign-upm.sh` copies it on release.
