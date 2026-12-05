---
title: Câmeras do CVR
description: "As implementações vazias do CCK para as câmeras gerenciadas pelo CVR (CVR.CVRCamera, CVRPlayerCamera e CVRPortableCamera), por que elas não funcionam nesta build e quais APIs você pode usar."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "a15713160538"
---

Para obter a visão do jogador, use `UnityEngine.Camera.main`. O binding está disponível para scripts de props e de mundos (veja [a seção sobre a visão do jogador](#the-players-view-cameramain)). Para câmeras no seu próprio conteúdo, use o tipo `UnityEngine.Camera` exposto nos bindings.

O CCK ainda inclui `CVR.CVRCamera` com `PlayerCamera` e `PortableCamera`. Esses tipos permitem que os scripts compilem, mas ficam desconectados das câmeras do jogo em tempo de execução. Os bindings do host estão ausentes tanto no CCK 4.0.3-Preview.2-WASM quanto na build public-scripting de 2026-11-28 (build 27001621). Espere os bindings voltarem antes de usar esses tipos em um recurso.

## O que as implementações vazias declaram

As implementações vazias do namespace `CVR` (`CVR.CVRCamera`, `CVR.CVRPlayerCamera`, `CVR.CVRPortableCamera` e o enum `CVR.CVRCameraRenderingMode`, na `Assembly-CSharp.dll` do CCK) têm as seguintes declarações.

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

Todas essas declarações ficam dentro de `#if !CVR_CLIENT` e só entram na compilação para o editor. As chamadas que o seu módulo faz em tempo de execução vêm do módulo WASM do CCK.

## Situação nesta build

As classes que registram os bindings no CCK e no jogo não têm funções de `CVRCamera`. O módulo `CVR` também não contém funções do host para câmeras. As versões de prévia anteriores tinham bindings de câmera escritos à mão no sistema antigo. Eles ficaram de fora quando esse sistema foi reescrito para a Preview.3.

O jogo ainda tem classes wrapper no namespace `CVR.Wrappers` (`CVR.Wrappers.CVRCamera`, `CVR.Wrappers.CVRPlayerCamera`, `CVR.Wrappers.CVRPortableCamera`, `CVR.Wrappers.CVRCameraRenderingMode`). Durante a configuração do jogador local, `CVRWrappersHelper` atribui `CVRCamera.PlayerCamera` (câmeras dos modos desktop e VR) e `CVRCamera.PortableCamera`. Os bindings de `LocalPlayer.CharacterController` usam wrappers do mesmo namespace. Uma build futura poderia oferecer bindings para esses wrappers de câmera. Na build atual, eles ficam fora da API exposta a WASM.

Se um módulo importar uma função de câmera ausente no jogo, `WasmVM.FillNonLinkedWithEmptyStubs` fornece uma implementação vazia que retorna zero. Na prática, trate `PlayerCamera` e `PortableCamera` como `null` e considere que os métodos de escrita não têm efeito.

## APIs que você pode usar

Para controlar suas próprias câmeras, adicione uma `Camera` ao seu conteúdo e use os membros de `UnityEngine.Camera` expostos nos bindings para ajustar planos de recorte, máscara de descarte, sinalizadores de limpeza, `targetTexture` e outras configurações. Os métodos de escrita só funcionam quando a câmera está no escopo do seu conteúdo. `Camera.Render`, `RenderWithShader`, os métodos de buffer de comandos e `RenderToCubemap` são exclusivos de mundos. Veja [Bindings disponíveis](bindings-surface.mdx).

Para ocultar a cabeça do jogador local em uma câmera sua, chame `LocalPlayer.SetHeadHiddenCamera(camera, true)` (veja [Funções do host do CVR](cvr-bindings.md#localplayer)).

## A visão do jogador com Camera.main [#the-players-view-cameramain]

Os dois linkers disponibilizam `UnityEngine.Camera.main`, então você pode fazer essa chamada em scripts de mundos e de props. Ela retorna a câmera principal do jogo, que corresponde à visão do jogador local tanto no modo desktop quanto em VR. O jogo também usa essa câmera para mirar o ponteiro do modo desktop (`ABI_RC.Core.InteractionSystem.ControllerRay` em `Assembly-CSharp.dll`). O binding verifica o proprietário `Any` com um alvo estático, e a verificação passa em mundos e props. Em scripts de avatar, essa chamada falha como qualquer outra chamada com verificação de acesso, pela limitação do contexto de proprietário descrita em [Permissões](../permissions.md).

Como a câmera principal fica fora do seu conteúdo, o identificador interno dela tem escopo `ExternalContent`. Em um prop, você pode ler `transform.position`, `transform.forward` e `fieldOfView`, ou chamar `ScreenPointToRay` e `ViewportPointToRay`. Nessa câmera, as operações de escrita lançam `WasmAccessDeniedException` porque exigem o escopo `Self`. Verifique se `Camera.main` retorna `null`, o que ocorre quando nenhuma câmera habilitada está marcada como principal. Ainda não se sabe se o jogo substitui o objeto da câmera principal quando o jogador alterna entre o modo desktop e VR. Se você guardar uma referência à câmera, atualize-a a cada um ou dois segundos.

Você também pode chamar `Player.GetViewPoint()` em `LocalPlayer.PlayerObject`. O ponto de vista acompanha o osso da cabeça do avatar. Quando a mira precisar coincidir com a retícula do modo desktop, use `Camera.main` e recorra ao ponto de vista se a câmera estiver indisponível. Veja o [Guia de scripts para props](../prop-scripting.md#aim-from-the-players-view) e as [Funções do host do CVR](cvr-bindings.md#avatarpoint).

## Veja também

Consulte [Funções do host do CVR](cvr-bindings.md), [API exposta do UnityEngine](unity-surface.md) e [APIs não expostas](not-exposed.md).
