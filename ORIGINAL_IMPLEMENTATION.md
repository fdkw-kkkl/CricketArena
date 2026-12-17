# 原版实现对照与自制教程

本 MOD 已用本地反编译结果核对原版对象的职责。反编译文件保存在 `work/decomp`，只用于开发核对。

## 原版五类对象

| 类型 | 原版入口 | 生效链 | 自制功能对应项 |
|---|---|---|---|
| 武学 | `Mortal.Core.Book` | `MartialLevelData[]` → `MartialModifyStat[]` → `Raise/Apply`，某级的 `天賦` 会授予技能 | `books[].perLevel`、`atMaxStats`、`atLevelTalents`、`atMaxSpecials`、`atMaxTalents` |
| 词条 | `CombatStateEffectScriptable` | 条件、状态类型、持续回合、`CombatStateEffectUnitScriptable[]` | `specials[].trigger`、`steps[]`、`baseEffects[]` |
| 助战 | `CombatStateType.Support` + `CombatSupportStateUI` | 状态效果进入 Support 容器，图标来自人物或默认图标 | `supports[]`，`avatar` 填人物 key |
| 技能 | `PlayerTalentData`、`BattleSkillData` | 技能 Id、等级、上限、冷却和战斗效果分离管理 | `skills[]`，可独立或用 `borrow` 继承原版载体 |
| 装备 | `UpgradeItemData`、`UpgradeItemLevel` | 装备槽、等级、属性修改和等级赠送 | `equips[]`，用 `slot`、`perLevel`、`atMaxStats` |

## 在游戏内使用教程页

打开选人界面的「自制」窗口，最后一个页签是「教程」。教程会从当前已加载的原版目录中显示一条实际武学、词条、助战、技能和装备，并给出对应 JSON 字段。教程中的示例会自动使用当前版本的真实 Id，避免照抄失效编号。

## 逐级授予技能

原版武学可以在中间等级授予天赋。自制内容现在支持：

```json
{
  "id": "my_book",
  "maxLevel": 3,
  "perLevel": { "str": 2 },
  "atLevelTalents": { "2": ["原版技能Id"], "3": ["@skill:my_skill"] },
  "atMaxSpecials": ["原版词条key"]
}
```

等级键从 1 开始，达到该等级后授予技能。重复授予按较高等级合并，槽位不足时不会把未入槽的技能继续计算。

## 头像显示

助战图标首帧会先使用人物 `HeadImage` 作为回退。Addressables 的高清人物头像加载完成后，MOD 会刷新原版 Support UI，并保持比例、放大显示，避免头像在战斗栏中长期偏小。
