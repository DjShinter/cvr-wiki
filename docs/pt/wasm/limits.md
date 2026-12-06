---
title: Limites
description: Limites de tempo, memória, armazenamento e largura de banda para scripts WASM no CVR, restrições nas chamadas ao Unity e recursos desativados no WASM.
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "f2b068243c8b"
---

A VM calcula o limite de cada chamada ao script em milissegundos, com base no saldo da cota de processamento, e o Wasmtime interrompe a execução se a chamada ultrapassar o limite. Em mundos, a cota comporta 10 s, com 10 a 200 ms por chamada. Em props e avatares, são 0,5 s de cota e 2 a 50 ms por chamada. Classes de proteção restringem as chamadas mais arriscadas ao Unity, enquanto o armazenamento de arquivos tem cota padrão de 4 MB por mundo e os envios pela rede têm limite de 8 KB/s por VM.

## Limite de processamento [#compute-budget]

Os métodos de referência são os de `WasmScripting.WasmVM` (`StartEpochTimer`, `StopEpochTimer`). A tabela usa os nomes das variáveis locais da versão da classe no CCK.

Cada `WasmVM` mantém uma cota de processamento em milissegundos. Antes de cada chamada, a VM recompõe o saldo da cota de acordo com o tempo decorrido desde a chamada anterior, até a capacidade máxima, e ajusta o saldo ao intervalo permitido para determinar o limite da chamada. Quando a chamada retorna, a VM desconta da cota o tempo que a execução realmente consumiu.

| Configuração | VM de mundo | VM de prop ou avatar |
| --- | --- | --- |
| `maxBucketCapacity` | 10000 ms | 500 ms |
| `bucketFillRate` | 200 ms por segundo | 50 ms por segundo |
| `minEpochTime` (mínimo por chamada) | 10 ms | 2 ms |
| `maxEpochTime` (máximo por chamada) | 200 ms | 50 ms |

Na prática, um script de mundo pode consumir em média 200 ms de processamento por segundo (20%), enquanto um script de prop ou avatar pode consumir 50 ms por segundo (5%). Se o consumo médio ultrapassar essa taxa, a cota se esgota e as chamadas seguintes recebem apenas o mínimo. Depois do primeiro quadro, o tempo concedido a cada chamada fica entre o mínimo e o máximo, mesmo quando o saldo chega a zero.

Até que termine o primeiro disparo de `PostFixedUpdate`, as chamadas podem usar todo o saldo da cota, sem ficar sujeitas ao mínimo ou ao máximo por chamada. Como a VM começa com a cota cheia, a inicialização (`scripting_initialize`, `scripting_create_instance`, `scripting_deserialize_instance`) e os eventos do primeiro quadro podem usar até 10 s em um mundo ou 0,5 s em um prop ou avatar. A contagem vai da entrada no módulo até o retorno da chamada e inclui o tempo gasto nos bindings do host.

A thread `WasmEpochTimer` em `WasmManager` aplica o limite ao chamar `Engine.IncrementEpoch()` quando se esgota o tempo disponível. Como o prazo do Store é de uma época, o Wasmtime interrompe a execução do módulo na próxima verificação de época.

### Efeitos de uma interrupção do WASM [#what-a-trap-does]

Os efeitos variam conforme o momento da interrupção. Se ela ocorrer durante a inicialização (`CreateInstance` ou `DeserializeInstance`), a VM captura `TrapException`, registra a exceção no log e define `IsCrashed = true`, o que impede o recebimento de novos eventos.

Se a interrupção ocorrer durante o disparo de eventos (`Update`, eventos de física, do jogo ou de script), `WasmVM` deixa a exceção chegar ao log do Unity nesta build. Como a VM continua a receber eventos, um script que excede o limite a cada quadro também sofre uma interrupção a cada quadro.

Para interromper uma VM deliberadamente, chame `WasmUtils.CrashVM()` (`WasmUtils_fn_CrashVM_1`), que altera o estado da VM para indicar uma falha.

### Frequência variável de FixedUpdate [#variable-fixedupdate-rate]

No CVR, `Time.fixedDeltaTime` acompanha a taxa de atualização da tela do usuário, por isso o valor pode variar entre clientes. Use a leitura de `Time.fixedDeltaTime` para obter o intervalo efetivo, pois ele pode diferir do padrão do Unity, `0.02`.

## Sinalizadores de recursos do WASM [#wasm-feature-flags]

As opções abaixo são definidas em `WasmManager.Awake()`.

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

## Memória [#memory]

Como o CVR não configura um limite de memória nem um limitador no Store, valem os padrões do Wasmtime. Uma chamada a `memory.grow` que faça a memória crescer em excesso fica sujeita apenas aos limites do Wasmtime e do processo do host.

## Proteções [#guards]

Os bindings gerados encaminham chamadas a vários membros do Unity pelas classes de proteção do namespace `WasmScripting`, das quais o CCK inclui cópias. Se a chamada violar alguma regra, ela lança `InvalidOperationException`, que o script recebe como uma exceção comum.

| Proteção | Regra aplicada |
| --- | --- |
| `WasmTextureGuards` | Limita as dimensões a 16384 por eixo e o tamanho a 1 GiB por textura ou textura de renderização. Impede a criação de texturas sem inicialização (`createUninitialized: true`) e registra as texturas obtidas com `RenderTexture.GetTemporary` para liberá-las quando o mundo é descarregado. |
| `WasmShaderGuards` | `Shader.SetGlobal*` só aceita IDs de propriedades obtidos com `Shader.PropertyToID` para nomes que começam com `_CCK`, `_AudioTexture` ou `_Udon`. Quando o mundo é descarregado, a classe restaura os valores globais que foram alterados. |
| `WasmGlobalStateGuards` | Limita a magnitude de `Physics.gravity` e `Physics2D.gravity` a 1000, a distância das sombras ao intervalo de 0 a 10000 e as divisões das cascatas ao intervalo de 0 a 1. Esses valores precisam ser finitos. A classe registra os dados, as ligações e as configurações de agentes da NavMesh que os scripts criam. |
| `WasmEngineGuards` | `Light.cullingMask` sempre limpa os bits das camadas 13 a 15 (máscara `57344`). `AudioClip.Create` exige de 1 a 8 canais e uma taxa de amostragem de 1000 a 192000 Hz, com o produto do número de amostras pelo número de canais limitado a 48.000.000. `AddComponent<AudioSource>` direciona a fonte de áudio ao grupo SFX do mixer do mundo, e `Destroy` retira o objeto da lista de limpeza do conteúdo. |
| `WasmInputGate` | Métodos de entrada como `Input.GetKey`, `GetAxis` e `GetMouseButton` retornam valores padrão enquanto `WasmInputGate.BlockInput` estiver ativo. |

Quando o jogo descarrega um mundo, `WorldManager` chama `WasmGlobalStateGuards.RestoreAll()` para redefinir `Time.timeScale` para 1 e a gravidade para `(0, -9.81, 0)`. O método também restaura as máscaras de colisão das camadas 2D e as configurações de sombras, além de remover dados, ligações e configurações de agentes da NavMesh criados pelo script.

A lista em [Arquitetura](architecture.md#what-only-the-world-linker-has) indica quais membros são exclusivos de mundos, entre eles a maioria dos membros sujeitos a essas proteções.

## Armazenamento de arquivos [#file-storage]

A página [Armazenamento de arquivos](file-storage.md) descreve a API completa. As restrições de uso estão reunidas na tabela.

| Limite | Valor |
| --- | --- |
| Cota padrão | `4194304` bytes (4 MB) por mundo (`WorldPermissions.FileStorageStorageLimit`), com ajuste disponível ao usuário na página de permissões do mundo. |
| Permissão | A API só existe no linker de mundos e exige a permissão de mundo `FileStorageApiAllowed`. Na build atual do jogo, a criação de arquivos também exige `FileStorageReadRawFiles`. |
| Nomes e quantidade de arquivos | `MaxFileNameCharacterLimit` limita cada nome a 100 caracteres, e `MaxFileLimit` limita o total a 1000 arquivos (`FileStorageManager`). Antes de verificar o comprimento do nome, o jogo remove os caracteres retornados por `Path.GetInvalidFileNameChars()`. |

## Rede [#networking]

`WasmNetworkManager` define as constantes abaixo. A página [Rede](networking.md) explica como esses valores afetam a fila de envio e o agrupamento em lotes.

| Constante | Valor | Significado |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Taxa de envio contínuo por VM, também usada para reduzir o contador de bytes enviados. |
| `MaxBytesSendSpike` | 32768 | O lote aguarda enquanto o envio elevar o contador acima desse limite. |
| `MaxBytesQueued` | 262144 | O jogo descarta a mensagem se adicioná-la fizer a fila da VM ultrapassar esse limite. |
| `MaxBatchBytes` | 8128 | Tamanho máximo do lote. Como a mensagem precisa caber no lote com 15 bytes de cabeçalho, o jogo descarta mensagens com mais de 8113 bytes de dados. |

## Custo de inicialização [#startup-cost]

Na primeira build em uma máquina, o CCK baixa o SDK do .NET, o WASI SDK e o módulo WASM do CCK para a pasta de ferramentas de build do CVR, de onde serão reutilizados nas próximas builds. O cliente segue um processo semelhante. No primeiro carregamento, compila o módulo e grava uma cópia serializada no cache. Nos carregamentos seguintes, desserializa essa cópia, o que é bem mais rápido.

## Práticas a evitar [#things-to-avoid]

| Evite | Motivo e alternativa |
| --- | --- |
| Loops longos em um único evento | Em props e avatares, uma chamada tem no máximo 50 ms e recebe apenas 2 ms quando a cota se esgota. |
| Alocação de arrays grandes a cada quadro | A memória do módulo cresce com as alocações e nunca diminui. |
| Muitas chamadas ao host por quadro em cada comportamento | Para reduzir as transições do módulo para o host, guarde valores em cache e agrupe as operações. |
| Consultas a todos os jogadores a cada quadro | Mantenha uma lista no script e atualize-a a partir de `OnPlayerJoined` e `OnPlayerLeft`. |

## Código de referência [#source]

| Tipo | Conteúdo |
| --- | --- |
| `WasmVM` | Controle da cota de processamento e tratamento de interrupções do WASM. |
| `WasmManager` | Configuração dos recursos do WASM e thread do temporizador de épocas. |
| `WasmTextureGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmInputGate` | Proteções. |
| `WasmNetworkManager` | Constantes de rede. |
| `FileStorageManager` | Limites para a quantidade de arquivos e o comprimento dos nomes. |

## Tópicos relacionados [#related]

[Arquitetura](architecture.md) mostra onde ficam o temporizador e os linkers, [Ciclo de vida em tempo de execução](runtime-lifecycle.md) identifica as chamadas que consomem a cota e [Desempenho](performance.md) explica como manter o script dentro do limite de processamento.
