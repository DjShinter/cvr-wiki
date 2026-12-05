---
title: Exemplos no contexto de prop
description: "O que um script WASM em um prop consegue fazer, quais são os limites e como trabalhar com eles."
tags: [wasm, examples, prop]
sourceHash: "e6a9eda3d479"
---

Um script de prop roda em todos os clientes que carregam o prop. Alterações na hierarquia do próprio prop passam na verificação de escopo. Alterações no mundo, em avatares ou em outros props falham nessa verificação. O cliente de quem colocou o prop na cena roda com o contexto de proprietário `Self` e pode destruí-lo. Todo o estado do script é descartado quando o prop sai da cena.

## O que os scripts de prop podem fazer

Um script de prop pode ler e alterar sua própria hierarquia. Ele recebe eventos do ciclo de vida e da física do Unity, eventos do jogo como `OnPlayerJoined`, `OnPropSpawned` e `OnPropDespawned`, além de `OnPlayerTriggerEnter(Player)` e dos demais eventos de gatilho e colisão com jogadores nos próprios colliders.

Para saber quem colocou o prop na cena, chame `Prop.GetCurrentProp().GetSpawner()`. Para verificar se foi o cliente local, use `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. No cliente que colocou o prop na cena, o script pode chamar `Prop.Destroy()` no próprio prop.

`LocalPlayer` e `LocalPlayer.CharacterController` fazem parte do conjunto de bindings compartilhados por props e mundos. Assim, um prop como uma plataforma de salto pode lançar o jogador local. Um prop também pode enviar e receber mensagens de rede com `WasmScripting.Networking` e ler `CVR.CVRInput`, cujos valores vêm da entrada do usuário no cliente local. O [Guia de scripts para props](../../prop-scripting.md) lista todos os membros disponíveis e mostra como mirar, detectar cliques e lançar raios.

## O que os scripts de prop não podem fazer

`FileStorage`, `WorldPermissions`, `WorldSettings` e `World` só têm bindings para mundos. Em um módulo de prop, essas chamadas têm implementações vazias. Os tipos do Unity exclusivos de mundos (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`) também ficam indisponíveis. O mesmo vale para a criação de objetos. `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` e todos os construtores de textura têm implementações vazias em props.

O binding de `Prop.Destroy()` exige o contexto de proprietário `Self`. Só a máquina virtual de quem colocou o prop na cena e os scripts de mundo podem fazer essa chamada. Um script de prop também não pode alterar transforms fora da raiz do próprio prop nem escrever valores de entrada, pois `CVRInput.Set*` só surte efeito nas máquinas virtuais de mundos.

## Como trabalhar com esses limites

`WasmUtils.GetOwnerContext()` retorna `Self` no cliente de quem colocou o prop na cena e `Other` nos demais. Use `[WasmSerialized]` nos campos de estado de cada prop que você quer configurar no Inspector e usar em tempo de execução. `prop.GetRootTransform()` e `prop.GetRootObject()` são chamadas ao host. Guarde seus resultados em `Start`.

Para estado em rede, dê autoridade a quem colocou o prop na cena e faça os demais clientes aplicarem as mensagens recebidas só depois de verificar o remetente. A cópia do prop em outro cliente pode carregar bem depois da primeira. Faça essa cópia pedir o estado atual a quem colocou o prop na cena em `Start`.

## Erros comuns

O estado do prop se perde quando ele sai da cena. Se você colocar o prop na cena de novo, ele ganha uma nova máquina virtual. Props não têm API de armazenamento.

`OnPropSpawned` é disparado para todo prop que entra na cena desse cliente. Use `Start` para rodar código quando o próprio prop carregar.

Em um prop, as chamadas exclusivas de mundos retornam valores padrão sem lançar exceções, o que pode esconder bugs. Consulte a lista do [Contexto de mundo](../world/index.md) antes de adaptar um script de mundo. `[DefaultExecutionOrder]` só define a ordem entre comportamentos WASM na mesma máquina virtual, sem afetar a ordem em relação ao Unity.

## Exemplos desta seção

No [Prop de dado](/wasm/examples/prop/dice-roller/), quem colocou o prop na cena lança o dado e todos veem o mesmo resultado. Quem carrega o prop mais tarde solicita a face atual.

## Veja também

[Permissões](/wasm/permissions/) explica o modelo de acesso, [Eventos](/wasm/events/#prop-events) lista as assinaturas dos eventos de prop e [Rede](/wasm/networking/) mostra padrões que dão autoridade ao proprietário. Em [Funções do host do CVR](/wasm/api/cvr-bindings/#prop), você encontra os nomes exatos dos bindings.
