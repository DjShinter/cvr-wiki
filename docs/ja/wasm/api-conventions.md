---
title: API の規約
description: CVR の型が Get と Set のメソッドを使い、Unity の型がプロパティを使う理由と、WASM API で移動した機能を説明します。
tags: [wasm, api, conventions]
sourceHash: "a50cd7b5125a"
---

CVR の API は、呼び出すたびに相互運用のためのマーシャリングが発生することが分かるように、明示的な `Get*()` と `Set*()` のメソッドを使います。UnityEngine やライブラリの API では、通常どおりプロパティを使います。クローズドテスト中は API の公開範囲が変わり、破壊的変更もときどき入ります。これまでプロパティとして使っていた API がメソッドに変わったときは、このページで確認してください。

## CCK 4.0.3-Preview.2-WASM で使える API

### CVR の型で使うメソッド

ホストオブジェクトをラップして返す処理や、VM の境界を越える処理にはメソッドを使います。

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

呼び出しのたびに、ホストとゲストの間でデータのマーシャリングが発生します。メソッド呼び出しにしておくと、プロパティの読み取りよりも処理が発生すると分かりやすくなります。たとえば、短い間隔で回るループ内で `player.Username` を読み取るたびにホストとの往復が発生する、といった見落としを防げます。

### 残っている従来のプロパティ

CVR の型は移行の途中で、`CVR.Portal` にはまだいくつかのプロパティがあります。

```csharp
Player   pSpawner = portal.Spawner;       // still a property
GameObject pRoot  = portal.RootObject;    // still a property
Transform  pT     = portal.RootTransform; // still a property
Vector3  pos      = portal.GetPosition(); // method
portal.SetPosition(newPos);               // method
bool     anchored = portal.IsAnchored();  // method
```

`CVR.World` にも `Name` と `ContentId` がプロパティとして残っており、今後のプレビュー版で `Get*()` メソッドに変わる可能性があります。ゲームの public-scripting 2026-11-28 版（ビルド 27001621）では、`World` の 3 つのホスト関数はいずれも `NotImplementedException` をスローします。

### UnityEngine と TMPro のプロパティ

Unity のコードで使うプロパティは、バインディングでもそのまま使えます。

```csharp
transform.position        // property
transform.localPosition   // property
rigidbody.mass            // property
display.text              // property on TextMeshProUGUI
```

スコープによる制限がある Unity プロパティでは、バインダーがセッターへのアクセスを制御します。通常、書き込みには `CVRScriptScopeContext.Self` が必要です。詳しくは[権限の判断の目安](permissions.md#rules-of-thumb)を参照してください。

## `WasmScripting` の静的な型

補助機能は `WasmScripting` 名前空間の静的クラスにまとまっています。これらは CCK のスタブで、`Assembly-CSharp.dll` にコンパイルされます。

| 型 | メンバー |
| --- | --- |
| `WasmScripting.Networking` | `SendMessage(Span<byte>, short[], SendType, bool)`、`SendMessage(BufferWriter, ...)`、`WillMessageBeDropped(int)`、`NetworkCloggedPercentage()`、`GetInstanceOwner()`（現在のゲームビルドでは実際のプレイヤーを返さないプレースホルダーです。[ネットワーク通信](networking.md#authority-patterns)を参照してください）、`Ping`（プロパティ）、`GetServerStartTime()`、`GetServerUptime()`、`OnReceiveMessage` デリゲート。 |
| `WasmScripting.FileStorage` | `ReadFile`、`WriteFile`、`DeleteFile`、`RenameFile`、`FileExists`、`GetFiles`、`GetFileSize`、`GetTotalSize`、`GetTotalCapacity`。補助メソッドの `CanUseFileStorage` と `RequestUseFileStorage` はないため、`WorldPermissions.Request` を直接呼び出してください。 |
| `WasmScripting.WorldPermissions` | `Request(WorldPermissions)`、静的プロパティの `CurrentPermissions`。 |
| `WasmScripting.WasmUtils` | `GetObjectContext()`（ホストインポートはなく、ゲストモジュール内で値を返します）、`GetScopeContext(UnityEngine.Object)`、`GetOwnerContext()`（どちらもホストを呼び出します）。 |
| `WasmScripting.BufferWriter`、`WasmScripting.BufferReader` | ネットワークメッセージをバイト列にまとめるための型です。[BufferReader と BufferWriter](api/buffer-reader-writer.md)を参照してください。 |

`CVR` 名前空間にも静的な型があります。

| 型 | メンバー |
| --- | --- |
| `CVR.LocalPlayer` | `PlayerObject`、`GetPlaySpaceScale()`、`GetPlaySpaceOffset()`、`SetHeadHiddenCamera(Camera, bool)`、`Respawn()`。 |
| `CVR.LocalPlayer.CharacterController` | ローカルプレイヤーの移動、重力、ジャンプ、テレポート、速度を扱います。`TeleportTo`、`SetPosition`、`SetVelocity` など、移動に関する呼び出しはここに移りました。[LocalPlayer.CharacterController](api/character-controller.md)を参照してください。 |
| `CVR.WorldSettings` | `SetPropVisibility(bool)`、`SetPlayerVisibility(bool)`。ワールド専用です。 |
| `CVR.CVRInput` | 入力値の取得と上書きを行います。[CVRInput](api/cvr-input.md)を参照してください。 |

## リストと配列はコピーが返る

`Dropdown.options`、`Mesh.vertices`、`Renderer.materials` など、リストや配列を返すバインド済みのプロパティやメソッドは、呼び出すたびに新しいコピーを返します。`dropdown.options.Add(...)` や `mesh.vertices[0] = ...` でコピーを変えてもゲーム側には反映されません。通常の Unity コードに慣れていると見落としやすい点です。いったん値を変数に入れて変更し、`renderer.materials = mats;` のように代入し直すか、`dropdown.AddOptions(...)` や `mesh.SetVertices(...)` など、その型の変更用メソッドを使ってください。ただし、リストの要素として返る `Dropdown.OptionData` は実際のオブジェクトを指すハンドルなので、要素自体を直接編集すれば反映されます。

## 削除や移動が確認されている API

`BufferReaderWriter` は削除されました。書き込みには `BufferWriter`、読み取りには `BufferReader` を使ってください。`LocalPlayer.SetPosition`、`SetVelocity`、`SetRotation` などの移動に関する呼び出しは、`LocalPlayer.CharacterController` に移りました。

ユーザー名の取得に `AccessUserIdentity` は不要です。このワールド権限が必要なのは `GetUserId()` だけです。

## API の移動を確認する

以前はコンパイルできた呼び出しが `error CS1061: 'Player' does not contain a definition for 'Username'` で失敗する場合は、次の順に確認してください。

1. このページで移行後の名前（`GetUsername()`）を確認してください。
2. CCK のスタブ（`CVR.Player`、`WasmScripting.Networking` など、`Assembly-CSharp.dll` にあるスタブクラス）を確認してください。ゲストから使える API の定義はここにあります。
3. それでも分からなければ、ゲーム側の CVR バインダークラス（`PlayerBindings`、`PropBindings` など）でホストインポートを探してください。インポート名はゲスト側の API に対応するため、`player.GetUsername()` なら `Player_fn_GetUsername_1` です。

## 関連ページ

[CVR のホスト関数](api/cvr-bindings.md)には、WASM モジュールがインポートするバインディング名が載っています。[WASM スクリプトの作成](authoring.md)では基本の作業手順を、[権限](permissions.md)ではプロパティの読み取りで例外が発生する理由を説明しています。
