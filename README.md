# BattlefieldVoices

A context-aware battlefield & ambient voice mod for *Mount & Blade II: Bannerlord* (built for the *War of the Roses* / *Dell'arte della Guerra* era), bundling **7,610 custom 3D voice lines** (plus **111 optional Ellie Williams 3D lines** in `EllieWilliams` and **229 2D companion dialogue clips**) with floating subtitles, **500** 2–4 person group conversations, and MCMv5 configuration.

> **Latest Update (Wave N + Wave M + Wave T2 + Wave C5/C6 — 7,610 bundled 3D entries)**:
> - **Wave N (`+190` naval clips)**: Sailing/oars/wind calls, boarding attack & defense, hull damage/ramming/man overboard, and sea volleys/capture cries for *War Sails* sea battles.
> - **Wave M (`+140` foreign mercenary clips)**: Accented English + occasional native shouts for **French/Routier** (`m1_fr_`), **Swiss** (`m2_sw_`), **Hanseatic** (`m3_hn_`), and **Anglo-Irish** (`m3_ir_`) mercenaries.
> - **Wave T2 (`+560` clips in `200` new multi-turn group conversations — `500` total)**: Tavern maid gossip (`batchT7`), gate checks (`batchT8`), market haggling (`batchT9`), dungeon prisoner chatter (`batchT10`), lord's hall political banter (`batchT11`), and dockhand crew chatter (`batchT12`).
> - **Wave C5/C6 (`+220` rumors & regional clips)**: Wars of the Roses rumors (`c5_rum_`) and regional English accents/flavor (`c6_reg_`).
> - **Audio Engine Polish**: Two-tier voice budget (reserved near-field slots `<= 15m` + battle-size scaled mid-field pool), softened priority ducking, strict audio/subtitle sync, dynamic vanilla scream ducking (`VanillaVoicePatch`), and shuffled team/formation selection so allied & enemy teams speak fairly.

[中文说明](#中文说明)

---

## Features

- **7,610 Bundled 3D Voice Lines (+111 optional Ellie Williams lines in `EllieWilliams`) & 229 2D Companion Clips**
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

## Audio Breakdown & Triggering Mechanisms (Legacy Base `3,293` Table + Wave D/P/T Update Above)

All subtitle lines are included in this repository at [`Source/VoiceSubtitles.cs`](Source/VoiceSubtitles.cs) (`3,241` unique keys; the remaining `52` entries are `_helm` helmet-muffled variants that share their base clip's subtitle automatically).

### Kingdoms, Factions & Anti-Faction Taunts
| Category | Lines | When It Plays |
|---|---:|---|
| **House of York (Pos)** | `150` | When the speaker belongs to House of York |
| **House of Lancaster (Pos)** | `150` | When the speaker belongs to House of Lancaster |
| **Crown of Scotland (Pos)** | `85` | When the speaker belongs to the Crown of Scotland |
| **Lordship of the Isles (Pos)** | `82` | When the speaker belongs to the Lordship of the Isles |
| **Welsh Longbowmen** | `68` | Welsh archers and troops |
| **Mercenaries / Routiers** | `68` | Hired mercenaries, routiers, French, and Burgundian troops |
| **Outlaws / Bandits** | `50` | Bandits, looters, raiders, and outlaws |
| **Anti-Faction Taunts** | `480` | When fighting an opposing kingdom or faction |

### Great Houses & Noble Clans
| Category | Lines | When It Plays |
|---|---:|---|
| **Great Houses Positive** (13 Houses) | `245` | When a soldier fights under a major noble house banner (Neville/Warwick, Percy, Stanley, Clifford, Beaufort, Tudor, Howard, Woodville, de Vere, Stewart, Douglas, Campbell, MacDonald/Isles) |
| **Anti-Great Houses Taunts** | `175` | When fighting against a specific rival noble house (e.g. *"Which king today, Stanley?"*) |

### Crown & Great Noble Presence (`15m` Proximity)
| Category | Lines | When It Plays |
|---|---:|---|
| **Crown: Edward IV Friendly** | `20` | Allied soldiers within 15m of King Edward IV |
| **Crown: Anti-Edward IV** | `15` | Enemy soldiers within 15m of Edward IV (never call him King) |
| **Crown: Henry VI Friendly** | `20` | Allied soldiers within 15m of King Henry VI |
| **Crown: Anti-Henry VI** | `15` | Enemy soldiers within 15m of Henry VI (never call him King) |
| **Great Nobles Friendly** | `15` | Allied soldiers within 15m of a major noble lord |
| **Anti-Great Nobles** | `15` | Enemy soldiers within 15m of a major noble lord |

### Troop Types & Roles
| Category | Lines | When It Plays |
|---|---:|---|
| **Cavalry** | `141` | Mounted soldiers during battle waves, ambient chatter, or pressing `V` |
| **Archers / Volley** | `120` | During volley orders, ranged combat, reloading, and setting stakes |
| **Cross-Unit Tactical Calls** | `80` | Infantry calling archers, archers warning infantry, and cavalry calling infantry |

### Troop Tiers & Battlefield Condition
| Category | Lines | When It Plays |
|---|---:|---|
| **Low-Tier Levies (Tier 1–2)** | `100` | Low-tier recruits and levies (more common before heavy melee begins) |
| **Elite Knights / Veterans (Tier 5–6)** | `100` | High-tier knights and veterans (more common before heavy melee begins) |
| **Wounded** | `50` | When a soldier drops to low health (35% or below) |
| **Last Stand / Outnumbered** | `50` | When a side is heavily outnumbered (less than 60% of enemy strength) |

### Formations, Orders & Siege
| Category | Lines | When It Plays |
|---|---:|---|
| **Formations / Hold** | `116` | During hold, shield wall, square, and wedge orders |
| **Infantry Charge / Chorus** | `18` | Charge orders and close-quarters pushes |
| **Advance** | `25` | When advancing on the enemy |
| **Fall Back / Retreat** | `12` | During retreat or fall-back orders |
| **Follow Me** | `10` | During follow orders |
| **Order Acknowledgements** | `32` | When the player issues formation orders |
| **Standard / Banner Rally** | `30` | Pre-battle, formation rallies, and pressing `V` |
| **Siege Attackers** | `102` | During sieges, for soldiers on the attacking side |
| **Siege Defenders** | `70` | During sieges, for soldiers on the defending side |

### Weather & Time of Day
| Category | Lines | When It Plays |
|---|---:|---|
| **Weather: Rain / Mud** | `40` | Rainy battles or autumn — only while marching / before heavy melee |
| **Weather: Cold / Winter / Snow** | `30` | Winter or snowy battles — only while marching / before heavy melee |
| **Weather: Night Battle** | `30` | Nighttime battles — only while marching / before heavy melee |

### General Battle Remarks & Aftermath
| Category | Lines | When It Plays |
|---|---:|---|
| **General Battle Cries** | `118` | General combat shouts, ambient chatter, and pressing `V` |
| **Pre-Battle** | `13` | Right after deployment finishes |
| **Warnings (Flank/Arrow/Horse)** | `19` | During combat waves and enemy threats |
| **Kill Quips** | `12` | After a soldier scores a kill |
| **Rout / Panic** | `20` | When enemy soldiers panic and break |
| **Victory** | `23` | After winning the battle (replaces charge and warning shouts) |
| **Post-Battle Aftermath** | `40` | After winning a battle, mixed with victory cries |
| **Other (Original Base / Helm)** | `26` | Legacy base clips and helmet-muffled variants |

### Civilian, Peaceful, Stealth, Prison & Arena (`Wave P` — `1,215` Lines)
| Category | Lines | When It Plays |
|---|---:|---|
| **Town Civilians** (`P1`, gender & age) | `80` | Walking in town streets (young/old men & women; `< 16` muted) |
| **Town & Peace Guards** (`P2`) | `60` | Peaceful town/village guards on duty |
| **Village Civilians** (`P3`, gender & age) | `80` | Villages (extended `75m+` pickup radius across open fields) |
| **Tavern Patrons & Maids** (`P4`, incl. flirting) | `130` | Taverns (patrons, tavern maids, and mutual flirting) |
| **Lord's Hall Nobles** (`P5`, gender & age) | `70` | Inside lord's halls and keeps |
| **Prison Break / Dungeon Alert** (`P6`) | `60` | Guard chatter, alerts, and imprisoned lords during prison breaks |
| **Town Stealth / Disguise** (`P7`) | `60` | Suspicious and alerted guards when sneaking into enemy towns |
| **Tournament / Arena** (`P8`) | `60` | Fighters and crowd chatter in tournaments and Arena Free Fight |
| **Bandit Hideouts** (`P9`) | `50` | Idle bandit guards and ambush alerts during hideout raids |
| **Alleys & Gangsters** (`P10`) | `40` | Town alley thugs and gangsters |
| **Besieged / Wartime Civilians** (`P11`) | `40` | Worried civilians during wartime or siege tension |
| **Night Patrol** (`P12`) | `40` | Nighttime town watch patrols |
| **Royal / Great Noble Entourage** (`P13`) | `30` | Bystander awe when kings or great lords are nearby |
| **Market Hawkers** (`P14`) | `40` | Merchants and street vendors in town markets |
| **Faction-Locked Town Chatter** (`P15`) | `160` | York, Lancaster, Scotland, Isles, and Welsh towns (never mixed) |
| **Gate Guards & Peaceful Prison Guards** (`P16`) | `60` | Town gate posts and calm dungeon guards |
| **Docks & Waterfront** (`P17`) | `50` | Sailors and workers near docks and harbors |
| **Prisoners (Commoners & Nobles)** (`P18`) | `45` | Imprisoned commoners and nobles inside dungeons |
| **Notables** (`P19`: shopkeepers/headmen/preachers) | `60` | Town shopkeepers, village headmen, and preachers |

### 2–4 Person Group Conversations (`Wave T + Wave T2` — `500` Groups / `1,353` Lines)
Conversations automatically match nearby NPCs within `4.5m` by **gender, age, occupation, and faction**, playing turn-by-turn using each clip's measured duration (with stationary-only gaze tracking).

| Batch / Scenario | Groups | Lines | When It Plays |
|---|---:|---:|---|
| **Town Civilians** (`T1`) | `60` | `160` | Town streets and squares |
| **Village Small Talk** (`T2`) | `48` | `127` | Open villages |
| **Guards on Patrol** (`T3`) | `48` | `139` | Town guards standing together |
| **Tavern Banter** (`T4`) | `48` | `120` | Taverns (patrons & maids) |
| **Lord's Hall Society** (`T5`) | `48` | `127` | Keeps and lord's halls |
| **Faction-Locked Conversations** (`T6`) | `48` | `120` | York (`t6_yk`), Lancaster (`t6_ln`), and Scotland (`t6_sc`) towns |
| **Tavern Maid Gossip** (`T7`) | `32` | `90` | Taverns (all-female tavern maid groups) |
| **Gate Checks & Caravans** (`T8`) | `36` | `100` | Towns (guards questioning traders/civilians) |
| **Market Haggling** (`T9`) | `36` | `100` | Towns (shopkeepers & customers bargaining) |
| **Dungeon Prisoner Chatter** (`T10`) | `30` | `80` | Dungeons and prison scenes (prisoners & guards) |
| **Hall Political Sparring** (`T11`) | `36` | `100` | Lord's halls (nobles debating York vs. Lancaster) |
| **Dockhand Crew Chatter** (`T12`) | `30` | `90` | Waterfronts and town scenes |

### Naval Battles, Foreign Mercenaries & Regional Flavor (`Wave N / M / C5–C6` — `550` Lines)
| Category | Lines | When It Plays |
|---|---:|---|
| **Naval: Sailing, Oars & Wind** (`N1`) | `40` | *War Sails* / sea battle scenes |
| **Naval: Boarding Attack & Defense** (`N2`) | `60` | Sea battles (boarding calls and repelling boarders) |
| **Naval: Hull Damage, Ramming & Man Overboard** (`N3`) | `50` | Sea battles |
| **Naval: Sea Volleys & Capture** (`N4`) | `40` | Sea battles |
| **Mercs: French / Routiers** (`M1`) | `50` | Routier, French, and Burgundian mercenary troops |
| **Mercs: Swiss** (`M2`) | `45` | `dadg_swiss_*` mercenary troops |
| **Mercs: Hanseatic** (`M3`) | `25` | `hanse_*` mercenary troops |
| **Mercs: Anglo-Irish** (`M3`) | `20` | `dadg_hiberno_*` / Irish mercenary troops |
| **Wars of the Roses Rumors** (`C5`) | `120` | Mixed flavor calls referencing Edward, Henry, Warwick, Towton |
| **Regional English Flavor** (`C6`) | `100` | Northern, Cornish, Kentish, and Welsh March accents |

### Named Companions
| Category | Lines | When It Plays |
|---|---:|---|
| **Ellie Williams** *(bundled in `EllieWilliams`)* | `111` | Independent hero chatter when the optional `EllieWilliams` mod is installed |
| **Elizabeth of York** | `102` | Independent hero chatter in battle, orders, warnings, keeps, and Party-screen talks |

**Total: `3,182` 3D entries bundled in `BattlefieldVoices`** (+ `109` 2D Elizabeth clips) and **`111` optional Ellie 3D entries** (+ `120` 2D Ellie clips) housed in the `EllieWilliams` module — all verified (`0` missing / `0` empty).

## Requirements & Compatibility

### Required
- *Mount & Blade II: Bannerlord* **v1.5.7** (`Native`, `SandBoxCore`, `Sandbox`)
- **Dell'arte della Guerra** (*War of the Roses* mod) — required because faction voices, Great Houses, and crown triggers (**Edward IV**, **Henry VI**, and **Elizabeth of York**) are built specifically for it.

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

**BattlefieldVoices** 是为《骑马与砍杀2：霸主》（适配 *War of the Roses* / *Dell'arte della Guerra* 玫瑰战争时代）制作的战场与市井语音 Mod，本仓库内置 **7,610 条定制 3D 语音**（另含已迁入 `EllieWilliams` 的 **111 条可选 Ellie 3D 语音** 与 **229 个 2D 同伴对话音频**），并配有随距离缩放的头顶悬浮字幕、**500 组** 2–4 人群像对话与完整的 MCMv5 自定义菜单。

> **最新更新（Wave N + Wave M + Wave T2 + Wave C5/C6 — 本仓库内置 7,610 条 3D 语音）**：
> - **Wave N（`+190` 条海战 / 航海语音）**：操船/风向/划桨、接舷攻防、撞角/船体破损/落水警报、海上齐射与夺船胜利。
> - **Wave M（`+140` 条外籍雇佣兵语音）**：**法兰西 / Routier**（`m1_fr_`）、**瑞士**（`m2_sw_`）、**汉萨**（`m3_hn_`）与 **盎格鲁-爱尔兰**（`m3_ir_`）口音英语及偶发母语战吼。
> - **Wave T2（`+560` 条 / 新增 `200` 组群聊，现共 `500` 组）**：酒馆女侍八卦（`batchT7`）、城门盘查（`batchT8`）、市集砍价（`batchT9`）、地牢囚犯互聊（`batchT10`）、领主大厅政治交锋（`batchT11`）与码头水手群聊（`batchT12`）。
> - **Wave C5/C6（`+220` 条传闻与地区方言）**：玫瑰战争民间传闻（`c5_rum_`）与英伦地区风味口音（`c6_reg_`）。
> - **音频调度升级**：双层独立并发槽位（贴身 `<= 15m` 专属槽 + 随战场规模动态扩展的中距池）、柔和主角避让、音画严格同步、原版嚎叫动态避让（`VanillaVoicePatch`），并修复友军/敌军抽签公平性（随机遍历起点 + 编队洗牌）。

### 主要功能

- **7,610 条内置 3D 语音（+ `EllieWilliams` 独立 111 条）+ 229 个 2D 同伴语音**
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

### 语音分类、数量与触发机制（基础表 `3,293` 条 + 上方 Wave D/P/T 新增 `3,318` 条）

全部字幕均已包含在仓库 [`Source/VoiceSubtitles.cs`](Source/VoiceSubtitles.cs) 中（共 **`3,241`** 个独立字幕键；其余 `52` 条为 `_helm` 头盔闷响变体，自动复用基础台词字幕）。

#### 王国、派系与敌对嘲讽
| 分类 | 条数 | 触发时机 |
|---|---:|---|
| **约克家族（House of York）正面池** | `150` | 说话者属于约克家族 |
| **兰开斯特家族（House of Lancaster）正面池** | `150` | 说话者属于兰开斯特家族 |
| **苏格兰（Crown of Scotland）正面池** | `85` | 说话者属于苏格兰王国 |
| **群岛领主（Lordship of the Isles）正面池** | `82` | 说话者属于群岛领主 |
| **威尔士长弓手** | `68` | 威尔士射手与士兵 |
| **雇佣兵 / Routiers** | `68` | 雇佣兵、Routiers、法国及勃艮第雇佣军 |
| **流寇 / 山贼** | `50` | 盗贼、劫匪、流寇 |
| **Anti-Faction 通用嘲讽** | `480` | 对阵敌方王国或派系时随机喊出 |

#### 大贵族家族
| 分类 | 条数 | 触发时机 |
|---|---:|---|
| **大贵族家族正面战吼**（13 个核心家族） | `245` | 说话者隶属于主要贵族家族时喊出（Neville/Warwick、Percy、Stanley、Clifford、Beaufort、Tudor、Howard、Woodville、de Vere、Stewart、Douglas、Campbell、MacDonald/Isles） |
| **Anti-Great Houses 家族嘲讽** | `175` | 对阵特定敌方贵族家族时喊出（例如 *"Which king today, Stanley?"*） |

#### 国王与大贵族亲征（`15m` 近距）
| 分类 | 条数 | 触发时机 |
|---|---:|---|
| **国王亲征：Edward IV 己方** | `20` | 距离爱德华四世 15 米内的己方士兵 |
| **国王亲征：Anti-Edward IV** | `15` | 距离爱德华四世 15 米内的敌方士兵（不称其为 King） |
| **国王亲征：Henry VI 己方** | `20` | 距离亨利六世 15 米内的己方士兵 |
| **国王亲征：Anti-Henry VI** | `15` | 距离亨利六世 15 米内的敌方士兵（不称其为 King） |
| **大贵族亲征：己方** | `15` | 距离高阶大贵族 15 米内的己方士兵 |
| **大贵族亲征：敌方** | `15` | 距离高阶大贵族 15 米内的敌方士兵 |

#### 兵种与角色
| 分类 | 条数 | 触发时机 |
|---|---:|---|
| **骑兵** | `141` | 骑乘单位在战斗波次、散兵发言或按 `V` 键时喊出 |
| **长弓 / 射手 / 齐射** | `120` | 齐射指令、远程交战、装填与架设木桩时 |
| **兵种战术互呼** | `80` | 步兵呼喊弓手、弓手提醒步兵、骑兵呼喊步兵 |

#### 兵阶与战场状态
| 分类 | 条数 | 触发时机 |
|---|---:|---|
| **低阶征召兵（Tier 1–2）** | `100` | 新兵与征召兵（接战前权重更高） |
| **精锐骑士 / 老兵（Tier 5–6）** | `100` | 高阶骑士与老兵（接战前权重更高） |
| **残血** | `50` | 士兵生命值降至 35% 及以下时 |
| **逆风 / 死战** | `50` | 己方存活人数低于敌方 60% 时 |

#### 阵型、指令与攻城
| 分类 | 条数 | 触发时机 |
|---|---:|---|
| **阵型 / 坚守** | `116` | 坚守、盾墙、方阵、楔形指令及防御阶段 |
| **步兵冲锋 / 合唱** | `18` | 冲锋指令与近战推进 |
| **推进** | `25` | 推进指令与行军波次 |
| **撤退 / 后撤** | `12` | 后撤与撤退指令 |
| **跟随** | `10` | 跟随指令 |
| **命令应答** | `32` | 玩家下达阵型指令时 |
| **军旗集结** | `30` | 战前、阵型重整与按 `V` 键呐喊 |
| **攻城攻方** | `102` | 攻城战中，进攻方士兵 |
| **攻城守方** | `70` | 攻城战中，防守方士兵 |

#### 天气与昼夜
| 分类 | 条数 | 触发时机 |
|---|---:|---|
| **天气：雨天 / 泥泞** | `40` | 雨天或秋季战斗（仅行军 / 接战前触发） |
| **天气：严寒 / 冬季 / 雪地** | `30` | 冬季或雪地战斗（仅行军 / 接战前触发） |
| **天气：夜战** | `30` | 夜间战斗（仅行军 / 接战前触发） |

#### 通用战斗语音与战后
| 分类 | 条数 | 触发时机 |
|---|---:|---|
| **通用战吼** | `118` | 通用战斗波次、环境散兵发言与按 `V` 键呐喊 |
| **战前** | `13` | 阵型部署完毕后 |
| **警告（侧翼/箭雨/骑兵）** | `19` | 战斗波次与敌方威胁预警 |
| **击杀短评** | `12` | 士兵击杀敌人后 |
| **溃逃 / 惊恐** | `20` | 敌军大量溃逃时 |
| **胜利** | `23` | 战斗胜利后播放（替代冲锋与预警喊话） |
| **战后打扫战场** | `40` | 战斗胜利后与胜利呼喊混播 |
| **其他（原始基础 / 头盔变体）** | `26` | 早期基础语音与头盔闷响变体 |

#### 平民、和平场景、潜行、地牢与竞技场（`Wave P` — `1,215` 条）
| 分类 | 条数 | 触发时机 |
|---|---:|---|
| **城镇平民**（`P1`，性别 + 年龄） | `80` | 城镇街道（区分青年/中老年男女；`< 16` 岁静音） |
| **城镇与和平守卫**（`P2`） | `60` | 和平城镇/村庄值勤守卫 |
| **村庄平民**（`P3`，性别 + 年龄） | `80` | 村庄场景（自动放宽至 `75m+` 拾音半径） |
| **酒馆男客与酒馆女侍**（`P4`，含互相调情） | `130` | 酒馆室内（酒客、女侍与调情互动） |
| **领主大厅贵族**（`P5`，性别 + 年龄） | `70` | 领主大厅与主堡内部 |
| **劫狱与地牢警报**（`P6`） | `60` | 劫狱任务中的狱卒、警报与被囚领主 |
| **潜入敌城**（`P7`） | `60` | 潜入状态下的怀疑与警戒守卫 |
| **竞技场与锦标赛**（`P8`） | `60` | 锦标赛及竞技场自由练习战（选手 + 观众席） |
| **强盗营地夜袭**（`P9`） | `50` | 藏身处巡逻与埋伏警报 |
| **小巷与帮派**（`P10`） | `40` | 城镇小巷帮派分子 |
| **围城 / 战时平民**（`P11`） | `40` | 战时紧张氛围下的平民 |
| **夜巡宵禁**（`P12`） | `40` | 夜间城镇巡逻守卫 |
| **国王 / 大贵族驾临**（`P13`） | `30` | 君主或大贵族出现在附近时路人的敬畏低语 |
| **市集叫卖**（`P14`） | `40` | 城镇市集摊贩与商贾 |
| **派系锁定城镇闲聊**（`P15`） | `160` | 严格按约克/兰开斯特/苏格兰/群岛/威尔士锁定（绝不串台） |
| **城门守卫与和平狱卒**（`P16`） | `60` | 城门哨位与和平状态下的地牢守卫 |
| **码头与港口**（`P17`） | `50` | 码头附近的水手与搬运工 |
| **囚犯（平民与贵族）**（`P18`） | `45` | 地牢内关押的平民与贵族囚犯 |
| **身份要人**（`P19`：店主/村长/教士） | `60` | 城镇店主、乡村村长与传教士 |

#### 2–4 人群像对话（`Wave T + Wave T2` — `500` 组 / `1,353` 条）
自动在 `4.5m` 内匹配**性别、年龄、职业与派系**完全吻合的 NPC，按每条音频实测时长精确接话，并仅对静止 NPC 开启对视、走动或结束时自动释放视线。

| 批次 / 场景 | 组数 | 条数 | 触发时机 |
|---|---:|---:|---|
| **城镇平民闲聊**（`T1`） | `60` | `160` | 城镇街道与广场 |
| **村庄日常对话**（`T2`） | `48` | `127` | 村庄开阔区域 |
| **守卫值勤互聊**（`T3`） | `48` | `139` | 城镇站岗/巡逻的守卫小组 |
| **酒馆群聊**（`T4`） | `48` | `120` | 酒馆内（酒客与女侍） |
| **领主大厅社交**（`T5`） | `48` | `127` | 主堡与领主大厅 |
| **派系锁定对话**（`T6`） | `48` | `120` | 约克（`t6_yk`）、兰开斯特（`t6_ln`）与苏格兰（`t6_sc`）聚落 |
| **酒馆女侍八卦**（`T7`） | `32` | `90` | 酒馆内（纯女侍 2–3 人组） |
| **城门盘查与商队**（`T8`） | `36` | `100` | 城镇（守卫盘查行商/平民） |
| **市集砍价斗嘴**（`T9`） | `36` | `100` | 城镇（店主与顾客讨价还价） |
| **地牢囚犯互聊**（`T10`） | `30` | `80` | 地牢与劫狱场景（囚犯与狱卒） |
| **领主大厅政治交锋**（`T11`） | `36` | `100` | 领主大厅（红白玫瑰站队与朝政议论） |
| **码头水手群聊**（`T12`） | `30` | `90` | 码头与城镇场景 |

#### 海战、外籍雇佣兵与地域传闻（`Wave N / M / C5–C6` — `550` 条）
| 分类 | 条数 | 触发时机 |
|---|---:|---|
| **海战：操船 / 划桨 / 风向**（`N1`） | `40` | *War Sails* / 海战场景 |
| **海战：接舷攻防**（`N2`） | `60` | 海战接舷与守舷 |
| **海战：撞角 / 船体破损 / 落水**（`N3`） | `50` | 海战场景 |
| **海战：海上齐射与夺船**（`N4`） | `40` | 海战场景 |
| **雇佣兵：法兰西 / Routiers**（`M1`） | `50` | Routier、法兰西与勃艮第雇佣军 |
| **雇佣兵：瑞士**（`M2`） | `45` | `dadg_swiss_*` 佣兵 |
| **雇佣兵：汉萨**（`M3`） | `25` | `hanse_*` 佣兵 |
| **雇佣兵：盎格鲁-爱尔兰**（`M3`） | `20` | `dadg_hiberno_*` / 爱尔兰佣兵 |
| **玫瑰战争民间传闻**（`C5`） | `120` | 提及爱德华、亨利、沃里克、图顿等的风味语音 |
| **英伦地区方言风味**（`C6`） | `100` | 北方、康沃尔、肯特与威尔士边境口音 |

#### 具名同伴
| 分类 | 条数 | 触发时机 |
|---|---:|---|
| **Ellie Williams** *(随 `EllieWilliams` 独立携带)* | `111` | 安装可选 `EllieWilliams` Mod 后自动启用的独立同伴语音 |
| **Elizabeth of York** | `102` | 独立的战斗发言、命令响应、预警、城堡闲聊与部队界面对话 |

**总计：`BattlefieldVoices` 内置 `3,182` 条 3D 音效**（另含 `109` 个 2D Elizabeth 音频），外加 **`EllieWilliams` 独立携带的 `111` 条 3D + `120` 个 2D Ellie 音频** — 全部校验通过（`0` 缺失 / `0` 空文件）。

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
