---
title: Câmeras do CVR
description: "Use Camera.main para a visão do jogador e componentes Camera nos demais casos. Os tipos CVR.CVRCamera exibidos no CCK não funcionam nesta build."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "6cbf98fef009"
---

Para mirar a partir da visão do jogador ou consultar a direção do olhar, use `UnityEngine.Camera.main`. Para criar câmeras próprias, por exemplo, para um monitor de segurança ou um espelho, adicione uma `Camera` ao conteúdo e controle-a pelos membros do Unity que têm binding. O CCK também mostra no Unity uma classe `CVR.CVRCamera` com `PlayerCamera` e `PortableCamera`, mas um script que a utiliza falha durante a build.

## Visão do jogador com Camera.main [#the-players-view-cameramain]

`Camera.main` funciona em scripts de mundos e props e retorna a câmera principal do jogo, pela qual o jogador vê a cena. O jogo usa essa câmera como origem dos raios que lança a partir da tela. Cada cliente recebe a câmera do próprio jogador local, de modo que cada cópia de um prop acompanha a visão do jogador daquele computador. Em scripts de avatares, a chamada lança uma exceção, assim como todas as chamadas com verificação de acesso na build atual do jogo.

A câmera fica fora do conteúdo do script e permite apenas leitura. É possível consultar `transform.position`, `transform.forward` e `fieldOfView` ou chamar `ScreenPointToRay` e `ViewportPointToRay` a partir de um prop. Todos os métodos de escrita nessa câmera lançam a exceção `... requires Self scope, the target object is ExternalContent.`

`Camera.main` retorna `null` quando nenhuma câmera habilitada tem a tag de câmera principal. Verifique essa condição e consulte a câmera novamente a cada um ou dois segundos, evitando manter indefinidamente a mesma referência.

Este script de prop faz o objeto flutuar dois metros à frente do jogador local, apontado na direção do olhar.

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

Cada cliente move o prop para a frente do próprio jogador local, de modo que cada jogador o vê em uma posição diferente. Envie o resultado pela [Rede](../networking.md) a partir da cópia de quem colocou o prop na cena, caso todos devam ver a direção da mira desse jogador.

Outra forma de descobrir para onde um jogador olha é `Player.GetViewPoint()`, que acompanha o osso da cabeça do avatar em vez da câmera e também funciona para jogadores remotos. Prefira `Camera.main` quando a mira precisar coincidir com a retícula no modo desktop e use o ponto de vista para os demais jogadores (consulte [AvatarPoint](cvr-bindings.md#avatarpoint) e o [Guia de criação de scripts para props](../prop-scripting.md)).

## Câmeras no próprio conteúdo [#cameras-in-your-own-content]

Uma `Camera` que faz parte do mundo ou prop do script pertence ao próprio conteúdo. Assim, é possível definir por script os planos de recorte, a máscara de descarte, os sinalizadores de limpeza, o campo de visão e `targetTexture`. Isso também funciona em props. A renderização manual é exclusiva de mundos: `Camera.Render`, `RenderWithShader`, `RenderToCubemap` e os métodos de buffer de comandos não têm efeito em props (consulte [Membros exclusivos de mundos](unity-surface.md#world-only-members)).

Para ocultar a cabeça do avatar local na imagem de uma câmera desse tipo, chame `LocalPlayer.SetHeadHiddenCamera(camera, true)` (consulte [LocalPlayer](cvr-bindings.md#localplayer)). A câmera precisa pertencer ao conteúdo do script, e a chamada funciona em scripts de mundos e props.

## CVR.CVRCamera no CCK [#cvrcvrcamera-in-the-cck]

A versão da API do CCK para o Unity declara os tipos a seguir, por isso eles aparecem no preenchimento automático do editor.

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

A API usada para gerar a build do script, no módulo WASM do CCK 0.0.86, não inclui nenhum desses tipos, e o jogo não oferece a funcionalidade correspondente. Um script que faz referência a eles compila no Unity, mas falha durante a build: `CVRCamera.PlayerCamera` gera CS0103 (`The name 'CVRCamera' does not exist in the current context`), uma variável de um desses tipos gera CS0246, e o nome completo `CVR.CVRCamera` gera CS0234. Use `Camera.main` e câmeras do próprio conteúdo.

## Tópicos relacionados [#related]

Consulte [API do CVR](cvr-bindings.md), [API exposta do UnityEngine](unity-surface.md) e [APIs não expostas](not-exposed.md).
