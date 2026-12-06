---
title: UnityEvent の参照先の付け替え
description: UI のボタンやトグル、スライダーから WASM ビヘイビアーのメソッドを呼び出せるようにする、CCK ビルド時の永続リスナーの付け替えを解説します。
tags: [wasm, unity-events]
source: "WasmBuildProcessor (Assembly-CSharp-Editor.dll)"
sourceHash: "7343b063ca07"
---

Inspector でボタンのイベントにスクリプトのメソッドを割り当てると、Unity の `UnityEvent` は、呼び出し先の `Object` とメソッド名をシリアライズし、永続呼び出しとして保存します。`Button.onClick` や `Slider.onValueChanged`、CCK のトリガーなどがこの仕組みを使います。CCK はビルド時に各 `WasmBehaviour` を置き換えるため、それらを参照していた永続呼び出しもすべて書き換えます。書き換え後は `WasmRuntimeBehaviour` が呼び出し先となり、所定の中継メソッドのいずれかが、元のメソッドを名前で指定して WASM 側で呼び出します。

## 引数の型と呼び出し先の対応 [#the-rewrite-map]

CCK は `WasmBuildProcessor.RewireMap` を参照して、付け替え先のセッターとトリガーを決めます。

| 元の引数の型（`m_Mode`） | セッターメソッド | トリガーメソッド | シリアライズされる引数フィールド |
| --- | --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject` | `m_ObjectArgument` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt` | `m_IntArgument` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat` | `m_FloatArgument` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString` | `m_StringArgument` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool` | `m_BoolArgument` |

`m_Mode` に入るのは、Unity の列挙型 `PersistentListenerMode` の値です。

| 値 | 名前 | 動作 |
| --- | --- | --- |
| 0 | EventDefined | イベントのジェネリック型引数で決まる型を使います。対応するセッターとトリガーの組に書き換わります。イベントに引数がなければ、`TriggerScriptEvent` に書き換わります。 |
| 1 | Void | 引数はありません。単一の `TriggerScriptEvent("MethodName")` 呼び出しに書き換わります。 |
| 2 | Object | `set__InternalEventObjectArg` と `TriggerScriptEventObject` に書き換わります。 |
| 3 | Int | `set__InternalEventIntArg` と `TriggerScriptEventInt`。 |
| 4 | Float | `set__InternalEventFloatArg` と `TriggerScriptEventFloat`。 |
| 5 | String | `set__InternalEventStringArg` と `TriggerScriptEventString`。 |
| 6 | Bool | `set__InternalEventBoolArg` と `TriggerScriptEventBool`。 |

## セッターとトリガーの連続呼び出し [#the-two-call-pattern]

引数を渡すモードでは、ビルドプロセッサーがシリアライズ済みの呼び出しを二つに分け、実行時に次の順で呼び出されるようにします。

1. セッター `set__InternalEventXxxArg(value)` を呼び出します。設定した固定値、またはイベントから渡された引数が、ランタイム側のビヘイビアーに保存されます。
2. トリガー `TriggerScriptEventXxx("MethodName")` を呼び出します。処理を受け取ったゲストが、保存された引数を取り出して、指定されたメソッドを呼び出します。

セッターのモードには、元の引数の型に対応する 2 から 6 の値を設定します。トリガーでシリアライズする引数はメソッド名を表す文字列なので、元の引数の型にかかわらず、トリガーのモードは常に `5`（String）です。

## 固定値とイベントから渡される引数 [#hardcoded-vs-event-defined-arguments]

固定値の引数は、永続呼び出しにあらかじめ保存します。たとえば、int 型の引数を取るイベントで Inspector の引数欄に `42` と入力すると、その値が永続呼び出しに記録されます。この場合は `isHardcoded = true` となり、保存済みの値がそのままセッターに渡ります。

`Slider.onValueChanged(float)` で渡されるスライダーの現在値のように、イベントから受け取る引数の値は実行時に決まります。この場合は `isHardcoded = false` となり、ビルド時にセッターの引数フィールドをゼロにしておき、実行時にイベントの値を設定します。

## `m_TargetAssemblyTypeName` [#m_targetassemblytypename]

呼び出しを書き換える際は、このフィールドに必ず `"WasmScripting.WasmRuntimeBehaviour, Assembly-CSharp"` を設定します。ビヘイビアーを実行するホスト側の型を、アセンブリ名を含む完全修飾名で記録するため、元の MonoScript がなくなっても、Unity は実行時にリフレクションで呼び出し先のメソッドを特定できます。

## 必須属性 `[ExternallyVisible]` [#externallyvisible-is-required]

`WasmScripting.ExternallyVisibleAttribute` は、WASM モジュールの外から呼び出せるメソッドを指定する属性です。ホストは `WasmScripting.ExternallyVisibleAttribute` が付いたメソッドを `TriggerScriptEvent(methodName)` で呼び出します。Preview.11-WASM 以降、ホストがメソッドを名前で呼び出す手段は、この経路に限られます。

このため、Button.onClick、Toggle.onValueChanged、Slider.onValueChanged、アニメーションイベント、CVRInteractable など、UnityEvent の永続リスナーに割り当てるメソッドは、すべて `public` にしたうえで `[ExternallyVisible]` を付ける必要があります。

```csharp
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { /* wired to Button.onClick in inspector */ }
}
```

### 属性が必要なメソッド [#what-needs-the-attribute]

UnityEvent の永続リスナーに割り当てたメソッドには、`UnityEngine.UI.Button.onClick` のようにイベントから引数が渡らない場合も、この属性が必要です。ホストが名前で呼び出すメソッドも対象で、`CVRInteractable` が呼び出すメソッドや、`TriggerScriptEvent` を経由して `CVRPointer` のイベントを受け取るメソッド、アニメーションイベントのコールバックなどが該当します。

### 属性が不要なメソッド [#what-doesnt]

Unity のライフサイクルメソッドには属性を付ける必要がありません。`Start`、`Update`、`LateUpdate`、`FixedUpdate`、`OnEnable`、`OnDisable`、`OnDestroy`、`OnTrigger*` 系、`OnCollision*` 系は、`WasmBuildProcessor.ScanForUnityEvents` が列挙値の名前を手掛かりに検出します。ゲームイベントの `OnPlayerJoined`、`OnPlayerLeft`、`OnPlayerRespawned`、`OnPropSpawned/Despawned`、`OnPlayerTriggerEnter/Stay/Exit`、`OnPlayerCollisionEnter/Stay/Exit`、`OnPropTrigger*`、`OnPropCollision*`、`OnPortalCreated/Destroyed`、`OnInstanceOwnerChange`、`OnInputReady`、`OnWorldPermissionsChanged` も、`ScanForGameEvents` が同じ方法で検出します。`OnInstanceOwnerChange` もこの方法で検出されますが、現行のゲームビルドでは `Networking.GetInstanceOwner()` で実際のプレイヤーを取得できないため、更新権限を持つプレイヤーを決める際はインスタンスオーナーに頼らず、[ネットワーク通信](networking.md#authority-patterns)に記載の方法を使います。

たとえば `Networking.OnReceiveMessage += HandleMessage` のようにデリゲートで購読する場合、ホストはデリゲートのポインター経由でメソッドを呼び出し、ディスパッチャーで名前を検索しないため、属性は不要です。同じ VM にある別のビヘイビアーを直接呼ぶ `other.RunMethod()` のような処理も、ホストとの境界を越えない通常の C# 呼び出しなので、属性を付ける必要はありません。

### 属性を省略した場合の動作 [#failure-mode]

UnityEvent の呼び出し先に属性を付けなくても、エディターやビルド時にエラーは出ず、リスナーは `TriggerScriptEvent("YourMethod")` に置き換わります。ただし、CCK のツールチェーンが生成するゲスト側のディスパッチャーには、そのメソッド名が登録されません。このため、Inspector ではボタンにメソッドが割り当てられているように見えますが、実行時にボタンを押してもメソッドは実行されず、エラーも出ません。

## 対応するシグネチャ [#supported-signatures]

付け替えの対象となるのは、引数のないメソッドと、引数を一つだけ取るメソッドです。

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

Unity の永続呼び出しでは、複数の引数を取るメソッドを指定できません。複数の値を渡す場合は、必要なデータを一つにまとめて受け取るハンドラーを用意し、その中から目的のメソッドを呼び出します。

## ビルド時の処理順序 [#integration-in-the-build-flow]

`WasmBuildProcessor.BuildScripts` は次の 3 段階で処理を進め、最後にイベントの参照先を付け替えます。

1. `WasmBehaviour` を `WasmRuntimeBehaviour` に置き換え、元のインスタンス ID と新しいインスタンス ID の対応を記録します。
2. `RemapWasmBehaviourReferences(...)` で、元のビヘイビアーを指していたシリアライズ済みのオブジェクト参照を、新しいビヘイビアーに付け替えます。
3. `RewireUnityEvents(...)` で全コンポーネントを再帰的に調べ、型が `PersistentCall` の `SerializedProperty` を探します。置き換え前のインスタンス ID を参照しているものを、上の対応表に従って書き換えます。

## デバッグログ [#debug-logging]

ビルドプロセッサーは、呼び出しを書き換えるたびに、処理の内容を次のようにログに記録します。

```text
[RerouteUnityEvents] -> Step 1: Panel.set__InternalEventIntArg
[RerouteUnityEvents] -> Step 2: Panel.TriggerScriptEventInt("OnCountSet")
```

永続呼び出しの参照先が付け替わったかどうかは、CCK でビルドしたあと、Unity の Console で該当するログを探して確認します。

## 書き換えの対象外 [#what-to-avoid]

`UnityEvent.AddListener(lambda)` で動的に登録するリスナーは、C# の実行中だけ存在し、永続呼び出しには含まれません。ランタイム側の WASM ビヘイビアーに相当する登録機能はないため、Inspector で永続呼び出しを設定するか、ゲスト内でイベントを配信する処理を実装します。書き換えの対応表が扱う引数の型は、Unity でシリアライズできる 5 種類のプリミティブ型と `Object` に限られます。そのため、UI の呼び出し先が複数の引数を取る場合や、独自の構造体などシリアライズできない型の引数を取る場合も、参照先を付け替えることはできません。

## 実装の参照先 [#source]

| 型 | 役割 |
| --- | --- |
| `WasmBuildProcessor` | 書き換えを行う `RewireUnityEvents`、`RecursiveRewire`、`RewireCall`、`RewireVoidTarget`、`RewireEventDefinedTarget` と、各モードにセッターとトリガーの組を対応させる辞書 `RewireMap` があります。 |
| `WasmRuntimeBehaviour` | 書き換え後の呼び出し先となる `_InternalEventXxxArg` のセッターと、`TriggerScriptEvent`／`TriggerScriptEvent{String,Int,Float,Bool,Object}` の中継メソッドがあります。 |
| `WasmScripting.ExternallyVisibleAttribute` | ゲスト側のディスパッチャーが参照する属性です。 |

## 関連ページ [#related]

[イベント](events.md)では、ビルドプロセッサーが参照先の付け替えとは別の仕組みで検出する Unity イベントとゲームイベントを一覧にしています。[ランタイムのライフサイクル](runtime-lifecycle.md)では、付け替え後の呼び出しを受け取るエクスポート `scripting_call_trigger_script_event*` を解説しています。ビヘイビアーに定義するメソッドの推奨シグネチャは、[WASM スクリプトの作成](authoring.md)に記載しています。
