---
name: cs2-mod-runtime-prefab
description: 运行时克隆或创建 Cities: Skylines II 建筑升级 prefab，修改组件、基类字段如 m_Meshes 与图标 m_Icon，并用诊断日志验证。新增或编辑 CS2 建筑升级 prefab、或排查 prefab 改动未生效时使用。不要用于纯 UI 改动。
---

# CS2 Mod 运行时 Prefab 修改

在《西部大开发》这类 Cities: Skylines II C# mod 中，运行时克隆 / 创建建筑升级 prefab（`BuildingExtensionPrefab` 等），修改其组件、基类字段、图标，并用诊断日志验证生效。

不适用：纯 UI 层改动（`moduleRegistry.extend`）、非 prefab 的游戏逻辑。

## 最快路径（新增一个建筑升级）

1. **反编译定位**：确认源 prefab 名、要改的组件 / 字段在哪一层。
2. **克隆**：`var upgrade = source.Clone("新名"); upgrade.asset = null;`
3. **剥离继承**：`upgrade.Remove<T>()` 删 components 列表里的组件；基类字段（如 `ObjectGeometryPrefab.m_Meshes`）强转后置空。
4. **添加自身组件**：`Add<T>` / `Set<T>`（`ServiceUpgrade`、`PollutionModifier`…），设 `UIObject.m_Icon`。
5. **注册时机**：创建 prefab 的系统必须 `UpdateAfter<...>(SystemUpdatePhase.Cleanup)`——否则 `Created` tag 被同帧 `CleanUpSystem` 吃掉，`ServiceUpgradeData` 不初始化，点击升级崩溃。
6. **验证**：加诊断日志转储 → vs-mcp 构建 → 完全重启游戏 → 读 `<ModName>.Mod.log`。

## 反编译

游戏逻辑全在 dll，改前先确认：

```powershell
& "D:\Projects\Tools\ilspycmd\ilspycmd.exe" `
  -p "D:\SteamLibrary\steamapps\common\Cities Skylines II\Cities2_Data\Managed\<Assembly>.dll" `
  -o "D:\Projects\.uploads\game_decompiled"
```

常用程序集：`Game.dll`、`Game.UI.dll`、`Game.UI.InGame.dll`、`Colossal.UI.dll`。

## 三条不可违反的规则

1. **components 列表 ≠ 基类字段**：`Remove<T>()` 只删 `components` 里的 `ComponentBase`。视觉网格在 `ObjectGeometryPrefab.m_Meshes`（基类字段），`Remove` 删不掉——必须 `(upgrade as ObjectGeometryPrefab).m_Meshes = null`。
2. **注册在 Cleanup 阶段**：见最快路径第 5 步，这是踩过的崩溃坑，不要移回更早阶段。
3. **构建用 vs-mcp**：`build_project`，看「生成」窗格报错；部署后查 dll 时间戳确认新构建落地；改 dll 必须完全重启游戏。

## 让升级不带外观

克隆后、`AddPrefab` 前：

```csharp
var geometry = upgrade as ObjectGeometryPrefab;
if (geometry != null) geometry.m_Meshes = null;   // 主体网格（烟囱）
upgrade.Remove<ObjectSubObjects>();               // 子物件
upgrade.Remove<EffectSource>();                   // 烟雾粒子
upgrade.Remove<BuildingTerraformOverride>();      // 地形形变
```

放置位置 / 地块由 `BuildingExtensionData` 提供，与 `m_Meshes` 独立，清网格不影响放置。

## 自定义图标

```csharp
uiObject.m_Icon = "coui://ui-mods/images/xxx.svg";
```

SVG 须由 `CopyUIModFiles` 部署到 mod 文件夹的 `images/`。`UIExtensions.ResolveUri` 对非 `assetdb://` 开头的字符串原样透传，故 `coui://` URL 可直接被 `<img>` 加载。

## 排错速查

| 现象 | 根因 | 查哪里 |
|---|---|---|
| 点击升级崩溃 | prefab 创建太早，`Created` tag 被吃掉 | 规则 2，注册阶段 |
| 改了组件视觉还在 | 目标在基类字段，不在 components 列表 | 规则 1，转储 `components` + 关键字段 |
| 图标不显示 | URL 错或 SVG 未部署 | `UI.log` 有无 404 |
| 代码改了游戏没变 | 测了旧 dll | DeployDir dll 时间戳，完全重启游戏 |

## 完整知识

详细机制、踩坑清单、关键路径见项目外知识库：
`D:\Projects\Side Projects\P002-cities-skylines-2-china-mod\cs2-mod-knowledge.md`
