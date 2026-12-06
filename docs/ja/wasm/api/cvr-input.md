---
title: CVR の入力
description: "CVR.CVRInput は、どのスクリプトからでもローカルプレイヤーの移動や視点操作、ボタンの状態を読み取れる API です。ワールドスクリプトでは入力を上書きすることもできます。"
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "ad6a08bdee09"
---

`CVR.CVRInput` は、ローカルプレイヤーの移動や視点操作、インタラクト、グリップの入力に加え、ボタンの状態を取得するための API です。現在の値だけでなく、前の入力フレームの値や差分も、ワールド、プロップ、アバターのどのスクリプトからでも読み取れます。ワールドスクリプトは `Set*` メソッドで入力を上書きできますが、その値がゲームに反映されるのは、スクリプトがワールド用 VM で実行され、ワールド側で `OnInputReady` が定義されている場合に限ります。

入力値は、ホストが入力フレームごとに `CVRInputStruct` としてモジュールのメモリにコピーします。スクリプトはそこから直接読み取るため、ホスト関数を呼び出すコストはかかりません。

## 入力状態の更新 [#how-it-works]

ゲーム側の `CVRInputModuleWasm` は、毎フレーム `Update_Interaction` で入力マネージャーから値を取り出して `CVRInputStruct` を組み立てたあと、`OnInputReady` を発火させます。各 `WasmVM` は、そのイベントを `CallOnInputReady` で処理します。

1. セットアップ時に、VM はゲストのエクスポート `CVR_Input_GetInputPointer()` を 1 回だけ呼び出します。これで、ゲストが入力状態を保持するメモリ上の位置が分かります。
2. 入力フレームごとに、VM がクラッシュしておらず、有効なビヘイビアーがある場合は、ホストが現在の構造体を、その直後にある前フレーム用の領域へ移します。現在フレーム用の領域には、新しい構造体を書き込みます。
3. VM 内のビヘイビアーで `OnInputReady` が定義されている場合は、ホストがすべての有効なビヘイビアーに対して `CVR_WasmBehaviour_OnInputReady` を呼び出します。
4. 呼び出しが終わると、ホストはワールド用 VM（`ScriptContext.RunningInWorld`）に限って構造体を読み戻し、`CVRInputModuleWasm.Instance.Input` に代入します。入力モジュールがこの値を入力マネージャーに書き込むことで、上書きした入力がプレイヤーの操作に反映されます。

プロップとアバターの VM では手順 3 までを実行するため、上書きした値は VM 内のメモリにとどまり、ゲームには反映されません。入力値は読み取れるので、プロップのスクリプトではこの API でクリックを検出します。プロップには `UnityEngine.Input` のバインディングがなく、呼び出しても常に `0` または `false` が返るためです。

## ボタンと入力の対応 [#which-button-is-which]

| フィールドとボタンのビット | デスクトップ（既定の割り当て） | VR |
| --- | --- | --- |
| `InteractRight`、`CVRButton.InteractRight` | マウスの左ボタン（Interact アクション） | 右コントローラーのトリガー |
| `GripRight`、`CVRButton.GripRight` | マウスの右ボタン（Grab アクション） | 右コントローラーのグリップ |
| `InteractLeft`、`GripLeft` | マウスの割り当てなし | 左コントローラーのトリガーとグリップ |

デスクトップでは、`ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse` が `DesktopControls` の `Interact` と `Grab` を読み取り、入力マネージャーのインタラクトとグリップのフィールドに値を渡します。各アクションの割り当ては順に `<Mouse>/leftButton`、`<Mouse>/rightButton` で、これらの定義と処理はすべて `Assembly-CSharp.dll` に含まれます。入力値はデスクトップでは `0` か `1`、VR ではアナログ値になります。

`CVRInput` にはメニューの開閉やテキストの入力中かどうかを示す情報がなく、メニューにフォーカスがある間にゲーム側でインタラクトとグリップの値をゼロにしているかどうかも確認されていません。プロップでメニュー操作のクリックを除外する方法は、[プロップのスクリプティングガイド](../prop-scripting.md#read-clicks-on-desktop-and-in-vr)で確認できます。

## 入力の読み取り [#reading]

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

読み取れるのは直近の入力フレームの値なので、`Update` 以降のイベントでは最新の入力を取得できます。

## WASM モジュール 0.0.86 の戻り値 [#caveats-in-module-0086]

CCK の WASM モジュール 0.0.86 には、名前から想定される動作と実際の戻り値が異なるメンバーがあります。

| メンバー | 実際の戻り値 |
| --- | --- |
| `GetButtonDown(b)` | このフレームでボタンが押されている間は `true` です。押し始めたフレーム以降も、押し続けていれば同じ値を返します。 |
| `WasButtonDown(b)` | 前の入力フレームでボタンが押されていれば `true` です。 |
| `WasPressedThisFrame(b)` | このフレームでボタンの状態が変わると `true` になります。押したときと離したときの両方が該当します。 |
| `WasReleasedThisFrame(b)` | `WasPressedThisFrame(b)` と同じ値を返します。 |
| `MovementDelta`、`LookDelta`、`InteractRightDelta` などの差分 | 前のフレームの値から現在の値を引いた結果です。通常の差分とは符号が逆になります。 |

押した瞬間と離した瞬間は、現在と直前の入力フレームで、それぞれボタンが押されていたかを比較して判定します。

```csharp
bool held     = CVRInput.GetButtonDown(CVRButton.InteractRight);
bool pressed  = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool released = !held && CVRInput.WasButtonDown(CVRButton.InteractRight);
```

## ボタンの列挙型 [#buttons]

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

列挙値はゲーム側の `CVRButton` と共通です。

## 入力の上書き（ワールドスクリプト） [#overriding-world-scripts]

```csharp
CVRInput.SetMovement(new Vector3(0f, 0f, 1f));
CVRInput.SetLook(new Vector2(0.2f, 0f));
CVRInput.SetInteractRight(1f);
CVRInput.SetGripLeft(0f);
CVRInput.SetButton(CVRButton.Jump, true);
CVRInput.SetAllButtons(CVRButton.Sprint | CVRButton.Jump);
```

セッターが値を書き込む先はゲストメモリ内の構造体で、ホストがその構造体を読み戻すのはイベントの呼び出し後だけです。上書きした値をゲームに反映するには、スクリプトがワールド用 VM で動作し、ワールド内の少なくとも 1 つのビヘイビアーで `OnInputReady` が定義されている必要があります。

値を設定する処理は `OnInputReady` の中に記述します。ホストはイベントを呼び出す直前に毎回、構造体を最新の入力で上書きするため、`Update` で設定した値は次の入力フレームで失われます。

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

入力モジュールは、インタラクトとグリップのボタンがオフからオン、オンからオフに切り替わるタイミングを見て、押した瞬間と離した瞬間を判定します。このため、あるフレームでボタンを強制的にオンにし、次のフレームでオフにすると、押してから離す操作として扱われます。

## OnInputReady [#oninputready]

`void OnInputReady()` は名前から初期化時のイベントを連想させますが、実際にはどの VM でも、定義したビヘイビアーごとに入力フレームにつき 1 回呼び出されます。入力の更新処理中に実行されるうえ、ほかのイベントと同じく 1 回の呼び出しに使える計算時間には上限があるため、このイベント内の処理は短くします。上限の詳細は[制限](../limits.md)で確認できます。

## CVRInputStruct [#cvrinputstruct]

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

ホストはこのレイアウトで入力をゲストメモリにコピーし、直後の領域に前の入力フレームのコピーを配置します。通常、入力値は構造体を直接参照せず、`CVRInput` のプロパティから読み取ります。

## 関連ページ [#related]

[イベント](../events.md)では、`OnInputReady` の内容と呼び出しの流れを説明します。入力の上書きではなく、プレイヤーの移動に関わる物理演算を変更する場合は、[LocalPlayer.CharacterController](character-controller.md) を使います。[バインディング一覧](bindings-surface.mdx)に示すとおり、`UnityEngine.Input` のバインディングはワールドスクリプト専用です。
