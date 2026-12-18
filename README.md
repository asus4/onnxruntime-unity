# ONNX Runtime Plugin for Unity

[![upm](https://img.shields.io/npm/v/com.github.asus4.onnxruntime?label=upm)](https://www.npmjs.com/package/com.github.asus4.onnxruntime) [![Ask DeepWiki](https://deepwiki.com/badge.svg)](https://deepwiki.com/asus4/onnxruntime-unity)

Pre-built ONNX Runtime libraries for Unity.

## [See Examples](https://github.com/asus4/onnxruntime-unity-examples)

[https://github.com/asus4/onnxruntime-unity-examples](https://github.com/asus4/onnxruntime-unity-examples)

**Yolox-Nano**  

<https://github.com/asus4/onnxruntime-unity-examples/assets/357497/96ed9913-41b7-401d-a634-f0e2de4fc3c7>

**NanoSAM**  

<https://github.com/asus4/onnxruntime-unity-examples/assets/357497/5e2b8712-87cc-4a3a-82b7-f217087a0ed1>

**Yolo11 Seg**  

<https://github.com/user-attachments/assets/93c3dccd-569c-4a93-826b-0c9b5b60ebe9>

**Supertonic TTS**  

<https://github.com/user-attachments/assets/0f8d6465-2835-475c-b90d-c08f5befd5dd>

**Motionblicks**

<https://github.com/user-attachments/assets/1822e1fa-7ea2-49ba-bdb3-886c9d71457e>

## Tested environment

- Unity: 6000.7.0f1
- ONNX Runtime: [1.32.0](https://github.com/microsoft/onnxruntime/releases/tag/v1.32.0)
- ONNX Runtime Extensions: [0.14.0](https://github.com/microsoft/onnxruntime-extensions/releases/tag/v0.14.0)
- ONNX Runtime GenAI: [0.20.0](https://github.com/microsoft/onnxruntime-genai/releases/tag/v0.20.0)

### Execution Providers & Extensions

#### [Execution Providers](https://onnxruntime.ai/docs/execution-providers/)

Execution Providers are hardware acceleration libraries for each platform. See [official docs](https://onnxruntime.ai/docs/execution-providers/) for more details.

| Platform | CPU | CoreML | NNAPI | WebGPU | CUDA | TensorRT | XNNPACK |
| --- | --- | --- | --- | --- | --- | --- | --- |
| macOS | :white_check_mark: | :white_check_mark: | | | | | |
| iOS | :white_check_mark: | :white_check_mark: | | | | | :construction: |
| Android | :white_check_mark: | | :white_check_mark: | | | | :construction: |
| Windows | :white_check_mark: | | | :white_check_mark: | :construction: | :construction: | |
| Linux | :white_check_mark: | | | | :construction: | :construction: | |

> [!NOTE]
> Windows GPU uses the [WebGPU EP](https://onnxruntime.ai/docs/execution-providers/WebGPU-ExecutionProvider.html) (Direct3D 12) bundled in the core package; DirectML is no longer published by Microsoft.
> CUDA / TensorRT need the optional `win-x64-gpu` / `linux-x64-gpu` package and CUDA 13, cuDNN 9, TensorRT installed. They work in Player builds only.

> [!NOTE]
> macOS needs Apple silicon. ONNX Runtime 1.24 and later have no Intel macOS library,
> so set **Architecture** to **Apple silicon** in the macOS build settings.

##### WebGPU and Windows Developer Mode

WebGPU doesn't work while Windows Developer Mode is on, because it needs a file that we can't redistribute.
Turn Developer Mode off, or add the file yourself:

1. Download the [WebGPU NuGet package](https://www.nuget.org/packages/Microsoft.ML.OnnxRuntime.EP.WebGpu/0.6.0). It is a zip file.
2. Copy `D3D12Core.dll` from `runtimes/win-x64/native/D3D12` (or `win-arm64`) to the path in the error message.

#### [ONNX Runtime Extensions](https://github.com/microsoft/onnxruntime-extensions)

ONNX Runtime Extensions are a set of pre/post-processing.

| Platform | Extensions |
| --- | --- |
| macOS | :construction: |
| iOS | :construction: |
| Android | :construction: |
| Windows | :construction: |
| Linux | :construction: |

:white_check_mark: : Supported in Unity Core library  
:construction: : Experimental Preview

## How to Install

Pre-built libraries are available on [NPM](https://www.npmjs.com/package/com.github.asus4.onnxruntime). Add the following `scopedRegistries` and `dependencies` in `Packages/manifest.json`.

```json
  "scopedRegistries": [
    {
      "name": "NPM",
      "url": "https://registry.npmjs.com",
      "scopes": [
        "com.github.asus4"
      ]
    }
  ]
  "dependencies": {
    "com.github.asus4.onnxruntime": "0.5.0",
    "com.github.asus4.onnxruntime.unity": "0.5.0",
    "com.github.asus4.onnxruntime-extensions": "0.5.0",
    ... other dependencies
  }
```

> [!NOTE]
> By default, Unity 6.7 and later only allow packages from Unity, the Asset Store and your own organizations.
> To install these packages, open **Project Settings > Package Manager**, turn on **Advanced**, and select **Valid Signatures**.
> See [package security settings](https://docs.unity.com/en-us/engine/6000.7/manual/packages-list/upm-signature-lp/upm-pkg-sec-settings).
>
> ![The Advanced checkbox in the Package Manager settings](https://github.com/user-attachments/assets/5d4c2d9b-d94c-4ec6-9ff8-3e8b8b6e7480)

### Linux GPU package

Since 0.5.0, `com.github.asus4.onnxruntime.linux-x64-gpu` is too large for NPM. Install it from a file:

1. Download `com.github.asus4.onnxruntime.linux-x64-gpu-<version>.tgz` from the [release page](https://github.com/asus4/onnxruntime-unity/releases). Use the same version as the core package.
2. Open the Package Manager, click **+**, and select [Install package from tarball](https://docs.unity.com/en-us/engine/6000.7/manual/packages-list/managing-packages-window/upm-ui-actions/upm-ui-tarball).

### What is included in each package

- `com.github.asus4.onnxruntime` : Core library
  - CPU provider for all platforms
  - GPU provider for iOS / macOS (CoreML), Android (NNAPI) and Windows (WebGPU)
- `com.github.asus4.onnxruntime.unity` : (Optional) Utilities for Unity
- `com.github.asus4.onnxruntime.win-x64-gpu` : (Optional) CUDA / TensorRT provider for Windows x64
- `com.github.asus4.onnxruntime.linux-x64-gpu` : (Optional) CUDA / TensorRT provider for Linux x64. [Not on NPM](#linux-gpu-package)
- `com.github.asus4.onnxruntime-extensions` : (Optional) ONNX Runtime Extensions

## License

Each package is licensed under the MIT License - see the LICENSE file under the package folder for details.
