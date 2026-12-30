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

## Audio Breakdown & Triggering Mechanisms (`3,293` 3D Entries)

All subtitle lines are included in this repository at [`Source/VoiceSubtitles.cs`](Source/VoiceSubtitles.cs) (`3,241` unique keys; the remaining `52` entries are `_helm` helmet-muffled variants that share their base clip's subtitle automatically).

| Category | Lines | Triggering Mechanism |
|---|---:|---|
| **Anti-Faction Taunts** (`b12/13/25` + `b3/6/7`) | `480` | `wantNegative` roll against enemy kingdom/faction (`_antiFactionPools[enemyKey]`); speaker-agnostic for `b12/13/25` |
| **Great Houses Positive** (13 Houses) | `245` | Speaker's `Clan.StringId` matches `_clanPosPools` (Neville/Warwick, Percy, Stanley, Clifford, Beaufort, Tudor, Howard, Woodville, de Vere, Stewart, Douglas, Campbell, MacDonald/Isles) |
| **Anti-Great Houses Taunts** | `175` | `wantNegative` roll against enemy `Clan.StringId` (`_antiClanPools`, e.g. *"Which king today, Stanley?"*) |
| **House of York (Pos)** | `150` | Speaker belongs to `vlandia` (House of York) |
| **House of Lancaster (Pos)** | `150` | Speaker belongs to `sturgia` (House of Lancaster) |
| **Cavalry** | `141` | Mounted speakers (`speaker.HasMount`) during waves, chatter, or `V` shout |
| **Archers / Volley** | `120` | Volley orders, ranged units, reloading/stakes chatter |
| **General Battle Cries** | `118` | Fallback combat waves, random chatter, and `V` shout |
| **Formations / Hold** | `116` | Hold/Shield Wall/Square/Wedge orders and defensive waves |
| **Ellie Williams (`hv/*`)** | `111` | Independent hero loop (`9–14s` cooldown, `35%` per `4s`), kills, orders, peaceful chatter, Party-screen dialogue |
| **Elizabeth of York (`hv/*`)** | `102` | Independent hero loop (`10–16s` cooldown, `30%` per `4s`), orders, warnings, peaceful keep chatter, Party-screen dialogue |
| **Siege Attackers** | `102` | `Mission.IsSiegeBattle` and `speaker.Team.Side == Attacker` |
| **Siege Defenders** | `70` | `Mission.IsSiegeBattle` and `speaker.Team.Side == Defender` |
| **Low-Tier Levies (`T1–T2`)** | `100` | `CharacterObject.Tier <= 2` (weighted higher before heavy melee) |
| **Elite Knights / Veterans (`T5–T6`)** | `100` | `CharacterObject.Tier >= 5` (weighted higher before heavy melee) |
| **Crown of Scotland (Pos)** | `85` | Speaker belongs to `khuzait` (Crown of Scotland) |
| **Lordship of the Isles (Pos)** | `82` | Speaker belongs to `battania` (Lordship of the Isles) |
| **Cross-Unit Tactical Calls** | `80` | Role-based calls (Infantry ↔ Archers, Cavalry → Infantry) |
| **Welsh Longbowmen** | `68` | Speaker ID/name contains `welsh` |
| **Mercenaries / Routiers** | `68` | Speaker ID/name or faction matches `merc` / `routier` / `french` / `burgund` |
| **Outlaws / Bandits** | `50` | Speaker ID/name matches `bandit` / `looter` / `raider` / `outlaw` |
| **Wounded (`HP <= 35%`)** | `50` | `speaker.Health / speaker.HealthLimit <= 0.35` |
| **Last Stand / Outnumbered** | `50` | Speaker's team alive count `< 60%` of opposing forces |
| **Weather: Rain / Mud** | `40` | Rain density `> 0.25` or Autumn — **only when NOT in heavy melee (`!drastic`)** |
| **Weather: Cold / Winter / Snow** | `30` | Winter/snow scene — **only when NOT in heavy melee (`!drastic`)** |
| **Weather: Night Battle** | `30` | `TimeOfDay < 5.5` or `> 20.0` — **only when NOT in heavy melee (`!drastic`)** |
| **Post-Battle Aftermath** | `40` | Mixed into `IsBattleWon()` alongside Victory lines |
| **Order Acknowledgements** | `32` | Triggered when the player issues formation orders |
| **Standard / Banner Rally** | `30` | Pre-battle, mounted/foot waves, and `V` shout |
| **Advance** | `25` | Advance orders and formation waves |
| **Victory** | `23` | `IsBattleWon()` (locks out charging/warning cries) |
| **Rout / Panic** | `20` | Enemy panic spikes (`OnAgentPanicked`) |
| **Crown: Edward IV Friendly** | `20` | Speaker within **15m** of `vlandia` leader (Edward IV) |
| **Crown: Anti-Edward IV** | `15` | Enemy within **15m** of Edward IV (never calls him King) |
| **Crown: Henry VI Friendly** | `20` | Speaker within **15m** of `sturgia` leader (Henry VI) |
| **Crown: Anti-Henry VI** | `15` | Enemy within **15m** of Henry VI (never calls him King) |
| **Great Nobles Friendly (`15m`)** | `15` | Ally within **15m** of a `Clan.Tier >= 4` lord |
| **Anti-Great Nobles (`15m`)** | `15` | Enemy within **15m** of a `Clan.Tier >= 4` lord |
| **Warnings (Flank/Arrow/Horse)** | `19` | Combat waves & enemy formations |
| **Infantry Charge / Chorus** | `18` | Charge orders & melee waves |
| **Pre-Battle** | `13` | `OnDeploymentFinished()` initial wave |
| **Fall Back / Retreat** | `12` | Retreat/fall-back orders |
| **Kill Quips** | `12` | `OnAgentRemoved` (scaled by MCM frequency) |
| **Follow Me** | `10` | Follow orders |
| **Other (Original Base / Helm)** | `26` | Legacy base clips & `_helm` muffled variants |
| **Total** | **`3,293`** | **All 3D entries verified (`0` missing / `0` empty)** |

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

### 语音分类、数量与触发机制（共 `3,293` 条 3D 音效）

全部字幕均已包含在仓库 [`Source/VoiceSubtitles.cs`](Source/VoiceSubtitles.cs) 中（共 **`3,241`** 个独立字幕键；其余 `52` 条为 `_helm` 头盔闷响变体，自动复用基础台词字幕）。

| 分类 | 条数 | 触发机制 |
|---|---:|---|
| **Anti-Faction 通用嘲讽**（`b12/13/25` + `b3/6/7`） | `480` | 根据敌方派系从 `_antiFactionPools[enemyKey]` 抽取 |
| **大贵族家族正面战吼**（13 个核心家族） | `245` | 根据说话者 `Clan.StringId` 匹配 `_clanPosPools` |
| **Anti-Great Houses 家族嘲讽** | `175` | 根据敌方 `Clan.StringId` 匹配 `_antiClanPools`（如 *"Which king today, Stanley?"*） |
| **约克（York）正面池** | `150` | 说话者属于 `vlandia` |
| **兰开斯特（Lancaster）正面池** | `150` | 说话者属于 `sturgia` |
| **骑兵** | `141` | 骑乘单位（`speaker.HasMount`）与 `V` 键呐喊 |
| **长弓 / 射手 / 齐射** | `120` | 齐射指令、远程单位、装填与木桩阶段 |
| **通用战吼** | `118` | 通用波次、散兵随机发言与 `V` 键呐喊 |
| **阵型 / 坚守** | `116` | 坚守/盾墙/方阵/楔形指令与防御波次 |
| **Ellie Williams（`hv/*`）** | `111` | 独立概率循环（冷却 `9–14s`、每 `4s` `35%`）、击杀、命令、和平闲聊与部队对话 |
| **Elizabeth of York（`hv/*`）** | `102` | 独立概率循环（冷却 `10–16s`、每 `4s` `30%`）、命令、预警、大厅闲聊与部队对话 |
| **攻城攻方** | `102` | 攻城战且 `Team.Side == Attacker` |
| **攻城守方** | `70` | 攻城战且 `Team.Side == Defender` |
| **低阶征召兵（`T1–T2`）** | `100` | `CharacterObject.Tier <= 2`（接战前权重更高） |
| **精锐骑士 / 老兵（`T5–T6`）** | `100` | `CharacterObject.Tier >= 5`（接战前权重更高） |
| **苏格兰（Scotland）正面池** | `85` | 说话者属于 `khuzait` |
| **群岛领主（Isles）正面池** | `82` | 说话者属于 `battania` |
| **兵种战术互呼** | `80` | 步↔弓、骑→步战术呼应 |
| **威尔士长弓手** | `68` | 兵种 ID/名称匹配 `welsh` |
| **雇佣兵 / Routiers** | `68` | 兵种或派系匹配 `merc` / `routier` / `french` / `burgund` |
| **流寇 / 山贼** | `50` | 兵种匹配 `bandit` / `looter` / `raider` / `outlaw` |
| **残血（`HP <= 35%`）** | `50` | 单兵血量低于 `35%` |
| **逆风 / 死战** | `50` | 己方存活人数低于敌方 `60%` |
| **天气：雨天 / 泥泞** | `40` | 雨势 `> 0.25` 或秋季（**仅非激战阶段触发**） |
| **天气：严寒 / 冬季 / 雪地** | `30` | 冬季或雪地场景（**仅非激战阶段触发**） |
| **天气：夜战** | `30` | 夜间时段（**仅非激战阶段触发**） |
| **战后打扫战场** | `40` | `IsBattleWon()` 胜利后与胜利台词混播 |
| **命令应答** | `32` | 玩家下达阵型指令时触发 |
| **军旗集结** | `30` | 战前、波次与 `V` 键呐喊 |
| **推进** | `25` | 推进指令与行军波次 |
| **胜利** | `23` | `IsBattleWon()` 锁定播放 |
| **溃逃 / 惊恐** | `20` | 敌军大量溃逃时触发 |
| **国王亲征：Edward IV 己方** | `20` | 距 `vlandia` 君主 **`15m` 内**的己方士兵 |
| **国王亲征：Anti-Edward IV** | `15` | 距 Edward IV **`15m` 内**的敌方士兵（不称 King） |
| **国王亲征：Henry VI 己方** | `20` | 距 `sturgia` 君主 **`15m` 内**的己方士兵 |
| **国王亲征：Anti-Henry VI** | `15` | 距 Henry VI **`15m` 内**的敌方士兵（不称 King） |
| **大贵族亲征：己方（`15m`）** | `15` | 距 `Clan.Tier >= 4` 领主 **`15m` 内**的己方士兵 |
| **大贵族亲征：敌方（`15m`）** | `15` | 距 `Clan.Tier >= 4` 领主 **`15m` 内**的敌方士兵 |
| **警告（侧翼/箭雨/骑兵）** | `19` | 战斗波次与敌方阵型 |
| **步兵冲锋 / 合唱** | `18` | 冲锋指令与近战波次 |
| **战前** | `13` | 部署结束首波喊话 |
| **撤退 / 后撤** | `12` | 后撤指令 |
| **击杀短评** | `12` | `OnAgentRemoved`（受 MCM 频率滑块缩放） |
| **跟随** | `10` | 跟随指令 |
| **其他（原始基础 / 头盔变体）** | `26` | 早期基础语音与 `_helm` 变体 |
| **总计** | **`3,293`** | **全部校验通过（`0` 缺失 / `0` 空文件）** |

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
