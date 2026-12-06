---
title: API の規約
description: CVR の型では Get と Set のメソッドを使い、Unity の型では従来どおりプロパティを使う理由と、WASM API の移動先を説明します。
tags: [wasm, api, conventions]
sourceHash: "a50cd7b5125a"
---

CVR の API では、呼び出すたびに相互運用のためのマーシャリングが発生することが分かるよう、`Get*()` と `Set*()` をメソッドとして明示しています。UnityEngine やライブラリの API は、従来どおりプロパティで値にアクセスします。クローズドテスト中は公開される API が変わり、破壊的変更が入ることもあります。これまで使っていたプロパティがメソッドに変わった場合は、このページで移行先を確認できます。

## CCK 4.0.3-Preview.2-WASM の公開 API [#author-facing-surface-as-of-cck-403-preview2-wasm]

### CVR の型でのメソッド呼び出し [#methods-not-properties-on-cvr-types]

ラップしたホストオブジェクトを返す処理や、VM の境界を越える処理は、いずれもメソッドとして公開されています。

```csharp
// Player
string   userId    = player.GetUserId();
string   name      = player.GetUsername();
short    netId     = player.GetNetworkId();
GameObject rootGO  = player.GetGameObject();
AvatarPoint view   = player.GetViewPoint();
AvatarPoint voice  = player.GetVoicePoint();
Avatar   avatar    = player.GetWornAvatar();
Prop[]   spawned   = player.GetSpawnedProps();

// Avatar
Player   wearer    = avatar.GetWearer();
string   aName     = avatar.GetName();
string   aId       = avatar.GetContentId();
GameObject aRoot   = avatar.GetRootObject();
Transform  aT      = avatar.GetRootTransform();
avatar.SetCollisionExcludeLayers(someLayerMask);
LayerMask exclude  = avatar.GetCollisionExcludeLayers();
avatar.ResetCollisionExcludeLayers();

// Prop
Player   spawner   = prop.GetSpawner();
string   pName     = prop.GetName();
string   pId       = prop.GetContentId();
GameObject pRoot   = prop.GetRootObject();
Transform  pT      = prop.GetRootTransform();
prop.Destroy();

// World
World world = World.GetCurrentWorld();
string wName = world.Name;          // one of the few remaining property accessors
string wId   = world.ContentId;
```

呼び出すたびに、ホストとゲストの境界を越えてデータを渡すためのマーシャリングが発生します。プロパティの参照に比べ、メソッド呼び出しはその場で処理が走ると分かりやすく、たとえば短時間に何度も回るループで `player.Username` を読み取るたびにホストとの往復が発生する、といった見落としを防げます。

### 移行前の形式が残るプロパティ [#legacy-properties-that-remain]

メソッドへの移行は CVR のすべての型で済んでいるわけではなく、`CVR.Portal` では一部の値に引き続きプロパティでアクセスします。

```csharp
Player   pSpawner = portal.Spawner;       // still a property
GameObject pRoot  = portal.RootObject;    // still a property
Transform  pT     = portal.RootTransform; // still a property
Vector3  pos      = portal.GetPosition(); // method
portal.SetPosition(newPos);               // method
bool     anchored = portal.IsAnchored();  // method
```

`CVR.World` の `Name` と `ContentId` も現時点ではプロパティですが、今後のプレビュービルドで `Get*()` メソッドに変わる可能性があります。ゲームの public-scripting 2026-11-28 版（ビルド 27001621）では、`World` のホスト関数を呼び出すと、3 つのうちどれでも `NotImplementedException` が発生します。

### UnityEngine と TMPro のプロパティ [#unityengine--tmpro-unchanged]

Unity のプロパティには、バインディング経由でも通常の Unity コードと同じ構文でアクセスできます。

```csharp
transform.position        // property
transform.localPosition   // property
rigidbody.mass            // property
display.text              // property on TextMeshProUGUI
```

スコープによる制限がある Unity のプロパティでは、バインダーがセッターへのアクセスをチェックするため、書き込みには通常 `CVRScriptScopeContext.Self` が必要です。スコープごとの判断基準は[権限の判断の目安](permissions.md#rules-of-thumb)で確認できます。

## `WasmScripting` の静的クラス [#static-types-in-wasmscripting]

補助機能を提供する静的クラスは、CCK のスタブとして `WasmScripting` 名前空間に定義され、`Assembly-CSharp.dll` にコンパイルされます。

| 型 | メンバー |
| --- | --- |
| `WasmScripting.Networking` | `SendMessage(Span<byte>, short[], SendType, bool)`、`SendMessage(BufferWriter, ...)`、`WillMessageBeDropped(int)`、`NetworkCloggedPercentage()`、`GetInstanceOwner()`（現在のゲームビルドでは実際のプレイヤーを返さないプレースホルダーです。[ネットワーク通信](networking.md#authority-patterns)を参照してください）、`Ping`（プロパティ）、`GetServerStartTime()`、`GetServerUptime()`、`OnReceiveMessage` デリゲート。 |
| `WasmScripting.FileStorage` | `ReadFile`、`WriteFile`、`DeleteFile`、`RenameFile`、`FileExists`、`GetFiles`、`GetFileSize`、`GetTotalSize`、`GetTotalCapacity`。補助メソッドの `CanUseFileStorage` と `RequestUseFileStorage` はないため、`WorldPermissions.Request` を直接呼び出してください。 |
| `WasmScripting.WorldPermissions` | `Request(WorldPermissions)`、静的プロパティの `CurrentPermissions`。 |
| `WasmScripting.WasmUtils` | `GetObjectContext()`（ホストインポートはなく、ゲストモジュール内で値を返します）、`GetScopeContext(UnityEngine.Object)`、`GetOwnerContext()`（どちらもホストを呼び出します）。 |
| `WasmScripting.BufferWriter`、`WasmScripting.BufferReader` | ネットワークメッセージをバイト列にまとめるための型です。[BufferReader と BufferWriter](api/buffer-reader-writer.md)を参照してください。 |

`CVR` 名前空間が提供する静的な型は次のとおりです。

| 型 | メンバー |
| --- | --- |
| `CVR.LocalPlayer` | `PlayerObject`、`GetPlaySpaceScale()`、`GetPlaySpaceOffset()`、`SetHeadHiddenCamera(Camera, bool)`、`Respawn()`。 |
| `CVR.LocalPlayer.CharacterController` | ローカルプレイヤーの移動、重力、ジャンプ、テレポート、速度を扱います。`TeleportTo`、`SetPosition`、`SetVelocity` など、移動に関する呼び出しはここに移りました。[LocalPlayer.CharacterController](api/character-controller.md)を参照してください。 |
| `CVR.WorldSettings` | `SetPropVisibility(bool)`、`SetPlayerVisibility(bool)`。ワールド専用です。 |
| `CVR.CVRInput` | 入力値の取得と上書きを行います。[CVRInput](api/cvr-input.md)を参照してください。 |

## リストと配列のコピー [#lists-and-arrays-are-copies]

`Dropdown.options`、`Mesh.vertices`、`Renderer.materials` など、リストや配列を返すプロパティやメソッドをバインディング経由で使うと、取得するたびに新しいコピーが返ります。`dropdown.options.Add(...)` や `mesh.vertices[0] = ...` で変更しているのはコピーなので、変更はゲーム側には反映されません。通常の Unity コードと同じ感覚で書くと見落としやすい挙動です。変更を反映するには、取得した値を変数に入れて編集し、`renderer.materials = mats;` のように代入し直すか、`dropdown.AddOptions(...)` や `mesh.SetVertices(...)` のように型が用意しているメソッドを使います。一方、リストの要素である `Dropdown.OptionData` は実際のオブジェクトを指すハンドルなので、そのオブジェクトを直接編集すれば変更が反映されます。

## 削除・移動が確認されている API [#known-removed-surface]

`BufferReaderWriter` の削除に伴い、書き込みには `BufferWriter`、読み取りには `BufferReader` を使います。`LocalPlayer.SetPosition`、`SetVelocity`、`SetRotation` などの移動を扱うメソッドは、現在は `LocalPlayer.CharacterController` にあります。

ユーザー名は `AccessUserIdentity` なしで取得でき、このワールド権限が必要なのは `GetUserId()` だけです。

## API の移行先の確認 [#how-to-tell-if-a-surface-has-moved]

以前はコンパイルできた呼び出しで `error CS1061: 'Player' does not contain a definition for 'Username'` が出る場合は、API の移行先を次の順に確認します。

1. このページで移行後の名前（`GetUsername()`）を確認します。
2. CCK のスタブクラス（`CVR.Player`、`WasmScripting.Networking` など、`Assembly-CSharp.dll` に含まれるクラス）を確認します。ゲストから利用できる API は、これらのスタブで定義されています。
3. それでも分からなければ、ゲーム側の CVR バインダークラス（`PlayerBindings`、`PropBindings` など）でホストインポートを調べます。インポート名はゲスト側の API に対応しており、`player.GetUsername()` に対応する名前は `Player_fn_GetUsername_1` です。

## 関連ページ [#related]

WASM モジュールが実際にインポートする名前は [CVR のホスト関数](api/cvr-bindings.md)で確認できます。スクリプト作成の流れは [WASM スクリプトの作成](authoring.md)、プロパティの読み取りで例外が発生する条件は[権限](permissions.md)に記載しています。
