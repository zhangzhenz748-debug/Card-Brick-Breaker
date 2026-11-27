扑克消砖 · Card Brick Breaker
一个 Unity 2D 卡牌消除小游戏：用手牌凑扑克牌型，按花色把伤害打到对应砖块列上。

砖块有血量，打光即破碎，上方砖块自动下落填补。

玩法
手牌 5 张，点选要打出的牌（可多选）
点「出牌」——系统会从你选中的牌里自动挑出伤害最高的组合
牌型决定倍率，点数决定基础伤害
伤害按花色分配到对应的砖块列
砖块血量归零 → 破碎 → 上方砖块下落
按钮	作用
出牌	结算选中的牌，造成伤害
换牌	换掉选中的牌（不结算伤害）
洗牌	整手牌收回、重新洗牌、重新发满
牌型与倍率
牌型	用牌张数	倍率 M
散牌 HighCard	1	1.0
一对 OnePair	2	1.5
两对 TwoPair	4	2.0
三条 ThreeKind	3	2.5
顺子 Straight	5	2.5
同花 Flush	5	3.0
葫芦 FullHouse	5	3.5
四条 FourKind	4	4.5
同花顺 StraightFlush	5	6.0
伤害公式：

代码块


D(suit) = ceil( k × M(牌型) × Σv(suit) )
Σv(suit)：该花色所有参与牌的点数之和
k：全局平衡系数（HandFormula.K，默认 1.0，调这一个数就能整体调难度）
核心系统
模块	职责
CardManager	手牌管理、发牌/出牌/换牌/洗牌、动画调度
HandEvaluator	牌型判定（9 种）、逐张伤害拆分
HandFormula	伤害公式与倍率表
HandSolver	枚举 31 个子集，挑伤害最高的组合（核心算法）
GridManager	砖块网格、按花色索引、重力掉落、对象池
Block / Block_SO	砖块行为与配置（花色、贴图、血量）
Card / Card_SO	卡牌显示与牌库配置
AudioManager	BGM 淡入淡出、SFX 声道池、音量存档、连击变调
EventHandler	全局静态事件（选牌、出牌、攻击、结算）
MobileAdaptation	安全区适配 + Canvas 宽高比 Match
出牌流程
代码块


选牌
 └─ 收集 CardData
     └─ HandSolver.FindBest()        枚举 31 个子集，取伤害最高
         ├─ HandEvaluator.Evaluate()  判定牌型
         ├─ CoreSize 过滤              "5 张里混了个对子" 这类脏子集被剔除
         └─ HandFormula.Compute()     按花色算伤害
             ├─ 飘字动画（逐张）
             ├─ 选中牌飞出屏幕
             ├─ 按花色逐次攻击砖块
             └─ 剩余手牌补位 + 从右侧补牌
目录结构
代码块


Assets/
├── Art/          卡牌与砖块美术
├── Audio/        音效与 BGM（含素材包）
├── DOTween/      DOTween 插件
├── Prefabs/      卡牌、砖块预制体
├── Resources/    DOTween 设置
├── Scenes/       Start.unity / SampleScene.unity
├── Scripts/      全部代码
│   ├── Block/    砖块相关
│   └── Card/     卡牌相关
├── SO/           ScriptableObject 配置（牌库、砖块、音效表）
└── TextMesh Pro/
运行
Unity 2022.3.62f3c1 打开项目
打开 Assets/Scenes/Start.unity
Play
首次打开会重新导入资源，Library/ 已在 .gitignore 中排除。

技术要点
最优子集求解：5 张牌只有 31 个非空子集，全枚举后比总分（同分比牌型等级），保证"系统帮你打出最优解"
牌型核心张数校验：OnePair 只允许 2 张、ThreeKind 只允许 3 张，避免"5 张里带 1 对，整手都乘 1.5"
对象池：卡牌与砖块全部走 ObjectPool，避免频繁 Instantiate/Destroy
ScriptableObject 数据驱动：新增卡牌/砖块/音效只加配置，不改代码
Fisher-Yates 洗牌：牌堆抽完自动重洗
DOTween 动画：发牌飞入、出牌飞出、受击弹跳、飘字
音频池 + 变调：同一音效随机 ±4% 音高，连击逐级升调
安全区适配：UnityEngine.Device.Screen.safeArea，支持 Device Simulator 模拟
待办
 通关流程：回合数限制、胜负判定、结算面板、星级评分
 打击感：受击闪白、hitstop、碎片特效
 关卡数据扩展（当前 Level 只有目标分）
 存档（进度、最高分）
第三方
DOTween（Demigiant）
TextMesh Pro（Unity）
音效与 BGM 来自公开素材包，授权见 Assets/Audio/ 内 _LICENSE.txt
