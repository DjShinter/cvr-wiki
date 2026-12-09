---
title: "AAS の同期と保存"
description: "Advanced Avatar Settings の同期対象、3200 ビットの同期容量の配分、同期レイアウト、メニュー項目に対応するパラメーター名とプロファイルの保存条件を解説します。"
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "5ce2fa1c31f5"
---

アバターのカスタム Animator パラメーターをほかのプレイヤーと同期するには、Advanced Avatar Settings（AAS）を有効にする必要があります。同期に使えるのは全体で 3200 ビットです。浮動小数点型と整数型は 1 個につき 32 ビット、ブール型は最大 8 個を 1 組として 8 ビットを消費し、収まらないパラメーターの値はローカルクライアントにとどまります。AAS メニューのカラー選択やジョイスティックの項目には、対応する接尾辞（`-r`／`-g`／`-b`、`-x`／`-y`／`-z`）を付けたパラメーターが必要です。プロファイルに保存されるのは、メニュー項目に対応するパラメーターだけです。

## 同期対象のパラメーター [#which-parameters-sync]

アバターの読み込み時に、ゲームは Animator パラメーターごとに `AvatarAnimatorManager.CreateParameterDefinition` を 1 回呼び出します。同期レイアウトに加わるには、アバターの `CVRAvatar` で Advanced Avatar Settings が有効（`avatarUsesAdvancedSettings`）であり、パラメーター名が有効で `#` から始まらないことが条件です。さらに、`Trigger` 型でも[コアパラメーター](/avatars/animator-parameters/)でもなく、アニメーションカーブで制御されていないことと、同期上限に収まることが必要です。

AAS メニューに登録されているかどうかは同期の判定に関係しないため、コントローラーに残した未使用のパラメーターも、条件を満たせば同期容量を消費します。Advanced Avatar Settings を無効にしているアバターでは、カスタムパラメーターはどれも同期されません。

## 同期上限と消費量 [#bit-budget]

同期に使えるビット数の上限と、型ごとの消費量は `AvatarDefinitions` に定義されています。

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

ゲームはコントローラーに並んでいる順にパラメーターを 1 個ずつ確認し、追加すると合計が 3200 ビットを超えるものは同期対象から外してローカルにとどめます。途中で対象外になるパラメーターがあっても、後続のパラメーターの消費量が少なければ同期できます。たとえば、確保済みの 1 バイトに空きがあれば、そこにブール型のパラメーターを追加できます。上限を超えて対象外になっても警告は出ないため、同期容量には余裕を持たせます。

## 同期レイアウト [#sync-layout]

セットアップが完了すると、ゲームは同期対象のパラメーターを浮動小数点型、整数型、ブール型の順に並べ、同期用のインデックスを割り当ててから、既定値をペイロードに詰めます。受信側でも同じアバターから同じ同期レイアウトが作られたことを確認できるよう、パラメーター名と型からレイアウトのハッシュを計算します。

アバターを使用しているプレイヤーのクライアントは、同期対象のパラメーターに値が書き込まれるたびにペイロードを更新し、該当する項目を変更済みとして記録します。送信するのは、レイアウトのハッシュを添えたペイロード全体か、変更された項目だけをインデックスで示した差分です。受信側のクライアントは、レイアウトのハッシュとサイズが受信側で用意したものに一致する場合に限り、ペイロード全体を受け入れます。差分は項目ごとに適用し、リモートアバターで生じた変更を送信元に送り返すことはありません。

リモートアバターがそのアバターを使用しているプレイヤーの最初のポーズと設定を待つ場合、受信側では、非アクティブのままセットアップも保留します。待機中にペイロード全体が届くと、受信側はそれを保持し、読み込み完了を通知する前のセットアップ中に検証して、レイアウトのハッシュとサイズが一致した場合に限り適用します。アバターがアクティブになるのはセットアップ前なので、コンポーネントやスクリプトの `Awake` と `OnEnable` は引き続き値が適用される前に実行されます。ペイロードが検証を通らなかった場合でも、ゲームは読み込み完了を通知します。 2026.4.0 より前は、受信側が待機中にアバターをいったんアクティブにしてから非表示にしていました。

## AAS のメニュー項目とパラメーター名 [#aas-menu-entries-and-parameter-names]

セットアップ時にゲームはすべての `CVRAdvancedSettingsEntry` を読み込み、各項目が値を書き込む Animator パラメーターの名前を、その項目の `machineName` に基づいて記録します。

| 項目の型 | Animator パラメーター |
| --- | --- |
| `MaterialColor` | `<machineName>-r`、`<machineName>-g`、`<machineName>-b` |
| `Joystick3D`、`InputVector3` | `<machineName>-x`、`<machineName>-y`、`<machineName>-z` |
| `Joystick2D`、`InputVector2` | `<machineName>-x`、`<machineName>-y` |
| その他（`Slider`、`Dropdown`、`Toggle` など） | `<machineName>` |

たとえば、カラー選択項目の名前が `HairColor` なら、コントローラーに浮動小数点型の `HairColor-r`、`HairColor-g`、`HairColor-b` を用意します。接尾辞のない `HairColor` だけを宣言しても、その項目から値を受け取ることはできません。

メニュー項目が参照するパラメーターには `IsAAS` が設定され、プロファイルへの保存条件の一つを満たします。

## プロファイル [#profiles]

`GetAdditionalSettingsCurrent()` は、次の判定で `CanSaveToProfile` が真になるパラメーターをすべて集めます。

```csharp
public bool CanSaveToProfile => isValid && !isCore && !IsReadOnly && IsAAS;
```

プロファイルに保存できるのは、AAS のメニュー項目に対応する有効なパラメーターのうち、コアパラメーターに該当せず、アニメーションカーブでも制御されていないものに限ります。書き込み元がスクリプト、ドライバー、OSC だけのパラメーターは、同期上限に収まれば同期できますが、プロファイルには保存されません。

プロファイルの読み込み時には、`ApplyAdvancedSettingsFileProfile(values)` が保存されている値を一つずつ `SetParameter` で適用し、`SendAdvancedAvatarUpdate(name, value, markChange: false)` でその値をメニューにも通知します。`ApplyDefaultAASProfile()` は同じ手順でアバターの既定値を適用します。ゲームがこのメソッドを呼び出すのは、ローカルプレイヤーのアバターをセットアップするときだけです。

## アバターの同期情報 [#inspecting-an-avatar]

ツールや mod から同期情報を調べるには、`AvatarAnimatorManager` が公開する 2 つの読み取り専用プロパティを参照できます。

| プロパティ | 意味 |
| --- | --- |
| `SyncedParameterCount` | 同期レイアウトに含まれるパラメーターの数です。 |
| `AasLayoutHash` | 同期レイアウトのハッシュです。同じアバターを使う 2 つのクライアントでは同じ値になります。 |

以前のゲームビルドで公開されていた型ごとのカウンター（`AASBitUsage`、`AASSyncedFloatCount` など）と、変更の有無をまとめて示すフラグは廃止されました。
