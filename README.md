# TUFX 简体中文界面

TUFX（TexturesUnlimited Special Effects）的简体中文界面：设置窗口里的二十来种后期效果与全部参数名都翻了，**着色器与渲染逻辑一行未改**。

```text
上游：  KSPModStewards/TUFX 1.1.1.0
本仓库：QUNIXNG/TUFX（仅界面汉化）
生效：  游戏语言设为「简体中文」时自动启用
```

TUFX 是 KSP 的后期处理框架，不是「一套预设」——它把泛光、色彩分级（LUT）、景深、动态模糊、环境光遮蔽、抗锯齿、镜头畸变、暗角、胶片颗粒等等拆成可调参数，每个参数都能单独开关和调，配置按存档/场景保存成 cfg，所以玩家可以调出任意风格的画面。上游自带 `Default-KSC`、`Astronomer's Visual Pack` 等预设。

## 本仓库做了什么

| 内容 | 路径 |
|---|---|
| 中文词条 | `GameData/TUFX/Localization/zh-cn.cfg` |
| 英文词条（对照） | `GameData/TUFX/Localization/en-us.cfg` |
| 界面接入 | `Source/GUI/ConfigurationGUI.cs`、`Source/GUI/DebugGUI.cs` |

汉化范围：

- 设置窗口标题、「模式 / 参数 / 当前」三列状态标签
- **保存 / 重新载入 / 关闭**按钮
- 主相机与副相机的抗锯齿、HDR、TAA
- 环境光遮蔽、自动曝光、泛光、色差、色彩分级、景深、胶片颗粒、镜头畸变、动态模糊、散射、暗角等效果名与参数名
- 调试窗口 `TUFX-Debug` 里的天空盒、图层、渲染层提示

**有意保留英文的部分**：

- **配置档名称**，如 `Default-KSC`、`Astronomer's Visual Pack`——它们是 cfg 里的真实键名，改了配置就读不出来
- **贴图参数 ID**：`DirtTexture`、`SpectralLut`、`ExternalLut`、`LdrLut`、`Mask`
- 着色器属性与枚举值：`HDR`、`LUT`、`RGBA`、`MasterCurve`

## 安装

要求：

- Windows / DirectX 11
- 显卡支持 Shader Model 3.5 以上
- KSP 1.9.0 及以上（`.version` 里声明的最低版本 1.12.3、最高 1.12）
- **ModuleManager**

把发布包里的 `TUFX/` 放进 `GameData/`，即：

```
GameData/TUFX/TUFX.dll
GameData/TUFX/Localization/{en-us,zh-cn}.cfg
GameData/TUFX/Textures/...
```

与 **KS3P 冲突**——两者都接管后期处理，不能同时装。

## 用法

1. 进入飞行场景，按 `Ctrl+T` 打开设置窗口（或点工具栏图标）。
2. 左侧选效果，右侧调参数；勾选框控制是否启用。
3. 调好后「保存」，配置写进当前场景的 cfg；「重新载入」丢弃本次改动。

配置文件默认落在 `GameData/TUFX/Configs/`。想给不同画风分别存档，复制一份预设文件改个名即可——但**文件名就是配置档名**，改名后中文界面里显示的仍是新文件名（这是设计如此）。

## 从源码构建

- .NET SDK + `KSPBuildTools`（`0.0.4`）+ `Krafs.Publicizer`（`2.3.0`）
- 工程文件：`Source/TUFX.csproj`（引用 `TUFX.version.props`）
- 版本号与兼容范围写在 `GameData/TUFX/TUFX.version`

## 跟进上游

```bash
git remote add upstream https://github.com/KSPModStewards/TUFX.git
git fetch upstream
git merge upstream/main
```

冲突通常出现在 `Source/GUI/ConfigurationGUI.cs` 与 `Source/GUI/DebugGUI.cs` 两个文件——上游新增效果时，那两个文件里会有新参数，需要在 `zh-cn.cfg` 里补对应词条。

## 已知限制

- 只翻界面。日志、报错、`TUFX.version` 里的 URL 仍是英文。
- 上游新增效果或参数时，中文文件缺词条，界面回退显示英文键名。
- 内置预设的**内容**（各参数的数值）未改，只翻了名字。

## 版本

`v1.1.1-zh.1` —— 基于上游 1.1.1.0，增加简体中文界面并重写本 README。程序集版本未改动，游戏内显示的仍是上游版本号。

## 许可

上游仓库标注的许可是 `NOASSERTION`（未声明标准许可证）。代码与素材版权归 KSPModStewards 及原作者贡献者所有；本仓库只新增语言文件与界面接入代码，不改变上游条款。

上游：https://github.com/KSPModStewards/TUFX
