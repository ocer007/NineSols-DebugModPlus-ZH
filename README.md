# 九日 DebugModPlus 中文版

本项目基于 [jakobhellermann/NineSols-DebugModPlus](https://github.com/jakobhellermann/NineSols-DebugModPlus) 的主分支 v1.10.2（`50dbf40`），原项目使用 MIT 许可证。此 fork 的中文翻译由本项目编写，并非基于另一份现成汉化；游戏术语参考 [九日中文 Wiki：方士战技](https://ninesols.wiki.gg/zh/wiki/方士戰技?variant=zh-cn)（内伤、符咒、气）和 [物品资讯](https://ninesols.wiki.gg/zh/wiki/物品資訊?variant=zh-hans)（道果）。游戏对象名、控制台命令及开发诊断信息保留原文，便于检索源码。

## 功能与快捷键

功能包括调试面板、碰撞盒、信息面板、暂停/逐帧/加速、自由相机、地图传送、FSM 查看器、状态存档和速通计时/幽灵。默认 F2 开关面板，F5 开关碰撞盒；控制台为 Ctrl+.。快捷键在游戏目录 `BepInEx/config/DebugModPlus.cfg` 中修改，或通过 BepInEx Configuration Manager 修改，无需重新编译。配置文件首次加载后生成；手动编辑前请退出游戏。已有配置值优先于新默认值，升级后如仍为 `B + LeftControl`，请手动改成 `F5`。

- `[Shortcuts]`：`ToggleSettings`、`ToggleConsole`、`ToggleHitboxes`、自由相机、时间控制、快速存档等；FSM 拾取包含修饰键和鼠标键。
- `[SpeedrunTimer Shortcuts]`：计时器模式、重置、暂停、起终点及检查点。
- `[Savestates]` 和 `[Savestate Slot Keys]`：保存/读取/删除面板、翻页、取消、副层修饰键与每个数字槽位的主键盘/小键盘键位。
- `[Freecam Controls]`：移动四方向及加速键；滚轮仍控制缩放。
- `[Map Controls]`：地图传送鼠标键和强制重新加载修饰键。

例如 `ToggleSettings = F2`、`ToggleHitboxes = F5`、`ToggleConsole = Period + LeftControl`。`KeyboardShortcut` 项可使用组合键；`KeyCode` 项使用单键或 `Mouse0` 等鼠标键。避免分配冲突按键。状态存档可能改变游戏进度，请使用测试存档并备份。

## 跑图技能

按 F2 打开调试界面后，左上角「跑图技能」图标区只列出仙步、凌空闪、纵云步、神速、太极踢、踢颅击、瞬起、乾坤剑、无量反击和速落玉。点击图标切换；开启未习得的技能会让游戏记录习得，关闭只取消装备，不会撤销习得或退还技能点。技能和玉石会影响存档，建议使用备份后的开发槽测试。速落玉会按游戏原本的规则装备并消耗算力，算力不足时装备失败。

## 时间速度

F2 面板可用 `−` / `+` 每次调整 0.1 倍，输入 0.05～4 后点击「应用」，或点击「重置」恢复 1 倍。暂停时调整的是恢复后的倍率；逐帧后仍保持暂停，恢复播放使用之前选定的倍率。`DecreaseTimeSpeed`、`IncreaseTimeSpeed`、`ResetTimeSpeed` 可以在配置中绑定快捷键，原先仅切换 1 倍／2 倍的 `ToggleFastforward` 不再使用。

## 动作记录

在 F2 面板点击「开始动作记录」或「停止动作记录」。输入、Animator 第 0 层状态和过渡、玩家状态与场景只在变化时写入 `[Action Recording] Output directory` 指定目录中的 `action-trace.txt`（默认位于 `Nine Sols/ModData/DebugModPlus/Trace/`），每条包含本地时间、Unity 帧号和启动后的实际时间；多次开始会追加。记录期间屏幕中上方显示最近 8 条，停止后隐藏，文件仍保留。输入是游戏动作的按住状态，不是操作系统按键事件；状态和动画每个 Unity Update 采样，极短的帧内变化可能无法捕获。暂停/逐帧使用实际时间和帧号判断顺序。点击「删除动作记录」会先停止记录，再删除该文件。

## 语言切换

按 F2 打开调试面板，点击顶部语言按钮打开选择窗口，选择「简体中文」或「English」即时切换；设置自动保存在 `BepInEx/config/DebugModPlus.cfg` 的 `[Localization] Language`，可手动设为 `zh-CN` 或 `en`（编辑配置前退出游戏）。未知语言或缺失译文回退为英文。主面板、信息、状态存档、计时器和 FSM 的常用标签支持切换；游戏对象名、控制台命令、异常详情及游戏本身的数据保留原文。

## 调研资料

- [仙步中跳跃预输入：代码路径与待验证项](docs/input-buffer-research.md)

## 开发环境

需要 .NET SDK（已用 10.0.404 验证）、PC 版九日游戏程序集及网络 NuGet 还原。游戏需有 BepInEx 5 和 NineSolsAPI。首次执行：

```powershell
dotnet build Source/DebugModPlus.csproj -c Release "-p:NineSolsPath=D:/SteamLibrary/steamapps/common/Nine Sols"
```

将路径换成自己的游戏目录。输出为 `Source/bin/Release/netstandard2.1/DebugModPlus.dll`。构建默认不复制到游戏目录；需自行部署，避免与原版同 GUID 的 DLL 同时加载。可选 `-p:EnableAutoCopy=true` 开启原项目的 r2modman scripts 自动复制。游戏程序集和构建输出不得提交。

中文界面通过系统字体回退显示，优先 SimSun（宋体）、Microsoft YaHei、Noto Sans CJK SC、Arial Unicode MS；目标系统需有可用的中文字体。界面和键位需在实际游戏中测试。上游源码与许可见仓库历史及 LICENSE.md。

技能图标来自 [九日 Wiki 技能条目](https://ninesols.wiki.gg/wiki/Skills)，游戏美术权利归原权利人；图标用于本项目本地调试，发布前应确认素材使用条件。
