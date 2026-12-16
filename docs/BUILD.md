# 构建与测试

使用 Windows 10 或更高版本和 .NET Framework 4.8。应用由系统自带的 C# 编译器构建，不需要 Visual Studio、NuGet 或网络连接。

## 常用命令

在项目根目录打开 PowerShell。脚本会先把四本 UTF-8 文本词库压缩成资源，再与图标、清单和词库许可一起编译进程序。

| 命令 | 用途 |
| --- | --- |
| `.\build.ps1` | 构建免安装版并生成 SHA-256 校验文件 |
| `.\build.ps1 -Test` | 检查四本词库、菜单、旧版设置迁移、切换与进度、生词本和导入 |
| `.\build.ps1 -RenderAll` | 运行以上测试，再逐条绘制雅思和专八的单词与卡片 |
| `.\build.ps1 -Demo` | 用示例词条和模拟任务栏重新生成 README 动图、设置截图和安装页预览 |
| `.\build.ps1 -Installer -Test` | 构建并测试程序，生成一键安装版 |
| `.\tools\Start-Desktop.ps1` | 本地构建或更新后，交给 Windows 桌面启动 `dist\TinyLex.exe` |

在开发工具的终端里启动拾词时，可使用上面的桌面启动脚本，避免开发工具更新时连同它启动的进程一起关闭。程序放在其他位置时，用 `.\tools\Start-Desktop.ps1 -Path 'D:\Apps\拾词.exe'` 指定路径。如果已有拾词实例运行，脚本会保留它的显示或隐藏状态。平时双击程序和 Windows 登录自启均无需此脚本。

安装包使用 [Inno Setup 7](https://jrsoftware.org/inno-setup/downloads) 和随附的简体中文语言文件。脚本会查找 PATH 及常用安装目录中的 `ISCC.exe`。使用便携编译器时，可额外传入 `-IsccPath 'D:\Tools\Inno Setup 7\ISCC.exe'`。构建演示素材需要有桌面的 Windows 会话。只构建安装包时可直接使用仓库内的预览图。

发布文件位于 `dist`。如需发布，请在同一轮构建中使用 `-Installer`，将生成的 `TinyLex-Setup.exe`、`TinyLex.exe` 和 `SHA256SUMS.txt` 一起放入 GitHub Release。README 按文件名链接到最新正式版。

## 目录

| 路径 | 内容 |
| --- | --- |
| `src/App.cs`、`src/Bar.cs` | 程序入口、快捷键、计时和任务栏定位 |
| `src/Deck.cs` | 词库加载、导入、学习进度和生词本 |
| `src/Drawing.cs`、`src/Menu.cs`、`src/Display.cs` | 单词与卡片绘制、右键菜单、显示设置 |
| `vocabulary/` | 四本完整词表及来源、许可 |
| `installer/` | Inno Setup 脚本和预览图 |
| `tests/` | 使用独立临时目录的回归测试 |
| `tools/` | 生成图标和演示素材的代码 |
| `build/`、`dist/` | 本地中间文件、测试数据和发布文件，不提交到 Git |

## 词表格式

每行一个词条，依次写英文、词性、中文释义和英文例句或短语，以竖线分隔。文件使用 UTF-8 编码。修改后运行测试，确认四个字段均有内容、英文在同一本内没有重复。词条数量变动时同步更新测试和说明。

```text
sustainable|adj.|可持续的，能维持的|The city needs a sustainable transport system.
```

学习位置按词库编号和行号保存。为使旧用户能接着学习，更新时保留原有编号和行序，新词优先追加到文件末尾。个人词表的导入格式另见 [示例词表](示例词表.txt)。

## 发布前检查

1. 在干净目录构建并测试，核对可执行文件版本及四本内置词库的校验值。
2. 检查安装页的两项可选任务、当前用户安装路径、再次安装和卸载。确保个人数据目录不会被覆盖。
3. 在可用的 Windows 任务栏上测试切词、收藏、悬停和 F8。打开「换词」，移到「显示设置」，确认高亮只留在当前行。往右移入子菜单时应能选中间隔。
4. 运行 `Get-FileHash .\dist\*.exe`，与同目录的校验文件对照。
