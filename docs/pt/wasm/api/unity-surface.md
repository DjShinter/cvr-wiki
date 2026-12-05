---
title: API exposta do UnityEngine
description: Como o jogo gera e nomeia os bindings do Unity e do TMPro, quais são exclusivos de scripts de mundo e como as verificações de acesso e as proteções os limitam.
tags: [wasm, api, unity]
sourceHash: "a862361b513a"
---

Quando seu script usa um tipo do Unity, a chamada passa por uma classe gerada para registrar bindings. Cada tipo com binding tem uma classe `<Type>Links`, com os métodos `BindWorld` e `BindProp` para registrar os bindings em dois linkers distintos. Scripts de mundo têm acesso a cerca de 6.970 funções do Unity. Scripts de avatar e prop têm cerca de 6.640. A criação de objetos, as alterações no estado global, a computação na GPU e a renderização direta são exclusivas de mundos. Toda chamada passa por uma verificação de escopo. As que exigem mais cuidado também passam por classes de proteção que ajustam ou rejeitam valores.

Consulte [Bindings disponíveis](bindings-surface.mdx) para ver a lista completa de tipos com binding.

## Onde ficam as classes que registram bindings

| Onde | Namespace (todos em `Assembly-CSharp.dll`) | Conteúdo |
| --- | --- | --- |
| CCK e jogo | `WasmScripting.Bindings.<Namespace>` (por exemplo, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`) | Uma classe gerada por tipo |
| CCK e jogo | `WasmScripting.Bindings.Manual` | `DebugLinks`, `ObjectLinks`, `GameObjectLinks` e `GraphicsBufferLinks`, escritas à mão |
| CCK e jogo | `WasmScripting` | Classes de proteção |
| Só no jogo, na branch public-nightly | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Importações para compatibilidade com o Unity 2022. A build public-scripting não as registra. |

`WasmScripting.Bindings.RegisterBindings` chama todas as classes que registram bindings, e seu cabeçalho indica que o código é gerado automaticamente. O CCK usa sua própria cópia para executar scripts no modo de teste do editor. O cliente usa a cópia do jogo.

## Módulos de importação e nomes

Os bindings do Unity são definidos em módulos de importação WASM com o mesmo nome do namespace .NET.

| Módulo de importação | Funções (linker de mundos) |
| --- | --- |
| `UnityEngine` | Cerca de 5.110 |
| `TMPro` | 620 |
| `UnityEngine.UI` | 558 |
| `UnityEngine.Rendering` | 248 |
| `UnityEngine.AI` | 203 |
| `UnityEngine.Animations` | 137 |
| `Unity.AI.Navigation` | 71 |
| `UnityEngine.Playables` | 17 |
| `UnityEngine.EventSystems` | 6 |

Esses números contam as funções geradas na build do jogo. As classes escritas à mão acrescentam algumas funções, como `Debug_fn_Log_1` e `Object_fn_Instantiate_1`.

Os nomes das funções seguem o padrão `<Type>_<kind>_<Member>_<overload>`.

| Categoria | Exemplo | Significado |
| --- | --- | --- |
| `get` | `Transform_get_position_1` | Método de consulta de uma propriedade |
| `set` | `Transform_set_position_1` | Método de escrita de uma propriedade |
| `fn` | `Transform_fn_Find_1`, `RenderTexture_fn_GetTemporary_3` | Método cujo sufixo numera as sobrecargas |
| `ctor` | `GameObject_ctor_1`, `Material_ctor_2` | Construtor |

Tipos aninhados usam um sublinhado na parte do nome que corresponde ao tipo (`ParticleSystem_MainModule_get_duration_1`). No seu script, use a API normal do Unity. O ambiente de execução do módulo que o CCK baixa (módulo 0.0.86) faz a ponte entre a API e esses nomes.

## Dois linkers

`BindingManager` monta os linkers uma vez por sessão.

```csharp
public static void BindWorld(Linker linker) {
    WasmStubs.DefineWasmStubs(linker);
    RegisterBindings.RegisterWorld(linker);
    BindManualShared(linker);
    ObjectLinks.BindWorldOnly(linker);
    GameObjectLinks.BindWorldOnly(linker);
    GraphicsBufferLinks.Bind(linker);
    // ... CVR world APIs
}
```

`BindProp` chama apenas `RegisterBindings.RegisterProp` e as classes compartilhadas que registram bindings escritos à mão. Conteúdo de mundo usa `WasmManager.WorldLinker`. Avatares e props usam `WasmManager.PropLinker` (`WasmScriptingBridge`), então seus scripts veem a mesma API.

Uma função ausente no linker não impede o carregamento. Antes de instanciar o módulo, `WasmVM` preenche cada importação sem correspondência com uma implementação vazia que zera o retorno. Assim, se um script de prop chamar uma função exclusiva de mundos, ele recebe `0`, `false`, uma estrutura zerada ou uma string vazia, sem exceção. Se o retorno for um objeto, o identificador interno vem como `0`. O módulo trata esse valor como um objeto não nulo, diferente do que você pediu, pois só `-1` representa um valor nulo. Se o código compartilhado puder rodar em um prop, verifique o tipo de conteúdo antes de depender de uma chamada exclusiva de mundos.

## Tipos exclusivos de mundos

Sete classes têm um `BindProp` vazio: `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams` e `AvatarBuilder`. Os bindings escritos à mão de `GraphicsBuffer.SetData` e `GetData` também são exclusivos de mundos. Builds antigas disponibilizavam dois membros para props por meio da classe que registrava os bindings de compatibilidade com o Unity 2022. Eram a sobrecarga de `Graphics.DrawMeshInstanced` com doze argumentos (a que termina em `Camera`, `LightProbeUsage` e `LightProbeProxyVolume`) e `RenderParams.lightProbeProxyVolume`. A build atual do jogo deixou de registrar essa classe, então os dois membros ficaram sem binding e toda chamada de `Graphics` em props cai em uma implementação vazia.

## Membros exclusivos de mundos

Mesmo nas classes compartilhadas, alguns membros ficam de fora do linker de props. Eles abrangem criação de objetos, estado global e renderização direta.

| Grupo | Membros |
| --- | --- |
| Criação de objetos | `Object.Instantiate` (as quatro sobrecargas) e `GameObject.AddComponent` (binding escrito à mão, `BindWorldOnly`) |
| Criação de objetos | Construtores de `GameObject`, `Material`, `Mesh`, `Texture2D` (todas as sobrecargas), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer` e `RenderParams`. `new PhysicMaterial(...)` tinha binding para props pela classe de compatibilidade. Na build atual do jogo, esse construtor não tem binding para nenhum tipo de conteúdo. |
| Criação de objetos | Métodos de fábrica `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` / `ReleaseTemporary`, `Texture2D.PackTextures` e `Collider2D.CreateMesh` |
| Estado global | Todos os métodos de escrita de `RenderSettings` (neblina, iluminação ambiente, skybox, sol e reflexos) |
| Estado global | `Shader.SetGlobal*` |
| Estado global | `Physics.gravity`, `Physics2D.gravity`, `Physics2D.SetLayerCollisionMask` |
| Estado global | `Time.timeScale`, `Random.InitState` |
| Estado global | `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split` |
| Estado global | `NavMesh.AddNavMeshData`, `AddLink`, `RemoveNavMeshData`, `RemoveLink`, `RemoveAllNavMeshData`, `CreateSettings`, `RemoveSettings`, `SetAreaCost`, `CalculateTriangulation`, `avoidancePredictionTime` |
| Estado global | `NavMeshSurface.BuildNavMesh`, `UpdateNavMesh`, `AddData`, `RemoveData` |
| Estado global | `Canvas.ForceUpdateCanvases`, `ParticleSystem.SetMaximumPreMappedBufferCounts` |
| Renderização direta | `Camera.Render`, `RenderWithShader`, `RenderToCubemap`, `RenderDontRestore`, `SetTargetBuffers`, `SetupCurrent`, `CopyFrom` e a família de métodos `AddCommandBuffer` / `RemoveCommandBuffer` |
| Renderização direta | `ReflectionProbe.RenderProbe`, `BlendCubemap`, `UpdateCachedState` |
| Renderização direta | `Texture2D.ReadPixels` |

Você ainda pode ler essas propriedades (como `RenderSettings.fogColor` ou `Time.timeScale`) em qualquer tipo de conteúdo. Só a escrita é exclusiva de mundos.

## Verificações de acesso

Cada função gerada resolve seus identificadores internos e chama `CheckAccess` antes de acessar o Unity, como neste exemplo.

```csharp
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self, current.AccessManager.GetScope(selfId),
    "Transform_set_position_1");
val.position = position;
```

O linker já determinou quais funções o script pode chamar, então a verificação não recebe mais o tipo de conteúdo como argumento. Ela compara dois critérios.

| Critério | Valores |
| --- | --- |
| Escopo de cada identificador interno que a chamada usa | `Self` (dentro do seu próprio conteúdo), `ExternalContent` (todo o restante na cena, incluindo objetos do CVR) ou `None` (recursos de prefab, sempre inacessíveis) |
| Proprietário do script em execução | `Self` ou `Other` para props, `Any` para mundos |

As classes geradas que registram bindings usam estas máscaras.

| Categoria de membro | Máscara de escopo | Efeito |
| --- | --- | --- |
| Métodos de consulta e de somente leitura | `Self` ou `ExternalContent` | Você pode ler tudo na cena, inclusive jogadores e objetos do próprio jogo. A exceção são os recursos de prefab. |
| Métodos de escrita e métodos que alteram o estado | `Self` | Você só pode alterar objetos dentro do seu próprio conteúdo. Os objetos passados como argumentos também são verificados. |
| Membros estáticos | `Self` ou `Self` / `ExternalContent` | O escopo do alvo é passado como `Any`. A verificação de escopo sempre passa e só vale a verificação de proprietário. |

As classes geradas passam `Any` como proprietário. Nessa build do jogo, `CVRScriptContext` só reconhece `CVRSpawnable` (prop) e `CVRWorld` (mundo), então a raiz de um avatar recebe o proprietário `None`, que falha até com a máscara de proprietário `Any`. Por isso, scripts de avatar têm o acesso negado em toda chamada do Unity que executa `CheckAccess`. Veja [Permissões](../permissions.md).

Quando a verificação falha, ela lança `WasmAccessDeniedException` dentro do módulo, com uma mensagem como `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Todo binding também lança `InvalidOperationException` se a chamada for feita fora da thread principal.

### Objetos retornados por raycasts e consultas de sobreposição

`Physics.Raycast`, `OverlapSphere` e as outras consultas podem retornar colliders de jogadores, avatares, outros props ou do próprio jogo. `WasmScripting.WasmAccessManager.GetWrappedObjectScope` atribui a cada objeto existente na cena o escopo `Self` (dentro do seu conteúdo) ou `ExternalContent` (todo o resto, inclusive objetos com a tag `ABI_INTERNAL_OBJECT`). Por isso, na build atual do jogo, ler `transform`, `gameObject`, `parent` ou `position` de um collider assim passa na verificação. O enum do jogo também declara `GameInternal`, mas esse valor nunca é atribuído.

Uma chamada lança uma exceção se o identificador interno tiver escopo `None` (um recurso de prefab), se o objeto tiver sido destruído depois que você obteve o identificador interno (`WasmInvalidHandleException`, identificador obsoleto) ou se você tentar escrever uma propriedade sem o escopo `Self`. Consultar `WasmUtils.GetScopeContext(obj)` antes de percorrer a hierarquia do objeto atingido é uma forma simples de se proteger contra os três casos. Veja o [Guia de criação de scripts para props](../prop-scripting.md#raycasting-from-a-prop).

## Proteções

Alguns bindings passam por classes de proteção antes de chamar o Unity. São elas `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmTextureGuards` e `WasmScripting.WasmInputGate`. O CCK contém cópias correspondentes em seu próprio namespace `WasmScripting` (Assembly-CSharp.dll).

| Proteção | O que ela verifica ou limita |
| --- | --- |
| `WasmTextureGuards` | Os construtores de texturas e `RenderTexture.GetTemporary` rejeitam dimensões acima de 16384 e texturas maiores que 1 GiB. Criar uma textura sem inicialização (`createUninitialized: true`) lança uma exceção. As texturas temporárias que o script deixou alocadas são liberadas quando o mundo é descarregado. |
| `WasmShaderGuards` | `Shader.SetGlobal*` só aceita um ID retornado por `Shader.PropertyToID` para um nome que começa com `_CCK`, `_AudioTexture` ou `_Udon`. Os valores globais alterados são restaurados quando o mundo é descarregado. |
| `WasmGlobalStateGuards` | A magnitude da gravidade precisa ser finita e tem limite de 1000. A distância das sombras fica entre 0 e 10000, e as divisões das cascatas ficam entre 0 e 1. Os índices de camadas e áreas precisam estar entre 0 e 31. A classe rastreia os dados, as ligações e as configurações de agentes da NavMesh que os scripts adicionam. `RemoveSettings` só remove configurações criadas por esse mundo. |
| `WasmEngineGuards` | Ao escrever em `Light.cullingMask`, a classe descarta as camadas de 13 a 15 (máscara `57344`). `AudioClip.Create` exige de 1 a 8 canais, de 1000 a 192000 Hz e até 48.000.000 de amostras no total. `AudioSource.PlayClipAtPoint` e `GameObject.AddComponent<AudioSource>` encaminham a saída para o grupo do mixer de áudio do mundo. `Destroy` também retira o objeto da lista de limpeza do conteúdo. |
| `WasmInputGate` | As leituras de `Input` retornam `0`, `false` ou uma string vazia enquanto o CVR bloqueia a entrada, por exemplo, quando um menu está com o foco. |

Ao descarregar o mundo, `WasmGlobalStateGuards.RestoreAll` restaura o estado global. O método define `Time.timeScale = 1`, restaura a gravidade para `(0, -9.81, 0)` e repõe todas as máscaras de colisão de camadas 2D, a distância das sombras e as cascatas. Ele também faz a limpeza de shaders, texturas e NavMesh descrita acima.

## Importações de compatibilidade

Builds anteriores do jogo registravam `Legacy2022Links.Register` no final de `RegisterWorld` e `RegisterProp`, permitindo que registros posteriores no linker substituíssem os anteriores. Essa classe definia cerca de 130 nomes de importação dos bindings antigos do Unity 2022 para manter a vinculação de módulos compilados com a API anterior. Entre eles estavam os nomes `PhysicMaterial_*` (no Unity 6, o tipo se chama `PhysicsMaterial`), `OffMeshLink_*`, `NavMeshLinkInstance_*`, membros antigos de `Physics2D` e `Rigidbody2D` e vários membros de `TMP_Text`. Essa classe só existiu no jogo.

A build public-scripting que este site acompanha deixou de registrar essa classe. A public-nightly ainda registra. O módulo WASM do CCK continua importando esses nomes, então o jogo os preenche com implementações vazias. Um script que usa um deles compila e carrega, mas a chamada não tem efeito e retorna um valor padrão. [APIs não expostas](not-exposed.md#unity-2022-names-the-game-no-longer-binds) lista esses nomes e seus substitutos.

## Veja também

[Bindings disponíveis](bindings-surface.mdx) lista todos os tipos com binding e indica os exclusivos de mundos. [APIs não expostas](not-exposed.md) reúne as APIs sem binding. [Permissões](../permissions.md) explica todas as regras de escopo e de proprietário, e [Funções do host do CVR](cvr-bindings.md) documenta o módulo de importação `CVR`.
