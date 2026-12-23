# 自增长实验室 / Accumulation Lab

用于《深空当铺 / Probably Stolen》的 Mod：把两件物品拖到一起即可转化（目标原地保留，只消耗拖起的源物品），并新增两个无限酵母生物反应器。

- Mod ID：`accumulation_lab`
- 版本：1.0.4
- 游戏版本：0.46D（`Assembly-CSharp` 内部 `VERSION 100-Rev13`）
- 无 Harmony、无文件 I/O、无垃圾桶配方；`<Capabilities/>` 为空
- 1.0.3 起所有合成为**目标原地突变**：目标保留原槽位/`uniqueId`，只消耗拖起的源物品
- 1.0.4 起兼容 **原版酿酒拓展（3842506016）**：默认优先 VBE 的 `vbe_*_bioreactor` 与其 3 步升级；
  `通用 → 高优先` 开启后改用本 Mod 的 `wine_*_infinite` 与一步实现

## 玩法

> 下表的“本模组反应器”结果适用于未安装 3842506016 或开启“高优先”时；双装默认会改用 VBE 的 `vbe_*_bioreactor`，见下方“兼容”说明。

| 操作 | 结果 |
| --- | --- |
| 把 **“本源”费洛蒙香水** 拖到 **“同步”自动补充神经活性香水** 上 | 目标原地变为 **“本源”自动补充费洛蒙香水** |
| 把 **“同步”神经活性香水** 拖到 **“本源”自动补充费洛蒙香水** 上 | 目标原地变为 **“同步”自动补充神经活性香水** |
| 把 **超级酵母** 拖到原版或合成酵母生物反应器上 | 目标原地变为 **超级酵母生物反应器** |
| 把 **合成酵母** 拖到原版或超级酵母生物反应器上 | 目标原地变为 **合成酵母生物反应器** |
| 把 **普通酵母** 拖到 **超级/合成酵母生物反应器** 上 | 目标原地还原为原版 **酵母生物反应器** |

- **“本源”自动补充费洛蒙香水**：5 次使用、用尽不销毁、每 3 天自动补充 1 次、交易收益 +25%、
  估值固定 1500、带 `IMPORTANT_TAG`（随机偷窃/抵押不会选中）。
- **超级酵母生物反应器**：酵母强度 4，发酵开始时回到物品栏、不被消耗。
- **合成酵母生物反应器**：酵母强度 2，发酵开始时回到物品栏、不被消耗，并让成品变成仿冒酒；
  基础价 140，带**中级违禁品**标签，市场加价 70% 后为 238。
- 原版 `wine_yeast_infinite` 是两种新反应器的共同来源/目标；B1 与 B2 之间可以用另一种酵母互相转化。
- **自动酿造**：把 `超级酵母生物反应器` 或 `合成酵母生物反应器` 放进酒瓶后立即尝试开始发酵——
  超级反应器要求预计酒分数 ≥6（Master Vintage）；合成反应器要求分数 ≤0 或瓶内只有水。
- 原版 `wine_yeast_infinite` 不参与自动酿造，保持原来的手动“开始发酵”行为。
- 模组菜单 → 本模组 → 设置：
  - **通用**：`高优先`（默认关）。关闭时优先使用 VBE 反应器/3 步实现；开启时使用本 Mod 反应器/一步实现。
  - **自动补充香水**：`是否启用`（默认开）。关闭后 A1/A2 拖拽无效，`self_refilling_pheromone_perfume` 不再注册，
    旧存档物品会变成空白物品（预期）。
  - **酵母生物反应器**：`是否启用`（默认开）与 `启用自动酿造质量检查`（原有设置）。
    关闭反应器开关后 B1/B2/B3、自动发酵和 VBE 物品替换都无效，`wine_*_infinite` 不再注册，
    旧存档物品会变成空白物品（预期）。
- 双装默认：本 Mod 反应器读档替换为 `vbe_super_bioreactor` / `vbe_synth_bioreactor`，反应器升级显示
  VBE 的 1/3、2/3 进度；双装高优先：VBE 反应器读档替换为 `wine_superyeast_infinite` /
  `wine_yeast_red_infinite`，1 个酵母即可一步转化。
- 本 Mod 的“自动发酵”只作用于本 Mod 的 `wine_*_infinite` 反应器；双装默认使用 VBE 物品时由 VBE 的
  3 步实现接管，不额外附加自动发酵。
- 数值随物品来源变化：本 Mod 合成反应器为 140 + 中级违禁（238）；VBE 合成反应器为 200 + 低级违禁，
  超级反应器两边都是 300。

## 安装

把 `Dist/accumulation-lab/` 整个文件夹复制到：

```
<游戏目录>/Mods/accumulation-lab/
```

启动游戏 → 模组菜单启用 → 重启。

## 构建

需要 .NET SDK 6.0，并引用游戏真实程序集：

```powershell
dotnet build AccumulationLab.csproj -c Release `
  -p:GameDir="D:\Program Files (x86)\Steam\steamapps\common\Probably Stolen"
```

构建后 DLL 会自动复制到工程根目录；把根目录的 `manifest.xml`、`AccumulationLab.dll`、
`Localization/`、`Textures/` 复制到游戏 `Mods/` 下的一个文件夹即可。
`Releases/accumulation-lab-v1.0.4.zip` 是当前版本的完整运行包。

## 目录

```
├─ Source/                 # C# 源码
├─ Localization/           # zh.csv / en.csv
├─ Textures/Items/         # 三张物品贴图
├─ Documents/
│  ├─ DEVELOPER.md         # 开发者文档（需求、逆向结论、实现规格、测试计划）
│  └─ REVERSE_ENGINEERING.md
├─ Dist/accumulation-lab/ # 可直接安装的运行包
├─ Releases/              # 版本压缩包
├─ manifest.xml
├─ AccumulationLab.csproj
└─ AccumulationLab.dll
```

## 说明 / 假设

1. 两个新反应器的 id 为 `wine_superyeast_infinite`（B1）与 `wine_yeast_red_infinite`（B2，用户确认）。
   修改 id 只需改 `ModConstants` 一处常量与对应贴图/本地化 key。
2. 两个新反应器的价值按需求设为 `300`（超级）/ `140`（合成）；如需调整，改 `ModConstants` 一处即可。
3. 本工程与参考 Mod `Mod-ProbablyStolen-PheromoneAutoRefill-1.0.0` 不共享代码；
   同时启用时本 Mod 会兼容对方的物品工厂，但建议只启用一个。
4. 兼容 3842506016（Vanilla Brewing Expansion）：默认优先其 `vbe_*_bioreactor` 与其 3 步升级；
   `高优先` 开启后改用本 Mod 的 `wine_*_infinite` 与一步实现。

更多细节见 [Documents/DEVELOPER.md](Documents/DEVELOPER.md)。
