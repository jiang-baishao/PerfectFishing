# 连续完美钓鱼 · PerfectFishing

《星露谷物语》的 SMAPI 自动钓鱼 Mod。拿好鱼竿，在水边站稳并面向水面，按 **F6** 开始连续钓鱼，再按一次停止。每次进入存档都需要手动开启。

[下载 PerfectFishing 1.2.0](https://github.com/jiang-baishao/PerfectFishing/releases/download/v1.2.0/PerfectFishing-1.2.0.zip) · [版本记录](https://github.com/jiang-baishao/PerfectFishing/releases)

## 功能

- 自动抛竿、等鱼咬钩、提竿，以完美判定完成钓鱼小游戏，收鱼后继续下一竿。
- 默认满力抛竿。体力剩余 20 或更少、到达凌晨 1 点、背包已满或浮标未落水时，停止继续抛竿。换工具或切换地图也会停止。
- 鱼种和咬钩时间由游戏决定，体力、鱼饵和渔具照常消耗。不会自动追宝箱，物品选择弹窗需要手动处理。

## 安装与设置

1. 安装 [SMAPI](https://smapi.io/) 4.5.2 或更高版本。本版已在 Windows 版《星露谷物语》1.6.15 上测试。
2. 下载上方安装包并解压到游戏的 `Mods` 目录，确认 `Mods/PerfectFishing/` 下有 `manifest.json` 和 `PerfectFishing.dll`。
3. 通过 SMAPI 启动游戏，进入存档后按 **F6**。部分笔记本需要按 **Fn + F6**。中途关闭自动钓鱼时，已抛出的一竿请手动收线。

**手机联动（可选）**　[鹈鹕镇随身机 ValleyPhone 仓库](https://github.com/jiang-baishao/ValleyPhone) · [下载 ValleyPhone 1.4.0 安装包](https://github.com/jiang-baishao/ValleyPhone/releases/download/v1.4.0/ValleyPhone-1.4.0.zip)

自动钓鱼可独立使用。想在游戏里调整设置，可将手机安装包解压到同一个 `Mods` 目录。进入存档后按 **F5** 打开手机，选择「钓鱼」即可调整抛竿力度、预留体力和停竿时间。

单独安装时，可在首次运行并退出游戏后编辑 `Mods/PerfectFishing/config.json`。

| 设置 | 默认值 | 含义 |
| --- | --- | --- |
| `Enabled` | `true` | 是否启用钓鱼功能。设为 `false` 后 F6 停用。 |
| `Power` | `100` | 抛竿力度百分比，范围 25 至 100。 |
| `Reserve` | `20` | 预留体力，范围 10 至 100。 |
| `LastCast` | `2500` | 从几点起停止抛下一竿。按整点设置，`1800` 为傍晚 6 点，`2500` 为次日凌晨 1 点。 |

## 从源码构建

在项目根目录使用 PowerShell 7，按实际游戏安装位置修改路径。构建产物为 `PerfectFishing/PerfectFishing.dll`。

```powershell
./Build.ps1 -Game 'C:\Program Files (x86)\Steam\steamapps\common\Stardew Valley'
./tests/Simulate.ps1
```
