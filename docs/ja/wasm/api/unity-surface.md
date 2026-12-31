---
title: UnityEngine の公開 API
description: "WASM の Unity API の動作、ワールド専用メンバー、テクスチャ、シェーダー、物理演算、音声の安全制限、Unity 2022 の名前を解説します。"
tags: [wasm, api, unity]
sourceHash: "0dd4bb909fad"
---

スクリプトでは通常の Unity API（`UnityEngine`、`UnityEngine.UI`、`TMPro`、`UnityEngine.AI`、`Unity.AI.Navigation`、`UnityEngine.Animations`、`UnityEngine.Rendering`、`UnityEngine.Playables`、`UnityEngine.EventSystems`）を使い、ほとんどの処理は Unity と同じように動作します。ここでは、変更できるオブジェクトの範囲、ワールドスクリプト専用の機能、一部の呼び出しに対してゲームが設けている制限、記述する必要がある旧バージョンの Unity のメンバー名など、通常の Unity との違いを説明します。[バインディング一覧](bindings-surface.mdx)ではバインディングが用意されているすべてのメンバーを確認でき、[型リファレンス](/wasm/api/types/)には型ごとのページがあります。

## オブジェクトの読み取りと変更 [#reading-and-changing-objects]

読み取り用のメンバー（ゲッターや、値を返すだけのメソッド）は、スクリプトが属するコンテンツにも、シーン内のほかのコンテンツにも使えます。変更を加えるメンバー（セッターや `SetActive`、`AddForce`、`Play` などのメソッド）は、スクリプトが属するコンテンツを対象にする必要があります。引数として渡すオブジェクトにも同じ確認が行われるため、`renderer.sharedMaterial = material` では Renderer とマテリアルの両方がスクリプトが属するコンテンツのものでなければなりません。`Physics.Raycast`、`Time.time`、`Camera.main` などの静的メンバーには対象のオブジェクトがなく、すべてのワールドスクリプトとプロップスクリプトで使えます。何がスクリプトが属するコンテンツとして扱われるかは [API リファレンス](index.md#your-own-content)で確認できます。

スクリプトのフィールドから参照しているアセット（マテリアル、メッシュ、テクスチャ、オーディオクリップ）は、スクリプトが属するコンテンツのものとして扱われます。別のオブジェクトから取得したアセットは、そのオブジェクトが属するコンテンツのものとして扱われます。たとえば、ほかのプロップの Renderer から取得したマテリアルはほかのコンテンツに属するため、プロパティの読み取りはできますが、変更したりスクリプトが属するコンテンツの Renderer に割り当てたりすることはできません。

呼び出しが拒否されると、`Transform_set_position_1 requires Self scope, the target object is ExternalContent.` などのメッセージを伴う例外が発生します。現在のゲームビルドでは、アバタースクリプトでアクセスチェックのあるメンバーを使うと読み取りでも例外が発生します。動作するのは `Debug.Log`、`Debug.LogWarning`、`Debug.LogError`、`Object.ToString`、`Object.GetHashCode` だけです。

### レイキャストや重なりの判定で取得したオブジェクト [#objects-returned-by-raycasts-and-overlaps]

`Physics.Raycast`、`OverlapSphere` などの検索処理では、プレイヤー、アバター、ほかのプロップ、ゲーム自体のコライダーを取得することがあります。取得したコライダーの `transform`、`gameObject`、`parent`、`position` は、所属にかかわらず読み取れます。ほかのコンテンツに属するコライダーを変更しようとすると例外が発生します。検索後に対象のオブジェクトが破棄されていた場合も例外が発生します。ヒットしたオブジェクトを変更する前に `WasmUtils.GetScopeContext(hit.collider)` で確認します。[プロップのスクリプティングガイド](../prop-scripting.md)にはレイキャストの実装例があります。

## ワールド専用の型 [#world-only-types]

次の型のメンバーはワールドスクリプトでのみ機能します。プロップやアバターではコンパイルできますが、何も起きません。

| 型 | 用途 |
| --- | --- |
| `Input` | キーボード、マウス、ボタンの入力の読み取り（[Input](#input)を参照） |
| `ComputeBuffer`、`ComputeShader`、`GraphicsBuffer` | GPU バッファーと計算処理の実行（`GraphicsBuffer.SetData` と `GetData` を含む） |
| `AvatarBuilder` | `BuildHumanAvatar` と `BuildGenericAvatar` |
| `Graphics` | 直接描画と `Blit`。12 引数の `DrawMeshInstanced` のうち、末尾が `Camera`、`LightProbeUsage`、`LightProbeProxyVolume` のオーバーロードだけはプロップでも使えます。その場合、メッシュ、マテリアル、プロパティブロック、カメラ、プローブボリュームはスクリプトが属するコンテンツのものか `null` である必要があります。 |
| `RenderParams` | すべてのコンストラクターとプロパティ。ただし `lightProbeProxyVolume` はプロップでも使えます。 |

## ワールド専用のメンバー [#world-only-members]

次のメンバーは複数のコンテンツ種別で使える型に含まれていますが、ワールドスクリプトでのみ機能します。オブジェクトの生成、インスタンス全体で共有する状態の変更、直接レンダリングなどの処理です。プロップやアバターではコンパイルできますが、何も起きません。

| 分類 | メンバー |
| --- | --- |
| オブジェクトの生成 | `Object.Instantiate`（すべてのオーバーロード）と `GameObject.AddComponent` |
| オブジェクトの生成 | `GameObject`、`Material`、`Mesh`、`Texture2D`（`Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)` を除くすべてのオーバーロード）、`Texture2DArray`、`Texture3D`、`Cubemap`、`CubemapArray`、`RenderTexture`、`CustomRenderTexture`、`AnimationClip`、`AnimatorOverrideController`、`AvatarMask`、`Font`、`TextAsset`、`ComputeBuffer`、`GraphicsBuffer`、`RenderParams` のコンストラクター |
| オブジェクトの生成 | `Sprite.Create`、`AudioClip.Create`、`RenderTexture.GetTemporary` と `ReleaseTemporary`、`Texture2D.PackTextures`、`Collider2D.CreateMesh` |
| 共有状態 | `RenderSettings` のすべてのセッター（フォグ、環境光、スカイボックス、太陽、反射） |
| 共有状態 | `Shader.SetGlobal*` |
| 共有状態 | `Physics.gravity`、`Physics2D.gravity`、`Physics2D.SetLayerCollisionMask` |
| 共有状態 | `Time.timeScale`、`Random.InitState` |
| 共有状態 | `QualitySettings.shadowDistance`、`shadowCascade2Split`、`shadowCascade4Split` |
| 共有状態 | `NavMesh.AddNavMeshData`、`AddLink`、`RemoveNavMeshData`、`RemoveLink`、`RemoveAllNavMeshData`、`CreateSettings`、`RemoveSettings`、`SetAreaCost`、`CalculateTriangulation` と `avoidancePredictionTime` のセッター |
| 共有状態 | `NavMeshSurface.BuildNavMesh`、`UpdateNavMesh`、`AddData`、`RemoveData` |
| 共有状態 | `Canvas.ForceUpdateCanvases`、`ParticleSystem.SetMaximumPreMappedBufferCounts` |
| 直接レンダリング | `Camera.Render`、`RenderWithShader`、`RenderToCubemap`、`RenderDontRestore`、`SetTargetBuffers`、`SetupCurrent`、`CopyFrom`、および `AddCommandBuffer`、`AddCommandBufferAsync`、`RemoveCommandBuffer`、`RemoveCommandBuffers`、`GetCommandBuffers` |
| 直接レンダリング | `ReflectionProbe.RenderProbe`、`BlendCubemap`、`UpdateCachedState` |
| 直接レンダリング | `Texture2D.ReadPixels` |
| 音声設定 | `AudioSource.priority` と `AudioSource.spatialize` のセッター |

これらのプロパティのうち、`RenderSettings.fogColor`、`Time.timeScale`、`AudioSource.priority` などはプロップでも読み取れます。ワールド専用なのは書き込みだけです。ワールド専用の分類に含まれていても、旧 Unity 2022 の名前を使う `new PhysicMaterial(...)` と 8 引数の `Texture2D` コンストラクターはプロップでも使えます。`new MaterialPropertyBlock()`、`new Gradient()`、`new Keyframe(...)` など、値を生成するコンストラクターもプロップで使えます。

`AudioSource.SetSpatializerFloat` はどのコンテンツ種別でも何も行わず、`false` を返します（[公開されていない API](not-exposed.md#in-the-module-but-not-callable)を参照）。

## 制限と安全上の規則 [#limits-and-safety-rules]

一部の呼び出しでは、ゲームが値を検証したり、許容範囲内に収めたりします。制限を超えた値を渡すと、表に示すメッセージを伴う例外が発生する（ゲームは `InvalidOperationException` としてログに記録します）か、通知なしで値が許容範囲内に収められます。

| 対象 | 制限 | 制限を超えた場合 |
| --- | --- | --- |
| テクスチャのサイズ | 幅、高さ、奥行きは 1 から 16384 まで。テクスチャまたはレンダーテクスチャ 1 枚につき最大 1 GiB（ミップチェーンを含む） | `Texture dimensions are out of range: ...`、`Texture size is too large to be constructed at runtime: ...`、レンダーテクスチャの場合は `RenderTexture size is too large: ...` の例外が発生します。 |
| 未初期化のテクスチャ | `createUninitialized: true` は拒否されます。 | `Uninitialized texture creation is not allowed ...` の例外が発生します。 |
| グローバルなシェーダープロパティ | `Shader.SetGlobal*` に渡せるのは、`Shader.PropertyToID` で `_CCK`、`_AudioTexture`、`_Udon` のいずれかで始まる名前から取得した ID に限ります。ID を受け取るオーバーロードのみ存在します。 | `Global shader properties must use an id returned by Shader.PropertyToID for a name starting with _CCK/_AudioTexture/_Udon.` の例外が発生します。 |
| 重力 | `Physics.gravity` と `Physics2D.gravity` は有限の値で、重力ベクトルの大きさは最大 1000 です。 | `Physics.gravity magnitude is capped at 1000.` または `Physics.gravity must be a finite number.`（`Physics2D.gravity magnitude is capped at 1000.` または `Physics2D.gravity must be a finite number.` は `Physics2D.gravity` の場合）の例外が発生します。 |
| シャドウ | `QualitySettings.shadowDistance` は 0 から 10000、カスケードの分割位置は 0 から 1 の範囲に収められます。 | 許容範囲内に収められます。 |
| レイヤーとエリア | `Physics2D.SetLayerCollisionMask` のレイヤーと `NavMesh.SetAreaCost` のエリアは 0 から 31 までです。 | `Layer index must be 0..31.` または `Area index must be 0..31.` の例外が発生します。 |
| NavMesh | `NavMesh.avoidancePredictionTime` は 0 から 60 の範囲に収められます。`NavMesh.RemoveSettings` で削除できるのは、ワールドが生成したエージェント設定だけです。 | 許容範囲内に収められるか、`Only agent settings created by this world's scripts can be removed.` の例外が発生します。 |
| ライト | `Light.cullingMask` からはゲームが予約しているレイヤー 13、14、15 が除かれます。 | 該当するビットがクリアされます。 |
| オーディオクリップ | `AudioClip.Create` は 1 から 8 チャンネル、1000 から 192000 Hz、全チャンネルの合計で最大 48,000,000 サンプルまで扱えます。 | `AudioClip.Create: invalid length/channels/frequency.` または `... clip is too large to be created at runtime.` の例外が発生します。 |

`AudioSource.PlayClipAtPoint` は音量を 0 から 1 の範囲に収め、完全な 3D 音声としてワールドの効果音出力からクリップを再生します。ゲームは再生したスクリプトの種類に応じて、優先度や空間音響処理をゲーム標準のワールド音声またはプロップ音声と同様に設定します。ワールドスクリプトが `AudioSource` を `AddComponent` で追加した場合も、ワールドの効果音出力から再生されます。

次のワールドスクリプトは、ワールド内のどのマテリアルからも `_CCKPulse` として読み取れるグローバルなシェーダープロパティの値を更新します。

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class GlobalPulse : WasmBehaviour
{
    int pulseId;

    void Start()
    {
        // Only ids from Shader.PropertyToID for names starting with _CCK, _AudioTexture or _Udon are accepted.
        pulseId = Shader.PropertyToID("_CCKPulse");
    }

    void Update()
    {
        Shader.SetGlobalFloat(pulseId, Mathf.Sin(Time.time) * 0.5f + 0.5f);
    }
}
```

## ワールドのアンロード時にリセットされる設定 [#what-resets-when-the-world-unloads]

プレイヤーがワールドを離れると、ゲームは次のワールドに設定を持ち越さないよう、共有状態を元に戻します。`Time.timeScale` は 1、3D と 2D の重力は `(0, -9.81, 0)`、2D の各レイヤーの衝突マスクはすべてのレイヤー、シャドウの距離は 50 に戻り、シャドウカスケードは 4 段階で既定の分割位置に戻ります。スクリプトが書き込んだグローバルなシェーダープロパティはクリアされ、未解放の一時レンダーテクスチャは解放されます。スクリプトで追加した NavMesh データ、リンク、エージェント設定も削除されます。ローカルプレイヤーの移動設定もリセットされます。詳細は [LocalPlayer.CharacterController](character-controller.md) を参照してください。同じワールド内では自動的にリセットされないため、スクリプトによる演出が終わったら設定を元に戻します。

## Input [#input]

`UnityEngine.Input`（`GetKey`、`GetKeyDown`、`GetAxis`、`GetButton`、`GetMouseButton`、`anyKey`、`inputString` など）はワールドスクリプト専用です。現在のゲームビルドではこれらの読み取り結果が無効になることはなく、プレイヤーがメニューを開いている間に押したキーもスクリプトに届きます。問題になる場合は、スクリプト側の UI が使われていない間はキー入力を無視するようにします。`Input` では実用的な形で VR コントローラーの入力を取得できず、プロップやアバターではそもそも利用できないので、通常は [CVR Input](cvr-input.md) のほうが適しています。

## Unity 2022 のメンバー名 [#unity-2022-names]

CCK の WASM モジュールは Unity 2022 をもとに作られていますが、ゲームは一部のメンバー名が変更された Unity 6 で動作します。スクリプトでは Unity 2022 の名前を使う必要があり、ゲームはそれを対応する Unity 6 のメンバーに引き渡します。ワールドとプロップでは通常どおり、スクリプトが属するコンテンツに関する規則が適用されます。アバターではアクセスチェックのあるほかのメンバーと同じく例外が発生します。

| スクリプトに記述する名前 | ゲーム側で対応するメンバー |
| --- | --- |
| `Rigidbody.velocity`、`ArticulationBody.velocity`、`Rigidbody2D.velocity` | `linearVelocity` |
| `Rigidbody.drag`、`angularDrag`、および `Rigidbody2D`、`AreaEffector2D`、`PointEffector2D` の同名メンバー | `linearDamping`、`angularDamping` |
| `PhysicMaterial` とそのコンストラクター、すべてのプロパティ | `PhysicsMaterial` |
| `Physics2D.velocityThreshold`（読み取り専用） | `Physics2D.bounceThreshold` |

次のメンバーも Unity 2022 の形式で動作します。`Object.GetInstanceID`、`RaycastHit.colliderInstanceID`、`ColliderHit.instanceID`、`Rigidbody.SetDensity`、`Rigidbody2D.isKinematic`、`Collider2D.usedByComposite`、`ContactFilter2D.NoFilter`、`Light.shape` と `cookieSize`、`ParticleSystem.SetTrails`、`Sprite.GetPhysicsShapeCount` と `GetPhysicsShapePointCount`、`Physics.BakeMesh`、`Physics` と `Physics2D` の `autoSyncTransforms` ゲッター、`Physics2D` のキャスト用メンバー `BoxCastNonAlloc`、`CapsuleCastNonAlloc`、`CircleCastNonAlloc`、`LinecastNonAlloc`、`RaycastNonAlloc`、`GetRayIntersectionNonAlloc`、`OffMeshLink`、`OffMeshLinkData.offMeshLink`、`NavMeshLinkInstance.Remove`、`owner`、`valid`、`NavMeshLink.costModifier`（スクリプト内では `int` 型）、`GlobalKeyword` のコンストラクターと `Create`、`name`、`ToString`、および同じ型を引数に取る `CommandBuffer` のキーワード関連メソッド、`TMP_Text`、`TMP_Asset`、`TMP_FontAsset`、`TMP_SpriteAsset`、`TMP_CharacterInfo` のメンバー（`TMP_Text.enableWordWrapping` や `enableKerning` など）、オーバーロードの `TMP_Text.SetText(string, bool)`、`TMP_Dropdown.OptionData(string, Sprite)`、`Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`、`BaseMeshEffect.ModifyMesh(Mesh)` です。

| 状況 | 動作 |
| --- | --- |
| `linearVelocity`、`linearDamping`、`textWrappingMode`、`PhysicsMaterial` など Unity 6 の名前を記述した場合 | モジュールに該当するメンバーがないため、ビルドが失敗します。 |
| ほかのコンテンツに対する `Object.GetInstanceID`、`TMP_Asset` の `hashCode`、`instanceID`、`materialHashCode` ゲッター、`TMP_FontAsset.version`、`TMP_SpriteAsset.version` の呼び出し | 例外が発生します。これらの読み取りはスクリプトが属するコンテンツに限られます。代わりに `==` でオブジェクトを比較するか、`GetHashCode()` を使います。 |
| `TMP_TextInfo.Clear` または `ClearLineInfo` | 実行されますが、何もクリアされません。 |

## 関連ページ [#related]

バインディングが用意されているすべての型とメンバーは[バインディング一覧](bindings-surface.mdx)、利用できないものは[公開されていない API](not-exposed.md)、ChilloutVR の型については [CVR API](cvr-bindings.md)で確認できます。
