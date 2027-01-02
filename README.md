# BattlefieldVoices

A context-aware battlefield, naval, and living-world ambient voice mod for *Mount & Blade II: Bannerlord* (built for the *War of the Roses* / *Dell'arte della Guerra* era).

**Current totals (all verified, `0` missing / `0` empty):**
- **`7,610`** custom 3D voice entries bundled in `BattlefieldVoices` (`7,669` subtitle keys in [`Source/VoiceSubtitles.cs`](Source/VoiceSubtitles.cs); `37` `_helm` variants share base subtitles)
- **`+111`** optional Ellie Williams 3D lines housed in the standalone `EllieWilliams` module (**`7,721`** total 3D lines in-game)
- **`229`** 2D companion dialogue clips (`109` Elizabeth of York + `120` Ellie Williams)
- **`500`** multi-turn 2–4 person group conversations (`1,353` lines)

[中文说明](#中文说明)

---

## Core Features & Audio Engine

- **Event-Driven Tactical Director (P0 → P1 → P2)**
  - **P0 Real-Time Triggers**:
    - **Siege ladders on wall** (`SiegeLadder` polling → `d4_lada_` / `d4_ladd_` + `20s` priority window)
    - **Gate destroyed / breached** (`CastleGate.IsDestroyed` → `d2_brka_` / `d2_brkd_` + `20s` priority window)
    - **Real arrow volley sliding window** (`OnMissileCollisionReaction`, `≥ 3` hits in `4.0s` → `d8_uvol_` in **both** sieges and field battles!)
    - **Active anti-cavalry alert** (enemy cavalry charging within `35m` at `≥ 6m/s` → `d1_acav_`)
    - **Dying last breaths** (`d16_die_`), **comrade down** (`d17_down_`), **commander down** (`d9_cmdp/n_`), and **critical wounded** (`HP ≤ 15%` / `≤ 35%`)
  - **P1 Phase & Terrain Triggers**:
    - Siege keep last stand (`d5_keep_`) unlocks **only** when defenders drop below `35%` of active troops; sally-out (`d6_sally_`) triggers on defender `Advance` orders; early siege (`< 90s`) favors bombardment (`d3_bmba/d_`).
    - Naval battles (`Wave N`) split into sailing (`< 75s`), sea volleys (under volley), and boarding/hull damage (heavy melee).
    - High-ground lines (`d13_hg_`) require `≥ 4.0m` elevation advantage over the enemy average; river lines (`d13_riv_`) require a `river / bridge / ford / crossing` scene name.
  - **P2 General Fallback**: Faction shouts, rank/weather calls (pre-melee only), and battle cries.

- **AAA-Style Voice Budgeting & Mix Clarity**
  - **Moving 3D `SoundEvent` Tracking**: Voices physically follow moving speakers every frame and cull cleanly beyond preload range `+ 15m`.
  - **Two-Tier Voice Budget (no mid-sentence chopping)**:
    - **Near-field (`≤ 15m`)**: Dedicated reserved slots (`2`, expanding to `3` in `800+` man battles) with a `0.10s` start gap and gentle `0.30s` hero ducking.
    - **Mid-field (`15m – PreloadRadius`)**: Separate pool scaled dynamically by alive battle size (base MCM value + `+0` / `+1` / `+2` / `+3` / `+4` at `<80` / `80+` / `250+` / `500+` / `800+` soldiers, capped at `10`).
  - **Strict Audio/Subtitle Sync**: Floating subtitles only display when audio actually starts playing.
  - **Dynamic Vanilla Scream Ducking (`VanillaVoicePatch`)**: When a priority or near-field voice is playing, vanilla `Agent.MakeVoice` probability automatically drops to `1/4` (min `5%`) so speech cuts cleanly through crowd noise.
  - **Allied/Enemy Fairness & FOV Weighting**: Shuffled `(team, formation)` waves and random agent scan offsets ensure player, allied, and enemy teams all speak fairly, while sampling biases speakers closer to your camera look direction.
  - **Automatic Log Rotation**: `BattlefieldVoices.log` rolls cleanly if it exceeds `2 MB`, and every player `V` line is always logged for easy debugging.

- **Hold-`V` Radial Voice Wheel (Native `O`-Menu Style)**
  - **Short tap `V` (`< 0.22s`)**: Context-smart random shout (combat) or greeting/small talk (peaceful).
  - **Hold `V` (`≥ 0.22s`)**: Opens a radial menu built with Bannerlord's native `O`-menu assets (`RadialMenu\radial_menu_bg`, `Mission.Radial.Item.Background`, `Mission.Radial.Item.Glow`, `Mission.CheerBark.Item.Text`) with hover click sound (`event:/ui/default`), no duplicate center label, and no number prefixes. Supports mouse direction and number keys `1–8`.
  - **Battle (8 slots)**: `Rally`, `Charge`, `Hold`, `Taunt`, `Warn`, `Praise`, `Rumour`, `Victory`.
  - **Tavern (6 slots)**: `Flirt` *(auto-appears when a female NPC is within `8.5m`)* / `Toast`, `Drink`, `Gossip`, `Praise`, `Jest`, `Loyalty`.
    - **`Flirt`**, **`Drink`**, and **`Loyalty`** trigger an automatic reply from the nearest tavern maid, patron, or guard **after you finish speaking** (measured clip duration `+ 0.45s`), with stationary gaze tracking!
  - **Town / Village / Lord's Hall (6 slots)**: `Greet` (`Salute` in halls), `Chat`, `News`, `Praise`, `Local`, `Loyalty`.

- **Living-World Ambient & Group Conversations**
  - Gender-, age- (`< 16` muted, `16–34` young, `35+` older), occupation-, and faction-matched NPCs across towns, villages (`75m+` pickup radius), taverns, lord's halls, dungeons, prison breaks, town stealth, hideouts, and tournaments / Arena Free Fight.
  - **Group Conversation Guard**: Random single chatter pauses while a multi-turn group conversation still has queued turns, preventing overlapping FMOD voice stealing.

- **MCMv5 Settings**
  - **Display**: Console logs, soldier/Ellie/Beth floating text toggles, font size (`14–42`), independent floating text visible radius (`0–500m`).
  - **Audio**: Vanilla screams (`0–100%`), dynamic heavy-combat boost, post-battle hero map line, overall mod frequency (`10–1000%`), near-player sound radius (`0–500m`), base max simultaneous trooper voices (`1–8`).
  - **Ambient Voices**: Master toggle, max simultaneous ambient voices (`1–16`), pickup radius (`10–150m`), and 7 independent `0–1000%` density sliders (Town/Market, Village, Tavern, Lord's Hall, Arena/Tournament, Prison/Dungeon, Stealth/Hideout).

---

## Complete Audio Breakdown (`7,610` Bundled 3D + `111` Ellie Standalone)

### 1. Kingdoms, Factions & Anti-Faction Taunts (Base)
| Category | Lines | When It Plays |
|---|---:|---|
| **House of York (Pos)** | `150` | Speaker belongs to House of York |
| **House of Lancaster (Pos)** | `150` | Speaker belongs to House of Lancaster |
| **Crown of Scotland (Pos)** | `85` | Speaker belongs to the Crown of Scotland |
| **Lordship of the Isles (Pos)** | `82` | Speaker belongs to the Lordship of the Isles |
| **Welsh Longbowmen** | `68` | Welsh archers and troops |
| **Mercenaries / Routiers (Base)** | `68` | Hired mercenaries, routiers, French, and Burgundian troops |
| **Outlaws / Bandits** | `50` | Bandits, looters, raiders, and outlaws |
| **Anti-Faction Taunts** | `480` | Fighting an opposing kingdom or faction (`O(N)` speaker-agnostic pools) |

### 2. Great Houses & Crown Proximity (Base + `Wave D14`)
| Category | Lines | When It Plays |
|---|---:|---|
| **Great Houses Positive** (13 Houses, base) | `245` | Fighting under Neville/Warwick, Percy, Stanley, Clifford, Beaufort, Tudor, Howard, Woodville, de Vere, Stewart, Douglas, Campbell, or MacDonald |
| **Anti-Great Houses Taunts** (base) | `175` | Fighting against a rival noble house |
| **Great Houses Reinforcements** (`d14_clan_`) | `140` | Extra battle lines for the thinner Great House pools |
| **Crown: Edward IV** (Friendly / Anti) | `20` / `15` | Within `15m` of King Edward IV |
| **Crown: Henry VI** (Friendly / Anti) | `20` / `15` | Within `15m` of King Henry VI |
| **Great Nobles** (Friendly / Anti) | `15` / `15` | Within `15m` of a high-tier noble (`Clan.Tier >= 4`) |

### 3. Battlefield, Tactical & Siege Expansion (Base + `Wave D`: `1,310` Lines)
| Category | Lines | When It Plays |
|---|---:|---|
| **Base Cavalry / Archers / Cross-Unit Calls** | `141` / `120` / `80` | Mounted units, volleys, and infantry/archer/cavalry callouts |
| **Base Levies (T1–2) / Elites (T5–6)** | `100` / `100` | Rank-gated lines (higher weight before heavy melee) |
| **Base Wounded / Last Stand** | `50` / `50` | `HP ≤ 35%` (`85%` boost at `≤ 15%`) / outnumbered `< 60%` |
| **Base Formations / Orders / Siege / Charge / Advance / Retreat / Follow / Standard** | `405` | Hold, shield wall, square, wedge, orders, banners, and base siege pools |
| **Base Weather (Mud / Cold / Night)** | `40` / `30` / `30` | Marching / pre-melee only |
| **Base Cries / Pre-Battle / Warnings / Kills / Rout / Victory / Aftermath / Helm** | `265` | General battle flow and post-battle aftermath |
| **Anti-Cavalry Brace** (`d1_acav_`) | `60` | **P0** enemy cavalry charging within `35m`, or schiltron/circle orders |
| **Siege Breach / Gate** (`d2_brka_` / `d2_brkd_`) | `80` | **P0** gate destroyed or breach event |
| **Siege Bombardment** (`d3_bmba_` / `d3_bmbd_`) | `60` | **P1** early siege phase (`< 90s`) |
| **Siege Ladders** (`d4_lada_` / `d4_ladd_`) | `60` | **P0** ladder newly reaches wall (`OnWall`) |
| **Siege Keep Last Stand** (`d5_keep_`) | `60` | **P1** defenders below `35%` surviving ratio |
| **Siege Sally Out** (`d6_sally_`) | `40` | **P1** defender `Advance` order in siege |
| **Flanked / Flanking** (`d7_flkd_` / `d7_flkg_`) | `80` | Field tactical flavor |
| **Under Arrow Volley** (`d8_uvol_`) | `50` | **P0** real `4s` missile-hit sliding window (sieges **and** field battles) |
| **Commander Down (Pos / Neg)** (`d9_cmdp/n_`) | `60` | Hero / lord falls in battle |
| **Dismount / Mount** (`d10_dism_`) | `40` | Mount/dismount orders |
| **Reform / Ack / Follow / Fall Back** (`d11_`) | `160` | Line orders, acknowledgements, follow, and retreat |
| **Siege Assault & Defense General** (`d12_`) | `150` | Default siege combat chatter |
| **Terrain: High Ground & River** (`d13_`) | `60` | Elevation `≥ +4m` / river-bridge-ford scenes only |
| **Heavy Melee Screams** (`d15_hvy_`) | `100` | Drastic combat intensity |
| **Dying Last Breaths** (`d16_die_`) | `60` | Dying soldier's final words |
| **Comrade Down** (`d17_down_`) | `50` | Nearby witness reacting to a fallen comrade |

### 4. Naval Battles, Foreign Mercenaries & Regional Flavor (`Wave N / M / C5–C6`: `550` Lines)
| Category | Lines | When It Plays |
|---|---:|---|
| **Naval: Sailing, Oars & Wind** (`n1_nav_sail_`) | `40` | Sea battles (`< 75s`) |
| **Naval: Boarding Attack & Defense** (`n2_nav_brd_`) | `60` | Sea battles (heavy melee) |
| **Naval: Hull Damage, Ramming & Overboard** (`n3_nav_hull_`) | `50` | Sea battles (heavy melee) |
| **Naval: Sea Volleys & Capture** (`n4_nav_vol_`) | `40` | Sea battles (under volley) |
| **Mercs: French / Routiers** (`m1_fr_`) | `50` | Routier, French, and Burgundian troops (accent + French cries) |
| **Mercs: Swiss** (`m2_sw_`) | `45` | `dadg_swiss_*` troops (accent + German cries) |
| **Mercs: Hanseatic** (`m3_hn_`) | `25` | `hanse_*` troops |
| **Mercs: Anglo-Irish** (`m3_ir_`) | `20` | `dadg_hiberno_*` / Irish troops |
| **Wars of the Roses Rumors** (`c5_rum_`) | `120` | Battle flavor & `Rumour`/`Gossip`/`News` wheel slots |
| **Regional English Flavor** (`c6_reg_`) | `100` | Battle flavor & `Jest`/`Local` wheel slots |

### 5. Civilian, Peaceful, Stealth, Prison & Arena (`Wave P`: `1,215` Lines)
| Category | Lines | When It Plays |
|---|---:|---|
| **Town Civilians** (`p1_`, gender & age) | `80` | Town streets (`< 16` muted) |
| **Town & Peace Guards** (`p2_`) | `60` | Peaceful guards on duty |
| **Village Civilians** (`p3_`, gender & age) | `80` | Open villages (`75m+` pickup radius) |
| **Tavern Patrons & Maids** (`p4_`, incl. flirting) | `130` | Taverns and `Flirt` / `Drink` wheel actions |
| **Lord's Hall Nobles** (`p5_`, gender & age) | `70` | Keeps and lord's halls |
| **Prison Break / Dungeon Alert** (`p6_`) | `60` | Prison breaks |
| **Town Stealth / Disguise** (`p7_`) | `60` | Sneaking into enemy towns |
| **Tournament / Arena** (`p8_`) | `60` | Tournaments and Arena Free Fight |
| **Bandit Hideouts** (`p9_`) | `50` | Hideout raids |
| **Alleys & Gangsters** (`p10_`) | `40` | Town alleys |
| **Besieged / Wartime Civilians** (`p11_`) | `40` | Wartime town tension |
| **Night Patrol** (`p12_`) | `40` | Nighttime town watch |
| **Royal / Great Noble Entourage** (`p13_`) | `30` | Bystanders near kings/lords & `Praise` wheel slot |
| **Market Hawkers** (`p14_`) | `40` | Town markets |
| **Faction-Locked Town Chatter** (`p15_`) | `160` | York, Lancaster, Scotland, Isles, Welsh (never mixed) |
| **Gate Guards & Peaceful Prison Guards** (`p16_`) | `60` | Town gates & calm dungeons |
| **Docks & Waterfront** (`p17_`) | `50` | Harbors and waterfronts |
| **Prisoners (Commoners & Nobles)** (`p18_`) | `45` | Dungeon prisoners |
| **Notables** (`p19_`: shopkeepers/headmen/preachers) | `60` | Town shopkeepers, village headmen, preachers |

### 6. 2–4 Person Group Conversations (`Wave T + Wave T2`: `500` Groups / `1,353` Lines)
| Batch / Scenario | Groups | Lines | When It Plays |
|---|---:|---:|---|
| **Town Civilians** (`T1`) | `60` | `160` | Town streets and squares |
| **Village Small Talk** (`T2`) | `48` | `127` | Open villages |
| **Guards on Patrol** (`T3`) | `48` | `139` | Town guards standing together |
| **Tavern Banter** (`T4`) | `48` | `120` | Taverns (patrons & maids) |
| **Lord's Hall Society** (`T5`) | `48` | `127` | Keeps and lord's halls |
| **Faction-Locked Conversations** (`T6`) | `48` | `120` | York (`t6_yk`), Lancaster (`t6_ln`), Scotland (`t6_sc`) |
| **Tavern Maid Gossip** (`T7`) | `32` | `90` | Taverns (all-female groups) |
| **Gate Checks & Caravans** (`T8`) | `36` | `100` | Towns (guards & traders) |
| **Market Haggling** (`T9`) | `36` | `100` | Towns (shopkeepers & customers) |
| **Dungeon Prisoner Chatter** (`T10`) | `30` | `80` | Dungeons and prison scenes |
| **Hall Political Sparring** (`T11`) | `36` | `100` | Lord's halls (York vs. Lancaster politics) |
| **Dockhand Crew Chatter** (`T12`) | `30` | `90` | Waterfronts and town scenes |

### 7. Named Companions
| Category | 3D Lines | 2D Clips | Notes |
|---|---:|---:|---|
| **Elizabeth of York** (`dadg_lord_1_5`) | `102` | `109` | Bundled in `BattlefieldVoices` |
| **Ellie Williams** *(standalone optional mod)* | `111` | `120` | Bundled inside `EllieWilliams` (auto-detected) |

---

## Requirements, Installation & Build

### Required
- *Mount & Blade II: Bannerlord* **v1.5.7** (`Native`, `SandBoxCore`, `Sandbox`)
- **Dell'arte della Guerra** (*War of the Roses* **v0.3.1+** recommended)

### Optional
- **[Elizabeth of York (White Princess)](https://github.com/CatoTheGrenadier/ElizabethOfYork)**
- **Ellie Williams** *(local optional mod — not hosted publicly; works standalone or alongside `BattlefieldVoices`)*
- **Bannerlord.MBOptionScreen (MCMv5)** — enables in-game settings menu
- **Bannerlord.Harmony** — enables dynamic vanilla scream/shout throttling

### Installation
1. Copy `BattlefieldVoices` into `Mount & Blade II Bannerlord\Modules\`.
2. Load after `Native`, `SandBoxCore`, `Sandbox`, `DellarteDellaGuerra` (and optionally `Harmony` / `MCMv5`).
3. Configure under **Mod Options → Battlefield Voices**.

### Building from Source
```powershell
dotnet build Source\BattlefieldVoices.csproj -c Release
Copy-Item Source\bin\Release\BattlefieldVoices.dll bin\Win64_Shipping_Client\BattlefieldVoices.dll -Force
```

## License & Credits
- Released under the [MIT License](LICENSE).
- Thanks to the **Dell'arte della Guerra** team for the *War of the Roses* mod.

---

## 中文说明

**BattlefieldVoices** 是为《骑马与砍杀2：霸主》（适配 *War of the Roses* / *Dell'arte della Guerra* 玫瑰战争时代）制作的战场、海战与市井环境语音 Mod。

**当前总规模（全部校验通过，`0` 缺失 / `0` 空文件）：**
- **`7,610`** 条内置 3D 语音（[`Source/VoiceSubtitles.cs`](Source/VoiceSubtitles.cs) 含 `7,669` 个字幕键，其中 `37` 条 `_helm` 头盔变体自动复用基础字幕）
- **`+111`** 条已迁入独立 `EllieWilliams` 模块的可选 Ellie 3D 语音（游戏内合计 **`7,721`** 条 3D 语音）
- **`229`** 个 2D 同伴对话音频（Elizabeth `109` + Ellie `120`）
- **`500`** 组 2–4 人多轮群像对话（`1,353` 条）

### 核心机制与音频引擎

- **事件驱动战术语音导演（P0 → P1 → P2）**
  - **P0 实时突发事件**：
    - **云梯搭墙**（`SiegeLadder` 状态检测 → `d4_lada_` / `d4_ladd_` + `20s` 优先窗口）
    - **城门被破 / 缺口**（`CastleGate.IsDestroyed` → `d2_brka_` / `d2_brkd_` + `20s` 优先窗口）
    - **真实箭雨滑窗**（`OnMissileCollisionReaction`，`4.0s` 内 `≥ 3` 次远程命中 → **攻城与野战均触发** `d8_uvol_`）
    - **主动反骑兵警报**（敌骑 `35m` 内高速冲锋 `≥ 6m/s` → `d1_acav_`）
    - **临终遗言**（`d16_die_`）、**目睹战友倒下**（`d17_down_`）、**主将倒地**（`d9_cmdp/n_`）及 **残血嘶吼**（`≤ 15%` 极高权重 / `≤ 35%`）
  - **P1 阶段与地形真实过滤**：
    - 主堡死战（`d5_keep_`）**仅在守方存活低于 `35%`** 时解锁；出城反击（`d6_sally_`）在攻城守方下达 `Advance` 时触发；前期（`< 90s`）偏炮击（`d3_bmba/d_`）。
    - 海战（`Wave N`）按阶段自动拆分：开局操船（`< 75s`）、受齐射（`n4`）、肉搏接舷/船损（`n2`/`n3`）。
    - 高地语音（`d13_hg_`）要求高于敌方均高 `≥ 4.0m`；河流语音（`d13_riv_`）仅在场景名含 `river / bridge / ford / crossing` 时触发。
  - **P2 通用兜底**：派系口号、兵阶/天气（仅接战前）、通用战吼。

- **AAA 级并发调度与清晰度优化**
  - **移动 3D 声源追踪**：每帧随说话者移动更新位置，超出预加载半径 `+ 15m` 自动回收。
  - **双层并发槽位（绝不中途截断句子）**：
    - **贴身层（`≤ 15m`）**：专属 `2` 槽（`800+` 人大战扩至 `3` 槽），启动间隔 `0.10s`，主角避让仅 `0.30s`。
    - **中距层（`15m – PreloadRadius`）**：随战场存活人数动态扩容（以 MCM 滑块为基准，`<80 / 80+ / 250+ / 500+ / 800+` 分别 `+0/+1/+2/+3/+4`，上限 `10`）。
  - **音画强绑定**：仅在音频真正启动成功时显示头顶气泡，彻底消除“有字无声”。
  - **原版嚎叫动态避让（`VanillaVoicePatch`）**：贴身或主角说话时，原版 `Agent.MakeVoice` 放行率临时压到 `1/4`（保底 `5%`），说完立即恢复。
  - **友军/敌军公平抽签 & 视野加权**：编队洗牌 + 随机遍历起点确保己方、友军、敌军均衡发声，并优先挑选你镜头正对且更近的士兵。
  - **日志自动轮转**：`BattlefieldVoices.log` 超过 `2 MB` 自动重开，且永久记录主角 `V` 键触发的每条语音 ID。

- **长按 `V` 环形语音轮盘（原版 `O` 键同款 UI）**
  - **短按 `V`（`< 0.22s`）**：原有智能随机喊话 / 搭话。
  - **长按 `V`（`≥ 0.22s`）**：弹出复用原版 `O` 键素材（`RadialMenu\radial_menu_bg`、`Mission.Radial.Item.Background`、`Mission.Radial.Item.Glow`、`Mission.CheerBark.Item.Text`）的纯净环形轮盘（**无中心重复词、无数字编号**），切换扇区带轻脆点击音效，支持鼠标指方向或数字键 `1–8`。
  - **战斗（8 格）**：`Rally` / `Charge` / `Hold` / `Taunt` / `Warn` / `Praise` / `Rumour` / `Victory`。
  - **酒馆（6 格）**：`Flirt` *(附近 `8.5m` 有女性时自动出现)* / `Toast`、`Drink`、`Gossip`、`Praise`、`Jest`、`Loyalty`。
    - 选 **`Flirt` / `Drink` / `Loyalty`** 时，会在你**整句说完 `+0.45s` 后**自动触发最近女侍/酒客/守卫自然回话 + 静止对视！
  - **城镇 / 村庄 / 领主大厅（6 格）**：`Greet`（大厅为 `Salute`）/ `Chat` / `News` / `Praise` / `Local` / `Loyalty`。

- **和平生态与防抢断**
  - 严格匹配性别、年龄（`< 16` 静音、`16–34` 青年、`35+` 中老年）、职业与派系，覆盖城镇、村庄（`75m+` 拾音半径）、酒馆、领主大厅、地牢、劫狱、潜入、强盗营地及竞技场/锦标赛。
  - **群聊保护锁**：某组多轮群聊尚有排队台词时，暂缓开启额外的单人 `p*` 闲聊，避免 FMOD 并发抢断。

- **MCMv5 设置菜单**
  - **Display**：控制台日志、士兵/Ellie/Beth 悬浮字幕开关、字号（`14–42`）、字幕可见半径（`0–500m`）。
  - **Audio**：原版喊叫（`0–100%`）、激战动态增频、战后大地图同伴语音、整体喊话频率（`10–1000%`）、声音半径（`0–500m`）、基础并发上限（`1–8`）。
  - **Ambient Voices**：总开关、并发上限（`1–16`）、拾音半径（`10–150m`），以及 7 个场景独立密度滑块（`0–1000%`）。

### 完整音频分类表（内置 `7,610` 条 + Ellie 独立 `111` 条）

#### 1. 王国、派系与敌对嘲讽（基础）
| 分类 | 条数 | 触发时机 |
|---|---:|---|
| **约克（York）正面** | `150` | 约克阵营士兵 |
| **兰开斯特（Lancaster）正面** | `150` | 兰开斯特阵营士兵 |
| **苏格兰（Scotland）正面** | `85` | 苏格兰阵营士兵 |
| **群岛领主（Isles）正面** | `82` | 群岛领主阵营士兵 |
| **威尔士长弓手** | `68` | 威尔士部队 |
| **雇佣兵 / Routiers（基础）** | `68` | 佣兵、法军与勃艮第部队 |
| **流寇 / 山贼** | `50` | 盗贼、劫匪、流寇 |
| **Anti-Faction 通用嘲讽** | `480` | 对阵敌方派系（`O(N)` 通用池） |

#### 2. 大贵族家族与国王亲征（基础 + `Wave D14`）
| 分类 | 条数 | 触发时机 |
|---|---:|---|
| **大贵族家族正面战吼**（13 大家族，基础） | `245` | Neville/Warwick、Percy、Stanley、Clifford、Beaufort、Tudor、Howard、Woodville、de Vere、Stewart、Douglas、Campbell、MacDonald |
| **Anti-Great Houses 嘲讽**（基础） | `175` | 对阵敌方贵族家族 |
| **大家族薄弱池补强**（`d14_clan_`） | `140` | 补强各大家族语音厚度 |
| **Edward IV 亲征**（己方 / 敌方） | `20` / `15` | 距爱德华四世 `15m` 内 |
| **Henry VI 亲征**（己方 / 敌方） | `20` / `15` | 距亨利六世 `15m` 内 |
| **大贵族亲征**（己方 / 敌方） | `15` / `15` | 距高阶大贵族 `15m` 内（`Clan.Tier >= 4`） |

#### 3. 战场、战术与攻城（基础 + `Wave D`：`1,310` 条）
| 分类 | 条数 | 触发时机 |
|---|---:|---|
| **基础骑兵 / 射手 / 兵种互呼** | `141` / `120` / `80` | 骑乘、齐射、步弓骑战术呼应 |
| **基础低阶征召兵 / 精锐骑士** | `100` / `100` | `Tier ≤ 2` / `Tier ≥ 5`（接战前权重更高） |
| **基础残血 / 逆风死战** | `50` / `50` | `HP ≤ 35%`（`≤ 15%` 时 `85%` 权重）/ 人数劣势 `< 60%` |
| **基础阵型 / 命令 / 攻城 / 冲锋 / 推进 / 撤退 / 跟随 / 军旗** | `405` | 盾墙、方阵、楔形、指令与基础攻城池 |
| **基础天气（泥泞 / 严寒 / 夜战）** | `40` / `30` / `30` | 仅行军与接战前 |
| **基础战吼 / 战前 / 预警 / 击杀 / 溃逃 / 胜利 / 战后 / 头盔** | `265` | 常规战斗流程与战后感言 |
| **反骑兵拒马**（`d1_acav_`） | `60` | **P0** 敌骑 `35m` 内高速冲来，或方阵/圆阵命令 |
| **攻城破门 / 缺口**（`d2_brka/d_`） | `80` | **P0** 城门被破瞬间 |
| **攻城炮击**（`d3_bmba/d_`） | `60` | **P1** 攻城前期（`< 90s`） |
| **攻城云梯**（`d4_lada/d_`） | `60` | **P0** 云梯刚搭上城墙 |
| **退守主堡死战**（`d5_keep_`） | `60` | **P1** 守方存活 `< 35%` |
| **出城反击**（`d6_sally_`） | `40` | **P1** 攻城守方下达 `Advance` 命令 |
| **侧翼受袭 / 包抄**（`d7_flkd/g_`） | `80` | 野战战术语音 |
| **箭雨压制**（`d8_uvol_`） | `50` | **P0** `4s` 真实远程命中滑窗（攻城/野战通用） |
| **主将倒地（己/敌）**（`d9_cmdp/n_`） | `60` | 领主/英雄倒下反应 |
| **下马 / 上马**（`d10_dism_`） | `40` | 上下马命令 |
| **重整 / 应答 / 跟随 / 后撤**（`d11_`） | `160` | 阵型指令与回应 |
| **攻城常规对喊**（`d12_`） | `150` | 默认攻城喊杀 |
| **地形：高坡 / 河流**（`d13_`） | `60` | 需高出敌方 `≥ 4m` / 河桥浅滩场景 |
| **重度肉搏嘶吼**（`d15_hvy_`） | `100` | 激烈肉搏阶段 |
| **临终遗言**（`d16_die_`） | `60` | 士兵阵亡瞬间 |
| **目睹战友倒下**（`d17_down_`） | `50` | 附近队友悲愤反应 |

#### 4. 海战、外籍雇佣兵与地域传闻（`Wave N / M / C5–C6`：`550` 条）
| 分类 | 条数 | 触发时机 |
|---|---:|---|
| **海战：操船 / 划桨 / 风向**（`n1_nav_sail_`） | `40` | 海战开局（`< 75s`） |
| **海战：接舷攻防**（`n2_nav_brd_`） | `60` | 海战激烈交锋 |
| **海战：撞角 / 船损 / 落水**（`n3_nav_hull_`） | `50` | 海战激烈交锋 |
| **海战：海上齐射与夺船**（`n4_nav_vol_`） | `40` | 海战受箭雨/齐射 |
| **雇佣兵：法兰西 / Routiers**（`m1_fr_`） | `50` | 法系佣兵（口音英语 + 法语短吼） |
| **雇佣兵：瑞士**（`m2_sw_`） | `45` | `dadg_swiss_*`（口音英语 + 德语短吼） |
| **雇佣兵：汉萨**（`m3_hn_`） | `25` | `hanse_*` 佣兵 |
| **雇佣兵：盎格鲁-爱尔兰**（`m3_ir_`） | `20` | `dadg_hiberno_*` / 爱尔兰佣兵 |
| **玫瑰战争民间传闻**（`c5_rum_`） | `120` | 战场风味及轮盘 `Rumour` / `Gossip` / `News` |
| **英伦地区方言风味**（`c6_reg_`） | `100` | 战场风味及轮盘 `Jest` / `Local` |

#### 5. 平民、和平场景、潜行、地牢与竞技场（`Wave P`：`1,215` 条）
| 分类 | 条数 | 触发时机 |
|---|---:|---|
| **城镇平民**（`p1_`，性别+年龄） | `80` | 城镇街道（`< 16` 静音） |
| **城镇与和平守卫**（`p2_`） | `60` | 和平值勤守卫 |
| **村庄平民**（`p3_`，性别+年龄） | `80` | 村庄（`75m+` 拾音） |
| **酒馆男客与女侍**（`p4_`，含调情） | `130` | 酒馆与轮盘 `Flirt` / `Drink` |
| **领主大厅贵族**（`p5_`，性别+年龄） | `70` | 领主大厅与主堡 |
| **劫狱与地牢警报**（`p6_`） | `60` | 劫狱任务 |
| **潜入敌城**（`p7_`） | `60` | 潜入状态 |
| **竞技场与锦标赛**（`p8_`） | `60` | 锦标赛及竞技场自由练习战 |
| **强盗营地夜袭**（`p9_`） | `50` | 藏身处袭击 |
| **小巷与帮派**（`p10_`） | `40` | 城镇小巷 |
| **围城 / 战时平民**（`p11_`） | `40` | 战时紧张氛围 |
| **夜巡宵禁**（`p12_`） | `40` | 夜间巡逻 |
| **国王 / 大贵族驾临**（`p13_`） | `30` | 君主/大贵族附近及轮盘 `Praise` |
| **市集叫卖**（`p14_`） | `40` | 城镇市集 |
| **派系锁定城镇闲聊**（`p15_`） | `160` | 严格按约克/兰开斯特/苏格兰/群岛/威尔士锁定 |
| **城门守卫与和平狱卒**（`p16_`） | `60` | 城门哨位与和平地牢 |
| **码头与港口**（`p17_`） | `50` | 港口水手 |
| **囚犯（平民与贵族）**（`p18_`） | `45` | 地牢囚犯 |
| **身份要人**（`p19_`：店主/村长/教士） | `60` | 店主、村长与教士 |

#### 6. 2–4 人群像对话（`Wave T + Wave T2`：`500` 组 / `1,353` 条）
| 批次 / 场景 | 组数 | 条数 | 触发时机 |
|---|---:|---:|---|
| **城镇平民闲聊**（`T1`） | `60` | `160` | 城镇街道与广场 |
| **村庄日常对话**（`T2`） | `48` | `127` | 村庄 |
| **守卫值勤互聊**（`T3`） | `48` | `139` | 城镇守卫小组 |
| **酒馆群聊**（`T4`） | `48` | `120` | 酒馆内 |
| **领主大厅社交**（`T5`） | `48` | `127` | 主堡与大厅 |
| **派系锁定对话**（`T6`） | `48` | `120` | 约克/兰开斯特/苏格兰聚落 |
| **酒馆女侍八卦**（`T7`） | `32` | `90` | 酒馆纯女侍组 |
| **城门盘查与商队**（`T8`） | `36` | `100` | 城镇城门与行商 |
| **市集砍价斗嘴**（`T9`） | `36` | `100` | 城镇市集 |
| **地牢囚犯互聊**（`T10`） | `30` | `80` | 地牢与劫狱 |
| **领主大厅政治交锋**（`T11`） | `36` | `100` | 红白玫瑰朝政议论 |
| **码头水手群聊**（`T12`） | `30` | `90` | 码头与城镇 |

#### 7. 具名同伴
| 分类 | 3D 条数 | 2D 音频 | 说明 |
|---|---:|---:|---|
| **Elizabeth of York**（`dadg_lord_1_5`） | `102` | `109` | 内置于 `BattlefieldVoices` |
| **Ellie Williams** *(独立可选 Mod)* | `111` | `120` | 随 `EllieWilliams` 携带（自动识别） |

### 依赖、安装与编译

- **必需**：Bannerlord **v1.5.7**、`Dell'arte della Guerra`（推荐 **v0.3.1+**）。
- **可选**：[Elizabeth of York](https://github.com/CatoTheGrenadier/ElizabethOfYork)、`EllieWilliams`（本地可选，未公开托管）、`MCMv5`、`Harmony`。
- **安装**：放入 `Modules\`，加载在 `DellarteDellaGuerra`（及可选 `Harmony` / `MCMv5`）之后。
- **协议**：[MIT License](LICENSE) ｜ 感谢 **Dell'arte della Guerra** 团队。
