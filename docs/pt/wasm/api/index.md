---
title: Referência da API
description: APIs acessíveis a scripts WASM do CVR, convenções para os nomes das importações e diferenças entre os bindings de mundos, props e avatares.
tags: [wasm, api, reference]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "6a68d70e660f"
---

Um script em C# pode chamar membros de tipos do Unity e de um pequeno conjunto de tipos do CVR (`CVR.Player`, `CVR.Prop`, `WasmScripting.Networking`, ...). Na compilação, cada chamada se torna uma importação WASM, que o jogo resolve pelo linker de mundos ou, no caso de props e avatares, pelo linker de props. O linker de mundos inclui tudo o que o linker de props oferece e também dá acesso à criação de objetos, ao estado global da renderização e da física, à computação na GPU, a `Input` e às APIs World, WorldSettings, WorldPermissions e FileStorage.

Esta referência descreve o CCK 4.0.3-Preview.2-WASM, com o módulo WASM 0.0.86, em conjunto com a build 27217775 do jogo, publicada na branch public-scripting em 2026-12-08 e correspondente à versão estável 2026.4.0 com suporte a scripts.

## Páginas desta seção [#pages-in-this-section]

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

## Caminho das chamadas até o jogo [#how-a-call-reaches-the-game]

```mermaid
flowchart LR
  script["Your C# call"] --> imp["WASM import"] --> host["Linker delegate<br/>and access check"] --> call["Unity or CVR"]
```

Na compilação do script, os adaptadores do módulo WASM do CCK convertem cada acesso a um membro do Unity ou do CVR em uma importação WASM. Uma dessas importações fica no módulo `UnityEngine` e tem o nome `Transform_set_position_1`. No jogo, um delegate do host registrado no linker de mundos ou no de props atende à importação e executa `WasmAccessManager.CheckAccess` com o proprietário, o escopo e o escopo do alvo antes de chamar o membro correspondente do Unity ou do CVR.

O CCK baixa durante a build o módulo WASM que contém os adaptadores usados pelo script. Para o host, é gerada uma classe `WasmScripting.Bindings.<Namespace>.<Type>Links` por tipo, como `WasmScripting.Bindings.UnityEngine.TransformLinks`, em `Assembly-CSharp.dll`, e tanto o CCK quanto o jogo incluem uma cópia. Alguns bindings do Unity são escritos manualmente em `WasmScripting.Bindings.Manual`, enquanto os bindings das APIs do CVR são registrados por classes como `WasmScripting.PlayerBindings`.

## Nomes das importações [#import-naming]

O nome do módulo WASM de cada importação corresponde ao namespace C# do tipo que tem binding. Os módulos são `UnityEngine`, `UnityEngine.AI`, `UnityEngine.Animations`, `UnityEngine.EventSystems`, `UnityEngine.Playables`, `UnityEngine.Rendering`, `UnityEngine.UI`, `Unity.AI.Navigation`, `TMPro` e, para as APIs do CVR, `CVR`. A tabela mostra como se forma o nome de cada importação.

| Padrão | Exemplo | Significado |
| --- | --- | --- |
| `<Type>_fn_<Method>_<n>` | `Player_fn_GetUserId_1` | Método, com as sobrecargas numeradas por `<n>` |
| `<Type>_get_<Property>_<n>` | `World_get_Name_1` | Método de consulta de uma propriedade |
| `<Type>_set_<Property>_<n>` | `Transform_set_position_1` | Método de escrita de uma propriedade |
| `<Type>_ctor_<n>` | `GameObject_ctor_1` | Construtor |

Quando o tipo é aninhado, o nome usa um sublinhado para separar os tipos (`ParticleSystem_MainModule`). Os adaptadores geram esses nomes automaticamente, por isso eles só aparecem no log da build, nas mensagens de interrupção do WASM ou nos [dados dos bindings](bindings-surface.mdx).

## Linker de mundos e linker de props [#world-linker-versus-prop-linker]

Na inicialização, `WasmManager` cria dois objetos `Linker` que compartilham um `Engine`. O registro dos bindings fica a cargo de `BindingManager.BindWorld` para o linker de mundos e de `BindingManager.BindProp` para o de props. Ao carregar o conteúdo, o jogo usa `WasmScriptingBridge` para instanciar o módulo do mundo com `WasmManager.WorldLinker` e cada módulo de avatar ou prop com `WasmManager.PropLinker`.

| Grupo de bindings | Scripts de mundos | Scripts de props | Scripts de avatares |
| --- | --- | --- | --- |
| Bindings gerados do Unity (a maioria dos tipos) | Sim | Sim, sujeito à verificação de acesso | Lança exceção (veja a observação abaixo) |
| `Input`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `AvatarBuilder`, os construtores de `RenderParams` e todas as chamadas de `Graphics`, exceto a sobrecarga de `DrawMeshInstanced` com doze argumentos | Sim | Não (implementações vazias) | Não (implementações vazias) |
| Membros exclusivos de mundos em tipos compartilhados (construtores de objetos, métodos de escrita de estado global e renderização direta) | Sim | Não (implementações vazias) | Não (implementações vazias) |
| `Object.Instantiate`, `GameObject.AddComponent` (manuais) | Sim | Não (implementações vazias) | Não (implementações vazias) |
| Importações para compatibilidade com o Unity 2022 (`Rigidbody.velocity`, `drag`, `PhysicMaterial`, `Object.GetInstanceID` e outras, descritas em [Importações para compatibilidade com o Unity 2022](unity-surface.md#compatibility-imports)) | Sim | Sim, sujeito à verificação de acesso | Lança exceção |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError` (manuais, sem verificação de acesso) | Sim | Sim | Sim |
| `Object.Destroy`, `GameObject.GetComponent*` (manuais) | Sim | Sim, sujeito à verificação de acesso | Lança exceção |
| `CVR`: Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop, WasmUtils | Sim | Sim | Sim (veja a observação abaixo) |
| `CVR`: World, WorldSettings, WorldPermissions, FileStorage | Sim (todo membro de `World` lança `NotImplementedException`) | Não (implementações vazias) | Não (implementações vazias) |

Nos tipos compartilhados, só o linker de mundos disponibiliza os membros do Unity que criam objetos ou alteram o estado global. Entre eles estão `new GameObject()`, `new Material()`, `new Mesh()`, `new Texture2D()` (com exceção de uma sobrecarga), `new RenderTexture()`, `new AnimationClip()`, `RenderTexture.GetTemporary`, `Sprite.Create`, todos os métodos de escrita de `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, os métodos que ajustam as sombras em `QualitySettings`, `NavMesh.AddNavMeshData`, `NavMeshSurface.BuildNavMesh`, `Camera.Render` e os métodos que operam sobre buffers de comandos. A página [Bindings disponíveis](bindings-surface.mdx) reúne esses membros por tipo.

O jogo consegue carregar um módulo de prop ou avatar mesmo quando ele importa uma função exclusiva de mundos. Antes de instanciar o módulo, `WasmVM.FillNonLinkedWithEmptyStubs` fornece uma implementação vazia para cada importação que o linker não resolve. Como essa implementação zera o resultado, a chamada não tem efeito nem lança exceção e retorna `0`, `false`, uma estrutura zerada ou uma string vazia. Nas chamadas que retornam objetos, o módulo recebe o identificador interno `0` e o trata como um objeto não nulo, pois apenas `-1` representa nulo. Por isso, a verificação de nulidade passa mesmo quando o resultado não representa o objeto solicitado.

Nesta build do jogo, `CVRScriptContext` só reconhece raízes `CVRSpawnable` (Prop) e `CVRWorld` (World), de modo que a raiz de um avatar recebe `None` tanto no contexto de objeto quanto no de proprietário. Como `CheckAccess` exige que a máscara de proprietário e o contexto de proprietário do script tenham pelo menos um bit em comum, `None` nunca passa nessa verificação. Por isso, em scripts de avatares, qualquer binding que verifique o acesso lança `WasmAccessDeniedException`, mesmo que aceite qualquer alvo. A regra abrange todos os membros do Unity, exceto `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.GetHashCode` e `Object.ToString`, e todos os métodos do CVR que alteram o estado. Continuam disponíveis os membros que dispensam a verificação, entre eles os métodos de consulta de `Player`, `Avatar`, `AvatarPoint`, `Prop` e `Portal`, os métodos de consulta de `LocalPlayer.CharacterController`, `Networking.SendMessage` e as demais chamadas de `Networking`, além de `WasmUtils.GetOwnerContext`. A [Referência de tipos](types/) identifica cada um dos cerca de 137 membros com binding que funcionam em avatares. O código que dispensa chamadas ao host, como os cálculos com `Vector3`, `Quaternion` e `Mathf`, é executado dentro do módulo e funciona em qualquer tipo de conteúdo.

## Verificações de acesso [#access-checks]

`CheckAccess` recebe a máscara de proprietário exigida, a máscara de escopo exigida e o escopo do objeto alvo. O contexto de objeto fica fora da verificação porque a divisão entre os dois linkers já cumpre essa função.

| Dimensão | Valores | Origem |
| --- | --- | --- |
| Proprietário | `Self`, `Other`, `Any` | Em props, `Self` no cliente de quem colocou o prop na cena e `Other` nos demais. Em mundos, `Any`. Em avatares, `None` |
| Escopo | `Self`, `ExternalContent`, `GameInternal`, `Any` | Por identificador interno, `Self` para o seu próprio conteúdo, `ExternalContent` fora dele e `None` para recursos de prefab |

Em geral, os métodos de consulta do Unity exigem o escopo `Self | ExternalContent`, enquanto os métodos de escrita exigem `Self`. Assim, o script pode ler dados de outros conteúdos, mas só pode alterar o conteúdo ao qual pertence. Como membros estáticos e membros de tipos por valor geralmente dispensam um objeto alvo, basta verificar o contexto de proprietário. A verificação passa em qualquer script de mundo ou prop e lança uma exceção em scripts de avatares. As páginas de tipos identificam esses membros como “qualquer alvo”. Consulte [Permissões](../permissions.md).

## Convenções das tabelas [#reading-the-tables]

| Coluna | Significado |
| --- | --- |
| Importação | O nome no módulo `CVR`, sem o prefixo do módulo. |
| Proprietário / Escopo | As máscaras passadas a `CheckAccess`. O valor `none` indica que o binding dispensa `CheckAccess`. |

Nas assinaturas, os tipos são os do WASM. O tipo `i32` representa valores de 32 bits e também é usado para ponteiros e comprimentos na memória do módulo. O tipo `i64` representa valores de 64 bits e é usado para identificadores internos de objetos. Os tipos `f32` e `f64` representam valores de ponto flutuante.

## Identificadores internos e memória [#handles-and-memory]

O módulo recebe os objetos do host na forma de identificadores internos de 64 bits. Cada identificador guarda o índice do slot nos 32 bits menos significativos e a versão nos 32 bits mais significativos. A tabela em `WasmAccessManager` associa cada identificador ao objeto correspondente.

Como o identificador interno não é um ponteiro, não faça operações aritméticas com ele nem o salve para uso posterior. A versão muda quando o slot é liberado, por isso uma chamada que use o identificador antigo lança `WasmInvalidHandleException` (“Handle ... is stale”). O valor `-1` representa um identificador interno nulo.

Para devolver resultados de tamanho variável, como strings e arrays, o host chama `scripting_alloc(size)`, função exportada pelo módulo, grava o resultado no buffer que recebe e devolve um ponteiro e um comprimento. O host usa `scripting_raise_exception` para lançar exceções no módulo, onde o código em C# pode capturá-las com `try` e `catch`.

## Código-fonte [#source]

| Tipo | Membros relevantes |
| --- | --- |
| `WasmScripting.BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `WasmManager` | `WorldLinker`, `PropLinker`. |
| `WasmScriptingBridge` | Define qual linker cada tipo de conteúdo usa. |
| `CVRScriptContext` | Determina os contextos de objeto e de proprietário. |
| `WasmAccessManager` | Identificadores internos, resolução de escopo, `CheckAccess`. |
| `RegisterBindings` | `RegisterWorld` e `RegisterProp`. |
| `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Importações para compatibilidade com o Unity 2022, registradas nos dois linkers. |

## Tópicos relacionados [#related]

As páginas [Arquitetura](../architecture.md), [Permissões](../permissions.md) e [Limites](../limits.md) complementam esta referência.
