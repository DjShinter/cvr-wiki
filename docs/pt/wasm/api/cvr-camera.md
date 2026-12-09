---
title: Câmeras do CVR
description: "As implementações vazias do CCK para as câmeras gerenciadas pelo CVR (CVR.CVRCamera, CVRPlayerCamera e CVRPortableCamera), a falta de suporte nesta build e as APIs disponíveis como alternativa."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "a49f4c9fecbd"
---

Para obter a visão do jogador, use `UnityEngine.Camera.main`, que tem binding para props e mundos (veja [a seção sobre a visão do jogador](#the-players-view-cameramain)). Para controlar câmeras que fazem parte do mesmo conteúdo que o script, use o tipo `UnityEngine.Camera` exposto nos bindings.

O CCK ainda inclui `CVR.CVRCamera` com `PlayerCamera` e `PortableCamera`, mas nem o CCK 4.0.3-Preview.2-WASM nem o jogo na branch public-scripting de 2026-12-08 (build 27217775, versão estável 2026.4.0 com suporte a scripts) registram bindings do host para essas câmeras. Os scripts que usam esses tipos compilam, mas o host não os conecta às câmeras do jogo. Aguarde a volta dos bindings antes de criar recursos que dependam desses tipos.

## Declarações do CCK [#what-the-stub-declares]

A `Assembly-CSharp.dll` do CCK contém as implementações vazias do namespace `CVR`. A seguir estão as declarações de `CVR.CVRCamera`, `CVR.CVRPlayerCamera` e `CVR.CVRPortableCamera`, além do enum `CVR.CVRCameraRenderingMode`.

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

Como ficam dentro de `#if !CVR_CLIENT`, essas declarações só entram na compilação para o editor. As funções que o script chama em tempo de execução vêm do módulo WASM do CCK.

## Suporte na build atual [#status-in-this-build]

Nenhuma das classes que registram bindings no CCK ou no jogo contém funções de `CVRCamera`, e o módulo `CVR` não oferece funções do host para câmeras. No sistema anterior de registro, as prévias incluíam bindings de câmera escritos à mão, que ficaram de fora quando o código foi reescrito para a Preview.3.

O jogo ainda inclui os wrappers do namespace `CVR.Wrappers` (`CVR.Wrappers.CVRCamera`, `CVR.Wrappers.CVRPlayerCamera`, `CVR.Wrappers.CVRPortableCamera`, `CVR.Wrappers.CVRCameraRenderingMode`). Durante a configuração do jogador local, `CVRWrappersHelper` atribui as câmeras dos modos desktop e VR a `CVRCamera.PlayerCamera` e a câmera portátil a `CVRCamera.PortableCamera`. Os bindings de `LocalPlayer.CharacterController` usam wrappers desse mesmo namespace. Uma build futura pode usar os wrappers de câmera para oferecer bindings, mas hoje eles não estão expostos ao WASM.

Ao importar uma função de câmera que o jogo não define, o módulo recebe de `WasmVM.FillNonLinkedWithEmptyStubs` uma implementação vazia que retorna zero em cada resultado. Na prática, trate `PlayerCamera` e `PortableCamera` como `null` e considere que os métodos de escrita não têm efeito.

## APIs alternativas para câmeras [#what-to-use-instead]

Adicione uma `Camera` ao mesmo conteúdo que o script e controle-a pelos membros de `UnityEngine.Camera` expostos nos bindings, como os planos de recorte, a máscara de descarte, os sinalizadores de limpeza e `targetTexture`. Os métodos de escrita só funcionam para câmeras nesse mesmo escopo. `Camera.Render`, `RenderWithShader`, os métodos de buffer de comandos e `RenderToCubemap` são exclusivos de mundos. Consulte [Bindings disponíveis](bindings-surface.mdx).

Para ocultar a cabeça do jogador local na imagem de uma câmera que pertence ao mesmo conteúdo, chame `LocalPlayer.SetHeadHiddenCamera(camera, true)`, conforme descrito em [Funções do host do CVR](cvr-bindings.md#localplayer).

## Visão do jogador com Camera.main [#the-players-view-cameramain]

Como os dois linkers registram `UnityEngine.Camera.main`, tanto scripts de mundos quanto de props podem obter a câmera principal do jogo, que corresponde à visão do jogador local nos modos desktop e VR. No modo desktop, o jogo também usa essa câmera para direcionar o ponteiro (`ABI_RC.Core.InteractionSystem.ControllerRay` em `Assembly-CSharp.dll`). O binding verifica o proprietário `Any` em um alvo estático, e os scripts de mundos e de props passam nessa verificação. Em scripts de avatar, essa chamada falha, assim como todas as que verificam acesso, devido à limitação do contexto de proprietário descrita em [Permissões](../permissions.md).

Como a câmera principal fica fora do conteúdo ao qual o script pertence, o identificador interno da câmera tem escopo `ExternalContent`. Scripts de props podem ler `transform.position`, `transform.forward` e `fieldOfView` ou chamar `ScreenPointToRay` e `ViewportPointToRay`, mas toda operação de escrita nessa câmera lança `WasmAccessDeniedException` por exigir o escopo `Self`. Verifique se `Camera.main` retorna `null`, o que ocorre quando nenhuma câmera habilitada está marcada como principal. Como ainda não se sabe se o jogo substitui o objeto da câmera principal ao alternar entre os modos desktop e VR, atualize a referência a cada um ou dois segundos caso ela fique em cache.

Outra opção é chamar `Player.GetViewPoint()` em `LocalPlayer.PlayerObject`. Esse ponto de vista acompanha o osso da cabeça do avatar, enquanto a câmera acompanha a visão do jogador. Por isso, quando a mira precisar coincidir com a retícula do modo desktop, prefira `Camera.main` e mantenha o ponto de vista como alternativa. Consulte o [Guia de criação de scripts para props](../prop-scripting.md#aim-from-the-players-view) e as [Funções do host do CVR](cvr-bindings.md#avatarpoint).

## Tópicos relacionados [#related]

Consulte também [Funções do host do CVR](cvr-bindings.md), [API exposta do UnityEngine](unity-surface.md) e [APIs não expostas](not-exposed.md).
