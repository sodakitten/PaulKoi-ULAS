# PaulKoi-ULAS - Udon Local Audio Shield

Unity + UdonSharp + VRChat Worlds 本地隔音区插件。支持 Unity `AudioSource` 本地隔音，也支持互相屏蔽房间里的本地说话人隔离；所有效果都不做网络同步。

## 直接解压方式

把发布 zip 放到 Unity 工程的 `Assets` 目录内，然后直接解压。

正确结果应为：

```text
Assets/
  PaulKoi-ULAS/
    Runtime/
    Editor/
    README.md
    VERSION.txt
```

## Unity 菜单

- `Tools/Udon Local Audio Shield/生成手动开关 - 默认关闭`
- `Tools/Udon Local Audio Shield/生成手动开关 - 默认开启`
- `Tools/Udon Local Audio Shield/生成互相屏蔽房间`
- `Tools/Udon Local Audio Shield/生成互相屏蔽房间 - 音源默认关 + 说话人默认关`
- `Tools/Udon Local Audio Shield/生成互相屏蔽房间 - 音源默认关 + 说话人默认开`
- `Tools/Udon Local Audio Shield/生成互相屏蔽房间 - 音源默认开 + 说话人默认关`
- `Tools/Udon Local Audio Shield/生成互相屏蔽房间 - 音源默认开 + 说话人默认开`
- `Tools/Udon Local Audio Shield/Create Manager`
- `Tools/Udon Local Audio Shield/Create Shield Zone - 手动默认关闭`
- `Tools/Udon Local Audio Shield/Create Shield Zone - 手动默认开启`
- `Tools/Udon Local Audio Shield/Create Shield Zone - 互相屏蔽房间`
- `Tools/Udon Local Audio Shield/Create Mutual Master Switch`
- `Tools/Udon Local Audio Shield/Create Voice Isolation Switch`

## 使用方式

### 手动永续开关

1. 点击 `生成手动开关 - 默认关闭` 或 `生成手动开关 - 默认开启`。
2. 菜单会一次生成一个顶层 `ULAS` 物体。
3. 在区域检查器的 `本区域音源` 中拖入要本地静音的 `AudioSource`。
4. 玩家进入区域后按钮可用，点击按钮会切换 `隔音：关闭` / `隔音：开启`。
5. 手动开关是永续状态，离开区域不会自动关闭；回到区域后仍保持原来的开关状态。

### 互相屏蔽房间

1. 点击 `生成互相屏蔽房间`，会一次生成一个顶层 `ULAS` 物体，里面自动包含 `房间 A 屏蔽区域` 和 `房间 B 屏蔽区域`。这个默认等同于 `音源默认开 + 说话人默认关`。
2. 生成器会自动把 A 的 `屏蔽区域` 指向 B，把 B 的 `屏蔽区域` 指向 A。
3. 每个区域的 `本区域音源` 都是可自定义的，用来定义“这个房间自己的声音”。
4. 进入房间 A 时，本地会屏蔽房间 B 的自定义音源；离开房间 A 后，本地会屏蔽房间 A 自己的自定义音源。
5. 进入房间 B 时同理。
6. 生成器会自动创建一个小的 `互相屏蔽：开启/关闭` 总开关按钮，控制所有互相屏蔽区域的 AudioSource 隔离。
7. 生成器还会自动创建一个独立的 `说话人隔离：开启/关闭` 总开关按钮。开启后，本地玩家在房间内时只听同一房间里的玩家语音。
8. 需要追加单个房间时，再用 `Create Shield Zone - 互相屏蔽房间`。
9. 需要多个音源隔离总开关时，可以复制整个 `互相屏蔽总开关画布`，也可以点 `Create Mutual Master Switch` 自动创建。点击任意一个音源总开关后，所有音源总开关会同步文字和颜色。
10. 需要多个说话人隔离总开关时，可以复制整个 `说话人隔离总开关画布`，也可以点 `Create Voice Isolation Switch` 自动创建。点击任意一个说话人总开关后，所有说话人总开关会同步文字和颜色。

互相房间也提供 2 的 2 次方默认组合菜单：

- `音源默认关 + 说话人默认关`
- `音源默认关 + 说话人默认开`
- `音源默认开 + 说话人默认关`
- `音源默认开 + 说话人默认开`

### 说话人隔离

说话人隔离是独立总开关，不会改变 AudioSource 隔音开关的状态。

默认新建 Manager 时，`说话人隔离` 是关闭的。

默认逻辑：

- 本地玩家不在任何互相屏蔽房间里时，房间内玩家语音会在本地被隔离，房间外玩家保持可听。
- 本地玩家在房间 A 里时，只有同样在房间 A 的玩家语音保持可听，其他房间或房间外玩家会在本地被隔离。
- 本地玩家进入房间 B 时同理。
- 关闭 `说话人隔离` 总开关后，会恢复 ULAS 改过的玩家语音默认距离。

### 不受任何隔音区影响的音源

如果有 YamaPlayer 小平板、随身播放器之类不应该被 ULAS 影响的音源，选中顶级 `ULAS` 物体，在管理器检查器的 `不受任何隔音区影响的音源` 中拖入它们的 `AudioSource`。

这个列表是顶级白名单。拖进去的 AudioSource 永远不会被任何隔音区静音，不需要扫描，也不会按区域位置自动判断。

## 生成后的层级

手动开关型首次生成后：

```text
ULAS
  区域可视范围
  隔音按钮画布
    隔音开关按钮
```

互相屏蔽房间首次生成后：

```text
ULAS
  房间 A 屏蔽区域
    区域可视范围
  房间 B 屏蔽区域
    区域可视范围
  互相屏蔽总开关画布
    互相屏蔽总开关按钮
  说话人隔离总开关画布
    说话人隔离总开关按钮
```

手动开关型的 `ULAS` 顶层物体本身同时挂：

- `LocalAudioShieldManager`
- `LocalAudioShieldZone`
- `BoxCollider`

互相屏蔽房间型的 `ULAS` 顶层物体挂 `LocalAudioShieldManager`，两个房间区域各自挂 `LocalAudioShieldZone` 和 `BoxCollider`。

已有 `ULAS` 管理器时，新增区域会作为它的子物体创建，并继续共用同一个管理器。互相屏蔽模式下，生成器会自动维护管理器的 `互相屏蔽区域` 列表。

## 说明

- 多个 Zone 叠加时由 Manager 做引用计数，避免离开一个区域时错误恢复另一个区域仍在屏蔽的声音。
- 支持多个音源隔离总开关。复制出来的总开关会在运行时自动注册到管理器，点击任意一个都会刷新全部音源总开关状态。
- 支持多个说话人隔离总开关。复制出来的总开关会在运行时自动注册到管理器，点击任意一个都会刷新全部说话人总开关状态。
- 说话人隔离使用 VRChat 本地玩家语音距离设置，不做网络同步。
- 支持 `fadeDuration` 淡入淡出。
- Inspector 分组、字段名和提示文字已中文化。
- 管理器、区域、按钮都提供中文检查器，数组显示为 `数量`、`音源 1`、`区域 1`，避免直接露出英文变量名。
- 一键生成只创建一个顶层物体，按钮和视觉体作为子物体归在它下面。
- 导入后请先等 Unity 编译完成；菜单生成器会为 ULAS 三个脚本创建本地 U# Program Asset。
- 手动搭 UI 时，请把按钮 `OnClick` 绑定到 `LocalAudioShieldButton.Toggle()`。
- 生成器只查找 `Assets/PaulKoi-ULAS/Runtime` 里的 ULAS 脚本，不扫描全项目 UdonSharpProgramAsset。
- 生成器不会调用 `SaveAssets`、`RefreshProgram` 或 `UpdateProgram`，避免触发项目里其他 UdonSharp 资产的升级/命名日志。
