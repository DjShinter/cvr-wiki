---
title: "04: Corrida com contagem de voltas"
description: "Uma corrida para mundos com sequência de checkpoints, contagem de voltas, registro do melhor tempo de volta, HUD e opção de reiniciar."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "fa615f53d727"
---

Neste exemplo, dois comportamentos controlam uma corrida por voltas em um mundo. No volume de gatilho de cada checkpoint, o componente `Checkpoint` usa o evento de jogo `OnPlayerTriggerEnter` para informar a um único `RaceController` que o jogador local passou por aquele ponto da pista. O controlador verifica a ordem das passagens, acompanha a volta atual, registra o melhor tempo de volta e atualiza o HUD feito com TextMeshPro.

## Configuração da cena (contexto de mundo) [#scene-setup-world-context]

1. Para montar a hierarquia da pista, crie um GameObject raiz chamado `Race` no mundo, adicione o componente `RaceController` e crie um GameObject filho para cada checkpoint da pista, com os nomes `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2` e assim por diante. Em cada GameObject de checkpoint, adicione um collider do tipo `BoxCollider` ou de outra forma primitiva, com `Is Trigger = true`, e ajuste o volume para que o jogador passe por dentro dele. Adicione o componente `Checkpoint` e associe o campo `Race Controller` ao controlador na raiz da pista. Defina `Index` como `0` para a linha de largada e chegada, depois atribua `1`, `2` e os índices seguintes na ordem em que os jogadores cruzam os checkpoints durante uma volta.

2. Para montar o HUD, adicione um `Canvas` no modo World Space à raiz da pista ou a um painel próximo. Crie objetos filhos com o componente `TextMeshProUGUI` para exibir a volta atual, o tempo, a melhor volta e, opcionalmente, uma linha de status. Vincule os componentes aos campos `lapLabel`, `timeLabel`, `bestLabel` e `statusLabel` no `RaceController`. Para preencher `orderedCheckpoints`, arraste os componentes dos checkpoints na ordem da corrida, começando pela linha de largada e chegada. Defina o número de voltas em `totalLaps`, cujo valor padrão é `3`.

3. Na raiz do mundo, adicione um `CCKWasmProjectDescriptor`.

## Checkpoint [#checkpoint]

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

Em comportamentos WASM, o Unity não entrega colliders de jogadores ao método `OnTriggerEnter(Collider)`. Quando um collider com a tag `LocalPlayer` ou `NetworkPlayer` entra no gatilho, `WasmRuntimeBehaviour` ignora o evento do Unity e dispara o evento de jogo `OnPlayerTriggerEnter(Player)` diretamente no comportamento associado ao gatilho. A assinatura consta em [Eventos](../events.md). Como cada checkpoint recebe o evento no próprio comportamento, basta passar `this.index` ao `RaceController` para identificar o ponto da pista que foi cruzado. O script descarta passagens de outros jogadores.

## RaceController [#racecontroller]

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

Para reduzir o número de alterações de texto no TextMeshPro, `Update` só atualiza o rótulo do cronômetro quando muda o tempo exibido em centésimos de segundo.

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
| Em corrida | `expectedIndex` é 0 e o jogador cruza o checkpoint 0 | Volta concluída | `bestLapTime` é atualizado se esta volta foi mais rápida |
| Volta concluída | `currentLap` é menor que `totalLaps` | Em corrida | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| Volta concluída | `currentLap` é igual a `totalLaps` | Corrida encerrada | `raceFinished = true`, `raceActive = false` |

Quando o jogador cruza um checkpoint fora da sequência, o script exibe a mensagem de status `"Missed checkpoint N -- go back!"` e mantém a volta em andamento. Para aplicar uma regra mais rígida, altere `ReportCheckpoint` para reiniciar a volta ou invalidar o tempo daquela volta.

## Modelo de permissões [#permission-model]

O host dispara `OnPlayerTriggerEnter` diretamente no comportamento associado ao gatilho, sem verificação de acesso, e `LocalPlayer.PlayerObject` também dispensa essa verificação. Para alterar o texto do TextMeshPro, o rótulo precisa pertencer ao mesmo conteúdo que o script (escopo `Self`), como ocorre com os rótulos no próprio mundo.

## Execução local da corrida [#why-this-is-client-local]

Neste exemplo, `ReportCheckpoint` só é chamado para o jogador local, e cada cliente mantém o cronômetro da corrida sem sincronização. Essa escolha deixa a identificação de cada passagem sob a autoridade do cliente do jogador que cruzou o checkpoint, o que dispensa a coordenação da ordem das passagens ou da autoridade entre clientes.

Para montar um placar com vários jogadores, envie uma mensagem `Reliable` com `WasmScripting.Networking.SendMessage` ao fim da última volta para sinalizar que o jogador concluiu a corrida. Reúna as mensagens em cada cliente e exiba os resultados em outro rótulo. A página [Rede](../networking.md) explica como enviar e receber mensagens.

## Extensões do exemplo [#extending-it]

| Recurso | Como implementar |
| --- | --- |
| Modo fantasma | Durante a melhor volta, registre `LocalPlayer.CharacterController.GetPosition()` a cada `FixedUpdate` em um buffer circular. Na tentativa seguinte, reproduza o movimento com um GameObject fantasma translúcido. |
| Contagem regressiva | Antes de `raceActive` passar a verdadeiro, adicione uma fase de contagem regressiva de 3 a 1 seguida do sinal de largada. Use a diferença entre os valores de `Time.time`. `LocalPlayer.CharacterController.SetImmobilized(true)` mantém o jogador parado no grid até a largada. |
| Tempos por setor | Registre `Time.time - lapStartTime` em cada checkpoint e mostre a diferença em relação à melhor volta com `+/-`. |
| Botão para reiniciar | Use um botão da interface em espaço do mundo cujo `OnClick ()` chame `RaceController.ResetRace()`. |

Para configurar o botão de reinício, consulte o que o CCK faz com a entrada `OnClick ()` durante a build na seção [Eventos de script acionados por UnityEvent na interface](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings).
