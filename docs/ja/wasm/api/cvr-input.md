---
title: CVR の入力
description: "CVR.CVRInput を使うと、ワールド、プロップ、アバターのスクリプトでローカルプレイヤーの移動や視点操作、ボタンの状態を読み取れます。ワールドスクリプトでは入力を上書きすることもできます。"
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "88d2cd075136"
---

`CVR.CVRInput` は、ローカルプレイヤーの操作入力（移動、視点操作、インタラクト、グリップ、ジャンプ、ダッシュ）と、前の入力フレームの値を読み取るための API です。ワールド、プロップ、アバターのどのスクリプトでも読み取れます。ゲームが入力フレームごとに値をスクリプトへ渡すため、読み取りに追加のコストはかかりません。ワールドスクリプトでは入力の上書きもできます。

## 読み取るプレイヤーの入力 [#whose-input-you-read]

`CVRInput` が返すのは常にローカルプレイヤーの入力です。プロップやアバターのスクリプトは、そのコンテンツを読み込んでスクリプトの実行を許可しているすべてのクライアントで動作します。各クライアントの複製が読み取るのは、それぞれのローカルプレイヤーの操作であり、スポーンしたプレイヤーやアバターを使用しているプレイヤーの操作とは限りません。入力に応じて処理を実行する前に、どの複製で反応するかを決めます。

| スクリプトの配置先 | 反応するプレイヤー | 判定条件 |
| --- | --- | --- |
| プロップ | スポーンしたプレイヤー | `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` |
| アバター | アバターを使用しているプレイヤー | `CVR.Avatar.GetCurrentAvatar().GetWearer() == LocalPlayer.PlayerObject` |
| ワールド | 各プレイヤー（それぞれのクライアント上） | 判定不要 |

次のプロップスクリプトは、プロップをスポーンしたプレイヤーのトリガー操作だけを数えます。

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class ClickCounter : WasmBehaviour
{
    public int presses;

    void Update()
    {
        // Every client runs this prop script and reads its own player's input.
        // Count only the spawner's clicks.
        if (WasmUtils.GetOwnerContext() != CVRScriptOwnerContext.Self) return;

        bool held = CVRInput.GetButtonDown(CVRButton.InteractRight);
        bool pressed = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
        if (pressed) presses++;
    }
}
```

## ボタンと操作の対応 [#which-button-is-which]

| フィールドとボタン | デスクトップ | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | マウスの左ボタン（Interact） | 右コントローラーのトリガー |
| `GripRight`, `CVRButton.GripRight` | マウスの右ボタン（Grab） | 右コントローラーのグリップ |
| `InteractLeft`, `GripLeft` | マウスでは使いません | 左コントローラーのトリガーとグリップ |
| `CVRButton.Jump` | Space キー | コントローラーのジャンプ操作 |
| `CVRButton.Sprint` | Shift キー | コントローラーのダッシュ操作 |
| `Movement` | 移動キー | 移動スティック |
| `Look` | マウスの移動 | 旋回スティック |

デスクトップではインタラクトとグリップの値が `0` または `1` になり、VR では 0 から 1 のアナログ値になります。表のデスクトップ欄は、ゲームに固定されているキーボードとマウスの割り当てです。現行のゲームビルドでは変更できません。Keyboard Sprint Mode を Always に設定しているプレイヤーは Sprint が常に押されている状態になるため、Shift キーを押していなくても `CVRButton.Sprint` が押下中を示すことがあります。`CVRInput` にはメニューが開いているか、文字入力中かを示す状態がありません。メニューを操作するためのクリックにプロップが反応しないようにする方法は、[プロップスクリプトの実装ガイド](../prop-scripting.md)で確認できます。

## 入力の読み取り [#reading]

直近の入力フレームの値が渡されるため、`Update` 以降のイベントでは最新の値を読み取れます。

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class InputRead : WasmBehaviour
{
    void Update()
    {
        // Buttons (see the caveats below before you use the other helpers)
        bool sprinting    = CVRInput.GetButtonDown(CVRButton.Sprint);    // held now
        bool wasSprinting = CVRInput.WasButtonDown(CVRButton.Sprint);    // held last input frame
        bool jumpPressed  = CVRInput.GetButtonDown(CVRButton.Jump) && !CVRInput.WasButtonDown(CVRButton.Jump);

        // Analog values
        Vector3 move  = CVRInput.Movement;
        Vector2 look  = CVRInput.Look;
        float trigger = CVRInput.InteractRight;   // 0..1
        float grip    = CVRInput.GripLeft;        // 0..1

        // Previous input frame
        Vector3 lastMove = CVRInput.LastMovement;
    }
}
```

| 現在の値 | 前の入力フレームの値 | 差分 |
| --- | --- | --- |
| `Vector3 Movement` | `LastMovement` | `MovementDelta` |
| `Vector2 Look` | `LastLook` | `LookDelta` |
| `float InteractRight`, `float InteractLeft` | `LastInteractRight`, `LastInteractLeft` | `InteractRightDelta`, `InteractLeftDelta` |
| `float GripRight`, `float GripLeft` | `LastGripRight`, `LastGripLeft` | `GripRightDelta`, `GripLeftDelta` |

## モジュール 0.0.86 での注意点 [#caveats-in-module-0086]

CCK WASM モジュール 0.0.86 では、ボタンの状態を取得するメソッドや差分のプロパティの動作が、名前から想定される動作と異なります。

| メンバー | 実際の戻り値 |
| --- | --- |
| `bool GetButtonDown(CVRButton button)` | ボタンを押したフレームだけでなく、押し続けている間も `true` |
| `bool WasButtonDown(CVRButton button)` | 前の入力フレームでボタンが押されていれば `true` |
| `bool WasPressedThisFrame(CVRButton button)` | このフレームでボタンの状態が変化した場合に `true`（押したときも離したときも同じ） |
| `bool WasReleasedThisFrame(CVRButton button)` | `WasPressedThisFrame` と同じ値 |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` などの差分 | 前の値から現在の値を引いた値で、一般的な差分とは符号が逆 |

ボタンを押した瞬間と離した瞬間を検出するには、現在と前の入力フレームの押下状態を比較します。

```csharp
bool held     = CVRInput.GetButtonDown(CVRButton.InteractRight);
bool pressed  = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool released = !held && CVRInput.WasButtonDown(CVRButton.InteractRight);
```

## ボタン [#buttons]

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

## 入力の上書き（ワールドスクリプト） [#overriding-world-scripts]

```csharp
public static void SetButton(CVRButton button, bool state);
public static void SetAllButtons(CVRButton buttons);
public static void SetMovement(Vector3 movement);
public static void SetLook(Vector2 look);
public static void SetInteractRight(float interact);
public static void SetInteractLeft(float interact);
public static void SetGripRight(float grip);
public static void SetGripLeft(float grip);
```

設定した値は、その入力フレームのプレイヤーの実際の入力（移動、視点操作、ジャンプ、ダッシュ、インタラクトとグリップの値）を置き換えます。条件は 3 つあります。ワールドスクリプトであること、ワールド内の少なくとも 1 つのビヘイビアーで `OnInputReady` を定義していること、そして `OnInputReady` 内で値を設定することです。ゲームは呼び出しの直前に毎回最新の入力値を書き込み、呼び出しの直後にだけスクリプトが設定した値を読み戻すためです。プロップやアバターでもセッターはコンパイルできますが、そのスクリプトが持つ値の複製が変わるだけで、ゲームには反映されません。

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

ゲームはインタラクトとグリップのボタン状態の変化から押下と解放を判定します。そのため、1 フレームだけボタンをオンにし、次のフレームでオフにすると、クリックとして扱われます。

## OnInputReady [#oninputready]

`void OnInputReady()` は、クライアント上のすべてのワールド、プロップ、アバタースクリプトのうち、このメソッドを定義している有効なビヘイビアーごとに、入力フレームに 1 回実行されます。名前から初期化イベントのように見えますが、実際には繰り返し実行されます。ゲームの入力更新処理中に実行され、ほかのイベントと同じ実行時間の制限を受けるため（[制限](../limits.md)を参照）、短時間で処理を終えるようにします。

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

1 入力フレーム分のデータを表す構造体です。通常は `CVRInput` のプロパティから値を読み取ります。

## 関連ページ [#related]

`OnInputReady` とその他のイベントについては[イベント](../events.md)を参照します。入力ではなく移動の物理挙動を変更するには、[LocalPlayer.CharacterController](character-controller.md) を使います。`UnityEngine.Input` はワールドスクリプト専用です。詳細は [UnityEngine の公開 API](unity-surface.md#input) で確認できます。
