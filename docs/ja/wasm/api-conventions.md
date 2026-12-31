---
title: API の規約
description: "ChilloutVR WASM API の構成を解説します。CVR 型の Get と Set、Unity 型のプロパティ、名前空間、コピーとしてのリスト。"
tags: [wasm, api, conventions]
sourceHash: "e685847facf2"
---

WASM API では、CVR の型に `Get` と `Set` メソッドが用意され、Unity の型は通常の Unity と同じプロパティを使います。ここでは各 API の形式、インポートする名前空間、通常の Unity コードとは異なる動作、最近の CCK のリリースで変更された名前を説明します。クローズドテスト中は API が引き続き変わるため、以前はコンパイルできた呼び出しでエラーが出るようになったら、このページで確認します。

## CVR の型のメソッド [#methods-on-cvr-types]

CVR の型（`Player`、`Avatar`、`Prop`、`AvatarPoint`、`LocalPlayer` など）からゲームのデータを取得する処理は、ほとんどがメソッドとして用意されています。呼び出すたびにゲームに問い合わせることがコードから分かるようになっています。ループ内で同じゲッターを何度も呼び出す代わりに、1 フレームにつき 1 回だけ値を読み取り、ローカル変数に保持します。

```csharp
using CVR;
using UnityEngine;
using WasmScripting;
using Avatar = CVR.Avatar;   // UnityEngine also has an Avatar type

public partial class ApiShapes : WasmBehaviour
{
    void Start()
    {
        Player player = LocalPlayer.PlayerObject;
        string name    = player.GetUsername();
        short netId    = player.GetNetworkId();
        AvatarPoint view = player.GetViewPoint();
        Avatar avatar  = player.GetWornAvatar();
        Prop[] props   = player.GetSpawnedProps();

        Player wearer  = avatar.GetWearer();
        string avatarId = avatar.GetContentId();
        Transform root = avatar.GetRootTransform();

        foreach (Prop prop in props)
        {
            Player spawner = prop.GetSpawner();
            Debug.Log("[Api] " + prop.GetName() + " by " + spawner.GetNetworkId());
        }

        Debug.Log("[Api] " + name + " " + netId + " " + avatarId + " " + root.position + " " + view.GetPointPosition() + " " + wearer.GetNetworkId());
    }

    void OnPortalCreated(Portal created)
    {
        Player spawner = created.Spawner;         // still a property
        Vector3 where  = created.GetPosition();   // a method
        bool anchored  = created.IsAnchored();
        Debug.Log("[Api] portal by " + spawner.GetNetworkId() + " at " + where + " anchored " + anchored);
    }
}
```

この例はワールドスクリプトとプロップスクリプトで動作します。アバタースクリプトでは `GetUsername()` と `root.position` で例外が発生します（[アバタースクリプト](permissions.md#avatar-scripts)を参照）。

一部にはプロパティも残っています。`LocalPlayer.PlayerObject` と `Networking.Ping` はプロパティで、読み取るたびにゲームに問い合わせます。`Portal` には、プロパティの `Spawner`、`RootObject`、`RootTransform` と、メソッドの `GetPosition()`、`GetRotation()`、`SetPosition()`、`SetRotation()`、`IsAnchored()` があります。`World` には `World.GetCurrentWorld()` とプロパティの `Name`、`ContentId` がありますが、現在のゲームビルドではワールドスクリプトでこの 3 つすべてが失敗します。ゲームが `NotImplementedException` をスローし、スクリプトには `WasmRemoteException` としてメッセージ `The method or operation is not implemented.` が届きます。

## Unity の型のプロパティ [#properties-on-unity-types]

バインディングが用意されている Unity の型は、従来どおりプロパティとメソッドを使えます。たとえば `transform.position`、`rigidbody.mass`、`light.color`、`text.text`（`TextMeshProUGUI` の場合） です。どのアクセスでもゲームへの呼び出しが発生し、セッターが使えるのはスクリプトが属するコンテンツ内のオブジェクトに限られます（[スクリプトからアクセスできるもの](permissions.md#reading-and-changing)を参照）。Unity のすべてのメンバーが使えるわけではないので、利用する前に[型リファレンス](/wasm/api/types/)で確認します。

`Vector3`、`Quaternion`、`Color`、`Matrix4x4`、`Mathf` などの値型の処理はモジュール内で完結するため、これらの型を使った計算でゲームへの呼び出しは発生しません。

## インポートする名前空間 [#namespaces-to-import]

各スクリプトの先頭に `using CVR;` と `using WasmScripting;` の両方を書き、API の型を参照するときは名前空間を付けずに記述します。`Networking` や `SendType` など、Unity エディターとモジュールで名前空間が異なる型があるため、完全修飾名を使うと片方でコンパイルできてももう片方でエラーになります。

| 型 | 用途 |
| --- | --- |
| `Networking` | `SendMessage(BufferWriter writer, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` と、同様に `Span<byte>` を使うオーバーロード、`WillMessageBeDropped(int)`、`NetworkCloggedPercentage()`、`Ping`、`GetServerStartTime()`、`GetServerUptime()`、`GetInstanceOwner()`、`OnReceiveMessage` デリゲート。現在のゲームビルドでは `GetServerStartTime()` が 0 を返すため、`GetServerUptime()` は単に現在の Unix 時間をミリ秒単位で返します。`GetInstanceOwner()` は実際のプレイヤーを返しません。詳細は[ネットワーク通信](networking.md)を参照してください。 |
| `BufferWriter`、`BufferReader` | ネットワークメッセージの組み立てと読み取り。詳細は [BufferReader と BufferWriter](api/buffer-reader-writer.md)を参照してください。 |
| `FileStorage` | `ReadFile`、`WriteFile`、`DeleteFile`、`RenameFile`、`FileExists`、`GetFiles`、`GetFileSize`、`GetTotalSize`、`GetTotalCapacity`。ワールドスクリプト専用で、プレイヤーの許可が必要です。詳細は[ファイルストレージ](file-storage.md)を参照してください。 |
| `WorldPermissions` | `Request(WorldPermissions)` と `CurrentPermissions`。ワールドスクリプト専用です。詳細は[ワールド権限](world-permissions.md)を参照してください。 |
| `WorldSettings` | `SetPropVisibility(bool)`、`SetPlayerVisibility(bool)`。ワールドスクリプト専用です。 |
| `WasmUtils` | `GetOwnerContext()`、`GetScopeContext(UnityEngine.Object)`、`GetObjectContext()`。最後のメソッドはゲームへの問い合わせなしに、ビルド対象のコンテンツ種別を返します。 |
| `LocalPlayer` | `PlayerObject`、`GetPlaySpaceScale()`、`GetPlaySpaceOffset()`、`SetHeadHiddenCamera(Camera, bool)`、`Respawn()`。 |
| `LocalPlayer.CharacterController` | ローカルプレイヤーの移動、重力、ジャンプ、テレポート、速度を扱います。詳細は [LocalPlayer.CharacterController](api/character-controller.md)を参照してください。 |
| `CVRInput` | ローカルプレイヤーの入力の取得と、ワールドでの入力の上書き。詳細は [CVR Input](api/cvr-input.md)を参照してください。 |

`Avatar` は `CVR.Avatar` と `UnityEngine.Avatar` の両方に存在するため、両方の名前空間をインポートした状態で単に `Avatar` と書くとコンパイルエラー（`CS0104`）になります。上の例のように `using Avatar = CVR.Avatar;` を追加します。

## リストと配列のコピー [#lists-and-arrays-are-copies]

`Dropdown.options`、`Mesh.vertices`、`Renderer.materials` など、リストや配列を返すメンバーは、呼び出すたびに新しいコピーをスクリプトに渡します。`dropdown.options.Add(...)` や `mesh.vertices[0] = ...` のようにコピーを変更しても、ゲームには何も反映されません。取得した値を変数に入れて編集してから代入し直す（`renderer.materials = mats;`）か、型が用意している変更用のメソッド（`dropdown.AddOptions(...)`、`mesh.SetVertices(...)`）を使います。ただし、リスト内のオブジェクトについては扱いが異なります。`Dropdown.OptionData` のような要素は実際のオブジェクトへの参照なので、その場で編集すると変更が反映されます。

## コンパイルできても何も起きない呼び出し [#calls-that-compile-but-do-nothing]

`Debug.DrawLine` と `Debug.DrawRay` はコンパイルできますが、何も描画されません。ワールド専用の呼び出しはプロップやアバターのスクリプトでもコンパイルでき、その場合は既定値が返ります（[スクリプトの実行の仕組み](architecture.md#what-only-world-scripts-can-call)を参照）。`CVR.CVRClone` の全メンバーのように、CCK WASM モジュールで宣言されていてもゲーム側で利用できないメンバーもあります。[公開されていない API](api/not-exposed.md)で確認できます。

## 移動した API [#names-that-have-moved]

`BufferReaderWriter` は削除されたため、書き込みには `BufferWriter`、読み取りには `BufferReader` を使います。`LocalPlayer.SetPosition`、`SetVelocity`、`SetRotation` などの移動に関する呼び出しは `LocalPlayer.CharacterController` に移りました。`player.Username` など、以前はプロパティだったプレイヤーのデータは、`player.GetUsername()` のようなメソッドから取得するようになりました。

ユーザー名の取得に権限は必要ありません。`GetUserId()` のみワールド権限 `AccessUserIdentity` が必要で、権限がなければすべての桁が 0 の ID が返ります。

以前はコンパイルできた呼び出しで `error CS1061: 'Player' does not contain a definition for 'Username'` のようなエラーが出たら、まず同じ名前のメソッド形式（`GetUsername()`）を探します。その後、[型リファレンス](/wasm/api/types/)で該当する型のページを確認するか、[スクリプトバリデーター](validator.mdx)にスクリプトを貼り付けます。バリデーターは存在するメンバーを一覧表示し、最も近い名前を提示します。

## 関連ページ [#related]

すべての CVR の呼び出しと利用条件は [CVR API](api/cvr-bindings.md)、スクリプトのクラスに関する規約は [WASM スクリプトの作成](authoring.md)、呼び出しで例外が発生する理由は[スクリプトからアクセスできるもの](permissions.md)で確認できます。
