#define AppVersion GetVersionNumbersString("..\dist\TinyLex.exe")
#define Home "https://github.com/MaxEnergy666/TinyLex"

[Setup]
AppId=MaxEnergy666.TinyLex
AppName=拾词
AppVersion={#AppVersion}
AppVerName=拾词 TinyLex
AppPublisher=MaxEnergy666
AppPublisherURL={#Home}
AppSupportURL={#Home}/issues
AppUpdatesURL={#Home}/releases
VersionInfoDescription=拾词 · 任务栏背单词
VersionInfoVersion={#AppVersion}
VersionInfoProductName=拾词 TinyLex
VersionInfoCompany=MaxEnergy666
DefaultDirName={localappdata}\Programs\TinyLex
DefaultGroupName=拾词
AllowNoIcons=yes
PrivilegesRequired=lowest
MinVersion=10.0
UninstallDisplayName=拾词 TinyLex
UninstallDisplayIcon={app}\TinyLex.exe
SetupIconFile=..\src\TinyLex.ico
OutputDir=..\dist
OutputBaseFilename=TinyLex-Setup
Compression=lzma2/fast
SolidCompression=yes
WizardStyle=modern
DisableStartupPrompt=yes
DisableWelcomePage=yes
DisableDirPage=yes
DisableProgramGroupPage=yes
DisableReadyPage=yes
DisableFinishedPage=yes
ShowLanguageDialog=no
CloseApplications=yes
RestartApplications=no
UsePreviousTasks=yes

[Languages]
Name: "zhCN"; MessagesFile: "compiler:Languages\ChineseSimplified.isl"

[Messages]
SetupWindowTitle=拾词 · 安装
WizardSelectTasks=在任务栏，每次学一个词
SelectTasksDesc=安装后自动启动。鼠标移上单词看释义，按 F8 隐藏或恢复。
SelectTasksLabel2=四级、六级、雅思和专八词库已内置，可离线使用。%n安装到当前用户目录，无需管理员权限。
ButtonNext=安装并启动
ButtonInstall=安装并启动

[Tasks]
Name: "startup"; Description: "登录 Windows 时自动启动拾词"; Flags: unchecked
Name: "desktopicon"; Description: "在桌面创建快捷方式"; Flags: unchecked

[Files]
Source: "Preview.bmp"; Flags: dontcopy
Source: "..\dist\TinyLex.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\vocabulary\VOCAB-NOTICE.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\docs\示例词表.txt"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\拾词"; Filename: "{app}\TinyLex.exe"; WorkingDir: "{app}"
Name: "{userdesktop}\拾词"; Filename: "{app}\TinyLex.exe"; WorkingDir: "{app}"; Tasks: desktopicon
Name: "{userstartup}\TinyLex"; Filename: "{app}\TinyLex.exe"; WorkingDir: "{app}"; Tasks: startup

[Run]
Filename: "{app}\TinyLex.exe"; WorkingDir: "{app}"; Flags: nowait skipifsilent

[Code]
procedure InitializeWizard;
var
  Preview: TBitmapImage;
  Available, W, H: Integer;
begin
  if WizardSilent then Exit;
  Available := WizardForm.TasksList.Height - ScaleY(61);
  if Available < ScaleY(85) then Exit;
  ExtractTemporaryFile('Preview.bmp');
  Preview := TBitmapImage.Create(WizardForm);
  Preview.Parent := WizardForm.TasksList.Parent;
  Preview.Bitmap.LoadFromFile(ExpandConstant('{tmp}\Preview.bmp'));
  W := WizardForm.TasksList.Width;
  H := W * Preview.Bitmap.Height div Preview.Bitmap.Width;
  if H > Available then begin
    H := Available;
    W := H * Preview.Bitmap.Width div Preview.Bitmap.Height;
  end;
  WizardForm.TasksList.Height := ScaleY(53);
  Preview.Stretch := True;
  Preview.SetBounds(WizardForm.TasksList.Left + (WizardForm.TasksList.Width - W) div 2,
    WizardForm.TasksList.Top + ScaleY(59), W, H);
end;
