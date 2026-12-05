---
title: "AAS の同期と保存"
description: "Advanced Avatar Settings で同期される Animator パラメーターと、3200 ビットの上限、同期レイアウト、AAS メニューでの命名、プロファイルへの保存条件を解説します。"
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "01935c2abc87"
---

Advanced Avatar Settings（AAS）を使うと、アバターのカスタム Animator パラメーターをほかのプレイヤーに同期できます。同期できるのはアバターで Advanced Avatar Settings が有効な場合に限られ、合計で 3200 ビットまで使えます。同期する浮動小数点値や整数値は 1 個につき 32 ビット、ブール値は最大 8 個をまとめて 8 ビット使います。上限に収まらないパラメーターはローカルにとどまります。色やジョイスティックのメニュー項目には接尾辞（`-r`／`-g`／`-b`、`-x`／`-y`／`-z`）付きのパラメーター名が必要です。プロファイルには、メニュー項目に対応するパラメーターだけが保存されます。

## 同期されるパラメーター

アバターを読み込むと、Animator パラメーターごとに `AvatarAnimatorManager.CreateParameterDefinition` が 1 回実行されます。同期レイアウトに含まれるには、アバターの `CVRAvatar` で Advanced Avatar Settings が有効（`avatarUsesAdvancedSettings`）で、パラメーター名が有効かつ `#` で始まらないことが必要です。また、`Trigger` や[コアパラメーター](/avatars/animator-parameters/)に該当せず、アニメーションカーブで制御されておらず、同期上限に収まる必要があります。

同期の可否は AAS メニューへの登録とは無関係です。コントローラーに残っている未使用のパラメーターも、条件を満たせば同期容量を消費します。Advanced Avatar Settings が無効なアバターでは、カスタムパラメーターは一切同期されません。

## ビット数の上限

`AvatarDefinitions` は次の上限と消費量を定義しています。

```csharp
public const int AAS_MAX_SYNCED_BITS = 3200;
public const int AAS_FLOAT_BIT_USAGE = 32;
public const int AAS_INT_BIT_USAGE = 32;
public const int AAS_BOOL_BYTE_BIT_USAGE = 8;
```

| パラメーターの型 | 消費量 |
| --- | --- |
| `Float` | 32 ビット |
| `Int` | 32 ビット |
| `Bool` | 8 個を 1 組とし、先頭の 1 個で 8 ビットを消費します。残り 7 個の消費量は `0` です。 |
| `Trigger` | 0（常にローカル） |

コントローラーに並んでいる順に、パラメーターを 1 個ずつ確認します。追加すると合計が 3200 ビットを超えるものは飛ばされ、ローカルにとどまります。それ以降でも、消費量の少ないパラメーターなら収まることがあります。たとえば、すでに確保した 1 バイトに空きがあれば、ブール値を追加できます。飛ばされたパラメーターについて警告は出ないため、上限には余裕を持たせてください。

## 同期レイアウト

セットアップが完了すると、ゲームは同期対象を浮動小数点型、整数型、ブール型の順に並べ、個々のパラメーターに同期用のインデックスを割り当てます。それぞれの初期値はペイロードにまとめられます。受信側が同じアバターから同じレイアウトを組み立てたことを確認できるよう、名前と型からレイアウトのハッシュも計算します。

アバターを使用しているプレイヤーのクライアントでは、同期対象に値を書き込むたびにペイロードが更新され、その項目に変更済みの印が付きます。送られるのは、レイアウトのハッシュを添えたペイロード全体か、変更された項目だけをインデックスで示した差分です。受信側はレイアウトのハッシュとサイズが自分のものに一致するときだけペイロード全体を受理し、差分は項目ごとに適用します。リモート側のアバターから変更が送り返されることはありません。

:::note[Coming in public-nightly]
ビルド 27128313（2026-12-03）以降、リモートアバターが使用者の最初のポーズと設定を待つ場合、受信側は待機中のアバターを非アクティブのままにし、セットアップも保留します。従来は一度アクティブにしてから非表示にしていました。待機中にペイロード全体が届いた場合は保持し、リモートアバターの読み込み完了をゲームが通知する前に、セットアップ中に検証します。適用するのはレイアウトのハッシュとサイズが一致した場合だけです。アバターはセットアップ前にアクティブになるため、コンポーネントやスクリプトの `Awake` と `OnEnable` は引き続き値の適用前に実行されます。ペイロードが拒否された場合も読み込み完了の通知は送られます。
:::

## AAS のメニュー項目とパラメーター名

セットアップ時に、ゲームはすべての `CVRAdvancedSettingsEntry` を読み込み、それぞれの `machineName` を基に、どの Animator パラメーターを操作するかを記録します。

| 項目の型 | Animator パラメーター |
| --- | --- |
| `MaterialColor` | `<machineName>-r`、`<machineName>-g`、`<machineName>-b` |
| `Joystick3D`、`InputVector3` | `<machineName>-x`、`<machineName>-y`、`<machineName>-z` |
| `Joystick2D`、`InputVector2` | `<machineName>-x`、`<machineName>-y` |
| その他（`Slider`、`Dropdown`、`Toggle` など） | `<machineName>` |

たとえば、`HairColor` というカラー選択項目を使うには、コントローラーに浮動小数点型の `HairColor-r`、`HairColor-g`、`HairColor-b` が必要です。`HairColor` というパラメーターを 1 個だけ用意しても、カラー選択項目から値は渡されません。

メニュー項目に対応するパラメーターには `IsAAS` が設定され、プロファイルへの保存対象になります。

## プロファイル

`GetAdditionalSettingsCurrent()` は、`CanSaveToProfile` が真のパラメーターをすべて取得します。

```csharp
public bool CanSaveToProfile => isValid && !isCore && !IsReadOnly && IsAAS;
```

保存されるのは、AAS のメニュー項目に対応する有効なパラメーターのうち、コアパラメーターでもアニメーションカーブで制御されるパラメーターでもないものです。スクリプト、ドライバー、OSC だけで操作するパラメーターも上限に収まれば同期されますが、プロファイルには保存されません。

プロファイルを読み込むと、`ApplyAdvancedSettingsFileProfile(values)` が保存された値ごとに `SetParameter` を呼び出し、`SendAdvancedAvatarUpdate(name, value, markChange: false)` でメニューに値を伝えます。`ApplyDefaultAASProfile()` も同じ方法で、アバターの初期値を適用します。

## アバターの同期情報を調べる

ツールや mod を作る場合は、`AvatarAnimatorManager` の 2 つの読み取り専用の値を参照できます。

| プロパティ | 意味 |
| --- | --- |
| `SyncedParameterCount` | 同期レイアウトに含まれるパラメーターの数です。 |
| `AasLayoutHash` | 同期レイアウトのハッシュです。同じアバターを使う 2 つのクライアントでは同じ値になります。 |

以前のゲームビルドでは、型ごとのカウンター（`AASBitUsage`、`AASSyncedFloatCount` など）と、変更の有無を示す単一のフラグが公開されていました。現在はこれらが廃止されています。
