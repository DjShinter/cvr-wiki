---
title: Builds finais da versão 4.0.0
description: Builds do CCK 4.0.0 com suporte a WASM, da Release-WASM.28 à Release-WASM.34.
tags: [wasm, changelog, history]
sourceHash: "e03ccdc838fc"
---

Entre as builds `Release-WASM.N` do CCK 4.0.0, a principal mudança foi a reformulação do serializador na Release-WASM.32.

## 4.0.0-Release-WASM.28 [#400-release-wasm28]

Esta foi a primeira build distribuída como `CCK_4.0.0_Release-WASM.28.unitypackage`, sem o prefixo `Preview.N`. O comunicado não informou a branch nem o ID da build.

**Comunicado da equipe.** As mensagens de exceção devem ficar mais claras, pois agora toda exceção é encapsulada em uma `ScriptException` com um `ToString` mais informativo. A saída mostra o caminho do arquivo-fonte, o número da linha, a linha de código que causou a exceção e os detalhes de cada chamada na pilha.

```text
KeyNotFoundException: Given key was not present in the dictionary
  at Namespace.Script.DoUpdate (C:/Projects/Game/Assets/Script.cs:45)
    'int value = dict[key];'
  at Namespace.Script.Update (C:/Projects/Game/Assets/Script.cs:23)
    'DoUpdate();'
```

**[verificado]** Ao comparar `CCK_4.0.0_Preview.27-WASM.27.unitypackage` com `CCK_4.0.0_Release-WASM.28.unitypackage`, a única alteração relevante no código-fonte do CCK aparece em `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.65";
+ private const string CCKWasmModuleVersion = "0.0.66";
```

O CCK apenas fixa a nova versão do módulo de execução. Como o próprio módulo WASM, baixado automaticamente em `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`, encapsula as exceções, o código-fonte do pacote do CCK não inclui `ScriptException`.

As demais diferenças nos hashes de conteúdo (cerca de 194 arquivos `*Links`, além de `RegisterLinks.TMPro`) resultam da regeneração dos bindings. Só os metadados dos arquivos mudaram, pois o código continua idêntico ao da WASM.27 linha por linha. As duas versões têm 1135 entradas, sem adições nem remoções de arquivos.

**[não anunciado]** O pacote passou de `CCK_4.0.0_Preview.27-WASM.27.unitypackage` para `CCK_4.0.0_Release-WASM.28.unitypackage`. Embora o comunicado da equipe não mencione a mudança de nome, esta é a primeira build do arquivo de versões sem o prefixo `Preview.N`.

## 4.0.0-Release-WASM.29 [#400-release-wasm29]

Exterrata publicou a build em 2026-05-12, sem informar a branch nem o ID da build.

**Comunicado da equipe.** O tratamento de exceções voltou a funcionar em projetos com muito código.

A correção dá continuidade à adoção de `ScriptException` na WASM.28, pois o novo mecanismo de encapsulamento de exceções falhava com módulos grandes.

**[verificado]** Entre `CCK_4.0.0_Release-WASM.28.unitypackage` e `CCK_4.0.0_Release-WASM.29.unitypackage`, o único arquivo que mudou foi `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.66";
+ private const string CCKWasmModuleVersion = "0.0.67";
```

Os bindings disponíveis são idênticos aos da WASM.28 byte por byte, pois a build **não** regenerou nenhum arquivo `*Links`. O hash de `AnimatorLinks`, por exemplo, continua igual. Ambos os pacotes têm 1135 entradas, sem adições nem remoções de arquivos. A correção está toda na versão `0.0.67` do módulo de execução, que o CCK passa a fixar.

## 4.0.0-Release-WASM.30 [#400-release-wasm30]

Exterrata publicou a build em 2026-05-12, cerca de três horas depois da WASM.29, sem informar a branch nem o ID da build.

**Comunicado da equipe.** A build corrige várias falhas no uso de tipos matemáticos do Unity.

A correção trata de uma regressão na conversão de dados entre o host e o módulo que afetava os tipos de `Unity.Mathematics` (`float3`, `quaternion` e outros) incluídos no módulo desde a Preview.16-WASM.19.

**[verificado]** A comparação de `CCK_4.0.0_Release-WASM.29.unitypackage` com `CCK_4.0.0_Release-WASM.30.unitypackage` mostra o mesmo padrão da atualização da .28 para a .29, com alterações apenas em `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.67";
+ private const string CCKWasmModuleVersion = "0.0.68";
```

O pacote continua com as mesmas 1135 entradas, sem regeneração de bindings, adição ou remoção de arquivos. A versão `0.0.68` do módulo de execução contém a correção.

**[observado]** Entre a WASM.28 e a .30, as builds só atualizam a versão fixada do módulo de execução (`0.0.66` → `0.0.67` → `0.0.68`). Como essa é a única linha do código-fonte do pacote do CCK que muda, o registro de [Bindings disponíveis](/wasm/api/bindings-surface/) da WASM.28 também vale para a .29 e a .30. A WASM.31, descrita a seguir, é a primeira build desde a .28 que altera os bindings disponíveis.

## 4.0.0-Release-WASM.31 [#400-release-wasm31]

NotAKid publicou a build na branch `feature_wasm`, com ID de build **23402374**.

**Comunicado da equipe.** A build acrescenta bindings para os tipos `UnityEngine.JointSpring`, `UnityEngine.WheelFrictionCurve` e `UnityEngine.WheelCollider`, além de suporte ao atributo `UnityEngine.RequireComponent`. O redirecionamento de eventos do Unity foi refeito para funcionar quando a propriedade de destino pertence ao próprio `Behaviour` que recebe o evento, caso relevante, na prática, para `enabled`. Vários eventos sem suporte agora ficam sem efeito em vez de serem redirecionados de forma incorreta.

**[verificado]** A comparação entre `CCK_4.0.0_Release-WASM.30.unitypackage` e `CCK_4.0.0_Release-WASM.31.unitypackage` mostra a **adição de três arquivos**.

| Arquivo | Observações |
| --- | --- |
| `JointSpringLinks` | Gerado automaticamente e registrado por `JointSpringLink.BindFunctions` em `RegisterLinks.UnityEngine`. |
| `WheelColliderLinksManual` | Escrito à mão. Também reúne os bindings de `WheelFrictionCurve`, por isso não há um arquivo separado para `WheelFrictionCurve`. |
| `WheelHitLinksManual` | Escrito à mão. Contém os bindings da estrutura que `WheelCollider.GetGroundHit` retorna. O comunicado da equipe **não** mencionou essa estrutura, mas ela saiu na mesma build. |

Os bindings disponíveis ganharam **4** tipos (`JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit`), embora o comunicado cite apenas três. O catálogo de [Bindings disponíveis](/wasm/api/bindings-surface/) passou de 285 para 289 tipos.

Além da regeneração, as **alterações relevantes no código-fonte** incluem a reformulação do redirecionamento de eventos em `WasmBuildProcessor` e as mudanças em `BindingManager`, `TypeMap` e `WasmAccessManager` para registrar os novos tipos e o atributo `RequireComponent` e controlar o acesso a eles. Também houve mudanças em `RegisterLinks.UnityEngine` e `RegisterLinks.CVR`, e o CCK ganhou o componente `ABI.CCK.Components.CVRWheelController`, em `Assembly-CSharp.dll`, que usa `WheelFrictionCurve`.

O gerador recriou 126 arquivos `*Links`, pois a inclusão de tipos muda os IDs dos tipos existentes. Nenhum arquivo foi removido, e o total passou de 1135 para 1138 entradas. O CCK mudou a versão fixada do módulo de execução de `0.0.68` para **`0.0.71`**, pulando as iterações internas `0.0.69` e `0.0.70`.

**[observado]** Os bindings de `WheelCollider` e `WheelHit` usam **adaptadores escritos à mão** (`*LinksManual`), assim como os de `Debug`, `GameObject`, `GraphicsBuffer` e `Object`. O gerador de código-fonte não consegue produzir esses bindings automaticamente. WheelCollider, por exemplo, tem métodos com sobrecargas e parâmetros `out`, como `GetGroundHit(out WheelHit)`. Por ser um atributo que não expõe chamadas, `RequireComponent` fica fora da lista de tipos, mas o processador de build passou a reconhecê-lo na validação dos requisitos de componentes.

## 4.0.0-Release-WASM.32 [#400-release-wasm32]

O comunicado não informou o `Build ID`. Como o texto exato do anúncio não foi preservado, esta seção se baseia na comparação do pacote com o da WASM.31.

**Alterações observadas** na comparação completa entre `CCK_4.0.0_Release-WASM.31.unitypackage` e `CCK_4.0.0_Release-WASM.32.unitypackage`.

**Atualização da versão base do CCK de `4.0.0` para `4.0.1`** em `CVRCommon`.

```diff
- public const string BaseVersion = "4.0.0";
- public const string ReleaseType = ReleaseTypes.Release /*+ ".26"*/;
+ public const string BaseVersion = "4.0.1";
+ public const string ReleaseType = ReleaseTypes.Release;
+ public const int PreviewNumber = 1;
```

O método `GetUnityPackageName(bool isWasm = false)` substituiu a propriedade estática `CCK_UNITYPACKAGE_NAME` e acrescenta o sufixo `_WASM` quando chamado pelas ferramentas de WASM, além de `.<PreviewNumber>` nas versões do tipo `Preview`. Assim, a **próxima build de prévia** poderia sair como `CCK_WASM_4.0.1_Preview.1.unitypackage`, em vez de seguir o padrão anterior, `CCK_4.0.0_Preview.N-WASM.M.unitypackage`. As builds atuais de tipo `Release` mantêm o padrão `CCK_4.0.0_Release-WASM.<n>.unitypackage`, pois a condição `ReleaseType == Release` leva ao trecho que omite o número da prévia.

**Reformulação de `WasmSerializer`.** O serializador passa a seguir as regras do Unity para comparar referências com valores nulos. O trecho a seguir mostra como ele trata campos do tipo objeto.

```csharp
bool isNull = obj is UnityEngine.Object unityObj ? unityObj == null : obj == null;
data.AddRange(BitConverter.GetBytes(isNull));
if (isNull) return;
```

Observe que este trecho usa `return`, que a WASM.33 substitui por `continue`. Ao converter o objeto diretamente para `UnityEngine.Object` e verificar `obj == null`, a implementação anterior deixava passar pela serialização, sem aviso, o valor sentinela do Unity que representa um objeto destruído cuja referência ainda existe.

**Reestruturação de `WasmSerializedObject`.** Agora as referências ficam encapsuladas, como mostra a mudança no processador de build mais adiante. A comparação do arquivo aponta cerca de 40 linhas alteradas.

**Remapeamento de referências em `WasmBuildProcessor`.** O array `serializedObject.references[i]` agora fornece entradas encapsuladas que expõem a propriedade `.Value`, usada no código de remapeamento abaixo.

```diff
- Object reference = serializedObject.references[i];
- if (reference is WasmBehaviour && replacementMap.TryGetValue(reference.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
-     serializedObject.references[i] = runtimeBehaviour.Item2;
+ object reference = serializedObject.references[i].Value;
+ if (reference is WasmBehaviour b && replacementMap.TryGetValue(b.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
+     serializedObject.references[i].Value = runtimeBehaviour.Item2;
```

A conversão passa a usar o tipo mais geral `object`, e o código lê o ID da instância a partir do `WasmBehaviour b` encontrado antes de atribuir o novo valor por meio de `.Value`. A leitura posterior desse campo, por exemplo pelo ambiente de execução que carrega o objeto serializado, também precisa passar por `.Value`.

**Correção do rótulo de menu de `CVRLineRendererHelper`.**

```diff
- [AddComponentMenu("ChilloutVR/CVR Leg")]
+ [AddComponentMenu("ChilloutVR/CVR Line Renderer Helper")]
```

O rótulo incorreto vinha de uma cópia do rótulo de `CVRLeg` feita em uma versão anterior.

**Atualização de `WasmSourceGenerator.dll`.** Como o arquivo é binário, a comparação linha por linha não se aplica. A atualização provavelmente acompanha o novo wrapper com a propriedade `.Value` e as mudanças no serializador.

A regeneração alterou os hashes dos arquivos `RegisterLinks.UnityEngine`, `RegisterLinks.CVR`, `TypeMap`, `WheelColliderLinksManual`, `WheelHitLinksManual`, `CVRParameterStream` e `CCK_CVRParameterStreamEditorEntries`, embora o código permaneça idêntico linha por linha.

O CCK mudou a versão fixada do módulo de execução de `0.0.71` para **`0.0.72`**, desta vez sem pular versões. A build regenerou 127 arquivos `*Links` e manteve as 1138 entradas, sem adicionar nem remover arquivos.

**[observado]** Como a build não adicionou nem removeu arquivos `*Links`, os bindings disponíveis continuam iguais aos da WASM.31. A página de [Bindings disponíveis](/wasm/api/bindings-surface/) dessa versão, com 289 tipos, ainda corresponde ao pacote.

## 4.0.0-Release-WASM.33 [#400-release-wasm33]

Esta build traz uma correção pontual para a WASM.32. O anúncio não informou o `Build ID`, e o texto exato do comunicado da equipe não foi preservado.

**Alterações observadas** na comparação linha por linha de dois arquivos.

**Correção em `WasmSerializer` com a troca de `return` por `continue`.** Ao serializar arrays e listas, a WASM.32 usava `return` dentro dos laços que percorriam os elementos para tratar valores nulos.

```diff
- if (isNull) return;
- if (element == null) return;
+ if (isNull) continue;
+ if (element == null) continue;
```

Com `return`, o primeiro elemento nulo da lista interrompia *toda* a serialização, de modo que o serializador deixava de gravar os elementos seguintes sem emitir aviso. Se houvesse um valor nulo em um array dos dados salvos, os dados eram truncados naquele ponto. Com `continue`, o serializador ignora só o elemento nulo. **Essa é a mudança mais perceptível das builds .32 e .33**, pois resolve a perda aparente de entradas nos dados salvos após a atualização para a .32.

**Serialização antecipada dos comportamentos em `WasmBuildProcessor`.** Antes da mudança, o processador executava este trecho diretamente para cada destino.

```csharp
// Pass eventContext to serializer
dst.serializationData = WasmSerializer.SerializeBehaviour(src as IWasmSerialized, eventContext);
```

Agora, o processador serializa todos os comportamentos antes de consultar o resultado para cada destino.

```csharp
Dictionary<int, WasmSerializedObject> serializedData = new();
foreach (WasmBehaviour behaviour in GetAllComponents<WasmBehaviour>())
    serializedData[behaviour.GetInstanceID()] = WasmSerializer.SerializeBehaviour(behaviour as IWasmSerialized, eventContext);
...
dst.serializationData = serializedData[src.GetInstanceID()];
```

O processador serializa cada comportamento uma única vez e reutiliza o resultado, o que elimina trabalho repetido e evita divergências entre destinos caso o estado do serializador varie de maneira não determinística.

**[verificado]** O CCK **mantém a versão `0.0.72`** do módulo de execução, pois `WasmBuildUtility` não mudou. As correções da WASM.33 afetam apenas o editor do CCK e dispensam uma nova build do ambiente de execução.

**[observado]** A lista de bindings da WASM.31 e da WASM.32 continua válida para esta build, assim como o registro na página Bindings disponíveis.

## 4.0.0-Release-WASM.34 [#400-release-wasm34]

Exterrata publicou a build em 2026-06-13, sem informar o ID.

**Comunicado da equipe.** A build finalmente corrige a serialização de `UnityEngine.AnimationCurve`. Como a alteração é incompatível, gere uma nova build de todo o conteúdo WASM.

A build alterou dois arquivos.

**[verificado]** **Serialização correta de referências a `AnimationCurve` e `Gradient`.** A estrutura `WasmSerializedObject.ReferenceEntry` ganha campos `[SerializeField]` reservados para `AnimationCurve` e `Gradient`, além de dois novos valores de `ReferenceKind`. Antes, esses valores iam para o campo `[SerializeReference]` destinado a objetos gerenciados, mas o Unity não grava referências a esses tipos nesse campo. Um comentário no código descreve o comportamento como “mais casos especiais do Unity”. Com a correção, os campos de curva ou gradiente de um `WasmBehaviour` deixam de chegar vazios em tempo de execução.

O CCK mudou a versão fixada do módulo de execução de `0.0.72` para **`0.0.73`**.
