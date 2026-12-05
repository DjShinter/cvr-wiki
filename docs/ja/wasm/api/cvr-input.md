---
title: CVR の入力
description: "CVR.CVRInput で、どのスクリプトからでもローカルプレイヤーの移動、視点操作、ボタンの状態を取得できます。ワールドスクリプトでは入力を上書きすることもできます。"
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "ad6a08bdee09"
---

`CVR.CVRInput` を使うと、ローカルプレイヤーの移動、視点操作、インタラクト、グリップの入力や、ボタンの状態をスクリプトから取得できます。前の入力フレームの値と差分も取得でき、ワールド、プロップ、アバターのいずれでも使えます。ワールドスクリプトでは `Set*` メソッドで入力を上書きできます。変更がゲームに反映されるのは、スクリプトがワールドの VM で動作し、ワールド側で `OnInputReady` を定義している場合だけです。

読み取り時にホスト関数は呼び出されません。ホストが入力フレームごとに `CVRInputStruct` をモジュールのメモリへコピーするので、読み取りに追加のコストはかかりません。

## 仕組み

ゲーム側の `CVRInputModuleWasm` は、毎フレーム `Update_Interaction` で入力マネージャーから `CVRInputStruct` を組み立て、`OnInputReady` を発火させます。各 `WasmVM` は `CallOnInputReady` でこのイベントを処理します。

1. 初期化時に、VM はゲストのエクスポート `CVR_Input_GetInputPointer()` を一度呼び出し、ゲストが入力状態を保存する位置を取得します。
2. 入力フレームごとに、VM がクラッシュしておらず、有効なビヘイビアーがあれば、ホストは現在の構造体をその直後にある前フレーム用スロットへ移し、現在の位置に新しい構造体を書き込みます。
3. VM のビヘイビアーに `OnInputReady` の定義があれば、ホストは有効なビヘイビアーすべてに対して `CVR_WasmBehaviour_OnInputReady` を呼び出します。
4. 呼び出し後、ワールドの VM（`ScriptContext.RunningInWorld`）に限り、ホストは構造体を読み戻し、`CVRInputModuleWasm.Instance.Input` に代入します。入力モジュールがその値を入力マネージャーに書き込むと、上書きした入力がプレイヤーの操作に反映されます。

プロップとアバターの VM は手順 1 から 3 までを実行します。書き込んだ値は各 VM のメモリに残り、ゲームには反映されません。入力は読み取れるので、プロップのクリック判定にはこの API を使います。プロップでは `UnityEngine.Input` がバインドされておらず、呼び出しても常に `0` または `false` が返ります。

## ボタンの対応

| フィールドとボタンのビット | デスクトップ（既定の割り当て） | VR |
| --- | --- | --- |
| `InteractRight`、`CVRButton.InteractRight` | マウスの左ボタン（Interact アクション） | 右コントローラーのトリガー |
| `GripRight`、`CVRButton.GripRight` | マウスの右ボタン（Grab アクション） | 右コントローラーのグリップ |
| `InteractLeft`、`GripLeft` | マウスの割り当てなし | 左コントローラーのトリガーとグリップ |

デスクトップでは、`ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse` が `DesktopControls` の `Interact` と `Grab` の値を入力マネージャーのインタラクト用とグリップ用のフィールドに渡します。それぞれ `<Mouse>/leftButton` と `<Mouse>/rightButton` に割り当てられています。これらの処理はすべて `Assembly-CSharp.dll` にあります。デスクトップでの値は `0` または `1` で、VR ではアナログ値です。

`CVRInput` からは、メニューが開いているか、文字を入力しているかはわかりません。メニューにフォーカスがあるときに、ゲーム側でインタラクトとグリップの値をゼロにするかどうかも未確認です。メニューに対するクリックをプロップで無視したい場合は、[プロップのスクリプティングガイド](../prop-scripting.md#read-clicks-on-desktop-and-in-vr)を参照してください。

## 入力の読み取り

```csharp
// Buttons
// WasPressedThisFrame and WasReleasedThisFrame both fire on any change, see Caveats
bool jumpPressed = CVRInput.GetButtonDown(CVRButton.Jump) && !CVRInput.WasButtonDown(CVRButton.Jump);
bool sprinting = CVRInput.GetButtonDown(CVRButton.Sprint);     // held now
bool wasSprinting = CVRInput.WasButtonDown(CVRButton.Sprint);  // held last frame

// Analog
Vector3 move  = CVRInput.Movement;
Vector2 look  = CVRInput.Look;
float trigger = CVRInput.InteractRight;   // 0..1
float grip    = CVRInput.GripLeft;        // 0..1

// Previous frame and delta
Vector3 lastMove  = CVRInput.LastMovement;
Vector3 moveDelta = CVRInput.MovementDelta;
```

| 現在 | 前のフレーム | 差分 |
| --- | --- | --- |
| `Movement`（`Vector3`） | `LastMovement` | `MovementDelta` |
| `Look`（`Vector2`） | `LastLook` | `LookDelta` |
| `InteractRight`／`InteractLeft`（`float`） | `LastInteractRight`／`LastInteractLeft` | `InteractRightDelta`／`InteractLeftDelta` |
| `GripRight`／`GripLeft`（`float`） | `LastGripRight`／`LastGripLeft` | `GripRightDelta`／`GripLeftDelta` |

値は直近の入力フレームのものです。`Update` やそれ以降のイベントでは最新の入力を取得できます。

## モジュール 0.0.86 の注意点

CCK の WASM モジュール 0.0.86 では、ヘルパーの名前から想像する動作と実際の戻り値が異なります。

| メンバー | 実際の戻り値 |
| --- | --- |
| `GetButtonDown(b)` | このフレームでボタンが押されている間は `true` です。押し始めたフレーム以降も、押し続けていれば同じ値を返します。 |
| `WasButtonDown(b)` | 前の入力フレームでボタンが押されていれば `true` です。 |
| `WasPressedThisFrame(b)` | このフレームでボタンの状態が変わると `true` になります。押したときと離したときの両方が該当します。 |
| `WasReleasedThisFrame(b)` | `WasPressedThisFrame(b)` と同じ値を返します。 |
| `MovementDelta`、`LookDelta`、`InteractRightDelta` などの差分 | 前のフレームの値から現在の値を引いた結果です。通常の差分とは符号が逆になります。 |

ボタンを押した瞬間と離した瞬間を判定するには、現在と前のフレームでボタンが押されていたかを比較してください。

```csharp
bool held     = CVRInput.GetButtonDown(CVRButton.InteractRight);
bool pressed  = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool released = !held && CVRInput.WasButtonDown(CVRButton.InteractRight);
```

## ボタン

```csharp
[Flags]
public enum CVRButton : ulong
{
    Jump          = 1ul << 0,
    Sprint        = 1ul << 1,
    InteractRight = 1ul << 2,
    InteractLeft  = 1ul << 3,
    GripRight     = 1ul << 4,
    GripLeft      = 1ul << 5,
}
```

ゲーム側の `CVRButton` も同じ値を使います。

## 入力の上書き（ワールドスクリプト）

```csharp
CVRInput.SetMovement(new Vector3(0f, 0f, 1f));
CVRInput.SetLook(new Vector2(0.2f, 0f));
CVRInput.SetInteractRight(1f);
CVRInput.SetGripLeft(0f);
CVRInput.SetButton(CVRButton.Jump, true);
CVRInput.SetAllButtons(CVRButton.Sprint | CVRButton.Jump);
```

セッターはゲストメモリ上の構造体に値を書き込みます。ゲームに反映するには、スクリプトがワールドの VM で動作し、ワールド内の少なくとも 1 つのビヘイビアーで `OnInputReady` を定義している必要があります。ホストが構造体を読み戻すのは、このイベントの呼び出し後だけです。

値を設定する処理も `OnInputReady` の中に書いてください。ホストはイベントを呼び出すたびに、その直前に構造体を最新の入力で上書きします。`Update` で設定した値は、次の入力フレームで消えます。

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class AutoWalk : WasmBehaviour
{
    public bool active;

    void OnInputReady()
    {
        if (!active) return;
        CVRInput.SetMovement(Vector3.forward);
        CVRInput.SetButton(CVRButton.Jump, false);   // block jumping
    }
}
```

入力モジュールは、インタラクトとグリップのボタンがオンになった瞬間とオフになった瞬間を検出します。あるフレームでボタンを強制的にオンにし、次のフレームでオフにすると、押して離す操作になります。

## OnInputReady

`void OnInputReady()` は、どの VM でも、このメソッドを定義したビヘイビアーごとに入力フレームあたり 1 回実行されます。初期化時だけのイベントではありません。入力の更新処理中に実行され、他のイベントと同じく 1 回の呼び出しあたりの計算量に上限があるため、処理は短くしてください。詳しくは[制限](../limits.md)を参照してください。

## CVRInputStruct

```csharp
public struct CVRInputStruct
{
    public CVRButton Buttons;
    public Vector3   Move;
    public Vector2   Look;
    public float     InteractRightValue;
    public float     InteractLeftValue;
    public float     GripRightValue;
    public float     GripLeftValue;
}
```

ホストはこのレイアウトで入力をゲストメモリにコピーし、その直後に前のフレームのコピーを置きます。通常は `CVRInput` のプロパティから読み取ります。

## 関連ページ

[イベント](../events.md)では、`OnInputReady` がどのように呼び出されるかを説明します。入力の上書きではなく移動時の物理挙動を変えたいときは、[LocalPlayer.CharacterController](character-controller.md) を使ってください。[バインディング一覧](bindings-surface.mdx)にあるとおり、`UnityEngine.Input` はワールドスクリプト専用です。
