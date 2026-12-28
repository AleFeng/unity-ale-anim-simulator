<p align="center">
  <img alt="GitHub Release" src="https://img.shields.io/github/v/release/AleFeng/unity-ale-anim-simulator?color=blue">
  <img alt="GitHub Downloads (all assets, all releases)" src="https://img.shields.io/github/downloads/AleFeng/unity-ale-anim-simulator/total?color=green">
  <img alt="Unity Version" src="https://img.shields.io/badge/Unity-2022.3%2B-black?logo=unity">
  <img alt="Unity Version" src="https://img.shields.io/badge/Unity-6000.3%2B-black?logo=unity">
  <img alt="GitHub Repo License" src="https://img.shields.io/badge/license-MIT-blueviolet">
  <img alt="GitHub Repo Issues" src="https://img.shields.io/github/issues/AleFeng/unity-ale-anim-simulator?color=yellow">
</p>

<p align="center">
  🌍
  <a href="./README.md">中文</a> |
  <a href="./README_EN.md">English</a> |
  日本語
</p>

<p align="center">
  📥
  <a href="#-インストール">インストール</a> |
  <a href="#-クイックスタート">クイックスタート</a> |
  <a href="Packages/com.ale.animsimulatorsystem/README_JA.md">詳細ドキュメント</a>
</p>

# Ale Anim Simulator System - アニメーションシミュレーターシステム
Ale Anim Simulator System は `Unity` 向けの **2D アニメーションシミュレータープラグイン**です。アーティストが **Spine / Live2D** で制作したアニメーション素材や、Unity 標準の `AnimationClip` を、カーソルで **クリック / ドラッグ / 回転 / 長押し** して遊べるインタラクティブコンテンツに変えます。
1 つの `AnimSimulatorConfig` アセットで、**背景とキャラクターのアセットパス、アクションリスト / スキンリスト / プログレスバーの UI プレハブ、レベルプログレスバーとアクションプログレスバー**をまとめて設定します。キャラクタープレハブ側では `AnimActionPlayer` で体の各所に「操作ポイント」を置き、ポイントごとにアニメーションアクションのまとまりを持たせます。レベルはアクションとスキンの**解放条件**、進行度の値はアクションの**再生条件**になり、グループ分けできるカスタム着せ替えと合わせて、育成 / インタラクションのひと回りが完成します。
**プランナー**向けです。設定はすべて Inspector と ScriptableObject で完結し、コードを書く必要はありません。アニメーションとスキンは常に**文字列の名前**で指定し、**3 つのバックエンドは同じ命名規則を使う**ため、同じアクション / スキングループの設定が Spine、Live2D、Unity 標準アニメーションのどれでも通用します。

![alt text](Packages/com.ale.animsimulatorsystem/Docs~/image-51.webp)

## 📜 目次
- [Ale Anim Simulator System - アニメーションシミュレーターシステム](#ale-anim-simulator-system---アニメーションシミュレーターシステム)
  - [📜 目次](#-目次)
  - [概要](#概要)
    - [プロジェクトの特徴](#プロジェクトの特徴)
    - [3 つのアニメーションバックエンド](#3-つのアニメーションバックエンド)
  - [💻 動作環境](#-動作環境)
    - [必須：Ale Toolkit](#必須ale-toolkit)
    - [その他](#その他)
  - [📦 インストール](#-インストール)
    - [UPM を使う（推奨）](#upm-を使う推奨)
    - [アニメーションバックエンドのランタイムをインストールする](#アニメーションバックエンドのランタイムをインストールする)
    - [デモ Sample のインポート（任意）](#デモ-sample-のインポート任意)
    - [その他の方法](#その他の方法)
  - [🚀 クイックスタート](#-クイックスタート)
    - [1. アニメーションバックエンドを有効にする](#1-アニメーションバックエンドを有効にする)
    - [2. 設定アセットを作成する](#2-設定アセットを作成する)
    - [3. キャラクタープレハブを作る](#3-キャラクタープレハブを作る)
    - [4. アニメーションアクションプレイヤーを配置する](#4-アニメーションアクションプレイヤーを配置する)
    - [5. シーンに組み込んで試す](#5-シーンに組み込んで試す)
    - [6. ランタイム API](#6-ランタイム-api)
  - [🖥️ ウェルカムウィンドウ](#️-ウェルカムウィンドウ)
  - [🧩 コンパイルマクロ](#-コンパイルマクロ)
  - [📖 詳細ドキュメント](#-詳細ドキュメント)
  - [📁 ディレクトリ構成](#-ディレクトリ構成)
  - [📄 ライセンス](#-ライセンス)

## 概要
Spine と Live2D が行うのはアニメーションの**再生**までです。「プレイヤーがキャラクターの頭に触れると、頭のアニメーションが手の動きに合わせて動く」といったインタラクションは、入力、レイキャスト、トラック、ブレンドウェイトから UI まで自分で組む必要があります。本プラグインは、この一連の流れを設定だけで使える形にまとめています：

1. **ポイントを置くだけで、コードは不要** —— `AnimActionPlayer` に `SphereCollider` を付ければ、キャラクター上の操作ポイントが 1 つできます。頭に置けば頭なで、スカートの裾に置けば裾めくりです。1 つのポイントにアクションをまとめて持たせ、プレイヤーがカーソルを重ねるとリストが自動で開きます。
2. **アニメーションが手の動きに付いてくる** —— ドラッグ / 回転 / 長押しの 3 操作は、カーソルの移動量、角度、押している時間を**アニメーションの再生進行度**に換算します。トリガーして最後まで流すのではありません。手を止めればアニメーションも止まり、手を戻せば逆向きに動きます。
3. **複数トラックの重ね合わせ** —— 呼吸、まばたき、待機ループと、プレイヤーが操作中のアクションを同時に再生できます。`EAnimTrack` の列挙値が大きいトラックが小さいトラックを上書きするので、操作の反応は常に基本ループより前面に出ます。どれだけ強くかぶせるかは**トラックのブレンドウェイト**（0~1）で調整します。
4. **育成ループがそのまま使える** —— レベルプログレスバー（経験値 → レベル → 解放）とアクションプログレスバー（蓄積 → 発動 → 消費）は、それぞれランタイムのロジックと UI を備えています。解放条件はビジュアルな条件システムで設定します。
5. **3 つのバックエンドを 1 つの設定で** —— アニメーション名とスキン名の命名規則が同じなので、バックエンドの切り替えは、キャラクタープレハブのアニメーションコントローラーコンポーネントを差し替えるだけです。

### プロジェクトの特徴
| 機能 | 説明 |
| --- | --- |
| 3 バックエンドの併存 | **Spine、Live2D、Unity 標準アニメーションは同じプロジェクトで同時に有効にできます**。どれを使うかは、キャラクタープレハブに `SpineAnimator`・`Live2DAnimator`・`UnityAnimator` のどれが付いているかで決まります。バックエンドに依存しない仕組み（ステートマシン、トラック再生スタック、時間管理、スキン一覧、フェード）はすべて抽象基底クラス `AnimatorBase` にあり、上位の `AnimActor` / `AnimActionPlayer` は具体的なバックエンドを意識しません。 |
| 4 種類のカーソル操作 | **クリック / ドラッグ / 回転 / 長押し**。後ろの 3 つは、カーソルの移動量、角度、押している時間をアニメーションの再生進行度に換算します（操作範囲、方向、ダンピング、回転角度の範囲、長押しの増減速度を設定できます）。ドラッグには決着しきい値も設定でき、超えれば自動で最後まで進み、超えなければ戻ります（2.16.0 から）。 |
| 操作ヒントのアニメーション | アクションを押すと、その操作タイプに応じた指のヒントが **1 回** 再生されます（2.7.0 から）。**向きはアクションの既存の設定に従います** —— ドラッグの矢印は `Action Direction` の角度で置かれ、回転は `Is Anti Clockwise` で時計回り / 反時計回りが決まります。プログレスバーによる自動再生ではヒントを出しません。 |
| UI 表示設定 | 画面右下の目のボタンを開くと、**UI / 操作ポイント / 操作ヒント**の表示の切り替えと不透明度を項目ごとに設定できます（2.8.0 から）。設定は `PlayerPrefs` に保存されます。UI をオフにした後は**画面のどこをクリックしても元に戻り**、そのクリックはキャラクターに渡りません。 |
| 3 種類のアクションプレイヤー | `Operate`（カーソルを重ねるとリストが開き、プレイヤーがスクロールして選ぶ）/ `Random`（**クリックのヒントがフェードインするだけで、クリックすると重みに従って 1 つを抽選する**）/ `ProgressBar`（クリックを受け付けず、プログレスバーが駆動する）。 |
| 複数トラックとブレンドウェイト | トラック番号 = `メイントラック × 10 + サブトラック`。**`EAnimTrack` の列挙値が大きいトラックが、小さいトラックを上書きします**。`Anim Track Blend Weight`（0~1、既定 1.0）が上書きの強さを決めます。Spine では `TrackEntry.Alpha`、Live2D では `CubismMotionController.SetLayerWeight`、Unity ではレイヤーミキサー入力の `SetInputWeight` に反映されます。 |
| レベルプログレスバー | 経験値 → レベル。レベルはアクションとスキンの解放条件になります。経験値カーブは**レベル帯**ごとに `Linear`（線形）/ `Exponent`（指数）の 2 種類の伸び方を設定できます。 |
| アクションプログレスバー | 進行度の値がしきい値に達すると、**進行度を消費してアクションを発動**します。再生方式は `Auto` / `Manual`、選択方式は `Select` / `Order` / `Random`。ほかにアクションごとの再生回数の上限と、プログレスバーの総量の上限があります。 |
| 解放条件システム | toolkit の `Ale.Condition` を利用しています。2 段階の AND / OR、グループと項目のそれぞれで反転が可能で、Inspector 上でそのまま編集できます。「レベルプログレスバー - レベル」「プログレスバー - 進行度の値」の 2 つの判定器が付属します。自分のゲームシステムをつなぐには `[ConditionEvaluator]` を付けたクラスを 1 つ書くだけでよく、本プラグインを変更する必要はありません。**解放はリアルタイム**で、プログレスバーの値が変わるとリストが再評価されます。 |
| グループ分けできる着せ替え | スキンはグループで設定します（上着 / ズボン / 髪 / 目 / アクセサリー…）。グループごとに最大選択数、必須かどうか、既定の項目を設定できます。Spine はスケルトン内の Skin を合成して組み合わせスキンにし（**重ね着可能**）、Live2D はパーツ ID の対応付け、Unity はオブジェクトの表示 / 非表示グループを使います。**スキン名の規則は共通**で、スキン名の欄にはそのキャラクターで使える名前のドロップダウンが自動で出ます。 |
| バーチャルスクロール UI | アクションリストとスキンリストは toolkit のバーチャルスクロール（オブジェクトプール + 見える範囲だけを描画）を使います。フォーカス中の項目は**厳密に中央**に置かれ、項目の間隔は `Row Pitch Scale`（行間倍率）で調整します。セルプレハブの高さを変える必要はありません。 |
| 表示名の多言語対応は任意 | アクション名 / スキン名 / プログレスバー名はすべて `TextValue` です。**プレーンテキストの項目は常に存在し**、Unity Localization の項目は追加分で、取得できないときは自動的にプレーンテキストに戻ります。`ATK_LOCALIZATION` を切っても表示名は失われません。 |
| セーブ機能を内蔵 | `SaveData()` / `LoadData()` で、レベル、進行度、アクションの再生済み回数、各キャラクターの着ている衣装をまとめて書き出し・読み込みできます。データは `JsonUtility` でそのままシリアライズできます。どこに、いつ保存するかは自由に決められます。 |
| アニメーションの遷移 | 3 つのバックエンドすべてで、アニメーションを切り替えるとポーズが滑らかにつながります。Unity バックエンドの遷移時間は `Unity Fade Duration` で設定します（既定 0.2 秒）。画像の差し替え、オン / オフの切り替え、反転を含むクリップは即座に切り替わります。 |
| UI を突き抜けない | ポップアップやボタンがキャラクターに重なっているとき、クリックとドラッグは UI が受け取ります。キャラクターは反応せず、アクションリストも開きません。UGUI 以外で作った UI は `IsUiCapturingInput` を設定してください。 |
| 現在のキャラクターを公開 | `AnimSimulatorManager.Instance.AnimActorCurrent`（読み取り専用）で、マネージャーが読み込んだ現在のキャラクターを直接取得できます。子オブジェクトを探す必要はありません。 |
| ロボットのデモ | Unity 標準アニメーションだけで作ったオリジナルの小さなロボットです。4 種類の操作、着せ替え、プログレスバー、自動ダンスがそろっていて、Spine や Cubism を入れなくても一通り体験できます。 |
| サードパーティのランタイム依存なし | 2.1.0 から DOTween に依存しません。フェード / 再生開始の遅延 / 単発再生の完了 / ループのランダム間隔は、すべて `ToolkitTween` で行います。Ale Toolkit 以外のランタイム依存はありません。 |
| ウェルカムウィンドウのウィザード | バックエンドのマクロをワンクリックで切り替え、**ランタイムがインストール済みかをその場で確認**できます。設定アセットの作成やドキュメントを開くショートカットもあります。画面の言語と `ATK_*` のグローバルマクロは、Ale Toolkit のウェルカムウィンドウに移動して設定します。 |

### 3 つのアニメーションバックエンド
| バックエンド | コンポーネント | 必要なランタイム | 導入方法 | このバックエンド固有の違い |
| --- | --- | --- | --- | --- |
| **Spine** | `SpineAnimator` | `com.esotericsoftware.spine.spine-unity`（+ `spine-csharp`） | git URL、Package Manager からインストール | アニメーションは**スケルトンデータから名前で直接検索**し、検索テーブルは不要。トラック数の制限なし。スキンはスケルトンデータの正式な要素で、ドロップダウンから選んで重ねられる。進行度制御は標準対応（`TrackEntry.TrackTime` を直接読み書き）。 |
| **Live2D** | `Live2DAnimator` | Cubism SDK for Unity（≥ Cubism 5 SDK R1 beta2） | **UPM パッケージではない**。[公式サイト](https://www.live2d.com/en/sdk/download/unity/)から `.unitypackage` をダウンロードして `Assets/Live2D/Cubism/` にインポート | モーションは**検索テーブルへの登録が必要**（Cubism には名前でモーションを探す API がない）。トラックを Cubism の**レイヤー**に対応付ける必要がある。「スキン」は設定で作るパーツ ID の対応表。進行度制御と逆再生は**フレームごとのサンプリング経路**を使う。 |
| **Unity 標準アニメーション** | `UnityAnimator` | なし | **エンジン内蔵**、インストール不要 | Playables で独自にアニメーショングラフを組むため、**AnimatorController は不要**。クリップは**検索テーブルへの登録が必要**。トラックはレイヤーミキサーの入力番号に自動で詰められ、手作業の対応付けは不要。「スキン」はオブジェクトの表示 / 非表示グループ + 任意のマテリアル / テクスチャ差し替え。進行度制御と逆再生は標準対応。2D スプライト / コマ送りアニメーション、3D モデル、UGUI に向いている。 |

> **Live2D が UPM で配れない理由**：公式は `.unitypackage` で配布しており、その中に専有の Cubism Core ネイティブライブラリが含まれます。オープンソースの `Live2D/CubismUnityComponents` リポジトリには `package.json` も Core もありません。そのため `package.json` の `dependencies` に書くことができず、手動でインポートするしかありません。幸い Cubism 5 SDK には `Live2D.Cubism` アセンブリ定義が同梱されているので、インポート後は本プラグインが自動的に参照します。

> 3 つのバックエンドの詳しい導入手順（URP での追加設定を含む）は、[詳細ドキュメント](#-詳細ドキュメント)の「アニメーションバックエンド」の章をご覧ください。

## 💻 動作環境
- `Unity 2022.3` 以降（`package.json` で宣言している最低バージョン。本リポジトリは `Unity 6000.3` で開発・保守しています）。
- アニメーションを再生するには、**少なくとも 1 つのアニメーションバックエンドを有効に**する必要があります。1 つも有効にしなくてもプラグインはコンパイルできますが、キャラクターのアニメーションは再生できません —— エディターの読み込み時にその旨が表示されます。
  - いちばん手軽なのは `ASS_UNITY_ANIM`（Unity 標準アニメーション）です。エンジン内蔵なので、チェックを入れるだけで使え、ランタイムのインストールは不要です。
- カーソル操作の入力（クリック / ドラッグ / 回転 / 長押し）には `com.unity.inputsystem` と `ATK_INPUT_SYSTEM` マクロが必要です。

### 必須：Ale Toolkit
本プラグインは **[Ale Toolkit](https://github.com/AleFeng/unity-ale-toolkit)**（`com.ale.toolkit`、**≥ 2.9.0**）の上に作られています。利用している基盤機能は次のとおりです：

| toolkit の機能 | プラグインでの用途 |
|---|---|
| `ToolkitMonoSingleton<T>` | `AnimSimulatorManager` のシングルトン基底クラス |
| `ToolkitAssets`（アドレスで読み込み） | キャラクター / 背景アセットの読み込み、生成、解放 |
| `ToolkitInputBinder` | カーソル移動 / 左ボタン / 右ボタンの入力バインド |
| `ToolkitTween` | フェード、再生開始の遅延、単発再生の完了、ループのランダム間隔など、すべての時間管理 |
| `UIUtility.WorldPosToUILocalPos` | アクションリストをキャラクターのワールド座標に合わせて配置 |
| `UiwFocusOrderList<,>` / `UiwVirtualOrderList<,>` | アニメーションアクションリストとスキンリストのバーチャルスクロール、フォーカス選択、行間倍率 |
| `TextValue` | アクション名 / スキン名 / プログレスバー名の表示テキスト（プレーンテキスト + 任意の多言語項目） |
| `Ale.Condition`（条件システム） | アニメーションアクションの解放条件：2 段階の AND / OR / NOT、インライン編集、拡張できる判定器 |
| `LocalizedFontEvent` | Demo プレハブのフォントを言語に合わせて切り替え |
| `DefineUtils` / `ToolkitEditorL10n` | 本プラグインのウェルカムウィンドウのマクロ切り替えと 3 言語の画面 |

toolkit は git URL / ローカルパスで配布されている（UPM レジストリにはない）ため、`package.json` の `dependencies` には書いていません。ご自身でインストールしてください。

> **最低バージョンは 2.9.0 です**：
> - **2.9.0** でトゥイーンのハンドルに `SetSpeed` が追加されました。`AnimatorBase.PlaybackRate` はこれを使って、時間管理とフェードを倍率に追従させています。このバージョン未満ではコンパイルできません。
> - **1.7.3** で `ToolkitTween` に汎用の float トゥイーン `To()` が追加されました。本プラグインは Spine の `Skeleton.A` と Live2D の `CubismRenderController.Opacity` をこれで補間します —— どちらも `UnityEngine.Object` ではないため、toolkit のそれまでの固定チャンネルのどれにも載りません。
> - **1.7.5** で順序付きバーチャルリストの**行間とセルの高さが分離**され（行間倍率 `rowPitchScale` を追加）、セルのピボットが上端から中央に変わりました。後者はアクションリストの表示の修正です。フォーカス拡大カーブでフォーカス中の項目が拡大されるとき、上端ピボットでは下方向にしか大きくならず、見た目の中心がフォーカス線より `(倍率 − 1) × 行間 / 2` 低くなっていました。このバージョン未満でもプラグインはコンパイル・実行できますが、アクションリストの項目間隔は調整できず、フォーカス中の項目は中央線からずれます。
> - **1.7.7** で順序付きバーチャルリストに `reverseContentOrder`（逆順の並び）と `reverseScrollDirection`（ホイール逆方向）が追加されました。アクションリストの逆順表示は、2.3.1 から前者が担当しています —— それ以前は本プラグインがデータ配列を逆にして実現していたため、「何番目」がデータ層と設定で逆の意味になっていました。このバージョン未満でもプラグインはコンパイル・実行できますが、アクションリストは設定どおりの順で表示されます。
> - **1.7.8** で、フォーカス型リストが「停止時には必ずいずれかの項目にぴったり合う」ようになりました。`snapAfterDrag`（ドラッグ後の吸着、既定でオン）を追加し、ホイールを「`Scroll Sensitivity` の固定ピクセル移動」から**整数項目単位の移動**（`wheelRowsPerNotch`、既定は 1 ノッチ 1 項目）に変更しています。2 つの項目の間で止まると選択項目があいまいになり、フォーカス拡大カーブによって上下の 2 項目が半分拡大された状態になります。また、ホイールのピクセル移動量は行間と重複するデータで、手作業で一致させる必要がありました —— 行間はセルの高さ × 行間倍率で自動計算されるため、両者が違えば必ず途中で止まります。このバージョン未満でもプラグインはコンパイル・実行できますが、ドラッグを離した位置でそのまま止まり、`Scroll Sensitivity` は自分で行間と同じ値にする必要があります。

> **`ToolkitMonoSingleton` の挙動について**：`Instance` は**自動生成されません**。`AnimActionPlayer` などが登録できるように、シーンに `AnimSimulatorManager` コンポーネントを先に置いておく必要があります。ない場合は黙って失敗するのではなく、はっきりした警告が出ます。

### その他
プラグインは **TextMeshPro** にも依存します（プログレスバーのレベル数字と 3 か所の表示名テキストに `TMP_Text` を使います。Unity 6 では `com.unity.ugui` に内蔵されています）。

> **2.1.0 から DOTween に依存しません**。以前は必須の依存で、入っていないとフェード、単発再生の完了、ループのランダム間隔、再生開始の遅延の 4 つが**何も言わずに失敗**していました（そのためキャラクターがいつまでも表示されません）。現在はすべて `ToolkitTween` に置き換え、サードパーティのランタイム依存はゼロになりました。

## 📦 インストール

> ⚠️ **本プラグインは共通基盤パッケージ [`com.ale.toolkit`](https://github.com/AleFeng/unity-ale-toolkit) に依存します。必ず先にそれを入れてから、本プラグインを入れてください。** Unity Package Manager は `package.json` の `dependencies` に git URL を書くことに対応していないため自動取得できず、**順番を入れ替えることはできません**。下と同じ方法で先に toolkit をインストールしてください：`https://github.com/AleFeng/unity-ale-toolkit.git?path=/Packages/com.ale.toolkit`。入れ忘れたり順番が逆だったりすると、`Ale.Toolkit.*` が見つからないといったコンパイルエラーになります —— toolkit を追加して再コンパイルを待てば直ります。本プラグインの再インストールは不要です。

### UPM を使う（推奨）
`Window > Package Manager` → 左上の `+` → `Install package from git URL...` → 貼り付け：

```
https://github.com/AleFeng/unity-ale-anim-simulator.git?path=/Packages/com.ale.animsimulatorsystem
```

この方法では `main` の最新コミットが入ります。**バージョンを固定するには、URL 全体のいちばん末尾に `#<tag>` を付けます**（必ず `?path=` の後ろに置いてください）：

```
https://github.com/AleFeng/unity-ale-anim-simulator.git?path=/Packages/com.ale.animsimulatorsystem#2.18.1
```

利用できるタグは [Releases](https://github.com/AleFeng/unity-ale-anim-simulator/releases) をご覧ください。

### アニメーションバックエンドのランタイムをインストールする
プラグイン本体の後に、アニメーションバックエンドのランタイムもインストールする必要があります。ないとキャラクターのアニメーションを再生できません。3 つのバックエンドは**同時に有効にできます**。インストール後、[ウェルカムウィンドウ](#️-ウェルカムウィンドウ)で対応するマクロにチェックを入れてください。

**Unity 標準アニメーション**：エンジン内蔵のためインストール不要です。`ASS_UNITY_ANIM` にチェックを入れるだけです。ランタイムが必要なのは以下の 2 つのバックエンドだけです。

**Spine**（3 つのパッケージはすべて `Add package from git URL...` で追加します。`#4.2` はブランチ名で、プロジェクトで使う Spine のバージョンに合わせて変えてください）：

| パッケージ | git URL |
|---|---|
| `com.esotericsoftware.spine.spine-csharp` | `https://github.com/EsotericSoftware/spine-runtimes.git?path=spine-csharp/src#4.2` |
| `com.esotericsoftware.spine.spine-unity` | `https://github.com/EsotericSoftware/spine-runtimes.git?path=spine-unity/Assets/Spine#4.2` |
| `com.esotericsoftware.spine.urp-shaders` | `https://github.com/EsotericSoftware/spine-runtimes.git?path=spine-unity/Modules/com.esotericsoftware.spine.urp-shaders#4.2` |

`spine-unity` は `spine-csharp` に依存するので、両方とも入れてください。**URP プロジェクトでは `urp-shaders` も必要**です。ないと URP で Spine のマテリアルが表示されません。

**Live2D**：[公式ダウンロードページ](https://www.live2d.com/en/sdk/download/unity/)から Cubism SDK for Unity をダウンロードし（**Unity のバージョンで選びます：6000.0 以降は 5-r.5、2022.3 は 5-r.4.1**。5-r.5 は 2022.3 ではコンパイルできません）、`.unitypackage` を `Assets/Live2D/Cubism/` にインポートします。インポートが終わったら**プロジェクトを閉じて開き直してください**（公式の指示です）。

> ⚠️ **5-r.5 を使う場合、URP プロジェクトにはさらに 3 つの必須設定があります。どれも欠かせず、欠けてもエラーは出ません**：レンダーパイプラインアセットの Renderer List に `CubismURPRenderer.asset` を入れて **Default にする**（そうしないとモデルがまったく表示されません）。**HDR Precision を 64 Bits にする**（32 ビットのカラーフォーマットにはアルファチャンネルがなく、モデル以外の**画面全体が真っ黒**になります）。モデルより**後ろ**に描く必要があるもの（背景など）は**不透明キュー**を使う（Cubism の描画パスは通常の透明キューより前に実行されるため、そうしないとモデルを覆ってしまいます）。3 つの原因と対処は、[詳細ドキュメント](#-詳細ドキュメント)の「URP プロジェクトで必須の 3 つの設定」をご覧ください。

### デモ Sample のインポート（任意）
インストール後、Package Manager で本パッケージを選び → `Samples` → **Anim Simulator System Demo**（設定アセット `AnimSimulatorConfig` + マネージャープレハブ + 多言語テーブル + UI サンプルシーン）をインポートし、サンプルシーンを開いて Play すれば体験できます。まっさらなプロジェクトでは、このほかに Addressables / Input System / Localization の導入、URP の使用、`ATK_ADDRESSABLE` と `ATK_INPUT_SYSTEM` の有効化、TMP 基本リソースのインポート、サンプルの Addressables への登録が必要です。一覧は[詳細ドキュメントの「サンプルシーン」](Packages/com.ale.animsimulatorsystem/README_JA.md#サンプルシーン)にあります。
- `AnimSimulatorSystemDemo_Unity.unity`：**いちばん早く始められます**。Unity 標準アニメーションだけを使い、Spine や Cubism のインストールは不要です。`ASS_UNITY_ANIM` を有効にするだけです。
- `AnimSimulatorSystemDemo_Spine.unity`：Spine ランタイム（URP プロジェクトでは `urp-shaders` も）と `ASS_SPINE` が必要です。
- `AnimSimulatorSystemDemo_Live2D.unity`：Live2D Cubism SDK と `ASS_LIVE2D` が必要で、URP プロジェクトでは上の 3 つの必須設定も行ってください。

インポート先：`Assets/Samples/Anim Simulator System/<バージョン>/Anim Simulator System Demo/`。

> Sample は `Assets` の下に**コピー**されるので、あなたのプロジェクトのアセットになります。自由に変更でき、パッケージの更新で上書きされることはありません。逆に、パッケージ本体は `Packages/com.ale.animsimulatorsystem/` にあります。ゲームのアセットをそこに入れないでください。

### その他の方法
リポジトリをダウンロードして、`Packages/com.ale.animsimulatorsystem` フォルダーをまるごとプロジェクトの **`Packages/` ディレクトリ**（`Assets/` ではありません）にコピーする方法もあります —— Unity が自動的にローカルパッケージとして認識します。

インストールに成功すると、メニューバーに **`Tools → Ale Toolkit → Anim Simulator System`** が現れます。また Unity のセッションで最初に開いたときには、**ウェルカムウィンドウ**が自動で表示されます。

## 🚀 クイックスタート
以下は最短の使い方です。**詳しい設定の説明とトラブルシューティングは[詳細ドキュメント](#-詳細ドキュメント)をご覧ください**。完成品をすぐ見たい場合は、上の手順で Demo をインポートしてサンプルシーンを開いてください。

### 1. アニメーションバックエンドを有効にする
ウェルカムウィンドウ（`Tools > Ale Toolkit > Anim Simulator System > Welcome`）を開き、「プラグインサポート（マクロ）」欄で `ASS_SPINE`・`ASS_LIVE2D`・`ASS_UNITY_ANIM` のいずれかにチェックを入れ、Unity の再コンパイルを待ちます。前の 2 つは対応するランタイムのインストール状態が表示され、検出できない状態でチェックすると先に確認が出ます。`ASS_UNITY_ANIM` はエンジン内蔵なので、インストール状態はありません。

### 2. 設定アセットを作成する
```
Project パネルで右クリック > Create > Ale > AnimSimulator System > AnimSimulator Config
```
（ウェルカムウィンドウの「設定アセットを作成」をクリックしても作れます。Demo の `Config/AnimSimulatorConfig` をコピーして編集してもかまいません。）

作成したら、まず 2 つのアセットフォルダーのパスを自分のプロジェクトのものに変えてください —— **この 2 つのフォルダーに置いたプレハブだけが読み込めます**。入力するのは Addressable アドレスの接頭辞で、`/` で終わります。フォルダーは先に Addressables に登録しておく必要があり、登録時にアドレスを変えていなければ、接頭辞は `Assets` で始まるフォルダーのパスです：

- `ActorAddressableFolder`：キャラクター。例：`Assets/ProductAssets/AnimSimulator/Actors/`
- `BackgroundAddressableFolder`：背景。例：`Assets/ProductAssets/AnimSimulator/Backgrounds/`

### 3. キャラクタープレハブを作る
Spine / Live2D の公式の手順でアニメーション素材を Unity にインポートしてプレハブにします（Unity 標準アニメーションを使う場合は、`Animator` の付いたオブジェクトと `AnimationClip` がいくつかあれば十分です）。その後：

- モデルのオブジェクトに **`SpineAnimator`**・**`Live2DAnimator`**・**`UnityAnimator`** のいずれかを付け、ステートデータの一覧（ステート名 → そのステートで再生するアニメーションのまとまり）を設定します。Live2D と Unity では「検索テーブル」の入力も必要です。
- プレハブの**ルートオブジェクト**に **`AnimActor`** を付け、上のアニメーションコントローラーを `Animator` 欄にドラッグします（通常は自動で見つかります）。
- プレハブを、手順 2 で設定したキャラクターフォルダーに入れます。

### 4. アニメーションアクションプレイヤーを配置する
`AnimActionPlayer` プレハブ（Demo の `Assets/UI/AnimActionPlayer/`）をキャラクタープレハブにドラッグし、操作させたい位置に置いて、`SphereCollider` の `Radius` で操作範囲を調整します。次に 3 つのことを設定します：

- `Anim Action Player Type` で `Operate`（カーソルを重ねるとアクションリストが開く）か `Random`（クリックでランダムに 1 つ再生）を選びます。
- `Anim Actions` の `+` を押してアクションを追加し、`Action Name`（設定内部で使う識別名）と `Ui Display Action Name`（プレイヤーに見える名前）を入力します。
- `Action Operation Type`（`Click` / `Drag` / `Rotate` / `Press`）を選び、`Anim Name` に**アニメーション制作時に付けた名前**（例：`dress-up`）を入力します —— 3 つのバックエンドは同じ命名規則を使います。

### 5. シーンに組み込んで試す
シーンに GameObject を新規作成し、`AnimSimulatorManager` コンポーネントを追加して、設定アセットを `Anim Simulator Config` 欄にドラッグします。次に `Ui Canvas`、`Ui Canvas Group` と 3 つの UI ルートノード（アクションリスト / スキングループリスト / プログレスバービュー）をつなぎます。`Player Camera` を空にするとメインカメラを使います。Demo の設定済み `AnimSimulatorManagerBase` プレハブをそのまま使うのがいちばん簡単です。

設定をすぐ確かめたい場合は、`Auto Start Test` にチェックを入れ、`Test Actor Name` にキャラクターフォルダーから見たプレハブの相対パス（例：`Actor_Test_1/Actor_Test_1`）を入力して Play すると（`Test Actor Reference` が設定されている場合はそちらが優先されるので、先に空にしてください。Demo のプレハブでは設定済みです）、シミュレーターが自動で開始してそのキャラクターを読み込みます。ビルド後も有効なので、本番ではチェックを外してください。

### 6. ランタイム API
本番では自分のゲームコードから操作します。`Instance` は**自動生成されない**ので、シーンに `AnimSimulatorManager` が先に存在している必要があります。

```csharp
using Ale.AnimSimulatorSystem;

// 開始：キャラクターを読み込み（背景は | で区切って指定可）、UI とキャラクターをフェードインする
// 名前は各アセットフォルダーからの相対パスで、.prefab 拡張子は付けない
AnimSimulatorManager.Instance.StartAnimSimulatorWithParam(
    "Actor_Test_1/Actor_Test_1|Backgrounds_Forest_1/Backgrounds_Forest_1");

// 進行度を変える：正の値で増加、負の値で減少。レベルプログレスバーは経験値カーブに従って自動でレベルアップし、解放が行われる
AnimSimulatorManager.Instance.ModifyProgressBars("动作进度-心情", 10f);   // 动作进度-心情：デモのアクションプログレスバー「気分」

// 進行度を読む：レベルバーはレベル、どのプログレスバーも現在の進行度の値を取れる
AnimSimulatorManager.Instance.TryGetLevel("熟练度-打量", out int level);   // 熟练度-打量：デモのレベルバー「観察の熟練度」
AnimSimulatorManager.Instance.TryGetProgressValue("动作进度-心情", out float value);

// 終了：UI とキャラクターをフェードアウトする。読み込んだキャラクターと背景は既定で解放（false を渡すと保持）
AnimSimulatorManager.Instance.StopAnimSimulator();
```

> 例のプログレスバー名は Demo の `AnimSimulatorConfig` のものです。自分で設定した名前に置き換えてください。**名前が見つからない場合は必ず失敗と判定されます**（黙って成功扱いにはしません）。打ち間違いにははっきりした警告が出ます。

## 🖥️ ウェルカムウィンドウ
プラグインの入口をまとめたパネルで、アニメーションバックエンドのマクロ切り替えといくつかのショートカットがあります。Unity のセッションで最初の 1 回だけ自動で表示されます（フッターの「起動時に自動表示」をオフにできます）。いつでも手動で開けます：

```
Tools > Ale Toolkit > Anim Simulator System > Welcome
```

ヘッダーの下は上から順に：**「Ale Toolkit 設定を開く」へのリンク**、**クイック操作**（設定アセットを作成 / 使用ドキュメントを見る。後者は画面の言語に合わせて中国語版・英語版・日本語版を開きます）、**デモサンプル**（[サンプルを Addressables に登録]。`ATK_ADDRESSABLE` が有効で Addressables がインストール済みの場合のみ表示）、**プラグインサポート（マクロ）**（`ASS_SPINE` / `ASS_LIVE2D` / `ASS_UNITY_ANIM` のワンクリック切り替え。前の 2 つは対応するランタイムがインストール済みかをその場で確認します）、**起動時に自動表示**。

> **画面の言語と任意依存の `ATK_*` マクロはプロジェクト全体の設定で、Ale Toolkit のウェルカムウィンドウ（`Tools > Ale Toolkit > Welcome`）で設定します。** このウィンドウの上部に移動ボタンがあります。言語の切り替えはエディターの画面の文言にだけ影響し、ランタイムコンテンツのローカライズとは関係ありません。

## 🧩 コンパイルマクロ
以下のマクロはすべて**プロジェクト全体の手動スイッチ**です（`Player Settings > Scripting Define Symbols` に書き込まれ、2 つのウェルカムウィンドウが代わりに読み書きします）。プラグインの asmdef の `versionDefines` は空にしてあります —— 自動検出と手動スイッチが併存すると「パッケージを入れると強制的にオンになり、スイッチでオフにできない」ことになるため、手動スイッチだけで決めます。

| マクロ | 管理元 | 必要なランタイム | 有効でないときの影響 |
|---|---|---|---|
| `ATK_LOCALIZATION` | Ale Toolkit ウェルカムウィンドウ<br/>（`Tools > Ale Toolkit > Welcome`） | `com.unity.localization` | `TextValue` はプレーンテキストの項目だけになり、多言語項目はコンパイルされない |
| `ATK_TMP` | 同上 | `com.unity.ugui` に内蔵 | toolkit のローカライズ対応フォントコンポーネントはコンパイルされない |
| `ATK_INPUT_SYSTEM` | 同上 | `com.unity.inputsystem` | カーソル操作の入力（クリック / ドラッグ / 回転 / 長押し）が使えない |
| `ATK_ADDRESSABLE` | 同上 | `com.unity.addressables` | キャラクター / 背景をアドレスで非同期読み込みできない（警告を出して `Resources` に切り替える） |
| `ASS_SPINE` | 本プラグインのウェルカムウィンドウ<br/>（`Tools > Ale Toolkit > Anim Simulator System > Welcome`） | `com.esotericsoftware.spine.spine-unity` | `SpineAnimator` はコンパイルされず、Spine アニメーションの再生と着せ替えが使えない |
| `ASS_LIVE2D` | 同上 | Cubism SDK for Unity | `Live2DAnimator` はコンパイルされず、Live2D モーションの再生と着せ替えが使えない |
| `ASS_UNITY_ANIM` | 同上 | なし（エンジン内蔵） | `UnityAnimator` はコンパイルされず、Unity 標準アニメーションの再生と着せ替えが使えない |

`ASS_` は本プラグイン独自の接頭辞です（= AnimSimulatorSystem）。**3 つのバックエンドマクロは同時に有効にできます**。互いに排他ではありません。マクロを切り替えた後は、Unity の再コンパイルが終わると反映されます。

> **2.2.0 から、`ATK_LOCALIZATION` を切っても表示名は失われません。** 以前はアクション名 / スキン名 / プログレスバー名が「同じ名前のフィールドの型がマクロによって `LocalizedString` と `string` で入れ替わる」作りだったため、マクロを切り替えるとデータが失われました。現在はすべて `TextValue` です —— プレーンテキストの項目は**常に存在し**、多言語項目は追加分です。マクロを切ってもローカライズのテーブル参照をしなくなるだけで、プレーンテキストはそのまま表示されます。
>
> ただし逆方向には注意が必要です：**マクロがオフの状態で保存したアセットは、多言語項目が破棄されます**（その間このフィールドはシリアライズされないためです）。これはマクロで切り分けているすべてのフィールドに当てはまり、3 つのバックエンドマクロ（`ASS_SPINE` / `ASS_LIVE2D` / `ASS_UNITY_ANIM`）も同じです —— オフの状態でキャラクタープレハブを保存すると、そのバックエンドの設定が失われます。

> 2.0.0 からアップグレードしたプロジェクトでは、`ASS_SPINE` の旧名は `HAS_SPINE` です。本プラグインは Player Settings を**自動では書き換えません**（`HAS_SPINE` を定義するプラグインと上書きし合い、エディターが再コンパイルを繰り返すことになるためです）。ウェルカムウィンドウで `ASS_SPINE` にご自身でチェックを入れてください。

## 📖 詳細ドキュメント
この README は全体の紹介とクイックスタート用です。**完全な使い方の説明** —— 3 つのバックエンドの導入手順、各設定項目の意味、UI プレハブの作り方とトラブルシューティング、実行中の自己診断コードなど —— は、プラグイン内のドキュメントをご覧ください：

👉 **[Packages/com.ale.animsimulatorsystem/README_JA.md](Packages/com.ale.animsimulatorsystem/README_JA.md)**

主な章：

- [クイック入門](Packages/com.ale.animsimulatorsystem/README_JA.md#クイック入門) — サンプルシーンから、最初の操作できるキャラクターまで
- [アニメーションバックエンド](Packages/com.ale.animsimulatorsystem/README_JA.md#アニメーションバックエンド) — [Spine の導入](Packages/com.ale.animsimulatorsystem/README_JA.md#spine-の導入) / [Live2D の導入](Packages/com.ale.animsimulatorsystem/README_JA.md#live2d-の導入) / [Unity Animator の導入](Packages/com.ale.animsimulatorsystem/README_JA.md#unity-animator-の導入)：ランタイムのインストール、キャラクタープレハブ、ステートとアニメーション、スキン、それぞれの使用上の制約
- [システム設定](Packages/com.ale.animsimulatorsystem/README_JA.md#システム設定) — `AnimSimulatorConfig` のアセットパス、アクションリスト / スキンリスト / プログレスバーの UI スタイルの差し替え
- [アニメーションシミュレーターの使い方](Packages/com.ale.animsimulatorsystem/README_JA.md#アニメーションシミュレーターの使い方) — キャラクタープレハブ、スキングループ、アニメーションアクションプレイヤー、アクションの全項目、解放条件
- [トラックとブレンドウェイト](Packages/com.ale.animsimulatorsystem/README_JA.md#トラックとブレンドウェイト) — 上書きの優先順位のルールと、3 つのバックエンドそれぞれでの反映先と限界
- [アニメーションアクションリスト UI の作成とトラブルシューティング](Packages/com.ale.animsimulatorsystem/README_JA.md#アニメーションアクションリスト-ui-の作成とトラブルシューティング) — プレハブの構成、6 つの設定の要点、症状別の早見表、実行中の自己診断コード

その他：

- [アート素材の規格](Packages/com.ale.animsimulatorsystem/Docs~/ArtAssets/AnimSimulatorSystemArtAssets.md)（中国語） — 背景 / 顔アイコン / キャラクター / エフェクト / 音声 / アイコンの形式、サイズ、レイアウトの要件
- [更新履歴](Packages/com.ale.animsimulatorsystem/CHANGELOG.md)（中国語） — バージョンごとの変更、互換性のない変更、アップグレード時の注意

## 📁 ディレクトリ構成
```
Packages/com.ale.animsimulatorsystem/     ← パッケージのルート
├── package.json  CHANGELOG.md  README.md   ← 詳細な使用ドキュメント（README_EN.md / README_JA.md もある）
├── Runtime/
│   ├── AnimSimulatorManager.cs   メインの流れと子コンポーネント管理（シングルトン）、プログレスバーの読み書き、条件の通知
│   ├── AnimSimulatorSaveData.cs  一括セーブのデータ
│   ├── AnimSimLog.cs             共通ログ
│   ├── Animator/                 AnimActor / AnimActionPlayer / AnimatorBase / AnimData
│   │                             + SpineAnimator / Live2DAnimator / UnityAnimator / AnimTrackOrdinal
│   ├── Attributes/               スキン名ドロップダウンの属性マーカー
│   ├── Condition/                解放条件の判定器（レベルプログレスバー - レベル / プログレスバー - 進行度の値）
│   ├── Config/                   AnimSimulatorConfig（ScriptableObject）
│   └── UI/                       AnimActionList（アクションリスト）/ AnimActorSkinList（スキンリスト）
│                                 / ProgressBar（レベルバー + アクションバー）/ DisplayConfig（表示設定パネル）
│                                 / AnimLocale（言語切り替えの通知）
├── Editor/
│   ├── AnimSimulatorWelcomeWindow.cs   ウェルカムウィンドウ
│   ├── AnimSimulatorDefines*.cs        ASS_ マクロの切り替えとランタイムの検出
│   ├── AnimSkinNameDrawer.cs           スキン名ドロップダウンの描画
│   ├── Addressables/                   デモサンプルを Addressables に登録
│   └── L10n/                           ウェルカムウィンドウの 3 言語対応
├── Tests/              PlayMode テスト
├── Docs~/              ドキュメントの画像と、ArtAssets/ アート素材の規格
└── Samples~/Demo/      デモ Sample（設定アセット + マネージャープレハブ + 多言語テーブル + UI サンプルシーン）
```

## 📄 ライセンス
本プロジェクトは [MIT License](LICENSE) のオープンソースで、商用・非商用を問わず自由に利用できます。
