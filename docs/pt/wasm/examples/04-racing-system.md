---
title: "04: Sistema de corrida com voltas"
description: "Um sistema de corrida para mundos com checkpoints em ordem, contador de voltas, registro da melhor volta, HUD e opção de reiniciar."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "fa615f53d727"
---

Este exemplo monta uma corrida de voltas em um mundo com dois comportamentos. Um `Checkpoint` fica no volume de gatilho de cada checkpoint e usa o evento de jogo `OnPlayerTriggerEnter` para avisar um único `RaceController` quando o jogador local passa por ali. O controlador confere a ordem, acompanha a volta atual e o melhor tempo de volta e atualiza um HUD feito com TextMeshPro.

## Configuração da cena (contexto de mundo)

1. Monte a hierarquia da pista. Crie um GameObject raiz chamado `Race` no mundo e adicione `RaceController` a ele. Crie os GameObjects filhos `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2`, ... um para cada checkpoint da pista. Em cada GameObject de checkpoint, adicione um `BoxCollider` (ou outro collider primitivo) com `Is Trigger = true` e ajuste o tamanho para que o jogador passe por dentro dele. Adicione também o componente `Checkpoint`. Em cada um, aponte `Race Controller` para a raiz. Defina `Index` como `0` para a linha de largada e chegada e use `1`, `2`, ... na ordem em que os jogadores passam pelos checkpoints durante uma volta.

2. Adicione o HUD. Coloque um `Canvas` em modo World Space na raiz da pista ou em um painel perto dela. Crie filhos `TextMeshProUGUI` para mostrar a volta, o tempo e a melhor volta, além de uma linha opcional de status. Vincule-os a `lapLabel`, `timeLabel`, `bestLabel` e `statusLabel` no `RaceController`. Preencha `orderedCheckpoints` arrastando os componentes na ordem da corrida, com a linha de largada e chegada na primeira posição. Defina `totalLaps` (o padrão é `3`).

3. Adicione um `CCKWasmProjectDescriptor` à raiz do mundo.

## Checkpoint

```csharp
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Checkpoint : WasmBehaviour
{
    public RaceController raceController;
    public int index;

    // Game event: fires on this behaviour when a player enters this trigger.
    // Player colliders never reach Unity's OnTriggerEnter(Collider).
    public void OnPlayerTriggerEnter(Player player)
    {
        if (raceController == null || player == null) return;
        Player me = LocalPlayer.PlayerObject;
        if (me == null || player != me) return;
        raceController.ReportCheckpoint(index);
    }
}
```

Em um comportamento WASM, colliders de jogadores nunca chegam ao `OnTriggerEnter(Collider)` do Unity. Quando um collider com a tag `LocalPlayer` ou `NetworkPlayer` entra no gatilho, `WasmRuntimeBehaviour` pula o evento do Unity e dispara `OnPlayerTriggerEnter(Player)` naquele comportamento específico (veja a assinatura em [Eventos](../events.md)). Como cada comportamento recebe o evento separadamente, `this.index` basta para informar ao `RaceController` qual checkpoint foi cruzado. O script só considera as passagens do jogador local.

## RaceController

```csharp
using UnityEngine;
using TMPro;
using WasmScripting;

public partial class RaceController : WasmBehaviour
{
    public Checkpoint[] orderedCheckpoints;
    public int totalLaps = 3;

    public TextMeshProUGUI lapLabel;
    public TextMeshProUGUI timeLabel;
    public TextMeshProUGUI bestLabel;
    public TextMeshProUGUI statusLabel;

    [WasmSerialized] private int currentLap;
    [WasmSerialized] private int expectedIndex;
    [WasmSerialized] private float lapStartTime;
    [WasmSerialized] private float bestLapTime = float.MaxValue;
    [WasmSerialized] private bool raceActive;
    [WasmSerialized] private bool raceFinished;

    [WasmSerialized] private int lastRenderedHundredthsSecond;

    void Start()
    {
        ResetState();
        RefreshHud();
    }

    void Update()
    {
        if (!raceActive || raceFinished || timeLabel == null) return;

        float t = Time.time - lapStartTime;
        int hundredths = (int)(t * 100f);
        if (hundredths == lastRenderedHundredthsSecond) return;
        lastRenderedHundredthsSecond = hundredths;

        timeLabel.text = FormatTime(t);
    }

    [ExternallyVisible]
    public void ReportCheckpoint(int checkpointIndex)
    {
        if (raceFinished) return;
        if (orderedCheckpoints == null || orderedCheckpoints.Length == 0) return;

        bool atStartLine = (checkpointIndex == 0);

        if (!raceActive)
        {
            if (atStartLine)
            {
                StartRace();
                RefreshHud();
            }
            return;
        }

        if (checkpointIndex == expectedIndex)
        {
            if (atStartLine)
            {
                CompleteLap();
            }
            else
            {
                AdvanceExpectedIndex();
            }
            RefreshHud();
            return;
        }

        SetStatus($"Missed checkpoint {expectedIndex} -- go back!");
    }

    private void StartRace()
    {
        currentLap = 1;
        expectedIndex = 1;
        lapStartTime = Time.time;
        raceActive = true;
        raceFinished = false;
        lastRenderedHundredthsSecond = 0;
        SetStatus($"GO! Lap 1 of {totalLaps}");
    }

    private void CompleteLap()
    {
        float lapTime = Time.time - lapStartTime;
        if (lapTime < bestLapTime) bestLapTime = lapTime;

        if (currentLap >= totalLaps)
        {
            raceActive = false;
            raceFinished = true;
            if (timeLabel != null) timeLabel.text = FormatTime(lapTime);
            SetStatus($"Finished! Best lap: {FormatTime(bestLapTime)}");
            return;
        }

        currentLap++;
        expectedIndex = 1;
        lapStartTime = Time.time;
        lastRenderedHundredthsSecond = 0;
        SetStatus($"Lap {currentLap} of {totalLaps}");
    }

    private void AdvanceExpectedIndex()
    {
        expectedIndex++;
        if (expectedIndex >= orderedCheckpoints.Length) expectedIndex = 0;
    }

    [ExternallyVisible]
    public void ResetRace()
    {
        ResetState();
        RefreshHud();
        SetStatus("Cross the start line to begin.");
    }

    private void ResetState()
    {
        currentLap = 0;
        expectedIndex = 0;
        lapStartTime = 0f;
        bestLapTime = float.MaxValue;
        raceActive = false;
        raceFinished = false;
        lastRenderedHundredthsSecond = 0;
    }

    private void RefreshHud()
    {
        if (lapLabel != null)
        {
            lapLabel.text = raceActive
                ? $"Lap {currentLap} / {totalLaps}"
                : (raceFinished ? "Finished" : "Ready");
        }
        if (bestLabel != null)
        {
            bestLabel.text = bestLapTime < float.MaxValue
                ? $"Best: {FormatTime(bestLapTime)}"
                : "Best: --:--.---";
        }
    }

    private void SetStatus(string text)
    {
        if (statusLabel != null) statusLabel.text = text;
    }

    private static string FormatTime(float t)
    {
        if (t < 0f) t = 0f;
        int minutes = (int)(t / 60f);
        float secondsAndMs = t - (minutes * 60f);
        int seconds = (int)secondsAndMs;
        int millis = (int)((secondsAndMs - seconds) * 1000f);
        return $"{minutes:D2}:{seconds:D2}.{millis:D3}";
    }
}
```

`Update` só reescreve o rótulo de tempo quando os centésimos exibidos mudam. Isso reduz as escritas de texto no TextMeshPro.

## Máquina de estados

```mermaid
stateDiagram-v2
  direction LR
  Idle --> Racing: checkpoint 0
  Racing --> Racing: next checkpoint
  Racing --> LapDone: checkpoint 0 again
  LapDone --> Racing: laps left
  LapDone --> Finished: last lap
```

| Estado atual | Gatilho | Próximo estado | O que muda |
| --- | --- | --- | --- |
| Em espera (`raceActive` e `raceFinished` falsos) | O jogador cruza o checkpoint 0 | Em corrida | `raceActive = true`, `currentLap = 1`, `expectedIndex = 1`, `lapStartTime = now` |
| Em corrida | O jogador cruza o checkpoint esperado (de 1 a N-1) | Em corrida | `expectedIndex` avança |
| Em corrida | `expectedIndex` é 0 e o jogador cruza o checkpoint 0 | Volta concluída | `bestLapTime` é atualizado se esta volta foi mais rápida |
| Volta concluída | `currentLap` é menor que `totalLaps` | Em corrida | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| Volta concluída | `currentLap` é igual a `totalLaps` | Corrida encerrada | `raceFinished = true`, `raceActive = false` |

Passar por um checkpoint fora de ordem mostra a mensagem de status `"Missed checkpoint N -- go back!"` e mantém a volta em andamento. Se você quiser regras mais rígidas, altere `ReportCheckpoint` para reiniciar a volta ou invalidar o tempo.

## Modelo de permissões

O host dispara `OnPlayerTriggerEnter` diretamente no comportamento do gatilho, sem verificação de acesso. `LocalPlayer.PlayerObject` também dispensa essa verificação. Para alterar o texto do TextMeshPro, o rótulo precisa estar no seu próprio conteúdo (escopo `Self`). Os rótulos do próprio mundo atendem a esse requisito.

## Por que a corrida roda localmente em cada cliente

`ReportCheckpoint` só é chamado para o jogador local, e cada cliente mantém seu próprio cronômetro, sem sincronização. É uma escolha do exemplo. O próprio cliente do jogador decide se ele passou pelo checkpoint, então você não precisa resolver problemas de ordem ou de autoridade entre clientes.

Se você quiser um placar para vários jogadores, envie uma mensagem `Reliable` avisando que o jogador terminou a corrida. Use `WasmScripting.Networking.SendMessage` na última volta, reúna as mensagens em cada cliente e mostre os resultados em outro rótulo. Veja como enviar e receber mensagens em [Rede](../networking.md).

## Como ampliar o exemplo

| Recurso | Como implementar |
| --- | --- |
| Modo fantasma | Durante a melhor volta, registre `LocalPlayer.CharacterController.GetPosition()` a cada `FixedUpdate` em um buffer circular. Na tentativa seguinte, reproduza o movimento com um GameObject fantasma translúcido. |
| Contagem regressiva | Antes de `raceActive` passar a verdadeiro, adicione uma fase de contagem regressiva de 3 a 1 seguida do sinal de largada. Use a diferença entre os valores de `Time.time`. `LocalPlayer.CharacterController.SetImmobilized(true)` mantém o jogador parado no grid até a largada. |
| Tempos por setor | Registre `Time.time - lapStartTime` em cada checkpoint e mostre a diferença em relação à melhor volta com `+/-`. |
| Botão para reiniciar | Use um botão da interface em espaço do mundo cujo `OnClick ()` chame `RaceController.ResetRace()`. |

Para configurar o botão de reiniciar, veja o que acontece com a entrada `OnClick ()` durante a build em [Como vincular um UnityEvent a um método de script](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings).
