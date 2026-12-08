# StreetVR — 生成式 AI 街道改造 VR 评价工程

> 在线预览：<https://zzzzzzk99.github.io/streetvr/>（GitHub Pages 启用后生效）
> 网页展示页源码在 `docs/`，Unity 工程源码在 `Assets/`、`Packages/`、`ProjectSettings/`。

## 一、当前状态（2026-12-08）

| 项目 | 状态 |
|---|---|
| Unity 版本 | 6000.3.30f1（Personal 许可证，有效期至 2027-01-07） |
| 工程路径 | `C:\Users\赵可岩\ClawsGO\project-20261125-1\unity\StreetVR` |
| 渲染管线 | Built-in Render Pipeline（全景场景足够，后续可升 URP） |
| XR 插件 | OpenXR 1.16.1 + XR Management 4.6.1 + XR Interaction Toolkit 3.3.2 |
| 输入 | Input System 1.20.1，Active Input Handling = Both |
| Standalone XR | OpenXR loader 已启用，Single Pass Instanced，自动加载/运行已开启 |
| 控制器配置 | Valve Index、HTC Vive、Oculus Touch、Meta Quest Touch、KHR Simple |
| Android | PlayerSettings 已设（IL2CPP / ARM64 / min API 29 / Vulkan+GLES3），但 **Android Build Support 模块未安装**，Android OpenXR 设置尚未生成 |
| 测试场景 | `Assets/Scenes/Main.unity`，已通过自动校验 |
| 样例场景 | `Assets/Scenes/Sample.unity`，AI 现状/改造后对照，鼠标环视 |
| 场景预览 | `Assets/Preview/StreetVR_Preview.png`、`Sample_Before_View.png`、`Sample_After_View.png` |
| Windows 构建 | `unity/Build/StreetVR.exe`、`unity/Build_Sample/StreetVR_Sample.exe`，均构建成功 |
| PC VR 运行时 | **本机未检测到 SteamVR，也未设置 OpenXR ActiveRuntime** |

## 二、打开工程

1. 打开 Unity Hub → Add → 选择 `unity/StreetVR` 文件夹。
2. 用 6000.3.30f1 打开（工程版本已锁定）。
3. 打开 `Assets/Scenes/Main.unity`。
4. 点击 Play。没有头显时，Game 视图会显示全景球的固定视角；按键 1/2/3 切换视点。

## 三、场景结构

```
XR Origin
  Camera Offset            Y = 1.6 m
    Main Camera            TrackedPoseDriver, RotationOnly
Viewpoints
  VP01 / VP02 / VP03       间距 5 m，球心高度 1.6 m（与眼高一致）
    PanoramaSphere         半径 50 m，StreetVR/InsideSphere
Managers
  ViewpointManager
  KeyboardViewpointSwitch
  CsvLogger
UI
  World Space Canvas       占位提示文字
EventSystem
```

关键设置：

- `Main Camera` 的 `TrackedPoseDriver` 为 **Rotation Only**，保证全景视点固定，只允许转头。
- `XROrigin.RequestedTrackingOriginMode = Floor`，`CameraYOffset = 1.6`。
- 全景球使用自定义 shader `StreetVR/InsideSphere`（`Cull Front`、`ZWrite Off`），不需要翻转法线。
- 测试全景是程序生成的 2048×1024 等距柱状图：上半天空、下半地面、红色水平线、白色经线，用来检查朝向和接缝。

## 四、样例场景（无需头显）

打开 `Assets/Scenes/Sample.unity`，或直接运行 `Build_Sample/StreetVR_Sample.exe`。

- 按住鼠标左键拖动：环视曲面屏（水平 ±45°，垂直 ±22°）
- 按 `1`：现状
- 按 `2`：改造后

样片说明：

- 现状与改造后是同一机位、同一建筑体量与山体关系的两张 AI 概念图（2560×1440）。
- 场景把 16:9 图映射到 100° 曲面屏，用于快速看效果；**它不是最终 2:1 等距柱状全景**。
- 正式实验仍按 Main.unity 的 360 全景管线，每方案 3 个视点。

## 五、PC VR 测试（Valve Index / SteamVR）

当前机器缺少 SteamVR，需要先补齐：

1. 安装 Steam 与 SteamVR。
2. 打开 SteamVR → 设置 → 开发者 → **Set SteamVR as OpenXR Runtime**。
3. 连接 Valve Index，确认 SteamVR 能正常进入头显。
4. 在 Unity 中 Play，或直接运行 `unity/Build/StreetVR.exe`。

如果要确认系统 OpenXR 运行时，可查看注册表：

```
HKLM\SOFTWARE\Khronos\OpenXR\1\ActiveRuntime
```

值应指向 SteamVR 的 `steamxr_win64.json`。

## 六、换成你的 AI 全景图

> 当前 `Main.unity` 使用真实全景 `Assets/Textures/StreetPanorama_Real_4K.jpg`（4096×2048，2:1；本地工程保留 7680×3840 原图），材质为 `Assets/Materials/RealPanorama.mat`，三个 `PanoramaSphere` 的 Y 旋转统一为 90°（沿街纵深视角）。没有头显时，按住鼠标左键即可环视。
>
> 4K 版本用于仓库与网页展示；8K 原图留在本地 `StreetPanorama_Real_8K.png`。

1. 把等距柱状全景图（2:1）放到 `Assets/Textures/`。
2. 导入设置：
   - Max Size：8192（Quest/Pico 可降 6144）
   - Compression：ASTC 6×6（Android）或 BC7（PC）
   - sRGB：勾选
   - Wrap Mode：Repeat
3. 新建 Material，Shader 选 `StreetVR/InsideSphere`，贴入全景图。
4. 把 `VP01/02/03` 下 `PanoramaSphere` 的材质替换成新材质。
5. 每个方案一套视点，用 `ViewpointManager` 的列表管理。

如果全景上下颠倒，勾选材质的 `Flip V`；如果左右镜像，把球的 Y 轴旋转 180°。

## 七、下一步开发清单

- [ ] 问卷 UI：SD 量表、偏好排序、提交按钮（World Space Canvas + XR Ray Interactor）
- [ ] `ExperimentManager`：知情同意 → 练习 → 方案 A/B/C → 问卷 → SSQ → 结束
- [ ] 方案顺序拉丁方平衡
- [ ] `GazeLogger`：视线与全景球交点 → UV → AOI（建筑界面/铺装/绿化/家具/天空）
- [ ] 8K 全景按需加载（Addressables），避免 9–15 张全部常驻内存
- [ ] Android 模块与 Quest/Pico 打包（见第七节）
- [ ] 中文 TMP 字体图集（静态，预生成问卷用字）

## 八、Android 模块说明

本机 Unity 6000.3.30f1 是手动安装的，Unity Hub 提示：

> Module installation is only supported for editors installed with Unity Hub.

因此 Hub 无法直接给它装 Android 模块。两条可行路径：

1. **用 Hub 管理的 6000.6.12f1 安装 Android 模块**，然后把工程升级到 6000.6（约 3–6 GB）。
2. **用 Hub 重新安装 6000.3.30f1 + Android 模块**，保持版本不变（约 10 GB）。

如果近期只做 PC VR，可以先跳过；等确定 Quest/Pico 后再装。

## 九、复现命令

```bat
:: 创建工程
Unity.exe -batchmode -quit -createProject <path> -logFile create.log

:: 配置 XR + 生成场景
Unity.exe -batchmode -quit -projectPath <path> ^
  -executeMethod StreetVR.Editor.ProjectSetup.ConfigureAll -logFile scene.log

:: 校验场景
Unity.exe -batchmode -quit -projectPath <path> ^
  -executeMethod StreetVR.Editor.SceneValidator.Validate -logFile validate.log

:: 构建 Windows 播放器
Unity.exe -batchmode -quit -projectPath <path> ^
  -buildWindows64Player <path>\Build\StreetVR.exe -logFile build.log
```

## 十、已知限制

- 当前全景是程序生成的测试图，不是真实街道。
- UI 是英文占位文字，尚未接问卷。
- 未安装 SteamVR，无法在本机完成头显内验证。
- 未安装 Android Build Support，无法打 Quest/Pico APK。
- Built-in RP 已满足全景 + UI；如果后续要做真实三维场景或复杂后处理，再切 URP。
