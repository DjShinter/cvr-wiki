---
title: Referência da API
description: O que um script WASM do CVR pode chamar, como são nomeadas as importações e quais bindings estão disponíveis em scripts de mundos, props e avatares.
tags: [wasm, api, reference]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "a2f8c283798a"
---

Seu script C# chama membros de tipos do Unity e de um pequeno conjunto de tipos do CVR (`CVR.Player`, `CVR.Prop`, `WasmScripting.Networking`, ...). Cada chamada é compilada para uma importação WASM. O jogo resolve a importação pelo linker de mundos, para scripts de mundos, ou pelo linker de props, para scripts de props e avatares. O linker de mundos oferece tudo o que está no linker de props, além de criação de objetos, estado global da renderização e da física, computação na GPU, `Input` e as APIs World, WorldSettings, WorldPermissions e FileStorage.

Esta seção descreve o CCK 4.0.3-Preview.2-WASM (módulo WASM 0.0.86) com a build public-scripting de 2026-11-28 (build 27001621) do jogo.

## Páginas desta seção

| Página | O que você encontra |
| --- | --- |
| [Bindings disponíveis](bindings-surface.mdx) | Todos os tipos do Unity com binding, por namespace, com disponibilidade em mundos e props |
| [Funções do host do CVR](cvr-bindings.md) | Todas as importações do módulo `CVR`, agrupadas por API, com as verificações de acesso |
| [LocalPlayer.CharacterController](character-controller.md) | Movimento, gravidade, salto e teletransporte do jogador local |
| [API exposta do UnityEngine](unity-surface.md) | Guia prático dos tipos do Unity que você vai usar com mais frequência |
| [APIs não expostas](not-exposed.md) | O que fica fora da sandbox e quais alternativas você pode usar |
| [Atributos disponíveis](available-attributes.md) | Atributos que as ferramentas de compilação WASM reconhecem |
| [BufferReader e BufferWriter](buffer-reader-writer.md) | Funções auxiliares para empacotar dados binários em mensagens de rede e arquivos |
| [Entrada do CVR](cvr-input.md) | Leitura e substituição da entrada do jogador local com `CVR.CVRInput` |
| [Câmeras do CVR](cvr-camera.md) | Implementações vazias de `CVR.CVRCamera` e a situação delas nesta build |
| [Configurações do mundo](world-settings.md) | Visibilidade local de props e jogadores com `CVR.WorldSettings` |

## Como uma chamada chega ao jogo

```mermaid
flowchart LR
  script["Your C# call"] --> imp["WASM import"] --> host["Linker delegate<br/>and access check"] --> call["Unity or CVR"]
```

Seu script é compilado com os adaptadores do módulo WASM do CCK. Eles convertem o acesso a cada membro do Unity ou do CVR em uma importação WASM, como a do módulo `UnityEngine` com o nome `Transform_set_position_1`. No jogo, um delegate do host no linker de mundos ou de props atende à chamada, executa `WasmAccessManager.CheckAccess` (proprietário, escopo e escopo do alvo) e então faz a chamada ao Unity ou ao CVR.

Os adaptadores vêm no módulo WASM que o CCK baixa na hora da build. Do lado do host, a implementação de cada tipo é gerada em uma classe `WasmScripting.Bindings.<Namespace>.<Type>Links` (por exemplo, `WasmScripting.Bindings.UnityEngine.TransformLinks`) em `Assembly-CSharp.dll`. Tanto o CCK quanto o jogo têm uma cópia. Alguns bindings do Unity são escritos à mão em `WasmScripting.Bindings.Manual`. As APIs do CVR ficam em classes que registram bindings, como `WasmScripting.PlayerBindings`.

## Nomes das importações

Cada importação fica em um módulo WASM que leva o nome do namespace C# do tipo exposto. Os módulos são `UnityEngine`, `UnityEngine.AI`, `UnityEngine.Animations`, `UnityEngine.EventSystems`, `UnityEngine.Playables`, `UnityEngine.Rendering`, `UnityEngine.UI`, `Unity.AI.Navigation`, `TMPro` e, para as APIs do CVR, `CVR`. Os nomes das importações seguem este padrão.

| Padrão | Exemplo | Significado |
| --- | --- | --- |
| `<Type>_fn_<Method>_<n>` | `Player_fn_GetUserId_1` | Método, com as sobrecargas numeradas por `<n>` |
| `<Type>_get_<Property>_<n>` | `World_get_Name_1` | Método de consulta de uma propriedade |
| `<Type>_set_<Property>_<n>` | `Transform_set_position_1` | Método de escrita de uma propriedade |
| `<Type>_ctor_<n>` | `GameObject_ctor_1` | Construtor |

Tipos aninhados usam um sublinhado (`ParticleSystem_MainModule`). Os adaptadores geram esses nomes para você. Eles só aparecem quando você lê um log de build, uma mensagem de falha de execução ou os [dados dos bindings](bindings-surface.mdx).

## Linker de mundos e linker de props

Na inicialização, `WasmManager` cria dois objetos `Linker` em um único `Engine` compartilhado. `BindingManager.BindWorld` registra os bindings do linker de mundos, e `BindingManager.BindProp` registra os do linker de props. Quando o conteúdo é carregado, `WasmScriptingBridge` instancia o módulo do mundo com `WasmManager.WorldLinker` e os módulos de avatares e props com `WasmManager.PropLinker`.

| Grupo de bindings | Scripts de mundos | Scripts de props | Scripts de avatares |
| --- | --- | --- | --- |
| Bindings gerados do Unity (a maioria dos tipos) | Sim | Sim, sujeito à verificação de acesso | Lança exceção (veja a observação abaixo) |
| `Input`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `AvatarBuilder`, os construtores de `RenderParams` e todas as chamadas de `Graphics` | Sim | Não (implementações vazias) | Não (implementações vazias) |
| Membros exclusivos de mundos em tipos compartilhados (construtores de objetos, métodos de escrita de estado global e renderização direta) | Sim | Não (implementações vazias) | Não (implementações vazias) |
| `Object.Instantiate`, `GameObject.AddComponent` (manuais) | Sim | Não (implementações vazias) | Não (implementações vazias) |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError` (manuais, sem verificação de acesso) | Sim | Sim | Sim |
| `Object.Destroy`, `GameObject.GetComponent*` (manuais) | Sim | Sim, sujeito à verificação de acesso | Lança exceção |
| `CVR`: Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop, WasmUtils | Sim | Sim | Sim (veja a observação abaixo) |
| `CVR`: World, WorldSettings, WorldPermissions, FileStorage | Sim (todo membro de `World` lança `NotImplementedException`) | Não (implementações vazias) | Não (implementações vazias) |

Entre os tipos compartilhados, os membros exclusivos de mundos são os do Unity que criam objetos ou alteram o estado global. Alguns exemplos são `new GameObject()`, `new Material()`, `new Mesh()`, `new Texture2D()`, `new RenderTexture()`, `new AnimationClip()`, `RenderTexture.GetTemporary`, `Sprite.Create`, todos os métodos de escrita de `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, os métodos de escrita das configurações de sombras em `QualitySettings`, `NavMesh.AddNavMeshData`, `NavMeshSurface.BuildNavMesh`, `Camera.Render` e os métodos de buffer de comandos. [Bindings disponíveis](bindings-surface.mdx) lista esses membros por tipo.

Um módulo de prop ou avatar que importa uma função exclusiva de mundos ainda carrega. Antes de instanciar o módulo, `WasmVM.FillNonLinkedWithEmptyStubs` fornece uma implementação vazia para cada importação que o linker não resolveu. Ela zera o resultado, de modo que a chamada termina sem efeito e sem lançar exceção. Ela retorna `0`, `false`, uma estrutura zerada ou uma string vazia. Tome cuidado com chamadas que retornam objetos. O módulo recebe o identificador interno `0` e o trata como um objeto diferente de nulo, pois só `-1` representa nulo. Assim, o resultado passa na verificação de nulidade mesmo sem representar o objeto que você pediu.

Nesta build do jogo, `CVRScriptContext` só reconhece raízes `CVRSpawnable` (Prop) e `CVRWorld` (World). Por isso, a raiz de um avatar recebe `None` tanto no contexto de objeto quanto no contexto de proprietário. `CheckAccess` exige que a máscara de proprietário tenha pelo menos um bit em comum com o contexto de proprietário do script, e `None` não tem nenhum bit em comum com a máscara. Assim, todo binding com verificação de acesso lança `WasmAccessDeniedException` em scripts de avatar, mesmo quando a verificação aceita qualquer alvo. Isso inclui todos os membros do Unity, com exceção de `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.GetHashCode` e `Object.ToString`, e todos os métodos do CVR que alteram o estado. Membros que dispensam a verificação continuam funcionando. São eles os métodos de consulta de `Player`, `Avatar`, `AvatarPoint`, `Prop` e `Portal`, os métodos de consulta de `LocalPlayer.CharacterController`, `Networking.SendMessage` e as outras chamadas de `Networking`, além de `WasmUtils.GetOwnerContext`. Cerca de 137 membros com bindings funcionam em avatares, e a [Referência de tipos](types/) identifica cada um. Código que dispensa chamadas ao host, como os cálculos com `Vector3`, `Quaternion` e `Mathf`, roda dentro do módulo e funciona em qualquer conteúdo.

## Verificações de acesso

`CheckAccess` recebe três argumentos. São eles a máscara de proprietário exigida, a máscara de escopo exigida e o escopo do objeto alvo. A própria divisão entre linkers já trata o contexto de objeto, que por isso fica fora da verificação.

| Dimensão | Valores | Origem |
| --- | --- | --- |
| Proprietário | `Self`, `Other`, `Any` | Em props, `Self` no cliente de quem colocou o prop na cena e `Other` nos demais. Em mundos, `Any`. Em avatares, `None` |
| Escopo | `Self`, `ExternalContent`, `GameInternal`, `Any` | Por identificador interno, `Self` para o seu próprio conteúdo, `ExternalContent` fora dele e `None` para recursos de prefab |

Em geral, os métodos de consulta do Unity exigem o escopo `Self | ExternalContent`, e os métodos de escrita exigem `Self`. Assim, você pode ler dados de conteúdo alheio e só pode alterar o seu. Membros estáticos e membros de tipos por valor costumam dispensar um objeto alvo. A verificação deles testa apenas o contexto de proprietário, então passa em scripts de mundos e props e lança exceção em avatares. Nas páginas de tipos, esses membros aparecem como “qualquer alvo”. Veja [Permissões](../permissions.md).

## Como ler as tabelas

| Coluna | Significado |
| --- | --- |
| Importação | O nome no módulo `CVR`, sem o prefixo do módulo. |
| Proprietário / Escopo | As máscaras passadas a `CheckAccess`. O valor `none` indica que o binding dispensa `CheckAccess`. |

As assinaturas usam tipos WASM. `i32` é um valor de 32 bits, também usado para ponteiros e comprimentos na memória do módulo. `i64` é um valor de 64 bits, usado para identificadores internos de objetos. `f32` e `f64` são valores de ponto flutuante.

## Identificadores internos e memória

Objetos do host passam para o módulo como identificadores internos de 64 bits. Cada identificador guarda um índice de slot nos 32 bits menos significativos e uma versão nos 32 bits mais significativos. A tabela que associa os identificadores aos objetos fica em `WasmAccessManager`.

Trate o identificador interno como um valor opaco, sem fazer cálculos com ele nem salvá-lo para uso posterior. Quando o slot é liberado, a versão muda. Se você usar o identificador antigo, a chamada lança `WasmInvalidHandleException` (“Handle ... is stale”). `-1` representa um identificador interno nulo.

Para resultados de tamanho variável, como strings e arrays, o host chama a função exportada pelo módulo `scripting_alloc(size)`, grava no buffer retornado e devolve um ponteiro e um comprimento. O host lança exceções no módulo por meio de `scripting_raise_exception`, então você pode capturá-las em C# com `try` e `catch`.

## Código-fonte

| Tipo | Membros relevantes |
| --- | --- |
| `WasmScripting.BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `WasmManager` | `WorldLinker`, `PropLinker`. |
| `WasmScriptingBridge` | Define qual linker cada tipo de conteúdo usa. |
| `CVRScriptContext` | Determina os contextos de objeto e de proprietário. |
| `WasmAccessManager` | Identificadores internos, resolução de escopo, `CheckAccess`. |
| `RegisterBindings` | `RegisterWorld` e `RegisterProp`. |

## Veja também

Consulte [Arquitetura](../architecture.md), [Permissões](../permissions.md) e [Limites](../limits.md).
