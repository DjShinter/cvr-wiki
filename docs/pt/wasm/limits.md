---
title: Limites
description: Limites de tempo, memória, armazenamento e largura de banda dos scripts WASM no CVR, efeitos de ultrapassá-los, chamadas ao Unity que o jogo restringe ou recusa e formas de respeitar esses limites.
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "1eb92271faed"
---

Todo script está sujeito a alguns limites de execução. Há uma cota de tempo para as chamadas ao código, proteções para as chamadas mais arriscadas ao Unity, uma cota de armazenamento por mundo e uma cota de rede por conteúdo. Esta página reúne os valores, os efeitos de ultrapassá-los e as formas de respeitá-los.

## Limite de processamento [#compute-budget]

Cada cópia carregada do conteúdo (o mundo, cada prop colocado na cena, cada avatar) tem uma cota de tempo compartilhada por todos os seus comportamentos. Toda chamada aos scripts consome parte dessa cota, seja um `Update`, um callback de física, um evento de jogador ou o recebimento de uma mensagem. A medição considera o tempo decorrido entre a entrada no código e o retorno da chamada, incluindo o tempo gasto nas chamadas ao Unity e ao CVR.

| Configuração | Mundo | Prop ou avatar |
| --- | --- | --- |
| Capacidade total da cota | 10000 ms | 500 ms |
| Taxa de reposição | 200 ms por segundo | 50 ms por segundo |
| Tempo mínimo concedido por chamada | 10 ms | 2 ms |
| Tempo máximo concedido por chamada | 200 ms | 50 ms |

Antes de cada chamada, o saldo da cota é recomposto de acordo com o tempo decorrido desde a chamada anterior, até atingir a capacidade total. A chamada pode então executar pelo tempo disponível no saldo, respeitando sempre o mínimo e o máximo por chamada. Ao final, o tempo consumido é descontado da cota. Na prática, um script de mundo pode usar cerca de 200 ms de processamento por segundo de tempo real (20 %), e um script de prop ou avatar, cerca de 50 ms (5 %). Se o consumo superar essa taxa, o saldo se esgota e as chamadas seguintes recebem apenas o tempo mínimo.

O primeiro quadro é a exceção. Até a execução do primeiro quadro de física do conteúdo, uma chamada pode consumir todo o saldo da cota, sem limite adicional. Assim, a criação dos comportamentos, a restauração dos valores dos campos e a primeira série de eventos podem levar até 10 s em um mundo ou 0,5 s em um prop ou avatar.

### Efeitos de ultrapassar o limite de uma chamada [#what-a-call-that-runs-over-does]

O jogo interrompe a chamada no ponto em que está e registra uma `TrapException` no log. O efeito depende do momento da interrupção.

| Quando | O que acontece |
| --- | --- |
| Durante a criação dos comportamentos e a restauração dos valores salvos dos campos | O log mostra `WasmVM threw a trap exception:` com a causa. O jogo marca os scripts do conteúdo como encerrados por falha e nenhum comportamento desse conteúdo recebe novos eventos. |
| Em qualquer evento posterior | O log mostra uma `TrapException`. O jogo continua fazendo chamadas ao conteúdo, mas um módulo interrompido no meio da execução do código não se recupera. Cada chamada posterior a esse conteúdo falha de imediato com outra `TrapException`, de modo que nenhum dos scripts volta a executar até o conteúdo ser carregado novamente. Qualquer atualização em andamento fica incompleta. |

Uma exceção não tratada no código tem outro efeito. O jogo captura a exceção no fim do evento, registra-a no log e continua a execução (veja [Erros de compilação e depuração](errors-and-debugging.md#exceptions-in-your-script)). Para interromper deliberadamente os scripts do conteúdo, chame `CVRUtils.CrashVM()` do namespace `CVR`. O log mostra `Purposely crashing the WasmVM.` e nenhum comportamento desse conteúdo recebe novos eventos. `CVRUtils` existe apenas na build WASM e não faz parte da cópia da API do CCK usada pelo Unity para compilar os scripts. Por isso, mantenha a chamada dentro de `#if CVR_SCRIPTING_ENVIRONMENT`:

```csharp
using CVR;
using WasmScripting;

public partial class CrashOnPurpose : WasmBehaviour
{
    [ExternallyVisible]
    public void StopScripts()
    {
#if CVR_SCRIPTING_ENVIRONMENT
        CVRUtils.CrashVM(); // exists only in the WASM build, not in the CCK copy Unity compiles
#endif
    }
}
```

### Frequência da física [#physics-rate]

`FixedUpdate` não executa à frequência habitual do Unity, de 50 passos por segundo. O jogo define `Time.fixedDeltaTime` com base na taxa de atualização do headset em VR e no limite da taxa de quadros no desktop (144 quando não há limite), entre 30 e 144 passos por segundo, e reduz a frequência em etapas quando os quadros demoram mais. A frequência varia entre jogadores e pode mudar durante a execução do jogo. Por isso, consulte `Time.fixedDeltaTime` em vez de pressupor um valor.

## Threads e memória [#threads-and-memory]

Os scripts executam em uma única thread. Não há threads de trabalho, e o código `async` continua na mesma thread, de modo que `await` não permite processamento em paralelo.

O jogo não impõe um limite próprio de memória por script. A memória que o script aloca não é devolvida enquanto o conteúdo estiver carregado, mesmo depois que o coletor de lixo a libera dentro do script. Assim, um array grande alocado uma única vez ocupa essa memória durante toda a sessão.

## Proteções [#guards]

O jogo verifica os argumentos de determinadas chamadas ao Unity que poderiam prejudicar o jogo ou outros conteúdos. Uma chamada recusada lança uma exceção no script com a mensagem indicada abaixo (o log identifica a exceção como `InvalidOperationException`. A seção [Exceções no script](errors-and-debugging.md#exceptions-in-your-script) explica como capturá-la). Quando há apenas uma restrição de intervalo, o valor é ajustado sem erro. A maioria dessas chamadas é exclusiva de mundos.

| Chamadas | Limite | Mensagem em caso de recusa |
| --- | --- | --- |
| Criação de texturas e texturas de renderização | Até 16384 pixels por lado e 1 GiB por textura | `Texture dimensions are out of range: ...`, `Texture size is too large to be constructed at runtime: ...` ou `RenderTexture size is too large: ...` |
| Criação de texturas com `createUninitialized: true` | Recusada | `Uninitialized texture creation is not allowed (uninitialized GPU memory may hold stale data).` |
| `Shader.SetGlobal*` | Apenas IDs que `Shader.PropertyToID` retornou para nomes que começam com `_CCK`, `_AudioTexture` ou `_Udon` | `Global shader properties must use an id returned by Shader.PropertyToID for a name starting with _CCK/_AudioTexture/_Udon.` |
| Alteração de `Physics.gravity` ou `Physics2D.gravity` | Magnitude finita e de no máximo 1000 | `Physics.gravity magnitude is capped at 1000.` (ou `Physics2D`) |
| `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split`, custos das áreas da NavMesh e `NavMesh.avoidancePredictionTime` | Os valores precisam ser finitos. A distância das sombras é restringida ao intervalo de 0 a 10000, as divisões das cascatas ao de 0 a 1 e o tempo de previsão ao de 0 a 60 | `<setting> must be a finite number.` |
| `Physics2D.SetLayerCollisionMask`, `NavMesh.SetAreaCost` | Índice de camada ou área de 0 a 31 | `Layer index must be 0..31.` ou `Area index must be 0..31.` |
| `NavMesh.RemoveSettings` | Apenas configurações de agentes criadas pelos scripts do próprio mundo | `Only agent settings created by this world's scripts can be removed.` |
| `Light.cullingMask` | As camadas 13 a 15 são sempre removidas da máscara | Nenhuma, o valor é ajustado |
| `AudioClip.Create` | De 1 a 8 canais, de 1000 a 192000 Hz, pelo menos uma amostra e no máximo 48.000.000 no produto do número de amostras pelo número de canais | `AudioClip.Create: invalid length/channels/frequency.` ou `AudioClip.Create: clip is too large to be created at runtime.` |

As fontes de áudio que um script adiciona com `AddComponent` passam pelo mixer de efeitos sonoros do mundo. `AudioSource.PlayClipAtPoint` conta como áudio do mundo quando chamado por um script de mundo e como áudio de prop nos demais casos.

Quando um mundo é descarregado, o jogo desfaz as alterações globais feitas pelos scripts de mundo. `Time.timeScale` volta a 1, a gravidade volta a `(0, -9.81, 0)`, e as máscaras de colisão das camadas 2D e as configurações de sombras voltam aos valores padrão. O jogo também restaura as propriedades globais de shader alteradas pelo script, libera as texturas de renderização temporárias mantidas por ele e remove os dados, ligações e configurações de agentes da NavMesh que ele criou.

## Armazenamento de arquivos [#file-storage]

A API completa está descrita em [Armazenamento de arquivos](file-storage.md).

| Limite | Valor |
| --- | --- |
| Cota | O valor escolhido pelo jogador na página de permissões, 4 MB se aceitou o valor padrão da solicitação e 0 se nunca respondeu. Cada arquivo salvo ocupa o tamanho dos dados, mais 129 bytes e o tamanho do nome. Uma escrita que ultrapasse a cota lança uma exceção e não grava nada. |
| Arquivos | 1000 por mundo, incluindo o arquivo de índice do próprio jogo. |
| Nomes de arquivos | Até 100 caracteres ASCII, sem os caracteres que o Windows não permite em nomes de arquivos. |
| Onde | Apenas scripts de mundo, após o jogador conceder a permissão File Storage. Na build atual do jogo, a criação de arquivos também exige Read User Files. |

## Rede [#networking]

A página [Rede](networking.md) explica como a fila e o agrupamento em lotes usam esses valores. Cada cópia carregada de um conteúdo tem sua própria cota de rede.

| Limite | Valor | Efeito ao ultrapassá-lo |
| --- | --- | --- |
| Tamanho da mensagem | 8113 bytes de dados da mensagem | A mensagem é descartada na chamada a `SendMessage`, sem erro |
| Taxa sustentada | 8 KB por segundo | As mensagens aguardam na fila |
| Pico de envio | 32 KB | As mensagens aguardam a reposição da cota |
| Fila | 256 KB | Novas mensagens são descartadas sem erro |

## Custo de inicialização [#startup-cost]

Na primeira build feita com o CCK em uma máquina, o CCK baixa o SDK do .NET, o WASI SDK e o módulo WASM do CCK para a pasta de ferramentas de build do CVR. As builds seguintes reutilizam esses recursos. O jogo funciona de forma semelhante. No primeiro carregamento do conteúdo, compila o módulo e guarda o resultado em cache. Os carregamentos seguintes usam o cache, o que é bem mais rápido.

## Práticas para respeitar os limites [#staying-inside-the-limits]

| Evite | Motivo e alternativa |
| --- | --- |
| Loops longos em um único evento | Em props e avatares, o limite fixo por chamada é de 50 ms, e apenas 2 ms ficam disponíveis quando a cota se esgota. Distribua o trabalho por vários quadros. |
| Alocação de arrays grandes a cada quadro | O consumo de memória aumenta e a memória não é devolvida. Aloque uma única vez e reutilize. |
| Muitas chamadas ao Unity ou ao CVR por quadro em cada comportamento | Cada chamada tem o custo de uma transição para o jogo. Guarde valores em cache e agrupe as operações (veja [Desempenho](performance.md)). |
| Consultas a todos os jogadores a cada quadro | Mantenha uma lista no script e atualize-a a partir de `OnPlayerJoined` e `OnPlayerLeft`. |
| Envio do estado a cada quadro | Envie quando o estado mudar e mantenha pequenas as mensagens frequentes. |

## Tópicos relacionados [#related]

[Desempenho](performance.md) explica como respeitar o limite de processamento, [Ciclo de vida em tempo de execução](runtime-lifecycle.md) lista as chamadas que consomem a cota e [Erros de compilação e depuração](errors-and-debugging.md) mostra as mensagens de log geradas por esses limites.
