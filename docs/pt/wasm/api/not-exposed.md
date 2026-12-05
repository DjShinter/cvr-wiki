---
title: APIs não expostas
description: Quais APIs um script WASM do CVR não consegue acessar no CCK 4.0.3-Preview.2-WASM, o que acontece se você tentar chamá-las e o que usar no lugar.
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "e901ebcda76f"
---

Um script WASM só pode acessar tipos do Unity com bindings registrados, as funções do host do módulo `CVR` e algumas implementações vazias de WASI. Fora desse conjunto, o código pode falhar na compilação com o ambiente de execução do módulo ou acabar chamando uma implementação vazia que retorna valores zerados. Veja quais limitações você tem mais chance de encontrar e como lidar com elas.

## O que acontece quando uma API está ausente

A API exposta funciona como uma lista de permissões. Uma chamada só funciona se a importação estiver definida no linker que seu conteúdo usa. As definições vêm das classes geradas que registram os bindings do Unity em `WasmScripting.Bindings.*` (veja [Bindings disponíveis](bindings-surface.mdx)), das funções do host do módulo `CVR` (veja [Funções do host do CVR](cvr-bindings.md)) e das implementações vazias de WASI e do ambiente de execução em `WasmStubs`.

Antes de instanciar o módulo, o jogo fornece uma implementação vazia para cada importação que o módulo exige e que o linker não oferece (`WasmVM.FillNonLinkedWithEmptyStubs`). Ela zera o resultado. A chamada retorna `0`, `false`, uma estrutura zerada ou uma string vazia sem lançar exceção. Se a chamada retornar um objeto, o resultado vem com o identificador interno `0`. Como só `-1` representa nulo, o módulo trata o resultado como um objeto diferente de nulo, e uma verificação de nulidade deixa o objeto passar. O mesmo acontece quando um script de avatar ou prop chama uma função exclusiva de mundos, pois ela fica fora do linker de props. Veja a seção [Dois linkers na página sobre a API exposta do UnityEngine](unity-surface.md#two-linkers).

## UnityEngine.Application

Esse tipo fica fora dos bindings.

| Membro | O que usar |
| --- | --- |
| `Application.platform`, `version`, `productName` | Indisponíveis. Use compilação condicional com as constantes `CVR_SCRIPTING_CONTEXT_AVATAR`, `_PROP` e `_WORLD`. |
| `Application.Quit`, `OpenURL` | Indisponíveis. O processo pertence ao CVR. |
| `Application.persistentDataPath`, `streamingAssetsPath` | Indisponíveis. Use o [Armazenamento de arquivos](../file-storage.md). |

## UnityEngine.Input (avatares e props)

O binding de `Input` é exclusivo de mundos. Scripts de mundos podem chamar `GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` e os membros relacionados. Quando o CVR bloqueia a entrada, por exemplo enquanto um menu está em foco, todos esses membros retornam `0`, `false` ou uma string vazia.

Scripts de avatares e props não têm binding para `Input`. Use a API de entrada do CVR (veja [Entrada do CVR](cvr-input.md)) ou componentes de interação com UnityEvents persistentes (veja [Redirecionamento de eventos do Unity](../unity-events-rewiring.md)). Como `Input` oferece pouca informação útil sobre os botões dos controles de VR, prefira a API de entrada do CVR também em mundos.

## UnityEngine.Screen, PlayerPrefs, Resources, AssetBundle

Esses tipos ficam fora dos bindings.

| Tipo | Observações |
| --- | --- |
| `Screen` | A janela pertence ao CVR. |
| `PlayerPrefs` | Em mundos, use o [Armazenamento de arquivos](../file-storage.md). Avatares e props não têm armazenamento persistente. |
| `Resources.Load`, `AssetBundle` | O conteúdo só pode carregar recursos que faziam parte do envio. Referencie os recursos em campos serializados. |

## UnityEngine.SceneManagement

Esse namespace fica fora dos bindings, inclusive a estrutura `Scene`, que era exposta em builds anteriores. O próprio CVR carrega as cenas de mundos.

## Mixers de áudio e AudioListener

`AudioMixer`, `AudioMixerSnapshot` e `AudioListener` deixaram de ter bindings. `AudioMixerGroup` só aparece como valor de `AudioSource.outputAudioMixerGroup`. Para alterar esse valor, a fonte e o grupo precisam estar no seu próprio conteúdo. O jogo encaminha automaticamente para o grupo do mixer do mundo o áudio de um `AudioSource` adicionado em tempo de execução ou reproduzido por `AudioSource.PlayClipAtPoint`.

## Corrotinas e instruções de yield

`Coroutine`, `MonoBehaviour.StartCoroutine` e os tipos `WaitFor*` ficam fora dos bindings. Para executar tarefas com controle de tempo, use `Update` com seus próprios temporizadores ou atualize você mesmo uma pequena máquina de estados.

## A maior parte de UnityEngine.Rendering

Só 9 tipos de renderização têm bindings. São eles `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` e `SphericalHarmonicsL2`. Desde as builds anteriores, saíram `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters`, os tipos de ray tracing de `UnityEngine.Experimental.Rendering` e outros. Só scripts de mundos podem associar um buffer de comandos a uma câmera.

## APIs exclusivas de mundos

Essas APIs só existem no linker de mundos. Em avatares e props, as chamadas usam implementações vazias.

| Grupo | APIs |
| --- | --- |
| Criação de objetos | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, construtores de texturas e texturas de renderização, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Métodos de escrita de estado global | `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, configurações de sombras de `QualitySettings`, dados e ligações da NavMesh |
| GPU e renderização direta | `Graphics.Blit` e todas as sobrecargas de `Graphics.DrawMeshInstanced`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, os construtores de `RenderParams`, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Entrada e avatares | `Input`, `AvatarBuilder` |
| APIs de mundos do CVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

A lista completa fica na seção [Membros exclusivos de mundos](unity-surface.md#world-only-members) da página sobre a API exposta do UnityEngine.

## APIs declaradas no módulo que não funcionam

O módulo WASM do CCK e a build do jogo divergem em algumas APIs. O código que as usa compila, mas as chamadas não funcionam em nenhum contexto.

| API | O que acontece na build atual do jogo |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` e os demais) | O módulo declara a API, mas nenhum linker define as importações `CVRClone_*`. Em mundos, props e avatares, todas as chamadas usam implementações vazias. `Create` retorna um objeto com o identificador interno `0` e não cria um clone. |
| `UnityEngine.PhysicsMaterial` e `PhysicMaterial` | O jogo tem binding para `PhysicsMaterial`, mas o módulo só tem o nome do Unity 2022, `PhysicMaterial`. Por isso, código que usa `PhysicsMaterial` não compila. Na build atual, o jogo deixou de registrar os bindings de `PhysicMaterial`, então todas as chamadas de `PhysicMaterial` usam implementações vazias. Scripts não podem criar nem alterar materiais de física. Configure o material no collider pelo editor. |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Têm bindings e sempre lançam `NotImplementedException`. Use `LocalPlayer.CharacterController.SetPosition` e `SetRotation`. |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | Têm bindings em mundos e sempre lançam `NotImplementedException` nesse contexto. Em props e avatares, as chamadas usam implementações vazias. |

## Nomes do Unity 2022 que perderam os bindings no jogo

O módulo WASM do CCK foi gerado com os bindings antigos do Unity 2022 usados no jogo e ainda oferece esses nomes. A build atual do jogo removeu esse conjunto, e 125 dessas funções do host saíram dos dois linkers. Um script que usa uma delas ainda compila e carrega. Em mundos, props e avatares, a chamada usa uma implementação vazia e termina sem efeito e sem erro. Ela retorna `0`, `false`, um vetor zerado ou um objeto com o identificador interno `0`. Os nomes do Unity 6 que substituíram vários desses membros (`linearVelocity`, `linearDamping`, `angularDamping`, `textWrappingMode`) também ficam fora dos bindings. A página de cada membro na [Referência de tipos](/wasm/api/types/) indica que a chamada fica sem efeito, e o [validador](../validator.mdx) sinaliza o uso.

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

## APIs com uso restrito

Essas APIs têm bindings, mas a verificação de escopo limita o que você pode fazer com elas.

`GameObject.Find` tem binding para todos os tipos de conteúdo e pode retornar objetos de outros conteúdos. Como esses objetos vêm com o escopo `ExternalContent`, você pode ler os valores deles. Para alterar um objeto com `Object.Destroy` ou `DestroyImmediate`, o alvo precisa estar no seu próprio conteúdo.

Recursos de prefab têm escopo `None`, e qualquer chamada feita com o identificador interno de um recurso de prefab é bloqueada, inclusive leituras. A única forma de usar esse recurso é com `Instantiate`, que é exclusivo de mundos.

## ScriptableObject

Sem suporte. `ScriptableObject` aparece apenas como tipo base referenciado e fica fora dos bindings. Campos que contêm um `ScriptableObject` não passam para o módulo. Coloque os dados compartilhados em classes `[WasmSerialized]` em um `WasmBehaviour` ou em campos comuns de um comportamento de configuração. Veja [Serialização](../serialization.md).

## System.IO

O módulo não tem acesso ao sistema de arquivos. As importações WASI usam implementações vazias em `WasmStubs` com o comportamento abaixo.

| Importação | Comportamento |
| --- | --- |
| `fd_read`, `fd_write`, `fd_seek`, `fd_close`, `fd_filestat_get`, `fd_fdstat_get`, `fd_prestat_get`, ... | Retornam `8` (`EBADF`) |
| `path_open`, `path_filestat_get`, `path_readlink`, `path_unlink_file` | Retornam `0` sem produzir dados |
| `environ_get`, `environ_sizes_get` | Retornam `0` com saída vazia |
| `clock_time_get` | Consulta os relógios do sistema |
| `random_get`, `mono_wasm_browser_entropy` | Preenchem o buffer com valores de `System.Random` |
| `sched_yield`, `poll_oneoff` | Retornam `0` |

Para guardar dados persistentes em mundos, use o [Armazenamento de arquivos](../file-storage.md). Como `random_get` usa `System.Random`, a entropia não é criptograficamente segura.

## System.Net e sockets

Não há acesso direto a TCP, UDP ou HTTP. Para se comunicar com outros jogadores na instância, use a API de [rede](../networking.md). As permissões de mundo `HttpApiAllowed` e `HttpAllowedDomains` existem, mas esta build não oferece nenhuma função HTTP do host que as use. Veja [Permissões do mundo](../world-permissions.md).

## Processos, P/Invoke e Reflection.Emit

| API | Situação |
| --- | --- |
| `System.Diagnostics.Process` | Sem subprocessos. |
| `[DllImport]` | O módulo só pode importar funções definidas no linker do CVR. Qualquer outra função recebe uma implementação vazia. |
| `System.Reflection.Emit` | Incompatível com as ferramentas de compilação NativeAOT. O projeto gerado também define `IlcDisableReflection` por padrão. Se você habilitar a reflexão em `CCKWasmProjectDescriptor`, o módulo fica bem maior. |

## Threads e execução assíncrona

As threads WASM estão desativadas na configuração do Wasmtime, e `System.Threading.Thread` não consegue iniciar uma thread de verdade. Código com `Task` e `async` compila, mas tudo roda na única thread da máquina virtual durante a chamada do evento que iniciou a execução. Além disso, qualquer binding do Unity ou do CVR lança `InvalidOperationException` se for chamado fora da thread principal.

## Eventos não disparados

O host nunca dispara `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` ou `OnConnectedToServer`. Veja [Eventos](../events.md).

## Resumo

| O que você quer fazer | O que usar |
| --- | --- |
| Ler ou gravar um arquivo | [Armazenamento de arquivos](../file-storage.md) (em mundos, com permissão) |
| Enviar dados para outros jogadores | [Rede](../networking.md) |
| Ler o teclado ou o mouse | `Input` em mundos ou a [Entrada do CVR](cvr-input.md) em qualquer contexto |
| Colocar objetos na cena em tempo de execução | `Instantiate`, disponível apenas em mundos |
| Ler a identidade do usuário | `Player.GetUserId()` com a permissão de mundo `AccessUserIdentity` |
| Carregar um recurso em tempo de execução | Referencie o recurso na hora da build |
| Executar uma tarefa em outra thread | Indisponível |

## Veja também

[Bindings disponíveis](bindings-surface.mdx) lista todos os bindings. [API exposta do UnityEngine](unity-surface.md) explica os membros exclusivos de mundos e suas restrições, e [Permissões](../permissions.md) explica por que uma chamada com binding ainda pode lançar uma exceção.
