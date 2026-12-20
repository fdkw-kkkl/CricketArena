# 电子斗蛐蛐 · CricketArena

《活侠传》（Legend of Mortal）的第三方 MOD：在原版标题画面加一个「武林竞技场」，任选两个角色（或两支小队）用**游戏自带战斗系统**真刀真枪打一场，用来看配装、比强度或单纯看热闹。

![对战界面](screenshots/02_对战界面.png)

| 词条界面 | 音乐界面 |
| --- | --- |
| ![词条界面](screenshots/01_词条界面.png) | ![音乐界面](screenshots/03_音乐界面.png) |

> 当前源码为**开发测试版 4.29.57**（含联机与自制内容）；**正式稳定版 4.23.95**（不含联机与自制功能）。
> 联机双方必须更新到同一版本。

## 4.29.57 自制主动招式

在「自制 → 技能」选择主动动作，点「启用公式攻击」。保存并让角色学会后，手操时直接点击招式名。也可把[落星式示例](examples/luoxing_4_29_57.json)放入 `BepInEx/config/packs/`，从自制页导入。它以捅人参与对招，耗气 8，命中率 85%，冷却 2 回合，播放绝招动画。

| 设置 | 取值和效果 |
| --- | --- |
| `staminaCost` | 默认 -1 沿用原版气耗。0 免费，1～99999 为固定耗气，气力不足不能选。 |
| `moveCooldown` | 0～99 个完整回合，每人每招单独计时。冷却 2 时第 1 回合用，第 4 回合恢复。 |
| `damageFormula` | 直接指定单段伤害，最多 160 字，支持小数、四则运算和括号。四舍五入到 0～99999，除零或计算失败时该招不可选。 |
| `hitChance` | 公式攻击命中率 0～100，默认 100。原版行动失败、克制等仍影响出手机会。 |
| `animation` | 公式攻击可选 `attack` 近战、`weapon` 暗器、`ultimate` 绝招。留空时暗器和绝招跟随动作，其余用近战。 |

落星式的公式为 `12 + str * 0.8 + lv * 3 - foedef * 0.5`。体力 20、技能 3 级、对手防御 10 时，命中造成 32 点伤害。公式取双方施放前数值，`lv` 为招式等级，`hp mp` 为当前血量和气力，`str sta dex sword fist wpn talk def` 分别为体力、内力、轻功、刀剑、拳掌、暗器、嘴力、防御。读取对手属性加 `foe` 前缀。

- 不填公式时沿用原版攻击，需要有效的 `cast` 规则。公式攻击可单独使用，不再叠加原版打击或自动减防。确定招式时即扣固定气耗、启动冷却并执行施放规则，即使未命中也生效。另设 `cast` 扣血会额外造成伤害。
- 双方都能出手且至少一招启用公式时，改为依次单独出手，跳过原版拼招。奇数回合房主先手，偶数回合客端先手，单机对应左、右。先手击杀后不再反击。
- 联机双方须使用 4.29.57 和相同内容包。房主统一计算命中和公式伤害，客端校验招式、动作与结果后按房主下发的值执行。

## 4.29.56 自制机制

- **动态曲线**　在武学、技能或装备中点「加一条曲线」，按等级调整。例 `"curves":{"dex":[5,8,14]}` 让轻功在 1 级加 3、2 级及以后加 9。每级、满级加成另计。
- **步骤冷却**　词条和助战每一层的每个步骤独立计时。冷却 1 时，第 1 回合触发后，第 3 回合可再次触发。
- **主动招式**　在「自制 → 技能」选择主动动作，添加「施放或被触发」规则，保存并让角色学会。手操点击招式名即可施放。单机自动出招按编号取与当前动作匹配的第一招。
- 旧版招式默认使用原版动作的动画、消耗和判定。施放效果在确定动作时执行，未命中也可生效。额外扣血保留至少 1 点血量。使用普通动作按钮不会额外施放。联机由房主裁定，战报显示招式名。

[下载可选示例](examples/yunbu_4_29_56.json)，放入 `BepInEx/config/packs/` 并从自制页导入。将「云步诀」练到 3 级可学会「回风刺」，「听雨」助战需另选。

## 下载与安装

1. 前置：[BepInEx 6.0.0-be（Mono x64）](https://github.com/BepInEx/BepInEx) 已装进游戏目录，能看到 `BepInEx\plugins`。
2. 到 [Releases](../../releases) 下载压缩包：
   - `CricketArena_4.29.57.zip` —— 最新开发测试版
   - `CricketArena_4.23.95_stable.zip` —— 稳定版
   - `CricketArena_4.23.95_分享版.zip` —— 轻量分享版
3. 解压后双击 `INSTALL.bat`，它会自动寻找 Steam 游戏目录、备份旧版插件、保留个人配置。
   手动安装：把 `CricketArena` 文件夹整个复制到 `<游戏目录>\BepInEx\plugins\`。
4. 启动游戏，在标题画面按 `P`（或点右下角「电子斗蛐蛐」）进入。

回退：退出游戏后运行 `回退稳定版.bat`。存档不会被 MOD 改写；为保险第一次使用前可备份
`%USERPROFILE%\AppData\LocalLow\Obb Studio\Mortal`。

## 功能

- **选人配置**（六页）：天赋 / 武学 / 装备 / 助战 / 数值 / 词条。武学按等级给数值并授予自带天赋，装备效果直接作用到战斗。
- **对战**：自动出招，可暂停、倍速、切手动模式；随时查看双方状态。
- **模式**：单场 / 连战 / 小队对战 / 锦标赛（单败淘汰、双败淘汰、瑞士轮、循环赛、瑞士轮擂台、四强小组赛等）。
- **规则修饰**：禁绝招、禁备揍、禁捅人、禁暗器、禁嘴攻、只准嘴攻、轮流封招等。
- **战报**：每回合动作与血量气力导出 CSV 到 `BepInEx\plugins\CricketArena\reports\`。
- **自制内容**（开发版）：自制技能 / 武学 / 装备 / 词条 / 助战，可导入导出内容包；武学、技能、装备支持 `atLevelTalents` 按等级赠技，并可在自制编辑器逐级选择赠技。自制技能支持可配置的战斗规则（触发时机、条件、概率、冷却、挂词条/助战、调用其他技能、移除/封印）；自制词条可设每份的持续回合并逐层独立倒计时。编辑器提供境界、异常、攻防、对手指标等条件快捷项；「教程」页签列有英文键对照表、条件语法、数值键与完整示例，可复制粘贴。示例见 [`examples/songfeng_4_29_34.json`](examples/songfeng_4_29_34.json)，说明见 [CUSTOM_CONTENT.md](CUSTOM_CONTENT.md)。
- **联机**（开发版）：开房 / 加入，支持局域网与地址直连；见 [樱花映射联机教程.md](樱花映射联机教程.md)。
- **界面与场景**：竞技场背景 / BGM 自选、界面缩放、字体与按钮位置可调。

## 目录结构

| 路径 | 说明 |
| --- | --- |
| `source/` | MOD 源码（C#，net472，BepInEx 6 Mono 插件） |
| `source/Net/` | 联机协议与会话实现 |
| `tests/` | 不依赖 Unity 的独立测试（conditions / engine / net） |
| `examples/` | 自制内容包示例 |
| `screenshots/` | 界面截图 |
| `README.txt` | 随发布包分发的完整使用说明（版本同步） |
| `CUSTOM_CONTENT.md` | 自制内容包格式说明 |
| `NET_DESIGN.md` | 联机协议设计 |
| `EFFECT_COVERAGE.md` | 词条/效果覆盖记录 |
| `CHANGELOG.md` | 完整更新日志（旧版 README.md） |

## 从源码构建

构建需要游戏本体与 BepInEx 的 DLL 作为引用（**不随本仓库分发**）：

- 《活侠传》Steam 版：`Mortal_Data\Managed` 下的 `Mortal.Core.dll`、`Mortal.Combat.dll`、`Mortal.Battle.dll`、`Assembly-CSharp.dll` 及 UnityEngine 系列 DLL
- BepInEx 6（Mono x64）：`BepInEx\core` 下的 `BepInEx.Core.dll`、`BepInEx.Unity.Mono.dll`、`BepInEx.Unity.Common.dll`、`0Harmony.dll`

`source/Directory.Build.props` 里 `GameDir` 默认指向 `D:\SteamLibrary\steamapps\common\LegendOfMortal`，
按你的安装位置修改，或构建时覆盖：

```powershell
dotnet build source/CricketArena.csproj -c Release -p:GameDir="D:\你的路径\LegendOfMortal"
```

测试（需要 .NET 8 SDK）：

```bash
bash run_tests.sh
```

## 许可与声明

- 本仓库只包含 MOD 代码，**不包含《活侠传》游戏本体或其资源文件**；《活侠传》及相关素材版权归 Obb Studio 所有。
- 本项目为非官方 MOD，与 Obb Studio 无关；使用产生的存档/联机问题请自行评估风险。
- 未附带开源许可证文件，默认保留所有权利；如需授权复用请先联系作者。
