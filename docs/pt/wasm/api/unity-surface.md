---
title: API exposta do UnityEngine
description: "API do Unity em scripts WASM do ChilloutVR: membros exclusivos de mundos, limites de segurança de texturas, shaders, física e áudio e nomes do Unity 2022."
tags: [wasm, api, unity]
sourceHash: "0dd4bb909fad"
---

O script usa a API normal do Unity, com `UnityEngine`, `UnityEngine.UI`, `TMPro`, `UnityEngine.AI`, `Unity.AI.Navigation`, `UnityEngine.Animations`, `UnityEngine.Rendering`, `UnityEngine.Playables` e `UnityEngine.EventSystems`. A maior parte da API funciona da mesma forma que no Unity. Esta página trata das diferenças, incluindo quais objetos podem ser alterados, quais recursos são exclusivos de scripts de mundo, os limites que o jogo impõe a algumas chamadas e os nomes de versões anteriores do Unity que precisam ser usados no código. [Bindings disponíveis](bindings-surface.mdx) lista todos os membros com binding, e cada tipo tem uma página na [Referência de tipos](/wasm/api/types/).

## Leitura e alteração de objetos [#reading-and-changing-objects]

Os membros que consultam valores (acessores de leitura e métodos que apenas retornam algo) aceitam tanto o conteúdo do próprio script quanto outros conteúdos da cena. Os membros que fazem alterações (acessores de escrita e métodos como `SetActive`, `AddForce` ou `Play`) exigem que o objeto pertença ao conteúdo do script. Os objetos passados como argumentos seguem a mesma regra, então `renderer.sharedMaterial = material` exige que o renderizador e o material pertençam ao mesmo conteúdo que o script. Membros estáticos como `Physics.Raycast`, `Time.time` ou `Camera.main` não têm um alvo e funcionam em qualquer script de mundo ou prop. A [Referência da API](index.md#your-own-content) explica o que conta como conteúdo próprio.

Os assets referenciados pelos campos do script (materiais, malhas, texturas e clipes de áudio) contam como conteúdo próprio. Um asset obtido de outro objeto pertence ao conteúdo daquele objeto. Por exemplo, um material obtido do renderizador de outro prop pertence a outro conteúdo, então é possível consultar suas propriedades, mas não alterá-lo nem atribuí-lo aos renderizadores do próprio conteúdo.

Uma chamada recusada lança uma exceção com uma mensagem como `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Na build atual do jogo, em scripts de avatar todo membro sujeito a uma verificação de acesso lança uma exceção, inclusive na leitura. Apenas `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.ToString` e `Object.GetHashCode` funcionam nesses scripts.

### Objetos retornados em raycasts e consultas de sobreposição [#objects-returned-by-raycasts-and-overlaps]

`Physics.Raycast`, `OverlapSphere` e as demais consultas podem retornar colliders de jogadores, avatares, outros props e do próprio jogo. É possível consultar o `transform`, `gameObject`, `parent` ou `position` desse collider independentemente de quem seja o proprietário. A chamada lança uma exceção ao tentar alterá-lo (por pertencer a outro conteúdo) ou caso o objeto tenha sido destruído desde a consulta. Verifique `WasmUtils.GetScopeContext(hit.collider)` antes de alterar qualquer objeto atingido. O [Guia de scripts para props](../prop-scripting.md) contém um exemplo completo de raycast.

## Tipos exclusivos de mundos [#world-only-types]

Todos os membros destes tipos funcionam exclusivamente em scripts de mundo. Em props e avatares, eles compilam e não têm efeito.

| Tipo | Função |
| --- | --- |
| `Input` | Leitura do teclado, mouse e botões (veja [Entrada](#input)) |
| `ComputeBuffer`, `ComputeShader`, `GraphicsBuffer` | Buffers da GPU e disparo de tarefas de computação, incluindo `GraphicsBuffer.SetData` e `GetData` |
| `AvatarBuilder` | `BuildHumanAvatar` e `BuildGenericAvatar` |
| `Graphics` | Desenho direto e `Blit`. Uma sobrecarga também funciona em props, a de doze argumentos de `DrawMeshInstanced` que termina em `Camera`, `LightProbeUsage`, `LightProbeProxyVolume`. Em um prop, ela exige que a malha, o material, o bloco de propriedades, a câmera e o volume de sondas pertençam ao conteúdo do script ou sejam `null` |
| `RenderParams` | Todos os construtores e propriedades, exceto `lightProbeProxyVolume`, que pode ser usada em props |

## Membros exclusivos de mundos [#world-only-members]

Estes membros de tipos compartilhados funcionam exclusivamente em scripts de mundo. Eles criam objetos, alteram o estado compartilhado pela instância inteira ou fazem a renderização direta. Em props e avatares, eles compilam e não têm efeito.

| Grupo | Membros |
| --- | --- |
| Criação de objetos | `Object.Instantiate` (todas as sobrecargas) e `GameObject.AddComponent` |
| Criação de objetos | Construtores de `GameObject`, `Material`, `Mesh`, `Texture2D` (todas as sobrecargas, exceto `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer`, `RenderParams` |
| Criação de objetos | `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` e `ReleaseTemporary`, `Texture2D.PackTextures`, `Collider2D.CreateMesh` |
| Estado compartilhado | Todos os acessores de escrita de `RenderSettings` (névoa, luz ambiente, skybox, sol, reflexos) |
| Estado compartilhado | `Shader.SetGlobal*` |
| Estado compartilhado | `Physics.gravity`, `Physics2D.gravity`, `Physics2D.SetLayerCollisionMask` |
| Estado compartilhado | `Time.timeScale`, `Random.InitState` |
| Estado compartilhado | `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split` |
| Estado compartilhado | `NavMesh.AddNavMeshData`, `AddLink`, `RemoveNavMeshData`, `RemoveLink`, `RemoveAllNavMeshData`, `CreateSettings`, `RemoveSettings`, `SetAreaCost`, `CalculateTriangulation` e o acessor de escrita de `avoidancePredictionTime` |
| Estado compartilhado | `NavMeshSurface.BuildNavMesh`, `UpdateNavMesh`, `AddData`, `RemoveData` |
| Estado compartilhado | `Canvas.ForceUpdateCanvases`, `ParticleSystem.SetMaximumPreMappedBufferCounts` |
| Renderização direta | `Camera.Render`, `RenderWithShader`, `RenderToCubemap`, `RenderDontRestore`, `SetTargetBuffers`, `SetupCurrent`, `CopyFrom` e `AddCommandBuffer`, `AddCommandBufferAsync`, `RemoveCommandBuffer`, `RemoveCommandBuffers`, `GetCommandBuffers` |
| Renderização direta | `ReflectionProbe.RenderProbe`, `BlendCubemap`, `UpdateCachedState` |
| Renderização direta | `Texture2D.ReadPixels` |
| Configurações de áudio | Os acessores de escrita de `AudioSource.priority` e `AudioSource.spatialize` |

A leitura dessas propriedades ainda funciona em props, por exemplo `RenderSettings.fogColor`, `Time.timeScale` ou `AudioSource.priority`. Apenas a escrita é exclusiva de mundos. Dois membros com os nomes antigos do Unity 2022 funcionam em props, apesar de pertencerem a um grupo exclusivo de mundos, `new PhysicMaterial(...)` e o construtor de oito argumentos de `Texture2D`. Construtores de valores, como `new MaterialPropertyBlock()`, `new Gradient()` ou `new Keyframe(...)`, também funcionam em props.

`AudioSource.SetSpatializerFloat` não tem efeito em nenhum tipo de conteúdo e retorna `false` (veja [APIs não expostas](not-exposed.md#in-the-module-but-not-callable)).

## Limites e regras de segurança [#limits-and-safety-rules]

O jogo verifica os valores de algumas chamadas ou os ajusta ao intervalo permitido. Valores fora dos limites fazem a chamada lançar uma exceção com a mensagem indicada (o jogo a registra como `InvalidOperationException` no log) ou são ajustados sem aviso.

| Área | Regra | Consequência ao exceder os limites |
| --- | --- | --- |
| Tamanho da textura | Largura, altura e profundidade de 1 a 16384, no máximo 1 GiB por textura ou textura de renderização (incluindo a cadeia de mipmaps) | Lança `Texture dimensions are out of range: ...`, `Texture size is too large to be constructed at runtime: ...` ou, para uma textura de renderização, `RenderTexture size is too large: ...` |
| Texturas não inicializadas | `createUninitialized: true` é recusado | Lança `Uninitialized texture creation is not allowed ...` |
| Variáveis globais de shader | `Shader.SetGlobal*` só aceita um ID obtido com `Shader.PropertyToID` para um nome que começa com `_CCK`, `_AudioTexture` ou `_Udon`. Existem apenas as sobrecargas que recebem um ID | Lança `Global shader properties must use an id returned by Shader.PropertyToID for a name starting with _CCK/_AudioTexture/_Udon.` |
| Gravidade | `Physics.gravity` e `Physics2D.gravity` precisam ser valores finitos com magnitude de no máximo 1000 | Lança `Physics.gravity magnitude is capped at 1000.` ou `Physics.gravity must be a finite number.` (`Physics2D.gravity magnitude is capped at 1000.` e `Physics2D.gravity must be a finite number.` para `Physics2D.gravity`) |
| Sombras | `QualitySettings.shadowDistance` é limitado ao intervalo de 0 a 10000 e as divisões das cascatas, ao intervalo de 0 a 1 | Valor ajustado |
| Camadas e áreas | Camadas de `Physics2D.SetLayerCollisionMask` e áreas de `NavMesh.SetAreaCost` de 0 a 31 | Lança `Layer index must be 0..31.` ou `Area index must be 0..31.` |
| NavMesh | `NavMesh.avoidancePredictionTime` é limitado ao intervalo de 0 a 60. `NavMesh.RemoveSettings` só remove configurações de agentes criadas pelo próprio mundo | Valor ajustado ou lança `Only agent settings created by this world's scripts can be removed.` |
| Luzes | `Light.cullingMask` exclui as camadas 13, 14 e 15, reservadas pelo jogo | Esses bits são zerados |
| Clipes de áudio | `AudioClip.Create` exige de 1 a 8 canais, de 1000 a 192000 Hz e no máximo 48.000.000 de amostras somando todos os canais | Lança `AudioClip.Create: invalid length/channels/frequency.` ou `... clip is too large to be created at runtime.` |

`AudioSource.PlayClipAtPoint` reproduz o clipe com áudio inteiramente 3D, volume limitado ao intervalo de 0 a 1 e pela saída de efeitos sonoros do mundo. O jogo configura a prioridade e a espacialização como faz com o áudio de mundo ou de prop, conforme o tipo de script que iniciou a reprodução. Um `AudioSource` adicionado por um script de mundo com `AddComponent` também usa a saída de efeitos sonoros do mundo.

Este script de mundo altera uma variável global de shader que qualquer material do mundo pode ler como `_CCKPulse`:

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class GlobalPulse : WasmBehaviour
{
    int pulseId;

    void Start()
    {
        // Only ids from Shader.PropertyToID for names starting with _CCK, _AudioTexture or _Udon are accepted.
        pulseId = Shader.PropertyToID("_CCKPulse");
    }

    void Update()
    {
        Shader.SetGlobalFloat(pulseId, Mathf.Sin(Time.time) * 0.5f + 0.5f);
    }
}
```

## Restauração do estado ao descarregar o mundo [#what-resets-when-the-world-unloads]

Quando o jogador sai do mundo, o jogo restaura o estado compartilhado para evitar que as alterações afetem o próximo mundo. `Time.timeScale` volta a 1, a gravidade volta a `(0, -9.81, 0)` em 3D e 2D, todas as máscaras de colisão de camadas 2D voltam a incluir todas as camadas e a distância das sombras volta a 50, com quatro cascatas e as divisões padrão. As variáveis globais de shader definidas pelos scripts são limpas, as texturas de renderização temporárias que ainda não foram liberadas são liberadas e os dados, ligações e configurações de agentes da NavMesh adicionados pelos scripts são removidos. As configurações de movimento do jogador local também são restauradas, veja [LocalPlayer.CharacterController](character-controller.md). Dentro do mundo, nada é restaurado automaticamente, então restaure as configurações pelo script ao terminar a cena programada.

## Entrada [#input]

`UnityEngine.Input` (`GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` e os demais membros) funciona exclusivamente em scripts de mundo. Na build atual do jogo, nada bloqueia essas leituras, então uma tecla pressionada pelo jogador enquanto usa um menu também chega ao script. Se isso afetar a interação, ignore as teclas enquanto a interface do próprio script não estiver em uso. `Input` não fornece informações úteis sobre os controles de VR e está totalmente indisponível em props e avatares. Por isso, [CVR Input](cvr-input.md) costuma ser a melhor opção.

## Nomes do Unity 2022 [#unity-2022-names]

O módulo WASM do CCK foi criado com base no Unity 2022, enquanto o jogo usa o Unity 6, no qual vários membros mudaram de nome. O script precisa usar os nomes do Unity 2022, que o jogo encaminha aos membros do Unity 6. Eles funcionam em mundos e props com as regras habituais de conteúdo próprio e lançam exceções em avatares, como todos os membros sujeitos a verificações.

| Nome a usar no código | Membro correspondente no jogo |
| --- | --- |
| `Rigidbody.velocity`, `ArticulationBody.velocity`, `Rigidbody2D.velocity` | `linearVelocity` |
| `Rigidbody.drag`, `angularDrag` e os mesmos membros de `Rigidbody2D`, `AreaEffector2D` e `PointEffector2D` | `linearDamping`, `angularDamping` |
| `PhysicMaterial`, seus construtores e todas as propriedades | `PhysicsMaterial` |
| `Physics2D.velocityThreshold` (somente leitura) | `Physics2D.bounceThreshold` |

Os seguintes membros também funcionam na forma de 2022: `Object.GetInstanceID`, `RaycastHit.colliderInstanceID`, `ColliderHit.instanceID`, `Rigidbody.SetDensity`, `Rigidbody2D.isKinematic`, `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `Light.shape` e `cookieSize`, `ParticleSystem.SetTrails`, `Sprite.GetPhysicsShapeCount` e `GetPhysicsShapePointCount`, `Physics.BakeMesh`, os acessores de leitura de `Physics` e `Physics2D` para `autoSyncTransforms`, as consultas de `Physics2D` `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc`, `LinecastNonAlloc`, `RaycastNonAlloc` e `GetRayIntersectionNonAlloc`, `OffMeshLink`, `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner` e `valid`, `NavMeshLink.costModifier` (um `int` no script), o construtor de `GlobalKeyword`, `Create`, `name` e `ToString` e os métodos de palavras-chave de `CommandBuffer` que recebem esse tipo, os membros de `TMP_Text`, `TMP_Asset`, `TMP_FontAsset`, `TMP_SpriteAsset` e `TMP_CharacterInfo` como `TMP_Text.enableWordWrapping` e `enableKerning`, e as sobrecargas `TMP_Text.SetText(string, bool)`, `TMP_Dropdown.OptionData(string, Sprite)`, `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)` e `BaseMeshEffect.ModifyMesh(Mesh)`.

| Situação | Resultado |
| --- | --- |
| Uso de um nome do Unity 6, como `linearVelocity`, `linearDamping`, `textWrappingMode` ou `PhysicsMaterial` | A compilação falha, pois o módulo não tem esse membro |
| `Object.GetInstanceID`, os acessores de leitura de `TMP_Asset` `hashCode`, `instanceID` e `materialHashCode`, `TMP_FontAsset.version` ou `TMP_SpriteAsset.version` em outros conteúdos | Lança uma exceção, pois essas leituras exigem conteúdo próprio. Compare os objetos com `==` ou use `GetHashCode()` |
| `TMP_TextInfo.Clear` ou `ClearLineInfo` | São executados, mas não limpam nada |

## Tópicos relacionados [#related]

[Bindings disponíveis](bindings-surface.mdx) lista todos os tipos e membros com binding, [APIs não expostas](not-exposed.md) apresenta os recursos ausentes e a [API do CVR](cvr-bindings.md) documenta os tipos do ChilloutVR.
