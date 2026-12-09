---
title: CVR のカメラ
description: "CVR が管理するカメラ（CVR.CVRCamera、CVRPlayerCamera、CVRPortableCamera）の CCK スタブが現行ビルドで動作しない理由と、カメラを扱うための代替 API を説明します。"
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "a49f4c9fecbd"
---

プレイヤーの視界は、ワールドとプロップに公開されている `UnityEngine.Camera.main` で取得できます（詳細は「[プレイヤーの視界と Camera.main](#the-players-view-cameramain)」を参照）。スクリプトが属するコンテンツ内のカメラを操作するには、バインド済みの `UnityEngine.Camera` 型を使います。

CCK には現在も、`PlayerCamera` と `PortableCamera` を備えた `CVR.CVRCamera` が含まれています。ただし、対応するホストバインディングは CCK 4.0.3-Preview.2-WASM に含まれず、ゲームの public-scripting 2026-12-08 版（ビルド 27217775、スクリプティング対応の安定版 2026.4.0）でも登録されていません。これらの型を使ってスクリプトをコンパイルすることはできますが、ホスト側で実際のカメラに結び付ける処理がないため、機能の実装に使えるのはバインディングが再び提供されてからです。

## スタブの宣言 [#what-the-stub-declares]

CCK の `Assembly-CSharp.dll` では、`CVR` 名前空間のスタブに `CVR.CVRCamera`、`CVR.CVRPlayerCamera`、`CVR.CVRPortableCamera` と列挙型 `CVR.CVRCameraRenderingMode` を次のように宣言しています。

```csharp
public abstract class CVRCamera
{
    public static CVRPlayerCamera   PlayerCamera   { get; internal set; }
    public static CVRPortableCamera PortableCamera { get; internal set; }
    public Camera GetCamera();

    public virtual float GetNearClipPlane();   public virtual void SetNearClipPlane(float v);
    public virtual float GetFarClipPlane();    public virtual void SetFarClipPlane(float v);
    public virtual bool GetAllowHDR();         public virtual void SetAllowHDR(bool v);
    public virtual DepthTextureMode GetDepthTextureMode(); public virtual void SetDepthTextureMode(DepthTextureMode v);
    public virtual bool GetUseOcclusionCulling(); public virtual void SetUseOcclusionCulling(bool v);
    public virtual bool GetAllowMSAA();        public virtual void SetAllowMSAA(bool v);
    public virtual LayerMask GetCullingMask(); public virtual void SetCullingMask(LayerMask v);
    public virtual CameraClearFlags GetClearFlags(); public virtual void SetClearFlags(CameraClearFlags v);
    public virtual Color GetBackgroundColor(); public virtual void SetBackgroundColor(Color v);
    public virtual bool GetLayerCullSpherical(); public virtual void SetLayerCullSpherical(bool v);
    public virtual float[] GetLayerCullDistances(); public virtual void SetLayerCullDistances(float[] arr);
    public virtual void CopyFrom(Camera source);
    public virtual void ResetToDefault();
    public virtual void CopyPostProcessing(Camera sourceCamera);
    public virtual void ClearPostProcessing();
    public Vector3 GetEyePosition(Camera.StereoscopicEye eye);
    public Quaternion GetEyeRotation(Camera.StereoscopicEye eye);
}

public sealed class CVRPlayerCamera : CVRCamera { public CVRCameraRenderingMode GetRenderingMode(); }
public sealed class CVRPortableCamera : CVRCamera { public bool IsActive(); }
public enum CVRCameraRenderingMode { Normal, FakeMultiPass, MockHMD }
```

宣言全体が `#if !CVR_CLIENT` で囲まれているため、これらの型が使われるのはエディターでのコンパイル時に限られます。スクリプトの WASM モジュールが実際に呼び出す関数は、CCK の WASM モジュールが提供します。

## 現行ビルドでの動作 [#status-in-this-build]

CCK とゲームのどちらのバインダーにも `CVRCamera` の関数は含まれず、`CVR` モジュールにもカメラ用のホスト関数はありません。以前のプレビュービルドでは旧バインダーに手書きのカメラ用バインディングがありましたが、Preview.3 向けにバインダーを書き換えた際に引き継がれませんでした。

ゲームの `CVR.Wrappers` 名前空間には、現在もカメラ用のラッパーと関連する型（`CVR.Wrappers.CVRCamera`、`CVR.Wrappers.CVRPlayerCamera`、`CVR.Wrappers.CVRPortableCamera`、`CVR.Wrappers.CVRCameraRenderingMode`）が残っています。ローカルプレイヤーを初期化する際は、`CVRWrappersHelper` が `CVRCamera.PlayerCamera`（デスクトップ用と VR 用のカメラ）と `CVRCamera.PortableCamera` に値を設定します。`LocalPlayer.CharacterController` のバインディングにも同じ名前空間のラッパーが使われており、将来のビルドではカメラもラッパーを介してバインドされる可能性があります。現時点でカメラのラッパーは WASM に公開されていません。

モジュールがゲーム側に定義のないカメラ関数をインポートした場合は、`WasmVM.FillNonLinkedWithEmptyStubs` がその関数をゼロを返すスタブで置き換えます。そのため、`PlayerCamera` と `PortableCamera` は `null` として扱います。セッターを呼び出してもカメラの状態は変わりません。

## カメラ操作の代替 API [#what-to-use-instead]

スクリプトが属するコンテンツ内に `Camera` を配置すると、バインド済みの `UnityEngine.Camera` のメンバーを使って、クリップ平面、カリングマスク、クリアフラグ、`targetTexture` などを扱えます。セッターが使えるのは、カメラが呼び出し元のスクリプトのスコープ内にある場合に限ります。`Camera.Render`、`RenderWithShader`、コマンドバッファーのメソッド、`RenderToCubemap` はワールド専用です。各メンバーの詳細は [バインディング一覧](bindings-surface.mdx) で確認できます。

スクリプトが属するコンテンツ内のカメラにローカルプレイヤーの頭が映らないようにするには、`LocalPlayer.SetHeadHiddenCamera(camera, true)` を呼び出します。関数の詳細は [CVR のホスト関数](cvr-bindings.md#localplayer) で確認できます。

## プレイヤーの視界と Camera.main [#the-players-view-cameramain]

`UnityEngine.Camera.main` はワールド用とプロップ用の両リンカーでバインドされており、それぞれのスクリプトから呼び出せます。取得できるメインカメラは、デスクトップと VR のどちらでもローカルプレイヤーの視界に対応し、デスクトップではゲームがポインターの向きを決める際の基準にもなります（`Assembly-CSharp.dll` の `ABI_RC.Core.InteractionSystem.ControllerRay`）。このバインディングでは、静的な対象に対するアクセスチェックでオーナーに `Any` を指定します。ワールドとプロップからの呼び出しはチェックを通過しますが、アバタースクリプトからの呼び出しは、ほかのアクセスチェック付きの呼び出しと同じく、[権限とアクセス制御](../permissions.md) で説明するオーナーコンテキストの制約により拒否されます。

メインカメラはスクリプトが属するコンテンツの外にあるため、ハンドルのスコープは `ExternalContent` です。プロップスクリプトからは `transform.position`、`transform.forward`、`fieldOfView` を読み取ることができ、`ScreenPointToRay` や `ViewportPointToRay` も呼び出せます。一方、セッターはどれもスコープが `Self` であることを要求するため、メインカメラに対して呼び出すと `WasmAccessDeniedException` が発生します。メインカメラとしてタグ付けされた有効なカメラがないと `Camera.main` は `null` を返すため、戻り値を確認してから使います。プレイヤーがデスクトップと VR を切り替えた際にメインカメラのオブジェクトが入れ替わるかどうかは未確認のため、参照をキャッシュする場合は 1〜2 秒ごとに取得し直します。

アバターの頭のボーンに追従する視点は、`LocalPlayer.PlayerObject` に対して `Player.GetViewPoint()` を呼び出すと取得できます。この視点とカメラでは基準が異なるため、照準をデスクトップのクロスヘアに合わせる必要がある場合は `Camera.main` を優先し、メインカメラが取得できない場合にこの視点を使います。詳しくは、プロップスクリプトの実装ガイドの「[プレイヤーの視点に合わせた照準](../prop-scripting.md#aim-from-the-players-view)」と [CVR のホスト関数](cvr-bindings.md#avatarpoint) を参照します。

## 関連ページ [#related]

利用できる関数や型は [CVR のホスト関数](cvr-bindings.md) と [UnityEngine の公開 API](unity-surface.md) で、現在バインドされていないものは [公開されていない API](not-exposed.md) で確認できます。
