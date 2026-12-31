---
title: CVR のカメラ
description: "プレイヤーの視界には Camera.main、それ以外には Camera を使います。CCK の CVR.CVRCamera の型は現行ビルドでは使えません。"
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "6cbf98fef009"
---

プレイヤーの視界に合わせて照準を定めたり、どこを見ているかを調べたりするには、`UnityEngine.Camera.main` を使います。監視モニターや鏡用のカメラなどは、コンテンツ内に `Camera` を配置し、バインド済みの Unity のメンバーで操作します。Unity では CCK が `CVR.CVRCamera` クラスも公開しています。このクラスには `PlayerCamera` と `PortableCamera` がありますが、これを使用したスクリプトはビルドに失敗します。

## プレイヤーの視界と Camera.main [#the-players-view-cameramain]

`Camera.main` は、ワールドとプロップのスクリプトで使えます。プレイヤーの視界に対応するゲームのメインカメラを返し、ゲームも画面からレイを飛ばす際にこのカメラを使います。クライアントごとにローカルプレイヤーのカメラを取得するため、プロップの各複製は、それぞれのクライアントのプレイヤーの視界に追従します。アバタースクリプトから呼び出すと、現行のゲームビルドでアクセスチェックのあるほかの呼び出しと同様に例外が発生します。

メインカメラはスクリプトが属するコンテンツの外にあるため、読み取りはできますが変更はできません。プロップから `transform.position`、`transform.forward`、`fieldOfView` を読み取ったり、`ScreenPointToRay` や `ViewportPointToRay` を呼び出したりできます。メインカメラのセッターを呼び出すと、いずれも `... requires Self scope, the target object is ExternalContent.` というメッセージの例外が発生します。

メインカメラとしてタグ付けされた有効なカメラが存在しない場合、`Camera.main` は `null` を返します。この場合に備えて戻り値を確認し、同じ参照を使い続けずに 1〜2 秒ごとに取得し直します。

次のプロップスクリプトは、ローカルプレイヤーの視界の 2 m 前方にプロップのオブジェクトを浮かべ、視線と同じ方向に向けます。

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class LookPointer : WasmBehaviour
{
    Camera view;
    float refreshAt;

    void Update()
    {
        if (view == null || Time.time > refreshAt)
        {
            view = Camera.main;          // the local player's view, or null
            refreshAt = Time.time + 2f;
        }
        if (view == null) return;

        Ray ray = view.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        transform.SetPositionAndRotation(ray.origin + ray.direction * 2f, Quaternion.LookRotation(ray.direction));
    }
}
```

各クライアントがローカルプレイヤーの前にプロップを移動するため、プレイヤーごとに見え方が異なります。全員にスポーンしたプレイヤーの照準を表示するには、そのプレイヤーのクライアント上の複製から[ネットワーク通信](../networking.md)で結果を送信します。

プレイヤーがどこを見ているかを調べるもう一つの方法は `Player.GetViewPoint()` です。カメラではなくアバターの頭のボーンに追従する視点を返し、リモートプレイヤーに対しても使えます。デスクトップのクロスヘアに照準を合わせる必要がある場合は `Camera.main` を優先し、リモートプレイヤーについては視点を使います（[AvatarPoint](cvr-bindings.md#avatarpoint)と[プロップスクリプティングガイド](../prop-scripting.md)を参照）。

## スクリプトが属するコンテンツ内のカメラ [#cameras-in-your-own-content]

ワールドやプロップ内に配置した `Camera` がスクリプトと同じコンテンツに属していれば、そのクリップ平面、カリングマスク、クリアフラグ、画角、`targetTexture` をスクリプトから設定できます。これらはプロップでも設定可能です。手動でのレンダリングはワールド専用で、プロップから `Camera.Render`、`RenderWithShader`、`RenderToCubemap` やコマンドバッファーのメソッドを呼び出しても何も起こりません（[ワールド専用のメンバー](unity-surface.md#world-only-members)を参照）。

こうしたカメラの映像にローカルアバターの頭を映さないようにするには、`LocalPlayer.SetHeadHiddenCamera(camera, true)` を呼び出します（[LocalPlayer](cvr-bindings.md#localplayer) を参照）。カメラがスクリプトと同じコンテンツに属している必要があり、ワールドとプロップのスクリプトで使えます。

## CCK の CVR.CVRCamera [#cvrcvrcamera-in-the-cck]

CCK は Unity 向けの API で次の型を宣言しているため、エディターの入力補完にも表示されます。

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

スクリプトのビルドで参照する API（CCK WASM モジュール 0.0.86）にはこれらの型が一切含まれておらず、ゲーム側にも対応する機能がありません。これらの型を参照するスクリプトは Unity でのコンパイルには成功しても、ビルドに失敗します。`CVRCamera.PlayerCamera` では CS0103（`The name 'CVRCamera' does not exist in the current context`）、これらの型の変数を宣言した場合は CS0246、完全修飾名 `CVR.CVRCamera` では CS0234 が発生します。`Camera.main` とコンテンツ内のカメラを使います。

## 関連ページ [#related]

[CVR API](cvr-bindings.md)、[UnityEngine の公開 API](unity-surface.md)、[公開されていない API](not-exposed.md)を参照します。
