<div align="center">

# 拾词 · TinyLex

**Windows 任务栏里的离线单词本**

平时只留一个英文单词。移上鼠标看中文和例句，移开继续做事。

### [⬇ 下载一键安装版](https://github.com/MaxEnergy666/TinyLex/releases/latest/download/TinyLex-Setup.exe)

[下载免安装版](https://github.com/MaxEnergy666/TinyLex/releases/latest/download/TinyLex.exe)　·　[全部版本](https://github.com/MaxEnergy666/TinyLex/releases)　·　[反馈问题](https://github.com/MaxEnergy666/TinyLex/issues)

![操作演示。任务栏显示单词，悬停出现释义，左键换词，按下滚轮收藏，按 F8 隐藏和恢复。](docs/demo.gif)

</div>

## 安装

1. 下载 [**TinyLex-Setup.exe**](https://github.com/MaxEnergy666/TinyLex/releases/latest/download/TinyLex-Setup.exe)，双击打开。
2. 按需勾选「登录 Windows 时自动启动拾词」和「在桌面创建快捷方式」。直接点 **安装并启动** 即可，两项都可以不选。
3. 看主屏任务栏右侧，找到第一个英文单词。把鼠标移上去，试试查看释义。

安装只对当前 Windows 用户生效，无需管理员权限。四本词库已打包，装好就能离线使用。

**想先试试？** 直接运行 [TinyLex.exe](https://github.com/MaxEnergy666/TinyLex/releases/latest/download/TinyLex.exe)。免安装版和安装版共用本机进度，切换版本前请先右键单词，选择「退出拾词」。

> 需要 Windows 10 或更高版本及 .NET Framework 4.8。已在 Windows 10 经典横向任务栏实测。任务栏空间不足或系统不支持嵌入时，单词会浮在右下角。尚未在 Windows 11 上实机验证。

## 常用操作

| 想做什么 | 怎么操作 |
| --- | --- |
| 看词性、中文和英文例句 | 鼠标移到单词上，停留期间暂停换词 |
| 换下一个词 | 左键单击，或向下滚动滚轮 |
| 回看上一个词 | 向上滚动滚轮 |
| 收藏或取消收藏 | 按下鼠标滚轮，也可用右键菜单 |
| 隐藏或恢复 | 按 **F8**，部分笔记本需按 **Fn + F8** |
| 调速度 | 右键 → 换词，默认每 45 秒，也可以选手动 |
| 调字号、占用宽度、卡片大小和透明度 | 右键 → 显示设置，预览后点「保存」 |
| 改位置或快捷键 | 右键 → 位置和快捷键 |

<details>
<summary><b>查看「显示设置」界面</b></summary>

<p align="center"><img src="docs/display.png" width="455" alt="显示设置窗口，可预览并调整单词字号、占用宽度、卡片大小和透明度。"></p>

</details>

## 换词库和复习

右键单词 → **词库**，选择想学的一本。每本独立记录进度，切回来会接着上次的位置。

| 英语四级 CET-4 | 英语六级 CET-6 | 雅思 IELTS | 英语专八 TEM-8 |
| :---: | :---: | :---: | :---: |
| 4,543 条 | 3,991 条 | 5,274 条 | 12,410 条 |

- **复习生词**　按下滚轮收藏，之后在「词库 → 生词本」中集中复习。
- **导入自己的词表**　在「词库 → 导入本地词表」里选择 TXT、TSV 或简单 CSV。[查看示例词表](docs/示例词表.txt)。推荐用 UTF-8 文本，每行一个词，用 Tab 隔开英文、中文和可选的例句。

内置学习资料整理自 [KyleBing / english-vocabulary](https://github.com/KyleBing/english-vocabulary)。各词库单独去重，包含少量短语，词库之间有重合。词表供复习参考，来源、修订说明和 BSD 3-Clause 许可见 [词库说明](vocabulary/VOCAB-NOTICE.txt)。

## 常见问题

**启动了，找不到单词？** 先看主屏右下角。按 F8 可以切换显示，重新打开拾词也能恢复隐藏的单词。程序只运行一个实例，隐藏时暂停计时。

**怎么更新或卸载？** 右键单词 →「退出拾词」，再运行新版安装包。卸载时在 Windows 的「设置 → 应用」中找到「拾词 TinyLex」。免安装版退出后可直接删除程序文件。

**进度放在哪里？** 程序把设置、进度、生词本和导入词表保存在 `%LOCALAPPDATA%\TinyLex`。卸载保留这份数据。换电脑时先退出拾词，再复制整个文件夹。

**怎么核对下载文件？** 发布包没有代码签名。请从本仓库的 [Releases](https://github.com/MaxEnergy666/TinyLex/releases/latest) 下载。在下载目录打开 PowerShell，运行 `Get-FileHash .\TinyLex-Setup.exe`，与同一版本的 [SHA256SUMS.txt](https://github.com/MaxEnergy666/TinyLex/releases/latest/download/SHA256SUMS.txt) 对照。

## 从源码构建

在带 .NET Framework 4.8 的 Windows 上解压源码，在项目目录中运行 PowerShell。

```powershell
.\build.ps1 -Test
```

生成的 `dist\TinyLex.exe` 已包含四本词库。构建安装包另需 [Inno Setup 7](https://jrsoftware.org/inno-setup/downloads)，安装后运行 `.\build.ps1 -Installer -Test`。[构建、测试与目录说明](docs/BUILD.md)
