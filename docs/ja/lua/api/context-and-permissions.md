---
title: "実行コンテキストと権限"
description: "ChilloutVR の Lua スクリプトを実行するプレイヤーの範囲、アバター、プロップ、ワールドで読み取りや変更が可能な対象、許可されていない呼び出しで発生するエラーを説明します。"
tags: [lua, permissions, security]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "fbaf00101ae7"
---

Lua スクリプトは、一緒にアップロードされたコンテンツ内で実行されます。ゲームは呼び出しのたびに 3 つの条件を確認します。スクリプトが属するコンテンツの種別（アバター、プロップ、ワールド）、ローカルプレイヤーがそのコンテンツのオーナーかどうか、操作対象のオブジェクトがスクリプトと同じコンテンツに属しているかどうかです。読み取りはほぼどこでも可能ですが、変更できるのは主にスクリプトが属するコンテンツに限られ、オーナーにしか許可されていない呼び出しもあります。許可されていない呼び出しではエラーが発生してスクリプトが停止するため、このページではそうしたエラーを防ぐ書き方を中心に説明します。

## スクリプトの実行対象となるプレイヤー [#which-players-run-your-script]

Lua にはネットワーク通信の機能がないため、スクリプトを実行するプレイヤーはそれぞれの PC でスクリプトのコピーを実行します。どのプレイヤーのクライアントで実行されるかは、コンテンツ種別と `CVR Lua ClientBehaviour` コンポーネントにある実行対象のトグルで決まります。

| コンテンツ | トグルがオン（既定） | トグルがオフ |
| --- | --- | --- |
| アバター（"Run only for Avatar's Wearer"） | アバターを使用しているプレイヤーのクライアントだけでスクリプトが実行されます。ほかのプレイヤーのクライアントでは一切起動しません。 | アバターを読み込むすべてのクライアントで、それぞれスクリプトのコピーが実行されます。`IsWornByMe` が `true` になるのは、アバターを使用しているプレイヤーのクライアントだけです。 |
| プロップ（"Run only for Prop's Spawner"） | プロップをスポーンしたプレイヤーのクライアントだけでスクリプトが実行されます。ほかのクライアントでは、プロップを読み込む際にコンポーネントが削除されます。 | プロップを読み込むすべてのクライアントで、それぞれスクリプトのコピーが実行されます。`IsSpawnedByMe` が `true` になるのは、プロップをスポーンしたプレイヤーのクライアントだけです。 |

ワールドスクリプトにはこのトグルがなく、ワールドにいるすべてのプレイヤーがそれぞれスクリプトのコピーを実行します。

アバターの Animator ではできないアニメーションを各クライアントで動かすなど、そのコンテンツを見る全員のクライアントでコードを実行する必要がある場合を除き、トグルはオンのままにします。アバターでオフにすると CCK に警告が表示されます。

プレイヤーはスクリプトをブロックすることもできます。ゲームの設定にあるコンテンツフィルターには、アバター用とプロップ用それぞれに Scripts フィルターがあります。既定ではどちらも、フレンドが使用しているアバターやスポーンしたプロップのスクリプトだけを実行します。ローカルプレイヤー自身のアバターやプロップもフレンドと同じ扱いになります。個別モデレーションでアバターを強制表示する（Quick Menu のプレイヤー一覧にある Avatar Visibility の Force Show を使う）と、フィルターでブロックされるはずのスクリプトも実行されます。プロップの強制表示では、この動作は適用されません。ワールドスクリプトはこれらのフィルターの影響を受けません。フィルターの設定値は[コンテンツフィルター](/cck/content-filtering#filter-settings)で確認できます。

スクリプトがブロックされてもプレイヤーにはメッセージなどは表示されず、スクリプトが起動しないだけです。また、スクリプトが実行されるのは、任意で参加する Steam ブランチ public-scripting と public-nightly に限られます。既定の public ブランチではすべてのコンテンツから Lua コンポーネントが削除されます。スクリプトが実行されない場合でも、見た目や動作に大きな支障がないようにアバターやプロップを作成します。

Lua からプレイヤー間でメッセージを送ることはできませんが、全員に同じ結果を表示することは可能です。トグルをオンのままにして、オーナーのクライアントで実行されるスクリプトだけが処理結果を決め、ゲームがすでに同期しているものを変更します。プロップでは、ルート（`CVR Spawnable` が付いているオブジェクト）や子の同期を設定した子オブジェクトを移動すると、全員に反映されます。`SetValue(index, value)` をプロップの `CVR Spawnable` で呼び出して同期値を変更すると（インデックス `0` は Inspector の先頭の項目です。コンポーネントを検索する前に `CVR.CCK` モジュールを読み込みます）、対応する Animator パラメーターの値が全員のクライアントで変わります。アバターでは、使用中のプレイヤー自身のアバターに対して `SetParameter` を呼び出すと、メニューから変更した場合と同じように同期パラメーターの値が全員に反映されます（[AvatarAPI](./avatar-api#animator-parameters)）。

## オブジェクトの読み取りと変更 [#reading-and-changing-objects]

スクリプトから参照できるものは、ほかのプレイヤーのアバター、ほかのプレイヤーがスポーンしたプロップ、ワールド内のオブジェクト、レイキャストで当たった対象など、ほぼすべて読み取れます。表の下で説明する一部のメソッドを除き、変更できるのはスクリプトが属するコンテンツ内のオブジェクトだけです。

| スクリプトが属するコンテンツ | 変更可能なオブジェクト |
| --- | --- |
| アバター | アバターのルート以下のすべてのオブジェクト。 |
| プロップ | プロップのルート（`CVR Spawnable` が付いているオブジェクト）以下のすべてのオブジェクト。 |
| ワールド | ワールドのシーン内にあるオブジェクト。 |

スクリプトが属するコンテンツの外にあるオブジェクトでは、すべてのプロパティのセッターでエラーが発生します。`SetActive`、`Transform` のメソッド、`Animator` のセッターなど、状態を変更するメソッドの大半も同様です。一部のメソッドではこのチェックがなく、スクリプトから参照できるオブジェクトならどれに対しても呼び出せます。たとえば `Rigidbody.AddForce` などの力を加えるメソッド、`AudioSource.Play` と `Stop`、`SkinnedMeshRenderer.SetBlendShapeWeight`、TextMeshPro のテキストに対する `SetText`、任意のアバターに対する `SetParameter`（[AvatarAPI](./avatar-api#animator-parameters)）、`CVRSpawnable.SetValue`、`CVRPickupObject` の大半のメソッド、`CVRAttachment.DeAttach`、ほかのスクリプトの `CallGlobalFunction`、`Crash`、`Destroy`（いずれも `CVR Lua ClientBehaviour` のメソッド）（[Lua Behaviour](./lua-behaviour)）です。ほかのコンテンツのスクリプトからも同様にこれらを呼び出せるため、呼び出されても動作に支障がないようにコンテンツを作成します。コードから `UnityEngine.GameObject("name")` で作成したオブジェクトは、スクリプトが属するコンテンツと一緒に削除されます。ただし、コンテンツのルートの子にはならず、シーンの最上位に配置されるため、アバターやプロップのスクリプトからはコンテンツ外のオブジェクトとして扱われます。

```lua
UnityEngine = require("UnityEngine")

function Update()
    local other = PlayerAPI.GetClosestPlayer(transform.position)
    -- The closest player can be you, so skip the local player.
    if other == nil or other.IsLocal then return end

    -- Reading another player's avatar is fine.
    local head = other.Avatar.GetBonePosition(UnityEngine.HumanBodyBones.Head)
    if head == nil then return end

    -- Changing your own objects is fine.
    transform.LookAt(head)

    -- Changing an object inside someone else's prop raises
    -- "Access to property position (set) denied in a EXTERNAL_CONTENT scope context."
    -- someoneElsesProp.RootTransform.position = head
end
```

[Bound Objects](./globals#bound-objects)にも同じルールが適用されます。コンテンツ外を参照する項目は `nil` となり、その理由がスクリプトログに記録されます。プレハブを登録できるのはワールドスクリプトだけです。

## オーナーだけが実行できる呼び出し [#calls-that-need-the-owner]

アバターのオーナーはそのアバターを使用しているプレイヤー、プロップのオーナーはそのプロップをスポーンしたプレイヤーです。ワールドスクリプトは常にオーナーとして扱われます。実行対象のトグルがオンならオーナーのクライアントでしか実行されないため、次の制限を意識する必要があるのはトグルをオフにした場合です。

| 呼び出し | 呼び出し可能なプレイヤー |
| --- | --- |
| `Player.Respawn()`、`SetFlight(...)`、`SetImmobilized(...)`、`SwitchAvatar(...)` | オーナー。[PlayerAPI](./player-api#who-can-call-what)を参照。 |
| `Player.SetBodyControlHeadWeight(...)` など、ウェイトを設定する `SetBodyControl*` | オーナー。 |
| `Storage.Private`、および両方のストレージの `Set*` と `Clear()` | オーナー。`Storage.Public` は誰でも読み取れます。[Storage](./storage)を参照。 |

`TeleportPlayerTo`、`AddForce`、`SetPosition` などの移動に関する呼び出しは、オーナー以外からも実行できます。ただし、対象プレイヤー自身の移動設定とワールドの両方で許可されている場合に限り、ゲームが適用します。詳細は[呼び出し条件](./player-api#who-can-call-what)で確認できます。

## 特定のコンテンツ種別でのみ使える呼び出し [#calls-that-only-work-on-one-content-type]

API の大半はアバター、プロップ、ワールドのどのスクリプトでも使えます。次の機能は、利用できるコンテンツ種別が限られます。

| 利用可能なコンテンツ | メンバー |
| --- | --- |
| ワールドスクリプト | メッシュの作成（`UnityEngine.Mesh()` または `UnityEngine.NewMesh()`）、`Mesh` と `MeshFilter` の全メンバー、`CharacterController`、`RenderSettings`、`GameObject.Instantiate`、`GameObject.CreatePrimitive`、`Physics.IgnoreLayerCollision`、`Physics.RebuildBroadphaseRegions`、`Camera.GetSkyboxMaterial`、CCK の `CVRVideoPlayer` とそのプレイリスト、`CVRVariableBuffer`、`RCC` の API。 |
| アバタースクリプト | `AvatarAPI.CurrentAvatar`、`UnityEngine.AudioRenderer`（アバターを使用しているプレイヤーのみ）。 |

対応していないコンテンツ種別からこれらを呼び出すと、`Access to property CurrentAvatar (get) denied in a PROP object context.` のように、コンテンツ種別が記載されたエラーが発生します。

## 呼び出しが拒否された場合 [#when-a-call-is-denied]

呼び出しが拒否されると Lua エラーが発生し、どのアクセスチェックで拒否されたかがメッセージに表示されます。

```text
Access to method Respawn denied in a OTHER owner context.
Access to property CurrentAvatar (get) denied in a WORLD object context.
Access to property position (set) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) .ctor() denied in a PROP object context.
```

エラーが発生すると、呼び出し元のイベントの処理が打ち切られ、スクリプトも完全に停止します。ゲームは `Script Runtime Exception (Deferred): ...` に続けてメッセージと行番号をログに記録し、コンポーネントを無効にします。コンテンツを再読み込みするまでスクリプトは停止したままです。`pcall` と `xpcall` は利用できず、スクリプトでエラーを捕捉できないため、呼び出す前に条件を確認します。ゲームはエラーの直前に `<CVRLuaContext` で始まる行もログに記録します。この行には、スクリプトの実行時のコンテンツ種別とオーナーの情報が表示されます。

| メッセージの表示 | 意味 | 対処方法 |
| --- | --- | --- |
| `AVATAR`、`PROP` または `WORLD object context` | このコンテンツ種別ではメンバーを利用できません。 | 上の表を参照するか、対応するコンテンツ種別にコードを移します。複数のコンテンツ種別で共通のスクリプトを使う場合は、先に `RunningInAvatar`、`RunningInProp`、`RunningInWorld` で確認します。 |
| `OTHER owner context` | このクライアントのプレイヤーは、そのアバターを使用しているプレイヤー、またはそのプロップをスポーンしたプレイヤーではありません。 | `IsWornByMe` または `IsSpawnedByMe` が真でなければ処理を終了するか、実行対象のトグルをオンのままにします。 |
| `EXTERNAL_CONTENT scope context` | オブジェクトが別のアバター、プロップ、またはワールドに属しています。 | 読み取りだけにとどめ、変更するのはスクリプトが属するコンテンツ内のオブジェクトにします。 |
| `INTERNAL scope context` | プレイヤーのリグやメニューなど、ゲーム本体のオブジェクトです。 | オブジェクトを直接操作せず、ゲーム API（`PlayerAPI`、`AvatarAPI`）を使います。 |
| `NONE scope context` | シーン内のオブジェクトではなくプレハブアセットです。 | Lua からプレハブアセットを読み取ったり変更したりすることはできず、どのメンバーでもこのエラーが発生します。ワールドスクリプトではプレハブを登録して `GameObject.Instantiate` に渡し、作成したコピーを操作できます。 |

## 共通コードの呼び出し前のチェック [#guarding-shared-code]

コンテンツを見るプレイヤーのクライアントでも実行される可能性があるスクリプトや、複数のコンテンツ種別で使い回すスクリプトでは、オーナー専用または特定のコンテンツ種別に限られるメンバーを呼び出す前に条件を確認します。

```lua
UnityEngine = require("UnityEngine")
CVR = require("CVR")

local function IsOwner()
    if RunningInAvatar then return IsWornByMe end
    if RunningInProp then return IsSpawnedByMe end
    return true -- world scripts always count as owner
end

function OnTriggerEnter(other)
    if not IsOwner() then return end
    -- Only react to the local player's own collider.
    if other.gameObject.layer ~= CVR.CVRLayers.PlayerLocal then return end
    PlayerAPI.LocalPlayer.Respawn()
end
```

`UnityEngine` を読み込むことで、ゲームがコライダーを `OnTriggerEnter` に渡せるようになります（[イベント](./events#how-the-game-finds-your-functions)）。レイヤーのチェックによって、ほかのプレイヤーのコライダーやプロップが触れてもローカルプレイヤーはリスポーンしません。

これらのチェックは、各プレイヤーの PC で個別に行われます。判定の対象はそのクライアント上でのスクリプトの動作であり、インスタンス全体で誰に何を許可するかを決めるものではありません。重要な処理に関わる注意点は[セキュリティ](../security)で説明しています。

## 関連ページ [#related]

[グローバル名](./globals)では実行コンテキストを表すフラグを、[イベント](./events)ではゲームが呼び出す関数を、[バインディング一覧](./bindings)では Lua から参照できる型を確認できます。WASM スクリプトでも同様の権限モデルが使われています。詳細は WASM の[権限](/wasm/permissions)を参照します。
