---
title: API exposta do UnityEngine
description: Geração e nomenclatura dos bindings do Unity e do TMPro, recursos exclusivos de mundos e limites impostos pelas verificações de acesso e classes de proteção.
tags: [wasm, api, unity]
sourceHash: "5b05b72aa3d9"
---

Quando um script usa um tipo do Unity, a chamada passa por uma classe gerada para registrar bindings. Cada tipo com binding tem uma classe `<Type>Links`, cujos métodos `BindWorld` e `BindProp` registram os bindings em linkers distintos. Os scripts de mundo têm acesso a cerca de 7.100 funções do Unity, enquanto os de avatar e prop têm acesso a cerca de 6.770. A diferença está nos recursos exclusivos de mundos, que incluem a criação de objetos, as operações sobre o estado global, a computação na GPU e a renderização direta. Toda chamada passa por uma verificação de escopo, e as de maior risco passam também por classes de proteção que ajustam os valores aos limites permitidos ou os rejeitam.

Esta página explica como funcionam os bindings. A lista completa de tipos com binding está em [Bindings disponíveis](bindings-surface.mdx).

## Localização das classes que registram bindings [#where-the-binders-live]

| Onde | Namespace (todos em `Assembly-CSharp.dll`) | Conteúdo |
| --- | --- | --- |
| CCK e jogo | `WasmScripting.Bindings.<Namespace>` (por exemplo, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`) | Uma classe gerada por tipo |
| CCK e jogo | `WasmScripting.Bindings.Manual` | `DebugLinks`, `ObjectLinks`, `GameObjectLinks` e `GraphicsBufferLinks`, escritas à mão |
| CCK e jogo | `WasmScripting` | Classes de proteção |
| Só no jogo | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Importações para compatibilidade com o Unity 2022, registradas nos dois linkers. |

O cabeçalho de `WasmScripting.Bindings.RegisterBindings` indica que o código é gerado automaticamente, e a rotina chama todas as classes que registram bindings. O CCK inclui uma cópia para executar scripts no modo de teste do editor, enquanto o cliente usa a cópia incluída no jogo.

## Módulos de importação e nomes das funções [#import-modules-and-names]

Cada módulo de importação WASM que reúne bindings do Unity recebe o nome do namespace .NET correspondente.

| Módulo de importação | Funções (linker de mundos) |
| --- | --- |
| `UnityEngine` | Cerca de 5.200 |
| `TMPro` | 639 |
| `UnityEngine.UI` | 559 |
| `UnityEngine.Rendering` | 248 |
| `UnityEngine.AI` | 224 |
| `UnityEngine.Animations` | 137 |
| `Unity.AI.Navigation` | 71 |
| `UnityEngine.Playables` | 17 |
| `UnityEngine.EventSystems` | 6 |

A contagem inclui as funções geradas na build do jogo, entre elas as [importações de compatibilidade](#compatibility-imports). As classes escritas manualmente acrescentam outras, entre elas `Debug_fn_Log_1` e `Object_fn_Instantiate_1`.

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

O método `BindProp` está vazio nas classes que registram os bindings de `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams` e `AvatarBuilder`. Os bindings escritos manualmente para `GraphicsBuffer.SetData` e `GetData` também são exclusivos de mundos. Como a classe de compatibilidade registra as mesmas funções nos dois linkers, ela restabelece o acesso a dois membros em props. São a sobrecarga de `Graphics.DrawMeshInstanced` com doze argumentos (a que termina em `Camera`, `LightProbeUsage` e `LightProbeProxyVolume`) e `RenderParams.lightProbeProxyVolume`. Para essa sobrecarga de `DrawMeshInstanced` funcionar em um prop, a malha, o material, o bloco de propriedades, a câmera e o volume de sondas precisam pertencer ao conteúdo do próprio prop ou ser nulos. As demais chamadas de `Graphics` e todos os construtores de `RenderParams` usam implementações vazias em props.

## Membros exclusivos de mundos [#world-only-members]

Mesmo nas classes compartilhadas pelos dois linkers, alguns membros ficam de fora do linker de props. É o caso de membros usados para criar objetos, acessar o estado global ou renderizar diretamente.

| Grupo | Membros |
| --- | --- |
| Criação de objetos | `Object.Instantiate` (as quatro sobrecargas) e `GameObject.AddComponent` (binding escrito à mão, `BindWorldOnly`) |
| Criação de objetos | Construtores de `GameObject`, `Material`, `Mesh`, `Texture2D` (todas as sobrecargas, exceto `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer` e `RenderParams`. A classe de compatibilidade registra `new PhysicMaterial(...)` e o construtor de `Texture2D` com oito argumentos nos dois linkers, por isso ambos funcionam em props. |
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

O módulo WASM do CCK foi gerado para o Unity 2022, enquanto o jogo roda no Unity 6, que renomeou vários desses membros ou alterou suas assinaturas. Tanto `RegisterBindings.RegisterWorld` quanto `RegisterBindings.RegisterProp` chamam `WasmScripting.Bindings.Legacy2022.Legacy2022Links.Register` ao final e permitem que os novos registros substituam os anteriores. Assim, as mesmas 134 funções são registradas no linker de mundos e no de props. Essa classe é exclusiva do jogo e tem registro tanto na build public-scripting quanto na public-nightly.

A maioria dessas funções atende a importações que as classes de bindings do Unity 6 não definem e encaminha a chamada para o membro com o novo nome.

| Nome no módulo do CCK | Membro que o jogo usa |
| --- | --- |
| `Rigidbody.velocity`, `ArticulationBody.velocity`, `Rigidbody2D.velocity` | `linearVelocity` |
| `Rigidbody.drag`, `angularDrag` (também em `Rigidbody2D`, `AreaEffector2D` e `PointEffector2D`) | `linearDamping`, `angularDamping` |
| `PhysicMaterial` (construtores e todas as propriedades) | `PhysicsMaterial` |
| `Physics2D.velocityThreshold` (somente leitura) | `Physics2D.bounceThreshold` |

As demais funções encaminham chamadas para os membros de mesmo nome. Entre eles estão `Object.GetInstanceID`, `RaycastHit.colliderInstanceID`, `ColliderHit.instanceID`, `Rigidbody.SetDensity`, `Rigidbody2D.isKinematic`, `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `Light.shape` e `cookieSize`, `ParticleSystem.SetTrails`, `Sprite.GetPhysicsShapeCount` e `GetPhysicsShapePointCount` e `Physics.BakeMesh`. O mesmo vale para os métodos de leitura de `autoSyncTransforms` em `Physics` e `Physics2D`, para as consultas `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc` e `LinecastNonAlloc` de `Physics2D` e para quatro sobrecargas de `RaycastNonAlloc` e duas de `GetRayIntersectionNonAlloc`. Também se incluem `OffMeshLink`, `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner` e `valid`, os membros de `TMP_Text`, `TMP_Asset`, `TMP_FontAsset`, `TMP_SpriteAsset` e `TMP_CharacterInfo` e algumas sobrecargas (`TMP_Text.SetText(string, bool)`, `TMP_Dropdown.OptionData(string, Sprite)`, o construtor de `Texture2D` com oito argumentos e `BaseMeshEffect.ModifyMesh(Mesh)`). `TMP_TextInfo.Clear` e `ClearLineInfo` têm binding, mas só executam a verificação de acesso, sem limpar os dados.

Nove funções substituem bindings que as classes geradas já definem porque o módulo usa assinaturas diferentes. Isso vale para `NavMeshLink.costModifier` (um número inteiro no módulo e um valor de ponto flutuante no Unity 6), para as sobrecargas de `EnableKeyword`, `DisableKeyword` e `SetKeyword` de `CommandBuffer` que recebem um `GlobalKeyword` e para o construtor, `Create`, `name` e `ToString` de `GlobalKeyword`. O módulo representa `GlobalKeyword` por um identificador interno, aceito pelas versões de compatibilidade.

Todas as funções de compatibilidade usam a máscara de proprietário `Any` e as máscaras de escopo habituais. A maioria dos métodos de leitura aceita alvos no escopo `Self` ou `ExternalContent`, enquanto os métodos de escrita e os que alteram o estado exigem `Self`. Algumas leituras também exigem `Self`, entre elas `Object.GetInstanceID`, os métodos de leitura de `hashCode`, `instanceID` e `materialHashCode` em `TMP_Asset`, além de `TMP_FontAsset.version` e `TMP_SpriteAsset.version`. Por isso, uma chamada a `GetInstanceID` em um objeto de outro jogador ou prop lança uma exceção. Em avatares, todas essas funções lançam exceções, como qualquer chamada com verificação de acesso.

## Tópicos relacionados [#related]

A página [Bindings disponíveis](bindings-surface.mdx) lista todos os tipos com binding e identifica os exclusivos de mundos, enquanto [APIs não expostas](not-exposed.md) reúne os recursos sem binding. As regras de escopo e de proprietário estão detalhadas em [Permissões](../permissions.md), e o módulo de importação `CVR` está documentado em [Funções do host do CVR](cvr-bindings.md).
