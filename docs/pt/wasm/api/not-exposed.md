---
title: APIs não expostas
description: APIs indisponíveis para scripts WASM do CVR no CCK 4.0.3-Preview.2-WASM, comportamento das chamadas e alternativas.
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "e901ebcda76f"
---

Um script WASM só tem acesso aos tipos do Unity com binding, às funções do host do módulo `CVR` e a algumas implementações vazias de WASI. Chamadas fora desse conjunto podem impedir a compilação para o ambiente de execução do módulo ou acabar vinculadas a uma implementação vazia que retorna valores zerados. Esta página reúne as limitações mais comuns e indica as alternativas disponíveis.

## Comportamento de chamadas a APIs indisponíveis [#how-a-missing-api-behaves]

A API exposta segue uma lista de permissões, de modo que uma chamada só funciona se o linker usado pelo conteúdo definir a importação correspondente. Essas definições vêm das classes geradas que registram os bindings do Unity em `WasmScripting.Bindings.*` (consulte [Bindings disponíveis](bindings-surface.mdx)), das funções do host do módulo `CVR` (consulte [Funções do host do CVR](cvr-bindings.md)) e das implementações vazias de WASI e do ambiente de execução em `WasmStubs`.

Antes de instanciar o módulo, o jogo usa `WasmVM.FillNonLinkedWithEmptyStubs` para fornecer uma implementação vazia para cada importação que o módulo exige e que o linker não define. Essa implementação zera o resultado, de modo que a chamada retorna `0`, `false`, uma estrutura zerada ou uma string vazia sem lançar exceção. Se o retorno for de um tipo de objeto, o módulo recebe o identificador interno `0` e o trata como um objeto não nulo, pois só `-1` representa nulo. Assim, a verificação de nulidade não detecta o problema. Isso também acontece quando um script de avatar ou prop chama uma função exclusiva de mundos, que o linker de props não define. Consulte a seção [Dois linkers](unity-surface.md#two-linkers) da página sobre a API exposta do UnityEngine.

## UnityEngine.Application [#unityengineapplication]

O tipo não tem binding.

| Membro | O que usar |
| --- | --- |
| `Application.platform`, `version`, `productName` | Indisponíveis. Use compilação condicional com as constantes `CVR_SCRIPTING_CONTEXT_AVATAR`, `_PROP` e `_WORLD`. |
| `Application.Quit`, `OpenURL` | Indisponíveis. O processo pertence ao CVR. |
| `Application.persistentDataPath`, `streamingAssetsPath` | Indisponíveis. Use o [Armazenamento de arquivos](../file-storage.md). |

## UnityEngine.Input (avatares e props) [#unityengineinput-avatars-and-props]

O binding de `Input` está disponível apenas para scripts de mundos, que podem acessar `GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` e os membros relacionados. Enquanto o CVR bloqueia a entrada, como ocorre quando um menu está em foco, esses membros retornam `0`, `false` ou uma string vazia.

Como scripts de avatares e props não têm binding para `Input`, use a API de [Entrada do CVR](cvr-input.md) ou componentes de interação com UnityEvents persistentes, conforme a página [Redirecionamento de eventos do Unity](../unity-events-rewiring.md). A API de entrada do CVR também é a opção mais adequada em mundos, pois `Input` oferece pouca informação útil sobre o estado dos botões dos controles de VR.

## UnityEngine.Screen, PlayerPrefs, Resources, AssetBundle [#unityenginescreen-playerprefs-resources-assetbundle]

Nenhum desses tipos tem binding.

| Tipo | Observações |
| --- | --- |
| `Screen` | A janela pertence ao CVR. |
| `PlayerPrefs` | Em mundos, use o [Armazenamento de arquivos](../file-storage.md). Avatares e props não têm armazenamento persistente. |
| `Resources.Load`, `AssetBundle` | O conteúdo só pode carregar recursos que faziam parte do envio. Referencie os recursos em campos serializados. |

## UnityEngine.SceneManagement [#unityenginescenemanagement]

O namespace não tem bindings, nem mesmo para a estrutura `Scene`, que estava disponível em builds anteriores. Cabe ao próprio CVR carregar as cenas dos mundos.

## Mixers de áudio e AudioListener [#audio-mixers-and-audiolistener]

`AudioMixer`, `AudioMixerSnapshot` e `AudioListener` deixaram de ter bindings. `AudioMixerGroup` só aparece como valor de `AudioSource.outputAudioMixerGroup`, e o script só pode alterar esse valor se a fonte e o grupo pertencerem ao mesmo conteúdo que o script. O jogo encaminha automaticamente ao grupo do mixer do mundo o áudio de um `AudioSource` adicionado em tempo de execução e faz o mesmo quando a reprodução é acionada por `AudioSource.PlayClipAtPoint`.

## Corrotinas e instruções de yield [#coroutines-and-yield-instructions]

Como `Coroutine`, `MonoBehaviour.StartCoroutine` e os tipos `WaitFor*` não têm binding, execute tarefas com controle de tempo em `Update` com temporizadores do próprio script ou use uma pequena máquina de estados que o script atualize explicitamente.

## Restrições de UnityEngine.Rendering [#most-of-unityenginerendering]

Os nove tipos de renderização com binding são `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` e `SphericalHarmonicsL2`. A build atual deixou de expor `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters`, os tipos de ray tracing de `UnityEngine.Experimental.Rendering` e outros tipos disponíveis em builds anteriores. Além disso, só scripts de mundos podem associar um buffer de comandos a uma câmera.

## APIs exclusivas de mundos [#world-only-apis]

Como apenas o linker de mundos define essas APIs, as chamadas feitas por scripts de avatares ou props são vinculadas a implementações vazias.

| Grupo | APIs |
| --- | --- |
| Criação de objetos | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, construtores de texturas e texturas de renderização, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Métodos de escrita de estado global | `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, configurações de sombras de `QualitySettings`, dados e ligações da NavMesh |
| GPU e renderização direta | `Graphics.Blit` e todas as sobrecargas de `Graphics.DrawMeshInstanced`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, os construtores de `RenderParams`, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Entrada e avatares | `Input`, `AvatarBuilder` |
| APIs de mundos do CVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

A página sobre a API exposta do UnityEngine reúne a lista completa na seção [Membros exclusivos de mundos](unity-surface.md#world-only-members).

## APIs do módulo sem suporte no jogo [#in-the-module-but-not-callable]

O código que chama certas APIs do módulo WASM do CCK compila, mas as diferenças entre o módulo e a build do jogo impedem que as chamadas funcionem em qualquer contexto.

| API | O que acontece na build atual do jogo |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` e os demais) | O módulo declara a API, mas nenhum linker define as importações `CVRClone_*`. Em mundos, props e avatares, todas as chamadas usam implementações vazias. `Create` retorna um objeto com o identificador interno `0` e não cria um clone. |
| `UnityEngine.PhysicsMaterial` e `PhysicMaterial` | O jogo tem binding para `PhysicsMaterial`, mas o módulo só tem o nome do Unity 2022, `PhysicMaterial`. Por isso, código que usa `PhysicsMaterial` não compila. Na build atual, o jogo deixou de registrar os bindings de `PhysicMaterial`, então todas as chamadas de `PhysicMaterial` usam implementações vazias. Scripts não podem criar nem alterar materiais de física. Configure o material no collider pelo editor. |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Têm bindings e sempre lançam `NotImplementedException`. Use `LocalPlayer.CharacterController.SetPosition` e `SetRotation`. |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | Têm bindings em mundos e sempre lançam `NotImplementedException` nesse contexto. Em props e avatares, as chamadas usam implementações vazias. |

## Nomes do Unity 2022 sem binding na build atual [#unity-2022-names-the-game-no-longer-binds]

O módulo WASM do CCK ainda inclui os nomes dos bindings do Unity 2022 que o jogo usava quando o módulo foi gerado. A build atual removeu esse conjunto, deixando 125 dessas funções do host fora dos dois linkers. Scripts que usam essas funções ainda compilam e são carregados, mas, em mundos, props e avatares, as chamadas usam implementações vazias, sem efeito nem erro, e retornam `0`, `false`, um vetor zerado ou um objeto com o identificador interno `0`. Os nomes do Unity 6 que substituíram vários desses membros (`linearVelocity`, `linearDamping`, `angularDamping`, `textWrappingMode`) também não têm binding. A página de cada membro na [Referência de tipos](/wasm/api/types/) indica que a chamada não tem efeito, e o [validador](../validator.mdx) sinaliza o uso desses membros.

| Removido | O que usar |
| --- | --- |
| `Rigidbody.velocity` | Leia com `rb.GetPointVelocity(rb.worldCenterOfMass)`. Altere com `rb.AddForce(target - current, ForceMode.VelocityChange)`. `angularVelocity` ainda funciona. |
| `Rigidbody.drag`, `angularDrag`, `SetDensity` | Ajuste o amortecimento e a massa no Inspector ou use `mass`, que ainda tem binding. |
| `Rigidbody2D.velocity`, `drag`, `angularDrag`, `isKinematic` | Use `AddForce` e `bodyType`. Ajuste o amortecimento no Inspector. |
| `ArticulationBody.velocity` | Sem substituto com binding. |
| `Object.GetInstanceID`, `ColliderHit.instanceID`, `RaycastHit.colliderInstanceID` | Compare os objetos diretamente, use `GetHashCode()` ou leia `RaycastHit.collider`. |
| `PhysicMaterial` (todos os membros) | Configure o material no collider pelo editor. |
| `Physics.BakeMesh`, `Physics.autoSyncTransforms`, `Physics2D.autoSyncTransforms`, `Physics2D.velocityThreshold` | Sem substituto com binding. |
| Em `Physics2D`, `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc`, `LinecastNonAlloc` e algumas sobrecargas de `RaycastNonAlloc` e `GetRayIntersectionNonAlloc` | Use os métodos de consulta que alocam memória, como `Physics2D.Raycast` e `Physics2D.BoxCast`. |
| `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `AreaEffector2D` e `PointEffector2D` (`drag` e `angularDrag`) | Sem substituto com binding. |
| `Light.shape`, `Light.cookieSize` | Ajuste os valores no Inspector. |
| `ParticleSystem.SetTrails`, `RenderParams.lightProbeProxyVolume`, `Sprite.GetPhysicsShapeCount`, `GetPhysicsShapePointCount` | Sem substituto com binding. |
| `OffMeshLink` (todos os membros), `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner`, `valid` | Use `NavMeshLink` de `Unity.AI.Navigation`. |
| `TMP_Text.enableWordWrapping`, `enableKerning`, `SetText(string, bool)` | Ajuste a quebra de linha e o kerning no Inspector. `SetText(string)` e `text` ainda funcionam. |
| Em `TMP_Asset`, `hashCode`, `instanceID`, `materialHashCode`. Também `TMP_FontAsset.version`, `TMP_SpriteAsset.version`, em `TMP_CharacterInfo`, `spriteAsset` e `spriteIndex`, além de `TMP_TextInfo.Clear` e `ClearLineInfo` | Sem substituto com binding. |
| `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`, `TMP_Dropdown.OptionData(string, Sprite)`, `Graphics.DrawMeshInstanced` com um `LightProbeProxyVolume`, `BaseMeshEffect.ModifyMesh(Mesh)` | Use as outras sobrecargas do mesmo membro. |

## APIs com uso restrito [#things-that-exist-but-are-restricted]

Embora essas APIs tenham bindings, a verificação de escopo determina quais operações o script pode executar.

`GameObject.Find` tem binding para todos os tipos de conteúdo e pode retornar objetos de outros conteúdos com o escopo `ExternalContent`, que permite consultar esses objetos sem alterá-los. Para destruir um objeto com `Object.Destroy` ou `DestroyImmediate`, o alvo precisa pertencer ao mesmo conteúdo que o script.

Os assets de prefab têm escopo `None`, por isso o jogo bloqueia qualquer chamada que use o identificador interno de um desses assets, inclusive para leitura. A única forma de usá-los é por meio de `Instantiate`, disponível apenas em mundos.

## ScriptableObject [#scriptableobject]

`ScriptableObject` aparece apenas como tipo base referenciado, sem binding. O módulo não recebe campos que contenham um `ScriptableObject`. Para armazenar dados compartilhados, use classes `[WasmSerialized]` em um `WasmBehaviour` ou campos comuns de um comportamento de configuração. Consulte [Serialização](../serialization.md).

## System.IO [#systemio]

O módulo não dispõe de um sistema de arquivos. Para as importações de WASI, valem as implementações vazias de `WasmStubs` descritas na tabela.

| Importação | Comportamento |
| --- | --- |
| `fd_read`, `fd_write`, `fd_seek`, `fd_close`, `fd_filestat_get`, `fd_fdstat_get`, `fd_prestat_get`, ... | Retornam `8` (`EBADF`) |
| `path_open`, `path_filestat_get`, `path_readlink`, `path_unlink_file` | Retornam `0` sem produzir dados |
| `environ_get`, `environ_sizes_get` | Retornam `0` com saída vazia |
| `clock_time_get` | Consulta os relógios do sistema |
| `random_get`, `mono_wasm_browser_entropy` | Preenchem o buffer com valores de `System.Random` |
| `sched_yield`, `poll_oneoff` | Retornam `0` |

Para armazenar dados persistentes em mundos, use o [Armazenamento de arquivos](../file-storage.md). Como `random_get` obtém seus valores de `System.Random`, eles não oferecem entropia criptograficamente segura.

## System.Net e sockets [#systemnet-and-sockets]

Como o módulo não tem acesso direto a TCP, UDP ou HTTP, use a API descrita em [Rede](../networking.md) para trocar dados com outros jogadores na instância. Embora as permissões `HttpApiAllowed` e `HttpAllowedDomains` existam para mundos, esta build não oferece uma função HTTP do host que as use. Consulte [Permissões do mundo](../world-permissions.md).

## Processos, P/Invoke e Reflection.Emit [#processes-pinvoke-and-reflectionemit]

| API | Situação |
| --- | --- |
| `System.Diagnostics.Process` | Sem subprocessos. |
| `[DllImport]` | O módulo só pode importar funções definidas no linker do CVR. Qualquer outra função recebe uma implementação vazia. |
| `System.Reflection.Emit` | Incompatível com as ferramentas de compilação NativeAOT. O projeto gerado também define `IlcDisableReflection` por padrão. Se você habilitar a reflexão em `CCKWasmProjectDescriptor`, o módulo fica bem maior. |

## Threads e execução assíncrona [#threads-and-async]

Como a configuração do Wasmtime mantém as threads do WASM desativadas, `System.Threading.Thread` não consegue iniciar uma thread real. O código que usa `Task` e `async` compila, mas é executado integralmente na única thread da máquina virtual, durante a chamada do evento que deu início à execução. Qualquer binding do Unity ou do CVR também lança `InvalidOperationException` quando a chamada ocorre fora da thread principal.

## Eventos não disparados [#disallowed-events]

O host nunca dispara os eventos `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` ou `OnConnectedToServer`. Consulte [Eventos](../events.md).

## Consulta rápida de operações [#summary]

| O que você quer fazer | O que usar |
| --- | --- |
| Ler ou gravar um arquivo | [Armazenamento de arquivos](../file-storage.md) (em mundos, com permissão) |
| Enviar dados para outros jogadores | [Rede](../networking.md) |
| Ler o teclado ou o mouse | `Input` em mundos ou a [Entrada do CVR](cvr-input.md) em qualquer contexto |
| Colocar objetos na cena em tempo de execução | `Instantiate`, disponível apenas em mundos |
| Ler a identidade do usuário | `Player.GetUserId()` com a permissão de mundo `AccessUserIdentity` |
| Carregar um recurso em tempo de execução | Referencie o recurso na hora da build |
| Executar uma tarefa em outra thread | Indisponível |

## Tópicos relacionados [#related]

A página [Bindings disponíveis](bindings-surface.mdx) reúne todos os bindings, e [API exposta do UnityEngine](unity-surface.md) descreve os membros exclusivos de mundos e as verificações que restringem o acesso. A página [Permissões](../permissions.md) explica por que até uma chamada com binding pode lançar exceção.
