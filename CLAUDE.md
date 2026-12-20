# ゾンビサバイバル(Unity)プロジェクトメモ

このファイルはClaude Codeが毎回読む説明書です。作業の前に必ず読み、方針からずれないこと。

## ゲームの概要
- 荒廃した都市(ロサンゼルスとニューヨークを混ぜた雰囲気)を舞台にした、3Dのゾンビサバイバル。
- 昼に探索して資材を集め、クラフトと拠点づくりをして、夜のゾンビの襲撃を防衛する。
- 戦闘が中心。武器は銃(ピストル、ショットガンなど)と近接(剣など)の両方。
- 視点は一人称と三人称を切り替えられる。
- オンライン(協力プレイ)とオフライン(一人用)の両方に対応する。プレイヤー同士の対戦は作らない。
- 対象はPC。エンジンはUnity(2022.3以降)。今使っているのは Unity 6(6000.0.85f1)、Windows。

## 設計の方針
- オフラインは「自分がホストになる1人プレイ」として作り、同じ仕組みでオンライン協力に広げる。あとから作り直さずに済むよう、最初からネットワークを意識した作りにする(状態の持ち主をホストにする、入力と処理を分けるなど)。
- クラフトはこのゲームの柱。資材を集めて、武器、弾薬、罠、拠点パーツ、回復アイテムを作る。
- 見た目は仮の四角いモデルから始め、あとで無料素材に差し替える。`Assets/Resources/Models` に `Zombie` `Pistol` `Shotgun` `Sword` のプレハブを置くと自動で差し替わる仕組みがすでにある。同じ方式で他のモデルも差し替えられるようにする。
- 効果音は今は自動生成の仮の音(SynthAudio.cs)。あとで本物の音に差し替える。

## 現在の状態(試作1)
- `Assets/Scripts` に入っているもの(GitHubのリポジトリにも同じものを入れてある): GameBootstrap(街とプレイヤーの自動生成)、PlayerController、WeaponSystem、ZombieAI、GameManager(ウェーブ)、GameHUD、GInput、Health、Prim、SynthAudio、Inventory(資材)、ResourcePickup(落ちている資材)、Crafting(クラフト)、BuildSystem(建築)、BuildPiece(置いた壁や罠)、Survival(空腹、のどの渇き、スタミナ、感染)、WeaponAttachments(武器のアタッチメント)。
- `Assets/Editor` に入っているもの: SetupWeaponModels(銃の素材を Resources/Models にコピーする道具)。
- どのシーンでも再生ボタンだけで遊べる(必要なものはスクリプトが自動で生成する)。
- 入力は新Input Systemと旧Input Managerのどちらでも動くよう GInput.cs にまとめてある。入力は必ずここを通す。
- ゾンビの障害物よけは簡易版(NavMeshなし)。弾薬はクラフトで作る(ゾンビを倒したときの弾の補給はやめた)。
- Unity 6で動作確認済み(Input Systemパッケージを入れたあと、再生して動いた)。

## Input Systemについて(Unity 6で確認済み)
- Unity 6(6000.0)のプロジェクトでは、新Input Systemが有効になっている。このとき GInput.cs は新Input Systemの書き方を使うので、**Input Systemパッケージが必要**。
- パッケージが入っていないと、次のエラーが出て再生できない。
  `GInput.cs(3,19): error CS0234: The type or namespace name 'InputSystem' does not exist in the namespace 'UnityEngine'`
- 直し方: Window → Package Management → Package Manager → 左の「Unity Registry」→「Input System」を検索 → Install。再起動を聞かれたら Yes。
- 新しいプロジェクトを作ったときは、スクリプトを入れる前にこのパッケージが入っているか確認する。

## 描画パイプラインについて
- 描画は **URP**(Universal Render Pipeline)を使う。軽く、オンライン協力(2~4人)に向いていて、無料素材も対応しているものが多いため。
- プロジェクトは「Universal 3D」テンプレートで作った `ゾンビサバイバル`。最初に作ったHDRPのプロジェクト `zombi サバイバル` は使わない(消さずに残してある)。
- 素材を入れるときは、URP用のプレハブとマテリアルを選ぶ。HDRP用や古い描き方(Standard)用は、ピンク色や白色になる。

## 差し替え済みのモデル
- `Zombie`: Asset Storeの無料素材「FREE Zombie Male AAB」(Studio New Punch、Standard Unity License)。
  `Assets/ZombieMale_AAB/Prefabs/URP/ZombieMale_AAB_URP.prefab` のコピーを `Assets/Resources/Models/Zombie.prefab` に置いている。
  元のプレハブは腕や手など3か所に古い描き方のマテリアル(ZombieMale_Body_MAT_V1)が残っていてピンクになるので、コピーではURP用(ZombieMale_Body_MAT_URP)に差し替えてある。
  `Assets/ZombieMale_AAB/Model/Materials/URP` のマテリアル6個は、シェーダーをURP/Litに、キーワードをURP用に直してある(HDRPのプロジェクトから移したときにHDRP用に変わっていたため)。シャツとズボンは切り抜き(Alpha Clipping)を使う。素材を入れ直したときは、ピンクや白にならないか確認する。
- 歩くアニメーションはまだない(仮)。ゾンビはすべるように動く。
- 銃: Asset Storeの無料素材「LOW POLY MODULAR WEAPON BUNDLE - STARTER PACK」(URP専用、Standard Unity Asset Store EULA)。`Assets/ModularWeaponsStarter` に入っている。
  `Assets/Editor/SetupWeaponModels.cs` が、`Prefabs/Weapons` の5つを `Resources/Models` にゲーム用の名前でコピーする(ないものだけ。メニュー Tools → Setup Weapon Models でも動く)。
  Pistol_9 → `Pistol`、Shotgun_10 → `Shotgun`、AR_45 → `AssaultRifle`、AR_16 → `HeavyRifle`、AR_43 → `MarksmanRifle`。
  銃の位置は WeaponSystem.FitGun が形の大きさから自動で合わせている(仮)。素材は前が+Z、単位はメートル。
  アタッチメントの部品が入った形(`Prefabs/Weapons/*_Configured`)も、`PistolKit` `ShotgunKit` `AssaultRifleKit` `HeavyRifleKit` `MarksmanRifleKit` としてコピーする。スコープの部品 `Components/Optic_Scope_9` は `AttachScope` としてコピーする。
  素材には好きな場所にアタッチメントを付ける仕組みがない(説明書に「新しい装着位置を計算する機能ではありません」とある)。付けられるのは _Configured に入っている場所だけ。
  素材はUnity 6000.3向けに作られている(今は6000.0で使っている)。

## 武器(数字キー 1~6)
1. ピストル 2. ショットガン 3. アサルトライフル(連射) 4. ヘビーライフル(連射、威力高め) 5. マークスマンライフル(1発ずつ、威力が高い) 6. 剣
- 武器の並びと数値は WeaponSystem.Awake にある。数値は仮。
- 武器の番号(0~4)は Crafting の弾のレシピで使っているので、並びを変えるときは Crafting も直す。
- 見た目は Weapon.modelName の名前で `Resources/Models` から読む。ないときは仮の四角い形(Weapon.shape)になる。
- 右クリックを押している間、照準器を覗く(視野が狭くなり、弾が散らばりにくく、歩くのが遅くなる)。覗いたときの銃の位置は WeaponSystem.SetAimPos が計算している。弾は画面の真ん中に飛ぶので、前の照準(銃の前30%でいちばん高い部品)の先を画面の真ん中に合わせ、後ろの照準と一直線になるよう銃を少し傾ける(4度まで)(仮。見た目で調整する)。
- 照準器を付けていない銃はアイアンサイト。スコープを付けると、覗ききったときに銃を隠して、HUDがスコープの画面を出す。

## 試作2(作業中)
- 1回目(済み): 資材集めとクラフト。
  - 資材は4種類(Res): SCRAP(金属くず)、WOOD(木材)、CLOTH(布)、POWDER(火薬)。
  - 街に資材が落ちている(最初に70個、ウェーブを守りきるたびに12個増える)。近づいて E で拾う。倒したゾンビもときどき落とす。数と確率は仮。
  - Tab でクラフト画面を開き、ボタンで作る。今作れるのは弾4種類、包帯、救急キット。最初から少し資材を持っている(仮)。
  - 資材の見た目は `Resources/Models` に `Scrap` `Wood` `Cloth` `Powder` を置くと差し替わる。
  - オンライン化に向けて、資材の数は Inventory、作るのは Crafting.TryCraft にまとめてある(あとでホストに頼む形にする)。
- 2回目(済み): 拠点の建築と罠。
  - B で建築モード。1~4 で選ぶ、ホイールで90度回す、左クリックで置く。建築モードの間は武器をしまう。
  - 置けるもの: 低い壁(木材2)、木の壁(木材4)、金属の壁(金属くず4、木材2)、トゲの罠(木材2、金属くず2)。大きさ、体力、材料は仮。
  - 置く場所の見本は緑(置ける)か赤(置けない)の箱。地面の上だけに置ける。
  - ゾンビは、行く手を壁にふさがれるとたたいて壊す。罠は上を通ったゾンビにダメージを与えて遅くし、使うたびに回数が減る。
  - 見た目は `Resources/Models` に `LowCover` `WoodWall` `MetalWall` `SpikeTrap` を置くと差し替わる。
  - 置くのは BuildSystem.TryPlace にまとめてある(あとでホストに頼む形にする)。
- 3回目(済み): サバイバルの要素(Survival.cs)。数字はすべて仮。
  - 空腹(FOOD)とのどの渇き(WATER)は時間で減る。走っている間は2倍の速さで減る。0になると体力が少しずつ減る(両方0だと2倍)。25より下になると警告が出る。
  - F で食べる(FOODを1個使って +35)、G で飲む(WATERを1個使って +40)。
  - スタミナ: 走ると減り、止まって1秒たつと回復する。ジャンプでも減る。使い切ると25まで回復するまで走れない。
  - 感染: ゾンビにかまれると15%の確率で感染する。感染中は体力が少しずつ減り、スタミナの回復が遅くなる。解毒剤か救急キットで治る。
  - 資材に FOOD(食べ物)と WATER(水)を追加(全部で6種類)。街に落ちていて、倒したゾンビも食べ物を落とすことがある。見た目は `Resources/Models` に `Food` `Water` を置くと差し替わる。
  - クラフトに追加したもの: 解毒剤(火薬2、布1)、きれいな水x2(布1、木材1)。救急キットは感染も治す。
  - HUDに、スタミナ、FOOD、WATER のバーと「INFECTED」の表示を追加。
- 4回目(済み): 武器のアタッチメント(WeaponAttachments.cs)。数字はすべて仮。
  - Tab のクラフト画面で作ると、今持っている銃に付く。付けられない銃のときは理由が出る。
  - 赤い点の照準器(金属くず3、布1): 覗くと少し大きく見え、散らばりにくい。照準の点を画面の真ん中に合わせる。
  - スコープ(金属くず5、布2): ライフル(3と4)だけ。赤い点の照準器と同じ場所なので、片方を付けるともう片方は外れる。
  - マズル(金属くず3): 反動が小さく、散らばりにくく、音が小さい。
  - フォアグリップ(金属くず2、木材1): 散らばりにくい。レーザー(金属くず2、火薬1): 覗かないで撃つときに散らばりにくい。
  - 付けられるもの(素材の _Configured にあるものだけ): ピストル=赤い点、マズル。ショットガン=マズル、グリップ、レーザー。アサルトライフルとヘビーライフル=赤い点かスコープ、マズル、グリップ、レーザー。マークスマン=マズル、レーザー。
  - 部品の名前(Optic_、MuzzleDevice_、Foregrip_、TacticalDevice_ など)で分けている。レールや台座は近いほうと一緒に出す。
  - 付けたものは、HUDの武器の名前の上に出る。今はまだ外せない(仮)。
  - 付けるのは WeaponSystem.TryAttach にまとめてある(あとでホストに頼む形にする)。
- 次にやること: 扉、壊れた壁の修理、アタッチメントを外す・付け替える。

## 作る順番
1. 試作1: 移動、視点切り替え、銃と剣、ゾンビ、ウェーブ(完了)
2. 試作2: 資材集め、クラフト、拠点の建築、罠
3. 試作3: 昼夜の切り替え、探索マップ、アイテム収集
4. 試作4: オンライン協力(2~4人)
5. 試作5: 敵と武器の追加、荒廃都市マップの作り込み、調整

## 作業のルール
- 1回の作業は小さくまとめ、終わるたびにUnityでコンパイルエラーがないか確認する。確認は、Unityをコマンドから起動して行う(例: `Unity -batchmode -quit -projectPath <プロジェクトのパス> -logFile -`)。Unityのパスはパソコンごとに違うので、最初に確認する。
- エラーや警告が出たら、直してから次に進む。
- 新しい機能を足すときは、既存のスクリプトの書き方(クラスの分け方、名前の付け方)に合わせる。
- 仮の見た目や仮の仕様は、コメントで「仮」と書いて残す。
- 会話は日本語。数字は普通に 1 2 3 と数える。
