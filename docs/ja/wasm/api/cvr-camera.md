---
title: CVR のカメラ
description: "CVR が管理するカメラ（CVR.CVRCamera、CVRPlayerCamera、CVRPortableCamera）の CCK スタブが現在のビルドで動作しない理由と、代わりに使える API を説明します。"
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "a15713160538"
---

プレイヤーの視界を取得するには、ワールドとプロップの両方にバインドされている `UnityEngine.Camera.main` を使ってください（[プレイヤーの視界](#the-players-view-cameramain)を参照）。自分のコンテンツ内に置いたカメラには、バインド済みの `UnityEngine.Camera` 型を使います。

CCK には引き続き `PlayerCamera` と `PortableCamera` を持つ `CVR.CVRCamera` が含まれています。ただし、CCK 4.0.3-Preview.2-WASM には対応するホストバインディングがなく、ゲームの public-scripting 2026-11-28 版（ビルド 27001621）でも登録されていません。これらの型を使うスクリプトはコンパイルできますが、ホスト側で実際のカメラにつながっていないため、バインディングが復活するまでは機能の実装に使わないでください。

## スタブの宣言

CCK の `Assembly-CSharp.dll` にある `CVR` 名前空間のスタブには、`CVR.CVRCamera`、`CVR.CVRPlayerCamera`、`CVR.CVRPortableCamera` と、列挙型 `CVR.CVRCameraRenderingMode` が次のように宣言されています。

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

これらの宣言はすべて `#if !CVR_CLIENT` の内側にあり、エディターでのコンパイル時にだけ使われます。作成したモジュールが実際に呼び出すのは、CCK の WASM モジュールが提供する関数です。

## 現在のビルドでの動作

CCK とゲームのどちらのバインダーにも `CVRCamera` の関数はなく、`CVR` モジュールにはカメラ用のホスト関数がありません。以前のプレビューでは旧バインダーに手書きのカメラ用バインディングがありましたが、Preview.3 向けの書き換えでは引き継がれませんでした。

ゲームには今も `CVR.Wrappers` 名前空間にラッパークラス（`CVR.Wrappers.CVRCamera`、`CVR.Wrappers.CVRPlayerCamera`、`CVR.Wrappers.CVRPortableCamera`、`CVR.Wrappers.CVRCameraRenderingMode`）があります。ローカルプレイヤーの初期化時に、`CVRWrappersHelper` が `CVRCamera.PlayerCamera`（デスクトップ用と VR 用のカメラ）と `CVRCamera.PortableCamera` に値を設定します。`LocalPlayer.CharacterController` のバインディングも、同じ名前空間のラッパーを使っています。将来のビルドでカメラのラッパーがバインドされる可能性はありますが、現在は WASM に公開されていません。

ゲーム側に定義のないカメラ関数をモジュールがインポートすると、`WasmVM.FillNonLinkedWithEmptyStubs` がゼロを返すスタブとして定義します。そのため、`PlayerCamera` と `PortableCamera` は `null` として扱い、セッターを呼んでも何も変わらないと考えてください。

## 代わりに使える API

自分のコンテンツ内でカメラを使う場合は、`Camera` を配置して、バインド済みの `UnityEngine.Camera` のメンバーで操作してください。クリップ平面、カリングマスク、クリアフラグ、`targetTexture` などを扱えます。セッターが動作するのは、カメラが自分のスコープにある場合だけです。`Camera.Render`、`RenderWithShader`、コマンドバッファーのメソッド、`RenderToCubemap` はワールド専用です。詳しくは[バインディング一覧](bindings-surface.mdx)を参照してください。

自分のカメラにローカルプレイヤーの頭が映らないようにするには、`LocalPlayer.SetHeadHiddenCamera(camera, true)` を呼び出してください。詳しくは [CVR のホスト関数](cvr-bindings.md#localplayer)を参照してください。

## プレイヤーの視界を取得する Camera.main [#the-players-view-cameramain]

`UnityEngine.Camera.main` は両方のリンカーでバインドされているため、ワールドとプロップのスクリプトから呼び出せます。返されるゲームのメインカメラは、デスクトップでも VR でもローカルプレイヤーの視界に対応します。ゲームもこのカメラを基準にデスクトップのポインターの向きを決めています（`Assembly-CSharp.dll` の `ABI_RC.Core.InteractionSystem.ControllerRay`）。このバインディングは静的な対象に対してオーナーを `Any` でチェックし、ワールドとプロップはチェックを通過します。アバターのスクリプトは、[権限](../permissions.md)で説明するオーナーコンテキストの制約により、アクセスチェックのあるほかの呼び出しと同様に拒否されます。

メインカメラは自分のコンテンツに含まれないため、ハンドルのスコープは `ExternalContent` です。プロップからは `transform.position`、`transform.forward`、`fieldOfView` を読み取ったり、`ScreenPointToRay` や `ViewportPointToRay` を呼び出したりできます。どのセッターもスコープに `Self` を必要とするため、呼び出すと `WasmAccessDeniedException` が発生します。メインカメラのタグが付いた有効なカメラがなければ、`Camera.main` は `null` を返すので、使用前に確認してください。デスクトップと VR を切り替えたときにメインカメラのオブジェクトが差し替わるかどうかは確認されていません。参照をキャッシュする場合は、1〜2 秒ごとに取得し直してください。

`LocalPlayer.PlayerObject` の `Player.GetViewPoint()` からも視点を取得できます。この視点はアバターの頭のボーンに追従します。照準をデスクトップのクロスヘアに合わせる必要がある場合は `Camera.main` を優先し、取得できない場合に視点を使ってください。[プロップのスクリプティングガイド](../prop-scripting.md#aim-from-the-players-view)と [CVR のホスト関数](cvr-bindings.md#avatarpoint)も参照してください。

## 関連項目

[CVR のホスト関数](cvr-bindings.md)、[UnityEngine の公開 API](unity-surface.md)、[公開されていない API](not-exposed.md)を参照してください。
