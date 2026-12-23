# Ultimate Pixel Fighter 2.1D — 实现解析与维护手册

> 适用版本：公开仓库 `1294201870/pixelfight` 的 `main`（含 2022 移植修复、玩家直接剑气 U/O、MIT 文档）。  
> 引擎：Unity 2022.3.62f3，Built-in Render Pipeline；旧 Input Manager + `CrossPlatformInputManager`；旧版 UGUI `UnityEngine.UI.Text`。  
> 说明：原游戏由 `fenglee` 制作（主菜单原文 “just another game by fenglee”）。本工程是从旧构建恢复的非官方移植版。代码是反编译产物，很多命名有拼写错误（`CharacerAI`、`CtrNoString`、`FlipToInputDierction`、`isEverybodyEnvolved`、`gdgd` 等）；**本文沿用实际名字**，修改时不要擅自重命名造成序列化引用断裂。

本文依据当前脚本、`Main.unity`/`Single Level1.unity`、Prefab、Animator Controller、InputManager 与已保存的 Play 运行记录编写，目的是让后来者不用重新逆向就能知道“输入 → 状态 → 命中 → 数值 → 表现”的每一层在哪里改。

---

## 1. 一页总览

```mermaid
flowchart LR
    M["Main.unity\nMainMenu"] -->|"Survive / VS"| S["Single Level1.unity\nGameManager"]
    S -->|"Resources.Load(pixel_single)\nInstantiate"| C["Character + Rigidbody\nCharacerAI + Animator"]
    C -->|"Update 读键\n设 Animator 参数"| A["C1_Controller\n动画状态与事件"]
    A -->|"AnimationEvent\nSpriteFrameEventReceiver"| H["Character.AttackHitTest"]
    H -->|"索引 >= 0：BoxData 重叠"| D["Character.hit\n扣血 / 格挡 / 受击"]
    H -->|"索引 -1"| W["WaveAttack\n投射物"]
    W -->|"距离 < 2：同套 hit"| D
    H -->|"Resources.Load"| F["Flare / JustBlock\nPixelBlood / 残影"]
    W -->|"digAHole"| T["TMP GROUND\nMesh + MeshCollider"]
    C -->|"Start / 死亡"| F
    D -->|"Die / checkIfWin"| G["GameManager\n波次 / 回合 / 结果"]
    G -->|"spawn*"| C
    C -->|"RenewPlayerInfo / 更新位置"| K["FollowThesePlayers\n Main Camera"]
    D -->|"hp / hurtHp"| U["LifeBar + HUD Text"]
```

关键事实先列在这里：

1. **角色不是用 Unity `CharacterController` 或物理触发器命中**。全角色共用同一套数据：`Character`（手写状态/判定/地形） + 一个 `Rigidbody` + 一个 `C1_Controller` Animator。攻击/受击判定是自写 `BoxData.hitTest`，只做轴对齐包围盒相交；投射物用 3D 距离；地面探测才用 `Physics.OverlapSphere`。
2. **动画事件是战斗的节拍器**。动画 clip 中的 `AttackHitTest(index)`、`AttackMove(speed)`、`jumpByVal(speed)`、`AttackRecoverEnd()` 等事件，经 `SpriteFrameEventReceiver` 转发到根节点 `Character`。动画不是纯表现，改帧率/事件时间就改了攻击帧、位移和硬直。
3. **AI 和玩家用同一套 `Character` 与招数**。AI 的调度在 `CharacerAI.Update`，玩家调度在 `Character.Update` 的 `isControllable` 分支。AI 只是每帧按概率设置 `attack(N)` / 防御 / 随机走位。
4. **连招是 Animator 状态机 + 少量 C# 标志**。输入从不算“搓招指令”，只记录“下一招是否预输入”，在动画事件给出的窗口统一消费。
5. **地形破坏是直接改运行时 Mesh 顶点**。`GameManager.grounds[0]` 指向 `TMP GROUND`；`digAHole()` 把半径内的顶点推到球面上，再重绑 `MeshCollider.sharedMesh`。不是碎块物理、不是 Voxel。
6. **特效以旧粒子 Prefab 和“定格残影 Sprite”两类为主**。剑气是真实 Prefab（脚本 + MeshRenderer + AudioSource），不是粒子；残影是每帧采样当前角色 Sprite 的 FadeEffect 对象。
7. **UISurvive 是无限递增波次；PVP 是计分重开回合**。比分/波次/结算由 `GameManager.Update` 直接改 UGUI Text。

---

## 2. 工程结构与启动顺序

| 路径 | 内容 |
|---|---|
| `Assets/Scene/Main.unity` | 主菜单、设置、帮助、三按钮 |
| `Assets/Scene/Single Level1.unity` | 唯一战斗场景（Survive 与 Local PVP 共用） |
| `Assets/Scripts/Assembly-CSharp/` | 18 个游戏源文件；实际游戏代码大多在这 |
| `Assets/Resources/` | 运行时 `Resources.Load` 用的 1 个角色 Prefab + `wave` + 9 个特效 Prefab |
| `Assets/AnimationClip/`、`AnimatorController/` | 原角色动作（多数 c1-* / C1*），主控制器 `C1_Controller.controller` |
| `Assets/Sprite/`、`Texture2D/`、`AudioClip/`、`Font/` | 原版美术/声音/字体（非 MIT 范围，见 `NOTICE.md`） |
| `Assets/Shader/`、`Material/` | 2022 重写的 10 个 shader 与材质（见 §8） |
| `ProjectSettings/InputManager.asset` | P1/P2 轴。改完在运行中的编辑器里必须重启/重载才生效 |
| `ProjectSettings/TagManager.asset` | 自定义 Layer：`Ground`=8、`CharcaterAABB`=9、`OnlyToGround`=10 |

### 2.1 帧/启动顺序（实际调用关系）

1. `MainMenu` 按钮 → `playSingle()` 或 `playVS()`，写 `MainMenu` / `GameManager` 静态变量 → `SceneManager.LoadScene("Single Level1")`。
2. 新场景 `GameManager.Awake()` 设 `instance` 并注册 `sceneLoaded`；`Start()` 先 `spawnPlayer(1)`，再由模式决定 `spawnEnemy(MainMenu.enemyNumber)` 或 `spawnPlayer(2)`。
3. `Instantiate(Resources.Load("pixel_single"), spawnPoint.position, identity)`。`Character.Start()` 初始化 HP、`BoxData` 表、`AttackData[14]`、随机 Sprite 色；`CharacerAI.Start()` 取同一 `Character` 引用。
4. `FixedUpdate` 负责地面探测/移动/重力；`Update` 负责读键、蓄力、受击/硬直/无敌帧、血条延迟和胜负；`LateUpdate` 只更新假影子。
5. Animator 更新状态 → 动画事件经 `SpriteFrameEventReceiver` 调回 `Character` → 可能扣血、生成特效、改地形、镜头震动。
6. `GameManager.Update` 读取 `bwin/blose` 做结算，创建下一波或重开 PVP 回合；`FollowThesePlayers.Update` 控制相机；`LifeBar.Update` 只显示，不改数值。

`Time.timeScale` 正常为 1。只有角斗终结镜头 `startRotate()` 的约 0.2 秒会临时改慢时间；`GameManager.OnSceneLoaded` 会恢复为 1。重开场景 `R` 也会先还原 1。

---

## 3. 场景 / 对象层级

以下树按当前已保存 YAML 解析，并用运行诊断补充“运行时才出现的对象”。

### 3.1 `Main.unity`

```text
Main
├─ Main Camera         Camera(正交投影菜单相机) + AudioListener
├─ EventSystem         StandaloneInputModule + TouchInputModule
└─ Canvas              ScreenSpaceOverlay；CanvasScaler 为 ConstantPixelSize
   └─ Panel            背景 Image("Background") + AudioSource
      ├─ Image         sprite = TITLE        标题图
      ├─ Image (1)     sprite = CREDITS      作者/版本装饰图
      ├─ Image (2)     sprite = i want to fight
      ├─ Text          "Ultimate Pixel Fighter 2.1D"
      ├─ Text (1)      "just another game by fenglee"
      ├─ Text (2)      "V1.62"
      ├─ Text (4)      "small"；Text (5) "^"；Text (6) "LAN Version willl never come!"（原文拼写）
      ├─ Text (10)     "SURVIVE MODE!"
      ├─ ButtonStart           "Survive" → MainMenu.playSingle
      ├─ ButtonStart (1)       "VS"      → MainMenu.playVS
      ├─ Button quit           "QUIT"    → MainMenu.Quit → Application.Quit
      ├─ Toggle                无文字标签，子 Image(3) 用 sprite "fight"；默认关闭 → MainMenu.gdgd → isEverybodyEnvolved
      ├─ Toggle (1)            文本 "Ground Destoryer"；默认开 → MainMenu.gd → GameManager.GroundDestroyer
      ├─ Toggle (2)            文本 "BLOOD COLOR"（红色）；默认关 → MainMenu.bc → GameManager.BloodColor
      ├─ InputField            默认文本 "1"；→ MainMenu.enemyNumberIF（整数输入）→ int.Parse 成敌人数
      └─ Text (8)              P1 操作帮助（2022 移植时已从过期 Attack1/Attack2 修正为 J/I 等）
```

字段到控件是场景序列化引用，不是按名字查找：`gdgd=Toggle`、`gd=Toggle (1)`、`bc=Toggle (2)`、`enemyNumberIF=InputField`。三颗按钮的 `OnClick` 持久化目标均为场景中的 `MainMenu` 组件（脚本 GUID `240c3dc2…`）。UI 字体主要是 `Nokian`，输入框占位符用 `Pixlpowr`。

**模式切换规则（`MainMenu.cs`）**

| 入口 | 读取的设置 | 写入的静态变量 |
|---|---|---|
| Survive | `gdgd.isOn`、`int.Parse(enemyNumberIF.text)`、`gd.isOn`、`bc.isOn` | `isEverybodyEnvolved`、`enemyNumber`、`GameMode.Survive`、`GroundDestroyer`、`BloodColor` |
| VS | 只读 `gd.isOn` | `GameMode.LocalPVP`、`GroundDestroyer`（不重置另外三个静态变量） |

因此 PVP 会忽略敌人数、Everybody、BloodColor；且若曾进过开启 BloodColor 的 Survive，再回菜单打 VS，`BloodColor` 会保留旧值（旧代码遗留的静态状态泄漏，新维护者应注意）。

### 3.2 `Single Level1.unity`

```text
Single Level1
├─ Main Camera             Camera(fov 64, near .3, far 100, SolidColor 暗红) + AudioListener + FollowThesePlayers(tmp 指向子 Transform)
├─ EventSystem
├─ GameManager             text/resultText/lifeBarHero/lifeBarEnemy/grounds[0]=TMP GROUND
├─ SpawnGroup              10 个空 GameObject，带 Spawn 标签，作为随机出生点
├─ SUN                      Light + SunMovement；子 SunDirection 作为影子投射方向参照
├─ SUN2(active=false)       休眠的 Light + SunMovement
├─ DustStorm               ParticleSystem + ParticleSystemRenderer 环境尘雾
├─ TMP GROUND              MeshFilter + MeshRenderer(Material.mat) + MeshCollider；实际可破坏地形
├─ Cube                    活跃的透明暗红远景/底层平面(New Material.mat)
├─ TMP_CAMERA              空 Transform
├─ Canvas                  ScreenSpaceOverlay；HUD/说明/结果
└─ 非激活的原型/遗留对象：hero、pixel_single、pixel_single 2、多个 Cube/Cube 1、GROUND 子树等
```

**运行时会新增**：`pixel_single(Clone)`（P2 或 AI）、`hero` 克隆（P1 被改名成 `hero`；场景里原 `hero` 模板 inactive 所以 `Find("hero")` 命中活动克隆）、`wave(Clone)`、`Flare(Clone)`、`Flare 1(Clone)`、`JustBLock(Clone)`、`PixelBlood(Clone)`、`PixelBloodA(Clone)`、`GhostingEffectA(Clone)`、`GhostingEffectRED(Clone)`、`Boom(Clone)`、`Boom1(Clone)`。它们直接实例化到场景根，不挂回 Canvas/Prefab 模板。

> 注意：名字 `TMP GROUND` 与 `TMP_CAMERA` 中的 TMP 不是 TextMeshPro；这里只是作者命名。HUD 用的是旧 `UnityEngine.UI.Text`。

### 3.3 战斗 Canvas（HUD）

```text
Canvas [ScreenSpaceOverlay, CanvasScaler, GraphicRaycaster；运行时 rect 2560×1440]
├─ Text            右上/顶部信息：GameManager.text；PVP 显示 "Player1 x : Player2 y"，Survive 显示 "Wave:n" 与倒计时
├─ resultTxt       中央大号结算文字（Nokian，初始 size 100，触发胜负时 GameManager 设 400 后每帧缩小到 130）
├─ Latency Text    空文本；旧联网延迟显示残留，当前未使用
├─ LifeBar         P1（hero）血条：life / lifeY / lifeR 三层 Image
├─ LifeBarEnemy    P2 或当前敌人血条：life / lifeY / lifeR
├─ Uwin / Ulose     "you win"/"you lose" 图片，当前代码没有启用它们，留下但非活跃
└─ Text (1)         局内按键说明；当前 active=false，无脚本把它打开；仅人工启用或用其他 UI 代码才显示
```

- `LifeBar.target` 为空时三个 Image 都 disabled；不为空时每帧写 `rectTransform.sizeDelta.x`。实例字段：`lifeBar` 提供满宽基底，`lifeBarY` 显示当前 `hp/maxHP`，`lifeBarR` 显示 `hurtHp/maxHP`。
- `Character` 维护 `hurtHp`：`IsHit/JustHit` 时 `redPause=1`，暂停红色延迟条追血；pause 过后 `hurtHp += (hp-hurtHp)*5*dt`，所以是“先扣黄，再缓降红”的经典拖尾条，并非 SmoothDamp。
- `setPlayerNo(1)` 把 `LifeBar.target` 指给自己、头标黄；`no==2` 把 `LifeBarEnemy.target` 指给自己、头标蓝。Survive 的 hero 在 `Character.Start` 里连 `lifeBarHero`；AI 敌人第一次受击时才把目标切到自己。PVP 两个玩家分别占用两条固定血条。
- `GameManager.text` 在 Survive 每秒重写 `Wave:n`，`bwin` 加 `Next wave coming in …s`，`blose` 加 `Press R to restart.`；PVP 写累计比分和新回合倒计时。胜负字色取 `Character.getColor()`（随机 Sprite 颜色），用 Unity Rich Text 拼接 `<color=#` + `getColor().ToString()` + `C8>`；未改这段遗留格式，实际颜色还取决于 Unity 2022 的 `Color.ToString()` 输出。
- `Uwin/Ulose/Latency Text` 是遗留 UI，不应误认为结算实际由图片完成——实际是 `resultText` 文本。

---

## 4. `pixel_single.prefab`：角色数据与物理层

运行时所有角色（hero/P2/AI）都是同一个 Prefab 实例。根 `pixel_single` tag=`Player`，layer `0 Default`；其子对象：

| 对象 | 组件 / 参数 | 作用 |
|---|---|---|
| 根 `pixel_single` | `Rigidbody`：mass 1、drag 0、useGravity **false**、constraints 112（冻结全部 Rotation X/Y/Z）、CollisionDetection ContinuousDynamic；`Character`、`CharacerAI` | 手写 2.5D 物理载体 + 两个行为脚本 |
| `AABB` | `CapsuleCollider` layer 9 `CharcaterAABB`，radius .4 height 1.6 center (0,.8,0)，非 Trigger；`Character.AABB` | 角色实际物理碰撞体（供 CheckSphere/地面/彼此）；特定反击技期间会被 `disableAABB()` 关闭 |
| `Ground` | 子 `BoxCollider` 小型探测体，layer 0 | 原运动模板遗留碰撞；`FOOT` 才是脚本用的地面探针 |
| `FOOT` | 空子 Transform，localPosition (0,.4,0) | `Physics.OverlapSphere(FOOT.position, .42, m_WhatIsGround)` 的地面检测原点；mask=256 即 layer 8 `Ground` |
| `Sprite` | `SpriteRenderer` + `Animator` + `SpriteFrameEventReceiver`；localScale 10 | 主像素画面。Animator 用 PPtrCurve 改 `sprite.sprite`；事件脚本的 `myCharacter` 指回根 Character |
| `Sprite2` | `SpriteRenderer` localScale 10；`Character.Update` 每帧 `sprite2.sprite = sprite.sprite` | 同帧复制的加法发光叠层，材质 `Sprite_LF`（见 §8）；代码没有单独改它的颜色做受击闪色 |
| `Mark` | `SpriteRenderer`，位于 y≈1.515，scale 5；`SelfMark` | 头顶 P1 黄 / P2 蓝三角标记；AI 在 Start 销毁 |
| `shadow` | `SpriteRenderer` scale≈4.5；`Character.shadow` | 假影子，每帧/动作事件 `drawShadow()` 投到光照方向 |
| `AttackBox1..3` | 仅 Transform + MeshRenderer（作者在编辑器可视化），尺寸见下 | 攻击判定模板。`Start` 用 `BoxData.init` 拷贝其 lossyScale/localPosition.x/y 后 **Destroy 这三个 GameObject**，运行时只有纯数据，不参与渲染/物理 |
| `HitBox1..2` | 同上，实际受击体积 | 被打者的 hurtbox 数据，Start 后同样销毁显示对象；`getHitBox()` 视情况返回1或2 |
| `Audio Source`, `Audio Source (1)`, `AudioFoot`, `AudioJump` | 四个 `AudioSource`，由 `soundSlash / soundSlash1 / soundFootstep / soundJump` 引用 | 挥砍、另一个挥砍、脚步、起跳。`SpriteFrameEventReceiver` 的动画事件调 Play |

`BoxData.init` 取的是 `lossyScale.x/y/z` 与 `localPosition.x/y`，所以父级像素缩放（Sprite10）之外的根scale翻转会影响 x。判定是父根世界位置为中心的盒：

- x 区间：`parent.x ± x/2 + (m_FacingRight ? forwardOffset : -forwardOffset)`
- y：`parent.y + heightOffset`（底）到 `parent.y+y+heightOffset`（顶）
- z：`parent.z ± z/2`（伪3D 景深；两只角色 z 差太多就打不到）
- `hitTest` 对 x/y/z 三轴区间都重叠才 true，不是 Unity Physics 射线/触发器。

| 模板 | localPosition (x,y,z) | lossyScale (x,y,z) ≈ | 用途 |
|---|---|---|---|
| AttackBox1 | (1.27, .72, 0) | (3.0289, 1.1909, 3.2160) | ground combo 默认、空中连段、counter 等多数 `attackBoxIndex=0` |
| AttackBox2 | (.412, -.022, 0) | (1.0989, .9299, .8) | KickAir（index9） |
| AttackBox3 | (.959, .771, 0) | (1.1520, 1.1301, 1.2021) | `AttackData[4]/[5]`（地面踢 B 两段） |
| HitBox1 | (0, .741, 0) | (1, 1.4758, .8) | 站立较高受击盒（`hitBox1`） |
| HitBox2 | (0, .4, 0) | (1.4, .8, .8) | 较矮/宽受击盒（`hitBox2`） |

`Character.hitBox` 属性按条件选 `hitBoxes[0/1]`（具体读代码约第129–153行），正常多选 high box；低姿/特定动作会用 hitBox2。`getHitMidPoint(other)` 用两个盒中心/朝向偏移的中点计算命中点，所以特效出现在两人之间而不是施法者身上。

**Ground 接触**：`FixedUpdate` 每物理帧把 `m_Grounded=false`，用 0.42 半径 OverlapSphere 找 layer8 Ground（并排除自身），找到就 grounded=true、`groundTime += Time.deltaTime`、`airSlashCount=0`；离地则清 groundTime 并记录最大下落速度 `ySpeedBeforeHitGround`、最大速度 `speedBeforeHitGround` 供落地砸坑判定。角色根名/HP 等与 Transform 原点：脚底约在根 y，受击盒中心在根+.4~1.5。

---

## 5. 输入系统

`CrossPlatformInputManager`（Standard Assets）从 `InputManager.asset` 读旧轴；键盘为 `type: 0 (KeyOrMouseButton)`。旧版 InputManager 没有新 Input System 的 Action Asset。`CtrNoString()`：`playerNo==1` 返回 `""`，否则返回 `"2"`，所以所有名字拼成 `Slash`/`Slash2` 等。

| 行为 | P1 轴名 / 键 | P2 轴名 / 键 |
|---|---|---|
| 水平 | `Horizontal`：d / a | `Horizontal2`：Right / Left |
| 垂直（实际是 xz 景深移动） | `Vertical`：w / s | `Vertical2`：Up / Down |
| Slash 普攻 | `Slash`：j | `Slash2`：m |
| Kick | `Kick`：i | `Kick2`：,（逗号） |
| Defense 防御 | `Defense`：space | `Defense2`：.（句点） |
| Jump | `Jump`：k | `Jump2`：/ |
| 直接剑气（本轮新增） | `Wave`：u | `Wave2`：o |
| Restart / Back to Main（仅一个全局轴） | `Reset`：r / `Quit`：escape | 同左（不分玩家） |

- 持续值用 `GetAxis`（`FixedUpdate` 中移动，经过重力/灵敏度平滑）；边沿用 `GetButtonDown`；`HorizontalRaw` 用于出生方向/空中冲刺判定。菜单和结算不暂停输入；`Reset/Quit` 在任何模式都先由 `GameManager.Update` 处理并 `Time.timeScale=1` 后切场景。
- **Wave/Wave2 是移植新增轴**，写在 `ProjectSettings/InputManager.asset` 末尾（positiveButton `u`/`o`，gravity/sensitivity 1000 的按钮轴）。Unity 运行中改该文件不会重新载入，必须停止 Play/重开编辑器，否则访问不存在的轴会抛 `ArgumentException: Input Button Wave2 is not setup`。
- 旧文档中的 “Attack1:J / Attack2:K” 是过时标签：K 是跳跃。主菜单帮助已更新为真实 `Slash:J / Kick:I / Jump:K / Sword Wave:U`，并修正 `R:Restart / ESC:Quit Game`。

### 5.1 `Character.Update` 的可控分支（按执行优先级）

只有 `isControllable==true` 且不在 `IsHit`/`recover`/死亡/硬直冻结时走到这里。攻击窗口条件都是 `!isStateTag("attack")`。

1. **防御姿态更新**：不在攻击中时按住 `Defense` → `BlockingTime += dt`；否则 `toNormalStance()` 写 `BlockingTime=0`。正在攻击时会强制归零。`BlockingTime` 同时是 Animator Float 参数和“防御姿态/完美格挡计时器”。
2. **旧长按 J 派生剑气**：只对 `isAttacking() && m_Grounded && GetButton("Slash") && ComboType != 5` 累加 `attackHold`；超过 **0.55s** 调 `attack(5)`，条件不满足即清零。它没有删掉，仍可在连段中长按 J 覆盖成剑气。按 `Kick` 不会加这个蓄力。
3. **直接剑气（新分支）**：`!isStateTag("attack") && GetButtonDown("Wave"+suffix)` 且 `m_Grounded && !animator.GetBool("IsJump")` → `attack(5)`。新分支在旧 Slash/Kick 分支之前，并改成 `else if`；不按住、不普攻，按一次即可。空中、攻击中/受击硬直中不触发。
4. **地面受防转攻**：若此刻 `isBlockStance && m_Grounded`，按 Slash 或 Kick 都 `attack(3)`（`SlashGround`，见连招表）。这是格挡姿态的取消反击。
5. **普通 Kick**：地面按 `Kick`（非防御姿态）→ `attack(1)`。Kick 优先于 Slash：若同一帧两者都 GetButtonDown，Kick 分支先走。
6. **空中借向冲刺斩**：离地且 `HorizontalRaw != 0` 且 SlashDown → `airSlashCount < 3` 才 `airSlashCount++` 并 `attack(3)`；超过3次该次输入无动作。落地由 OverlapSphere 清零计数。
7. **其余 Slash**：空中无水平方向，或地面普通 Slash → `attack(0)`。
8. **跳跃**：非攻击、地面、`IsJump==false`、JumpDown → `animator.SetBool("IsJump",true)` + `drawShadow()`；真正起跳速度和上升由 `c1-jumpStart` 动画事件 `jumpByVal(20)` 提供（`jumpByVal` 要求 grounded 或 `!isAvailable()`，即允许硬直中受身）。按住 Defense 时按 Jump 会被 Animator 引到 `Dodge`（先进入 BlockingTime>0 的 Idle/BlockWalk，再 `IsJump=true`）：所以**人类可用 防御+Jump 后撤闪避**；AI 直接调 `dodgeForAI()`。
9. **地面移动/奔跑**：读 smooth `GetAxis` 到 `IsRunning`（只要轴不为0）；实际位移在 FixedUpdate 的 `Move`。

`Character.attack(type)` 入口：若 `animator.GetBool("StartAttack")` 已经为真则忽略；若 `IsJump` 为真且 `groundTime>0`（刚从地面起跳的宽限）也忽略。通过后写 `ComboType=type`、`StartAttack=true`、`IsAttack=true`、`NextAttack=false`、`IsRunning=false`、`IsSliding=false`、`IsJump=false`、`toNormalStance()`、清 `nextAttack/reachNextAttackFrame`、`Rigidbody.velocity=0`、`attackSpeed=0`；可控角色再 `FlipToInputDierction()`（若此刻按着反方向轴）并更新影子。随后 Animator 的 AnyState 按 `ComboType`+`Ground` 选状态。

---

## 6. 角色状态机与动画

### 6.1 Animator 结构

- `pixel_single.prefab` 的 `Sprite` 子物体上 `Animator`：Controller=`C1_Controller.controller`，`ApplyRootMotion=false`（位移完全由脚本/事件控制），CullingMode AlwaysAnimate。另一个 `C1_Controller - c2.controller` 留在资源/场景原型里；运行时 `Resources.Load("pixel_single")` 的克隆用 `C1_Controller`。
- 单层 Base Layer，默认 `Idle`，39 个 State，76 条 Transition：大部分 `AnyState → attack/hit`，普通移动/恢复由状态内部 exitTime 条件驱动。过渡时长基本 0，因此状态切换是硬切。
- Animator 的 `PPtrCurve` 直接换根 `Sprite` 的 Sprite 序列帧；同时事件写在 `m_Events`，由 `Sprite` 上的 `SpriteFrameEventReceiver` 广播到 `Character`。被标记 `isDummy` 的测试模型很多事件会被忽略，但渲染/地面/受击冻结仍可工作。

**参数（18个）**：Float `VerticalSpeed`（Rigidbody.y速度）、`BlockingTime`（防御计时）、`WalkingBackward`（防御后退时蓄着滑步的 BlendTree 阈值）；Int `ComboType`；其余 Bool：`Ground, IsSliding, IsRunning, StartAttack, IsAttack, IsJump, IsHit, JustHit, IsHitLaunch, NextAttack, JustBlock, IsDead, recover, isCounterAttack`。这些名字必须与 C# 字符串一致，改 Animator 参数名要全局搜代码。

**Tag 分组**：`idle` 只有 Idle；`attack` 含所有 ComboA*/B*/C*/ComboAEnd/CounterAttack/JustBlock/Dodge/KickAir*/Slash/SlashGround/WaveAttack/recover；`hit` 含 Block、HitStunt(HitStuntAir/HitBlow*/HitRecoverGround)；`BlockWalk/Run/RunSlide/Jump/Rise/Fall/Land/DEAD` 无 tag。`isStateTag("attack")`/`"hit"` 决定无敌、硬直、输入门控，**新增攻击必须打 attack 标签**。

**Idle 的 BlendTree**：参数 `BlockingTime`，阈值0→`C1Idle.anim`，阈值1e-5→`c1-block_idle.anim`；因此防御姿态空闲只是把 BlockingTime 提起来即可切图。`BlockWalk` 是 `WalkingBackward` BlendTree（阈值0=正常 block_walk，0.5=block_walk 1，即后退动画），后者由 `Move` 在防御时按是否逆朝向写0/1。注意 `AnimatorState` 仍是即时切换，防御缓慢上升的只是计时值。

**关键状态-Hook 表**

| 状态名 | Clip | 类别 | 职责 |
|---|---|---|---|
| Idle | C1Idle / c1-block_idle | idle | 站立；根据 BlockingTime blend |
| Run/RunSlide | C1Run / C1slide | 移动 | 起步/急停滑步（`IsRunning`/`IsSliding`） |
| BlockWalk | block_walk | 移动 | 防御慢走（防反时 speed*0.3） |
| Jump/Rise/Fall/Land | c1-jumpStart/jumpRise/JumpFall/jumpLand | 空中 | Jump 在 .05 发 jumpByVal20；落地 JumpEnd |
| ComboA1–4 / ComboAEnd | C1combo1-1…1-4 / C1comboEnd | attack | 地面 Slash 四段+收招 |
| ComboB1/2/BEnd | c1-combo2-1/2 / -end | attack | 地面 Kick 两段+收招；第二段挑飞自己 |
| ComboC1–4 | c1-combo3_1/_2/_3/_4 | attack | 空中 Neutral Slash 连段 |
| SlashGround | c1-SlashAir_ 1 | attack | 防御中按攻击；前冲并关AABB |
| Slash | c1-SlashAir_ | attack | 空中方向+Slash 冲刺斩；限3次/滞空 |
| KickAir1/2/Jump/Land | c1-kickAir_ 1 / _2 / _3 / _ 等 | attack | 空中 Kick 下踏/反弹分支 |
| WaveAttack | C1combo5 | attack | 远程剑气动作 → AttackHitTest(-1) |
| CounterAttack | c1-CounterAttack | attack | 见 §7.4，反击秒杀 |
| JustBlock | c1-block_just | attack | 完美格挡派生，见 §7.4 |
| Dodge | c1-dodge_ | attack | 后撤步（无敌判定，见 hit） |
| recover | 反向/恢复动作动画(speed .6) | attack | 受身后跳恢复 |
| Block | c1-block_block | hit | 普通格挡姿态的受击动作 |
| HitStunt/HitStuntAir | c1-hit stunt / air | hit | 受击硬直起点（极短 clip，靠标志与过渡链） |
| HitBlowRise/Fall/Land | c1-hit_blow … | hit | 被挑飞、下落、落地弹起/倒地（Land clip 的 .383s 事件调用 CannotKnockDown 给2秒霸体，.95s 发 HitEnd） |
| HitRecoverGround | c1-hit_recoverground | hit | 地面受击恢复，.55发 HitEnd |
| DEAD | c1-dead | — | 死亡姿势；由 IsDead/IsHit 过渡 |

### 6.2 连招/派生表（重要）

“合法派生”的底层写法：`Character.Update` 在 `isStateTag("attack")` 时读 SlashDown **或** KickDown，任何一个都置 `nextAttack=true`；Animator 动画事件 `AttackToNextStart` 把 `reachNextAttackFrame=true`。当二者同时为真时：清两标志 → `animator.SetBool("NextAttack",true)` → `CleanHitObjects()` → 若可控 `FlipToInputDierction()`。Controller 仅用 `NextAttack==true/false` + `exitTime` 走如下分支。**不区分按的哪个键**，只区分你在不在当前动作的可预输入窗按键。

| 触发 | 调用 | Animator 路径与索引 | 说明/收招 |
|---|---|---|---|
| 地面 Slash（J/M） | `attack(0)` | AnyState→`ComboA1`(clip C1combo1-1，事件 hit index0 @.200s) → 若 NextAttack `A2`(C1combo1-2, idx1 @.133) → `A3`(idx2 @.100) → `A4`(idx3 @.100) → exitTime到 `ComboAEnd`；若不加练各段在 exitTime 也可去 End | A1/A2/A3 各在 .400/.300/.400 发 AttackToNextStart。A4无预输入门直接到 End。`AEnd` .233s 发 AttackRecoverEnd() 清攻击标志/命中列表/恢复AABB |
| 地面 Kick（I/,） | `attack(1)` | AnyState→`ComboB1`(c1-combo2-1，idx4 @.100，move+10/+5) → NextAttack→`ComboB2`(c1-combo2-2，idx5 @.100，move+30 → jumpByVal21 自跳) → `BEnd`；不加练 exitTime后 `BEnd` | B1 .250发AttackToNextStart；B2 .283 AttackRecoverEnd。是挑空起始，不带自然 long next? `NextAttack`由玩家/AI预输入 |
| 防御中地面 Slash 或 Kick | `attack(3)` | AnyState→`SlashGround`(c1-SlashAir_ 1，.25-.35 多次 AttackHitTest idx10；前移+50然后衰减) | .033 disableAABB/.033-.133减速，.467 enableAABB，.800 AttackRecoverEnd(5)。动作开头有“起跳/格挡取消”的位移，实际是防御反击专用地面冲斩 |
| 空中无方向 Slash | `attack(0)`（Ground=false） | AnyState→`ComboC1`(c1-combo3_1，.167 hit idx6 + jumpByVal15) →自动 `ComboC2`(c1-combo3_2，.233 jumpByVal-30) → `ComboC3`(c1-combo3_3，.050 hit idx7) → 仅当 Ground=true 才转 `ComboC4`(c1-combo3_4，.033 hit idx8) → `ComboAEnd` | C1→C2→C3主要靠 exitTime，没有 AttackToNextStart；C3→C4需已落地。C2向下砸的 -30 无法打中则仍到 C3（空中） |
| 空中水平方向 + Slash（每滞空最多3次） | `attack(3)`（Ground=false） | AnyState→`Slash`(c1-SlashAir_，.1-.15 hit idx10，.1-.25多次前冲/小幅 jumpByVal) | .0 disableAABB、.267 enableAABB、.433 AttackRecoverEnd(5)。`airSlashCount`在 FixedUpdate grounded 时清0；达到3后不再接受新的空中横斜 |
| 空中 Kick | `attack(1)`（Ground=false） | AnyState→`KickAir1`(c1-kickAir_ 1，.017 hit idx9，jumpByVal -30 下踏 + AttackMove25) → exit到 `KickAir2`(c1-kickAir_ 2) | `AttackHitTest`内若当帧 isState("KickAir2")则把ComboType置2；KickAir2→KickAirJump 条件 ComboType==2；`KickAirJump`(c1-kickAir_3)→Fall；KickAir2也可落地→KickAirLand→Idle。属于旧的空中Kick/幽浮跳取消链，部分条件依赖事件时序 |
| 长按 Slash>0.55s 或 直接 U/O，或 AI longRangeAttack | `attack(5)`（须 Ground=true 才进 WaveAttack） | AnyState→`WaveAttack`(C1combo5)：.033 move -10、.133 -5、.267 move -20 + 挥砍声、**.300 AttackHitTest(int -1)**、.367 -5、.433 0；exitTime .9 → ComboAEnd → Idle | 动作本身先向后蓄力后退， .300秒在角色面前 ±2生成 `wave`；**没有普通近战盒命中**。没有 AttackRecoverEnd 在该clip内，靠 ComboAEnd .233s 收尾清标志。实际远程伤害硬编码在 WaveAttack.cs，不是AttackData[5] |
| 防御反击或受击链等下派生 | `CounterAttack` | AnyState `isCounterAttack=true`→`CounterAttack`(c1-CounterAttack) idx13 在.033/.050/.067/.083/.100 五次，dmg200 | .0 disableAABB、.017 声、.033-.15前冲、.167 enableAABB、.583 AttackRecoverEnd。见 §7.4 |
| 完美格挡派生 | `JustBlock` | AnyState JustBlock→`JustBlock`(c1-block_just)：.000 JustBlockEnd、.017 move+10、.033 Clean、.067 hit idx11、.167 move0、.367/.400 RecoverEnd | idx11 dmg0/kb25/防御冲击（触发对方 JustBlock/防反逻辑），是招架后的0.4s反击动作 |

> 速查可概括为：地面 `Slash=AAA四段`，地面 `Kick=BB挑空`，空中 `无方向Slash=CCC落地D`，空中 `方向Slash=单发冲刺最多3次`，`防+攻击=地面冲斩`，`剑气=C`，`剑气的长按派生=任何地面攻击中按住Slash>0.55s`。原版没有方向输入搓招（如 ↓↘→）；所有“连招”都是上述状态机/预输入/姿态组合。

### 6.3 `AttackData[14]` 数值表

`Character.Start()` 里逐项硬编码初始化。字段：`knockBack`（水平击退速度）、`launchSpeed`（竖直速度，正上抛，负下砸）、`hitFreeze`（受击者顿帧秒）、`myHitFreeze`（攻击者自己顿帧秒）、`attackBoxIndex`（默认0；4/5=2；9=1）、`dmg`。顿帧默认.05。实际命中索引由动画事件传 int，下表“使用处”来自 clip 的 `AttackHitTest`：

| idx | dmg | kb | launch | hitFreeze / myFreeze | box | 实际使用处 |
|---:|---:|---:|---:|---|---|---|
| 0 | 18 | 30 | 0 | .06 / .06 | 0 | ComboA1 (C1combo1-1 .200) |
| 1 | 20 | 10 | 0 | .03 / .03 | 0 | ComboA2 (.133) |
| 2 | 10 | 3 | 12 | .05 / .05 | 0 | ComboA3 (.100) |
| 3 | 40 | 25 | 12 | .12 / .12 | 0 | ComboA4 (.100) |
| 4 | 10 | 10 | 0 | .10 / .10 | 2 | ComboB1 (.100) |
| 5 | 12 | 5 | 21 | .20 / .20 | 2 | ComboB2 (.100) |
| 6 | 10 | 0 | 0 | .15 / .15 | 0 | ComboC1 (.167) |
| 7 | 10 | 0 | 0 | 0 / 0 | 0 | ComboC3 (.050) |
| 8 | 30 | 20 | 15 | .12 / .12 | 0 | ComboC4 (.033) |
| 9 | 12 | 5 | 15 | .12 / .12 | 1 | KickAir1 (.017) |
| 10 | 10 | 5 | 14 | .05 / .05 | 0 | Slash/SlashGround 多帧（空中冲刺 & 地面防反冲斩） |
| 11 | 0 | 25 | 0 | .50 / .10 | 0 | JustBlock (.067)，dmg0的招架冲击 |
| 12 | 25 | 25 | 12 | .12 / .12 | 0 | 当前动画事件未发现调用，预留/遗留 |
| 13 | 200 | 0 | 0 | 1.00 / .05 | 0 | CounterAttack 五连帧，即死反击 |

**投射物不读此表**：`WaveAttack.AttackHitTest` 直接 `component.hit(15f, 12f, 25)`；所以调 `AttackData[5]` 的 dmg12/kb5/launch21 不会改变剑气，改剑气必须改 `WaveAttack.cs`。

---

## 7. 命中流程、格挡、反击与受击

### 7.1 近战 `Character.AttackHitTest(int index)`

由 `SpriteFrameEventReceiver` 在动画帧调用：

1. 先 `ghostingEffect(invisible ? red : normal)` 生成残影（不管该帧后来能否命中，甚至 `isDummy` 也先做）。
2. `isDummy`直接return；`index == -1`生成投射物后return（见 §8.1）。
3. `attackBox=attackBoxes[attacks[index].attackBoxIndex]`，`FindGameObjectsWithTag("Player")` 遍历所有活动角色（排除自己、无 Character 的）。
4. `attackBox.hitTest(component.hitBox)` false →跳过。`hitObjects` ArrayList 已含则跳过；否则加入（**同一次攻击每个目标只结算一次**；下一段/某些 clip 的 `CleanHitObjects` 事件才清）。
5. 没死且朝向相同 → `component.Flip()`（让两人相向，后续击退方向正确）。
6. 判定防守窗口（按顺序）：
   - 若目标不在 `Dodge`：调用 `component.isJustBlock()` 或 `component.isCounterAttack()`，任一为真 → **不计普通伤害**；改攻击者 `myHitFreeze=.6`、目标 `hitFreeze=.1`；在命中点生成 `JustBlock` 粒子。目标自己随后因 `JustBlock` 或 Animator bool `isCounterAttack` 进对应派生状态。
   - 否则普通 `component.hit(kb,ls,dmg)`。若之后 `component.isBlockStance && m_Grounded`（仍能站着防）→ 双方 freeze 各 **+0.05**、在两人间生成 `Flare 1`、并 `digAHole(target.pos + up*1.8, R2)` 砸地坑。否则生成普通 `Flare`。
7. 无论命中/被闪，攻击者 `hitFreeze(myHitFreeze)`；目标 `hitFreeze(num)`（两者相同分支写了两遍）。叫 `FollowThesePlayers.shake(6,dmg)` 和 `RandomZoomIn(.1*dmg)`，命中越痛抖动/推镜越强。
8. 若当前状态名为 `KickAir2`，把 `ComboType` 设2（见空中Kick链）。代码中网络同步调用已注释（`isMulti/isServer` 未启用，工程是纯离线）。

>`hitObjects` 是命中集合不是“持续碰撞列表”；即使目标在 `Dodge` 状态该次也已被加入，后续活动帧不会再对其重判。若想改多段，要动动画事件/`CleanHitObjects`或此集合语义。

### 7.2 `Character.hit(kb, ls, dmg)` 内部

1. `isDummy || invisible`直接返回（`invisible`在反击启动的.1s窗口为 true）。
2. 非可控且有血：把敌方 LifeBar.target 设成自己（Survive切换）。
3. **dmg==200 即反击处决**：`killedByCounterAttack=true`；`hp=0`；`hitFreezeTime=.2`（它直接写 timer，未走 hitFreeze 方法设置 flag？靠后续逻辑）；生成 `PixelBlood`、`PixelBloodA`（后者挂到受击者 transform）；`BloodColor==false`时两粒子 renderer.material.color 改成受击者 sprite.color；调用 `checkIfWin()` 并 return。不走普通击退/血量扣减。
4. 普通伤害进入格挡检查（详见§7.3）：若 `isBlockStance && m_Grounded` → 不扣血、`ls=0`、`currentBlock++`；否则生成血粒子、若 Animator IsDead 已true直接return、否则 `hp -= dmg`；若 `hp<=0`调用 `Die()`（后者再次置0并结束）。
5. 任何被接受的普通 hit 后：若 `isState("Dodge") || (isBlockStance && grounded)` 清 `kb=ls=0`（无敌闪避/格挡都不位移）。
6. `isHitFreeze=false; animator.speed=1`。若 `cannotKnockDown>0 && hp>0`（刚完美格挡或倒地起身给的2s霸体）→ 把 `knockBackSpeed/launchSpeed=0` 然后直接 return（吃掉击退与受击姿态，不过扣血已发生）。否则 `AttackRecoverEnd()`（清旧攻击态/受击集合）、记录 kb/ls，设 Animator `IsHit=true, JustHit=true, IsJump=false, recover=false`；再按 ls!=0 或离地决定 `IsHitLaunch` true/false。
7. 重力：`HitKnockBack()` 由动画帧调用，把 Rigidbody.velocity 设 x=`m_FacingRight ? -kb : +kb`（背向飞）、y=`ls`。受击硬直 `Update` 中若 !grounded 还会每帧覆盖水平速度为同方向击退值。空中可受身：`IsHit && !isDead && isControllable`时按Jump → `HitEnd(); animator.SetBool("recover",true); velocity=(m_FacingRight ? -5 : +5? 代码为(!facing ? +5 : -5)), y=5`（后跳脱身）；AI 仅在空中1%/帧概率受身。`recover`状态回 Idle 前需落地 `RecoverEnd`。

受击的动画路由（AnyState）：`JustHit && IsHit` 且在地面时：
- `BlockingTime>0` → `Block`（普通格挡吸收，不扣血不击退，0.5s 后 HitEnd回Idle）；
- `BlockingTime≈0`（未防或防崩） → `HitStunt`（无浮空）或 `HitStuntAir`（ls≠0/空中）；
- launch!=0 的硬直链到 `HitBlowRise→Fall→HitBlowLand/recover`（被击飞）；无 float 走地面 HitStunt→HitRecoverGround。
- 死亡直接 `DEAD`。`Die()`置 `IsDead/IsHit/JustHit=true`、清IsJump/recover、`checkIfWin()`，PVP销毁头标，最后 `isControllable=false`。

### 7.3 格挡系统（普通防、完美格挡、防崩）

| 机制 | 触发/条件 | 结果 |
|---|---|---|
| 举防 | 可控且非攻击时按住 Defense（Space / 句点）；`toBlockStance` 等价写 `BlockingTime=5`，持续按住在 Update 中持续 `+= dt` | `BlockingTime>0` 视为防姿；Idle blend 到防御待机；Run→BlockWalk（可防慢走，maxSpeed×0.3=6）；不能转身；`Move`在防姿不 Flip |
| 防姿取消普通攻击 | 地面防姿 + Slash 或 Kick | `attack(3)` → SlashGround冲斩（带前移、AABB暂时关闭等，见连招表） |
| 普通格挡 | 来袭普通 hit 时 `isBlockStance && m_Grounded`，且不是前0.1秒完美窗/不是拼招 | 不扣血、ls/kb清零、`currentBlock++`；受击者 Animator 走 Block（tag hit）不HitStunt；攻击者附带+0.05顿帧，生成 `Flare 1` 火星，`digAHole(target+up1.8,R2)`产生地坑。投射物命中举防也走 `hit`，所以同样挡住25伤害并可按此+0.05/砸坑；WaveAttack另有处理：其 `isJustBlock`分支不会调用hit |
| **Just Block / 完美格挡** | 被判定为 `isBlockStance && animator.GetFloat("BlockingTime") < 0.1`。由于BlockingTime从刚按住才开始累加，这就是**按下防御后的最初0.1秒内**（并且仍举防） | `isJustBlock()`返回 true，设 Animator `JustBlock=true`、`CannotKnockDown()`给 **2秒霸体**、`IsAttack=true`等；目标进入 `JustBlock` 动作。来袭者被冻结 **0.6s**、目标只0.1s，生成 JustBlock 特效粒子；不入普通伤害。`JustBlock` clip 自身带 .067s 的 AttackHitTest idx11（dmg0/kb25）推/弹对手，0.4s收招。对剑气：`WaveAttack` 检测到 `isJustBlock` 会生成 JustBlock 但不调用hit，不反伤。 |
| **拼招 / Counter Attack** | 防守者正好在 **地面 Slash 第一段 `C1combo1-1` 的前 0.1 秒**（`attackTimeElapsed<.1` 且当前 clip name 正好是C1combo1-1）；被攻击时 `isCounterAttack()` 命中判定 | `isCounterAttack()`设 `isCounterAttack=true`、`invisible=true`、返回 true。近战攻击者被反制：攻击者冻结.6、目标.1、生JustBlock、不受伤；目标 Animator AnyState→`CounterAttack`，动画0.033-0.1连发5次 dmg200，任一次即死。期间AABB关闭又开启、红残影。对剑气：`WaveAttack`若 `!counter && target.isCounterAttack()` → 生成JustBlock、把投射物绕Y转180°、上移.1、重置lifeTime=.3并`counter=true`（反弹，仅一次），随后它会按新的 right 反向飞并仍能打双方。 |
| 防崩（隐藏体积） | `currentBlock` 格挡次数计数器，`blockMax=3`；每次普通防住+1。5秒没有继续加值时 `blockLast` 走一圈使 currentBlock−1（regen）。下一次受击开头若 `currentBlock>3`：清零计数器并把 `BlockingTime=0` | 即**连续挡4次后，第5次被打会破防**（或靠计时自然衰减）。破防写 BlockingTime=0 后本次按未防御扣血、走 HitStunt。UI没有任何防崩槽提示，这是隐形机制。`hit`中连续两个`if(ls>0)`是在ls=0之后，属于反编译保留的死判断，实际只加1。 |
| 霸体 armor | `CannotKnockDown()` 设 `cannotKnockDown=2f`；调用处：JustBlock、HitBlowLand 的 .383s事件 | Update递減；>0时普通 hit 仍扣血，但 hit() 会在清攻击态/设受击标志前 return，所以不吃击退/受击动画（`kb=ls=0`）。 |
| Dodge 闪避 | AI `dodgeForAI()`（要求非hit且 Idle或BlockWalk）；人类在举防后按Jump的 Animator 跳转 | `dodge2()`→`toBlockStance`、`IsJump=true`、`IsAttack=true`，状态 Dodge(tag attack，c1-dodge_)。Dodge不是普攻，动画只后移(-8/-5)+脚步/跳跃声，无AttackHitTest；各种 hit检测当 `component.isState("Dodge")` 时跳过伤害（`hit`里不受击；但攻击方仍会见其 Dodge 而漏伤害）。 |

**设计一句话**：`BlockingTime` 一个 float 同时表达“举着盾吗”（>0）、刚举盾的0.1s完美窗、和Idle Blend；`currentBlock`是隐藏在C#里的累计格挡耐久；`cannotKnockDown`是统一霸体计时器；`invisible`只给拼招成功者配红残影。

### 7.4 挫败硬直（hitFreeze / 非全局顿帧）

- `hitFreeze(t)`：若当前没冻结且没死，`isHitFreeze=true`，记 timer，把 Animator.speed 设0，保存当前Rigidbody速度后置0。`FixedUpdate`在冻结时每物理帧 velocity=0；`Update`递减timer；`hitFreezeEnd`恢复 speed=1（若是 killedByCounterAttack则0.5慢速），若 Animator 状态当前不是 hit tag 则恢复保存的速度，否则仍由 `HitKnockBack` 等负责。`HitKnockBack()`在 hitFreeze结束时若正在hit tag会触发。
- 所以打中会有局部“停帧”而不是 Time.timeScale=0；施法者和受击者可以不同冻结时长（myHitFreeze/hitFreeze，格挡时双方+0.05，拼招时攻击者0.6/防守者0.1）。这是一击感、也是连段窗口的一部分。
- 额外 Time.timeScale慢动作只在 `FollowThesePlayers.startRotate` 终结旋转0.2秒，跟hitFreeze独立。

---

## 8. 远程剑气、地形破坏与特效

### 8.1 `wave.prefab` / `WaveAttack.cs`

Prefab：根 `wave` 带 `WaveAttack` 脚本、AudioSource；子 `LowPolySphere` 有 MeshRenderer（`ParticleSteam.mat`，AdditiveSoft 拖尾）并放在 localPosition(0,1.25,0)、约2.55倍大小。代码上它表现为“沿着世界 right 飞的伪3D能量团”。

生成：`Character.AttackHitTest(-1)`（由 C1combo5 .300s）：
```csharp
Object.Instantiate(Resources.Load("wave"),
    transform.position + (m_FacingRight ? 2f*Vector3.right : -2f*Vector3.right),
    Quaternion.Euler(0, m_FacingRight ? 0f : 180f, 0f));
```
`m_FacingRight` 为真时朝+X、放在前移+2；假时朝−X并Y180。注意 C1combo5 的 AttackMove 是负速度，挥剑气时本体先向后 step，所以波从角色面前脱离。人类直接U/O或AI `longRangeAttack()`最后都调 `attack(5)`，动作路径一致。

每帧 `WaveAttack.Update`：

1. `digAHole(pos+up*1.25, R2, pos)`：飞行沿路持续侵蚀地面（`GroundDestroyer` 时），非最终 `Boom1` 粒子节流。
2. `pos += 60f * transform.right * Time.deltaTime`：60 units/s；寿命硬编码 **0.3s** → 全程约18单位。方向反转（180°）后自然反向。
3. `AttackHitTest(R=2f)`：
   - 遍历Player，自排除；用 `Vector3.Distance(target.transform.position, wave.transform.position) <2f`（是角色根位置，不是hurtbox，3D距离、含z差）。
   - 朝向：按 wave 的 right 与目标m_FacingRight决定是否Flip目标，让目标面向来的波。
   - `!counter && target.isCounterAttack()`：完美拼招反弹，见§7.3；`counter=true`后不会再次反弹/终止。
   - 否则非Dodge：若 `target.isJustBlock()` → 生成JustBlock（num=.1）不扣血；否则 `component.hit(15f,12f,25)`（kb15、launch12、dmg25，**硬编码**）；若目标仍 `isBlockStance && isGround`则num+=.05生成Flare1+digAHole(target+up1.8,R2)，否则生成Flare。之后给目标hitFreeze(num)；镜头 `shake(6,2f)`、`RandomZoomIn(2f)`。
   - 注意它没有Wave自己的hitObjects去重列表；一轮波移动快，命中窗口由距离判断/后续破坏、寿命决定。给自机也能？遍历所有Player排除的是 `gameObject==base.gameObject`（base是wave，不等于角色），因此理论上目标包括施法者本身，但剑气流向是向前的，远离施法者通常不会自身命中；反弹后可能命中原施法者。
4. `lifeTime -= dt`；<0 → `refreshGroundData()` 对所有 ground RecalculateBounds、再 `digAHole(pos+up1.25,R3,pos,true)` 生成声音/`Boom`终爆、Destroy自身。
5. 否则若 `!counter && Physics.CheckSphere(pos+up,0.8f)`（默认全部Layer）→ 终爆 R3、`refreshGroundData()`、Destroy。这通常表示碰到地面/阻挡而终结；反弹后counter防止这一提前终结（继续飞到寿命）。

**移植修复**：旧实现每帧对每个地面都 Instantiate 完整 `Boom1`，而Unity2022新粒子后端叠数百粒子导致整屏过曝。现 `WaveAttack` 加 `nextGroundBurstTime`，非终爆 `Boom1` 全局最短间隔 **0.12s**；`digAHole`几何变形仍每帧发生；`Boom`(终爆/有声音)不受限制。`refreshGroundData`只重算bounds，避免MeshCollider未即时更新。接触地形的R3终坑在寿命尽或CheckSphere时生成。

### 8.2 `digAHole`：真正的地形改动

代码重复两份：`Character.digAHole(center,R,boomPos)`（爆击/格挡/落地）与 `WaveAttack.digAHole(center,R,boomPos,bool sound=false)`；`GroundDestroyer==false`两者都立即return（完全关闭）。`GameManager.grounds`当前序列化只有一个 `TMP GROUND`。流程：

1. `MeshFilter.mesh.vertices` 副本。对每个顶点 `v`：若在中心±R的轴对齐立方体且 `Vector3.Distance(center,v)<R`，就把它沿径向推到以center为球心半径R的球面：`v = center - (center - v).normalized * R`。注意这是把近中心顶点向外推（相对原顶点向球面推出形成凹坑/鼓包），不是删除三角形；顶点会被永久推离原地心，再次炸同处可继续变形。仅移动顶点，UV/三角形拓扑保留。
2. 修改后 `mesh.vertices=vertices; mesh.RecalculateBounds();`（Wave版本统一refreshBounds；Character版本同样在修改时）；`MeshCollider.sharedMesh=mesh; convex=true`强制重建，然后第二个循环把所有 ground 的 `MeshCollider.convex=false`（恢复凹面MeshCollider；Unity运行时改Mesh后必须重绑才更新碰撞）。
3. 只有实际移动了顶点 `flag` 才重绑；Character版 `Object.Instantiate(Resources.Load("Boom"), boomPos, identity)`（每次调用、每个改动地面）。Wave版普通掘进用节流 `Boom1`；终爆/`sound=true`用 `Boom`。所以“Blocked hit”不仅粒子，也真实削地。

调用源：

| 触发 | 中心/半径/烟 | 备注 |
|---|---|---|
| Wave每帧 | `wave.pos+(0,1.25,0)`, R=2 | `Boom1` 0.12s节流 |
| Wave结束/撞Sphere | 同上 R=3 | 终爆 `Boom`；CheckSphere可能有声 |
| Wave击中举防者 | `target.pos+(0,1.8,0)`, R=2；`boomPos=target.pos` | 普通防波也砸地 |
| Character.AttackHitTest命中普通防姿 | 同上 | `Flare1` + 通过hit里同条件 |
| 高速落地 | grounded时若 `speedBeforeHitGround>20 && 当前是hit状态` → center=pos+up, R=1+speed*.02 | 被大幅击退落地砸坑 |
| 高落差攻击落地 | 若 `ySpeedBeforeHitGround>30 && isAttacking()` → center=pos+up*5, R=5+ySpeed*.02 | 跳跃/空中攻击高速着地砸大坑；必须在Dodge外且角色m_Grounded时；不要求specific attack clip |
| 普通/完美格挡和反击 | 见§7；JustBlock本体的 idx11 走普通 AttackHitTest 命中后的逻辑 | 可连环坑 |

`TMP GROUND`是静态烘好的网格（运行时诊断：MeshRenderer顶点2764、bounds Center≈(0.68,4.51,0.35), Extents≈(26.87,5.42,12.95)），`Material.mat`用不透明地形shader。变形直接写这份运行时mesh，重载场景恢复原状，不保存到资产。`Cube [54]`的透明红底只是氛围层，不是碰撞/破坏目标。`GroundDestroyer`默认开，UI写静态开关；关闭后只是不挖，不影响判定/粒子。

### 8.3 特效实现方式与索引

| 资源名（`Resources.Load`） | GameObject组成/材质 | 代码调用 | 视觉语义 |
|---|---|---|---|
| `GhostingEffectA` / `GhostingEffectRED` | 仅1个 SpriteRenderer（material `GhostingEffect.mat` / `GhostingEffect red.mat`，都是重写的粒子Add shader）；`FadeEffect` myTime=.2 speedMulti=0 | `Character.ghostingEffect(red)` 每次AttackHitTest开头 | 定格当前Sprite+当前随机色，scale=10×root。FadeEffect每帧 alpha=剩余时间/总时长，并**交换G/B通道**，所以色调变化；速度为0时实际不漂移（随机速度仍乘0）。普通=GhostingEffectA，invisible拼招/反击=RED。0.2s后自毁 |
| `Flare` | 根+Smoke+Sparks+AudioSource；3个ParticleSystem，材质 ParticleSpark/ParticleSmokeBlack；一实例约有50粒子总上限等（运行日志能看到多个子PS） | 普通命中（非防） | 命中爆点火花/烟、受击方向；有自己音源 |
| `Flare 1` | 根+Smoke+Sparks+Audio；3 ParticleSystems 用 ParticleSpark（格挡用火星色） | 防住时/剑气被防 | 普通格挡特定火花 |
| `JustBLock`（文件名大写L，`Resources.Load("JustBlock")`） | 根+Smoke+Particle System+2 AudioSource；2 ParticleSystems，材质 ParticleFirework | 完美格挡/拼招/反弹 | 完美格挡专属的爆闪粒子 |
| `Boom` | 根+Particle System+AudioSource；2 ParticleSystems，材质 ParticleSpray+Default；有烟/声 | digAHole爆点 | 地坑破片和声音（Character.dig、Wave终爆） |
| `Boom1` | 根+Particle System；2 ParticleSystems 用ParticleSpray/Default，无根AudioSource | Wave小坑连续 | 节流地面凿击碎屑；修复前过曝来源 |
| `PixelBlood` / `PixelBloodA` | 各自 ParticleSystem（材质 `PIXEL BLOOD.mat`→ToonBasic）。`PixelBloodA` 生成后 `transform.parent = 受击者.transform`，PixelBlood 留世界原地 | `Character.hit()`普通伤害和200处决 | 爆点粒子 + 跟随受击者的附着粒子。`GameManager.BloodColor==false`（UI默认）时两材质实例颜色改成该角色随机 sprite.color；勾选 BLOOD COLOR 则保留默认颜色 |
| `wave` 的 `LowPolySphere`（材质 `ParticleSteam.mat`） | 子 MeshRenderer；AddSmooth材质 | 剑气外观 | 半透明能量团；波没有ParticleSystem组件，是移动网格 |
| `DustStorm`（场景不是Resources） | 单个大范围 ParticleSystem，持续duration5 loop，最大1000，startSize25，startSpeed4等；运行时常见128+活粒子 | 环境常驻 | 原先Unity2022指向坏shader成白雾，移植改用 `Particle Alpha Blend.shader`，`_TintColor.a≈0.0706`（见§10） |

其他粒子：Flare系列Prefab的子粒子贴图为旧粒子纹理；全部在2022以`LegacyPort` shader族恢复。`FadeEffect.cs`、`SelfDestroy.cs`（存在但当前主要是FadeEffect用于残影）是通用小工具。特效Prefab节点音频来源管命中/爆炸声音，无需额外AudioManager单例；没有全局BGM管理器。

### 8.4 角色渲染/光照/影子

- 色彩：`Character.Start` 用 `UnityEngine.Random.Range(.2f,1f)` 为 r/g/b 各取随机值写自身 SpriteRenderer.color，所以每个角色是随机色，结果文字和默认血粒子取该色（不是固定职业色；P1黄P2蓝仅头顶标记）。
- `Sprite2`每帧复制 `Sprite.sprite`（位置/scale同），材质`Sprite_LF.mat`为加法透明发光叠层。`SpriteLit.mat`用于主 `Sprite`的无光照像素显示，亮度不随场景灯变化。
- 阴影 `drawShadow()`：从角色`pos+up*.05`朝 `SunLightDirection.transform.position` 方向（子物体SunDirection世界坐标，光照物体旋转它也随之旋转）发射Raycast(100)；命中处`shadow.position=pos + sunDirPos*distance + up*.08`（使用vector*distance 是原代码写法），无命中放很远。`LateUpdate`每帧调用，所以假影子随太阳移动/角色跳跃变化。
- `SunMovement.Update`: `transform.RotateAround(Vector3.zero, Vector3.forward, 5f*Time.deltaTime)`。只有SUN active，旋转会改变Directional Light方向和SunDirection位置，屏幕随时间由亮变暗/转色（原素材的昼夜感）。不是独立昼夜天空系统。
- Camera：`Main Camera` Perspective fov64，near.3 far100，ClearFlags SolidColor 暗褐红，Built-in Forward。渲染在 `Main.unity`同名对象独立设置，无DontDestroyOnLoad。

---

## 9. 相机、AI、回合与资源生命周期

### 9.1 `FollowThesePlayers`（Main Camera上的脚本）

`instance`在Awake赋值；Character.Start会 `RenewPlayerInfo()`重新抓取所有tag Player对象（注意每次新敌人Start都会重抓，所以相机认识新加入者）。Update：

- 若players为空→重抓并return。遍历所有 `!isDead` 的Character：计数、求位置和（质心均值 `zero/num`）、min/max x/y、min z。`b=max(5, sqrt((maxX-minX)^2+(maxY-minY)^2))` 即战斗包围的近似对角跨度，决定相机距离。`num6`为0时先算除法再return（float NaN/Inf但不会抛异常）。全员死亡时不会正常更新。
- 常规：`position = Lerp(position, mean - forward*b + up*8*b*.05, dt*10)`；再限制若 camera.z > minZ-5 则往后（−z）推到 minZ-5。之后`tmp` lookAt mean、再绕相机right轴−10°做轻俯仰，camera.rotation=Slerp(current,tmp.rotation,dt*3)。结果是跟住存活者质心并自动缩放适配最远两人。
- `RandomZoomIn(amount)`：每次瞬时 `position += forward`（朝+z即靠近远处目标/推近）并加 `±0.3*amount` X、`±0.2*amount` Y随机偏移；之后常规Lerp拉回。每命中/剑气命中调用，`amount=.1*dmg`（近战）或2（波），故重击镜头推拉更明显。
- `shake(int time,float range)`：设 `shakeRange=range*.05`，`shakeTimes=time`。每帧把camera euler.x交替±shakeRange，并`shakeRange*=.95`；<.01停；新调用直接覆盖。命中时调用两次：先`shake(6,dmg*.4)`后`shake(6,dmg)`最终是dmg版；波`shake(6,2)`。
- `startRotate(target)`：终结/死亡演出。`startR=true,startRtime=0,rotateAroundTarget=target`。之后 Update在`startRtime<.2`期间：`Time.timeScale=max(.05,abs(elapsed-.1))`（到0.1s时慢到0.05倍，两端恢复1）；围绕target up偏移/旋转生成的 `tmp`，相机Lerp跟拍并LookAt target；0.2s后startR=false,timeScale=1。角色checkIfWin调用，死亡时的“击杀镜头”。`startRotate(null)`仅复位。

### 9.2 `CharacerAI`（游戏“太强”的主要来源）

- `Start`取 Character。每帧若自己死return；target null或已死→`findTarget`。找目标：若 `!isEverybodyInvolve` 固定 `GameObject.Find("hero")`；否则找所有Player中除自己外最近（3D距离）。场景可有多个敌人，都按最近或全部。target有效期间若自身hit/attack tag→return（不安排新意图，但 `Character.Update` 中AI分支会自动 `nextAttack=true` 形成连段）。
- 每帧计算 `myDistance = sqrt(dx²+dz²)`（水平XZ平面，忽略Y高低）。除非在Run/RunSlide，用 `FaceToTarget`转向目标。只有 `character.isGround` 才执行近身反应（下面第一组条件），空中不触发它们但其它阶段仍继续执行。
- 主决策（按源代码优先顺序）：

| 区域/条件 | 行为 |
|---|---|
| 地面 & XZ距离<2 | 距离<1 → `attack=true`；1≤d<2 → 先以 `Random(0,100)<dodgeRate` 尝试dodgeForAI并return；否则 80% 设 attack=true |
| 地面 & 距离<3 & 目标正在攻击 & `Random(0,50)<dodgeRate` | 立即 dodgeForAI()（反应闪避） |
| `randomWalk==true` | 保持防姿（若没举防则toBlockStance）、`moveTowards(randomPosition)`走位；每帧0.03%概率结束，或离目标>readyDistance+2结束；每帧1%概率 `longRangeAttack()` |
| `attack==true`（主动进攻状态） | 转向、收防；若 d>ready+3 → attack=false，并有10%概率远距fireball；若 !ground 并有40%进入空中随机攻击(0/1/3)并清attack；若 d<2 → 按概率 attack(0)约40% / attack(1)约24% / attack(3)约36%（具体条件嵌套），清attack并findTarget；否则（2≤d≤ready+3）`moveTowards(target)`追击，每帧10%概率longRangeAttack |
| 若未attack且 d<readyDistance(默认4) | 每隔帧以 `Random(0,200)<attackRate` 尝试攻击：**并且 `!character.isGround`**才进（所以这一概率在实际地面分支几乎不触发，是旧逻辑怪异处）；内部会attack(1)或attack(3)。每帧 `Random(0,1000)<30` → 随机点（findRandomPt内部还有概率过滤）；若在防姿：`Random(0,1000)<blockRate*2`概率收防，`Random(0,200)<attackRate`概率设attack=true；未防则 `Random(0,1000)<blockRate`概率举防。无论防/不防最后又各有 `Random(0,1000)<attackRate`概率attack=true |
| readyDistance ≤ d < 2*ready | `Random(0,1000)<randomWalkRate`→随机点；否则保持现状 |
| d≥2*ready（默认≥8） | 收防、moveTowards(target)；每帧3%概率longRangeAttack |

- `longRangeAttack()`条件：target和character存在、`|target.z−self.z|<3`（同景深带）且`|target.x−self.x|>1`（不太贴身）→ `character.attack(5)`。它自己不检查是否已处于攻击态（attack内部会）；也不消耗资源/冷却。
- 强的原因：判定都是**每帧固定概率**而非固定冷却。Unity约60FPS时，举例在d<ready附近，若 `attackRate`随机到31，`Random(0,1000)<31`一帧约3.1%，连续60帧至少一次≈85%。`blockRate`同理：未防每帧blockRate/1000，已防时又以2×概率收防并同时在防姿检测里再以attackRate/200设attack。`dodgeRate`用于近身随机闪和看目标出手时的反应闪（`Random(0,50)<dodgeRate`，dodgeRate最高51时几乎必定闪）。再加 `Character.Update` 中AI `nextAttack=true`几乎总在预输入，AI的ComboA/B自动连段必在窗口出下一段；玩家需要自己按。GameManager给每个敌人的随机区间见§9.3，让高ROLL敌人同时拥有更高攻/防/闪/走位。 
- 改难度入口：`GameManager.spawnEnemy`的 attackRate=`2+Random.Range(0,60)` → 2..61 int；blockRate=`1+Random.Range(0,40)` → 1..40（float但Range整型）；dodgeRate=`2+Random.Range(0,50)`→2..51；randomWalkRate=`5+Random.Range(0,30)`→5..34。readyDistance未被覆盖仍是Prefab序列化4；Prefab默认AI值 attackRate8 blockRate10 dodgeRate35 randomWalkRate30 仅作为资源默认，敌人生成时会全覆写。`maxEnemy`没有上限；enemyNumber来自输入；`isEverybodyInvolve`来自菜单Toggle（默认false→所有敌人都只追hero；true→各自找最近目标可互殴/围攻）。可考虑改冷却计时而非每帧——目前未改。

### 9.3 `GameManager` 模式循环

**Survive**（`gameMode=Survive`）
- Start: spawnPlayer1 + spawnEnemy(MainMenu.enemyNumber)，`wave=1`。每个敌人独立随机四率，isControllable=false，Character.Start将敌人maxSpeed减半（20→10），移除头顶Mark。
- 敌人死亡：Character.checkIfWin看是否还有存活敌人（只数 !isControllable && hp>0；若还有return）；全部清场→`GameManager.win(win)`；控制者死→`FollowThesePlayers.startRotate(deadHero)`并`lose()`。`bwin/blose`互锁尽量只触发一次。 `win()`只判!blose后设bwin/winner/resultText.fontSize400；`lose()`判!blose后设blose、bwinfalse。 
- `GameManager.Update`：若bwin/blose且`timeWinOrLose>1`显示结果文本（胜者用hero color）；resultText.fontSize>130时每帧减`Time.deltaTime*1000`（文字由大缩小）。计时到>5s且bwin：bwin=false、wave++、清结果、`spawnEnemy(MainMenu.enemyNumber + wave - 1)`——即第n波敌人数量=N+n−1线性递增（首波N，第二波N+1…）；遍历所有Player中playerNo==1的（通常hero）`hp+=50`，无max cap（可>200；生命条按hp/maxHP可能超宽，原机制）。timeWinOrLose=0。每帧写 `Wave:n`、倒计时`Next wave coming in Xs`/lose提示。 
- 风险：hp可能超上限，无实际上限钳制；新敌人生成Start时都会 `RenewPlayerInfo` 相机把死人/新人算。旧敌人尸体还在场景（无Destroy on death）但isDead被相机/查找忽略。

**Local PVP**
- Start只spawnPlayer1,2。两角色都isControllable；P1=`hero`，P2保持`pixel_single(Clone)`；头标黄/蓝；target生命条按 setPlayerNo映射。MainMenu的 BloodColor/Everybody/enemyNumber在这个模式未必重置（见§3.1）。
- 任一玩家死亡`checkIfWin`：如果已有bwin则累计全死则 `win(null)`（平局）。否则统计所有Player死亡数，只有当numDead≥总角色数−1才 `win(survivor)`；同时淘汰。`GameManager.win(parseColor)`设置；`Update` bwin时`timeWinOrLose>1`显示 `Player N WIN!` 或`Draw!`，同样缩字号；>3s：清bwin、winner为null则spawnPlayer2();spawnPlayer1()重新两人；否则若胜者playerNo1→spawnPlayer2()+player1score++，胜者playerNo2→spawnPlayer1()+player2score++；然后给存活胜者`hp+=25`（无max cap），timeWinOrLose=0、winner=null。每帧显示 `Player1 a : Player2 b`，bwin时`New Round Start in Xs`。新回合只重生败者，胜者带着血继续；平局两人重开。记分私有字段仅本场景生命周期。
- `Character.Die`在PVP可控死亡时销毁自己SelfMark并设isControllable=false，避免UI被继续操作/输入读它；旧对象保留为尸体直到下回合spawn新角色或重载。
- `R` → 当前ActiveScene名重新Load（PVP重开整场会丢累计比分、Survive重置到第1波；静态MainMenu值仍在）。

### 9.4 资源/生命周期小记

`Object.Instantiate(Resources.Load(...))` 每次命中都创建新 GameObject，靠 FadeEffect/SelfDestroy或ParticleSystem StopAction/自身脚本销毁；没有对象池。短命对象很多但通常不多，主要旧版Boom1过曝已节流。`CharacerAI`与`Character`都能被GameManager先disable再enable，生成玩家时虽把AI enabled=false，Character.Start里又可确保禁用；生成敌人把两者enabled=true，Character.isControllable=false使其读AI控制。`isDummy`模式下动画事件被SpriteFrameEventReceiver吞掉，Rigidbody isKinematic，Character单独处理受击顿帧，不进入正常战斗。

---

## 10. 2022 移植层与着色器

原 AssetRipper 导出的9个占位/损坏 shader 已被重写为 `LegacyPort/...`，另新增 `TerrainOpaque.shader`。它们让旧材质在 Unity2022 Built-in 下正确混合/显示。资产目录、GUID、Prefab绑定尽量保持原样，所以修Shader优先于改所有材质引用。

| Shader / 族 | 技术要点 | 当前主要材质/用户 |
|---|---|---|
| `TerrainOpaque.shader` / `LegacyPort/StandardOpaque` | **新增**：不透明光照表面shader，纹理×颜色，支持光照/顶点色等简化；让Mesh地形的深度/不透明正确，避免被当透明粉色 | `Material.mat`→TMP GROUND；`Default-Material.mat`→爆裂默认/旧块等，用白色或指定色 |
| `Shader.shader` / `LegacyPort/Standard` | 透明alpha混合的通用Lambert风格旧Standard替身，含emission/tint等 | `New Material.mat`→活跃的暗红透明Cube氛围层；其他透明Standard引用 |
| `NewShader.shader` / `LegacyPort/SpriteLF` | 无光照透明，乘法式/加法式高亮，裁切等 | `Sprite_LF.mat`→Sprite2、pixel_multi等；主`SpriteLit.mat`用SpriteLit/非受光恢复 |
| `ToonBasic.shader` / `LegacyPort/ToonBasic` | 简化的无光照透明基础色，vertex color/tint | `PIXEL BLOOD.mat`（运行时可以改color），可能其他旧ToonBasic |
| `Particle Add.shader` / `LegacyPort/Particles/Additive` | 粒子加法混合（SrcAlpha One）、顶点色×`_TintColor`×纹理 | `ParticleSpark.mat`, `GhostingEffect.mat`, `GhostingEffect red.mat` |
| `Particle AddSmooth.shader` / `LegacyPort/Particles/AdditiveSoft` | Additive的平滑/双面雾状版本 | `ParticleSteam.mat`→wave的LowPolySphere |
| `Particle Alpha Blend.shader` / `LegacyPort/Particles/AlphaBlended` | SrcAlpha OneMinusSrcAlpha、`_TintColor`/顶点色 | `ParticleSpray.mat`, `ParticleDuststorm.mat`；也修原雾材质 |
| `Particle Premultiply Blend.shader` / `LegacyPort/Particles/Premultiplied` | 预乘alpha恢复（工程保留，当前材质使用少/无） | 原旧粒子引用备用 |
| `Mobile-Particle-Add.shader` / `LegacyPort/Mobile/Particles/Additive` | 旧移动粒子加法替身 | `ParticleFirework.mat`→JustBlock；`ParticleSpark`等 |
| `Mobile-Particle-Multiply.shader` / `LegacyPort/Mobile/Particles/Multiply` | 乘法烟尘替身 | `ParticleSmokeBlack.mat`→Flare烟 |

**已落地的显示修复（维护时别回退）**
1. 尘雾过浓：原 `ParticleDuststorm.mat` 指向不匹配shader/高alpha，现用 `Particle Alpha Blend.shader`，`_TintColor.a≈0.0706`；运行默认约128粒子可见但背景仍清晰。若见全白，先查材质shader GUID与alpha（原问题不是粒子数量）。
2. 地形粉/透明：TMP GROUND和Default-Material改不透明`TerrainOpaque`。修改地形顶点后不透明渲染确保深度正确；若新材质变粉说明shader没编译/不支持。
3. 技能/残影消失：`character1-combo1.png`(1458×32)、`c2-combo1.png`(1674×32)、`c1-combo2.png`(352×32)、`c1-combo3.png`(750×50) 四张atlas曾被导出截断；已从更早完整导出恢复并保持GUID/meta。155个sprites rect在范围内且采样非空。以后重新导出/替换Sprite切图注意不要把长条atlas裁坏（症状：某些连招段或特效完全不显示不是Animator问题）。
4. UGUI/字体旧GUID映射、InputField重建、失联字体重指到可用Nokian等已修，避免文字空白/输入框无反应。旧UI对象引用（MainMenu/GameManager/LifeBar）均序列化连线，改场景要检查这些引用还在。

本轮玩法扩展只加 `Wave`/`Wave2`轴和`Character.Update`新分支及帮助文本；**没有改AI参数、AttackData、WaveAttack数值**。

---

## 11. 修改指南与已知陷阱

### 11.1 常见改动从哪下手

| 想改什么 | 位置/步骤 | 注意 |
|---|---|---|
| 玩家直接剑气按键/允许空中 | `ProjectSettings/InputManager.asset`新增轴 + `Character.Update`直接分支 | 名称要匹配`Wave`+`CtrNoString()`；新轴必须重启Unity加载；改条件同时考虑防御/出招/受击门控。移动端/手柄可加新Joy轴或altPositiveButton |
| 剑气伤害/速度/寿命/大小/距离 | `WaveAttack.cs` Update与AttackHitTest中的60f、lifeTime=.3、R2、`hit(15,12,25)`及wave prefab LowPolySphere scale | 别只改AttackData[5]；没有独立冷却，靠C1combo5状态；如果加冷却可放Character或WaveAttack生成处 |
| 改近战单招伤害/击退 | `Character.Start()` attacks[i]表；必要时动画事件索引 | AttackData是普通 class 新分配，不在Inspector直接可调；改表值最直接。保持数组长度或同步扩展 |
| 改连招窗口/帧 | `Assets/AnimationClip/C1combo*.anim`的事件时间，及`C1_Controller.controller`过渡 | 保持AttackToNextStart与NextAttack规则；动作tag=attack，确保AttackRecoverEnd事件清标志，尤其新增状态时；clip修改后Unity可能重序列化controller引用，改前备份/git |
| 调整AI难度 | `CharacerAI.cs`每帧概率/冷却、`GameManager.spawnEnemy`随机范围、`longRangeAttack()`条件 | 目前无难度档位；建议把每次随机判定改累加timer冷却，再保留随机区间。不要只削攻击忘了dodge/block也是每帧高概率 |
| 改地形破坏 | `Character.digAHole`、`WaveAttack.digAHole`；GameManager.grounds绑定；TMP GROUND mesh | 两份算法重复；一个改了另一个也要改。MeshCollider运行时修改后必须更新sharedMesh；顶点位移不是拓扑孔洞；GroundDestroyer false必须两处都return |
| 改刀光/受击特效 | `Character.ghostingEffect` `Resources.Load`名、FadeEffect.myTime；Resources Prefabs与Material | 文件名/大小写精确（JustBLock文件名为大写L资源名却为JustBlock）；粒子颜色在`hit()`中覆写，不要只在材质面板改完以为生效 |
| 调相机 | `FollowThesePlayers.cs` Update常规Lerp/边界、shake、RandomZoomIn；Main Camera FOV | 相机坐标轴及角色z在景深，误把z置0会破坏近大远小/命中深度 |
| 加/改UI | `Main.unity`或`Single Level1.unity` Canvas；主菜单 MainMenu字段；HUD GameManager的text/resultText与LifeBar.target | 新文本用 legacy Text；不要依赖`Uwin/Ulose`已启用；记得静态变量（BloodColor等）在PVP未全部重置 |
| 加新角色/新美术 | 替换Sprite atlas对应GUID/meta+Animator状态；Character是强耦合单角色 | 不要移除AttackBox children（Start要读尺寸）；换prefab要保留tag Player/ground层/子对象名引用；这比纯换Skin工程量大 |

### 11.2 已知遗留/维护时容易踩的坑（不粉饰）

- **AI 的高强度来自每帧概率**：没有固定“思考间隔/技能CD”，高帧率下触发更快；玩家只有手动预输入，AI自动前置。新增玩家剑气只补回了远程手段，并未削弱AI。
- **文档/代码里的拼写**：`CharacerAI`、`isEverybodyEnvolved`、`MainMenu.gdgd`、`Digit`等不要凭直觉重命名；序列化脚本字段名变更会导致Inspector引用丢失（MainMenu gdgd等）。重命名用Unity Rename或加`[FormerlySerializedAs]`/迁移。
- **Animator 状态名/Clip名拿来判定**：`isState("...")`、`isStateTag("attack"/"hit")`、`isCounterAttack()`里 `clip.name=="C1combo1-1"`、`isState("KickAir2")`、`Idle/Run/BlockWalk/Dodge`等硬编码。改Clip名/加状态务必搜`isState`和`isStateTag`。
- **旧 clip 的 LoopTime 标志**：一些攻击clip原始serialized `m_LoopTime: 1`（如c1-combo2-*、SlashAir等），运行依赖Animator exitTime转出；如果单独拿Clip播放或改了Transition，可能无限循环不出招。改招后要进Play看实际回Idle/可再输入。
- **重复命中/多段**：`hitObjects`只在Clean事件清；若新动画没有适当Clean或NextAttack，后续命中可能被吞；反之太频繁Clean会造成多段伤害超预期。波没有hitObjects，按距离每Update都可能调用，`hit()`也不检查IsHit/是否本波已结算；高速下若目标多帧落在R2内可能重复吃25伤害（实际伤害取决于帧率、位置和受击后的状态）。这是原版剑气强悍的一个可疑来源，若改慢速或加大范围尤其需要加每波每目标去重。
- **`AttackData[11]` dmg0不是没伤害**：它是JustBlock冲击，靠`hit(...,dmg0)`进入block/knock处理；不要简单删掉dmg0分支。`AttackData[12]`无事件引用。
- **WaveAttack的`counter`反射**：反弹过一次后不会再次被反/不会走CheckSphere终爆分支（寿命结束才消）；改反射应同时考虑终止条件/命中自己。
- **`GameManager.win`/`lose` 缺全局幂等**：靠Character.checkIfWin的bwin/blose门控和场景对象活动；多人同时死亡、持续Update调用、新回合生成顺序都可能产生边缘情况。当前PVP平局走`win(null)`、Survive最后人头才进入。改模式谨慎。
- **hp可超过maxHP**：波次胜+50、PVP回合胜+25无钳制；UI可能超宽或视觉溢出。若作新版本应加`Mathf.Min(hp+heal,maxHP)`或扩max。`hurtHp`可能滞后/超过当前hp预期用插值。
- **BloodColor/Everybody/EnemyNumber静态残留**：VS不重设，从Survive切回可能沿用；PVP `isEverybodyEnvolved`对玩家无影响但敌人无；主菜单重新加载会重设场景静态？MainMenu静态变量默认在域重载时为false/0直到点击Survive。注意Play停止域重载行为。
- **隐藏的Easter eggs/遗留**：`Ulose/Uwin`未用、`Latency Text`未用、`CheckHitEnemy`只有Debug print、`PlatformerCharacter3D`/`SoftNormalsToVertexColor`/`pixel_multi`等遗留资源未参与当前主循环，不要误改当作active代码。
- **Load/Save**：本工程没有存档/设置持久化；全部静态/PlayerPrefs未用。每局Scene reload重置。

---

## 12. 关键源码索引（便于grep）

| 文件/方法 | 主要行（以本地含剑气的 `Character.cs` 解码后的行号/实际原文件同号） | 内容 |
|---|---|---|
| `Character.cs` | 1–180字段；181–309 Start/攻击表；330–384 FixedUpdate；398–404 ghostingEffect；411–753 Update；755–822影子/移动/朝向；878–984 AttackHitTest；1015–1052 digAHole；1054–1081 hitFreeze；1083–1172 Die/checkIfWin；1174–1276 hit；1278–1342 knockback/AttackMove/恢复事件；1344–1512 AABB/跳跃/闪避/姿态/attack/isJustBlock/setPlayerNo | 战斗核心 |
| `CharacerAI.cs` | 29–50初始化/目标；53–236主决策；240–246 longRangeAttack；248–279 random/target | AI |
| `GameManager.cs` | 44–103生命周期与生成；105–235 Update回合/波次/UI；237–260 win/lose/OnSceneLoaded | 规则 |
| `WaveAttack.cs` | 20–38 Update；40–101投射物命中；103–186 digAHole/refresh | 剑气/地形 |
| `BoxData.cs` | 17–73盒尺寸读取；75–107 hitTest/getHitMidPoint | 判定几何 |
| `AttackData.cs` | 全14行 | 招式数据容器 |
| `SpriteFrameEventReceiver.cs` | 1–144 | 动画事件转发 |
| `FollowThesePlayers.cs` | 28–154 | 相机跟随/震动/终结 |
| `MainMenu.cs` | 28–43 | 菜单入口/静态配置 |
| `LifeBar.cs` | 25–40 | 血条显示 |
| `FadeEffect.cs`, `SelfDestroy.cs`, `SunMovement.cs` | 全文 | 残影淡出、定时销毁、日光 |
| `Assets/AnimatorController/C1_Controller.controller` | 单层Base Layer；39 states/76 transitions | 状态机真相 |
| `Assets/AnimationClip/*.anim` | `m_Events`与`m_PPtrCurves` | 命中帧/动作/换图 |
| `Assets/Resources/pixel_single.prefab`, `wave.prefab`, effects | — | 运行时实例模板 |
| `ProjectSettings/InputManager.asset`, `TagManager.asset` | — | 键位与层 |

**复现验证当前基线**：用 Unity 2022.3.62f3 打开工程；等脚本/Shader全编译后进入 `Main`，Play：Survive(默认1敌)，或VS。分别按J/I/K/空格等确认原动作；按U（P1）/O（P2）直接出C1combo5；关闭Ground Destroyer对照剑气/防反是否只无坑而仍有判定；开启BloodColor对照血粒子颜色。若要检视Animator，选中活动实例子`Sprite`在Play中看Controller当前状态；若检视地形，选中`TMP GROUND`观察Mesh顶点/MeshCollider更新。批量编译基线为 exit0，Unity运行记录见外部 `unity-wave-evidence/` 与 `unity-fix-evidence/`（不在仓库、不一定随Git发布）。

---

### 文档边界

- 本文描述**当前代码真实行为**，不是理想重制架构规范；bug/古怪逻辑在“已知陷阱”标明。若要 clean-room 重写，建议以本文的数据表/状态规则为需求清单，不复用原版反编译代码与资产。
- 本文档工作没有修改任何玩法代码或AI数值。Git 历史保留每个阶段（预剑气基线 `94cc922`、直接剑气 `855893e`、MIT/来源说明 `0f57f87`、实现手册 `a8447c4` 及之后的文档修订）。公开仓库不会改变原版恢复素材的权利状态，详见 `NOTICE.md`。
