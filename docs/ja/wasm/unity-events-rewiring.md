---
title: UnityEvent の接続の書き換え
description: UI のボタン、トグル、スライダーから WASM ビヘイビアーのメソッドを呼び出せるよう、CCK がビルド時に Unity の永続リスナーの参照先を付け替える仕組みを説明します。
tags: [wasm, unity-events]
source: "WasmBuildProcessor (Assembly-CSharp-Editor.dll)"
sourceHash: "7343b063ca07"
---

Inspector でボタンにスクリプトを接続すると、Unity の `UnityEvent` はその設定を「永続呼び出し」として保存します。これは、特定の `Object` とメソッド名を指すシリアライズ済みのデータで、`Button.onClick`、`Slider.onValueChanged`、CCK のトリガーなどで使われます。CCK はビルド時に各 `WasmBehaviour` を置き換えるため、それを参照する永続呼び出しもすべて書き換えます。呼び出し先のオブジェクトは置き換え後の `WasmRuntimeBehaviour` になり、メソッドは、名前を指定して WASM 側を呼び出す所定の中継メソッドのいずれかに変わります。

## 書き換えの対応表

書き換えには `WasmBuildProcessor.RewireMap` の対応表を使います。

| 元の引数の型（`m_Mode`） | セッターメソッド | トリガーメソッド | シリアライズされる引数フィールド |
| --- | --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject` | `m_ObjectArgument` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt` | `m_IntArgument` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat` | `m_FloatArgument` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString` | `m_StringArgument` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool` | `m_BoolArgument` |

`m_Mode` の値は Unity の `PersistentListenerMode` に対応します。

| 値 | 名前 | 動作 |
| --- | --- | --- |
| 0 | EventDefined | イベントのジェネリック型引数で決まる型を使います。対応するセッターとトリガーの組に書き換わります。イベントに引数がなければ、`TriggerScriptEvent` に書き換わります。 |
| 1 | Void | 引数はありません。単一の `TriggerScriptEvent("MethodName")` 呼び出しに書き換わります。 |
| 2 | Object | `set__InternalEventObjectArg` と `TriggerScriptEventObject` に書き換わります。 |
| 3 | Int | `set__InternalEventIntArg` と `TriggerScriptEventInt`。 |
| 4 | Float | `set__InternalEventFloatArg` と `TriggerScriptEventFloat`。 |
| 5 | String | `set__InternalEventStringArg` と `TriggerScriptEventString`。 |
| 6 | Bool | `set__InternalEventBoolArg` と `TriggerScriptEventBool`。 |

## セッターとトリガーの連続呼び出し

引数のあるモードでは、ビルドプロセッサーがシリアライズされた単一の呼び出しを、次の二つの呼び出しに分けます。

1. セッターの `set__InternalEventXxxArg(value)` が、固定値またはイベントから渡される引数を実行時のビヘイビアーに保存します。
2. トリガーの `TriggerScriptEventXxx("MethodName")` がゲストに処理を渡します。ゲストは保存された引数を取り出してメソッドを呼び出します。

セッター呼び出しのモードは、元の引数の型に対応する 2 から 6 のいずれかです。トリガー呼び出しでは、シリアライズされる引数がメソッド名の文字列なので、常にモード `5`（String）になります。

## 固定値とイベントから渡される引数

たとえば、int 型のイベントに対して Inspector で `42` と入力すると、その固定値が永続呼び出しに書き込まれます。このときは `isHardcoded = true` になり、セッターには記録された値がそのまま渡ります。

一方、`Slider.onValueChanged(float)` が渡す現在値のように、イベントが発生したときに決まる引数もあります。このときは `isHardcoded = false` になり、セッターの引数フィールドはビルド時にゼロに設定され、実行時に値が入ります。

## `m_TargetAssemblyTypeName`

書き換え後の呼び出しでは、すべてこのフィールドに `"WasmScripting.WasmRuntimeBehaviour, Assembly-CSharp"` が設定されます。これは、実行時のビヘイビアーをホストする型の完全修飾名です。元の MonoScript がなくなっても、Unity はこの名前を使って実行時にリフレクションでメソッドを特定できます。

## `[ExternallyVisible]` が必要です

`WasmScripting.ExternallyVisibleAttribute` 属性（`WasmScripting.ExternallyVisibleAttribute`）を付けると、WASM モジュールの外部から、ホストが `TriggerScriptEvent(methodName)` を通じてメソッドを呼び出せるようになります。Preview.11-WASM 以降、ホストから名前でメソッドを呼び出せるのはこの経路だけです。

そのため、UnityEvent の永続リスナーに接続するメソッドはすべて `public` にして、`[ExternallyVisible]` を付けてください。対象には Button.onClick、Toggle.onValueChanged、Slider.onValueChanged、アニメーションイベント、CVRInteractable などがあります。

```csharp
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { /* wired to Button.onClick in inspector */ }
}
```

### 属性が必要なメソッド

UnityEvent の永続リスナーが参照するメソッドには、引数がない場合（`UnityEngine.UI.Button.onClick`）でも属性が必要です。ホストが名前で呼び出すメソッドにも付けてください。たとえば、`CVRInteractable` から呼び出すメソッド、`TriggerScriptEvent` を経由する `CVRPointer` のイベント、アニメーションイベントのコールバックが該当します。

### 属性が不要なメソッド

Unity のライフサイクルメソッド（`Start`、`Update`、`LateUpdate`、`FixedUpdate`、`OnEnable`、`OnDisable`、`OnDestroy`、`OnTrigger*`／`OnCollision*` 系列）は、`WasmBuildProcessor.ScanForUnityEvents` が列挙値の名前をもとに検出するため、属性は不要です。ゲームイベント（`OnPlayerJoined`、`OnPlayerLeft`、`OnPlayerRespawned`、`OnPropSpawned/Despawned`、`OnPlayerTriggerEnter/Stay/Exit`、`OnPlayerCollisionEnter/Stay/Exit`、`OnPropTrigger*`、`OnPropCollision*`、`OnPortalCreated/Destroyed`、`OnInstanceOwnerChange`、`OnInputReady`、`OnWorldPermissionsChanged`）も、`ScanForGameEvents` が同じ方法で検出します。`OnInstanceOwnerChange` も検出されますが、現行のゲームビルドでは `Networking.GetInstanceOwner()` から実際のプレイヤーを取得できません。誰に更新権限を持たせるかをインスタンスオーナーで決めず、[ネットワーク通信](networking.md#authority-patterns)にある方法を使ってください。

デリゲートによる購読（たとえば `Networking.OnReceiveMessage += HandleMessage`）にも属性は不要です。ホストはデリゲートのポインターを通じて呼び出すため、ディスパッチャーで名前を検索する処理がありません。同じ VM 内のビヘイビアー同士で直接呼び出す場合（`other.RunMethod()`）も、通常の C# の呼び出しでホストとの境界を越えないため、属性は不要です。

### 属性がない場合の動作

UnityEvent から呼び出すメソッドに属性を付け忘れても、エディターでもビルド時でもエラーは出ません。リスナーは `TriggerScriptEvent("YourMethod")` に置き換わりますが、CCK のツールチェーンが生成するゲスト側のディスパッチャーにはその名前の登録がないため、実行時にはエラーも出ず、何も起きません。Inspector 上ではボタンが接続されているように見えますが、押してもコードは実行されません。

## 対応するシグネチャ

参照先を付け替えられるのは、引数が一つ以下のメソッドです。

```csharp
public partial class Panel : WasmBehaviour
{
    public void OnButtonClicked()             { }   // Void mode
    public void OnSliderChanged(float v)      { }   // Float mode
    public void OnNameEntered(string name)    { }   // String mode
    public void OnToggled(bool on)            { }   // Bool mode
    public void OnCountSet(int n)             { }   // Int mode
    public void OnObjectPicked(UnityEngine.Object o) { }  // Object mode
}
```

Unity の永続呼び出し自体が複数の引数を取るメソッドに対応していません。そのようなメソッドを呼び出すには、渡すデータを一つにまとめて受け取るハンドラーを経由してください。

## ビルド処理での実行順

`WasmBuildProcessor.BuildScripts` では、次の三つの処理の最後にイベントの参照先を付け替えます。

1. `WasmBehaviour` を `WasmRuntimeBehaviour` に置き換え、置き換え前後のインスタンス ID の対応を記録します。
2. `RemapWasmBehaviourReferences(...)` で、置き換え前のコンポーネントを指していたシリアライズ済みのオブジェクト参照を、置き換え後のビヘイビアーに付け替えます。
3. `RewireUnityEvents(...)` で、すべての Component を再帰的に調べ、型が `PersistentCall` の `SerializedProperty` のうち、置き換え対象のインスタンス ID を参照するものを上の表に従って書き換えます。

## デバッグログ

ビルドプロセッサーは書き換えのたびに、次のようなログを出力します。

```text
[RerouteUnityEvents] -> Step 1: Panel.set__InternalEventIntArg
[RerouteUnityEvents] -> Step 2: Panel.TriggerScriptEventInt("OnCountSet")
```

永続呼び出しの参照先が付け替わっていないと思ったら、CCK でビルドした後に Unity のコンソールで該当するログを探してください。

## 書き換えの対象外

`UnityEvent.AddListener(lambda)` で動的に登録したリスナーは、C# の実行時にだけ存在します。WASM の実行時のビヘイビアーには同等の仕組みがないため、Inspector で永続呼び出しを設定するか、ゲスト内でイベント配信を実装してください。UI から呼び出すメソッドに複数の引数がある場合や、独自の構造体などシリアライズできない型の引数がある場合も、参照先は付け替えられません。対応表にあるのは、Unity でシリアライズできる五つのプリミティブ型と `Object` だけです。

## 参照元

| 型 | 役割 |
| --- | --- |
| `WasmBuildProcessor` | 書き換えを行う `RewireUnityEvents`、`RecursiveRewire`、`RewireCall`、`RewireVoidTarget`、`RewireEventDefinedTarget` と、各モードにセッターとトリガーの組を対応させる辞書 `RewireMap` があります。 |
| `WasmRuntimeBehaviour` | 書き換え後の呼び出し先となる `_InternalEventXxxArg` のセッターと、`TriggerScriptEvent`／`TriggerScriptEvent{String,Int,Float,Bool,Object}` の中継メソッドがあります。 |
| `WasmScripting.ExternallyVisibleAttribute` | ゲスト側のディスパッチャーが参照する属性です。 |

## 関連ページ

[イベント](events.md)には、参照先の書き換えとは別の仕組みでビルドプロセッサーが検出する Unity イベントとゲームイベントをまとめています。[ランタイムのライフサイクル](runtime-lifecycle.md)では、これらの呼び出しを受け取る `scripting_call_trigger_script_event*` エクスポートを説明しています。ビヘイビアーで推奨されるメソッドシグネチャは、[WASM スクリプトの作成](authoring.md)を参照してください。
