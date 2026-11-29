# 自增长实验室 — 开发者文档

| 项目 | 内容 |
| --- | --- |
| 工程目录 | `Mod-ProbablyStolen-AccumulationLab-1.0.2/` |
| Mod ID | `accumulation_lab` |
| 程序集 | `AccumulationLab.dll` |
| 作者 | Astriclypeus, DeepSeek v4.1 Flash |
| 版本 | 1.0.2 |
| 目标游戏 | Probably Stolen / 深空当铺（Steam AppID `4348910`） |
| 游戏程序集 | `Probably Stolen_Data/Managed/Assembly-CSharp.dll`（内部版本 `VERSION 100-Rev13`，Mod 清单按 `0.46D` 标注） |
| Unity 版本 | `2021.3.45f2` |
| 文档版本 | 1.0.2（与 Mod 版本一致） |
| 事实来源 | 本工程 `_reference/decompiled/` 下的 ILSpy 反编译结果、`_reference/localization/` 下的官方本地化表、`_reference/sprites/` 下由 UnityPy 提取的原版贴图 |
| 结论 | 不需要 Harmony 补丁；只使用游戏公开的 Mod API、公开字段/方法以及原版拖拽事件即可完成 |

> 本文中的源码行号均指
> `_reference/decompiled/Assembly-CSharp/Assembly-CSharp.decompiled.cs`（ILSpy 单文件输出，24.5 万行）。
> 反编译产物、本地化 CSV、贴图与提取脚本均保留在 `_reference/` 中，重新生成方式见第 8 章。

---

## 0. 交付摘要

在参考 Mod `Mod-ProbablyStolen-PheromoneAutoRefill-1.0.0` 的基础上，重做为一个**拖拽合成**主题的 Mod，
并新增两个“无限酵母”生物反应器变体。

### 0.1 保留并沿用的内容

- 新增物品 `self_refilling_pheromone_perfume`（“本源”自动补充费洛蒙香水）：
  5 次使用、用尽不销毁、每 3 天自动补 1 次、香水效果 `perfumeInfluence = 2`（交易收益 +25%）、
  估值固定 1500、违禁等级 2、`LUXURY_ITEM`、制造商 `solana`、暗红色自定义贴图、
  `IMPORTANT_TAG` 重要物品标记（随机偷窃 / 抵押事件不会选中它）。
- 该物品的 flavor 文案按本次需求改写（去掉“在AI核心的控制下”，改为“会自发地嬗变”）。

### 0.2 本次新增/变更

1. **香水合成从“垃圾桶夜间交换”改为“物品拖拽合成”**（不再注册任何 `ExchangeBarter`）：
   - **A1**：把 `“本源”费洛蒙香水`（`pheromone_perfume`）拖到
     `“同步”自动补充神经活性香水`（`self_refilling_neuroactive_perfume`）上
     → 合成 `“本源”自动补充费洛蒙香水`（`self_refilling_pheromone_perfume`）。
   - **A2**：把 `“同步”神经活性香水`（`neuroactive_perfume`）拖到
     `“本源”自动补充费洛蒙香水`（`self_refilling_pheromone_perfume`）上
     → 合成 `“同步”自动补充神经活性香水`（`self_refilling_neuroactive_perfume`）。
2. **新增两个无限酵母生物反应器**：
   - **B1**：`wine_superyeast_infinite` — 超级酵母生物反应器。
     由 `超级酵母`（`wine_superyeast`）拖到原版或 B2 反应器上转化而来。
   - **B2**：`wine_yeast_red_infinite` — 合成酵母生物反应器。
     由 `合成酵母`（`wine_yeast_red`）拖到原版或 B1 反应器上转化而来。
     基础价 140，带中级违禁品标签（70% 加价后 238）。
   - **B3**：把普通 `酵母`（`wine_yeast`）拖到本 Mod 的 B1/B2 上，
     可把它们还原成原版 `酵母生物反应器`（`wine_yeast_infinite`）。
   - 原版 `wine_yeast_infinite` 是 B1/B2 的共同目标；B1/B2 之间可用另一种酵母互相转化。
3. 两个新反应器的贴图均为原版 `yeast_gen`（32×32）按需求给定的调色板重着色。
4. 两个新反应器都复刻原版“无限酵母”行为：`WINE_YEAST_TAG` + `WINE_YEAST_REUSABLE_TAG`，
   发酵开始时被原版逻辑送回物品栏而不是被消耗。
5. 所有转化都是“消耗源 + 目标，产出新物品”；产物优先放回目标原来的容器，
   放不下时走原版 `GraphUtils.EmporiumTryAdd` 的商店级回退链。
6. 普通酵母还原产物就是原版反应器，之后仍可继续用超级/合成酵母改造。
7. **自动酿造**：把 `wine_superyeast_infinite` 或 `wine_yeast_red_infinite` 放进酒瓶后，
   下一帧尝试立即开始发酵（**原版 `wine_yeast_infinite` 不做任何改动**）：
   - 超级酵母反应器：仅当预计酒分数 ≥ 6（Master Vintage，最高品质）时触发；
   - 合成酵母反应器：仅当预计酒分数 ≤ 0，或瓶内没有浆果（只加了水）时触发；
   - 该质量/空瓶检查可在模组设置（ModConfig）中关闭；关闭后放入即无条件开始
     （仍需至少 749ml 水，且瓶子不在发酵/已完成状态）。

### 0.3 两个新反应器的 id

需求原文 B1/B2 曾都写作 `wine_superyeast_infinite`；后续用户确认 B2 的 id 为
`wine_yeast_red_infinite`。本工程最终采用：

| 物品 | 本工程采用的 id | 依据 |
| --- | --- | --- |
| 超级酵母生物反应器 | `wine_superyeast_infinite` | 需求原文 B1 |
| 合成酵母生物反应器 | `wine_yeast_red_infinite` | 用户后续确认的 id；与原版合成酵母 `wine_yeast_red` 对应 |

> 改 id 只需修改 `ModConstants.SyntheticBioreactorId`、`Textures/Items/<id>.png` 与两条本地化 key 即可，
> 配方表由常量自动派生，不需要改逻辑。

---

## 1. 需求与验收标准

### 1.1 功能需求

| 编号 | 需求 | 判定方式 |
| --- | --- | --- |
| F1 | 新增 `self_refilling_pheromone_perfume`，可从存档读回，可使用、显示、估值、带 `IMPORTANT_TAG` | 生成后检查名称/图标/描述/使用次数/自动补充标签/重要物品标记；存档→读档后仍存在且标记保留 |
| F2 | A1：拖 `pheromone_perfume` 到 `self_refilling_neuroactive_perfume` → 得到 `self_refilling_pheromone_perfume`，两件材料消失 | 拖拽松手后目标槽出现新物品，材料消失 |
| F3 | A2：拖 `neuroactive_perfume` 到 `self_refilling_pheromone_perfume` → 得到 `self_refilling_neuroactive_perfume`，两件材料消失 | 同上 |
| F4 | B1：拖 `wine_superyeast` 到原版 `wine_yeast_infinite` 或 B2 → 得到 `wine_superyeast_infinite` | 原版反应器与 B2 两种目标都验证 |
| F5 | B2：拖 `wine_yeast_red` 到原版 `wine_yeast_infinite` 或 B1 → 得到 `wine_yeast_red_infinite` | 原版反应器与 B1 两种目标都验证 |
| F6 | 两个新反应器可当酵母使用且不被消耗：发酵开始后回到物品栏 | 放进酒瓶点“开始发酵”，发酵开始后反应器回到背包/商店库存 |
| F7 | 新反应器带正确酵母强度（B1=4、B2=2）与非法标记（B2 产出仿冒酒） | 发酵剩余天数按强度递减；B2 参与时成品为仿冒酒 |
| F8 | 新物品使用指定贴图；缺贴图时回退原版并记录警告，不崩溃 | 图标为对应配色；临时移走 `Textures/Items` 后仍可启动 |
| F9 | 不使用 Harmony；不向游戏目录写入任何文件；不新增垃圾桶配方、不改任何原版 UI | 静态检查 DLL 引用与调用；游戏 `Mods/` 之外无写入 |
| F10 | 拖拽判定：只有合法组合才允许放下（悬停高亮为绿色），其它组合不产生副作用 | 拖错目标时不消耗任何物品 |
| F11 | B3：拖 `wine_yeast`（普通酵母）到 `wine_superyeast_infinite` 或 `wine_yeast_red_infinite` → 得到原版 `wine_yeast_infinite` | 两个目标各自验证；两件材料消失，产出发酵可用的原版反应器 |
| F12 | 把 `wine_superyeast_infinite` 放进酒瓶后，若预计酒分数 ≥6 则自动开始发酵；<6 则不开始 | 分别用 6 分与 5 分酒验证；开始后瓶子进入发酵状态 |
| F13 | 把 `wine_yeast_red_infinite` 放进酒瓶后，若预计酒分数 ≤0 或瓶内只有水则自动开始；1–5 分且有浆果时不开始 | 分别用 ≤0、1–5、空瓶（只加水）验证 |
| F14 | 模组设置中出现“启用自动酿造质量检查”开关，默认开启；关闭后两种反应器放入即无条件开始（仍需水） | 模组菜单 → 设置；切换并应用；重启后保持 |
| F15 | 原版 `wine_yeast_infinite` 保持原行为（不自动开始），不被本 Mod 修改 | 放入原版反应器后仍需手动点“开始发酵”；其 tag/文本不变 |

### 1.2 明确不做

- 不注册、不修改 `ExchangeManager.activeBarter`（参考 Mod 的两条垃圾桶配方本 Mod 不提供）。
- 不新增模组设置面板（本次需求没有开关需求，减少 UI 接触点）。
- 不修改任何原版物品的数值、描述、贴图或工厂返回逻辑；只**追加**拖拽目标回调。
- 不修改游戏本体文件；不向 `<游戏目录>` 写入；构建产物只留在本工程。
- 不引入 `System.IO`、反射、动态代码；`<Capabilities/>` 为空。
- 建议不与参考 Mod 同时启用（见第 7 章风险表；同时启用时本 Mod 会兼容其工厂，但同一物品会有两条获取途径）。

### 1.3 验收清单

- [ ] `dotnet build -c Release` 零 warning 零 error（引用游戏真实程序集）。
- [ ] `manifest.xml` 通过游戏 `ParseManifestCore` 的必填校验：`ID` / `Assemblies` / `Capabilities`。
- [ ] DLL 只引用游戏自带程序集。
- [ ] 新香水可生成、可使用、可存读档、3 晚补 1 次。
- [ ] A1/A2 拖拽各成功一次，材料各消耗 1 件。
- [ ] B1/B2 对原版反应器、B1、B2 三种目标都能转化。
- [ ] B2 反应器放进酒瓶发酵后产出仿冒酒，且反应器回到库存。
- [ ] 拖拽错误组合（如普通酵母→**原版**反应器、费洛蒙→费洛蒙、香水→反应器）无任何效果。
- [ ] 三张贴图尺寸/颜色正确，缺贴图不崩溃。

---

## 2. 逆向结论（实现依据）

### 2.1 物品拖拽系统

游戏里“把一个物品拖到另一个物品上”的完整链路（`GameItem`，`:198865`）：

| 成员 | 行号 | 说明 |
| --- | --- | --- |
| `MayTarget(GameItem targetItem)` | `:199855` | 拖拽过程中是否允许“放下”；`bool?` 组合用 OR 归约 |
| `CanTarget(GameItem targetItem)` | `:199906` | 放下后是否真正执行 |
| `Target(GameItem targetItem)` | `:199949` | 松手时真正执行 |

`MayTarget` / `CanTarget` 会检查以下委托（全部为 `public` 属性，可 `Delegate.Combine` 追加）：

| 委托 | 语义 |
| --- | --- |
| `mayItemTargetItemFunc` | 源物品自己判断“我能作用于任意目标” |
| `mayItemTargetThisFunc` | **目标物品判断“我能被该源物品作用”** ← 本 Mod 使用 |
| `mayThisTargetItemFunc` | 源物品判断“我能作用于这个目标” |
| （`can*` 同名三件） | 与上面对应的“执行许可” |
| `onItemTargetThisFunc` | **目标物品被作用时执行**（`Action<GameItem source, GameItem target>`）← 本 Mod 使用 |
| `onThisTargetItemFunc` | 源物品作用于目标时执行 |

判定为“任一委托返回 true，且没有返回 false 的委托”：

```csharp
// :199855 MayTarget
bool? flag2 = null;
bool? obj  = this.mayItemTargetItemFunc?.InvokeAllReduce(this, targetItem, BoolReduceOR);
bool? flag3 = targetItem.mayItemTargetItemFunc?.InvokeAllReduce(this, targetItem, BoolReduceOR);
flag2 |= obj | flag3;
bool? obj2 = this.mayThisTargetItemFunc?.InvokeAllReduce(this, targetItem, BoolReduceOR);
flag3      = targetItem.mayItemTargetThisFunc?.InvokeAllReduce(this, targetItem, BoolReduceOR);
// 再叠加 inventory / slot 级委托，最后 flag2 == true && flag != false 时返回 true
```

因此：**只要目标物品上有 `mayItemTargetThisFunc` / `canItemTargetThisFunc` / `onItemTargetThisFunc`，
且返回 true，就能让“任意源物品”拖到它身上。**

松手时（`EndDrag`，`:216341`，实际判定在 `:216398`）：

```csharp
if (lastItem != null && currentItem.MayTarget(lastItem) && currentItem.CanTarget(lastItem))
{
    ItemBehaviourManager.current.Target(currentItem, lastItem);
    if (currentItem.MayTarget(lastItem) && currentItem.CanTarget(lastItem))
    {
        currentItem.Target(lastItem);   // :199949
    }
}
```

`Target()` 的调用顺序（`:199949`）：

```csharp
this.onItemTargetItemFunc?.Invoke(this, targetItem);
targetItem.onItemTargetItemFunc?.Invoke(this, targetItem);
this.onThisTargetItemFunc?.Invoke(this, targetItem);
targetItem.onItemTargetThisFunc?.Invoke(this, targetItem);   // ← 我们的回调最后执行
```

对我们非常有利：目标回调最后执行，其它原版回调（如使用次数转移）都先跑完，我们再消耗两件物品并产出新物品。

`GameItemElement.Destroy()`（`:202383`）会立刻 `parentInventory.Expel(this)`、隐藏内容窗口、
并在帧末销毁 UI 对象；同一帧内继续访问其字段是安全的（原版工具箱升级 `:66131` 就是这么消耗被拖拽物品的）。

### 2.2 物品目录与工厂

- `Directory<T> : MonoBehaviour`（`:8087`）在 `Awake()` 里创建 `factoryDictionary`（`public` getter），
  再 `DirectoryMaster.AddDirectory(this)` → `InitDirectory()`。
- `Directory<T>.Create(identifier)`（`:8106`）取 `factoryDictionary[identifier]()`，
  返回后再写 `identifier` / `identifierName`。
- `Directory<T>.Add`（`:8141`）/ `Set`（`:8154`）/ `Remove`（`:8177`）均为 `public`。
- `DirectoryMaster.Item(id)`（`:8478`）→ `Create<GameItem>(id)` → 遍历所有 `Directory<GameItem>` 调用 `Create`。
  存档解码也走这里（`SaveManager.DecodeNodesInternal` `:227533`）。
- `ModItemDirectory`（`:16655`）在 `InitDirectory()` 里 `ModHook.FireOnModItemDirectoryInit(this)`，
  是官方给 Mod 的空目录。

**关键结论：** 原版物品（`self_refilling_neuroactive_perfume`、`wine_yeast_infinite`）
我们无法直接改写它们的工厂方法；但 `factoryDictionary` 是公开可写的字典，
可以**包一层**：保存原工厂 → 用“调用原工厂 + 追加回调”的工厂替换。
这样所有新生成/读档重建的原版物品都会自动获得拖拽回调。

`DirectoriesInit`（level1 场景对象）挂着全部 28 个物品目录组件（UnityPy 实测，`:21828` 等），
所以 `ModItemDirectory.gameObject.GetComponents<ItemDirectory>()` 可以一次拿到所有目录；
实现里还叠加 `Resources.FindObjectsOfTypeAll<ItemDirectory>()` 兜底。

### 2.3 两个“无限酵母”物品

`WineDirectory`（`:21828`）注册 6 个 id：

| id | 工厂 | 精灵 | 价值 | 行为 |
| --- | --- | --- | --- | --- |
| `wine_yeast` | `WineYeast()` | `yeast` | 10 | `InitYeast(item, 2)` |
| `wine_superyeast` | `WineSuperYeast()` | `superyeast` | 20 | `InitYeast(item, 4)` |
| `wine_yeast_red` | `WineYeastRed()` | `illegal_yeast` | 8 | `InitIllegalYeast(item, 2)` + 违禁 1 |
| `wine_yeast_infinite` | `YeastBioreactor()` | `yeast_gen` | 250 | `InitInfiniteYeast(item, 2)` |
| `wine_bottle` | `WineBottle()` | `wine_bottle` | 12 | 发酵容器 |
| `wine_berry` | `WineBerry()` | `wine_berry` | 14 | 原料 |

`WineHelper`（`:70565`）：

```csharp
// :71218
public static void InitYeast(GameItem item, int power)
{
    item.EnableTag("WINE_YEAST_TAG");
    item.ModifyTag("WINE_YEAST_POWER_INT", s => s.Enable().SetInt(power));
}

// :71227
public static void InitInfiniteYeast(GameItem item, int power)
{
    InitYeast(item, power);
    item.EnableTag("WINE_YEAST_REUSABLE_TAG");
}

// :71233
public static void InitIllegalYeast(GameItem item, int power)
{
    InitYeast(item, power);
    item.EnableTag("WINE_YEAST_ILLEGAL_TAG");
}
```

发酵开始（`StartFermentation` `:71023`）遍历容器里的所有物品：

```csharp
if (item2.IsTag("WINE_YEAST_TAG"))
{
    int yeastPower = item2.GetTagReadonly("WINE_YEAST_POWER_INT").GetInt();
    item.ModifyTag("WINE_YEAST_POWER_INT", s => s.Enable().SetInt(yeastPower));
    flag = true;
    if (item2.IsTag("WINE_YEAST_ILLEGAL_TAG"))
        item.EnableTag("WINE_COUNTERFEIT_TAG");
}
if (item2.IsTag("WINE_YEAST_REUSABLE_TAG"))
{
    item2.parentInventory?.Expel(item2);
    GraphUtils.EmporiumTryAdd(item2);          // 回到商店库存
}
else item2.Destroy();
```

这正是需求里“发酵开始时将返回物品栏，而不会被消耗”与“合成酵母 → 仿冒酒”的原版机制。
所以两个新反应器只要 `InitInfiniteYeast(..., power)`（B2 再补 `WINE_YEAST_ILLEGAL_TAG`）即可，
不需要任何 Harmony 或自定义发酵逻辑。

> 注意：`wine_yeast_red` 的中文名就是“合成酵母”（官方本地化 `:5550`），
> 不是新物品；B2 的原料就是它。

### 2.4 参考 Mod 的三个香水物品

`AmenitiesItemDirectory`（`:9404`）注册：

| id | 工厂 | 精灵 | 价值 | 使用次数 | 效果 |
| --- | --- | --- | --- | --- | --- |
| `neuroactive_perfume` | `NeuroactivePerfume()` `:10011` | `perfume1` | 150 | 5，用尽销毁，自动估值 30/次 | `perfumeInfluence = 1` |
| `self_refilling_neuroactive_perfume` | `SelfRefillingNeuroactivePerfume()` `:10065` | `eleanor_perfume` | 1000 | 5，用尽不销毁，每 3 天 +1，`IMPORTANT_TAG` | `perfumeInfluence = 1` |
| `pheromone_perfume` | `PheromonePerfume()` `:10082` | `perfume2` | 200 | 5，用尽销毁，自动估值 40/次，违禁 2 | `perfumeInfluence = 2` |

`self_refilling_neuroactive_perfume` 属于 `importantStoryItemIds`（`:38490`），
读档时会被重新打上 `IMPORTANT_TAG`——它只影响“随机偷窃/被抵押”的过滤，不影响交易与合成。
A2 的产物就是它，本 Mod 不额外加工。

香水使用规则（`InitNeuroactivePerfumeSpray` `:10026` / `PheromonePerfume` `:10082`）：

- 必须拥有物品、必须有当前顾客、当前顾客的 `perfumeInfluence` 不能等于目标编号（两种香水互斥）；
- 激活时 `UseCountHelper.Use(curItem)`、写 `perfumeInfluence`、`RefreshCounterItem()`、播放 `perfume_spray`；
- 自动补充物品用尽后不销毁，因此**必须**在 `canActivateSlotItemFunc` 里加 `UseCountHelper.CanUse`，
  否则 0/5 时还能无限喷。

`UseCountHelper`（`:66624`）：`InitUseCountItem` 写使用次数 tag 并自动追加“同 id 之间转移次数”的拖拽回调；
`InitAutoRefill(item, days)`（`:66789`）写 `USE_COUNT_REFILL_DAYS_INT` / `USE_COUNT_REFILL_PROGRESS_INT`；
`UseCountHelper.OnNight()`（`:37412`，`EmporiumEntry` 里的同名方法）在夜间为未满的物品累计进度。

### 2.5 生命周期与存档时序

- `IMod`（`:229973`）：`Init` / `OnEnable` / `OnDisable`；`ModLoader.LoadModDll`（`:234996`）
  会 `harmony.PatchAll` → `mod.Init` → `mod.OnEnable`。
- `ModHook`（`:232947`）事件：`OnModItemDirectoryInit`、`OnGameLoadedInit/Early/Normal/Late`、
  `OnNewGameStarted`、`OnModConfigApplied` 等。
- `PlayerStore.LoadGame()`（`:98269`）顺序：
  ```
  FireOnGameLoadedInit()              // 此时目录已 Awake，适合挂工厂
  ES3.LoadInto("playerStore")
  ...
  FireOnGameLoadedNormal()
  DecodeSaveItem(...)                 // 物品经 DirectoryMaster.Item → 工厂重建
  ...
  FireOnGameLoadedLate()              // 全部物品就绪，适合补挂/刷新
  ```
- 新游戏：`EmporiumEntry.Start()`（`:219792`）→ `PlayerStore.StartNewGame()` → `AddStartingItem()`
  → `NewGameData.HandleInitialItem()`，其末尾触发 `FireOnNewGameStarted`（`:97025`）。
  也就是说**新游戏的起始物品先创建、钩子后触发**，所以新游戏侧需要“补挂已有物品”。

由此得到本 Mod 的安装时机：

| 内容 | 时机 |
| --- | --- |
| 三个新物品工厂 | `OnModItemDirectoryInit`（每场景一次） |
| 原版物品工厂包层 + 对已有物品补挂 | `OnGameLoadedInit`、`OnGameLoadedLate`、`OnNewGameStarted`（幂等） |
| 读档后的新物品贴图/flavor/估值归一 | `OnGameLoadedLate` |

---

## 3. 实现规格

### 3.1 新物品定义

#### 3.1.1 `self_refilling_pheromone_perfume`（沿用参考 Mod）

| 字段 | 取值 |
| --- | --- |
| 名称 | `“本源”自动补充费洛蒙香水` |
| 描述 | `使用后，与当前顾客的交易收益将提升25%。你同时只能获得一种香水效果的增益。会自动补充。` |
| flavor | `“本源”香水的高端版本。瓶盖里的“同步”香水储液仓会自发地嬗变为调制信息素。` |
| 精灵 | Mod 贴图 `Textures/Items/self_refilling_pheromone_perfume.png`（32×48，来自参考 Mod） |
| 回退精灵 | `Items/items_misc` / `eleanor_perfume` |
| 种类 | `ContrabandHelper.InitContrabandItem(item, 2)` + `LUXURY_ITEM` |
| 制造商 | `solana` |
| 价值 | 1500（固定，喷洒不折价） |
| 使用次数 | 5，可转移，用尽不销毁 |
| 自动补充 | 每 3 天 +1 |
| 香水效果 | `perfumeInfluence = 2` |
| 音效 | `AudioHelper.InitGlass` |
| 特殊标记 | `IMPORTANT_TAG`（重要物品：`GeneralHelper.IsEligibleForRepo` 会将其排除，随机偷窃/抵押不会选中；读档时由 tag 持久化保留） |

#### 3.1.2 `wine_superyeast_infinite`（超级酵母生物反应器）

| 字段 | 取值 |
| --- | --- |
| 名称 | `超级酵母生物反应器` |
| 描述 | `超级酵母的无限来源。发酵开始时将返回物品栏，而不会被消耗。` |
| flavor | `一个能够自我维持并不断重新生长出超级酵母的培养缸。` |
| 精灵 | `Textures/Items/wine_superyeast_infinite.png`（32×32，重着色） |
| 回退精灵 | `Items/items_winemaking` / `yeast_gen` |
| 价值 | 300 |
| 种类 | `HOUSEHOLD_GOOD` |
| 酵母 | `WineHelper.InitInfiniteYeast(item, 4)`（强度 4，可复用） |

#### 3.1.3 `wine_yeast_red_infinite`（合成酵母生物反应器）

| 字段 | 取值 |
| --- | --- |
| 名称 | `合成酵母生物反应器` |
| 描述 | `合成酵母的无限来源。发酵开始时将返回物品栏，而不会被消耗。` |
| flavor | `一个能够自我维持并不断合成出类酵母物质的“培养缸”。` |
| 精灵 | `Textures/Items/wine_yeast_red_infinite.png`（32×32，重着色） |
| 回退精灵 | `Items/items_winemaking` / `yeast_gen` |
| 价值 | 基础 140；中级违禁品（`CONTRABAND_LEVEL_MID`），市场加价 70% 后为 **238** |
| 种类 | `HOUSEHOLD_GOOD` + `CONTRABAND` |
| 违禁 | `ContrabandHelper.InitContrabandItem(item, 2)`（中级违禁品标签） |
| 酵母 | `WineHelper.InitInfiniteYeast(item, 2)` + `EnableTag("WINE_YEAST_ILLEGAL_TAG")`（强度 2，可复用，产仿冒酒） |

### 3.2 拖拽配方表

| # | 源（被拖起） | 目标（放下处） | 产物 | 消耗 |
| --- | --- | --- | --- | --- |
| A1 | `pheromone_perfume` | `self_refilling_neuroactive_perfume` | `self_refilling_pheromone_perfume` | 源 + 目标 |
| A2 | `neuroactive_perfume` | `self_refilling_pheromone_perfume` | `self_refilling_neuroactive_perfume` | 源 + 目标 |
| B1-a | `wine_superyeast` | `wine_yeast_infinite` | `wine_superyeast_infinite` | 源 + 目标 |
| B1-b | `wine_superyeast` | `wine_yeast_red_infinite` | `wine_superyeast_infinite` | 源 + 目标 |
| B2-a | `wine_yeast_red` | `wine_yeast_infinite` | `wine_yeast_red_infinite` | 源 + 目标 |
| B2-b | `wine_yeast_red` | `wine_superyeast_infinite` | `wine_yeast_red_infinite` | 源 + 目标 |
| B3-a | `wine_yeast` | `wine_superyeast_infinite` | `wine_yeast_infinite` | 源 + 目标 |
| B3-b | `wine_yeast` | `wine_yeast_red_infinite` | `wine_yeast_infinite` | 源 + 目标 |

规则：

1. 产物按“净值”创建（新香水固定 5/5，不继承材料剩余次数/补充进度）；
2. 产物优先放回**目标原来的父容器**；放不下时走原版 `GraphUtils.EmporiumTryAdd` 的商店级回退链；
3. 源与目标必须是玩家拥有（`GeneralHelper.IsItemOwned`）、未销毁、且不是同一件物品；
4. 源或目标任一不满足时不消耗任何东西；
5. 只有上表列出的组合会通过 `MayTarget` / `CanTarget`；其它组合连“绿色高亮”都不会出现。

### 3.3 关键实现：给原版物品追加拖拽回调

三个新物品由我们自己的工厂创建，直接在工厂末尾 `Attach(item, id)` 即可。
四个原版物品需要包工厂：

| 原版 id | 追加的回调 | 原因 |
| --- | --- | --- |
| `self_refilling_neuroactive_perfume` | 目标侧（`may/can/onItemTargetThisFunc`） | A1 的目标 |
| `wine_yeast_infinite` | 目标侧 | B1/B2 的目标 |
| `pheromone_perfume` | 源侧（`may/canThisTargetItemFunc`） | A1 的源；原版 `UseCountHelper` 给它装了“仅同 id 可拖拽”的规则，false 会否决整次拖拽 |
| `neuroactive_perfume` | 源侧 | A2 的源；同上 |

> **为什么源侧也要加：** `GameItem.MayTarget` / `CanTarget` 把
> `mayThisTargetItemFunc`（源判断“我能作用于这个目标”）的返回值与其它委托做 **AND** 归约；
> `UseCountHelper.InitUseCountItem(transferable: true)` 会给每个可转移次数的物品装一个
> “只有同 id 才允许”的 `mayThisTargetItemFunc`。对 A1/A2 这种“不同 id 的香水合成”，它会返回 false，
> 从而否决整次拖拽——即使目标侧的 `mayItemTargetThisFunc` 返回 true。
> 在同一字段内追加一个“命中本 Mod 配方就返回 true”的回调后，`InvokeAllReduce(BoolReduceOR)`
> 会把 `false || true` 归约为 true，否决被解除；同 id 转移的原有行为保持不变。

```csharp
// 伪代码（VanillaItemHooks.cs）
ItemDirectory[] dirs = modItemDirectory.gameObject.GetComponents<ItemDirectory>();
foreach (var dir in dirs)
{
    if (dir.factoryDictionary == null) continue;
    foreach (string id in VanillaHookItemIds)   // 2 个目标 + 2 个源
    {
        if (!dir.factoryDictionary.TryGetValue(id, out Func<GameItem> original)) continue;

        Func<GameItem> wrapper = () => ItemCombinations.Attach(original(), id);
        dir.factoryDictionary[id] = wrapper;                // 公开字典，直接替换
        _wrappers[(dir, id)] = wrapper;                     // 记录，便于幂等/卸载
        _originals[(dir, id)] = original;
    }
}
```

幂等保护：

- 若 `factoryDictionary[id]` 已经等于我们上次写入的 wrapper，则跳过（避免 `wrapper(wrapper(...))`）；
- 若中途有别的 Mod 又替换了工厂，下一次安装会把我们的 wrapper 套在它外面（保留对方逻辑）；
- `OnDisable` 时若当前工厂仍是我们的 wrapper，则还原 `original`；
- 目录实例按**引用**缓存（`RuntimeHelpers.GetHashCode` 比较），因为游戏的 `DirectoryMaster`
  是静态表：返回主菜单时场景组件会被销毁，但静态表仍用这些实例的工厂创建物品。

补挂已有物品（新游戏起始物品、以及任何漏网实例）：

```csharp
foreach (GameItem item in EmporiumEntry.Instance.GetAllItems())
{
    if (ItemCombinations.IsTarget(item.identifier))
        ItemCombinations.Attach(item, item.identifier);
}
```

`Attach` 自身也做去重：检查委托调用链里是否已有同名方法，避免同一物品被追加两次而在一次拖拽里连续触发两次合成。

### 3.4 回调实现

```csharp
// MayItemTargetThis
internal static bool MayItemTargetThis(GameItem source, GameItem target)
{
    return FindCombination(source, target) != null;
}

// 源侧：解除 UseCountHelper 的“仅同 id”否决
internal static bool MayThisTargetItem(GameItem source, GameItem target)
{
    return FindCombination(source, target) != null;
}

// OnItemTargetThis（最后执行）
internal static void OnItemTargetThis(GameItem source, GameItem target)
{
    Combination combination = FindCombination(source, target);
    if (combination == null) return;
    if (!FindsOwnedPair(source, target)) return;

    GameInventory destination = target.parentInventory;

    GameItem output = DirectoryMaster.Item(combination.OutputItemId);
    if (output == null) { Debug.LogError(...); return; }

    source.Destroy();
    target.Destroy();
    GraphUtils.EmporiumTryAdd(destination, output);

    if (combination.IsPerfume)
        AudioManager.Instance.Play2("perfume_spray");
    else
        AudioManager.Instance.TryPlayOne("glass_drop", "light_click");
}
```

- `FindCombination` 用 `identifier`（`StringComparison.Ordinal`）匹配，O(8) 线性查表。
- 先建产物再销毁材料：即使产物创建失败也不会白吃材料。
- `Input` 的拖拽体积/堆叠：每次只处理一件（源物品整体消耗），和原版“绷带→玻璃碎片”一致。

### 3.5 读档刷新

`OnGameLoadedLate` 时对所有本 Mod 相关物品：

- 新香水：若缺少贴图 → 回退 `eleanor_perfume`；否则指向 Mod 贴图；名称/描述/flavor 强制为当前本地化文本；
  `unitValue` 归一为 1500、补 `IMPORTANT_TAG`、移除 `USE_COUNT_AUTO_VALUE_BOOL`（兼容参考 Mod 旧存档）。
- 两个反应器：修正精灵；本地化文本；`unitValue` 归一为 300/240；重新确保无限酵母 tag 与（B2 的）非法酵母 tag。

### 3.6 贴图重着色

原版 `yeast_gen`（32×32，RGBA）三组颜色替换：

| 原 RGB | B1 超级（紫） | B2 合成（暗红） |
| --- | --- | --- |
| `204,185,135` | `183,112,195` | `138,55,47` |
| `187,145,101` | `149,86,153` | `116,49,59` |
| `169,104,71` | `116,61,112` | `94,43,69` |

> 合成反应器的原版贴图自带一条 `116,49,59` 的深色颈环；1.0.2 的映射同样把它变为
> `138,55,47`，因此最终只剩 138 / 116 / 94 三档红色，不会残留旧颈环颜色。

- 只改 RGB，alpha 原样保留；
- 输出 32×32 RGBA PNG（Point 过滤由游戏 Mod 贴图加载器负责）；
- 生成脚本：`_reference/tools/recolor_sprite.py`。

### 3.7 自动酿造（WineAutoStart）

#### 触发点

`GameItem.onSlotAddItemFunc` 在物品被放入任意 `GameInventory` 之后调用
（`GameGridInventory.UncheckedAccept`，`:195934`；此时 `item.parentInventory` 已经是目标容器）。
给 `wine_superyeast_infinite` / `wine_yeast_red_infinite` 追加该回调；回调里：

1. `WineAutoStart._loading`（`OnGameLoadedInit` 置位、`OnGameLoadedLate` 清除）或
   `SaveManager.IsDecoding` 为 true 时直接返回——读档重建容器时不误触发；
   注意 `PlayerStore.DecodeSaveItem` 的最后一次 `UncheckedAccept` 发生在 `IsDecoding`
   恢复 false 之后，所以必须同时用这个加载窗口标志；
2. `PlayerStore.Instance == null` 时返回；
3. 用 `GraphUtils.FindParentType<GameItem>(inventory, i => i.IsTag("WINE_CONTAINER_TAG"))`
   找到酒瓶；
4. 用 `LetterboxManager.RunNextUpdate(...)` 延后一帧再执行——此时 `UncheckedAccept`
   已完全结束，`StartFermentation()` 再移动物品不会破坏容器记账。

#### 检查条件

延后执行时重新确认：

- 瓶子仍存在、带 `WINE_CONTAINER_TAG`、`WINE_CONTAINER_STATE == 0`；
- `WaterHelper.GetCurrentCapacityML(bottle) >= WineHelper.FERMENTATION_MIN_ML`（749ml）；
- 触发的那件 bioreactor 仍在瓶内。

预计酒分数与 `WineHelper.StartFermentation` 的算法一致：

```
score = bottle.WINE_SCORE_INT                      // 通常为 0
      + Σ 每个浆果的 BERRY_CONDITION_INT（<0 时 +1）
      + (浆果数量 >= 2 ? 1 : 0)
      + (瓶内存在任意 WINE_YEAST_TAG ? 1 : 0)      // 酵母本身 +1（不只是非法酵母）
      + WineHelper.GetWaterQualityScore(bottle)
```

| 触发物品 | 检查（开关开启时） |
| --- | --- |
| `wine_superyeast_infinite` | `score >= 6`（`GetWineQualityTier` 的 Master Vintage 档） |
| `wine_yeast_red_infinite` | `score <= 0` **或** 浆果数量为 0（只加了水） |

- 检查通过后直接调用 `WineHelper.StartFermentation(bottle)`；
  该函数本身不检查“必须有原料”，因此空瓶（只加水）也能按需求开始；
- 开始后 bioreactor 仍按原版“无限酵母”逻辑被送回物品栏，这是原版行为，不是本 Mod 额外移动；
- **原版 `wine_yeast_infinite` 不添加任何自动开始回调，保持原行为**（需手动点“开始发酵”）。

#### ModConfig 开关

| 项 | 值 |
| --- | --- |
| 分组 | `自动酿造 / Auto brewing` |
| key | `autostart_quality_check_enabled` |
| 默认 | `true` |
| 关闭效果 | 跳过上表的分数/空瓶检查；放入即开始（仍需 749ml 水且瓶子空闲） |
| 持久化 | 游戏写入 `ModConfigs/accumulation_lab.json`，由 `ModConfig` 管理 |

`ModSettings.Initialize()` 在 `Init()` 中调用 `ModConfig.Define<bool>(...)`；
`ModConfig.HasSettings(modId)` 为 true 后模组菜单自动出现“设置”按钮，无需自绘 UI。

---

## 4. 工程结构与模块设计

### 4.1 目录树

```
Mod-ProbablyStolen-AccumulationLab-1.0.2/
├─ AccumulationLab.csproj                 # 根 csproj（仿照参考工程）
├─ AccumulationLab.dll                    # 构建产物（构建后复制到根目录）
├─ manifest.xml
├─ Source/
│  ├─ AccumulationLabMod.cs               # IMod 入口：订阅/退订所有钩子
│  ├─ ModConstants.cs                     # 全部 id / 数值 / 本地化 key
│  ├─ Localization.cs                     # ModHelper.GetLocalized 安全封装
│  ├─ ModSprites.cs                       # Mod 贴图的应用/回退/读档刷新
│  ├─ PerfumeAutoRefillItem.cs            # 新香水工厂 + 贴图 + 读档刷新
│  ├─ BioreactorItems.cs                  # 两个新反应器工厂 + 贴图 + 读档刷新
│  ├─ ItemCombinations.cs                 # 8 条拖拽配方 + 回调 + Attach/Detach
│  ├─ VanillaItemHooks.cs                 # 原版物品工厂包层（幂等/卸载）
│  ├─ WineAutoStart.cs                    # 放入酒瓶后自动开始发酵 + 质量/空瓶检查
│  ├─ ModSettings.cs                      # ModConfig 开关（质量检查）
│  └─ ItemRegistry.cs                     # 三个新物品在 ModItemDirectory 的注册/注销
├─ Localization/
│  ├─ zh.csv
│  └─ en.csv
├─ Textures/
│  └─ Items/
│     ├─ self_refilling_pheromone_perfume.png
│     ├─ wine_superyeast_infinite.png
│     └─ wine_yeast_red_infinite.png
├─ Documents/
│  ├─ DEVELOPER.md                        # 本文档
│  └─ REVERSE_ENGINEERING.md              # API 摘录、行号索引、复现命令
└─ _reference/                            # 保留的反编译/提取产物（见第 8 章）
   ├─ game-bin/
   ├─ decompiled/
   ├─ localization/
   ├─ sprites/
   └─ tools/
```

### 4.2 类职责

| 类型 | 职责 |
| --- | --- |
| `AccumulationLabMod` | `IMod` 实现；`Hook()` / `Unhook()`，其余全部委托给静态类 |
| `ModConstants` | 所有 id、数值、本地化 key 的单一来源 |
| `ItemRegistry` | 在 `ModItemDirectory` 注册/注销三个新物品；处理“已被其它 Mod 注册”的情况 |
| `ModSprites` | 应用 Mod 贴图并计算格子形状；缺贴图时回退原版；读档时只改精灵不改形状 |
| `PerfumeAutoRefillItem` | 新香水工厂、贴图回退、读档归一 |
| `BioreactorItems` | 两个反应器工厂、贴图回退、读档归一 |
| `ItemCombinations` | 配方表、`May/Can/On` 回调、`Attach` / `Detach` / 去重 |
| `VanillaItemHooks` | 包原版工厂、幂等记录、卸载还原 |
| `WineAutoStart` | 监听 bioreactor 放入酒瓶；计算预计酒分数；按规则自动 `StartFermentation` |
| `ModSettings` | 模组设置页的“自动酿造质量检查”开关（`ModConfig`） |
| `Localization` | 读取 Mod 本地化，缺失时回退内置中文 |

### 4.3 命名与常量

| 常量 | 值 |
| --- | --- |
| `ModId` | `accumulation_lab` |
| 新香水 id / 贴图 key | `self_refilling_pheromone_perfume` |
| B1 id / 贴图 key | `wine_superyeast_infinite` |
| B2 id / 贴图 key | `wine_yeast_red_infinite` |
| 原版目标 1 | `self_refilling_neuroactive_perfume` |
| 原版目标 2 | `wine_yeast_infinite` |
| 普通酵母 id | `wine_yeast` |
| 香水效果编号 | 2 |
| 使用次数 / 补充天数 | 5 / 3 |
| 香水价值 | 1500 |
| 香水特殊标记 | `IMPORTANT_TAG` |
| B1 / B2 价值 | 300 / 140（合成反应器为中级违禁品，加价后 238） |
| B1 / B2 酵母强度 | 4 / 2 |
| 自动酿造检查开关 key | `autostart_quality_check_enabled`（默认 `true`） |

### 4.4 本地化

`ModLoader.LoadLocalization`（`:235193`）读取 `Localization/*.csv`，文件名即 locale；
格式为 `key,value`，仅以**第一个英文逗号**分隔；值若以 `"` 开头且以 `"` 结尾会去掉外层引号并把 `""` 还原为 `"`，
`\n` 会转成换行。`ModHelper.GetLocalized(modId, key)`（`:231414`）先查当前 locale，再回退 `en`。

本 Mod 的 key：

```
item_self_refilling_pheromone_perfume_name / _desc / _flavor
item_wine_superyeast_infinite_name / _desc / _flavor
item_wine_yeast_red_infinite_name / _desc / _flavor
option_autostart_check_label / option_autostart_check_tooltip
```

代码内置中文兜底，缺 `Localization/` 时不会显示成 key。

---

## 5. 构建与部署

### 5.1 环境

- .NET SDK 6.0（已验证 `6.0.420`）
- `netstandard2.1`
- 引用游戏真实程序集（`Private=false`，不随包分发）：
  `Assembly-CSharp.dll`、`UnityEngine.CoreModule.dll`

### 5.2 命令

```powershell
cd Mod-ProbablyStolen-AccumulationLab-1.0.2
dotnet build AccumulationLab.csproj -c Release `
  -p:GameDir="D:\Program Files (x86)\Steam\steamapps\common\Probably Stolen"
```

构建后 `CopyDllToProjectRoot` 会把 DLL 复制到工程根目录，与 `manifest.xml` 同级。

### 5.3 产物布局

```
Mod-ProbablyStolen-AccumulationLab-1.0.2/
├─ AccumulationLab.csproj
├─ AccumulationLab.dll
├─ manifest.xml
├─ Source/ Localization/ Textures/ Documents/ _reference/
├─ Dist/accumulation-lab/        # 可直接复制到 <游戏目录>/Mods/ 的运行包
└─ bin/ obj/（不发布）
```

`Dist/accumulation-lab/` 每次构建后需要重新生成（或手动复制根目录的 DLL/manifest/Localization/Textures），
它与上面“安装（玩家操作）”的目录结构完全一致。

### 5.4 安装 / 卸载（玩家操作）

把 `Dist/accumulation-lab/` 整个文件夹复制到 `<游戏目录>/Mods/`，即：

```
<游戏目录>/Mods/accumulation-lab/
├─ manifest.xml
├─ AccumulationLab.dll
├─ Localization/
│  ├─ en.csv
│  └─ zh.csv
└─ Textures/
   └─ Items/
      ├─ self_refilling_pheromone_perfume.png
      ├─ wine_superyeast_infinite.png
      └─ wine_yeast_red_infinite.png
```

启动游戏 → 模组菜单启用 → 重启。卸载时在模组菜单关闭并删除该文件夹；
存档中的新物品会因目录缺失退化为空白物品（原版行为）。

> 本工程遵守任务约束：**不向游戏目录写入任何文件**，所有构建产物只留在工作区。

---

## 6. 测试计划

### 6.1 静态验证（可自动）

| 检查 | 方法 | 期望 |
| --- | --- | --- |
| 编译 | `dotnet build -c Release` | 0 error / 0 warning |
| 清单 | XML 解析 + 对照 `ParseManifestCore` 必填项 | ID 合法、Assemblies 非空、Capabilities 为空 |
| 引用白名单 | `ilspycmd --ilcode` 或 `_reference/tools/verify.ps1` | 只含 `mscorlib`/`netstandard`/`Assembly-CSharp`/`UnityEngine.*` |
| 禁用 API | 检查 IL 无 `System.IO` / `Reflection` / `Harmony` | 无 |
| id 唯一 | 对照 `DirectoryMaster.GetIdentifierList` 的原版 id 列表 | 三个 id 与原版无冲突 |
| 贴图 | 尺寸 32×48 / 32×32 RGBA；旧 RGB 计数为 0 | 通过 |
| 配方表 | 8 条组合覆盖 2 个原版目标 + 2 个新目标 | 通过 |

### 6.2 运行时手测（需实机）

| 编号 | 步骤 | 期望 |
| --- | --- | --- |
| T1 | 获得 `“同步”自动补充神经活性香水` 与 `“本源”费洛蒙香水`，后者拖到前者 | 两件消失，得到 `“本源”自动补充费洛蒙香水` |
| T2 | 获得 `“同步”神经活性香水`，拖到 T1 产物 | 两件消失，得到 `“同步”自动补充神经活性香水` |
| T3 | 使用新香水 | 顾客收益 +25%，次数 5→4，估值仍 1500；不能与神经活性叠加 |
| T4 | 连续 3 晚睡觉 | 使用次数 +1，提示显示补充进度 |
| T5 | 超级酵母拖到原版反应器 | 两件材料消失，得到 `超级酵母生物反应器` |
| T6 | 合成酵母拖到原版反应器 | 两件材料消失，得到 `合成酵母生物反应器` |
| T7 | 超级酵母拖到合成反应器 / 合成酵母拖到超级反应器 | 互相转化成功 |
| T8 | 两种新反应器分别与莓果、水放进酒瓶发酵 | 反应器回到库存、不消耗；B2 产出仿冒酒 |
| T9 | 普通酵母拖到**原版**反应器；费洛蒙拖到费洛蒙；香水拖到反应器 | 无绿色高亮、无消耗 |
| T10 | 存档 → 退出 → 读档 | 三个新物品仍在，拖拽仍有效（工厂包层已重装） |
| T11 | 移走 `Textures/Items` 启动 | 回退原版 `yeast_gen` / `eleanor_perfume`，日志警告，不崩溃 |
| T12 | 关闭 Mod 后读档 | 不崩溃；新物品退化为空白物品（预期） |
| T13 | 普通酵母分别拖到 B1、B2 | 两件材料消失，得到原版 `酵母生物反应器` |
| T14 | T13 得到的原版反应器再拖超级酵母 | 再次变成超级酵母生物反应器（往返闭环） |
| T15 | 酒瓶里放好浆果/水，预计分数 ≥6，再放入 `wine_superyeast_infinite` | 不点“开始发酵”，自动进入发酵状态 |
| T16 | 预计分数 5，再放入 `wine_superyeast_infinite` | 不自动开始；手动点“开始发酵”仍可开始 |
| T17 | 只加水（无浆果），放入 `wine_yeast_red_infinite` | 自动开始（空瓶检查通过） |
| T18 | 预计分数 1–5 且有浆果，放入 `wine_yeast_red_infinite` | 不自动开始 |
| T19 | 预计分数 ≤0，放入 `wine_yeast_red_infinite` | 自动开始 |
| T20 | 模组菜单 → 设置：关闭“启用自动酿造质量检查”，分别用不合格的分数放两种反应器 | 都自动开始（仍需 749ml 水）；重启后开关保持 |
| T21 | 放入原版 `wine_yeast_infinite` | 不自动开始，仍需手动点“开始发酵”（原版未被修改） |
| T22 | 查看 `wine_yeast_red_infinite` 的 tooltip/估值 | 基础价 140；显示中级违禁品；市场加价 70% 后 238 |

### 6.3 兼容性

- 与只改 `activeBarter` 的 Mod 无交集（本 Mod 不碰交易所）。
- 与改 `ModItemDirectory` 的 Mod 共存：各自注册不同 id。
- 与参考 Mod 同时启用：见第 7 章；建议只启用其一。

---

## 7. 风险与对策

| 风险 | 影响 | 对策 |
| --- | --- | --- |
| 原版 `UseCountHelper` 的“仅同 id”拖拽规则 | A1/A2 被源侧 false 否决，拖拽无绿色高亮 | 在源侧同一字段追加“命中本 Mod 配方返回 true”的回调，`BoolReduceOR` 归约后解除否决，同 id 转移不受影响 |
| 原版物品工厂被别的 Mod 替换 | 我们的拖拽回调丢失 | 每次读档/新游戏重新“包一层”，保留对方工厂为内层 |
| 重复包层 | 回调触发两次，材料被吃两次 | 记录 wrapper 并比较；`Attach` 再按方法去重 |
| 新游戏起始物品早于钩子创建 | 起始反应器/香水不能拖拽 | `OnNewGameStarted` 补挂 `GetAllItems()` |
| 读档时物品重新入槽 | 自动酿造在存档重建时误触发 | `onSlotAddItemFunc` 里检查 `SaveManager.IsDecoding`，读档期间直接返回 |
| 自动开始时机在 `UncheckedAccept` 内 | 容器记账未完成就被 `StartFermentation` 移动物品 | 用 `LetterboxManager.RunNextUpdate` 延后一帧执行 |
| 预计分数算法与 `StartFermentation` 漂移 | 检查通过但实际分数不同 | 逐行复刻 `BERRY_CONDITION_INT`、≥2 浆果 +1、**任意酵母 +1**、水质分数；两者都基于同一组 child 计算 |
| 空瓶自动开始绕过 `TryStartFermentation` | 原版“原料不足”提示被跳过 | 这是需求要求的行为；仍检查 `WINE_CONTAINER_STATE == 0` 与 749ml 水 |
| 水/浆果在 bioreactor 之后才加入 | 不会再次触发自动开始 | 触发点定义为“放入 bioreactor 时”；玩家可取出再放入以重新判定 |
| 一次拖拽同时触发原版“同 id 次数转移” | 次数被转移后再被合成 | 我们的组合源/目标 id 不同，次数转移条件不成立 |
| 目标容器空间不足 | 产物被回退到商店其它容器甚至销毁 | 使用原版 `EmporiumTryAdd` 回退链；先建产物再销毁材料 |
| 拖拽时源/目标被其它回调销毁 | 空引用 | `IsDestroyed()` + `IsItemOwned` 双重检查 |
| 与参考 Mod 同时安装 | 两个 Mod 争抢 `self_refilling_pheromone_perfume` 注册；参考 Mod 的垃圾桶配方仍在，可能用它自己的工厂产出该物品 | 本 Mod 的注册逻辑会包住对方工厂并补齐拖拽回调/文本/价值；仍建议只启用本 Mod（否则同一物品有两条获取途径） |
| 新香水带 `IMPORTANT_TAG` | 该物品不会成为随机偷窃 / 抵押事件的目标；丢弃/出售等其它规则不变 | 按需求添加；只影响 `GetRandomItem` 与 `IsEligibleForRepo`，不影响交易、使用、自动补充与合成 |
| A2 反复合成原版剧情物品 | 原版 `self_refilling_neuroactive_perfume` 自带 `IMPORTANT_TAG`，可被复制 | 这是需求指定行为；文档说明 |
| 数值（B1/B2 价值）需求未指定 | 经济平衡偏差 | 按用户要求取 300 / 140；合成反应器为中级违禁品，70% 加价后 238；如要收紧可直接下调 `ModConstants` 中的常量 |
| 贴图目录缺失 | 图标空白 | 回退原版精灵并 `LogWarning` |
| 卸载后存档含新物品 | 空白物品 | 原版对未知 id 的行为，文档说明 |

---

## 8. 反编译与参考资料保留

### 8.1 已保留内容

| 路径 | 内容 |
| --- | --- |
| `_reference/game-bin/` | 游戏原始 `Assembly-CSharp.dll`、`Assembly-CSharp-firstpass.dll` 副本 |
| `_reference/decompiled/Assembly-CSharp/` | ILSpy 单文件反编译（24.5 万行） |
| `_reference/decompiled/installed-mods/` | 已安装的其它 Mod 反编译（用于确认 Mod API 用法） |
| `_reference/localization/` | 11 种语言的官方字符串表（CSV，由 Unity Localization bundle 合并 key） |
| `_reference/sprites/` | `yeast_gen.png`（32×32）、`superyeast.png`、`yeast.png`、`illegal_yeast.png`、参考 Mod 香水贴图 |
| `_reference/tools/` | `decompile.ps1`、`extract_localization.py`、`extract_sprite.py`、`recolor_sprite.py`、`check_assets.py`、`verify.ps1` |

### 8.2 重新生成

```powershell
$root = "C:\Users\Administrator\Documents\DeepSeek Harness\Mod-ProbablyStolen-AccumulationLab-1.0.2"
$game = "D:\Program Files (x86)\Steam\steamapps\common\Probably Stolen"

# 反编译
pwsh -File "$root\_reference\tools\decompile.ps1"

# 本地化提取（Unity Localization bundle → CSV）
python "$root\_reference\tools\extract_localization.py" `
  "$game\Probably Stolen_Data\StreamingAssets\aa\StandaloneWindows64" `
  "$root\_reference\localization"

# 贴图提取
python "$root\_reference\tools\extract_sprite.py" `
  "$game\Probably Stolen_Data" "$root\_reference\sprites" yeast_gen superyeast yeast illegal_yeast

# 反应器贴图重着色（输出到 Textures/Items）
python "$root\_reference\tools\recolor_sprite.py"

# 本地化/贴图静态检查 + DLL/清单校验
python "$root\_reference\tools\check_assets.py"
pwsh -File "$root\_reference\tools\verify.ps1"
```

### 8.3 关键行号索引（Assembly-CSharp.decompiled.cs）

| 主题 | 行号 |
| --- | --- |
| `Directory<T>` | 8087 |
| `DirectoryMaster` / `Item()` | 8232 / 8478 |
| `AmenitiesItemDirectory` | 9404 |
| `NeuroactivePerfume` / `InitNeuroactivePerfumeSpray` | 10011 / 10026 |
| `SelfRefillingNeuroactivePerfume` | 10065 |
| `PheromonePerfume` | 10082 |
| `ItemDirectory` / `CreateEmptyItem` | 13943 / 13950 |
| `ModItemDirectory` | 16655 |
| `WineDirectory` | 21828 |
| `YeastBioreactor` | 21874 |
| `WineHelper` | 70565 |
| `TryStartFermentation` / `StartFermentation` | 70987 / 71023 |
| `GetWineQualityTier` / `GetWaterQualityScore` | 70613 / 70636 |
| `GameItem.onSlotAddItemFunc` 调用点 | 195934 |
| `LetterboxManager.RunNextUpdate` | 218893 |
| `SaveManager.IsDecoding` | 227388 |
| `ModConfig` / `ConfigEntry<T>` | 230117 / 230437 |
| `InitYeast` / `InitInfiniteYeast` / `InitIllegalYeast` | 71218 / 71227 / 71233 |
| `UseCountHelper` | 66624 |
| `InitUseCountItem` | 66646 |
| `InitAutoRefill` | 66789 |
| `EmporiumEntry` | 219614 |
| `EmporiumEntry.Start` | 219792 |
| `EmporiumEntry.GetAllItems` | 221010 |
| `AddStartingItem` | 220715 |
| `NewGameData.HandleInitialItem` 末尾 `FireOnNewGameStarted` | 97025 |
| `PlayerStore.LoadGame` | 98269 |
| `DecodeSaveItem` | 98394 |
| `GameItem` | 198865 |
| `GameItem.MayTarget` / `CanTarget` / `Target` | 199855 / 199906 / 199949 |
| `GameItem.SetSprite` / `SetSpriteAndShapeFromMod` | 199175 / 199245 |
| `GameItemElement` | 201462 |
| `GameItemElement.Destroy` / `IsDestroyed` | 202383 / 202409 |
| `ItemBehaviourManager` | 192026 |
| `ItemTargetBehaviour` | 192300 |
| `GraphUtils.EmporiumTryAdd` / `TryAcceptAll` | 192543 / 192697 |
| `EndDrag` | 216341 |
| `IMod` | 229973 |
| `ModHook` | 232947 |
| `ModLoader.LoadModDll` | 234996 |
| `ModLoader.LoadTextures` / `LoadLocalization` | 235127 / 235193 |
| `LoadedMod` | 235355 |
| `ModHelper.GetLocalized` | 231414 |
| `AudioManager.Play2` / `TryPlayOne` | 187512 / 187570 |
| `GeneralHelper.importantStoryItemIds` | 38490 |

---

## 9. 变更记录

| 版本 | 日期 | 说明 |
| --- | --- | --- |
| 1.0.0 | 2026-11-28 | 首个版本：沿用参考 Mod 的“本源”自动补充费洛蒙香水（新增 `IMPORTANT_TAG` 重要物品标记）；把香水合成改为 A1/A2 双向拖拽；新增超级/合成酵母生物反应器（B1/B2）与四种反应器转化；三张重着色贴图；无 Harmony、无垃圾桶配方 |
| 1.0.1 | 2026-11-28 | Mod 更名为“自增长实验室 / Accumulation Lab”（ID `accumulation_lab`、程序集 `AccumulationLab.dll`）；超级/合成反应器价值改为 300 / 240；新增普通酵母 → 原版酵母生物反应器的 B3 还原配方；新增放入酒瓶后自动开始发酵（超级：分数 ≥6；原版：≤0 或空瓶）及对应的 ModConfig 开关 |
| 1.0.2 | 2026-11-29 | 反应器贴图配色更新：超级酵母生物反应器改为更亮的紫色阶（183,112,195 / 149,86,153 / 116,61,112），合成酵母生物反应器改为更亮的红色阶（138,55,47 / 116,49,59 / 94,43,69）；自动酿造目标修正为 `wine_yeast_red_infinite`（原版 `wine_yeast_infinite` 保持不改动）；修正预计酒分数漏算“任意酵母 +1”；合成反应器基础价改为 140 并加入中级违禁品标签（70% 加价后 238）；版本号 1.0.2 |
