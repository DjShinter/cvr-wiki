---
title: UnityEngine の公開 API
description: Unity と TMPro のバインディングの生成方法と命名規則、ワールド専用の API、アクセスチェックとガードによる制限を説明します。
tags: [wasm, api, unity]
sourceHash: "5b05b72aa3d9"
---

スクリプトから Unity の型を使うと、その型に対応する自動生成バインダーを経由して呼び出しが行われます。バインド対象の型ごとに `<Type>Links` クラスが 1 つあり、`BindWorld` と `BindProp` がそれぞれ別のリンカーにバインディングを登録します。オブジェクトの生成、グローバル状態の変更、GPU による計算、直接レンダリングはワールド専用のため、利用できる Unity 関数はワールドスクリプトで約 7,100 個、アバターとプロップのスクリプトで約 6,770 個です。呼び出しごとにスコープを確認し、影響が大きい処理では、さらにガードクラスが値を許容範囲に収めたり、無効な値を拒否したりします。

対応する型はすべて[バインディング一覧](bindings-surface.mdx)で確認できます。ここでは、それらの型をスクリプトから利用できる仕組みを説明します。

## バインダーの定義場所 [#where-the-binders-live]

| 定義場所 | 名前空間（すべて `Assembly-CSharp.dll` 内） | 内容 |
| --- | --- | --- |
| CCK とゲーム | `WasmScripting.Bindings.<Namespace>`（例は `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`） | 型ごとに 1 つの自動生成バインダー |
| CCK とゲーム | `WasmScripting.Bindings.Manual` | 手書きの `DebugLinks`、`ObjectLinks`、`GameObjectLinks`、`GraphicsBufferLinks` |
| CCK とゲーム | `WasmScripting` | ガードクラス |
| ゲームのみ | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Unity 2022 の互換インポート。両方のリンカーに登録されます。 |

すべてのバインダーを呼び出す `WasmScripting.Bindings.RegisterBindings` は、ヘッダーに自動生成であることが明記されています。エディター内テストモードでは CCK に含まれるクラスを使ってスクリプトを実行し、ゲームクライアントではゲーム側のクラスを使います。

## インポートモジュールと命名 [#import-modules-and-names]

Unity のバインディングを定義する WASM インポートモジュールには、対応する .NET の名前空間と同じ名前が付きます。

| インポートモジュール | 関数の数（ワールド用リンカー） |
| --- | --- |
| `UnityEngine` | 約 5,200 |
| `TMPro` | 639 |
| `UnityEngine.UI` | 559 |
| `UnityEngine.Rendering` | 248 |
| `UnityEngine.AI` | 224 |
| `UnityEngine.Animations` | 137 |
| `Unity.AI.Navigation` | 71 |
| `UnityEngine.Playables` | 17 |
| `UnityEngine.EventSystems` | 6 |

表の集計対象は、[互換インポート](#compatibility-imports)を含む、ゲームビルドで自動生成される関数です。これに加え、手書きのバインダーが `Debug_fn_Log_1` や `Object_fn_Instantiate_1` などの関数を数個登録します。

関数には `<Type>_<kind>_<Member>_<overload>` の形式で名前を付けます。

| 種類 | 例 | 意味 |
| --- | --- | --- |
| `get` | `Transform_get_position_1` | プロパティのゲッター |
| `set` | `Transform_set_position_1` | プロパティのセッター |
| `fn` | `Transform_fn_Find_1`、`RenderTexture_fn_GetTemporary_3` | メソッド。末尾の番号でオーバーロードを区別します。 |
| `ctor` | `GameObject_ctor_1`、`Material_ctor_2` | コンストラクター |

入れ子の型では、`ParticleSystem_MainModule_get_duration_1` のように型名をアンダースコアでつなぎます。CCK がダウンロードするゲストランタイム（モジュール 0.0.86）がこれらの関数をラップし、通常の Unity API として提供するため、スクリプトにインポート名を直接書く必要はありません。

## ワールド用とプロップ用のリンカー [#two-linkers]

リンカーの構築はセッションごとに一度だけで、`BindingManager` が行います。

```csharp
public static void BindWorld(Linker linker) {
    WasmStubs.DefineWasmStubs(linker);
    RegisterBindings.RegisterWorld(linker);
    BindManualShared(linker);
    ObjectLinks.BindWorldOnly(linker);
    GameObjectLinks.BindWorldOnly(linker);
    GraphicsBufferLinks.Bind(linker);
    // ... CVR world APIs
}
```

`BindProp` が呼び出すのは、`RegisterBindings.RegisterProp` と共通の手書きバインダーだけです。ワールドは `WasmManager.WorldLinker` に、アバターとプロップはどちらも `WasmManager.PropLinker` にリンクします（`WasmScriptingBridge`）。アバター専用のリンカーはなく、アバタースクリプトから見える API はプロップスクリプトと同じです。

リンカーに関数が登録されていなくても、インスタンス化の前に `WasmVM` が未解決のインポートすべてにゼロ値を返すスタブを割り当てるため、ロード時にエラーは発生しません。プロップスクリプトからワールド専用の関数を呼び出しても例外は発生せず、戻り値の型に応じて `0`、`false`、各フィールドがゼロ値の構造体、空文字列が返ります。オブジェクトを返す関数ではハンドル `0` が返りますが、null を表すのは `-1` だけです。このため、要求したオブジェクトを取得できていなくても、モジュールはそのハンドルを null でないオブジェクトとしてラップします。プロップでも実行される可能性がある共通コードでは、ワールド専用の関数を利用する前にコンテンツ種別を確認します。

## ワールド専用の型 [#world-only-types]

`BindProp` が空なのは、`Input`、`Graphics`、`GraphicsBuffer`、`ComputeBuffer`、`ComputeShader`、`RenderParams`、`AvatarBuilder` の 7 つのバインダーです。手書きの `GraphicsBuffer.SetData` と `GetData` もワールド専用です。互換バインダーは両方のリンカーに同じ関数を登録するため、これらの型のうち、引数が 12 個の `Graphics.DrawMeshInstanced` のオーバーロード（最後の 3 引数が `Camera`、`LightProbeUsage`、`LightProbeProxyVolume`）と `RenderParams.lightProbeProxyVolume` はプロップでも使えます。プロップでこの `DrawMeshInstanced` のオーバーロードを呼び出す場合、メッシュ、マテリアル、プロパティブロック、カメラ、プローブボリュームは、それぞれスクリプトが属するコンテンツ内にあるか、null である必要があります。プロップでは、`Graphics` のその他の呼び出しと `RenderParams` のすべてのコンストラクターがスタブになります。

## ワールド専用のメンバー [#world-only-members]

両方のリンカーで使うバインダーでも、オブジェクトの生成、グローバル状態の変更、直接レンダリングに関わる一部のメンバーは、プロップ用リンカーに登録されません。

| 分類 | メンバー |
| --- | --- |
| オブジェクトの生成 | `Object.Instantiate`（4 つのオーバーロードすべて）と `GameObject.AddComponent`（手書きの `BindWorldOnly`） |
| オブジェクトの生成 | コンストラクターは `GameObject`、`Material`、`Mesh`、`Texture2D`（`Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)` を除くすべてのオーバーロード）、`Texture2DArray`、`Texture3D`、`Cubemap`、`CubemapArray`、`RenderTexture`、`CustomRenderTexture`、`AnimationClip`、`AnimatorOverrideController`、`AvatarMask`、`Font`、`TextAsset`、`ComputeBuffer`、`GraphicsBuffer`、`RenderParams` です。互換バインダーは `new PhysicMaterial(...)` と引数が 8 個の `Texture2D` コンストラクターを両方のリンカーに追加するため、この 2 つはプロップでも使えます。 |
| オブジェクトの生成 | 生成用 API は `Sprite.Create`、`AudioClip.Create`、`RenderTexture.GetTemporary` と `ReleaseTemporary`、`Texture2D.PackTextures`、`Collider2D.CreateMesh` です。 |
| グローバル状態 | `RenderSettings` のすべてのセッター（フォグ、環境光、スカイボックス、太陽、反射） |
| グローバル状態 | `Shader.SetGlobal*` |
| グローバル状態 | `Physics.gravity`、`Physics2D.gravity`、`Physics2D.SetLayerCollisionMask` |
| グローバル状態 | `Time.timeScale`、`Random.InitState` |
| グローバル状態 | `QualitySettings.shadowDistance`、`shadowCascade2Split`、`shadowCascade4Split` |
| グローバル状態 | `NavMesh.AddNavMeshData`、`AddLink`、`RemoveNavMeshData`、`RemoveLink`、`RemoveAllNavMeshData`、`CreateSettings`、`RemoveSettings`、`SetAreaCost`、`CalculateTriangulation`、`avoidancePredictionTime` |
| グローバル状態 | `NavMeshSurface.BuildNavMesh`、`UpdateNavMesh`、`AddData`、`RemoveData` |
| グローバル状態 | `Canvas.ForceUpdateCanvases`、`ParticleSystem.SetMaximumPreMappedBufferCounts` |
| 直接レンダリング | `Camera.Render`、`RenderWithShader`、`RenderToCubemap`、`RenderDontRestore`、`SetTargetBuffers`、`SetupCurrent`、`CopyFrom`、および `AddCommandBuffer` と `RemoveCommandBuffer` の関連メソッド |
| 直接レンダリング | `ReflectionProbe.RenderProbe`、`BlendCubemap`、`UpdateCachedState` |
| 直接レンダリング | `Texture2D.ReadPixels` |

`RenderSettings.fogColor` や `Time.timeScale` などのプロパティは、書き込みがワールド専用でも、読み取りはどのコンテンツ種別からでも可能です。

## アクセスチェック [#access-checks]

どの自動生成関数も、まずハンドルから対象を特定し、次のように `CheckAccess` を呼び出してから Unity 側の処理に進みます。

```csharp
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self, current.AccessManager.GetScope(selfId),
    "Transform_set_position_1");
val.position = position;
```

呼び出せる機能はリンカーの段階で決まるため、アクセスチェックにコンテンツ種別を渡す引数はなくなりました。現在の判定に使うのは、次の 2 項目です。

| 確認する項目 | 値 |
| --- | --- |
| 呼び出しが使う各ハンドルのスコープ | `Self`（自分のコンテンツ内）、`ExternalContent`（CVR のオブジェクトを含む、シーン内のそれ以外のオブジェクト）、`None`（プレハブアセット。アクセス不可） |
| 実行中のスクリプトのオーナー | プロップでは `Self` または `Other`、ワールドでは `Any` |

自動生成バインダーが使うスコープマスクは、メンバーの種類によって異なります。

| メンバーの種類 | スコープマスク | 動作 |
| --- | --- | --- |
| ゲッターと読み取り専用メソッド | `Self` または `ExternalContent` | プレイヤーやゲーム自体のオブジェクトなど、プレハブアセット以外のシーン内のオブジェクトを読み取れます。 |
| セッターと状態を変更するメソッド | `Self` | 変更できるのは、自分のコンテンツ内にあるオブジェクトだけです。引数に渡すオブジェクトもチェックされます。 |
| 静的メンバー | `Self` または `Self` と `ExternalContent` | 対象のスコープは `Any` として渡されるため、スコープのチェックは常に通ります。適用されるのはオーナーのチェックだけです。 |

自動生成バインダーが渡すオーナーマスクはすべて `Any` ですが、現在のゲームビルドでは `CVRScriptContext` が `CVRSpawnable`（プロップ）と `CVRWorld`（ワールド）しか認識しません。アバターのルートはオーナーコンテキストが `None` となり、オーナーマスクが `Any` でも、アバタースクリプトからの Unity API の呼び出しは `CheckAccess` を通るものすべてが拒否されます。判定の詳細は[権限](../permissions.md)に記載しています。

アクセスが拒否されると、ゲスト側で `WasmAccessDeniedException` が発生し、たとえば `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` のように理由が示されます。また、バインディングはすべてメインスレッドからの呼び出しを前提としており、別のスレッドから呼び出すと `InvalidOperationException` が発生します。

### レイキャストと重なり判定の戻り値 [#objects-returned-by-raycasts-and-overlaps]

`Physics.Raycast` や `OverlapSphere` などの物理クエリでは、プレイヤー、アバター、ほかのプロップ、ゲーム自体に属するコライダーが返ることがあります。`WasmScripting.WasmAccessManager.GetWrappedObjectScope` は、シーン内に存在する各オブジェクトに、スクリプトが属するコンテンツ内なら `Self`、それ以外なら `ExternalContent`（`ABI_INTERNAL_OBJECT` タグ付きのオブジェクトも含む）を割り当てます。そのため、現在のゲームビルドでは、こうして取得したコライダーから `transform`、`gameObject`、`parent`、`position` を読み取る際にアクセスチェックを通過できます。ゲームの列挙型に定義されている `GameInternal` は、どのオブジェクトにも割り当てられません。

例外が発生するのは、ハンドルのスコープが `None` の場合（プレハブアセット）、取得後に対象が破棄されてハンドルが無効になった場合（`WasmInvalidHandleException`）、対象のセッターを呼び出した場合（スコープに `Self` が必要）の 3 通りです。ヒットしたオブジェクトの階層をたどる前に `WasmUtils.GetScopeContext(obj)` でスコープを調べておくと、少ない手間でこれらの例外を避けられます。確認方法は[プロップのスクリプティングガイド](../prop-scripting.md#raycasting-from-a-prop)で説明しています。

## ガード [#guards]

一部のバインディングは、ガードクラスを経由して Unity の API を呼び出します。該当するのは `WasmScripting.WasmEngineGuards`、`WasmScripting.WasmGlobalStateGuards`、`WasmScripting.WasmShaderGuards`、`WasmScripting.WasmTextureGuards`、`WasmScripting.WasmInputGate` で、CCK 側でも Assembly-CSharp.dll の `WasmScripting` 名前空間に対応するクラスが定義されています。

| ガード | 制限内容 |
| --- | --- |
| `WasmTextureGuards` | テクスチャのコンストラクターと `RenderTexture.GetTemporary` は、いずれかの辺が 16384 を超えるか、サイズが 1 GiB を超えるテクスチャを拒否します。初期化せずに作ろうとすると（`createUninitialized: true`）、例外が発生します。スクリプトが解放しなかった一時テクスチャは、ワールドのアンロード時に解放されます。 |
| `WasmShaderGuards` | `Shader.SetGlobal*` に渡せるのは、`Shader.PropertyToID` で取得した ID のうち、元の名前が `_CCK`、`_AudioTexture`、`_Udon` のいずれかで始まるものだけです。書き込んだグローバル値は、ワールドのアンロード時にリセットされます。 |
| `WasmGlobalStateGuards` | 重力の大きさは有限値で、上限は 1000 です。シャドウ距離は 0～10000、カスケードの分割位置は 0～1 に収めます。レイヤーとエリアのインデックスは 0～31 である必要があります。スクリプトで追加した NavMesh データ、リンク、エージェント設定は追跡されます。`RemoveSettings` で削除できるのは、このワールドで作成した設定だけです。 |
| `WasmEngineGuards` | `Light.cullingMask` への書き込みでは、レイヤー 13～15（マスク `57344`）が除外されます。`AudioClip.Create` では、チャンネル数が 1～8、サンプルレートが 1000～192000 Hz、サンプルの総数が最大 48,000,000 という制限があります。`AudioSource.PlayClipAtPoint` と `GameObject.AddComponent<AudioSource>` は、出力をワールドのオーディオミキサーグループに送ります。`Destroy` は、コンテンツの後片付け用リストからも対象を取り除きます。 |
| `WasmInputGate` | メニューにフォーカスがあるときなど、CVR が入力を遮断している間は、`Input` の読み取りで `0`、`false`、空文字列のいずれかが返ります。 |

ワールドのアンロード時には `WasmGlobalStateGuards.RestoreAll` がグローバル状態をリセットします。`Time.timeScale = 1` で時間スケールを初期値に戻すほか、重力を `(0, -9.81, 0)` に戻し、2D のレイヤー衝突マスク、シャドウ距離、カスケードもすべて復元します。上の表に挙げたシェーダー、テクスチャ、NavMesh の後処理もこのときに行います。

## 互換インポート [#compatibility-imports]

CCK の WASM モジュールは Unity 2022 を対象に生成されていますが、ゲームは Unity 6 で動作しており、一部のメンバーの名前やシグネチャが変わっています。`RegisterBindings.RegisterWorld` と `RegisterBindings.RegisterProp` は、リンカーで同名の定義の上書きを許可したうえで、どちらも最後に `WasmScripting.Bindings.Legacy2022.Legacy2022Links.Register` を呼び出します。これにより、ワールド用リンカーとプロップ用リンカーに同じ 134 個の関数が登録されます。このバインダーはゲームにのみ含まれ、public-scripting と public-nightly の両ビルドで登録されます。

これらの関数の大半は、Unity 6 のバインダーが定義していないインポートに対応し、名前が変わったメンバーに呼び出しを渡します。

| CCK モジュールでの名前 | ゲームが呼び出すメンバー |
| --- | --- |
| `Rigidbody.velocity`、`ArticulationBody.velocity`、`Rigidbody2D.velocity` | `linearVelocity` |
| `Rigidbody.drag`、`angularDrag`（`Rigidbody2D`、`AreaEffector2D`、`PointEffector2D` の同名メンバーも含む） | `linearDamping`、`angularDamping` |
| `PhysicMaterial`（コンストラクターとすべてのプロパティ） | `PhysicsMaterial` |
| `Physics2D.velocityThreshold`（読み取り専用） | `Physics2D.bounceThreshold` |

名前が変わっていないものは、同名のメンバーを呼び出します。対象は `Object.GetInstanceID`、`RaycastHit.colliderInstanceID`、`ColliderHit.instanceID`、`Rigidbody.SetDensity`、`Rigidbody2D.isKinematic`、`Collider2D.usedByComposite`、`ContactFilter2D.NoFilter`、`Light.shape` と `cookieSize`、`ParticleSystem.SetTrails`、`Sprite.GetPhysicsShapeCount` と `GetPhysicsShapePointCount`、`Physics.BakeMesh`、`Physics` と `Physics2D` の `autoSyncTransforms` ゲッター、`Physics2D` の `BoxCastNonAlloc`、`CapsuleCastNonAlloc`、`CircleCastNonAlloc`、`LinecastNonAlloc` と、`RaycastNonAlloc` のオーバーロード 4 つおよび `GetRayIntersectionNonAlloc` のオーバーロード 2 つ、`OffMeshLink`、`OffMeshLinkData.offMeshLink`、`NavMeshLinkInstance.Remove`、`owner`、`valid`、`TMP_Text`、`TMP_Asset`、`TMP_FontAsset`、`TMP_SpriteAsset`、`TMP_CharacterInfo` のメンバーです。ほかにも `TMP_Text.SetText(string, bool)`、`TMP_Dropdown.OptionData(string, Sprite)`、引数が 8 個の `Texture2D` コンストラクター、`BaseMeshEffect.ModifyMesh(Mesh)` の各オーバーロードがあります。`TMP_TextInfo.Clear` と `ClearLineInfo` はバインドされていますが、アクセスチェックだけを行い、データは消去しません。

互換関数のうち 9 個は、モジュールが異なるシグネチャで呼び出すため、自動生成バインダーが定義したバインディングを上書きします。対象は、モジュールでは整数、Unity 6 では浮動小数点数を使う `NavMeshLink.costModifier`、`CommandBuffer` の `EnableKeyword`、`DisableKeyword`、`SetKeyword` のうち `GlobalKeyword` を受け取るオーバーロード、および `GlobalKeyword` のコンストラクター、`Create`、`name`、`ToString` です。モジュールでは `GlobalKeyword` をハンドルとして扱い、互換バインディングもハンドルとして受け取ります。

すべての互換関数にはオーナー条件 `Any` と通常のスコープマスクが適用されます。大半のゲッターは `Self` または `ExternalContent` の対象を受け付けますが、セッターや状態を変更するメソッドには `Self` が必要です。読み取りでも `Self` が必要なものには、`Object.GetInstanceID`、`TMP_Asset` の `hashCode`、`instanceID`、`materialHashCode` の各ゲッター、`TMP_FontAsset.version`、`TMP_SpriteAsset.version` があります。このため、別のプレイヤーや別のプロップに属するオブジェクトに対して `GetInstanceID` を呼び出すと、例外が発生します。アバターでは、アクセスチェックのある他の呼び出しと同様に、これらの関数はすべて例外をスローします。

## 関連ページ [#related]

[バインディング一覧](bindings-surface.mdx)ではバインドされている型をすべて確認でき、ワールド専用の型には目印が付いています。バインディングのない機能は[公開されていない API](not-exposed.md)、スコープとオーナーの規則は[権限](../permissions.md)、`CVR` インポートモジュールの詳細は [CVR のホスト関数](cvr-bindings.md)に記載しています。
