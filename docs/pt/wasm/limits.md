---
title: Limites
description: Quanto tempo, memória, armazenamento e largura de banda um script WASM tem no CVR, quais chamadas do Unity têm valores limitados e quais recursos do WASM estão desativados.
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "f2b068243c8b"
---

Cada chamada a um script tem um limite em milissegundos, calculado a partir da cota de processamento da sua VM. Um mundo recebe de 10 a 200 ms por chamada de uma cota de 10 s. Props e avatares recebem de 2 a 50 ms de uma cota de 0,5 s. Se uma chamada ultrapassar o limite, o WASM interrompe a execução. Além disso, classes de proteção limitam os valores das chamadas mais arriscadas do Unity, o armazenamento de arquivos tem cota padrão de 4 MB por mundo e a rede tem um limite de 8 KB/s por VM.

## Limite de processamento

A referência é `WasmScripting.WasmVM` (`StartEpochTimer`, `StopEpochTimer`). A versão da classe no CCK usa as variáveis locais indicadas na tabela.

Cada `WasmVM` mantém uma cota de processamento em milissegundos. Antes de uma chamada, a VM repõe parte da cota de acordo com o tempo decorrido desde a última chamada, até atingir a capacidade máxima. O limite da chamada é o saldo da cota, ajustado para ficar entre um mínimo e um máximo. Quando a chamada retorna, a VM desconta o tempo que ela levou.

| Configuração | VM de mundo | VM de prop ou avatar |
| --- | --- | --- |
| `maxBucketCapacity` | 10000 ms | 500 ms |
| `bucketFillRate` | 200 ms por segundo | 50 ms por segundo |
| `minEpochTime` (mínimo por chamada) | 10 ms | 2 ms |
| `maxEpochTime` (máximo por chamada) | 200 ms | 50 ms |

Na prática, um script de mundo pode usar em média 200 ms de processamento por segundo de tempo decorrido (20%), e um script de prop ou avatar pode usar 50 ms por segundo (5%). Se você gastar mais do que isso, a cota se esgota e as chamadas seguintes só recebem o mínimo. Depois do primeiro quadro, cada chamada fica dentro dos limites mínimo e máximo, mesmo com a cota esgotada.

O primeiro quadro é a exceção. Até terminar o primeiro disparo de `PostFixedUpdate`, o limite corresponde à cota inteira, sem ajuste pelo mínimo nem pelo máximo por chamada. Como a VM começa com a cota cheia, a inicialização (`scripting_initialize`, `scripting_create_instance`, `scripting_deserialize_instance`) e os eventos do primeiro quadro podem usar até 10 s em um mundo ou 0,5 s em um prop ou avatar. O limite vale para todo o tempo decorrido entre a entrada no módulo e o retorno, inclusive o tempo gasto nos bindings do host.

A thread `WasmEpochTimer` em `WasmManager` aplica o limite. Ela espera o tempo disponível acabar e então chama `Engine.IncrementEpoch()`. O prazo do Store é de 1 época, então a execução do módulo é interrompida na próxima verificação de época.

### O que acontece quando o WASM interrompe a execução

O efeito depende de quando a interrupção ocorre. Durante a inicialização (`CreateInstance` ou `DeserializeInstance`), a VM captura `TrapException`, registra a exceção no log e define `IsCrashed = true`. A partir daí, a VM deixa de receber eventos.

Durante o disparo de eventos (`Update`, física, eventos do jogo e eventos de script), `WasmVM` não captura a interrupção nesta build do jogo. A exceção vai para o log do Unity, e a VM continua recebendo eventos. Um script que passa do limite em todo quadro sofre uma interrupção em todo quadro.

Para parar uma VM de propósito, chame `WasmUtils.CrashVM()` (`WasmUtils_fn_CrashVM_1`). A chamada sinaliza que a VM falhou.

### Frequência variável de FixedUpdate

No CVR, `Time.fixedDeltaTime` acompanha a taxa de atualização da tela do usuário e pode variar de um cliente para outro. Leia `Time.fixedDeltaTime` em vez de presumir o valor padrão do Unity de `0.02`.

## Sinalizadores de recursos do WASM

`WasmManager.Awake()` define estas opções.

| Recurso | Configuração |
| --- | --- |
| Interrupção por épocas | Ativada |
| Tipos por referência | Ativados |
| Múltiplos valores | Ativados |
| Operações em massa na memória | Ativadas |
| Informações de depuração | Ativadas |
| SIMD | Ativado |
| Exceções WASM | Ativadas (`WithWasmExceptions(true)` na configuração de `CVR.Wasmtime`) |
| Threads | Desativadas |

## Memória

O CVR não configura um limite de memória nem um limitador no Store. Valem os padrões do Wasmtime. Se `memory.grow` aumentar demais a memória, só os limites do Wasmtime e do processo do host restringem esse crescimento.

## Proteções

Os bindings gerados passam vários membros do Unity por classes de proteção no namespace `WasmScripting`. O CCK inclui cópias dessas classes. Ao violar uma regra, a chamada lança `InvalidOperationException`, que chega ao seu script como uma exceção comum.

| Proteção | Regra aplicada |
| --- | --- |
| `WasmTextureGuards` | Aceita dimensões de até 16384 por eixo e no máximo 1 GiB por textura ou textura de renderização. Recusa a criação de texturas sem inicialização (`createUninitialized: true`). Acompanha os resultados de `RenderTexture.GetTemporary` e os libera quando o mundo é descarregado. |
| `WasmShaderGuards` | `Shader.SetGlobal*` só aceita IDs de propriedades obtidos com `Shader.PropertyToID` para nomes que começam com `_CCK`, `_AudioTexture` ou `_Udon`. Restaura os valores globais gravados quando o mundo é descarregado. |
| `WasmGlobalStateGuards` | A magnitude de `Physics.gravity` e `Physics2D.gravity` tem limite de 1000. A distância das sombras fica entre 0 e 10000, e as divisões das cascatas ficam entre 0 e 1. Os valores precisam ser finitos. A classe acompanha os dados, as ligações e as configurações de agentes da NavMesh criados por scripts. |
| `WasmEngineGuards` | `Light.cullingMask` sempre limpa os bits das camadas 13 a 15 (máscara `57344`). `AudioClip.Create` exige de 1 a 8 canais, de 1000 a 192000 Hz e um máximo de 48.000.000 para a quantidade de amostras multiplicada pelo número de canais. `AddComponent<AudioSource>` encaminha a fonte de áudio para o grupo SFX do mixer do mundo. `Destroy` retira o objeto da lista de limpeza do conteúdo. |
| `WasmInputGate` | `Input.GetKey`, `GetAxis`, `GetMouseButton` e métodos semelhantes retornam valores padrão enquanto `WasmInputGate.BlockInput` está ativo. |

Quando um mundo é descarregado, `WorldManager` chama `WasmGlobalStateGuards.RestoreAll()`. A chamada redefine `Time.timeScale` para 1 e a gravidade para `(0, -9.81, 0)`, restaura as máscaras de colisão das camadas 2D e as configurações de sombras e remove dados, ligações e configurações de agentes da NavMesh que o script criou.

A maioria dos membros protegidos é exclusiva de mundos. Consulte a lista em [Arquitetura](architecture.md#what-only-the-world-linker-has).

## Armazenamento de arquivos

Consulte a API completa em [Armazenamento de arquivos](file-storage.md). A tabela reúne os limites.

| Limite | Valor |
| --- | --- |
| Cota padrão | `4194304` bytes (4 MB) por mundo (`WorldPermissions.FileStorageStorageLimit`). O usuário pode alterar a cota na página de permissões do mundo. |
| Permissão | Exige a permissão de mundo `FileStorageApiAllowed`, e a API só existe no linker de mundos. Para criar um arquivo na build atual do jogo, também é preciso ter `FileStorageReadRawFiles`. |
| Nome e quantidade de arquivos | `MaxFileNameCharacterLimit` permite até 100 caracteres, e `MaxFileLimit` permite até 1000 arquivos (`FileStorageManager`). Os caracteres retornados por `Path.GetInvalidFileNameChars()` são removidos antes da verificação do comprimento. |

## Rede

As constantes vêm de `WasmNetworkManager`. Veja em [Rede](networking.md) como a fila e o agrupamento em lotes usam esses valores.

| Constante | Valor | Significado |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Taxa de envio sustentada por VM. O contador de bytes enviados diminui a essa taxa. |
| `MaxBytesSendSpike` | 32768 | O lote fica retido enquanto seu envio fizer o contador ultrapassar esse valor. |
| `MaxBytesQueued` | 262144 | As mensagens são descartadas se a fila da VM ultrapassar esse valor ao recebê-las. |
| `MaxBatchBytes` | 8128 | Tamanho máximo de um lote. Uma mensagem precisa caber com outros 15 bytes de cabeçalho, então pacotes de dados com mais de 8113 bytes são descartados. |

## Custo de inicialização

Na primeira build do CCK em uma máquina, o CCK baixa o SDK do .NET, o WASI SDK e o módulo WASM do CCK para a pasta de ferramentas de build do CVR. As builds seguintes reaproveitam essas ferramentas. O cliente faz algo parecido no primeiro carregamento. Ele compila o módulo e grava uma cópia serializada no cache. Nos carregamentos seguintes, o cliente desserializa essa cópia, o que é bem mais rápido.

## O que evitar

| Evite | Motivo e alternativa |
| --- | --- |
| Loops longos em um único evento | Em props e avatares, o máximo por chamada é de 50 ms. Com a cota esgotada, você tem 2 ms. |
| Alocar arrays grandes a cada quadro | A memória do módulo cresce e nunca diminui. |
| Muitas chamadas ao host por quadro em cada comportamento | Cada chamada passa do módulo para o host. Guarde valores em cache e agrupe as operações. |
| Consultar todos os jogadores a cada quadro | Mantenha sua própria lista com `OnPlayerJoined` e `OnPlayerLeft`. |

## Código de referência

| Tipo | Conteúdo |
| --- | --- |
| `WasmVM` | Cota de processamento e tratamento de interrupções do WASM. |
| `WasmManager` | Sinalizadores de recursos e thread do temporizador de épocas. |
| `WasmTextureGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmInputGate` | Proteções. |
| `WasmNetworkManager` | Constantes de rede. |
| `FileStorageManager` | Limites de quantidade de arquivos e comprimento dos nomes. |

## Veja também

[Arquitetura](architecture.md) mostra onde ficam o temporizador e os linkers. [Ciclo de vida em tempo de execução](runtime-lifecycle.md) lista quais chamadas consomem a cota, e [Desempenho](performance.md) explica como ficar dentro do limite de processamento.
