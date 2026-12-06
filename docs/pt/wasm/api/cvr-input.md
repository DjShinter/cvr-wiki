---
title: Entrada do CVR
description: "Com CVR.CVRInput, qualquer script pode ler o movimento, a direção do olhar e o estado dos botões do jogador local, e scripts de mundos podem substituir esses valores."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "ad6a08bdee09"
---

`CVR.CVRInput` permite que scripts de mundos, props e avatares leiam os comandos do jogador local. A API informa o movimento, a direção do olhar, a interação, a empunhadura e o estado dos botões, além dos valores do quadro anterior e das diferenças entre quadros. Os métodos `Set*` também permitem substituir a entrada, mas o jogo só aplica os valores definidos na máquina virtual do mundo e apenas se o mundo definir `OnInputReady`.

A cada quadro de entrada, o host copia uma `CVRInputStruct` para a memória do módulo, de modo que o script pode ler os valores diretamente, sem o custo de uma chamada ao host.

## Ciclo de atualização da entrada [#how-it-works]

A cada quadro, o `CVRInputModuleWasm` do jogo reúne os dados do gerenciador de entrada em uma `CVRInputStruct` durante `Update_Interaction` e então dispara `OnInputReady`. Cada `WasmVM` recebe o evento em `CallOnInputReady` e o processa na sequência abaixo.

1. Na inicialização, a máquina virtual chama uma única vez a função `CVR_Input_GetInputPointer()`, exportada pelo módulo, para localizar o estado da entrada na memória.
2. A cada quadro de entrada, se a máquina virtual estiver em funcionamento e tiver comportamentos ativos, o host desloca a estrutura anterior para o slot logo após o da estrutura atual e grava a nova estrutura no slot atual.
3. Se houver comportamentos na máquina virtual que definam `OnInputReady`, o host chama `CVR_WasmBehaviour_OnInputReady` para todos os comportamentos ativos.
4. Depois dessa chamada, o host relê a estrutura apenas na máquina virtual do mundo (`ScriptContext.RunningInWorld`) e a atribui a `CVRInputModuleWasm.Instance.Input`. O módulo grava os valores no gerenciador de entrada, de modo que os comandos definidos pelo script passam a controlar o jogador.

Nas máquinas virtuais de props e avatares, o processo termina no passo 3, de modo que qualquer alteração na entrada fica na memória do módulo e nunca chega ao jogo. A leitura continua disponível e é por ela que scripts de props detectam cliques, pois `UnityEngine.Input` não tem binding nesse contexto e sempre retorna `0` ou `false`.

## Mapeamento dos botões [#which-button-is-which]

| Campo e bit do botão | Modo desktop (mapeamento padrão) | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Botão esquerdo do mouse (ação Interact) | Gatilho do controle direito |
| `GripRight`, `CVRButton.GripRight` | Botão direito do mouse (ação Grab) | Botão da empunhadura do controle direito |
| `InteractLeft`, `GripLeft` | Sem mapeamento no mouse | Gatilho e botão da empunhadura do controle esquerdo |

O mapeamento no modo desktop vem de `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse`, que preenche os campos de interação e empunhadura do gerenciador de entrada a partir das ações `Interact` e `Grab` de `DesktopControls`. Essas ações correspondem a `<Mouse>/leftButton` e `<Mouse>/rightButton`, respectivamente, e toda essa lógica fica em `Assembly-CSharp.dll`. Os valores são `0` ou `1` no modo desktop e analógicos em VR.

`CVRInput` não informa se há um menu aberto ou se o jogador está digitando, e ainda não foi confirmado se o jogo zera os valores de interação e empunhadura enquanto um menu está em foco. Se um prop precisar ignorar cliques destinados ao menu, consulte o [Guia de criação de scripts para props](../prop-scripting.md#read-clicks-on-desktop-and-in-vr).

## Leitura dos valores [#reading]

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

Como os valores correspondem ao quadro de entrada mais recente, já estão atualizados durante `Update` e nos eventos posteriores.

## Particularidades do módulo 0.0.86 [#caveats-in-module-0086]

No módulo WASM 0.0.86 do CCK, os nomes dos métodos auxiliares não refletem o comportamento descrito na tabela.

| Membro | Valor retornado |
| --- | --- |
| `GetButtonDown(b)` | `true` em todo quadro em que o botão estiver pressionado |
| `WasButtonDown(b)` | `true` se o botão estava pressionado no quadro de entrada anterior |
| `WasPressedThisFrame(b)` | `true` se o botão mudou de estado neste quadro, tanto ao pressionar quanto ao soltar |
| `WasReleasedThisFrame(b)` | O mesmo valor que `WasPressedThisFrame(b)` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` e as demais diferenças | O valor do quadro anterior menos o do quadro atual, com o sinal invertido em relação à diferença usual |

Para distinguir o momento em que o jogador pressiona o botão do momento em que o solta, compare o estado do botão no quadro atual com o do quadro anterior.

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

A enumeração `CVRButton` do jogo usa os mesmos valores do exemplo.

## Substituição da entrada (scripts de mundos) [#overriding-world-scripts]

```csharp
CVRInput.SetMovement(new Vector3(0f, 0f, 1f));
CVRInput.SetLook(new Vector2(0.2f, 0f));
CVRInput.SetInteractRight(1f);
CVRInput.SetGripLeft(0f);
CVRInput.SetButton(CVRButton.Jump, true);
CVRInput.SetAllButtons(CVRButton.Sprint | CVRButton.Jump);
```

Os métodos de escrita gravam os valores na estrutura que fica na memória do módulo. Como o host só relê a estrutura depois de disparar o evento, o jogo só aplica os valores se o script for executado na máquina virtual do mundo e pelo menos um comportamento desse mundo definir `OnInputReady`.

Defina os valores em `OnInputReady`, pois o host sobrescreve a estrutura com a entrada mais recente antes de cada disparo. Assim, os valores definidos em `Update` se perdem no quadro de entrada seguinte.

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

O módulo de entrada detecta quando os botões de interação e empunhadura são pressionados ou soltos comparando o estado de cada botão entre quadros. Se o script forçar um botão a ficar pressionado em um quadro e solto no seguinte, o jogo registra que o botão foi pressionado e, em seguida, solto.

## OnInputReady [#oninputready]

Apesar do nome, `void OnInputReady()` é chamado uma vez por quadro de entrada em cada comportamento que o define, em todas as máquinas virtuais. Mantenha o código curto, pois ele é executado durante a atualização da entrada e está sujeito ao mesmo limite de processamento por chamada que os demais eventos (consulte [Limites](../limits.md)).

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

Na memória do módulo, o host mantém uma cópia dessa estrutura para o quadro atual e outra para o quadro anterior, logo em seguida. Em geral, os scripts leem os valores pelas propriedades de `CVRInput`.

## Tópicos relacionados [#related]

A página [Eventos](../events.md) descreve `OnInputReady` e explica como o jogo o dispara. Para alterar a física do movimento em vez de substituir a entrada, use [LocalPlayer.CharacterController](character-controller.md). A página [Bindings disponíveis](bindings-surface.mdx) indica que `UnityEngine.Input` só tem binding para scripts de mundos.
