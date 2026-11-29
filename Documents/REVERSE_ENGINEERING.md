# 逆向工程附录 — 关键 API 摘录

本文件保存本 Mod 依赖的游戏内部 API 事实，便于后续维护或制作同类 Mod。
所有行号指向 `_reference/decompiled/Assembly-CSharp/Assembly-CSharp.decompiled.cs`
（ILSpy 7.2 对 `Assembly-CSharp.dll` 的输出，游戏内部版本 `VERSION 100-Rev13`）。

---

## 1. 物品拖拽（Item → Item）

### 1.1 委托字段（`GameItem`，`:198865`）

```csharp
public Func<GameItem, GameItem, bool> mayItemTargetItemFunc { get; set; }
public Func<GameItem, GameItem, bool> canItemTargetItemFunc { get; set; }
public Action<GameItem, GameItem>     onItemTargetItemFunc { get; set; }
public Func<GameItem, GameItem, bool> mayThisTargetItemFunc { get; set; }
public Func<GameItem, GameItem, bool> canThisTargetItemFunc { get; set; }
public Action<GameItem, GameItem>     onThisTargetItemFunc { get; set; }
public Func<GameItem, GameItem, bool> mayItemTargetThisFunc { get; set; }
public Func<GameItem, GameItem, bool> canItemTargetThisFunc { get; set; }
public Action<GameItem, GameItem>     onItemTargetThisFunc { get; set; }
```

命名含义：

| 后缀 | 谁在判断 |
| --- | --- |
| `...ItemTargetItemFunc` | 源物品（`this`）判断“我作用于目标” |
| `...ItemTargetThisFunc` | **目标物品**判断“我被源作用于” |
| `...ThisTargetItemFunc` | 源物品（`this`）判断“我作用于 targetItem” |

### 1.2 判定（`:199855` / `:199906`）

```csharp
public bool MayTarget(GameItem targetItem)
{
    if (forceDisableUse) return false;
    if (!GameMaster.current.InCombat() && !canUseOutsideCombat) return false;
    if (!GeneralHelper.IsItemEffectivelyOwned(this)) return false;
    if (targetItem != null && !GeneralHelper.IsItemEffectivelyOwned(targetItem)
        && !IsTag("CAN_USE_ON_NON_OWNED_TAG")) return false;

    bool? flag = null;   // 出现 false 就否决
    bool? flag2 = null;  // 出现 true 就允许
    bool? obj  = this.mayItemTargetItemFunc?.InvokeAllReduce(this, targetItem, BoolReduceOR);
    bool? flag3 = targetItem.mayItemTargetItemFunc?.InvokeAllReduce(this, targetItem, BoolReduceOR);
    flag &= obj & flag3;  flag2 |= obj | flag3;
    bool? obj2 = this.mayThisTargetItemFunc?.InvokeAllReduce(this, targetItem, BoolReduceOR);
    flag3      = targetItem.mayItemTargetThisFunc?.InvokeAllReduce(this, targetItem, BoolReduceOR);
    flag &= obj2 & flag3; flag2 |= obj2 | flag3;
    // 再叠加 inventory / slot 级委托
    return flag2 == true && flag != false;
}
```

`CanTarget` 同构，用 `can*` 字段。
`InvokeAllReduce`（`:197193`）对多播委托逐个调用，再用 `BoolReduceOR`（`:197180`，即 `a || b`）归约。

**两个必须记住的布尔语义：**

1. **同一字段内是 OR**：给 `mayThisTargetItemFunc` 追加一个返回 true 的回调，
   即使原回调返回 false，`InvokeAllReduce` 的结果仍是 true。
2. **不同字段之间是 AND 否决**：`mayThisTargetItemFunc`（源）与
   `mayItemTargetThisFunc`（目标）是 `flag = flag & obj2 & flag3`。
   任一侧出现 false，`flag == false`，`MayTarget` 直接返回 false。
   `UseCountHelper.InitUseCountItem(transferable: true)`（`:66646`）会给每个可转移次数的物品
   装一个“仅同 id”的 `mayThisTargetItemFunc`；所以把 A 香水拖到 B 香水时，
   必须在**源侧**同一字段里追加我们的 true 回调，否则目标侧再 true 也会被否决。

松手后的执行顺序保证目标侧回调最后跑：

```csharp
// :199949 Target
this.onItemTargetItemFunc?.Invoke(this, targetItem);
targetItem.onItemTargetItemFunc?.Invoke(this, targetItem);
this.onThisTargetItemFunc?.Invoke(this, targetItem);        // UseCount 转移先跑
targetItem.onItemTargetThisFunc?.Invoke(this, targetItem);  // 我们的合成最后跑
```

### 1.3 执行（`:199949`）

```csharp
public void Target(GameItem targetItem)
{
    this.onItemTargetItemFunc?.Invoke(this, targetItem);
    targetItem.onItemTargetItemFunc?.Invoke(this, targetItem);
    this.onThisTargetItemFunc?.Invoke(this, targetItem);
    targetItem.onItemTargetThisFunc?.Invoke(this, targetItem);   // 最后
    // ... slot 级委托
    AudioManager.Instance.TryPlayOne(soundUse);
    OverlayHandler.current.UpdateInventoryStateUI();
}
```

### 1.4 松手流程（`EndDrag`，`:216341`）

```csharp
if (lastItem != null && currentItem.MayTarget(lastItem) && currentItem.CanTarget(lastItem))
{
    ItemBehaviourManager.current.Target(currentItem, lastItem);
    if (currentItem.MayTarget(lastItem) && currentItem.CanTarget(lastItem))
    {
        currentItem.Target(lastItem);
    }
}
...
currentItem.Validate();
if (currentItem?.parentInventory == null) currentItem.Destroy();
```

- `currentItem` = 被拖起的源物品；`lastItem` = 松手位置下的目标物品。
- `ItemBehaviourManager`（`:192026`）只负责 `Target` / `TargetTooltip`，**不参与 May/Can 判定**。
- `GameItemElement.Destroy()`（`:202383`）会立刻 `parentInventory.Expel(this)`；UI 对象在帧末销毁，
  同一帧内继续访问字段是安全的（原版工具箱升级 `:66131` 在同一次拖拽里销毁了源物品）。

---

## 2. 物品目录与工厂

```csharp
// :8087
public abstract class Directory<T> : MonoBehaviour where T : DirectoryEntry
{
    public Dictionary<string, Func<T>> factoryDictionary { get; protected set; }

    private void Awake()
    {
        factoryDictionary = new Dictionary<string, Func<T>>();
        if (DirectoryMaster.AddDirectory(this))
            InitDirectory();
    }

    public T Create(string identifier)      // :8106
    {
        if (!factoryDictionary.ContainsKey(identifier)) return default(T);
        T val = factoryDictionary[identifier]();
        if (val != null) { val.identifier = identifier; val.identifierName = ...; }
        return val;
    }

    public virtual bool Add(string identifier, Func<T> factoryFunc)    // :8141
    public virtual bool Set(string identifier, Func<T> factoryFunc)    // :8154
    public virtual bool Has(string identifier)                         // :8168
    public virtual bool Remove(string identifier)                      // :8177
}

// :8232
public class DirectoryMaster
{
    public static T Create<T>(string identifier) where T : DirectoryEntry;   // :8311
    public static Func<T> GetFactory<T>(string identifier) where T : DirectoryEntry; // :8353
    public static GameItem Item(string identifier, bool isOwned = true);     // :8478
}
```

`DirectoryMaster.Item` 额外做：`SetItemOwned`、分配 `uniqueId`、`PermitHelper.OnNewItemCreated`。

`ModItemDirectory`（`:16655`）：

```csharp
public class ModItemDirectory : ItemDirectory
{
    protected override void InitDirectory()
    {
        ModHook.FireOnModItemDirectoryInit(this);
    }
}
```

场景事实（UnityPy 实测 `level1`）：`DirectoriesInit` 这个 GameObject 上挂着 28 个目录组件，
其中包括 `ModItemDirectory`（MonoScript path id `1090`）与全部物品目录。

**因此原版物品的工厂可以用“读 `factoryDictionary[id]` → 写入 wrapper”的方式包装。**

---

## 3. 酒与酵母

```csharp
// :21828
public class WineDirectory : ItemDirectory
{
    protected override void InitDirectory()
    {
        Add("wine_yeast", () => WineYeast());
        Add("wine_superyeast", () => WineSuperYeast());
        Add("wine_yeast_red", () => WineYeastRed());
        Add("wine_yeast_infinite", () => YeastBioreactor());
        Add("wine_bottle", () => WineBottle());
        Add("wine_berry", () => WineBerry());
    }

    // :21874
    private GameItem YeastBioreactor()
    {
        GameItem item = Empty().SetSpriteAndShape("Items/items_winemaking", "yeast_gen");
        item.name = LocHelper.GetLocalizedItem("item_wine_yeast_infinite_name");
        item.unitValue = 250L;
        item.shortDescription = LocHelper.GetLocalizedItem("item_wine_yeast_infinite_desc");
        item.flavorText = LocHelper.GetLocalizedItem("item_wine_yeast_infinite_flavor");
        WineHelper.InitInfiniteYeast(item, 2);
        item.SetGameItemType("HOUSEHOLD_GOOD");
        return item;
    }
}
```

```csharp
// :70565 WineHelper
public static void InitYeast(GameItem item, int power)          // :71218
{
    item.EnableTag("WINE_YEAST_TAG");
    item.ModifyTag("WINE_YEAST_POWER_INT", s => s.Enable().SetInt(power));
}

public static void InitInfiniteYeast(GameItem item, int power)  // :71227
{
    InitYeast(item, power);
    item.EnableTag("WINE_YEAST_REUSABLE_TAG");
}

public static void InitIllegalYeast(GameItem item, int power)   // :71233
{
    InitYeast(item, power);
    item.EnableTag("WINE_YEAST_ILLEGAL_TAG");
}
```

```csharp
// :71023 StartFermentation（节选）
foreach (GameItem item2 in GraphUtils.FindAllChildrenType<GameItem>(item))
{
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
        GraphUtils.EmporiumTryAdd(item2);     // 回到商店库存，不消耗
    }
    else
    {
        item2.Destroy();
    }
}
```

原版酒瓶只接受 `WINE_INGREDIENT_TAG` / `WINE_YEAST_TAG` 的物品（`:70856`），
所以新反应器只要带 `WINE_YEAST_TAG` 就能放进酒瓶。

---

## 4. 香水

```csharp
// :10011
private GameItem NeuroactivePerfume()
{
    GameItem item = Empty().SetSpriteAndShape("Items/items_amenities", "perfume1");
    item.name = LocHelper.GetLocalizedItem("item_neuroactive_perfume_name");
    item.SetValue(150L);
    item.SetGameItemType("LUXURY_ITEM");
    item.EnableManufacturer("solana");
    item.flavorText = LocHelper.GetLocalizedItem("item_neuroactive_perfume_flavor");
    item.shortDescription = LocHelper.GetLocalizedItem("item_neuroactive_perfume_desc");
    AudioHelper.InitGlass(item);
    InitNeuroactivePerfumeSpray(item);
    UseCountHelper.InitUseCountItem(item, 5, transferable: true, destroyOnEmpty: true,
                                    useAutoValue: true, 0, 30);
    return item;
}

// :10065
private GameItem SelfRefillingNeuroactivePerfume()
{
    GameItem item = Empty().SetSpriteAndShape("Items/items_misc", "eleanor_perfume");
    item.name = LocHelper.GetLocalizedItem("item_self_refilling_perfume_name");
    item.SetValue(1000L);
    item.SetGameItemType("LUXURY_ITEM");
    item.EnableManufacturer("solana");
    item.flavorText = LocHelper.GetLocalizedItem("item_self_refilling_perfume_flavor");
    item.shortDescription = LocHelper.GetLocalizedItem("item_self_refilling_perfume_desc");
    AudioHelper.InitGlass(item);
    InitNeuroactivePerfumeSpray(item);
    item.EnableTag("IMPORTANT_TAG");
    UseCountHelper.InitUseCountItem(item, 5, transferable: true, destroyOnEmpty: false);
    UseCountHelper.InitAutoRefill(item, 3);
    return item;
}

// :10082
private GameItem PheromonePerfume()
{
    GameItem item = Empty().SetSpriteAndShape("Items/items_amenities", "perfume2");
    item.name = LocHelper.GetLocalizedItem("item_pheromone_perfume_name");
    ContrabandHelper.InitContrabandItem(item, 2);
    item.SetValue(200L);
    item.SetGameItemType("LUXURY_ITEM");
    item.EnableManufacturer("solana");
    ...
    item.canActivateSlotItemFunc = s =>
        GeneralHelper.IsItemOwned(s)
        && PlayerStore.Instance.currentClientInstance != null
        && PlayerStore.Instance.currentClientInstance.GetClientBlueprint().perfumeInfluence != 2;
    item.onActivateSlotItemFunc = (curItem, inv, marker) =>
    {
        UseCountHelper.Use(curItem);
        PlayerStore.Instance.currentClientInstance.GetClientBlueprint().perfumeInfluence = 2;
        PlayerStore.Instance.RefreshCounterItem();
        AudioManager.Instance.Play2("perfume_spray");
    };
    UseCountHelper.InitUseCountItem(item, 5, transferable: true, destroyOnEmpty: true,
                                    useAutoValue: true, 0, 40);
    return item;
}
```

`InitNeuroactivePerfumeSpray`（`:10026`）在 `canActivateSlotItemFunc` 里额外检查
`UseCountHelper.CanUse(s)`（因为自动补充物品用尽不销毁）。本 Mod 的新香水复刻这一点。

`importantStoryItemIds`（`:38490`）包含 `self_refilling_neuroactive_perfume`；
`LoadImportantStoryItemTag`（`:38507`）在载入时为它补 `IMPORTANT_TAG`。
该 tag 只影响随机偷窃 / 抵押资格（`:99497`、`:99553`），不影响交易与合成。

本 Mod 的新香水 `self_refilling_pheromone_perfume` 也带 `IMPORTANT_TAG`。
它的 id 不在硬编码集合里，因此读档时不会由 `LoadImportantStoryItemTag` 补写；
tag 随 `SaveItemNode.itemState`（`TagSystem`）持久化，`PerfumeAutoRefillItem.RefreshOnLoad`
在 `OnGameLoadedLate` 再兜底检查一次。

---

## 5. 使用次数与自动补充

```csharp
// :66646
public static void InitUseCountItem(GameItem item, int maxUseCount,
    bool transferable = true, bool destroyOnEmpty = true, bool useAutoValue = false,
    int baseValue = 0, int valuePerUse = 0)
{
    // USE_COUNT_ITEM_TAG / MAX_USE_COUNT_INT / CURRENT_USE_COUNT_INT
    // USE_COUNT_TRANSFERABLE_BOOL / USE_COUNT_DESTROY_ON_EMPTY_BOOL
    // 可选：USE_COUNT_AUTO_VALUE_BOOL / USE_COUNT_BASE_VALUE_INT / USE_COUNT_VALUE_PER_USE_INT
    // transferable 时追加“同 id 之间拖拽转移次数”的 may/can/onThisTargetItemFunc
}

// :66789
public static void InitAutoRefill(GameItem item, int daysPerUse)
{
    item.ModifyTag("USE_COUNT_REFILL_DAYS_INT", s => s.Enable().SetInt(Mathf.Max(1, daysPerUse)));
    item.ModifyTag("USE_COUNT_REFILL_PROGRESS_INT", s => s.Enable().SetInt(0));
}
```

`EmporiumEntry` 的夜景结算里调用 `UseCountHelper.OnNight()`（`:37412`）推进补充进度；
工具提示由 `CreateUseCountItemTooltip` 自动追加“每 N 天补充”，不需要写 UI。

---

## 6. 生命周期与存档时序

```csharp
// :229973
public interface IMod
{
    void Init(ModManifest manifest);
    void OnEnable();
    void OnDisable();
}

// :234996 ModLoader.LoadModDll
Assembly.LoadFrom(dll)
  -> 找到唯一 IMod 实现并 Activator.CreateInstance
  -> harmony.PatchAll(assembly)
  -> mod.Init(manifest)
  -> mod.OnEnable()
```

`PlayerStore.LoadGame()`（`:98269`）：

```csharp
ModHook.FireOnGameLoadedInit();
ES3.LoadInto("playerStore", loadFile, this);
ModHook.FireOnGameLoadedEarly();
ModHook.FireOnGameLoadedNormal();
DecodeSaveItem(mainInvJSON, ...);     // DirectoryMaster.Item → 工厂
...
ModHook.FireOnGameLoadedLate();
```

`SaveManager.DecodeNodesInternal`（`:227533`）对每个存档物品调用 `DirectoryMaster.Item(identifier)`。
**因此读档时物品重建一定会走工厂，工厂包层必须在 `OnGameLoadedInit` 之前完成。**

新游戏（`:219792` `EmporiumEntry.Start`）：

```csharp
PlayerStore.Instance.StartNewGame();
StartingPerkContent.HandleNewGamePerkBeforeItems();
AddStartingItem();                         // → NewGameData.HandleInitialItem()
...
```
`HandleInitialItem` 的末尾才 `ModHook.FireOnNewGameStarted(...)`（`:97025`），
即起始物品先创建、钩子后触发 → 需要在钩子里补挂已有物品。

---

## 7. 清单格式（`ParseManifestCore` `:234496`）

```xml
<Manifest>
  <ID>合法 id（字母/数字/_/-/.，最长 64，不能以 . 开头）</ID>
  <Name>显示名</Name>
  <Author>作者</Author>
  <ModVersion>版本</ModVersion>
  <Description>描述</Description>
  <GameVersions><Version>0.46D</Version></GameVersions>
  <Prerequisites />
  <Assemblies><Assembly>AccumulationLab.dll</Assembly></Assemblies>
  <Capabilities />
</Manifest>
```

- `<ID>`、`<Assemblies>`（≥1 个 `.dll`）、`<Capabilities>`（无能力写空元素）必填；
- 程序集只能引用游戏程序集 / 清单内程序集 / `Prerequisites` 中 Mod 的程序集；
- 本 Mod 不使用任何能力。

---

## 8. 官方本地化核对（中文）

来自 `_reference/localization/chinese(simplified)(zh).csv`：

```
Item_zh,item_wine_yeast_name,酵母
Item_zh,item_wine_superyeast_name,超级酵母
Item_zh,item_wine_yeast_red_name,合成酵母
Item_zh,item_wine_yeast_infinite_name,酵母生物反应器
Item_zh,item_wine_yeast_infinite_desc,酵母的无限来源。发酵开始时将返回物品栏，而不会被消耗。
Item_zh,item_wine_yeast_infinite_flavor,一个能够自我维持并不断重新生长出酵母的培养缸。
Item_zh,item_neuroactive_perfume_name,“同步”神经活性香水
Item_zh,item_pheromone_perfume_name,“本源”费洛蒙香水
Item_zh,item_self_refilling_perfume_name,“同步”自动补充神经活性香水
```

这组数据确认：B2 的“合成酵母”就是原版 `wine_yeast_red`。

---

## 9. 重新生成反编译产物

```powershell
$root = "C:\Users\Administrator\Documents\DeepSeek Harness\Mod-ProbablyStolen-AccumulationLab-1.0.2"
$game = "D:\Program Files (x86)\Steam\steamapps\common\Probably Stolen"
$managed = "$game\Probably Stolen_Data\Managed"

ilspycmd -o "$root\_reference\decompiled\Assembly-CSharp" -r "$managed" `
  "$root\_reference\game-bin\Assembly-CSharp.dll"
```

等价的 `_reference/tools/decompile.ps1` 还会复制 `game-bin`、反编译已安装 Mod、导出本地化与贴图。
