---
title: Entrada do CVR
description: "CVR.CVRInput lê o movimento, a direção do olhar e o estado dos botões do jogador local em qualquer script e permite que um script de mundo substitua esses valores."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "ad6a08bdee09"
---

Com `CVR.CVRInput`, seu script lê o que o jogador local faz com os controles. Você pode consultar o movimento, a direção do olhar, a interação, a empunhadura e o estado dos botões, além dos valores do quadro anterior e das diferenças entre quadros. A leitura funciona em mundos, props e avatares. Um script de mundo também pode substituir a entrada com os métodos `Set*`. Para que os valores cheguem ao jogo, o script precisa rodar na máquina virtual do mundo, e o mundo precisa definir `OnInputReady`.

A leitura dispensa chamadas a funções do host. A cada quadro de entrada, o host copia uma `CVRInputStruct` para a memória do seu módulo, de onde o script lê os valores diretamente.

## Como funciona

A cada quadro, o `CVRInputModuleWasm` do jogo monta uma `CVRInputStruct` com os dados do gerenciador de entrada durante `Update_Interaction`. Em seguida, dispara `OnInputReady`. Cada `WasmVM` trata o evento em `CallOnInputReady` seguindo estes passos.

1. Na inicialização, a máquina virtual chama uma vez a função exportada pelo módulo `CVR_Input_GetInputPointer()` para saber onde ele guarda o estado da entrada.
2. A cada quadro de entrada, se a máquina virtual estiver funcionando e tiver comportamentos ativos, o host move a estrutura anterior para o slot do quadro anterior, logo depois da estrutura atual, e grava a nova estrutura.
3. Se a máquina virtual tiver comportamentos que definem `OnInputReady`, o host chama `CVR_WasmBehaviour_OnInputReady` para todos os comportamentos ativos.
4. Após a chamada, o host relê a estrutura apenas na máquina virtual do mundo (`ScriptContext.RunningInWorld`) e a atribui a `CVRInputModuleWasm.Instance.Input`. O módulo grava esses valores no gerenciador de entrada, de modo que os valores que você definiu passam a controlar o jogador.

As máquinas virtuais de props e avatares executam só os passos 1 a 3. Tudo o que elas gravam fica na memória do próprio módulo. A leitura continua funcionando e é assim que você lê cliques em um script de prop, pois `UnityEngine.Input` fica sem binding nesse contexto e sempre retorna `0` ou `false`.

## Qual botão corresponde a cada campo

| Campo e bit do botão | Modo desktop (mapeamento padrão) | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Botão esquerdo do mouse (ação Interact) | Gatilho do controle direito |
| `GripRight`, `CVRButton.GripRight` | Botão direito do mouse (ação Grab) | Botão da empunhadura do controle direito |
| `InteractLeft`, `GripLeft` | Sem mapeamento no mouse | Gatilho e botão da empunhadura do controle esquerdo |

No modo desktop, `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse` preenche os campos de interação e empunhadura do gerenciador de entrada com as ações `Interact` e `Grab` de `DesktopControls` (mapeadas para `<Mouse>/leftButton` e `<Mouse>/rightButton`). Tudo isso fica em `Assembly-CSharp.dll`. No modo desktop, os valores são `0` ou `1`. Em VR, os valores são analógicos.

`CVRInput` não informa se um menu está aberto ou se o jogador está digitando. Ainda não se sabe se o jogo zera os valores de interação e empunhadura quando um menu está em foco. Se seu prop precisar ignorar cliques destinados a um menu, consulte o [Guia de scripts para props](../prop-scripting.md#read-clicks-on-desktop-and-in-vr).

## Leitura

```csharp
// Buttons
// WasPressedThisFrame and WasReleasedThisFrame both fire on any change, see Caveats
bool jumpPressed = CVRInput.GetButtonDown(CVRButton.Jump) && !CVRInput.WasButtonDown(CVRButton.Jump);
bool sprinting = CVRInput.GetButtonDown(CVRButton.Sprint);     // held now
bool wasSprinting = CVRInput.WasButtonDown(CVRButton.Sprint);  // held last frame

// Analog
Vector3 move  = CVRInput.Movement;
Vector2 look  = CVRInput.Look;
float trigger = CVRInput.InteractRight;   // 0..1
float grip    = CVRInput.GripLeft;        // 0..1

// Previous frame and delta
Vector3 lastMove  = CVRInput.LastMovement;
Vector3 moveDelta = CVRInput.MovementDelta;
```

| Quadro atual | Quadro anterior | Diferença |
| --- | --- | --- |
| `Movement` (`Vector3`) | `LastMovement` | `MovementDelta` |
| `Look` (`Vector2`) | `LastLook` | `LookDelta` |
| `InteractRight` / `InteractLeft` (`float`) | `LastInteractRight` / `LastInteractLeft` | `InteractRightDelta` / `InteractLeftDelta` |
| `GripRight` / `GripLeft` (`float`) | `LastGripRight` / `LastGripLeft` | `GripRightDelta` / `GripLeftDelta` |

Os valores vêm do quadro de entrada mais recente e já estão atualizados em `Update` e nos eventos posteriores.

## Particularidades do módulo 0.0.86

No módulo WASM 0.0.86 do CCK, os métodos auxiliares têm um comportamento que pode surpreender pelo nome.

| Membro | Valor retornado |
| --- | --- |
| `GetButtonDown(b)` | `true` em todo quadro em que o botão estiver pressionado |
| `WasButtonDown(b)` | `true` se o botão estava pressionado no quadro de entrada anterior |
| `WasPressedThisFrame(b)` | `true` se o botão mudou de estado neste quadro, tanto ao pressionar quanto ao soltar |
| `WasReleasedThisFrame(b)` | O mesmo valor que `WasPressedThisFrame(b)` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` e as demais diferenças | O valor do quadro anterior menos o do quadro atual, com o sinal invertido em relação à diferença usual |

Para detectar quando o jogador pressiona ou solta um botão, compare o estado do botão nos dois quadros.

```csharp
bool held     = CVRInput.GetButtonDown(CVRButton.InteractRight);
bool pressed  = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool released = !held && CVRInput.WasButtonDown(CVRButton.InteractRight);
```

## Botões

```csharp
[Flags]
public enum CVRButton : ulong
{
    Jump          = 1ul << 0,
    Sprint        = 1ul << 1,
    InteractRight = 1ul << 2,
    InteractLeft  = 1ul << 3,
    GripRight     = 1ul << 4,
    GripLeft      = 1ul << 5,
}
```

O `CVRButton` do jogo usa os mesmos valores.

## Substituição da entrada (scripts de mundos)

```csharp
CVRInput.SetMovement(new Vector3(0f, 0f, 1f));
CVRInput.SetLook(new Vector2(0.2f, 0f));
CVRInput.SetInteractRight(1f);
CVRInput.SetGripLeft(0f);
CVRInput.SetButton(CVRButton.Jump, true);
CVRInput.SetAllButtons(CVRButton.Sprint | CVRButton.Jump);
```

Os métodos de escrita gravam na estrutura que fica na memória do módulo. Para o jogo aplicar os valores, o script precisa rodar na máquina virtual do mundo, e pelo menos um comportamento do mundo precisa definir `OnInputReady`. O host só relê a estrutura depois de disparar esse evento.

Defina os valores dentro de `OnInputReady`. Antes de disparar o evento, o host sobrescreve a estrutura com os dados de entrada mais recentes. Assim, qualquer valor que você tenha definido em `Update` se perde no próximo quadro de entrada.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class AutoWalk : WasmBehaviour
{
    public bool active;

    void OnInputReady()
    {
        if (!active) return;
        CVRInput.SetMovement(Vector3.forward);
        CVRInput.SetButton(CVRButton.Jump, false);   // block jumping
    }
}
```

O módulo de entrada determina quando os botões de interação e empunhadura são pressionados ou soltos pelas mudanças de estado. Se você forçar um botão a ficar pressionado por um quadro e solto no próximo, o jogo registra as duas ações.

## OnInputReady

`void OnInputReady()` roda uma vez por quadro de entrada em cada comportamento que o define, em todas as máquinas virtuais. Mantenha o código curto, pois ele roda durante a atualização da entrada e está sujeito ao mesmo limite de processamento por chamada dos outros eventos (veja [Limites](../limits.md)).

## CVRInputStruct

```csharp
public struct CVRInputStruct
{
    public CVRButton Buttons;
    public Vector3   Move;
    public Vector2   Look;
    public float     InteractRightValue;
    public float     InteractLeftValue;
    public float     GripRightValue;
    public float     GripLeftValue;
}
```

O host copia essa estrutura para a memória do módulo, com a cópia do quadro anterior logo depois dela. Em geral, você lê os valores pelas propriedades de `CVRInput`.

## Veja também

[Eventos](../events.md) explica quando `OnInputReady` é disparado. Para mudar a física do movimento, use [LocalPlayer.CharacterController](character-controller.md). [Bindings disponíveis](bindings-surface.mdx) mostra que o binding de `UnityEngine.Input` é exclusivo de mundos.
