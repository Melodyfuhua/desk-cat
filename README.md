# Desk Cat · 桌面猫

一只会陪你敲键盘、按鼠标，还会为了争夺键盘位炸毛的 Windows 桌面猫。

**当前版本：v0.2.0** · [完整更新日志](CHANGELOG.md)

本次更新：整体缩至初版的 **80%**；闲置 **60 秒**后，先打哈欠，再自然趴下睡觉，显示 `zzz`，操作键鼠后平顺醒来。

支持 **暹罗猫、蓝猫、狸花猫**。透明悬浮在桌面上，眼睛跟随鼠标；你打字，它也打字；你点击，它也用爪子按鼠标。

![三种猫咪：暹罗猫、蓝猫和狸花猫](docs/images/breeds.png)

[下载 Windows 版本](https://github.com/Melodyfuhua/desk-cat/releases/latest) · [报告问题](https://github.com/Melodyfuhua/desk-cat/issues)

## 功能

| 功能 | 效果 |
| --- | --- |
| 眼睛跟随 | 瞳孔跟随鼠标指针移动，带呼吸和眨眼动画 |
| 同步打字 | 在其他普通应用中按键，猫爪同步敲键盘，弹出字母或按键名称 |
| 同步点击 | 左、右、中键分别弹出“左键”“右键”“中键”，猫爪同时按鼠标 |
| 气泡淡出 | 按键气泡向上飘动，并在约 2 秒内渐变消失 |
| 三种猫咪 | 暹罗猫的深色面罩、蓝猫的灰蓝毛色、狸花猫的额头与脸颊条纹 |
| 地盘交接 | 新猫从显示器边缘跑来，对峙后赶走原猫，再坐到键盘前 |
| 猫咪音效 | 对峙低吼、扑击哈气、逃跑惊叫，支持静音 |
| 桌面悬浮 | 透明背景、可拖动位置、可切换置顶，支持暂停与退出 |
| 小巧尺寸 | 默认尺寸为最初原型的 80%，猫咪、键鼠、按钮与切换动画等比缩放 |
| 闲置睡觉 | 连续 60 秒没有键鼠活动后，先打哈欠，再慢慢趴下入睡，飘出 zzz |

## 下载与运行

1. 打开 [Releases](https://github.com/Melodyfuhua/desk-cat/releases/latest)，下载 `DeskCat-windows.zip`。
2. 解压到本地文件夹。
3. 双击 `DeskCat.exe`，猫咪会出现在主显示器工作区右下角。

请把 `DeskCat.exe` 与 `DeskCat.exe.config` 放在同一目录。普通使用不需要 Python、Node.js、.NET SDK，也不需要联网。

### 系统要求

- Windows 10 / Windows 11 桌面环境。
- .NET Framework 4.8；现代 Windows 通常已经具备兼容运行时。
- 音效使用系统音频输出；听不到时可检查系统音量与右键菜单中的“猫咪音效”。

这是当前的早期原型，发布程序尚未做代码签名。

## 操作说明

| 操作 | 行为 |
| --- | --- |
| 移动鼠标 | 猫咪眼睛跟随指针 |
| 在其他软件中打字 | 猫咪同步敲键盘并显示按键气泡 |
| 单击鼠标左 / 右 / 中键 | 猫咪按鼠标，显示对应文字 |
| 按住鼠标按键 | 猫爪保持按下状态 |
| 按住猫咪拖动 | 调整悬浮位置 |
| 双击猫咪 | 暂停 / 恢复键鼠同步 |
| 点击下方品种按钮 | 播放交接动画并切换猫咪 |
| 右键猫咪 | 打开设置与退出菜单 |

右键菜单提供：**暂停同步 / 恢复同步、始终置顶、猫咪音效、回到右下角、退出桌面猫**。

同一登录会话中只会启动一个实例；再次双击 exe 不会重复生成猫咪。当前设置与位置不跨启动保存。

### 闲置与睡觉

连续 60 秒没有键鼠活动后，猫咪会先停下动作、眯眼打哈欠，再放低身体与脑袋、收好前爪、把尾巴卷在身旁。整个入睡动作约 3.3 秒，最后保持头靠前爪的横身趴睡姿态，伴随缓慢呼吸与浮动的 `z / z / Z`。

移动鼠标、点击、滚轮或按键都会唤醒猫咪，醒来约 0.55 秒内平顺地恢复工作姿态；打哈欠和趴下过程中也可以打断。切换品种期间不会入睡，按住鼠标按键时也不会自动睡觉。睡眠动作在暂停键鼠同步时仍可播放。

睡姿为矢量卡通设计，参考了 [Cats Protection 对猫咪趴卧、收爪与蜷睡姿态的介绍](https://www.cats.org.uk/cats-blog/what-do-cat-sleeping-positions-mean)。

![v0.2.0 自然趴睡与 zzz 效果](docs/images/sleep.png)

## 切换猫咪：争夺键盘位

切换不是直接换毛色，而是一段约 **6.25 秒** 的交接动画：

1. 新猫从当前显示器较近的边缘跑过来。
2. 原猫让开一点，两只猫站起来面对彼此。
3. 两只猫炸毛、颤抖，对峙时发出带颤音的低吼。
4. 新猫突然扑上前，伴随一声哈气。
5. 原猫惊跳、叫出声，向另一侧逃走。
6. 新猫走到原位坐下，接手键盘和鼠标。

![暹罗猫与蓝猫站起炸毛对峙](docs/images/standoff.png)

键盘和鼠标始终留在原位。交接动画使用独立透明窗口，鼠标可以穿透到其他软件；交接期间暂停猫咪的键鼠动作并暂时禁用品种按钮，结束后恢复。点击已经选中的品种不会重复播放。

音效为本项目生成的卡通合成猫叫，已嵌入 exe，无需附带音频文件。右键取消勾选“猫咪音效”即可静音，退出或关闭动画也会停止播放。

## 隐私与输入说明

- 程序使用 Windows 键盘和鼠标钩子，把按键事件直接转换为动画。
- 不保存键盘记录，不上传输入，不发送网络请求。
- 按键气泡只短暂保留在内存中；程序不会读取输入框中的完整文本、剪贴板或输入法候选内容。
- **密码框中的物理按键也可能显示为桌面气泡**。需要隐藏输入时，请先双击猫咪暂停同步，或退出程序。
- 音效完全在本地播放。
- 若出现未处理的界面异常，程序可能在 exe 所在目录写入 `startup-error.txt`，用于排查启动问题。

## 从源码构建

### 构建条件

使用 Windows 64 位系统、PowerShell，以及 .NET Framework 自带的 C# 编译器和 WPF 程序集。当前脚本默认使用：

```text
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe
```

默认构建不需要 NuGet、额外安装 SDK 或生成音频资源。

### 构建步骤

```powershell
git clone https://github.com/Melodyfuhua/desk-cat.git
cd desk-cat
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

输出位于：

```text
dist/
  DeskCat.exe
  DeskCat.exe.config
```

运行：

```powershell
Start-Process .\dist\DeskCat.exe
```

重建前请退出正在运行的同路径 exe，避免文件被占用。也可以指定另外的输出目录：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -OutputDirectory .\build\release
```

### 验证内嵌音效

```powershell
$check = Start-Process -FilePath .\dist\DeskCat.exe -ArgumentList '--check-audio' -Wait -PassThru
$check.ExitCode
```

退出码 `0` 表示音效资源可加载且触发顺序检查通过。此模式不播放音频，也不监听键鼠；它不验证实际扬声器是否有声音。

### 导出动画关键帧

```powershell
Start-Process -FilePath .\dist\DeskCat.exe -ArgumentList '--preview-switch' -Wait
```

会在 `dist/preview/` 输出三组品种交接的 24 张 PNG 关键帧。该模式使用与实际动画相同的绘制代码，不安装键鼠钩子，便于检查外观。

### 重新生成音效（可选）

源码仓库已经包含 WAV 资源，只有修改音效时才需要执行此步骤。要求 Python 3 和 NumPy：

```powershell
python -m pip install numpy
python .\tools\make_sounds.py
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

生成的音频位于 `assets/sounds/`：

| 文件 | 内容 |
| --- | --- |
| `confront.wav` | 对峙低吼 |
| `hiss.wav` | 扑击哈气 |
| `scared.wav` | 逃跑惊叫 |
| `audition.wav` | 三段效果的连续试听 |

构建时只嵌入前三个音效文件。

## 项目结构

```text
desk-cat/
  AssemblyInfo.cs         程序与文件版本信息
  DeskCat.cs              主窗口、猫咪矢量绘制、键鼠监听与交互
  CatTransition.cs        交接动画、透明动画窗口与关键帧导出
  CatAudio.cs             内嵌音频加载、按时间触发与静音控制
  CatRest.cs              闲置、哈欠、趴下、睡眠与唤醒状态及验证
  DeskCat.exe.config      .NET Framework 运行配置
  build.ps1               Windows 构建脚本
  assets/sounds/          合成猫叫 WAV 资源
  tools/make_sounds.py     音效生成脚本
  docs/images/            README 效果图
  .github/workflows/      Windows 自动构建与产物上传
```

猫咪使用 WPF 矢量绘制，无外部图片渲染服务。键鼠监听通过 Win32 API 实现，音效通过 `System.Media.SoundPlayer` 播放。

`DeskCat.exe --check-rest` 可验证 60 秒阈值、哈欠、趴下、睡眠、平滑唤醒、动作打断及切猫期间的睡眠抑制；该模式不监听键鼠。`DeskCat.exe --preview-rest` 会在 exe 同目录的 `rest-preview/` 下导出三种猫咪的 24 张入睡关键帧。

## 已知限制

- 目前仅支持 Windows，没有 macOS / Linux 版本。
- 中文输入法显示的是物理按键字母，而不是最终上屏的汉字。
- 字符映射以标准美式键盘为基础；部分键盘布局、特殊键、组合键和输入法行为尚未完整适配。
- Windows 安全桌面和部分管理员应用中的输入可能无法同步。
- 多显示器的交接窗口会选择猫咪所在的显示器，但混合 DPI、贴近屏幕边缘等场景仍需进一步验证。
- 位置、当前品种、静音及置顶设置暂不持久化。
- 当前猫叫为合成效果；猫咪仍为矢量原型，动作、声音与表情可以继续打磨。

## 反馈

欢迎通过 [Issues](https://github.com/Melodyfuhua/desk-cat/issues) 提交问题或建议。报告问题时请提供 Windows 版本、屏幕缩放比例、猫咪品种、复现步骤，以及是否涉及管理员程序或多显示器。

请不要把密码、私人输入内容或其他敏感信息放进问题描述或截图。

## 许可证

项目暂未指定开源许可证。如需再分发、修改后发布或用于其他项目，请先联系作者。
