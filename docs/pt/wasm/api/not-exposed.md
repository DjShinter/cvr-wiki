---
title: APIs não expostas
description: "APIs indisponíveis em scripts WASM do ChilloutVR, efeitos das tentativas (erro de build, chamada sem efeito ou exceção) e alternativas."
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "480103ba3e89"
---

Um script WASM tem acesso apenas aos tipos do Unity com binding, à API do ChilloutVR e aos recursos do próprio C#. Esta página reúne as limitações mais comuns, as consequências de tentar usar recursos indisponíveis e as alternativas.

## Comportamento de chamadas a APIs indisponíveis [#how-a-missing-api-behaves]

O Unity compila os scripts com a API completa do Unity, por isso o editor aceita recursos que o jogo não oferece. O resultado depende do tipo de limitação.

| Limitação | Resultado |
| --- | --- |
| O tipo ou membro não existe na API da build (`Application`, `StartCoroutine`, `FindObjectOfType` e os demais desta página) | A build falha com CS0103, CS0117, CS0246 ou CS1061, mesmo que o Unity tenha compilado o script |
| O membro existe, mas é exclusivo de mundos, e o script pertence a um prop ou avatar | Compila e não produz efeito. Retorna 0, `false`, uma estrutura zerada, `null` (também para strings e arrays retornados por membros do Unity) ou um objeto que não representa um objeto real |
| O membro existe, mas o jogo não oferece suporte | Lança uma exceção ou não produz efeito em nenhum contexto. Consulte [APIs do módulo sem suporte no jogo](#in-the-module-but-not-callable) |

A [Referência da API](index.md#when-a-call-does-not-work-where-you-are) explica cada resultado e as mensagens de erro.

## Application, Screen, PlayerPrefs e carregamento de recursos [#application-screen-playerprefs-and-loading]

Esses tipos não têm binding, e o código que os menciona não compila durante a build.

| API | Alternativa |
| --- | --- |
| `Application.platform`, `version`, `productName` | Use compilação condicional com `#if CVR_SCRIPTING_CONTEXT_WORLD`, `_PROP` ou `_AVATAR`, ou chame `WasmUtils.GetObjectContext()` |
| `Application.Quit`, `OpenURL` | Indisponíveis. O jogo controla o processo |
| `Application.persistentDataPath`, `streamingAssetsPath`, `PlayerPrefs` | [Armazenamento de arquivos](../file-storage.md) em mundos. Props e avatares não têm armazenamento |
| `Screen`, `Cursor` | Indisponíveis. A janela pertence ao jogo |
| `Resources.Load`, `AssetBundle` | Referencie os assets em campos do script. O conteúdo só pode carregar assets que faziam parte do envio |
| `SceneManager`, `Scene` | Indisponíveis. O próprio jogo carrega as cenas dos mundos |

## Busca de objetos [#finding-objects]

`GameObject.Find(string)` funciona em mundos e props e busca objetos ativos em todas as cenas carregadas. Por isso, pode retornar objetos de outros conteúdos, que o script pode consultar, mas não alterar. `GameObject.FindWithTag`, `FindGameObjectsWithTag`, `Object.FindObjectOfType`, `FindObjectsOfType`, `FindFirstObjectByType`, `FindObjectsByType` e `DontDestroyOnLoad` não existem na build. Referencie os objetos necessários em campos ou faça a busca na hierarquia do próprio conteúdo com `Transform.Find` e `GetComponentsInChildren<T>()`.

## Entrada em props e avatares [#input-in-props-and-avatars]

`UnityEngine.Input` é exclusivo de mundos. Em props e avatares, toda leitura compila e retorna `0`, `false` ou `null` no caso de `Input.inputString`. Leia os comandos do jogador com a API de [Entrada do CVR](cvr-input.md), que funciona em qualquer tipo de conteúdo, ou use componentes de interação com UnityEvents (consulte [Redirecionamento de eventos do Unity](../unity-events-rewiring.md)).

## Mixers de áudio e AudioListener [#audio-mixers-and-audiolistener]

`AudioMixer`, `AudioMixerSnapshot` e `AudioListener` não têm binding. `AudioMixerGroup` só aparece como valor de `AudioSource.outputAudioMixerGroup`. Para alterar esse valor, tanto a fonte de áudio quanto o grupo precisam pertencer ao mesmo conteúdo que o script. O jogo encaminha o áudio de um `AudioSource` adicionado por um script de mundo em tempo de execução, assim como o de `AudioSource.PlayClipAtPoint`, para a saída de efeitos sonoros do mundo.

## Corrotinas e Invoke [#coroutines-and-invoke]

`StartCoroutine`, `Invoke`, `InvokeRepeating`, `Coroutine` e os tipos `WaitFor*` não existem na build. Execute tarefas com controle de tempo em `Update` usando um temporizador do próprio script, ou atualize uma pequena máquina de estados nesse evento.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class Blinker : WasmBehaviour
{
    public GameObject lamp;
    public float interval = 0.5f;
    float next;

    void Update()
    {
        if (Time.time < next) return;   // a timer in Update instead of a coroutine or Invoke
        next = Time.time + interval;
        lamp.SetActive(!lamp.activeSelf);
    }
}
```

## Restrições de UnityEngine.Rendering [#most-of-unityenginerendering]

Nove tipos de `UnityEngine.Rendering` têm binding: `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` e `SphericalHarmonicsL2`. Os tipos `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters` e os tipos de ray tracing estão indisponíveis. Apenas scripts de mundos podem associar um buffer de comandos a uma câmera.

## APIs exclusivas de mundos [#world-only-apis]

Essas APIs existem, mas só funcionam em scripts de mundos. Em avatares e props, as chamadas compilam e não produzem efeito.

| Grupo | APIs |
| --- | --- |
| Criação de objetos | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, construtores de texturas de renderização, todos os construtores de textura exceto o de `Texture2D` com oito argumentos, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Estado compartilhado | Métodos de escrita de `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, métodos de escrita das configurações de sombras de `QualitySettings`, dados e ligações da NavMesh |
| GPU e renderização direta | `Graphics` (exceto uma sobrecarga de `DrawMeshInstanced`), `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, os construtores de `RenderParams`, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Configurações da fonte de áudio | Métodos de escrita de `AudioSource.priority` e `AudioSource.spatialize` (a leitura funciona em props) |
| Entrada e avatares | `Input`, `AvatarBuilder` |
| ChilloutVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

A seção [Membros exclusivos de mundos](unity-surface.md#world-only-members) reúne a lista completa.

## APIs do módulo sem suporte no jogo [#in-the-module-but-not-callable]

Esses nomes existem em apenas um dos dois ambientes em que o script é compilado ou existem em ambos, mas não funcionam no jogo.

| API | O que acontece na build atual do jogo |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` e os demais) | Existe na build, mas não no Unity, por isso um script que usa a API não compila no Unity. Mesmo na build, o jogo não implementa a API. Nenhuma chamada produz efeito, e `Create` retorna um objeto que não representa um clone real |
| `CVR.CVRCamera`, `CVRPlayerCamera`, `CVRPortableCamera` | Existem no Unity, mas não na build, que falha. Consulte [Câmeras do CVR](cvr-camera.md) |
| `CVR.WasmVM` (`GetThisVM`, `SendMessage`, `SubscribeToMessage` e os demais) | Existe na build, mas não no Unity. Nenhum membro produz efeito. As chamadas retornam `null` ou `0` |
| `CVR.CVRUtils.CrashVM()` | Existe na build, mas não no Unity, portanto mantenha a chamada dentro de `#if CVR_SCRIPTING_ENVIRONMENT`. No jogo, a chamada interrompe todos os scripts do mundo ou daquela cópia do prop ou avatar no cliente local até que o conteúdo seja carregado novamente (consulte [Limites](../limits.md#what-a-call-that-runs-over-does)) |
| `catch (WasmAccessDeniedException)` | A classe existe no Unity, mas não com esse nome na build, que falha. Capture `Exception` |
| `UnityEngine.PhysicsMaterial` | A build falha. Use o nome do Unity 2022, `PhysicMaterial`, que funciona em mundos e props (consulte [Nomes do Unity 2022](#unity-2022-names)) |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Sempre lançam exceções. O jogo registra `NotImplementedException` no log, mas o script recebe uma exceção com a mensagem `The method or operation is not implemented.` (ou um erro de acesso em avatares), portanto capture `Exception`. Use `LocalPlayer.CharacterController.SetPosition` e `SetRotation` |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | Exclusivos de scripts de mundos, nos quais sempre lançam a mesma exceção de método não implementado, portanto capture `Exception`. Em props e avatares, `GetCurrentWorld` retorna um objeto que não representa um mundo real, e `Name` e `ContentId` lançam `ArgumentNullException` |
| `Networking.GetInstanceOwner()` | Retorna um objeto de jogador que não representa um jogador real. Consulte [Rede](../networking.md) |
| `AudioSource.SetSpatializerFloat` | Não produz efeito em nenhum tipo de conteúdo e retorna `false`. `GetSpatializerFloat` ainda permite a leitura. Configure o som 3D com `spatialBlend`, `spread`, `minDistance` e `maxDistance` |
| `GameObject.AddComponent<T>()` com uma das classes `WasmBehaviour` definidas no próprio script | Lança uma exceção em mundos e props. Funciona no Play Mode do Unity, por isso a falha só aparece em um teste no jogo. Adicione o comportamento ao objeto no Unity e ative-o com `enabled` quando necessário |
| `[DefaultExecutionOrder]`, `[WasmRuntimeInitializeOnLoadMethod]` | Consulte [Atributos disponíveis](available-attributes.md) |

## Nomes do Unity 2022 [#unity-2022-names]

O módulo WASM do CCK foi criado a partir do Unity 2022 e, por isso, oferece os nomes antigos (`Rigidbody.velocity`, `drag`, `angularDrag`, `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial`, `OffMeshLink` e outros), enquanto o jogo usa o Unity 6. O jogo encaminha as chamadas para os membros do Unity 6, de modo que `velocity`, `drag` e `angularDrag` acionam, respectivamente, `linearVelocity`, `linearDamping` e `angularDamping`. Esses nomes funcionam em mundos e props com as regras habituais de acesso a objetos do mesmo conteúdo que o script. A seção [Nomes do Unity 2022](unity-surface.md#unity-2022-names) da página sobre a API exposta do UnityEngine reúne a lista completa.

| Situação | Resultado |
| --- | --- |
| O código usa um nome do Unity 6, como `Rigidbody.linearVelocity`, `linearDamping`, `angularDamping`, `TMP_Text.textWrappingMode` ou `PhysicsMaterial` | A build falha. Use o nome do Unity 2022 |
| `TMP_TextInfo.Clear` ou `ClearLineInfo` | Executa sem limpar os dados |
| `Object.GetInstanceID` em um objeto de outro conteúdo | Lança uma exceção, pois o objeto precisa pertencer ao mesmo conteúdo que o script. Compare os objetos com `==` ou use `GetHashCode()` |
| Qualquer um desses nomes em um script de avatar | Lança uma exceção, assim como todo membro com verificação de acesso |
| `Rigidbody2D`, `ArticulationBody`, `AreaEffector2D` ou `PointEffector2D` em um prop | Os membros existem, mas o jogo só mantém esses componentes em mundos, portanto os props não têm instâncias desses componentes para usar nas chamadas |

## APIs com binding e uso restrito [#bound-but-restricted]

Essas APIs funcionam dentro de certos limites. `Object.Destroy` e `DestroyImmediate` exigem que o objeto pertença ao mesmo conteúdo que o script. Chamadas sobre objetos de outros conteúdos permitem apenas a leitura. Assets de prefab que não estão em nenhuma cena são recusados em qualquer chamada, inclusive de leitura e de `Instantiate`. Para criar cópias em um mundo, mantenha um objeto desativado como modelo na cena do mundo e instancie esse objeto.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class Spawner : WasmBehaviour
{
    public GameObject template;   // a disabled object in this world's scene, not a prefab asset

    [ExternallyVisible]
    public void SpawnOne()
    {
        GameObject copy = Instantiate(template, transform.position, transform.rotation);
        copy.SetActive(true);
    }
}
```

## ScriptableObject e Gizmos [#scriptableobject-and-gizmos]

`ScriptableObject` compila, mas não tem membros com binding, portanto o script não pode ler os dados de um asset ScriptableObject. Mantenha as configurações compartilhadas em classes `[Serializable]` `partial` ou em um comportamento de configuração (consulte [Serialização](../serialization.md#your-own-classes-and-structs)). `Gizmos` existe para permitir a compilação de código com `OnDrawGizmos`, mas nenhuma chamada de `Gizmos` produz efeito no jogo.

## Arquivos, rede e acesso ao sistema [#files-network-and-system-access]

Não há acesso ao sistema de arquivos. `System.IO` compila, mas nada é gravado em disco. Para salvar dados em mundos, use o [Armazenamento de arquivos](../file-storage.md). Também não há acesso à rede, salvo pela API de [Rede](../networking.md) entre cópias do mesmo script. Não há sockets nem HTTP. As permissões de mundo `HttpApiAllowed` e `HttpAllowedDomains` existem, mas a build atual do jogo não oferece uma API HTTP que as use.

`DateTime.UtcNow` e `Stopwatch` consultam os relógios reais do sistema. Os valores aleatórios que o ambiente de execução solicita ao sistema, como os de `Guid.NewGuid()`, `RandomNumberGenerator` e as sementes padrão, vêm de um gerador sem segurança criptográfica. Evite usá-los para gerar segredos. Use `Debug.Log` para registrar a saída no log do jogo.

| API | Situação |
| --- | --- |
| `System.Diagnostics.Process` | Sem acesso a processos |
| `[DllImport]` | Compila, mas a chamada ao método lança `PlatformNotSupportedException` (`Lazy PInvoke resolution is not supported when targeting WebAssembly.`). Não há código nativo disponível para a chamada |
| `System.Reflection.Emit` | Sem suporte no compilador usado pelo CCK. A reflexão comum fica desabilitada, a menos que seja habilitada no `CCKWasmProjectDescriptor`, o que aumenta bastante o tamanho do módulo |
| `System.Threading.Thread`, `Task`, `async` | Compilam, mas o script tem uma única thread, portanto nada é executado em paralelo. Todas as chamadas do Unity e do CVR precisam ocorrer na thread principal |

## Eventos não disparados [#events-that-never-run]

O jogo nunca chama `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` ou `OnConnectedToServer` em um `WasmBehaviour`. Consulte [Eventos](../events.md) para conhecer os eventos que o jogo chama.

## Consulta rápida de operações [#summary]

| Objetivo | Recurso |
| --- | --- |
| Ler ou gravar um arquivo | [Armazenamento de arquivos](../file-storage.md) (em mundos, com permissão do jogador) |
| Enviar dados a outros jogadores | [Rede](../networking.md) |
| Ler o teclado, o mouse ou os controles | [Entrada do CVR](cvr-input.md) em qualquer contexto, `Input` em mundos |
| Criar objetos em tempo de execução | `Instantiate` de um objeto modelo na cena em mundos. Indisponível em props e avatares |
| Aguardar antes de executar uma ação | Um temporizador em `Update` |
| Ler a identidade do jogador | `Player.GetUserId()` com a permissão de mundo `AccessUserIdentity` |
| Carregar um asset em tempo de execução | Referencie o asset em um campo antes de gerar a build |
| Executar uma tarefa em outra thread | Indisponível |

## Tópicos relacionados [#related]

A página [Bindings disponíveis](bindings-surface.mdx) lista todos os membros com binding. A página [API exposta do UnityEngine](unity-surface.md) descreve membros exclusivos de mundos e limites, e [Permissões](../permissions.md) explica por que uma chamada com binding ainda pode lançar uma exceção.
