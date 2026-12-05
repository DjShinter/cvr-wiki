---
title: UnityEngine の公開 API
description: ゲームが Unity と TMPro のバインディングを生成して名前を付ける仕組みと、ワールド専用の機能、アクセスチェックやガードによる制限を説明します。
tags: [wasm, api, unity]
sourceHash: "a862361b513a"
---

スクリプトが Unity の型を使うと、呼び出しは自動生成されたバインダーを経由します。バインドされた型ごとに `<Type>Links` クラスが 1 つあり、`BindWorld` と `BindProp` がそれぞれ別のリンカーにバインディングを登録します。ワールドスクリプトでは約 6,970 個、アバターとプロップのスクリプトでは約 6,640 個の Unity 関数を使えます。差が出るのは、オブジェクトの生成、グローバル状態の変更、GPU での計算、直接レンダリングがワールド専用だからです。どの呼び出しでもスコープを確認し、特に影響が大きい呼び出しでは、ガードクラスが値を許容範囲内に収めるか、受け付けない値を拒否します。

バインドされた型の全リストは[バインディング一覧](bindings-surface.mdx)を参照してください。ここでは、その API が動く仕組みを説明します。

## バインダーの定義場所

| 定義場所 | 名前空間（すべて `Assembly-CSharp.dll` 内） | 内容 |
| --- | --- | --- |
| CCK とゲーム | `WasmScripting.Bindings.<Namespace>`（例は `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`） | 型ごとに 1 つの自動生成バインダー |
| CCK とゲーム | `WasmScripting.Bindings.Manual` | 手書きの `DebugLinks`、`ObjectLinks`、`GameObjectLinks`、`GraphicsBufferLinks` |
| CCK とゲーム | `WasmScripting` | ガードクラス |
| ゲームの public-nightly のみ | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Unity 2022 の互換インポート。public-scripting ビルドでは登録されません。 |

`WasmScripting.Bindings.RegisterBindings` は、すべてのバインダーを呼び出します。このクラスのヘッダーには、自動生成されたことが記されています。CCK 側のクラスを使うとエディター内テストモードでスクリプトを実行でき、クライアントではゲーム側のクラスが使われます。

## インポートモジュールと命名

Unity のバインディングは、.NET の名前空間と同じ名前の WASM インポートモジュールで定義されています。

| インポートモジュール | 関数の数（ワールド用リンカー） |
| --- | --- |
| `UnityEngine` | 約 5,110 |
| `TMPro` | 620 |
| `UnityEngine.UI` | 558 |
| `UnityEngine.Rendering` | 248 |
| `UnityEngine.AI` | 203 |
| `UnityEngine.Animations` | 137 |
| `Unity.AI.Navigation` | 71 |
| `UnityEngine.Playables` | 17 |
| `UnityEngine.EventSystems` | 6 |

表の数字は、ゲームビルドで自動生成された関数の数です。手書きのバインダーは、これに数個の関数（`Debug_fn_Log_1`、`Object_fn_Instantiate_1` など）を追加します。

関数名は `<Type>_<kind>_<Member>_<overload>` の形式です。

| 種類 | 例 | 意味 |
| --- | --- | --- |
| `get` | `Transform_get_position_1` | プロパティのゲッター |
| `set` | `Transform_set_position_1` | プロパティのセッター |
| `fn` | `Transform_fn_Find_1`、`RenderTexture_fn_GetTemporary_3` | メソッド。末尾の番号でオーバーロードを区別します。 |
| `ctor` | `GameObject_ctor_1`、`Material_ctor_2` | コンストラクター |

入れ子になった型では、型名の部分をアンダースコアでつなぎます（`ParticleSystem_MainModule_get_duration_1`）。CCK がダウンロードするゲストランタイム（モジュール 0.0.86）がこれらの関数を通常の Unity API でラップするので、スクリプトにこの名前を直接書く必要はありません。

## 2 つのリンカー

`BindingManager` はセッションごとに 1 回、リンカーを作ります。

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

`BindProp` は `RegisterBindings.RegisterProp` と、共通の手書きバインダーだけを呼び出します。ワールドのコンテンツは `WasmManager.WorldLinker` にリンクし、アバターとプロップはどちらも `WasmManager.PropLinker` にリンクします（`WasmScriptingBridge`）。アバター専用の公開 API はないため、アバタースクリプトから見える API はプロップスクリプトと同じです。

リンカーに関数がなくても、ロード時にエラーにはなりません。インスタンス化の前に、`WasmVM` が未解決のインポートをすべてゼロ値を返すスタブで補います。そのため、プロップスクリプトからワールド専用の関数を呼び出すと、例外は発生せず、`0`、`false`、全フィールドがゼロの構造体、空文字列のいずれかが返ります。戻り値がオブジェクトの場合はハンドル `0` が返ります。null を表すのは `-1` だけなので、モジュールはこれを null ではないオブジェクトとしてラップしますが、要求したオブジェクトとは異なります。共通コードがプロップで実行される可能性があるなら、ワールド専用の呼び出しに頼る前にコンテンツ種別を確認してください。

## ワールド専用の型

`BindProp` が空のバインダーは、`Input`、`Graphics`、`GraphicsBuffer`、`ComputeBuffer`、`ComputeShader`、`RenderParams`、`AvatarBuilder` の 7 つです。手書きの `GraphicsBuffer.SetData` と `GetData` もワールド専用です。以前のビルドでは、このうち 2 つのメンバーが Unity 2022 の互換バインダーを通じてプロップでも使えました。引数が 12 個の `Graphics.DrawMeshInstanced` のオーバーロード（末尾が `Camera`、`LightProbeUsage`、`LightProbeProxyVolume` のもの）と、`RenderParams.lightProbeProxyVolume` です。現在のゲームビルドではこのバインダーが登録されないため、どちらもプロップ用にはバインドされず、プロップからの `Graphics` の呼び出しはすべてスタブになります。

## ワールド専用のメンバー

共通のバインダーでも、一部のメンバーはプロップ用リンカーに登録されません。オブジェクトの生成、グローバル状態の変更、直接レンダリングに関わるメンバーが該当します。

| 分類 | メンバー |
| --- | --- |
| オブジェクトの生成 | `Object.Instantiate`（4 つのオーバーロードすべて）と `GameObject.AddComponent`（手書きの `BindWorldOnly`） |
| オブジェクトの生成 | コンストラクターは `GameObject`、`Material`、`Mesh`、`Texture2D`（すべてのオーバーロード）、`Texture2DArray`、`Texture3D`、`Cubemap`、`CubemapArray`、`RenderTexture`、`CustomRenderTexture`、`AnimationClip`、`AnimatorOverrideController`、`AvatarMask`、`Font`、`TextAsset`、`ComputeBuffer`、`GraphicsBuffer`、`RenderParams` です。`new PhysicMaterial(...)` は以前、互換バインダーを通じてプロップ用にバインドされていました。現在のゲームビルドでは、どのコンテンツ種別にもバインドされません。 |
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

これらのプロパティ（`RenderSettings.fogColor` や `Time.timeScale` など）は、すべてのコンテンツ種別から読み取れます。ワールド専用なのは書き込みだけです。

## アクセスチェック

自動生成された関数はどれも、Unity を操作する前にハンドルを解決し、次のように `CheckAccess` を呼び出します。

```csharp
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self, current.AccessManager.GetScope(selfId),
    "Transform_set_position_1");
val.position = position;
```

スクリプトから呼び出せる機能はリンカーで決まるため、コンテンツ種別を渡す引数は廃止されています。アクセスチェックでは次の 2 点を確認します。

| 確認する項目 | 値 |
| --- | --- |
| 呼び出しが使う各ハンドルのスコープ | `Self`（自分のコンテンツ内）、`ExternalContent`（CVR のオブジェクトを含む、シーン内のそれ以外のオブジェクト）、`None`（プレハブアセット。アクセス不可） |
| 実行中のスクリプトのオーナー | プロップでは `Self` または `Other`、ワールドでは `Any` |

自動生成されたバインダーは、次のスコープマスクを使います。

| メンバーの種類 | スコープマスク | 動作 |
| --- | --- | --- |
| ゲッターと読み取り専用メソッド | `Self` または `ExternalContent` | プレイヤーやゲーム自体のオブジェクトなど、プレハブアセット以外のシーン内のオブジェクトを読み取れます。 |
| セッターと状態を変更するメソッド | `Self` | 変更できるのは、自分のコンテンツ内にあるオブジェクトだけです。引数に渡すオブジェクトもチェックされます。 |
| 静的メンバー | `Self` または `Self` と `ExternalContent` | 対象のスコープは `Any` として渡されるため、スコープのチェックは常に通ります。適用されるのはオーナーのチェックだけです。 |

自動生成されたバインダーは、すべてオーナーに `Any` を渡します。ただし、現在のゲームビルドで `CVRScriptContext` が認識するのは `CVRSpawnable`（プロップ）と `CVRWorld`（ワールド）だけです。アバターのルートのオーナーは `None` になり、オーナーマスクが `Any` でもチェックに失敗します。そのため、アバタースクリプトでは `CheckAccess` を実行する Unity の呼び出しがすべて拒否されます。[権限](../permissions.md)を参照してください。

チェックに失敗すると、ゲスト内で `WasmAccessDeniedException` が発生します。たとえば `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` というメッセージが出ます。また、メインスレッド以外からバインディングを呼び出すと、どのバインディングでも `InvalidOperationException` が発生します。

### レイキャストや重なり判定が返すオブジェクト

`Physics.Raycast`、`OverlapSphere` などのクエリは、プレイヤー、アバター、他のプロップ、ゲーム自体に属するコライダーを返すことがあります。`WasmScripting.WasmAccessManager.GetWrappedObjectScope` は、シーン内に存在する各オブジェクトに `Self`（自分のコンテンツ内）または `ExternalContent`（`ABI_INTERNAL_OBJECT` タグが付いたものを含む、それ以外のオブジェクト）を割り当てます。そのため、現在のゲームビルドでは、こうしたコライダーの `transform`、`gameObject`、`parent`、`position` の読み取りはチェックを通ります。ゲームの列挙型には `GameInternal` も定義されていますが、割り当てられることはありません。

呼び出しで例外が発生するのは、ハンドルのスコープが `None` の場合（プレハブアセット）、ハンドルを取得した後にオブジェクトが破棄された場合（無効になったハンドルで `WasmInvalidHandleException` が発生）、対象のセッターを呼び出した場合（`Self` スコープが必要）の 3 つです。ヒットしたオブジェクトの階層をたどる前に `WasmUtils.GetScopeContext(obj)` を確認しておけば、わずかな手間でこれらの例外を避けられます。[プロップのスクリプティングガイド](../prop-scripting.md#raycasting-from-a-prop)を参照してください。

## ガード

一部のバインディングは Unity を直接呼び出さず、ガードクラスを経由します。ガードには `WasmScripting.WasmEngineGuards`、`WasmScripting.WasmGlobalStateGuards`、`WasmScripting.WasmShaderGuards`、`WasmScripting.WasmTextureGuards`、`WasmScripting.WasmInputGate` があり、CCK 側でも同じクラスが `WasmScripting` 名前空間（Assembly-CSharp.dll）に用意されています。

| ガード | 制限内容 |
| --- | --- |
| `WasmTextureGuards` | テクスチャのコンストラクターと `RenderTexture.GetTemporary` は、いずれかの辺が 16384 を超えるか、サイズが 1 GiB を超えるテクスチャを拒否します。初期化せずに作ろうとすると（`createUninitialized: true`）、例外が発生します。スクリプトが解放しなかった一時テクスチャは、ワールドのアンロード時に解放されます。 |
| `WasmShaderGuards` | `Shader.SetGlobal*` に渡せるのは、`Shader.PropertyToID` で取得した ID のうち、元の名前が `_CCK`、`_AudioTexture`、`_Udon` のいずれかで始まるものだけです。書き込んだグローバル値は、ワールドのアンロード時にリセットされます。 |
| `WasmGlobalStateGuards` | 重力の大きさは有限値で、上限は 1000 です。シャドウ距離は 0～10000、カスケードの分割位置は 0～1 に収めます。レイヤーとエリアのインデックスは 0～31 である必要があります。スクリプトで追加した NavMesh データ、リンク、エージェント設定は追跡されます。`RemoveSettings` で削除できるのは、このワールドで作成した設定だけです。 |
| `WasmEngineGuards` | `Light.cullingMask` への書き込みでは、レイヤー 13～15（マスク `57344`）が除外されます。`AudioClip.Create` では、チャンネル数が 1～8、サンプルレートが 1000～192000 Hz、サンプルの総数が最大 48,000,000 という制限があります。`AudioSource.PlayClipAtPoint` と `GameObject.AddComponent<AudioSource>` は、出力をワールドのオーディオミキサーグループに送ります。`Destroy` は、コンテンツの後片付け用リストからも対象を取り除きます。 |
| `WasmInputGate` | メニューにフォーカスがあるときなど、CVR が入力を遮断している間は、`Input` の読み取りで `0`、`false`、空文字列のいずれかが返ります。 |

ワールドをアンロードすると、`WasmGlobalStateGuards.RestoreAll` がグローバル状態をリセットします。`Time.timeScale = 1` に設定し、重力を `(0, -9.81, 0)` に戻し、2D のレイヤー衝突マスクをすべて復元して、シャドウ距離とカスケードも元に戻します。上記のシェーダー、テクスチャ、NavMesh の後片付けも行います。

## 互換インポート

以前のゲームビルドでは、`Legacy2022Links.Register` を `RegisterWorld` と `RegisterProp` の両方の末尾で呼び出し、リンカーで同じ名前の定義を上書きできるようにしていました。以前の公開 API を対象にビルドしたモジュールが引き続きリンクできるように、旧 Unity 2022 バインダーのインポート名を約 130 個定義していました。該当するのは、`PhysicMaterial_*`（Unity 6 では型名が `PhysicsMaterial`）、`OffMeshLink_*`、`NavMeshLinkInstance_*`、従来の `Physics2D` と `Rigidbody2D` のメンバー、いくつかの `TMP_Text` のメンバーです。このバインダーはゲームにだけ存在し、CCK には含まれていませんでした。

このサイトが対象とする public-scripting ビルドでは、このバインダーは登録されなくなりました。public-nightly では引き続き登録されます。CCK の WASM モジュールは現在もこれらの名前をインポートするため、ゲームは空のスタブで補います。これらを使うスクリプトはコンパイルもロードもできますが、呼び出しても何も起きず、既定値が返ります。対象の名前と代替 API は[公開されていない API](not-exposed.md#unity-2022-names-the-game-no-longer-binds)を参照してください。

## 関連ページ

[バインディング一覧](bindings-surface.mdx)にはすべてのバインド済みの型があり、ワールド専用の型には印が付いています。バインディングのない API は[公開されていない API](not-exposed.md)を参照してください。[権限](../permissions.md)にはスコープとオーナーの規則がまとめられています。`CVR` インポートモジュールは [CVR のホスト関数](cvr-bindings.md)を参照してください。
