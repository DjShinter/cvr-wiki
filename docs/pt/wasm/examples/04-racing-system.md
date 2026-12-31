---
title: "04: Corrida com contagem de voltas"
description: "Um sistema de corrida para mundos com sequência de checkpoints, contador de voltas, registro da melhor volta, HUD e opção de reiniciar."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "27b7f819629b"
---

Este exemplo implementa uma corrida por voltas em um mundo com dois scripts que trabalham em conjunto. Um `Checkpoint` fica no volume de gatilho de cada checkpoint e informa quando o jogador local passa por ele. Um único `RaceController` verifica a ordem das passagens, conta e cronometra as voltas e atualiza um HUD feito com TextMeshPro. O exemplo mostra como detectar jogadores em um gatilho e como um script chama outro.

## Configuração da cena [#scene-setup]

1. Crie um GameObject chamado `Race` no mundo e adicione o componente `RaceController`.
2. Crie um GameObject filho para cada checkpoint, como `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2`. Em cada um, adicione um `BoxCollider` (ou outro collider) com Is Trigger marcado e ajuste o tamanho para que o jogador passe por dentro dele. Adicione também o componente `Checkpoint`. O collider e o `Checkpoint` precisam estar no mesmo GameObject.
3. Em cada `Checkpoint`, associe o campo `Race Controller` ao objeto `Race` e defina `Index` como `0` para a linha de largada e chegada, depois `1`, `2` e assim por diante, na ordem em que os jogadores cruzam os checkpoints.
4. Adicione um `Canvas` no modo World Space perto da pista, com rótulos `TextMeshProUGUI` para a volta atual, o tempo e a melhor volta, além de uma linha de status opcional. Arraste os rótulos para os campos `Lap Label`, `Time Label`, `Best Label` e `Status Label` do `RaceController`.
5. Preencha `Ordered Checkpoints` arrastando os componentes dos checkpoints na ordem da corrida, começando pela linha de largada e chegada, e defina `Total Laps` (valor padrão `3`).

## Checkpoint [#checkpoint]

Este script é destinado a mundos.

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

Os colliders dos jogadores nunca chegam ao método `OnTriggerEnter(Collider)` do Unity em um script WASM. Quando um jogador entra em um gatilho, o jogo chama `OnPlayerTriggerEnter(Player)` nos scripts daquele GameObject, passando o jogador que entrou. Quando ele sai, o jogo chama `OnPlayerTriggerExit` (consulte as assinaturas em [Eventos](../events.md)). Como o evento chega ao próprio script do checkpoint, basta passar `this.index` ao `RaceController` para identificar qual checkpoint foi cruzado. A passagem de jogadores remotos também dispara o evento, por isso o script descarta todas as passagens que não sejam do jogador local.

`raceController.ReportCheckpoint(index)` é uma chamada comum de C#. Todos os scripts de um mundo são compilados no mesmo módulo, por isso podem manter referências uns aos outros em campos e chamar seus métodos diretamente.

## RaceController [#racecontroller]

Este script é destinado a mundos.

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

Os dois scripts também estão disponíveis para download em [/assets/examples/04_Checkpoint.cs](/assets/examples/04_Checkpoint.cs) e [/assets/examples/04_RaceController.cs](/assets/examples/04_RaceController.cs).

`Update` só atualiza o rótulo do cronômetro quando muda o tempo exibido em centésimos de segundo, o que reduz a quantidade de alterações de texto.

## Máquina de estados [#the-state-machine]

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
| Em corrida | `expectedIndex` é 0 e o jogador cruza o checkpoint 0 | Volta concluída | `bestLapTime` é atualizado se a volta foi mais rápida |
| Volta concluída | `currentLap` é menor que `totalLaps` | Em corrida | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| Volta concluída | `currentLap` é igual a `totalLaps` | Corrida encerrada | `raceFinished = true`, `raceActive = false` |

Quando o jogador cruza um checkpoint fora da sequência, o script exibe uma mensagem de status (`"Missed checkpoint N -- go back!"`) e mantém a volta em andamento. Para aplicar regras mais rígidas, altere `ReportCheckpoint` para reiniciar a volta ou invalidar o tempo daquela volta.

## Execução local da corrida [#why-this-is-client-local]

Cada cliente executa uma cópia dos dois scripts, informa apenas as passagens do próprio jogador e mantém um cronômetro independente, sem sincronização. Essa escolha é deliberada. Só o cliente do jogador sabe com certeza quando ele cruzou um checkpoint, o que dispensa a coordenação de ordem e autoridade entre clientes.

Para montar um placar com todos os jogadores, envie uma mensagem de conclusão da corrida com `Networking.SendMessage` e `SendType.Reliable` na última volta. Reúna as mensagens em cada cliente e exiba os resultados em outro rótulo. A página [Rede](../networking.md) explica como enviar e receber mensagens, e [06: Contador em rede](06-networked-counter.md) apresenta um exemplo simples.

## Tipos de conteúdo compatíveis [#where-it-works]

A corrida foi feita para mundos. Os eventos de gatilho também funcionam em props, mas só é possível alterar os rótulos do HUD que pertencem ao mesmo conteúdo que o script. Alterações em `LocalPlayer.CharacterController`, como na sugestão de contagem regressiva abaixo, afetam apenas o jogador do cliente local.

## Teste do exemplo [#test-it]

Use Build & Test na ferramenta de build do CCK. No jogo, atravesse a linha de largada. O rótulo de volta passa a exibir `Lap 1 / 3` e o cronômetro começa a contar. Cruze os checkpoints na ordem correta e passe pela linha de largada novamente para concluir uma volta. Pule um checkpoint de propósito para ver a mensagem "Missed checkpoint". Se nada reagir, verifique se o collider de cada checkpoint está com Is Trigger marcado e se fica no mesmo GameObject que o respectivo `Checkpoint`. Procure também por exceções no log do jogo ([Logs do jogo](/logs/)).

## Extensões do exemplo [#extending-it]

| Recurso | Como implementar |
| --- | --- |
| Modo fantasma | Durante a melhor volta, registre `LocalPlayer.CharacterController.GetPosition()` a cada `FixedUpdate` em um buffer circular. Na tentativa seguinte, reproduza o movimento com um GameObject fantasma translúcido. |
| Contagem regressiva | Adicione uma fase de contagem regressiva de 3 a 1 seguida do sinal de largada antes de `raceActive` passar a verdadeiro, usando a diferença entre os valores de `Time.time`. `LocalPlayer.CharacterController.SetImmobilized(true)` mantém o jogador imóvel no grid até a largada. |
| Tempos por setor | Registre `Time.time - lapStartTime` em cada checkpoint e mostre a diferença em relação à melhor volta com `+/-`. |
| Botão para reiniciar | Use um botão da interface em espaço do mundo cujo On Click () chame `RaceController.ResetRace()`. |

Para configurar o botão de reinício, a seção sobre [vinculação de um UnityEvent a um método do script](../events.md#calling-your-methods-from-unity-events) explica quais requisitos o método precisa atender.
