import os
import shutil
import zipfile
from pathlib import Path


name = "CricketArena_4.29.64"
guide = "樱花映射联机教程.txt"
out_env = os.environ.get("OUTPUTS")
out = Path(out_env) if out_env else None


def txt(x):
    return x.replace("\n", "\r\n").encode("utf-8-sig")


def read(p):
    return txt(Path(p).read_text("utf-8-sig"))


def batch(action):
    return (
        '@echo off\r\npowershell.exe -NoProfile -ExecutionPolicy Bypass '
        '-File "%~dp0install.ps1" -Action ' + action + "\r\npause\r\n"
    ).encode("ascii")


guide_data = txt("\n".join(line.lstrip("# ") for line in Path("樱花映射联机教程.md").read_text("utf-8-sig").splitlines()))
for kind in ["stable", "share"]:
    z = name + "_" + kind + ".zip"
    with zipfile.ZipFile(z, "x", compression=zipfile.ZIP_DEFLATED, compresslevel=9) as f:
        f.write("../dist/CricketArena/CricketArena.dll", "CricketArena/CricketArena.dll")
        f.writestr("install.ps1", read("packaging/install.ps1"))
        # 图形安装器与命令行安装脚本一起放在压缩包根目录，方便普通玩家双击安装。
        f.writestr("安装程序.ps1", read("packaging/安装程序.ps1"))
        f.writestr("安装程序.bat", "@echo off\r\nchcp 65001 >nul\r\npowershell.exe -NoProfile -ExecutionPolicy Bypass -File \"%~dp0安装程序.ps1\"\r\n")
        for path in ["", "CricketArena/"]:
            f.writestr(path + guide, guide_data)
            f.writestr(path + "BepInEx安装说明.txt", read("packaging/BepInEx安装说明.txt"))
        for action, label in [("install", "安装MOD"), ("uninstall", "卸载MOD")]:
            for file in [label, action.upper()]:
                f.writestr(file + ".bat", batch(action))
        if kind == "stable":
            f.writestr("README.txt", read("README.txt"))
            f.writestr("CricketArena/README.txt", read("README.txt"))
            f.write("work/release_4.29.60/rollback/CricketArena.dll", "rollback/CricketArena.dll")
            f.writestr("回退至4.23.95.bat", batch("rollback"))
        else:
            share_readme = read("packaging/分享说明.txt")
            f.writestr("CricketArena/README.txt", share_readme)
            f.writestr("MOD介绍.txt", share_readme)
            f.writestr("更新内容.txt", txt(Path("CHANGELOG.md").read_text("utf-8").split("## 4.29.59 ")[0]))

    with zipfile.ZipFile(z) as f:
        assert f.testzip() is None
        assert f.read(guide) == guide_data
        print(z, len(f.namelist()), f.getinfo("CricketArena/CricketArena.dll").file_size)
    if out is not None:
        out.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(z, out / z)
    shutil.copyfile(z, name + (".zip" if kind == "stable" else "_分享版.zip"))
