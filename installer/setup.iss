; CAD 工具箱安装脚本（Inno Setup 6）
; 用法：先编译插件，把 CadToolbox.dll / CadToolbox.Sdk.dll 拷到
;       ..\bundle\Contents\net48\，再用 Inno Setup 打开本文件点 Compile，
;       生成 setup.exe。安装目标为当前用户的 ApplicationPlugins 目录，
;       CAD 启动时自动加载，无需手动 NETLOAD。

#define MyAppName "丢丢工具"
#define MyAppVersion "1.0.0"
#define BundleName "CadToolbox.bundle"

[Setup]
AppId={{41260c38-8e03-45c6-8f5d-630657e8d806}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
DefaultDirName={userappdata}\Autodesk\ApplicationPlugins\{#BundleName}
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputBaseFilename=DiudiuTool-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Files]
; Bundle 清单
Source: "..\bundle\PackageContents.xml"; DestDir: "{app}"; Flags: ignoreversion
; 插件主程序集（net48，AutoCAD 2020-2024）
Source: "..\bundle\Contents\net48\CadToolbox.dll"; DestDir: "{app}\Contents\net48"; Flags: ignoreversion
Source: "..\bundle\Contents\net48\CadToolbox.Sdk.dll"; DestDir: "{app}\Contents\net48"; Flags: ignoreversion
; 集成 AutoLISP 插件（等距排布 RQD）
Source: "..\bundle\Contents\Lisp\RQDIST.lsp"; DestDir: "{app}\Contents\Lisp"; Flags: ignoreversion
; 经典菜单栏「丢丢工具」局部菜单（带图标的 CUIx，由 tools\build_cuix.py 生成）
Source: "..\bundle\Contents\Cui\Diudiu.cuix"; DestDir: "{app}\Contents\Cui"; Flags: ignoreversion
; 默认配置（插座布置默认规则等，可由用户自行修改覆盖）
Source: "..\bundle\Contents\Config\*"; DestDir: "{app}\Contents\Config"; Flags: onlyifdoesntexist skipifsourcedoesntexist
; 导入的填充图案库（原始 PAT 文件，放入 Contents\Patterns，插件启动时自动加入支持文件搜索路径）
Source: "..\bundle\Contents\Patterns\*.PAT"; DestDir: "{app}\Contents\Patterns"; Flags: ignoreversion skipifsourcedoesntexist
; 外部插件目录（保留空目录，用户往里放插件）
Source: "..\bundle\Contents\Plugins\*"; DestDir: "{app}\Contents\Plugins"; Flags: ignoreversion recursesubdirs createallsubdirs skipifsourcedoesntexist

[Dirs]
Name: "{app}\Contents\Plugins"

[Code]
// 检测本机装了哪些 AutoCAD 版本，安装前提示用户。
// 注册表：HKLM\SOFTWARE\Autodesk\AutoCAD 下有 R23.1 / R24.0 / R24.1 / R24.2 / R24.3 / R25.0 等子键。
function DetectAutoCAD(): string;
var
  Versions: array[0..5] of string;
  Names: array[0..5] of string;
  I: Integer;
  Found: string;
begin
  Versions[0] := 'R23.1'; Names[0] := 'AutoCAD 2020';
  Versions[1] := 'R24.0'; Names[1] := 'AutoCAD 2021';
  Versions[2] := 'R24.1'; Names[2] := 'AutoCAD 2022';
  Versions[3] := 'R24.2'; Names[3] := 'AutoCAD 2023';
  Versions[4] := 'R24.3'; Names[4] := 'AutoCAD 2024';
  Versions[5] := 'R25.0'; Names[5] := 'AutoCAD 2025';
  Found := '';
  for I := 0 to 5 do
  begin
    if RegKeyExists(HKLM, 'SOFTWARE\Autodesk\AutoCAD\' + Versions[I]) then
    begin
      if Found <> '' then Found := Found + '、';
      Found := Found + Names[I];
    end;
  end;
  Result := Found;
end;

function InitializeSetup(): Boolean;
var
  Found: string;
begin
  Found := DetectAutoCAD();
  if Found = '' then
  begin
    if MsgBox('未检测到 AutoCAD（2020-2025）。' + #13#10 +
              '仍可继续安装，之后装好 AutoCAD 时丢丢工具会自动生效。是否继续？',
              mbConfirmation, MB_YESNO) = IDNO then
    begin
      Result := False;
      Exit;
    end;
  end
  else
  begin
    MsgBox('检测到：' + Found + #13#10 +
           '丢丢工具将安装到当前用户的 ApplicationPlugins 目录，' +
           '重启 AutoCAD 后在经典菜单栏（文件/绘图/工具/帮助那一行）点「丢丢工具」。',
           mbInformation, MB_OK);
  end;
  Result := True;
end;
