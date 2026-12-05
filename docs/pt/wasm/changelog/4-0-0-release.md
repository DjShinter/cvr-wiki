---
title: Builds finais da versão 4.0.0
description: Builds WASM do CCK da 4.0.0 Release-WASM.28 à Release-WASM.34.
tags: [wasm, changelog, history]
sourceHash: "e03ccdc838fc"
---

Estas são as builds `Release-WASM.N` do CCK 4.0.0. A principal mudança desse conjunto veio na Release-WASM.32, que reformulou o serializador.

## 4.0.0-Release-WASM.28

Primeira build distribuída como `CCK_4.0.0_Release-WASM.28.unitypackage` (sem o prefixo `Preview.N`). O comunicado não informou a branch nem o ID da build.

**Comunicado da equipe.** As exceções devem ficar mais fáceis de entender. Agora todas são encapsuladas em uma `ScriptException` que fornece um `ToString` mais informativo. A saída inclui o caminho do arquivo-fonte, o número da linha, a linha que causou a exceção e a pilha de chamadas com detalhes de cada quadro.

```text
KeyNotFoundException: Given key was not present in the dictionary
  at Namespace.Script.DoUpdate (C:/Projects/Game/Assets/Script.cs:45)
    'int value = dict[key];'
  at Namespace.Script.Update (C:/Projects/Game/Assets/Script.cs:23)
    'DoUpdate();'
```

**[verificado]** Na comparação entre `CCK_4.0.0_Preview.27-WASM.27.unitypackage` e `CCK_4.0.0_Release-WASM.28.unitypackage`, a única mudança relevante no código-fonte do CCK está em `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.65";
+ private const string CCKWasmModuleVersion = "0.0.66";
```

O CCK só fixa a nova versão do módulo de execução. A lógica que encapsula as exceções fica no módulo WASM baixado automaticamente (`%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`). Por isso, o código-fonte do pacote não contém `ScriptException`.

As outras diferenças nos hashes de conteúdo (cerca de 194 arquivos `*Links`, além de `RegisterLinks.TMPro`) vêm da regeneração dos bindings. Ao comparar linha por linha, o conteúdo é idêntico ao da WASM.27. Só os metadados dos arquivos mudaram. As duas versões têm as mesmas 1135 entradas, sem arquivos adicionados ou removidos.

**[não anunciado]** O nome do pacote mudou de `CCK_4.0.0_Preview.27-WASM.27.unitypackage` para `CCK_4.0.0_Release-WASM.28.unitypackage`. O comunicado da equipe não mencionou a mudança, mas esta é a primeira build do arquivo de versões sem o prefixo `Preview.N`.

## 4.0.0-Release-WASM.29

Publicada por Exterrata em 2026-05-12. A branch e o ID da build não foram informados.

**Comunicado da equipe.** Foi corrigida uma falha no tratamento de exceções em projetos com muito código.

A correção dá continuidade ao trabalho com `ScriptException` da WASM.28. Módulos grandes faziam o novo mecanismo de encapsulamento de exceções falhar.

**[verificado]** Na comparação entre `CCK_4.0.0_Release-WASM.28.unitypackage` e `CCK_4.0.0_Release-WASM.29.unitypackage`, o único arquivo alterado é `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.66";
+ private const string CCKWasmModuleVersion = "0.0.67";
```

Desta vez, **nenhum** arquivo `*Links` foi regenerado. Os bindings disponíveis são idênticos aos da WASM.28 byte por byte (por exemplo, o hash de `AnimatorLinks` continua igual). São 1135 entradas em cada versão, com 0 arquivos adicionados e 0 removidos. A correção está toda na versão `0.0.67` do módulo de execução, que o CCK passa a fixar.

## 4.0.0-Release-WASM.30

Publicada por Exterrata em 2026-05-12 (cerca de três horas depois da WASM.29). A branch e o ID da build não foram informados.

**Comunicado da equipe.** Foram corrigidos vários problemas com os tipos matemáticos do Unity.

A correção afeta os tipos de `Unity.Mathematics` (`float3`, `quaternion` e outros) adicionados ao módulo na Preview.16-WASM.19. Uma regressão havia afetado a conversão desses tipos entre o módulo e o host.

**[verificado]** A comparação entre `CCK_4.0.0_Release-WASM.29.unitypackage` e `CCK_4.0.0_Release-WASM.30.unitypackage` segue o mesmo padrão da atualização da .28 para a .29. Só `WasmBuildUtility` muda.

```diff
- private const string CCKWasmModuleVersion = "0.0.67";
+ private const string CCKWasmModuleVersion = "0.0.68";
```

Nenhum binding foi regenerado, 0 arquivos foram adicionados ou removidos e o total continua em 1135 entradas. A correção está no módulo de execução `0.0.68`.

**[observado]** As builds WASM.28, .29 e .30 só atualizam a versão do módulo de execução (`0.0.66` → `0.0.67` → `0.0.68`). O código-fonte do pacote do CCK funciona da mesma forma nas três, com apenas uma linha alterada para fixar a versão. O registro de [Bindings disponíveis](/wasm/api/bindings-surface/) da WASM.28 continua valendo para a .29 e a .30. A WASM.31, descrita abaixo, é a primeira build desde a .28 que altera os bindings disponíveis.

## 4.0.0-Release-WASM.31

Branch `feature_wasm`, ID da build **23402374**. Publicada por NotAKid.

**Comunicado da equipe.** Foram adicionados os bindings dos tipos `UnityEngine.JointSpring`, `UnityEngine.WheelFrictionCurve` e `UnityEngine.WheelCollider` e o suporte ao atributo `UnityEngine.RequireComponent`. O redirecionamento de eventos do Unity foi refeito para lidar com casos em que a propriedade de destino está no próprio `Behaviour` de destino. Na prática, isso importava principalmente para `enabled`. Vários eventos sem suporte agora ficam sem efeito em vez de serem redirecionados para um destino inválido.

**[verificado]** A comparação entre `CCK_4.0.0_Release-WASM.30.unitypackage` e `CCK_4.0.0_Release-WASM.31.unitypackage` mostra **3 arquivos adicionados**.

| Arquivo | Observações |
| --- | --- |
| `JointSpringLinks` | Gerado automaticamente e registrado por `JointSpringLink.BindFunctions` em `RegisterLinks.UnityEngine`. |
| `WheelColliderLinksManual` | Escrito à mão. Também reúne os bindings de `WheelFrictionCurve`, por isso não há um arquivo separado para `WheelFrictionCurve`. |
| `WheelHitLinksManual` | Escrito à mão. Contém os bindings da estrutura que `WheelCollider.GetGroundHit` retorna. O comunicado da equipe **não** mencionou essa estrutura, mas ela saiu na mesma build. |

Os bindings disponíveis ganharam **4** tipos (`JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit`), embora o comunicado tenha citado só 3. O total passou de 285 para 289 tipos. Veja [Bindings disponíveis](/wasm/api/bindings-surface/).

Além dos arquivos regenerados, **mudaram** `WasmBuildProcessor` (redirecionamento de eventos), `BindingManager`, `TypeMap` e `WasmAccessManager` (registro e acesso para os novos tipos e o atributo `RequireComponent`), além de `RegisterLinks.UnityEngine` e `RegisterLinks.CVR`. O CCK também ganhou o componente `ABI.CCK.Components.CVRWheelController` em `Assembly-CSharp.dll`, que usa `WheelFrictionCurve`.

Foram regenerados 126 arquivos `*Links`. O gerador recria os bindings quando a inclusão de tipos altera seus IDs. Nenhum arquivo foi removido, e o total subiu de 1135 para 1138 entradas. A versão fixada do módulo de execução passou de `0.0.68` para **`0.0.71`**, pulando as versões internas `0.0.69` e `0.0.70`.

**[observado]** Os bindings de `WheelCollider` e `WheelHit` usam adaptadores **escritos à mão** (`*LinksManual`), assim como `Debug`, `GameObject`, `GraphicsBuffer` e `Object`. O gerador de código-fonte não consegue gerar esses bindings automaticamente. WheelCollider tem métodos com sobrecargas e parâmetros `out`, como `GetGroundHit(out WheelHit)`. `RequireComponent` é um atributo. Ele fica fora da lista de tipos que você pode usar via bindings, mas a build agora o reconhece ao validar os requisitos de componentes.

## 4.0.0-Release-WASM.32

O comunicado não informou o `Build ID`. Como o texto exato do comunicado da equipe não foi preservado, esta seção foi reconstituída comparando o pacote com o da WASM.31.

**Alterações observadas** (lista completa obtida comparando `CCK_4.0.0_Release-WASM.31.unitypackage` com `CCK_4.0.0_Release-WASM.32.unitypackage`).

**A versão base do CCK passou de `4.0.0` para `4.0.1`.** A mudança está em `CVRCommon`.

```diff
- public const string BaseVersion = "4.0.0";
- public const string ReleaseType = ReleaseTypes.Release /*+ ".26"*/;
+ public const string BaseVersion = "4.0.1";
+ public const string ReleaseType = ReleaseTypes.Release;
+ public const int PreviewNumber = 1;
```

O método `GetUnityPackageName(bool isWasm = false)` substituiu a propriedade estática `CCK_UNITYPACKAGE_NAME`. O método acrescenta o sufixo `_WASM` quando as ferramentas WASM o chamam e `.<PreviewNumber>` quando o tipo de versão é `Preview`. Assim, a **próxima build de prévia** poderia sair como `CCK_WASM_4.0.1_Preview.1.unitypackage`, seguindo o novo padrão em vez do histórico `CCK_4.0.0_Preview.N-WASM.M.unitypackage`. As builds atuais de `Release` mantêm o nome de arquivo `CCK_4.0.0_Release-WASM.<n>.unitypackage`, porque a condição `ReleaseType == Release` usa o fluxo que dispensa o número da prévia.

**`WasmSerializer` foi reescrito** para seguir as regras de comparação com valores nulos do Unity. Campos do tipo objeto agora passam por este trecho.

```csharp
bool isNull = obj is UnityEngine.Object unityObj ? unityObj == null : obj == null;
data.AddRange(BitConverter.GetBytes(isNull));
if (isNull) return;
```

(Repare no `return`. A WASM.33, abaixo, troca esse comando por `continue`.) A implementação anterior convertia o objeto diretamente para `UnityEngine.Object` e usava `obj == null`, o que deixava passar pela serialização, sem aviso, o valor sentinela que o Unity usa para objetos destruídos que ainda têm uma referência não nula.

**`WasmSerializedObject` foi reestruturado** (cerca de 40 linhas alteradas). Agora as referências ficam encapsuladas, como mostra a mudança do processador de build abaixo.

**Redirecionamento de referências em `WasmBuildProcessor`.** O array `serializedObject.references[i]` agora expõe entradas encapsuladas com a propriedade `.Value`. O código de redirecionamento mudou assim.

```diff
- Object reference = serializedObject.references[i];
- if (reference is WasmBehaviour && replacementMap.TryGetValue(reference.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
-     serializedObject.references[i] = runtimeBehaviour.Item2;
+ object reference = serializedObject.references[i].Value;
+ if (reference is WasmBehaviour b && replacementMap.TryGetValue(b.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
+     serializedObject.references[i].Value = runtimeBehaviour.Item2;
```

O tipo usado na conversão passa a ser `object`, o ID da instância é lido do `WasmBehaviour b` obtido e a atribuição passa por `.Value`. Quem lê o campo mais adiante, como o ambiente de execução que carrega o objeto serializado, também precisa passar por `.Value`.

**Correção do rótulo de menu de `CVRLineRendererHelper`.**

```diff
- [AddComponentMenu("ChilloutVR/CVR Leg")]
+ [AddComponentMenu("ChilloutVR/CVR Line Renderer Helper")]
```

A mudança corrige um erro de uma versão anterior, quando o rótulo foi copiado de `CVRLeg`.

**`WasmSourceGenerator.dll`** foi atualizado. Como o arquivo é binário, não dá para compará-lo linha por linha. A mudança provavelmente acompanha o novo wrapper de `.Value` e as alterações no serializador.

Os hashes destes arquivos mudaram durante a regeneração, mas o código continua idêntico linha por linha (`RegisterLinks.UnityEngine`, `RegisterLinks.CVR`, `TypeMap`, `WheelColliderLinksManual`, `WheelHitLinksManual`, `CVRParameterStream` e `CCK_CVRParameterStreamEditorEntries`).

A versão fixada do módulo de execução passou de `0.0.71` para **`0.0.72`**, desta vez sem pular versões. Foram regenerados 127 arquivos `*Links`. O total ficou em 1138 entradas, com 0 arquivos adicionados e 0 removidos.

**[observado]** Os bindings disponíveis continuam iguais aos da WASM.31, sem adições ou remoções de arquivos `*Links`. A página [Bindings disponíveis](/wasm/api/bindings-surface/) da WASM.31 (289 tipos) continua atualizada.

## 4.0.0-Release-WASM.33

Correção pontual da WASM.32. O `Build ID` não foi publicado, e o texto exato do comunicado da equipe não foi preservado.

**Alterações observadas** (comparação linha por linha de 2 arquivos).

**`WasmSerializer` troca `return` por `continue`.** Para lidar com valores nulos, a WASM.32 usava `return` dentro dos laços que percorriam os elementos de arrays e listas durante a serialização.

```diff
- if (isNull) return;
- if (element == null) return;
+ if (isNull) continue;
+ if (element == null) continue;
```

Com `return`, o primeiro elemento nulo na lista interrompia *toda* a serialização. Os elementos seguintes ficavam de fora, sem aviso. Se um array nos dados salvos contivesse um valor nulo, os dados seriam cortados naquele ponto. `continue` pula apenas aquele elemento. **Esta é a mudança mais perceptível para quem usa as builds .32 e .33.** Se seus dados salvos pareciam perder entradas depois da atualização para a .32, a causa era esse bug.

**`WasmBuildProcessor` serializa todos os comportamentos uma vez e depois consulta os resultados.** Antes, este trecho rodava para cada destino.

```csharp
// Pass eventContext to serializer
dst.serializationData = WasmSerializer.SerializeBehaviour(src as IWasmSerialized, eventContext);
```

Agora ficou assim.

```csharp
Dictionary<int, WasmSerializedObject> serializedData = new();
foreach (WasmBehaviour behaviour in GetAllComponents<WasmBehaviour>())
    serializedData[behaviour.GetInstanceID()] = WasmSerializer.SerializeBehaviour(behaviour as IWasmSerialized, eventContext);
...
dst.serializationData = serializedData[src.GetInstanceID()];
```

Cada comportamento é serializado uma única vez, e o resultado é reutilizado. Isso elimina trabalho repetido e evita divergências entre destinos caso o estado do serializador varie de forma não determinística.

**[verificado]** A versão fixada do módulo de execução **continua em `0.0.72`**. O código de `WasmBuildUtility` permanece igual. A WASM.33 corrige apenas o editor do CCK, então as correções funcionam com a mesma build do ambiente de execução.

**[observado]** Os bindings disponíveis continuam iguais aos da WASM.31 e da WASM.32. O registro da página Bindings disponíveis continua válido.

## 4.0.0-Release-WASM.34

Publicada por Exterrata em 2026-06-13, sem ID da build.

**Comunicado da equipe.** Desta vez, a serialização de `UnityEngine.AnimationCurve` foi corrigida. É uma alteração incompatível. Você precisa gerar uma nova build de todo o conteúdo WASM.

Dois arquivos mudaram.

**[verificado]** **As referências a `AnimationCurve` e `Gradient` agora são serializadas corretamente.** `WasmSerializedObject.ReferenceEntry` ganhou slots `[SerializeField]` dedicados a `AnimationCurve` e `Gradient` e dois novos valores de `ReferenceKind`. Antes, esses valores iam para o slot `[SerializeReference]` de objetos gerenciados, que o Unity não grava para esses tipos. O comentário no código chama isso de "yet more unity edge cases". Se os campos de curva ou gradiente do seu `WasmBehaviour` apareciam vazios em tempo de execução, esta build corrige o problema.

A versão fixada do módulo de execução passou de `0.0.72` para **`0.0.73`**.
