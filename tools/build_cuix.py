# -*- coding: utf-8 -*-
"""
生成经典菜单栏「丢丢工具」的局部自定义文件（Diudiu.cuix）。

为什么要 CUIx 而不是 COM 菜单：
  COM 的 AcadPopupMenuItem 没有图标接口，只能建纯文字菜单；
  菜单项图标只能在 CUIx 里通过 MenuMacro 的 SmallImage / LargeImage 指定。
  本脚本按 AutoCAD 2022 自带 AppManager.cuix（含嵌入 PNG 图标）与 acad.cuix
  （PopMenuRoot.cui 下拉菜单结构）的真实格式拼装，不依赖 AutoCAD 运行。

用法（在 cad-toolbox 目录下）：
    python tools/build_cuix.py
输出：
    bundle/Contents/Cui/Diudiu.cuix
"""
import os
import struct
import sys
import zipfile
from datetime import datetime, timezone

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
RES = os.path.join(ROOT, "src", "CadToolbox", "Resources")
OUT = os.path.join(ROOT, "bundle", "Contents", "Cui", "Diudiu.cuix")

NS = ('xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" '
      'xmlns:xsd="http://www.w3.org/2001/XMLSchema"')
REV = '<ModifiedRev MajorVersion="24" MinorVersion="1" UserVersion="0" />'
REV_LONG = '<ModifiedRev MajorVersion="24" MinorVersion="1" UserVersion="0" />'

GROUP_NAME = "DIUDIU"

# 每个菜单项的图标共用名前缀（Resources 里成对存在 <icon>-16.png / <icon>-32.png）
TOOLS = [
    # (MenuMacroID, 名称, 宏, 说明, 图标名)
    ("DIUDIU_OPEN",     "打开丢丢工具",   "^C^C_TB_TOOLBOX ",   "打开丢丢工具弹窗（分类导航 + 搜索 + 工具详情）", "toolbox"),
    ("DIUDIU_ZZERO",    "Z 轴归 0",       "^C^C_TB_Z0 ",        "框选实体把 Z 坐标归 0，可设置跳过倾斜实体等选项", "zzero"),
    ("DIUDIU_PLANVIEW", "还原默认视角",   "^C^C_TB_PLANVIEW ",  "恢复俯视默认视角并缩放至图形范围", "planview"),
    ("DIUDIU_UCSWORLD", "UCS 回归世界",   "^C^C_TB_UCSWORLD ",  "把当前 UCS 一键恢复为世界坐标系", "ucs"),
    ("DIUDIU_HATCHPAT", "自定义填充图案", "^C^C_TB_HATCHPAT ",  "模板框内画线，预览平铺效果并保存为 .pat 填充图案", "hatch"),
    ("DIUDIU_RQD",      "等距排布 RQD",   "^C^C_TB_RQD ",       "矩形 / 图块沿直线等距排布并自动链式标注", "rqd"),
    ("DIUDIU_LAYERS",   "图层预设",       "^C^C_TB_LAYERS ",    "一键生成施工图标准图层（颜色/线型/打印线宽）", "layers"),
    ("DIUDIU_SOCKET",   "一键布置插座",   "^C^C_TB_SOCKET ",    "为设备定义插座需求，全图一键生成并统计", "socket"),
    ("DIUDIU_LIGHT",    "灯具布置与回路", "^C^C_TB_LIGHT ",     "分区域布置灯具、一键连线标回路线序、功率统计", "lighting"),
]

IMAGES = []  # (zip 内文件名, 磁盘路径)，多个工具复用同一图标时去重
_seen = set()
for _, _, _, _, icon in TOOLS:
    for size in (16, 32):
        name = f"diudiu-{icon}-{size}.png"
        if name in _seen:
            continue
        _seen.add(name)
        IMAGES.append((name, os.path.join(RES, f"{icon}-{size}.png"), name))
ICON_16 = {t[0]: f"diudiu-{t[4]}-16.png" for t in TOOLS}
ICON_32 = {t[0]: f"diudiu-{t[4]}-32.png" for t in TOOLS}


def esc(s: str) -> str:
    return (s.replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;")
             .replace('"', "&quot;"))


def check_png(path):
    with open(path, "rb") as f:
        head = f.read(24)
    if head[:8] != b"\x89PNG\r\n\x1a\n":
        raise SystemExit(f"不是 PNG：{path}")
    w, h = struct.unpack(">II", head[16:24])
    return w, h


def header_cui() -> str:
    # 与 AutoCAD 自带 AppManager.cuix / custom.cuix 的 Header.cui 同构
    return f"""<?xml version="1.0"?>
<CustSection {NS}>
  <FileVersion MajorVersion="0" MinorVersion="6" IncrementalVersion="1" UserVersion="0" />
  <Header>
    <CommonConfiguration>
      <CommonItems>
        {REV}
      </CommonItems>
    </CommonConfiguration>
  </Header>
</CustSection>
"""


def menu_group_cui() -> str:
    out = [f'<?xml version="1.0"?>',
           f'<MenuGroup {NS} Name="{GROUP_NAME}" DisplayName="丢丢工具">',
           '  <MacroGroup Name="DIUDIUGROUP" Citizen="A">']
    for mid, name, macro, help_text, _ in TOOLS:
        out += [
            f'    <MenuMacro UID="{mid}">',
            '      <Macro type="Any">',
            '        <Revision MajorVersion="24" MinorVersion="1" UserVersion="0" />',
            '        <ModifiedRev MajorVersion="24" MinorVersion="1" UserVersion="0" />',
            f'        <Name xlate="true" UID="DD_NAME_{mid}">{esc(name)}</Name>',
            f'        <Command>{esc(macro)}</Command>',
            f'        <HelpString xlate="true" UID="DD_HELP_{mid}">{esc(help_text)}</HelpString>',
            f'        <SmallImage Name="{ICON_16[mid]}" />',
            f'        <LargeImage Name="{ICON_32[mid]}" />',
            f'        <CLICommand xlate="true" UID="DD_CLI_{mid}">{esc(mid)}</CLICommand>',
            '      </Macro>',
            '    </MenuMacro>',
        ]
    out += ['  </MacroGroup>', '</MenuGroup>', '']
    return "\n".join(out)


def menu_item(uid, title, macro_id):
    return [
        f'    <PopMenuItem IsSeparator="false" hasDiesel="false" UID="{uid}">',
        f'      {REV_LONG}',
        f'      <NameRef UID="DD_N_{uid}" xlate="true">{esc(title)}</NameRef>',
        '      <MenuItem>',
        f'        <MacroRef MenuMacroID="{macro_id}"/>',
        '      </MenuItem>',
        '    </PopMenuItem>',
    ]


def separator():
    return [
        '    <PopMenuItem IsSeparator="true" hasDiesel="false">',
        f'      {REV_LONG}',
        '    </PopMenuItem>',
    ]


def submenu_ref(puid, uid):
    return [
        f'    <PopMenuRef pUID="{puid}" UID="{uid}">',
        f'      {REV_LONG}',
        '    </PopMenuRef>',
    ]


def sub_menu(uid, title, items):
    out = [
        f'  <PopMenu hasDiesel="false" UID="{uid}">',
        f'    {REV_LONG}',
        f'    <Name xlate="true" UID="DD_N_{uid}">{esc(title)}</Name>',
    ]
    for it in items:
        out += it
    out += ['  </PopMenu>']
    return out


def pop_menu_root_cui() -> str:
    # 主菜单放在第一个（Loader 按 Item(0) 取），其余为子菜单
    out = [f'<?xml version="1.0"?>', f'<PopMenuRoot {NS}>']
    out += [
        '  <PopMenu hasDiesel="false" UID="DD_PM_MAIN">',
        f'    {REV_LONG}',
        '    <Alias>POP1</Alias>',
        '    <Alias>DIUDIU</Alias>',
        '    <Name xlate="true" UID="DD_N_MAIN">丢丢工具(&amp;D)</Name>',
        '    <Description xlate="true" UID="DD_D_MAIN" />',
    ]
    out += menu_item("DD_PMI_OPEN", "打开丢丢工具", "DIUDIU_OPEN")
    out += separator()
    out += submenu_ref("DD_PM_CLEAN", "DD_PMR_CLEAN")
    out += submenu_ref("DD_PM_HATCH", "DD_PMR_HATCH")
    out += submenu_ref("DD_PM_ARRANGE", "DD_PMR_ARRANGE")
    out += submenu_ref("DD_PM_LAYER", "DD_PMR_LAYER")
    out += submenu_ref("DD_PM_SOCKET", "DD_PMR_SOCKET")
    out += ['  </PopMenu>']

    out += sub_menu("DD_PM_CLEAN", "清理工具", [
        menu_item("DD_PMI_ZZERO", "Z 轴归 0", "DIUDIU_ZZERO"),
        menu_item("DD_PMI_PLANVIEW", "还原默认视角", "DIUDIU_PLANVIEW"),
        menu_item("DD_PMI_UCSWORLD", "UCS 回归世界", "DIUDIU_UCSWORLD"),
    ])

    out += sub_menu("DD_PM_HATCH", "填充工具", [
        menu_item("DD_PMI_HATCHPAT", "自定义填充图案", "DIUDIU_HATCHPAT"),
    ])

    out += sub_menu("DD_PM_ARRANGE", "排布工具", [
        menu_item("DD_PMI_RQD", "等距排布 RQD", "DIUDIU_RQD"),
    ])

    out += sub_menu("DD_PM_LAYER", "图层工具", [
        menu_item("DD_PMI_LAYERS", "图层预设", "DIUDIU_LAYERS"),
    ])

    out += sub_menu("DD_PM_SOCKET", "机电工具", [
        menu_item("DD_PMI_SOCKET", "一键布置插座", "DIUDIU_SOCKET"),
        menu_item("DD_PMI_LIGHT", "灯具布置与回路", "DIUDIU_LIGHT"),
    ])

    out += ['</PopMenuRoot>', '']
    return "\n".join(out)


def content_types() -> str:
    # AppManager.cuix 用 text/plain 登记 png（AutoCAD 自身如此），这里按标准 image/png
    return ('<?xml version="1.0" encoding="utf-8"?>'
            '<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">'
            '<Default Extension="cui" ContentType="text/xml" />'
            '<Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml" />'
            '<Default Extension="xml" ContentType="text/xml" />'
            '<Default Extension="png" ContentType="image/png" />'
            '</Types>')


def rels() -> str:
    lines = ['<?xml version="1.0" encoding="utf-8"?>',
             '<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">']
    n = 1
    for part in ("Header.cui", "MenuGroup.cui", "PopMenuRoot.cui"):
        lines.append(f'<Relationship Type="CUI" Target="/{part}" Id="R{n:016x}" />')
        n += 1
    for name, _, _ in IMAGES:
        lines.append(f'<Relationship Type="Image" Target="/{name}" Id="R{n:016x}" />')
        n += 1
    lines.append('</Relationships>')
    return "".join(lines)


def package_info(now: str) -> str:
    lines = ['<?xml version="1.0" encoding="utf-8"?>', '<MenuPackageParts>']
    parts = ["Header.cui", "MenuGroup.cui", "PopMenuRoot.cui"]
    parts += [name for name, _, _ in IMAGES]
    for p in parts:
        lines.append(f'  <PartData PartData_Name="/{p}" PartData_Modified="{now}" />')
    lines.append(f'  <PartData PartData_Name="/VirtualMNRRoot" PartData_Modified="{now}" />')
    lines.append(f'  <PartData PartData_Name="/Menu_Package_Info.xml" PartData_Modified="{now}" />')
    lines.append('</MenuPackageParts>')
    return "\n".join(lines) + "\n"


def main():
    for name, path, _ in IMAGES:
        if not os.path.isfile(path):
            raise SystemExit(f"缺少图标：{path}")
        w, h = check_png(path)
        print(f"  icon {name}: {w}x{h}")

    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    now = datetime.now(timezone.utc).astimezone().isoformat(timespec="milliseconds")
    with zipfile.ZipFile(OUT, "w", zipfile.ZIP_DEFLATED) as z:
        z.writestr("Header.cui", header_cui())
        z.writestr("MenuGroup.cui", menu_group_cui())
        z.writestr("PopMenuRoot.cui", pop_menu_root_cui())
        z.writestr("[Content_Types].xml", content_types())
        z.writestr("_rels/.rels", rels())
        z.writestr("Menu_Package_Info.xml", package_info(now))
        for name, path, _ in IMAGES:
            with open(path, "rb") as f:
                z.writestr(name, f.read())
    print(f"已生成 {OUT}  ({os.path.getsize(OUT)} 字节)")


if __name__ == "__main__":
    main()
