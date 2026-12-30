# BattlefieldVoices

A context-aware battlefield voice mod for *Mount & Blade II: Bannerlord* (built for the *War of the Roses* / *Dell'arte della Guerra* era), adding **3,293 custom 3D voice lines** and **229 2D companion dialogue clips** with floating subtitles and MCMv5 configuration.

[中文说明](#中文说明)

---

## Features

- **3,293 3D Battlefield Voice Lines & 229 2D Companion Clips**
  Covers pre-battle tension, advancing, holding formations, shield walls, squares, wedges, retreats, standard rallies, cavalry charges, archer volleys, sieges (split by attacker vs. defender), flank warnings, kills, routs, victories, and post-battle aftermath.
- **Faction & Anti-Faction System (`O(N)` Architecture)**
  Dedicated positive lines for **House of York**, **House of Lancaster**, **Crown of Scotland**, **Lordship of the Isles**, **Welsh**, **Mercenaries (Routiers)**, and **Outlaws**, plus speaker-agnostic `anti_<faction>` taunt pools usable by any opposing side.
- **Great Houses & Crown Proximity Presence**
  Real clan bindings from `dadg_clans.xml` (**Neville/Warwick**, **Percy**, **Stanley**, **Clifford**, **Beaufort**, **Tudor**, **Howard**, **Woodville**, **de Vere**, **Stewart**, **Douglas**, **Campbell**, **MacDonald/Isles**). When **Edward IV**, **Henry VI**, or high-tier nobles (`Clan.Tier >= 4`) are within **15m**, nearby allies defend them and nearby enemies taunt them as usurpers/traitors.
- **Context & Realism Gating**
  - Troop rank differentiation (`Tier <= 2` nervous levies vs. `Tier >= 5` disciplined elites).
  - Weather & time awareness (winter/snow, rain/mud, night battles) restricted to marching/pre-engagement phases so soldiers do not complain about the cold mid-melee.
  - Wounded cries (`HP <= 35%`), outnumbered last-stand lines, cross-unit tactical calls, and strict `IsRealCombatBattle()` filtering so peaceful villages, towns, and conversation scenes stay quiet.
- **Anti-Repetition & Dynamic Intensity**
  Cross-battle LRU + Shuffle-Bag picker minimizes repeats, and shout cadence automatically increases during heavy melee casualties.
- **Player Manual Shout (`V` Key)**
  Press **`V`** during singleplayer combat to shout a context-fitting line matching your faction, clan, enemy, siege role, mount, or weather.
- **Floating Distance-Scaled Subtitles & Console Logs**
  Team-colored overhead subtitles scale smoothly with camera distance, paired with optional real-text `[Voice]` logs in the bottom-left feed.
- **MCMv5 Settings**
  - Toggle console logs, soldier subtitles, Ellie subtitles, and Beth subtitles independently.
  - Adjust floating text font size (`14–42`).
  - Independent `0–500m` sliders for **Near-Player Sound Radius** (audio only) and **Floating Text Visible Radius** (labels only).
  - Overall **Battlefield Voices Frequency (`10%–1000%`)**, **Vanilla Screams / Shouts (`0%–100%`, optional Harmony patch)**, **Dynamic Heavy-Combat Boost**, and **Post-Battle Map Line**.

## Requirements & Compatibility

### Required
- *Mount & Blade II: Bannerlord* **v1.5.7** (`Native`, `SandBoxCore`, `Sandbox`)
- **Dell'arte della Guerra** (*War of the Roses* mod) — required because faction mappings (`vlandia` = York, `sturgia` = Lancaster, `khuzait` = Scotland, `battania` = Isles), Great House IDs (`dadg_clans.xml`), and crown triggers (`Edward IV` / `Henry VI` / `Elizabeth of York`) are built specifically for it.

### Optional
- **[Elizabeth of York (White Princess)](https://github.com/CatoTheGrenadier/ElizabethOfYork)** — companion/character enhancement mod for `dadg_lord_1_5`.
- **Ellie Williams** companion mod *(local/optional — not hosted publicly)*: voice lines for Ellie activate automatically if installed, and are safely skipped otherwise.
- **Bannerlord.MBOptionScreen (MCMv5)** — enables the in-game settings menu.
- **Bannerlord.Harmony** — enables vanilla scream/shout frequency throttling (`0%–100%`).

### Compatibility
- Compatible with *Realistic Combat Sounds* (weapon/armor/impact audio is untouched).

## Installation

1. Copy the `BattlefieldVoices` folder into `Mount & Blade II Bannerlord\Modules\`.
2. Enable `BattlefieldVoices` in the launcher (load after `Native`, `SandBoxCore`, `Sandbox`, `DellarteDellaGuerra`, and optionally after `Harmony` / `MCMv5`).
3. Configure preferences under **Mod Options → Battlefield Voices**.

## Building from Source

```powershell
dotnet build Source\BattlefieldVoices.csproj -c Release -o bin\Win64_Shipping_Client
```

## License & Credits

- Released under the [MIT License](LICENSE).
- Thanks to the **Dell'arte della Guerra** team for the *War of the Roses* mod that makes this possible.

---

## 中文说明

**BattlefieldVoices** 是为《骑马与砍杀2：霸主》（适配 *War of the Roses* / *Dell'arte della Guerra* 玫瑰战争时代）制作的战场语音 Mod，共包含 **3,293 条定制 3D 战场语音** 与 **229 个 2D 同伴对话音频**，并配有随距离缩放的头顶悬浮字幕与完整的 MCMv5 自定义菜单。

### 主要功能

- **3,293 条 3D 战场语音 + 229 个 2D 同伴语音**
  覆盖战前、推进、阵型（盾墙/方阵/楔形/撤退）、军旗集结、骑兵冲锋、长弓齐射、攻城（已严格区分攻方与守方）、预警、击杀、溃逃、胜利与战后打扫战场。
- **线性 `O(N)` 派系与 Anti-Faction 嘲讽体系**
  支持 **约克（York）**、**兰开斯特（Lancaster）**、**苏格兰（Scotland）**、**群岛领主（Isles）**、**威尔士（Welsh）**、**雇佣兵（Mercenaries）** 与 **流寇（Outlaws）**。敌对嘲讽池（`anti_<faction>`）不提及说话者自身派系，任何阵营对战该派系时都可直接复用。
- **大贵族家族与国王亲征（`15m` 近距触发）**
  基于 `dadg_clans.xml` 真实 ID 绑定 **Neville / Warwick**、**Percy**、**Stanley**、**Clifford**、**Beaufort**、**Tudor**、**Howard**、**Woodville**、**de Vere**、**Stewart**、**Douglas**、**Campbell**、**MacDonald / Isles** 等核心家族；**Edward IV**、**Henry VI** 或高阶大贵族（`Clan.Tier >= 4`）出现在 `15m` 内时，身边己方士兵会护卫呼喊，敌方则会怒骂其为篡位者/叛徒。
- **兵阶、天气、伤势与和平场景过滤**
  - 区分低阶征召兵（`Tier <= 2`）与精锐骑士/老兵（`Tier >= 5`）。
  - 支持冬季/雪地、雨天/泥泞、夜战吐槽，且仅在行军/接战前触发，激烈肉搏中自动屏蔽天气抱怨。
  - 支持残血（`HP <= 35%`）、劣势死战、步↔弓/骑→步战术互呼，并严格限制仅在真实战斗（`Battle / Deployment / Duel` 且存在敌方阵营）触发，避免村庄、城镇和对话界面出现误喊。
- **防重复调度 & 动态激战增频**
  采用跨战斗 LRU + Shuffle Bag 算法最大化重复间距；近战伤亡骤增时自动提高喊话节奏与激烈台词权重。
- **`V` 键主角主动呐喊**
  单人战斗中按 **`V`** 键可让主角喊出贴合当前派系、家族、敌军、攻守、骑乘状态与天气的台词。
- **悬浮字幕 & 专属同伴配音**
  按阵营着色的头顶悬浮字幕随镜头距离平滑缩放，左下角可选显示真实台词文本；**Ellie Williams** 与 **Elizabeth of York** 拥有独立于普通士兵的战斗发言、和平闲聊与部队界面对话语音。
- **MCMv5 设置菜单**
  - 独立开关：控制台日志、士兵字幕、Ellie 字幕、Beth 字幕、激战动态增频、战后大地图同伴语音。
  - 滑块调节：悬浮字号（`14–42`）、**声音播放半径（`0–500m`）**、**字幕显示半径（`0–500m`，与声音互不影响）**、**Mod 整体喊话频率（`10%–1000%`）**、**原版惨叫/战吼频率（`0%–100%`，不影响 *Realistic Combat Sounds* 武器/盔甲音效）**。

### 依赖与兼容性

#### 必需
- *Mount & Blade II: Bannerlord* **v1.5.7**（`Native`、`SandBoxCore`、`Sandbox`）
- **Dell'arte della Guerra**（玫瑰战争原 Mod）：派系归属、大家族 ID 与国王亲征均基于该 Mod 构建。

#### 可选
- **[Elizabeth of York (White Princess)](https://github.com/CatoTheGrenadier/ElizabethOfYork)**（`dadg_lord_1_5` 角色增强 Mod）
- **Ellie Williams** 同伴 Mod（本地可选，未公开托管；不装不影响其他任何功能）
- **Bannerlord.MBOptionScreen (MCMv5)**（游戏内设置菜单）
- **Bannerlord.Harmony**（原版喊叫/惨叫频率控制）

#### 兼容性
- 兼容 *Realistic Combat Sounds*（不修改武器/盔甲/打击声）。

### 安装

1. 将 `BattlefieldVoices` 文件夹放入 `Mount & Blade II Bannerlord\Modules\`。
2. 在启动器中启用（加载顺序放在 `Native`、`SandBoxCore`、`Sandbox`、`DellarteDellaGuerra` 之后，可选放在 `Harmony` / `MCMv5` 之后）。
3. 进入游戏后在 **Mod Options → Battlefield Voices** 中按需调整设置。

### 协议与致谢

- 使用 [MIT License](LICENSE) 开源。
- 感谢 **Dell'arte della Guerra** 团队带来的玫瑰战争 Mod。
