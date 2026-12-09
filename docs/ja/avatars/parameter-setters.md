---
title: "パラメーターの書き込み"
description: "アバターの Animator パラメーターに実行時に書き込む全経路（OSC、AAS メニュー、プロファイル、パラメーターストリーム、Animator ドライバー、コンタクト、センサー、Lua、WASM）と、経路ごとの同期の可否を解説します。"
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "28064f39525c"
---

アバターのパラメーターに値を書き込む方法はいくつかあり、どの方法を使うかによって値が同期されるかどうかが決まります。大半の書き込み経路が最終的に呼び出す `AvatarAnimatorManager.SetParameter` は、コアパラメーターやアニメーションカーブで制御されるパラメーターへの書き込みを無視し、アバターを使用しているプレイヤーのクライアントでは、書き込んだ同期対象の値を AAS の同期ペイロードにも反映します。ローカルアバターの `PlayerSetup.ChangeAnimatorParam` は、この処理を呼び出したうえでメニューも更新します。コンタクト、センサー、WASM のように Unity の `Animator` に直接書き込む場合、変更は書き込みを行ったクライアントの Animator にとどまります。

## 書き込み経路 [#mechanisms]

| 仕組み | ゲーム内のコード | 書き込み処理 | 同期 |
| --- | --- | --- | --- |
| OSC `/avatar/parameters/<name>` | `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` | `ChangeAnimatorParam(..., OSC)` を呼び出します。整数値、浮動小数点値、ブール値を受け取り、引数なしのメッセージでは `1.0` を書き込みます。浮動小数点値はフェイストラッキングにも渡されます。詳しくは [OSC フェイストラッキング](/avatars/osc-face-tracking/)を参照してください。 | あり |
| AAS メニュー | `ABI_RC.Core.InteractionSystem.CVR_MenuManager`（Quick Menu）、`ABI_RC.Core.InteractionSystem.ViewManager`（Main Menu） | `ChangeAnimatorParam(..., QuickMenu)` または `ChangeAnimatorParam(..., MainMenu)` を呼び出します。 | あり |
| プロファイル | `ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager` | `ApplyAdvancedSettingsFileProfile` が保存された値ごとに `SetParameter` を呼び出します。 | あり |
| `CVRParameterStream` | `ABI.CCK.Components.CVRParameterStreamEntry` | `AvatarAnimator` を対象にすると、ローカルプレイヤー自身のアバターに限り `ChangeAnimatorParam` を呼び出します。それ以外の対象では、Unity の `Animator`、`CVRVariableBuffer`、またはスポーン可能なアイテムの値に書き込みます。[パラメーターストリーム](/avatars/parameter-streams/)を参照してください。 | `AvatarAnimator` を対象にした場合のみ |
| `CVRAnimatorDriver` | `ABI.CCK.Components.CVRAnimatorDriver` | ローカルアバターの Animator では `AvatarAnimatorManager.SetParameter` を呼び出します。それ以外の Animator では `Animator.SetFloat`／`SetInteger`／`SetBool` を直接呼び出します。 | ローカルアバターのみ |
| [Animator Driver のステートビヘイビア](/cck/state-behaviours/animator-driver) | `ABI.CCK.Components.AnimatorDriver` | ローカルアバターのメイン Animator では、ステートの開始時と終了時のタスクがメニューと同じ `PlayerSetup.ChangeAnimatorParam` を呼び出します。リモートアバターのコピーや、プロップとワールドの Animator には直接書き込みます。 | ローカルアバターのメイン Animator では同期し、それ以外では各クライアント内にとどまります。 |
| コンタクト（`ContactAnimator`） | `NAK.Contacts.ContactAnimator` | `Animator.SetFloat`、`SetInteger`、`SetBool` のいずれかでコンタクトの値を書き込みます。 | なし |
| センサー（`Sensor`） | `Koneko.Sensors.Sensor` | `Distance`、`BoxDistance`、符号付き距離や回転の成分、対象ごとの値を `Animator.Set*` で書き込みます。 | なし |
| Lua | `ABI_RC.API.Avatar` | `Avatar.SetParameter` は、ローカルアバターに対して `ChangeAnimatorParam` を呼び出し、リモートアバターに対しては `AvatarAnimatorManager.SetParameter` を呼び出します。後者の変更は呼び出したクライアント内にとどまります。[AvatarAPI](/lua/api/avatar-api#animator-parameters) を参照してください。 | ローカルアバターのみ |
| WASM | 名前空間 `WasmScripting.Bindings.UnityEngine` | スクリプトは、アクセスできる Animator に対して Unity の `Animator.SetBool`／`SetFloat`／`SetInteger`／`SetTrigger` を呼び出します。 | なし |

表で同期が「なし」となっている経路で書き込んだ値は、AAS のペイロードを経由しません。コンタクトとセンサーでは、通常すべてのクライアントで処理が動き、クライアントごとに値を計算するため、値を同期しなくても通常は問題ありません。

## 共通の書き込み処理 [#the-central-dispatcher]

```csharp
public void ChangeAnimatorParam(string parameterName, float value,
                                ParameterChangeSource source = ParameterChangeSource.Default)
{
    AnimatorManager.SetParameter(parameterName, value);
    if (source != ParameterChangeSource.QuickMenu)
        CVR_MenuManager.Instance.SendAdvancedAvatarUpdate(parameterName, value);
    if (source != ParameterChangeSource.MainMenu)
    {
        ViewManager.Instance.OnAdvancedAvatarUpdate(parameterName, value);
        AvatarSettingsPreview.Instance.OnLocalParameterChanged(parameterName, value);
    }
}
```

`ParameterChangeSource` には `Default`、`QuickMenu`、`MainMenu`、`OSC` のいずれかを指定します。この値を使うのは通知先のメニューを選ぶときだけで、変更元のメニューには同じ変更を通知しません。どの値を指定しても、パラメーターには `AvatarAnimatorManager.SetParameter` を介して書き込みます。

## 読み取り専用パラメーターの保護 [#read-only-protection]

Animator マネージャーの `SetParameter(name, value)` が値を書き込むのは、指定した名前のパラメーターが存在し、有効かつ書き込み可能な場合に限ります。

```csharp
if (Parameters.TryGetValue(name, out var p) && p.isValid && !p.IsReadOnly)
{
    ParameterChanged = true;
    SetParameter_Internal(p, value);
}
```

読み取り専用になるのは、アニメーションカーブで制御されるパラメーターと、25 個の[コアパラメーター](/avatars/animator-parameters/)です。以前のゲームビルドでは書き込めた `Swimming`、`AFK`、`IsAnimatorEnabled` も、現在はコアパラメーターに含まれます。ゲームがコアパラメーターを書き換えるときは、`AvatarAnimatorManager` の型付きプロパティを使って `MovementX = 1f` のように代入するため、このチェックは通りません。

## 書き込み時の同期処理 [#sync-side-effects]

`AvatarAnimatorManager` は浮動小数点値、整数値、ブール値の書き込み処理をオーバーライドしており、Animator への書き込み後に `OnParameterChangedFloat`／`Int`／`Bool` を発火させます。OSC はこのイベントを使って値を外部へ送信します。さらに、アバターを使用しているプレイヤーのクライアントでは、AAS の同期ペイロード内の該当スロットに値を反映し、変更済みとして記録します。名前が `#` で始まるローカル専用のパラメーター、トリガー、同期上限に収まらないパラメーター、Advanced Avatar Settings が無効なアバターのパラメーターには同期スロットがないため、ペイロードの更新は省略されます。トリガーがペイロードに書き込まれることはありません。同期レイアウトの構成は [AAS の同期と保存](/avatars/aas-bookkeeping/)で確認できます。

## 同じ値の再書き込みの省略 [#repeated-values-are-skipped]

ゲームは浮動小数点型、整数型、ブール型のパラメーターごとに、最後に書き込んだ値を保持します。クリップを差し替えた後などにゲームが Animator をリセットするまでは、Animator の現在値を確認せず、書き込む値が保持している値と同じなら処理を省略します。書き込みが省略された場合は変更イベントも発火せず、AAS のペイロードも更新しません。この間にコンタクト、センサー、Lua の `Animator` セッターで現在値が変わった場合も、`SetParameter`、`ChangeAnimatorParam`、Animator ドライバーでゲームが保持している値を再指定するだけでは、書き込みは行われません。トリガーはこの判定の対象外なので、書き込むたびに発火します。 2026.4.0 より前は、書き込みがすべて Animator に反映されていました。

## OSC からの書き込み [#osc-dispatch]

`OSCAvatarModule` は、値の型ごとにキューを一つ登録します。各キューではパラメーター名のハッシュで書き込み先を探し、`ChangeAnimatorParam` を呼び出すときに変更元として `ParameterChangeSource.OSC` を渡します。

```csharp
_avatarFloatParamQueue = OSCJobSystem.RegisterQueue(8192, payload =>
{
    if (AvatarAnimatorManager.ParametersHash.TryGetValue(payload.NameHash, out var p))
        PlayerSetup.Instance.ChangeAnimatorParam(p.name, payload.FloatValue, PlayerSetup.ParameterChangeSource.OSC);
});
```

ブール値は `1` または `0` に変換して渡します。mod から OSC で受け取った書き込みを監視するには、静的コールバック `OnIncomingAvatarFloatOSCParameter`、`OnIncomingAvatarIntOSCParameter`、`OnIncomingAvatarBoolOSCParameter`、`OnIncomingAvatarNullOSCParameter` を使います。
