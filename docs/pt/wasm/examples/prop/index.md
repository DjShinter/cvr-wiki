---
title: Exemplos de scripts para props
description: "Recursos e limites dos scripts WASM em props e padrões adequados a esse contexto."
tags: [wasm, examples, prop]
sourceHash: "1d7cd358201d"
---

O script de um prop é executado em cada cliente que carrega o prop e permite a execução dos scripts dele (por padrão, o cliente de quem o colocou na cena e os de seus amigos). O script pode alterar objetos apenas dentro do próprio prop e identificar se está sendo executado no cliente de quem o colocou na cena. Quando o prop é excluído, todo o estado do script se perde.

## Recursos disponíveis em scripts de prop [#what-prop-scripts-can-do]

O script de um prop pode ler e modificar objetos na hierarquia sob a raiz do próprio prop. Ele recebe os eventos de ciclo de vida e de física do Unity, eventos do jogo como `OnPlayerJoined`, `OnPropSpawned` e `OnPropDespawned`, além de `OnPlayerTriggerEnter(Player)` e dos demais eventos de gatilho e colisão com jogadores nos colliders do prop.

Para identificar quem colocou o prop na cena, chame `Prop.GetCurrentProp().GetSpawner()`. Para determinar se a cópia é executada no cliente desse jogador, verifique `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`: o contexto é `Self` nesse cliente e `Other` nos demais. A cópia de quem colocou o prop na cena pode excluir o próprio prop com `Prop.Destroy()`.

Os recursos `LocalPlayer` e `LocalPlayer.CharacterController` também estão disponíveis em props, de modo que um prop como uma plataforma de salto pode lançar o jogador local. O prop pode enviar e receber mensagens pela rede com `Networking`, e cada cópia do mesmo prop colocado na cena recebe as mensagens enviadas pelas demais. O script pode consultar `CVR.CVRInput`, cujos valores sempre representam as entradas do jogador no cliente em que é executado. O [Guia de scripts para props](../../prop-scripting.md) detalha cada recurso e mostra como mirar, detectar cliques e lançar raios.

## Limites dos scripts de prop [#what-prop-scripts-cannot-do]

As APIs `FileStorage`, `WorldPermissions`, `WorldSettings` e `World` são exclusivas de mundos. Em um prop, as chamadas compilam, mas não produzem efeito e retornam valores padrão sem indicar erro. A criação de objetos também é exclusiva de mundos: `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` e a maioria dos construtores de `Texture2D` não produzem efeito em um prop. Se uma chamada deveria retornar um objeto, ela retorna um objeto que não é `null`, mas que não corresponde ao solicitado. Inclua no prop, no Unity, tudo de que ele precisa e ative ou desative as partes com `SetActive`. Os tipos `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input` e as chamadas de `Graphics` também são exclusivos de mundos. Para ler os controles do jogador, use `CVRInput` em vez de `Input`. As exceções que funcionam em props são `new PhysicMaterial(...)`, a sobrecarga de oito argumentos `new Texture2D(width, height, textureFormat, mipCount, linear, createUninitialized, ignoreMipmapLimit, mipmapLimitGroupName)` e a sobrecarga de doze argumentos de `Graphics.DrawMeshInstanced` que termina com um `LightProbeProxyVolume`. Cada página da [Referência de tipos](/wasm/api/types/) indica quais membros funcionam em props.

A chamada `Prop.Destroy()` só funciona no cliente de quem colocou o prop na cena. Nos demais clientes, lança uma exceção cuja mensagem informa que o contexto de proprietário `Self` é necessário. O script de um prop também não pode modificar objetos fora dele (o mundo, avatares ou outros props), e `CVRInput.Set*` não produz efeito em um prop, pois só scripts de mundo podem alterar as entradas do jogador.

## Padrões para scripts de prop [#patterns-that-work]

Consulte `WasmUtils.GetOwnerContext()` uma vez em `Start` para determinar se o jogador local colocou o prop na cena. Use `[SerializeField]` nos campos privados que precisam ser configurados no Inspector. Com apenas `[WasmSerialized]`, o campo conserva o valor definido no código, pois o Unity não o exibe nem o salva. Guarde os resultados de `prop.GetRootTransform()` e `prop.GetRootObject()` em `Start` para evitar consultá-los a cada quadro.

Quando todos precisam ver o mesmo estado, atribua autoridade a quem colocou o prop na cena e faça as demais cópias aplicarem as mensagens recebidas somente após verificar o remetente. Como a cópia de outro jogador pode ser carregada muito depois da de quem colocou o prop na cena, faça com que ela solicite o estado atual a esse jogador no próprio `Start`.

## Erros comuns [#common-mistakes]

O estado do prop se perde quando ele é excluído. Ao colocar novamente o prop na cena, ele começa do zero, pois props não têm API de armazenamento.

O evento `OnPropSpawned` não indica necessariamente que o próprio prop acabou de entrar na cena. Ele é disparado para cada prop colocado na cena enquanto o script está em execução. Use `Start` para executar código na inicialização do próprio prop.

As chamadas exclusivas de mundos não lançam exceções em props. Elas retornam valores padrão sem emitir erros, o que pode ocultar um bug. Antes de adaptar código de mundo, consulte a lista em [Exemplos de scripts para mundos](../world/index.md). O atributo `[DefaultExecutionOrder]` permite gerar a build, mas não produz efeito no CCK atual. Quando a ordem importar, chame um script a partir do outro.

## Teste [#test-it]

Na build atual do jogo, Build & Test não coloca props na cena. O ChilloutVR exibe "Loading local test prop", mas nada aparece. Envie o prop e coloque-o na cena. Um único cliente basta para testar a lógica cujo efeito só é visível para quem colocou o prop na cena. Para testar qualquer recurso sincronizado, use um segundo cliente. Entre na mesma instância com os dois clientes, coloque o prop na cena em um deles e verifique o que aparece no outro, inclusive depois que esse segundo cliente sair da instância e entrar novamente. Use uma conta que seja amiga da primeira ou defina o filtro Scripts para props desse cliente como Show. Caso contrário, o segundo cliente nem sequer executará o script do prop.

## Exemplos desta seção [#examples-in-this-section]

No [Dado interativo](/wasm/examples/prop/dice-roller/), quem colocou o prop na cena faz o lançamento, todos veem o mesmo resultado e quem carrega o prop mais tarde solicita a face atual.

## Tópicos relacionados [#related]

A página [Permissões](/wasm/permissions/) explica o modelo de acesso, [Eventos](/wasm/events/#prop-events) reúne as assinaturas dos eventos de prop, [Rede](/wasm/networking/) descreve padrões que atribuem autoridade a quem colocou o prop na cena e [API do CVR](/wasm/api/cvr-bindings/#prop) apresenta os membros de `Prop`.
