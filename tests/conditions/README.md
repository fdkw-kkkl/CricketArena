# 词条 / 助战条件测试

独立控制台工程，只编译 `ArenaRuntime.Specials.cs`（外加 `Stubs.cs` 里的 Unity / 游戏类型桩件），
用来校验条件解析与「每隔 N 回合生效」「获得后 N 回合失效」的计时语义：

- 生效条件：`""`/`0`（立即）、`once`、`once+hp<50`、`hp<50`、`each`、`every3`、`every3+hp<50`、
  `每3回合`、`每隔4回合生效一次`；非法写法（`every0`、`everyx`、`every3bug`、`每回合`）必须回退成普通条件；
- 失效条件：`after3`、`hold2`、`3回合后`、`3回合后失效`、`获得后4回合`、`持续2回合`；
  `hp<30` / `round>=5` / `hurt` / 裸数字 / 无数字的 `after` 不能误判；
- 界面文字：`CondText` / `ExpireText` / `EveryValue` / `AfterValue`；
- 计时：第 1 回合获得 + `after3` → 第 4 回合（满 3 回合）移除；中途被消耗后重新获得重新计时；
  `S905_1` 变体随 `S905` 一起移除；`hp<30` / `round>=2` 等旧条件不受影响。

## 运行

```powershell
cd tests\conditions
dotnet run -c Release
```

默认编译 `..\..\source\ArenaRuntime.Specials.cs`；源码换位置时：

```powershell
dotnet run -c Release -p:LomSrc="X:\path\to\CricketArena"
```

输出 `ALL OK` 表示全部通过；失败会打印具体断言。
