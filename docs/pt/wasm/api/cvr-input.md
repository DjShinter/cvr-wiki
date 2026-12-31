---
title: Entrada do CVR
description: "CVR.CVRInput lê movimento, olhar e estado dos botões do jogador local em scripts de mundos, props e avatares e permite substituí-los em scripts de mundos."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "88d2cd075136"
---

Com `CVR.CVRInput`, o script pode ler os comandos do jogador local: movimento, direção do olhar, interação, empunhadura, salto e corrida, além dos valores do quadro de entrada anterior. A leitura funciona em scripts de mundos, props e avatares e não tem custo adicional, pois o jogo fornece os valores ao script uma vez por quadro de entrada. Scripts de mundos também podem substituir a entrada.

## Jogador a que a entrada corresponde [#whose-input-you-read]

`CVRInput` sempre informa os comandos do jogador que está usando o computador local. Um script de prop ou avatar é executado em cada cliente que tem o prop ou avatar carregado e permite a execução dos scripts. Cada cópia lê os controles do jogador local, independentemente de quem colocou o prop na cena ou usa o avatar. Antes de agir sobre a entrada, determine qual cópia deve reagir.

| Script em | Reagir apenas para | Verificação |
| --- | --- | --- |
| Um prop | Quem colocou o prop na cena | `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` |
| Um avatar | Quem usa o avatar | `CVR.Avatar.GetCurrentAvatar().GetWearer() == LocalPlayer.PlayerObject` |
| Um mundo | Cada jogador, no respectivo cliente | Nenhuma verificação necessária |

O script de prop a seguir conta os acionamentos do gatilho apenas para o jogador que colocou o prop na cena.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class ClickCounter : WasmBehaviour
{
    public int presses;

    void Update()
    {
        // Every client runs this prop script and reads its own player's input.
        // Count only the spawner's clicks.
        if (WasmUtils.GetOwnerContext() != CVRScriptOwnerContext.Self) return;

        bool held = CVRInput.GetButtonDown(CVRButton.InteractRight);
        bool pressed = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
        if (pressed) presses++;
    }
}
```

## Mapeamento dos botões [#which-button-is-which]

| Campo e botão | Modo desktop | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Botão esquerdo do mouse (Interact) | Gatilho do controle direito |
| `GripRight`, `CVRButton.GripRight` | Botão direito do mouse (Grab) | Botão da empunhadura do controle direito |
| `InteractLeft`, `GripLeft` | Sem mapeamento no mouse | Gatilho e botão da empunhadura do controle esquerdo |
| `CVRButton.Jump` | Espaço | Comando de salto do controle |
| `CVRButton.Sprint` | Shift | Comando de corrida do controle |
| `Movement` | Teclas de movimento | Analógico de movimento |
| `Look` | Movimento do mouse | Analógico de rotação |

No modo desktop, os valores de interação e empunhadura são `0` ou `1`. Em VR, são analógicos e variam de 0 a 1. A coluna do modo desktop mostra o mapeamento fixo do teclado e do mouse, que não pode ser alterado na build atual do jogo. Quando o jogador define Keyboard Sprint Mode como Always, a ação Sprint fica sempre ativa, de modo que `CVRButton.Sprint` pode indicar que o botão está pressionado mesmo sem pressionar Shift. `CVRInput` não informa se há um menu aberto ou se o jogador está digitando. O [Guia de criação de scripts para props](../prop-scripting.md) mostra como fazer um prop ignorar cliques destinados a um menu.

## Leitura dos valores [#reading]

Os valores correspondem ao quadro de entrada mais recente, portanto já estão atualizados durante `Update` e nos eventos posteriores.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class InputRead : WasmBehaviour
{
    void Update()
    {
        // Buttons (see the caveats below before you use the other helpers)
        bool sprinting    = CVRInput.GetButtonDown(CVRButton.Sprint);    // held now
        bool wasSprinting = CVRInput.WasButtonDown(CVRButton.Sprint);    // held last input frame
        bool jumpPressed  = CVRInput.GetButtonDown(CVRButton.Jump) && !CVRInput.WasButtonDown(CVRButton.Jump);

        // Analog values
        Vector3 move  = CVRInput.Movement;
        Vector2 look  = CVRInput.Look;
        float trigger = CVRInput.InteractRight;   // 0..1
        float grip    = CVRInput.GripLeft;        // 0..1

        // Previous input frame
        Vector3 lastMove = CVRInput.LastMovement;
    }
}
```

| Quadro atual | Quadro de entrada anterior | Diferença |
| --- | --- | --- |
| `Vector3 Movement` | `LastMovement` | `MovementDelta` |
| `Vector2 Look` | `LastLook` | `LookDelta` |
| `float InteractRight`, `float InteractLeft` | `LastInteractRight`, `LastInteractLeft` | `InteractRightDelta`, `InteractLeftDelta` |
| `float GripRight`, `float GripLeft` | `LastGripRight`, `LastGripLeft` | `GripRightDelta`, `GripLeftDelta` |

## Particularidades do módulo 0.0.86 [#caveats-in-module-0086]

No módulo WASM 0.0.86 do CCK, os métodos auxiliares de botões e as diferenças entre quadros têm comportamentos que os nomes não sugerem.

| Membro | Valor retornado na prática |
| --- | --- |
| `bool GetButtonDown(CVRButton button)` | `true` durante todo o tempo em que o botão estiver pressionado |
| `bool WasButtonDown(CVRButton button)` | `true` se o botão estava pressionado no quadro de entrada anterior |
| `bool WasPressedThisFrame(CVRButton button)` | `true` se o botão mudou de estado neste quadro, tanto ao pressionar quanto ao soltar |
| `bool WasReleasedThisFrame(CVRButton button)` | O mesmo valor que `WasPressedThisFrame` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` e as demais diferenças | O valor anterior menos o atual, com o sinal invertido em relação à diferença usual |

Para detectar quando o jogador pressiona ou solta um botão, compare os dois estados.

```csharp
bool held     = CVRInput.GetButtonDown(CVRButton.InteractRight);
bool pressed  = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool released = !held && CVRInput.WasButtonDown(CVRButton.InteractRight);
```

## Botões [#buttons]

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

## Substituição da entrada (scripts de mundos) [#overriding-world-scripts]

```csharp
public static void SetButton(CVRButton button, bool state);
public static void SetAllButtons(CVRButton buttons);
public static void SetMovement(Vector3 movement);
public static void SetLook(Vector2 look);
public static void SetInteractRight(float interact);
public static void SetInteractLeft(float interact);
public static void SetGripRight(float grip);
public static void SetGripLeft(float grip);
```

Os valores definidos substituem os comandos reais do jogador naquele quadro de entrada, incluindo movimento, direção do olhar, salto, corrida, interação e empunhadura. Há três condições. O script precisa pertencer a um mundo, pelo menos um comportamento do mundo precisa definir `OnInputReady` e os valores precisam ser definidos dentro de `OnInputReady`, pois o jogo atualiza os valores de entrada antes de cada chamada e só lê as alterações logo após a chamada. Em props e avatares, os métodos de escrita compilam, mas alteram apenas a cópia dos valores do próprio script. O jogo nunca recebe essas alterações.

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

O jogo interpreta as mudanças de estado dos botões de interação e empunhadura como ações de pressionar e soltar. Portanto, ativar um botão em um quadro e desativá-lo no seguinte produz um clique.

## OnInputReady [#oninputready]

`void OnInputReady()` é executado uma vez por quadro de entrada em cada comportamento habilitado que define o evento, em todos os scripts de mundos, props e avatares do cliente. Apesar do nome, o evento não é exclusivo da inicialização. A execução ocorre durante a atualização da entrada do jogo, com o mesmo limite de tempo dos demais eventos (consulte [Limites](../limits.md)). Mantenha o código desse evento curto.

## CVRInputStruct [#cvrinputstruct]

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

Essa estrutura representa um quadro de entrada. Normalmente, basta ler as propriedades de `CVRInput`.

## Tópicos relacionados [#related]

A página [Eventos](../events.md) descreve `OnInputReady` junto aos demais eventos. Para alterar a física do movimento em vez da entrada, use [LocalPlayer.CharacterController](character-controller.md). `UnityEngine.Input` funciona apenas em scripts de mundos, conforme a página [API exposta do UnityEngine](unity-surface.md#input).
