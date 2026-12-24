---
title: Exemplos no contexto de avatar
description: "Recursos e limitações dos scripts WASM em avatares na build atual do jogo, com alternativas para o que ainda não funciona nesse contexto."
tags: [wasm, examples, avatar]
sourceHash: "d8da6dcc54a7"
---

Um script de avatar é executado em todos os clientes que carregam o avatar, inclusive no de quem o usa. Como os módulos de avatar usam os mesmos bindings que os de props, `FileStorage`, `WorldPermissions`, `WorldSettings` e `World` ficam disponíveis apenas como implementações vazias nesse contexto. A principal limitação da build atual do jogo é que a raiz do avatar não recebe um contexto de script, de modo que toda chamada que verifica o acesso lança uma exceção. Leia a seção a seguir antes de criar um script para avatar.

## Estado atual na versão 4.0.3-Preview.2-WASM [#current-state-on-403-preview2-wasm]

Na build atual do jogo (public-scripting de 2026-12-08, build 27217775, versão estável 2026.4.0 com suporte a scripts), `CVRScriptContext` só atribui contextos às raízes `CVRSpawnable` (prop) e `CVRWorld` (mundo). Na raiz do avatar (`CVRAvatar`), tanto o contexto de objeto quanto o de proprietário recebem `None`. Por isso, todo binding que verifica o acesso lança `WasmAccessDeniedException`, pois `None` não satisfaz nenhum requisito de proprietário, nem mesmo `Any`.

A limitação vale para todos os membros do Unity, exceto `Debug.Log*`, `Object.ToString` e `Object.GetHashCode`. Por exemplo, `transform.position`, `Time.time` e `GetComponent` lançam exceções, assim como as chamadas do CVR que verificam o acesso, entre elas `Player.GetUsername`, `LocalPlayer.Respawn` e `Avatar.SetCollisionExcludeLayers`. O jogo não reconhece os objetos dentro do avatar como parte do escopo `Self` e, por isso, rejeita operações de escrita como `GameObject.SetActive` até nos objetos filhos do próprio avatar. Além disso, `WasmUtils.GetOwnerContext()` retorna `None` em vez de `Self` ou `Other`.

Continuam disponíveis as operações que dispensam verificação de acesso, como `Debug.Log`, `Networking.*`, `Avatar.GetCurrentAvatar()`, `Avatar.GetWearer()`, os demais membros de consulta de `Player`, `Avatar`, `AvatarPoint`, `Prop` e `Portal`, `LocalPlayer.PlayerObject`, os membros de consulta de `LocalPlayer.CharacterController` e a leitura de `CVRInput`. É possível identificar se o jogador local usa o avatar comparando `Avatar.GetCurrentAvatar().GetWearer()` com `LocalPlayer.PlayerObject`, pois as chamadas envolvidas dispensam essa verificação.

As chamadas de `Networking` são executadas, mas a cópia do avatar no cliente de quem o usa não se comunica com as demais. Como o ID de rede deriva do nome do objeto raiz, o objeto de jogador chamado `_PLAYERLOCAL` no cliente de quem usa o avatar produz um ID diferente daquele gerado nos outros clientes, em que o objeto leva o ID de usuário desse jogador. As mensagens enviadas por quem usa o avatar nunca chegam às outras cópias, e as mensagens destinadas à cópia de quem o usa também não chegam. A documentação de [rede](/wasm/networking/#batching-and-flushing) explica como o jogo usa esse ID.

As páginas da [referência de tipos](/wasm/api/types/) indicam quais membros funcionam em avatares. Teste os scripts no cliente atual antes de depender desse comportamento. As próximas seções e os exemplos descrevem o funcionamento previsto para quando o jogo passar a atribuir contextos aos avatares.

## Recursos previstos para scripts de avatar [#what-avatar-scripts-are-meant-to-do]

O comportamento descrito nesta seção é o previsto para scripts de avatar. Na build atual do jogo, as chamadas à hierarquia descritas a seguir lançam exceções, e `WasmUtils.GetOwnerContext()` retorna `None` em todos os clientes.

Um script de avatar pode ler e alterar elementos da hierarquia do próprio avatar, como `transform`, cada `GameObject` filho e os componentes correspondentes. O script responde a eventos do ciclo de vida do Unity (`Awake`, `Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`) e a eventos de gatilho e colisão nos colliders do avatar. Também pode escutar eventos do jogo, como `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnInstanceOwnerChange` (disparado quando o proprietário da instância muda, embora `Networking.GetInstanceOwner()` não retorne um jogador real na build atual do jogo) e `OnInputReady`.

Para distinguir quem usa o avatar de quem o vê, o script usa `WasmUtils.GetOwnerContext()`, cujo retorno previsto é `Self` no cliente de quem usa o avatar e `Other` nos clientes de quem o vê. O envio e o recebimento de mensagens passam por `WasmScripting.Networking`, que, na build atual do jogo, não conecta a cópia de quem usa o avatar às demais. A leitura com `CVR.CVRInput` sempre retorna a entrada do usuário local, e as escritas com `CVRInput.Set*` só têm efeito nas máquinas virtuais de mundos.

## Operações indisponíveis em scripts de avatar [#what-avatar-scripts-cannot-do]

Como os avatares não têm bindings para `FileStorage`, `WorldPermissions`, `WorldSettings` e `World`, essas chamadas não têm efeito nem geram avisos. Também estão indisponíveis os tipos do Unity exclusivos de mundos (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`). O linker de props inclui uma única sobrecarga de `Graphics.DrawMeshInstanced` e o membro `RenderParams.lightProbeProxyVolume`. Ambos verificam o acesso e, por isso, lançam exceções em avatares, assim como os nomes do Unity 2022 que agora funcionam em props, entre eles `Rigidbody.velocity` e `PhysicMaterial`.

A verificação de escopo impede que um script de avatar altere objetos fora da raiz do próprio avatar. O script também nunca recebe `OnWorldPermissionsChanged`, pois esse evento só é disparado nas máquinas virtuais de mundos.

## Alternativas para a build atual [#working-with-these-limits]

Na build atual do jogo, `WasmUtils.GetOwnerContext()` retorna `None` nos avatares, portanto a condição `== Self` nunca é verdadeira. Para identificar se o jogador local usa o avatar, compare `Avatar.GetCurrentAvatar().GetWearer()` com `LocalPlayer.PlayerObject` uma única vez, em `Start`, e guarde o resultado.

Use um prop para mudanças visuais ou para sincronizar o estado pela rede. Com um `CVR Attachment`, o prop pode se encaixar no avatar, e o script do prop pode chamar `SetActive` nos próprios objetos filhos e sincronizar o estado entre os clientes. Para alternâncias simples, as opções em Advanced Settings do avatar dispensam o uso de um script.

O código que controla a aparência é executado em todos os clientes, mas as operações que devem ocorrer uma só vez cabem ao cliente de quem usa o avatar. Use a verificação acima para reservar a esse cliente as operações que exigem mais processamento ou dependem de autoridade, e aplique a mesma regra à entrada. Em um cliente remoto, `CVRInput` representa os comandos de quem vê o avatar, por isso só o cliente de quem usa o avatar deve processar essa entrada.

Para vincular a interface a métodos `public` marcados com `[ExternallyVisible]`, configure chamadas persistentes nos UnityEvents. Marque com `[WasmSerialized]` os campos privados que armazenam valores definidos no Inspector, como o estado de uma alternância ou o índice de um acessório.

## Erros comuns [#common-mistakes]

A verificação de escopo impede que um script de avatar altere o estado do mundo ou escreva em transforms de outro conteúdo, mesmo que o script guarde referências a esses transforms. Até a leitura depende da máscara de escopo de cada binding.

Como avatares não têm API de armazenamento, o estado só dura enquanto o avatar estiver carregado. O jogo também não dispara `OnApplicationQuit`, `OnGUI` nem `OnApplicationFocus`. A referência de [eventos](/wasm/events/) lista os eventos que um script de avatar pode escutar.

## Exemplo de alternância [#included-in-this-book]

O exemplo de [alternância de acessórios](/wasm/examples/avatar/accessory-toggle/) apresenta duas opções para a build atual do jogo. Uma usa uma entrada do tipo Toggle em Advanced Settings e dispensa código. A outra usa um prop encaixado no avatar, cujo script sincroniza o estado entre os clientes.

## Tópicos relacionados [#related]

Consulte [Permissões](/wasm/permissions/) para entender o modelo de acesso, [Rede](/wasm/networking/) para saber como enviar mensagens a outros clientes e [CVR Input](/wasm/api/cvr-input/) para as regras de leitura e escrita da entrada.
