---
title: API exposta do UnityEngine
description: Geração e nomenclatura dos bindings do Unity e do TMPro, recursos exclusivos de mundos e limites impostos pelas verificações de acesso e classes de proteção.
tags: [wasm, api, unity]
sourceHash: "a862361b513a"
---

Quando um script usa um tipo do Unity, a chamada passa por uma classe gerada para registrar bindings. Cada tipo com binding tem uma classe `<Type>Links`, cujos métodos `BindWorld` e `BindProp` registram os bindings em linkers distintos. Os scripts de mundo têm acesso a cerca de 6.970 funções do Unity, enquanto os de avatar e prop têm acesso a cerca de 6.640. A diferença está nos recursos exclusivos de mundos, que incluem a criação de objetos, as operações sobre o estado global, a computação na GPU e a renderização direta. Toda chamada passa por uma verificação de escopo, e as de maior risco passam também por classes de proteção que ajustam os valores aos limites permitidos ou os rejeitam.

Esta página explica como funcionam os bindings. A lista completa de tipos com binding está em [Bindings disponíveis](bindings-surface.mdx).

## Localização das classes que registram bindings [#where-the-binders-live]

| Onde | Namespace (todos em `Assembly-CSharp.dll`) | Conteúdo |
| --- | --- | --- |
| CCK e jogo | `WasmScripting.Bindings.<Namespace>` (por exemplo, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`) | Uma classe gerada por tipo |
| CCK e jogo | `WasmScripting.Bindings.Manual` | `DebugLinks`, `ObjectLinks`, `GameObjectLinks` e `GraphicsBufferLinks`, escritas à mão |
| CCK e jogo | `WasmScripting` | Classes de proteção |
| Só no jogo, na branch public-nightly | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Importações para compatibilidade com o Unity 2022. A build public-scripting não as registra. |

O cabeçalho de `WasmScripting.Bindings.RegisterBindings` indica que o código é gerado automaticamente, e a rotina chama todas as classes que registram bindings. O CCK inclui uma cópia para executar scripts no modo de teste do editor, enquanto o cliente usa a cópia incluída no jogo.

## Módulos de importação e nomes das funções [#import-modules-and-names]

Cada módulo de importação WASM que reúne bindings do Unity recebe o nome do namespace .NET correspondente.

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

A contagem inclui as funções geradas na build do jogo. As classes escritas manualmente acrescentam outras, entre elas `Debug_fn_Log_1` e `Object_fn_Instantiate_1`.

Cada função recebe um nome no formato `<Type>_<kind>_<Member>_<overload>`.

| Categoria | Exemplo | Significado |
| --- | --- | --- |
| `get` | `Transform_get_position_1` | Método de consulta de uma propriedade |
| `set` | `Transform_set_position_1` | Método de escrita de uma propriedade |
| `fn` | `Transform_fn_Find_1`, `RenderTexture_fn_GetTemporary_3` | Método cujo sufixo numera as sobrecargas |
| `ctor` | `GameObject_ctor_1`, `Material_ctor_2` | Construtor |

Quando o tipo é aninhado, um sublinhado separa os nomes dos tipos, como em `ParticleSystem_MainModule_get_duration_1`. Os scripts usam a API habitual do Unity sem precisar mencionar esses nomes, pois o ambiente de execução do módulo que o CCK baixa (versão 0.0.86) encapsula as importações.

## Linkers de mundos e de props [#two-linkers]

`BindingManager` prepara os dois linkers uma única vez por sessão.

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

`BindProp` chama apenas `RegisterBindings.RegisterProp` e as classes compartilhadas que registram bindings escritos manualmente. O conteúdo de mundos usa `WasmManager.WorldLinker`, enquanto avatares e props usam `WasmManager.PropLinker` (`WasmScriptingBridge`). Como avatares e props compartilham o mesmo linker, os scripts dos dois tipos de conteúdo têm acesso aos mesmos bindings.

A ausência de uma função no linker não impede o carregamento. Antes de instanciar o módulo, `WasmVM` associa cada importação sem correspondência a uma implementação vazia que zera o retorno. Assim, quando um script de prop chama uma função exclusiva de mundos, a chamada retorna `0`, `false`, uma estrutura com os campos zerados ou uma string vazia, sem lançar exceção. Se a função retorna um objeto, o identificador interno é `0`. Como apenas `-1` representa um valor nulo, o módulo encapsula o resultado como um objeto não nulo, diferente daquele solicitado pela chamada. Se o código compartilhado puder ser executado em um prop, verifique o tipo de conteúdo antes de depender de uma chamada exclusiva de mundos.

## Tipos exclusivos de mundos [#world-only-types]

O método `BindProp` está vazio nas classes que registram os bindings de `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams` e `AvatarBuilder`. Os bindings escritos manualmente para `GraphicsBuffer.SetData` e `GetData` também são exclusivos de mundos. Em builds anteriores, a classe de compatibilidade com o Unity 2022 restabelecia, para props, o acesso a dois membros, a sobrecarga de `Graphics.DrawMeshInstanced` com doze argumentos (a que termina em `Camera`, `LightProbeUsage` e `LightProbeProxyVolume`) e `RenderParams.lightProbeProxyVolume`. Como a build atual do jogo deixou de registrar essa classe, os dois membros ficaram sem binding e todas as chamadas de `Graphics` em props passaram a usar implementações vazias.

## Membros exclusivos de mundos [#world-only-members]

Mesmo nas classes compartilhadas pelos dois linkers, alguns membros ficam de fora do linker de props. É o caso de membros usados para criar objetos, acessar o estado global ou renderizar diretamente.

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

A leitura dessas propriedades, como `RenderSettings.fogColor` ou `Time.timeScale`, continua disponível para todos os tipos de conteúdo, enquanto a escrita é exclusiva de mundos.

## Verificações de acesso [#access-checks]

Antes de acessar o Unity, cada função gerada resolve os identificadores internos envolvidos na chamada e executa `CheckAccess`, como mostra o trecho a seguir.

```csharp
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self, current.AccessManager.GetScope(selfId),
    "Transform_set_position_1");
val.position = position;
```

Como o linker já define quais funções o script pode chamar, a verificação deixou de receber o tipo de conteúdo como argumento e avalia apenas os dois critérios a seguir.

| Critério | Valores |
| --- | --- |
| Escopo de cada identificador interno que a chamada usa | `Self` (dentro do seu próprio conteúdo), `ExternalContent` (todo o restante na cena, incluindo objetos do CVR) ou `None` (recursos de prefab, sempre inacessíveis) |
| Proprietário do script em execução | `Self` ou `Other` para props, `Any` para mundos |

As classes geradas que registram bindings aplicam a máscara de escopo correspondente à categoria de cada membro.

| Categoria de membro | Máscara de escopo | Efeito |
| --- | --- | --- |
| Métodos de consulta e de somente leitura | `Self` ou `ExternalContent` | Você pode ler tudo na cena, inclusive jogadores e objetos do próprio jogo. A exceção são os recursos de prefab. |
| Métodos de escrita e métodos que alteram o estado | `Self` | Você só pode alterar objetos dentro do seu próprio conteúdo. Os objetos passados como argumentos também são verificados. |
| Membros estáticos | `Self` ou `Self` / `ExternalContent` | O escopo do alvo é passado como `Any`. A verificação de escopo sempre passa e só vale a verificação de proprietário. |

Todas as classes geradas passam `Any` como máscara de proprietário. Nesta build do jogo, `CVRScriptContext` só reconhece `CVRSpawnable` (prop) e `CVRWorld` (mundo), de modo que a raiz de um avatar recebe `None` como contexto de proprietário e a verificação falha mesmo com a máscara `Any`. Por isso, toda chamada de um script de avatar à API do Unity que execute `CheckAccess` tem o acesso negado. As regras estão em [Permissões](../permissions.md).

Se a verificação falhar, a chamada lança `WasmAccessDeniedException` no módulo, com uma mensagem como `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Qualquer binding também lança `InvalidOperationException` quando a chamada ocorre fora da thread principal.

### Objetos retornados em raycasts e consultas de sobreposição [#objects-returned-by-raycasts-and-overlaps]

As consultas `Physics.Raycast`, `OverlapSphere` e afins podem retornar colliders de jogadores, avatares, outros props ou do próprio jogo. `WasmScripting.WasmAccessManager.GetWrappedObjectScope` atribui a cada objeto existente na cena o escopo `Self` quando ele pertence ao conteúdo do próprio script, ou `ExternalContent` nos demais casos, inclusive para objetos com a tag `ABI_INTERNAL_OBJECT`. Por isso, nesta build do jogo, a verificação de acesso permite ler `transform`, `gameObject`, `parent` e `position` nesses colliders. O enum do jogo declara ainda `GameInternal`, mas nenhum objeto recebe esse escopo.

A chamada lança uma exceção em três situações. A primeira é quando o identificador interno tem escopo `None`, como ocorre com um asset de prefab. A segunda é quando o objeto foi destruído depois que o script obteve o identificador (`WasmInvalidHandleException`, pois o identificador perdeu a validade). A terceira é quando a chamada tenta escrever uma propriedade de um objeto sem o escopo `Self`. Consulte `WasmUtils.GetScopeContext(obj)` antes de percorrer a hierarquia do objeto atingido para reduzir o risco desses erros. O [Guia de scripts para props](../prop-scripting.md#raycasting-from-a-prop) descreve esse uso.

## Classes de proteção [#guards]

Alguns bindings acessam o Unity por meio das classes de proteção `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmTextureGuards` e `WasmScripting.WasmInputGate`. O CCK inclui cópias dessas classes no namespace `WasmScripting` do próprio pacote (Assembly-CSharp.dll).

| Proteção | O que ela verifica ou limita |
| --- | --- |
| `WasmTextureGuards` | Os construtores de texturas e `RenderTexture.GetTemporary` rejeitam dimensões acima de 16384 e texturas maiores que 1 GiB. Criar uma textura sem inicialização (`createUninitialized: true`) lança uma exceção. As texturas temporárias que o script deixou alocadas são liberadas quando o mundo é descarregado. |
| `WasmShaderGuards` | `Shader.SetGlobal*` só aceita um ID retornado por `Shader.PropertyToID` para um nome que começa com `_CCK`, `_AudioTexture` ou `_Udon`. Os valores globais alterados são restaurados quando o mundo é descarregado. |
| `WasmGlobalStateGuards` | A magnitude da gravidade precisa ser finita e tem limite de 1000. A distância das sombras fica entre 0 e 10000, e as divisões das cascatas ficam entre 0 e 1. Os índices de camadas e áreas precisam estar entre 0 e 31. A classe rastreia os dados, as ligações e as configurações de agentes da NavMesh que os scripts adicionam. `RemoveSettings` só remove configurações criadas por esse mundo. |
| `WasmEngineGuards` | Ao escrever em `Light.cullingMask`, a classe descarta as camadas de 13 a 15 (máscara `57344`). `AudioClip.Create` exige de 1 a 8 canais, de 1000 a 192000 Hz e até 48.000.000 de amostras no total. `AudioSource.PlayClipAtPoint` e `GameObject.AddComponent<AudioSource>` encaminham a saída para o grupo do mixer de áudio do mundo. `Destroy` também retira o objeto da lista de limpeza do conteúdo. |
| `WasmInputGate` | As leituras de `Input` retornam `0`, `false` ou uma string vazia enquanto o CVR bloqueia a entrada, por exemplo, quando um menu está com o foco. |

Quando o mundo é descarregado, `WasmGlobalStateGuards.RestoreAll` restaura o estado global. O método define `Time.timeScale = 1`, repõe a gravidade em `(0, -9.81, 0)` e restaura todas as máscaras de colisão entre camadas 2D, a distância das sombras e as cascatas, além de fazer a limpeza de shaders, texturas e NavMesh descrita acima.

## Importações para compatibilidade com o Unity 2022 [#compatibility-imports]

Em builds anteriores, o jogo registrava `Legacy2022Links.Register` ao final de `RegisterWorld` e de `RegisterProp`, permitindo que um registro posterior no linker substituísse um anterior. A classe definia cerca de 130 nomes de importação dos bindings antigos do Unity 2022 para que módulos compilados com a API anterior continuassem a encontrar essas funções no linker. Entre eles estavam `PhysicMaterial_*` (o tipo se chama `PhysicsMaterial` no Unity 6), `OffMeshLink_*`, `NavMeshLinkInstance_*`, membros antigos de `Physics2D` e `Rigidbody2D` e vários membros de `TMP_Text`. A classe era exclusiva do jogo e nunca fez parte do CCK.

A build public-scripting que esta wiki acompanha já não registra a classe, mas a public-nightly ainda a registra. Como o módulo WASM do CCK continua importando esses nomes, o jogo fornece implementações vazias para eles. Assim, um script que usa uma dessas importações compila e carrega, mas a chamada retorna um valor padrão sem produzir efeito. Os nomes e seus substitutos estão em [APIs não expostas](not-exposed.md#unity-2022-names-the-game-no-longer-binds).

## Tópicos relacionados [#related]

A página [Bindings disponíveis](bindings-surface.mdx) lista todos os tipos com binding e identifica os exclusivos de mundos, enquanto [APIs não expostas](not-exposed.md) reúne os recursos sem binding. As regras de escopo e de proprietário estão detalhadas em [Permissões](../permissions.md), e o módulo de importação `CVR` está documentado em [Funções do host do CVR](cvr-bindings.md).
