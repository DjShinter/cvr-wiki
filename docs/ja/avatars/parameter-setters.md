---
title: "パラメーターの書き込み"
description: "実行時にアバターの Animator パラメーターを書き換える経路（OSC、AAS メニュー、プロファイル、パラメーターストリーム、Animator ドライバー、コンタクト、センサー、Lua、WASM）と、どの経路で値が同期されるかを解説します。"
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "5d923478d984"
---

アバターのパラメーターには複数の書き込み経路があり、値が同期されるかどうかは経路によって決まります。大半の経路で使われる `AvatarAnimatorManager.SetParameter` は、コアパラメーターとアニメーションカーブで制御されるパラメーターへの書き込みを無視します。アバターを使っているプレイヤーのクライアントでは、書き込んだ値を AAS の同期ペイロードにも反映します。ローカルアバターでは、`PlayerSetup.ChangeAnimatorParam` がこの処理を呼び出し、メニューも更新します。コンタクト、センサー、WASM のように Unity の `Animator` を直接操作する経路では、ローカル側の Animator だけが変わります。

## 書き込み経路

| 仕組み | ゲーム内のコード | 書き込み処理 | 同期 |
| --- | --- | --- | --- |
| OSC `/avatar/parameters/<name>` | `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` | `ChangeAnimatorParam(..., OSC)` を呼び出します。整数値、浮動小数点値、ブール値を受け取り、引数なしのメッセージでは `1.0` を書き込みます。浮動小数点値はフェイストラッキングにも渡されます。詳しくは [OSC フェイストラッキング](/avatars/osc-face-tracking/)を参照してください。 | あり |
| AAS メニュー | `ABI_RC.Core.InteractionSystem.CVR_MenuManager`（Quick Menu）、`ABI_RC.Core.InteractionSystem.ViewManager`（Main Menu） | `ChangeAnimatorParam(..., QuickMenu)` または `ChangeAnimatorParam(..., MainMenu)` を呼び出します。 | あり |
| プロファイル | `ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager` | `ApplyAdvancedSettingsFileProfile` が保存された値ごとに `SetParameter` を呼び出します。 | あり |
| `CVRParameterStream` | `ABI.CCK.Components.CVRParameterStreamEntry` | `AvatarAnimator` を対象にすると、ローカルプレイヤー自身のアバターに限り `ChangeAnimatorParam` を呼び出します。それ以外の対象では、Unity の `Animator`、`CVRVariableBuffer`、またはスポーン可能なアイテムの値に書き込みます。[パラメーターストリーム](/avatars/parameter-streams/)を参照してください。 | `AvatarAnimator` を対象にした場合のみ |
| `CVRAnimatorDriver` | `ABI.CCK.Components.CVRAnimatorDriver` | ローカルアバターの Animator では `AvatarAnimatorManager.SetParameter` を呼び出します。それ以外の Animator では `Animator.SetFloat`／`SetInteger`／`SetBool` を直接呼び出します。 | ローカルアバターのみ |
| コンタクト（`ContactAnimator`） | `NAK.Contacts.ContactAnimator` | `Animator.SetFloat`、`SetInteger`、`SetBool` のいずれかでコンタクトの値を書き込みます。 | なし |
| センサー（`Sensor`） | `Koneko.Sensors.Sensor` | `Distance`、`BoxDistance`、符号付き距離や回転の成分、対象ごとの値を `Animator.Set*` で書き込みます。 | なし |
| Lua | `ABI_RC.API.Avatar` | `Avatar.SetParameter` は、ローカルアバターに対して `ChangeAnimatorParam` を呼び出し、リモートアバターに対しては `AvatarAnimatorManager.SetParameter` を呼び出します。後者の変更は呼び出したクライアント内にとどまります。[AvatarAPI](/lua/api/avatar-api#animator-parameters) を参照してください。 | ローカルアバターのみ |
| WASM | 名前空間 `WasmScripting.Bindings.UnityEngine` | スクリプトは、アクセスできる Animator に対して Unity の `Animator.SetBool`／`SetFloat`／`SetInteger`／`SetTrigger` を呼び出します。 | なし |

同期が「なし」の場合、書き込んだ値は AAS のペイロードに入りません。コンタクトとセンサーは通常どのクライアントでも動作し、それぞれが値を計算するので、同期なしでも通常は問題ありません。

## 共通の書き込み処理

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

`ParameterChangeSource` は、`Default`、`QuickMenu`、`MainMenu`、`OSC` のいずれかです。変更を加えたメニューに同じ変更を返さないよう、この値で通知先のメニューだけを決めます。書き込み自体は常に `AvatarAnimatorManager.SetParameter` を通ります。

## 読み取り専用パラメーターの保護

Animator マネージャーの `SetParameter(name, value)` は、パラメーターが存在し、有効で、読み取り専用ではない場合にだけ書き込みます。

```csharp
if (Parameters.TryGetValue(name, out var p) && p.isValid && !p.IsReadOnly)
{
    ParameterChanged = true;
    SetParameter_Internal(p, value);
}
```

アニメーションカーブで制御されるパラメーターと、25 個の[コアパラメーター](/avatars/animator-parameters/)は読み取り専用です。現在は、以前のゲームビルドで書き込み可能だった `Swimming`、`AFK`、`IsAnimatorEnabled` もコアパラメーターに含まれます。ゲームは `AvatarAnimatorManager` の型付きプロパティ（例は `MovementX = 1f`）を使ってコアパラメーターを書き換えます。この経路は上記のチェックを通りません。

## 書き込み時の同期処理

`AvatarAnimatorManager` は、浮動小数点値、整数値、ブール値の書き込み処理をオーバーライドします。Animator に値を書き込んだ後で `OnParameterChangedFloat`／`Int`／`Bool` を発行し、OSC はこれらを使って値を送信します。アバターを使っているプレイヤーのクライアントでは、さらに AAS ペイロード内の該当スロットを更新し、変更済みとして記録します。ローカル専用の `#` 付きの名前、トリガー、同期上限を超えるパラメーター、Advanced Avatar Settings が無効なアバターのパラメーターには同期スロットがないため、ペイロードの更新は行われません。トリガーがペイロードを変更することはありません。レイアウトについては [AAS の同期と保存](/avatars/aas-bookkeeping/)を参照してください。

:::note[Coming in public-nightly]
ビルド 27075534（2026-12-02）以降、ゲームは各パラメーターについて、最後に書き込んだ浮動小数点値、整数値、ブール値を記憶します。ゲーム自身が Animator をリセットするまでは（たとえばクリップのオーバーライド後）、Animator が現在持っている値を確認せずに、同じ値の再書き込みを省略します。その間にコンタクト、センサー、Lua の `Animator` のセッターで Animator の値が変わっても、`SetParameter`、`ChangeAnimatorParam`、Animator ドライバーから前回と同じ値を書き込もうとすると、値は変わりません。トリガーはこの処理の対象外で、書き込むたびに発火します。
:::

## OSC からの書き込み

`OSCAvatarModule` は値の型ごとにキューを 1 つ登録します。各キューは名前のハッシュからパラメーターを探して `ChangeAnimatorParam` を呼び出します。このとき、変更元として `ParameterChangeSource.OSC` を渡します。

```csharp
_avatarFloatParamQueue = OSCJobSystem.RegisterQueue(8192, payload =>
{
    if (AvatarAnimatorManager.ParametersHash.TryGetValue(payload.NameHash, out var p))
        PlayerSetup.Instance.ChangeAnimatorParam(p.name, payload.FloatValue, PlayerSetup.ParameterChangeSource.OSC);
});
```

ブール値は `1` または `0` として渡されます。OSC 経由の書き込みを mod で監視する場合は、静的コールバックの `OnIncomingAvatarFloatOSCParameter`、`OnIncomingAvatarIntOSCParameter`、`OnIncomingAvatarBoolOSCParameter`、`OnIncomingAvatarNullOSCParameter` を使えます。
