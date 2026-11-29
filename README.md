# 奶蛙文件删除器 · Naiwa File Deleter

一只蹲在桌面右下角的奶蛙。点它一下，它会问你「这个文件真的要让我一口吃掉吗？」——
你点了「吃掉！」，它就张嘴把文件吞下去，**吧唧吧唧**嚼两下，打个饱嗝 **哇哈哈** 大笑，然后原地旋转着 **嗖** 一声飞出屏幕。

文件不是粉碎，是丢进 **回收站**，反悔了还能捞回来。

![cover](screenshots/cover.png)

![preview](screenshots/preview.gif)

## 下载

不想编译的话，去 [Releases](https://github.com/wang125394/naiwa-file-deleter/releases) 拿打包好的 zip，
解压后双击 `奶蛙文件删除器.exe` 就能用。想改代码就往下看「自己编译」。

## 玩法

1. 双击 `奶蛙文件删除器.exe`，奶蛙出现在屏幕右下角。
2. **点它一下** → 弹出选文件窗口 → 挑一个文件。
3. 它张嘴问你 → 点「吃掉！」。
4. 看它吞下、咀嚼、大笑、飞出屏幕，程序自动退出。

其他操作：

| 操作 | 效果 |
| --- | --- |
| 点奶蛙 | 选文件 → 确认 → 吃掉 |
| 把文件**拖到**奶蛙身上 | 直接进入确认 |
| 按住拖动 | 把它挪到任意位置 |
| 右键点它 | 关掉（不吃任何东西） |
| `奶蛙文件删除器.exe "C:\某个文件"` | 命令行 / 拖到图标上启动，直接确认 |

## 特性

- **逐像素透明**：`UpdateLayeredWindow` 做的分层窗口，不是色键抠图，边缘干净、没有黑边或锯齿，透明区域点击直接穿透到桌面。
- **真·回收站删除**：调用 `SHFileOperation` + `FOF_ALLOWUNDO`，和你在资源管理器里按 Delete 一样，可以还原。
- **零依赖**：C# 编译成单个 exe（约 1.5 MB），不需要 Python / .NET SDK / 运行时安装包，Win10 / Win11 自带 .NET Framework 直接跑。
- **四帧 3D 手绘表情**：待机、张嘴、鼓腮咀嚼、大笑，全部保留同一套光照与材质。
- **音效**：吧唧声、吞咽声、笑声都是程序合成的小 wav，内置在 exe 里。

## 表情帧

四帧都是同一只奶蛙：待机 → 张嘴 → 鼓腮 → 大笑，靠逐帧切换做出口型和「吧唧吧唧」的咀嚼节奏。

| 待机 | 张嘴 |
| --- | --- |
| <img src="assets/idle.png" width="220"> | <img src="assets/mouth.png" width="220"> |

| 鼓腮咀嚼 | 吃完大笑 |
| --- | --- |
| <img src="assets/chew.png" width="220"> | <img src="assets/laugh.png" width="220"> |

## 自己编译

Windows 10/11 自带 .NET Framework 4 的 `csc.exe`，不需要装 Visual Studio：

```bat
build.bat
```

或者手动一行：

```bat
%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /out:dist\naiwa.exe ^
  /win32icon:naiwa.ico /r:System.Windows.Forms.dll /r:System.Drawing.dll ^
  /resource:assets\idle.png,idle.png /resource:assets\mouth.png,mouth.png ^
  /resource:assets\chew.png,chew.png /resource:assets\laugh.png,laugh.png ^
  /resource:assets\baji.wav,baji.wav /resource:assets\gulp.wav,gulp.wav ^
  /resource:assets\laugh.wav,laugh.wav src\naiwa_pet.cs
```

## 素材是怎么来的

- `tools/process.py`：把四张生成图统一抠图、按同一基线对齐、缩放到 512×512 的 RGBA 精灵图。
- `tools/gen_sounds.py`：用正弦 + 噪声包络合成吧唧 / 吞咽 / 笑声三个 wav。
- `tools/make_ico.py`：从待机帧生成多尺寸 `.ico`。

## 结构

```
src\naiwa_pet.cs      主程序（单文件，WinForms + Win32 分层窗口）
assets\              四帧精灵图 + 三个音效（编译时嵌入 exe）
tools\               素材生成脚本（抠图 / 合成音效 / 生成图标 / 合成展示图）
screenshots\         cover.png、preview.gif
naiwa.ico            程序图标
build.bat            一键编译
```

## 注意

- 文件进回收站，不是永久删除。
- 没有权限 / 文件被占用时会提示「咬不动它…」，不会硬删。
- 只在 Windows 上运行（依赖 Win32 分层窗口与 Shell API）。

## License

MIT © 2026 wang125394

奶蛙的四帧形象、音效均已包含在本仓库内，可自由使用与修改。
