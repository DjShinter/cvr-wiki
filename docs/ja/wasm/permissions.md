---
title: スクリプトからアクセスできるもの
description: "ChilloutVR WASM がワールド、プロップ、アバターで読み取りや変更が可能なオブジェクト、オーナー限定の呼び出し、拒否時の例外を解説します。"
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "e08ab2fd2623"
---

スクリプトは参照を取得できるものの大半を読み取れますが、変更できるのはスクリプトが属するコンテンツ内のオブジェクトだけです。また、`Prop.Destroy()` はコンテンツのオーナーのクライアントでのみ動作します。ワールド、プロップ、アバターでどのオブジェクトがスクリプトの属するコンテンツと見なされるか、呼び出しが拒否された場合の動作、アクセス規則に沿ったコードの書き方を説明します。

ここで扱う規則は、ファイルの保存、ユーザー ID の取得、Web リクエストをワールドに許可するためにプレイヤーに表示される[ワールド権限](world-permissions.md)とは別のものです。

## アクセス規則の概要 [#the-rules-at-a-glance]

| | ワールドスクリプト | プロップスクリプト | アバタースクリプト（現行のゲームビルド） |
| --- | --- | --- | --- |
| 使用できる API | すべて | オブジェクトの作成、グローバルな設定、入力、ワールドのサービスを除く（[ワールドスクリプト専用の呼び出し](architecture.md#what-only-world-scripts-can-call)を参照） | プロップと同じ |
| 変更できるオブジェクト | ワールドのシーン内のすべて | そのプロップ内のオブジェクト | なし |
| 読み取れるオブジェクト | 参照できるものすべて（プレハブアセットを除く） | ワールドと同じ | アクセスチェックを行わない CVR のゲッターで取得できるもののみ |
| `Prop.Destroy()`（唯一のオーナー限定の呼び出し） | すべてのクライアントで許可 | スポーンしたプレイヤーのクライアントのみ | 不可 |
| `WasmUtils.GetOwnerContext()` | `Any` | スポーンしたプレイヤーでは `Self`、ほかのクライアントでは `Other` | `None` |

## スクリプトが属するコンテンツの範囲 [#what-counts-as-your-own-content]

ワールドスクリプトでは、ワールドのシーン内にあるすべてのオブジェクトが対象です。プレイヤー、アバター、プロップ、ポータル、ゲームがメニューや各種機能のために追加するオブジェクトは、ワールド内に存在していてもワールドのシーンには含まれません。そのため、ワールドスクリプトから読み取ることはできますが、変更はできません。

プロップスクリプトでは、CVR Spawnable が付いたオブジェクトと、その階層下のすべてのオブジェクトが対象です。ワールド、ほかのプロップ、プレイヤー、アバターは対象外です。

Inspector のフィールドに割り当てたマテリアル、メッシュ、テクスチャ、オーディオクリップなどのアセットも、スクリプトが属するコンテンツに含まれます。プロジェクト内のプレハブアセットはどのコンテンツにも属さず、アクセスチェックを伴う呼び出しがすべて失敗するため、読み取りや `Instantiate` はできません。複製したいオブジェクトはシーンまたはプロップ内に配置し（非アクティブのままで構いません）、そちらを参照します。`Instantiate` で作成された複製は、元のオブジェクトと同じコンテンツに属します。

ゲームは、スクリプトが最初にオブジェクトの参照を取得した時点で所属を判定します。その後、オブジェクトを別の親の下に移動しても判定結果は変わりません。`WasmUtils.GetScopeContext(obj)` でその結果を取得できます。スクリプトが属するコンテンツ内のオブジェクトなら `CVRScriptScopeContext.Self`、それ以外の参照可能なオブジェクトなら `ExternalContent`、プレハブアセットなら `None` が返ります。

## 読み取りと変更 [#reading-and-changing]

Unity オブジェクトのゲッターは、`transform.position`、`renderer.enabled`、`light.color` など、その大半がスクリプトが属するコンテンツ内のオブジェクトにも、参照可能なほかのオブジェクトにも使えます。`transform.position` の設定、`SetActive`、`Destroy`、`AudioSource.Play` など、状態を変更するセッターやメソッドはスクリプトが属するコンテンツ内のオブジェクトに限って使えます。一部のメンバーには異なる規則があり、[型リファレンス](/wasm/api/types/)の各ページで確認できます。

CVR のゲッターの大半（`Player`、`Avatar`、`AvatarPoint`、`Prop`、`Portal`、`LocalPlayer.CharacterController` のゲッター）と `Networking` の呼び出しにはアクセスチェックがありません。一部の CVR の呼び出しは、対象の所属を問わず実行できます。`LocalPlayer.Respawn()`、`LocalPlayer.CharacterController` の移動メソッド、`Portal.SetPosition` と `SetRotation`、`Avatar` と `Prop` の衝突レイヤーを設定するメソッドは、ワールドスクリプトとプロップスクリプトからすべてのクライアントで使えます。プロップスクリプトは、プロップを読み込んでスクリプトの実行を許可したすべてのクライアント（既定ではスポーンしたプレイヤーとそのフレンド）で動作します。プロップで実行するクライアントを限定せずに `LocalPlayer.CharacterController.MoveTo(...)` を呼び出すと、それぞれのローカルプレイヤーが移動します。このような処理は、操作したプレイヤーだけで動くボタンの押下イベントから呼び出すか、`WasmUtils.GetOwnerContext()` で確認するなど、実際に処理すべきクライアントでのみ実行します。

## 呼び出しが拒否された場合の動作 [#when-a-call-is-refused]

拒否された呼び出しでは例外が発生します。ゲームはまず次のようなログを出力します。

```text
Transform_set_position_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.
```

続いてスクリプトに例外をスローします。現行のゲームビルドでは、この例外は `WasmScripting.WasmRemoteException`（`WasmAccessDeniedException` ではありません）なので、`Exception` を捕捉してメッセージを読み取ります。メッセージには呼び出し名と、どの規則によって拒否されたかが記載されます。

| メッセージ | 意味 |
| --- | --- |
| `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` | スクリプトが属するコンテンツの外にあるオブジェクトを変更しようとしました。 |
| `Transform_get_position_1 requires Self or ExternalContent scope, the target object is None.` | 対象がプレハブアセットで、アクセスできません。 |
| `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.` | オーナー（この場合はプロップをスポーンしたプレイヤー）のクライアントでのみ使用できる呼び出しです。 |
| `Transform_get_position_1 requires Any owner context, this script runs as None.` | アバタースクリプトでアクセスチェックが行われました（後述）。 |

各メッセージの先頭にあるのは呼び出したメンバーのゲーム内での名前で、末尾の番号はオーバーロードを区別するためのものです。`Transform_set_position_1` は `transform.position` のセッター、`Transform_get_position_1` はそのゲッター、`Prop_fn_Destroy_1` は `Prop.Destroy()` を指します。

例外を捕捉しない場合、そのイベントの残りの処理はスキップされ、モジュールが例外を再度エラーとしてログに出力します（[スクリプトの実行の仕組み](architecture.md#when-your-script-throws)を参照）。プレイヤーの画面には何も表示されません。

プロップでの `FileStorage.WriteFile` や `RenderSettings.fog` の設定のように、そのコンテンツの種類に対応していない呼び出しでは、例外もログも発生せず、何も処理されません。戻り値がある場合は既定値が返ります。結果で判定することはできないため、呼び出し前にコンテンツの種類を確認します。

## アバタースクリプト [#avatar-scripts]

現行のゲームビルドでは、アバタースクリプトはアバターを使用しているプレイヤーのクライアントも含め、すべてのクライアントでオーナーがいない状態で動作します。この状態ではアクセスチェックを通過できないため、チェックを伴うメンバーはすべて例外をスローします。`transform.position` や `Time.deltaTime` のようなゲッターを含め、Unity のほぼすべてのメンバーと `Player.GetUsername()` が該当します。ゲッターでは `... requires Any owner context, this script runs as None.`、アバター内のオブジェクトを変更すると `... requires Self scope, the target object is ExternalContent.` というエラーが発生します。アバター内のオブジェクトさえもスクリプトが属するコンテンツに含まれないためです。Unity エディターの CCK テストモードではこの挙動を再現できず、そこで動作したアバタースクリプトもゲーム内では失敗することがあります。

引き続き使える機能は、`Debug.Log` と同系統のメソッド、`Object.ToString` と `Object.GetHashCode`、アクセスチェックのない CVR のゲッター（`Player.GetAllPlayers`、`Player.GetNetworkId`、`Player.GetViewPoint`、`Avatar`、`AvatarPoint`、`Prop`、`Portal` のゲッター、`LocalPlayer.PlayerObject`）、`WasmUtils.GetOwnerContext()`、`Networking` の呼び出し、通常の C# の `Vector3`、`Quaternion`、`Mathf` による演算です。見た目に反映する処理やネットワークを介して共有する処理は、アバターを使用するプレイヤーがスポーンまたは取り付けるプロップに実装します（[アクセサリーの切り替え](/wasm/examples/avatar/accessory-toggle/)を参照）。

次のアバタースクリプトは、動作する呼び出しだけを使っています。

```csharp
using CVR;
using UnityEngine;
using WasmScripting;
using Avatar = CVR.Avatar;

// Avatar script: only CVR getters without an access check work in the current game build.
public partial class AvatarReader : WasmBehaviour
{
    private int frames;

    void Update()
    {
        if (++frames % 600 != 0) return;   // counting frames needs no game call

        Avatar avatar = Avatar.GetCurrentAvatar();
        Player wearer = avatar.GetWearer();
        Vector3 head = wearer.GetViewPoint().GetPointPosition();
        Debug.Log("[AvatarReader] " + avatar.GetName() + " worn by " + wearer.GetNetworkId() + ", head at " + head);

        // transform.position, SetActive, Time.deltaTime and GetUsername throw here.
    }
}
```

## 実装例 [#worked-examples]

### プロップ内のパーツの移動 [#a-prop-moving-its-own-parts]

プロップでは子オブジェクトを移動でき、ほかのオブジェクトも読み取れます。次のプロップスクリプトでは、書き込み前にオブジェクトがそのプロップに属するかを確認し、判定が間違っていた場合に備えて例外も捕捉します。

```csharp
using System;
using UnityEngine;
using WasmScripting;

public partial class PropMover : WasmBehaviour
{
    public Transform lid;           // a child of this prop
    public Transform somethingElse; // any object, maybe outside the prop

    void Start()
    {
        lid.localPosition += Vector3.up * 0.1f;   // allowed: inside your own content

        Vector3 seen = somethingElse.position;     // reading works on any object you can reach
        if (WasmUtils.GetScopeContext(somethingElse) != CVRScriptScopeContext.Self)
        {
            Debug.Log("[Mover] not ours, only reading it at " + seen);
            return;
        }

        try
        {
            somethingElse.position = seen + Vector3.forward;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Mover] " + e.GetBaseException().Message);
        }
    }
}
```

### オーナー限定の呼び出し [#owner-only-calls]

唯一のオーナー限定の呼び出しは `Prop.Destroy()` です。プロップをスポーンしたプレイヤーのクライアント上のプロップスクリプト、またはワールドスクリプトのみが呼び出せます。スポーンしたプレイヤーのクライアントで実行すると、すべてのプレイヤーからプロップが消えます。ほかのクライアントで、たとえばワールドスクリプトがあるプレイヤーのボタン操作に応じて実行した場合は、そのクライアント上でのみプロップが非表示になります。ほかのクライアントで例外が発生しないよう、先にオーナーを確認します。

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class PropCleaner : WasmBehaviour
{
    [ExternallyVisible]
    public void DeleteThisProp()
    {
        // Only the spawner's copy may delete the prop. Other clients would throw.
        if (WasmUtils.GetOwnerContext() != CVRScriptOwnerContext.Self) return;

        Prop.GetCurrentProp().Destroy();
    }
}
```

### ワールドでのプレイヤー情報の取得とオブジェクトの移動 [#a-world-reading-players-and-moving-its-own-objects]

ワールドスクリプトはすべてのプレイヤーの情報を読み取れますが、移動できるのはワールド内のオブジェクトだけです。次の例では、最も高い位置に立っているプレイヤーを矢印で指します。

```csharp
using System.Collections.Generic;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class PlayerTracker : WasmBehaviour
{
    public Transform pointer;   // an object in this world
    private readonly List<Player> players = new List<Player>();

    void Start()
    {
        // In a world, OnPlayerJoined also reports the players who were already in the
        // instance when you joined, so OnPlayerJoined skips anyone already in the list.
        players.AddRange(Player.GetAllPlayers());
    }

    void OnPlayerJoined(Player player) { if (!players.Contains(player)) players.Add(player); }
    void OnPlayerLeft(Player player)   { players.Remove(player); }

    void Update()
    {
        Player highest = null;
        float best = float.MinValue;
        foreach (Player p in players)
        {
            if (p == null) continue;
            float y = p.GetViewPoint().GetPointPosition().y;   // reading another player is allowed
            if (y > best) { best = y; highest = p; }
        }

        if (highest != null)
            pointer.position = highest.GetViewPoint().GetPointPosition() + Vector3.up * 0.5f;   // writing your own object
    }
}
```

## アクセス可否の目安 [#rules-of-thumb]

| 症状 | 原因と対処 |
| --- | --- |
| `requires Self scope, the target object is ExternalContent` | スクリプトが属するコンテンツの外にあるものを変更しました。ワールドまたはプロップ内の子オブジェクトを参照するか、ネットワーク通信でオーナーに処理を依頼します。 |
| `the target object is None` | 参照先がプレハブアセットです。シーンやプロップ内のオブジェクトを参照します。 |
| `requires Self owner context, this script runs as Other` | スポーンしたプレイヤーのクライアントでのみ使える呼び出しです。事前に `WasmUtils.GetOwnerContext()` で確認するか、スポーンしたプレイヤーにメッセージを送信します。 |
| `this script runs as None` | アバタースクリプトでアクセスチェックが行われました。[アバタースクリプト](#avatar-scripts)に記載された呼び出しだけを使うか、処理をプロップに移します。 |
| 例外が発生せず何も起きない | ワールド専用の機能をプロップやアバターのスクリプトで呼び出しています。`#if CVR_SCRIPTING_CONTEXT_WORLD` を使います（[WASM スクリプトの作成](authoring.md#compile-defines)を参照）。 |
| Unity エディターでは動作するがゲーム内では動作しない | エディターのテストモードでは、すべてのスクリプトがオーナーとして完全なアクセス権限で動作します。ゲーム内でテストします。Build & Test のコンテンツはローカルクライアントにしか存在しないため、オーナー限定の処理はアップロード済みのビルドと 2 つ目のクライアントを使って確認します。 |

## 関連ページ [#related]

[スクリプトの実行の仕組み](architecture.md)ではコンテンツの種類とオブジェクト参照、[ワールド権限](world-permissions.md)ではプレイヤーの許可が必要な機能、[CVR API](api/cvr-bindings.md)では各 CVR の呼び出しの規則を確認できます。
