---
title: Exemplos de scripts para props
description: "Recursos e limites dos scripts WASM em props, com padrões para trabalhar nesse contexto."
tags: [wasm, examples, prop]
sourceHash: "8fc481508a6d"
---

O script de um prop é executado em todos os clientes que o carregam. A verificação de escopo permite alterações na hierarquia do próprio prop e impede alterações no mundo, em avatares e em outros props. No cliente de quem colocou o prop na cena, o script é executado no contexto de proprietário `Self`, que permite destruir o prop. Quando o prop sai da cena, o script perde todo o estado acumulado.

## Recursos disponíveis em scripts de prop [#what-prop-scripts-can-do]

O script pode ler e alterar a hierarquia do prop. Também recebe eventos de ciclo de vida e de física do Unity e eventos do jogo, como `OnPlayerJoined`, `OnPropSpawned` e `OnPropDespawned`. As interações de jogadores com os colliders do próprio prop disparam `OnPlayerTriggerEnter(Player)` e os demais eventos de gatilho e colisão com jogadores.

Para identificar quem colocou o prop na cena, chame `Prop.GetCurrentProp().GetSpawner()` ou, se bastar saber se foi o jogador local, verifique `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. No cliente desse jogador, o script pode chamar `Prop.Destroy()` para destruir o próprio prop.

Como `LocalPlayer` e `LocalPlayer.CharacterController` estão no conjunto de bindings compartilhado entre props e mundos, um prop como uma plataforma de salto pode lançar o jogador local. O script também pode enviar e receber mensagens pela rede com `WasmScripting.Networking` e consultar os valores de `CVR.CVRInput`, que representam as entradas do jogador no cliente local. O [Guia de scripts para props](../../prop-scripting.md) detalha os recursos disponíveis por membro da API e mostra como mirar, detectar cliques e lançar raios.

## Limites dos scripts de prop [#what-prop-scripts-cannot-do]

Como `FileStorage`, `WorldPermissions`, `WorldSettings` e `World` só têm bindings para mundos, as chamadas correspondentes em módulos de prop chegam a implementações vazias e não produzem efeito. Os tipos do Unity exclusivos de mundos (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`) também ficam indisponíveis, com exceção de uma sobrecarga de `Graphics.DrawMeshInstanced` e de `RenderParams.lightProbeProxyVolume`. A criação de objetos também é restrita. Em um prop, `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` e os construtores de textura têm implementações vazias. As exceções são `new PhysicMaterial(...)` e a sobrecarga de `new Texture2D(...)` com oito argumentos, que têm binding em props pelas importações do jogo para compatibilidade com o Unity 2022.

O binding de `Prop.Destroy()` exige o contexto de proprietário `Self`, por isso a chamada só está disponível para a máquina virtual de quem colocou o prop na cena e para scripts de mundo. As alterações de transforms ficam restritas à hierarquia sob a raiz do prop, e a escrita de valores de entrada com `CVRInput.Set*` só surte efeito em máquinas virtuais de mundo.

## Padrões para scripts de prop [#patterns-that-work]

O retorno de `WasmUtils.GetOwnerContext()` indica se o jogador local colocou o prop na cena. O valor é `Self` no cliente desse jogador e `Other` nos demais. Use `[WasmSerialized]` nos campos de estado específicos do prop que precisam conservar em tempo de execução os valores definidos no Inspector. Como `prop.GetRootTransform()` e `prop.GetRootObject()` são chamadas ao host, guarde os resultados em `Start` para reutilizá-los.

Para manter o estado em rede, atribua autoridade a quem colocou o prop na cena e faça com que os outros clientes verifiquem o remetente antes de aplicar as mensagens recebidas. Como outro cliente pode carregar a cópia do prop bem depois do cliente com autoridade, faça a cópia solicitar o estado atual a quem colocou o prop na cena em `Start`.

## Erros comuns [#common-mistakes]

O estado do prop se perde quando ele sai da cena. Quando o prop é colocado novamente, o jogo cria outra máquina virtual, e props não têm API de armazenamento.

O evento `OnPropSpawned` pode se referir a outro prop, pois é disparado para cada prop colocado na cena do cliente. Para executar código quando o próprio prop for carregado, use `Start`.

Como as chamadas exclusivas de mundos retornam valores padrão sem lançar exceções em props, uma chamada incompatível pode passar despercebida. Antes de adaptar código de mundo, consulte a lista de recursos em [Exemplos de scripts para mundos](../world/index.md). O atributo `[DefaultExecutionOrder]` só ordena comportamentos WASM dentro da mesma máquina virtual e, portanto, não altera a ordem em relação ao Unity.

## Exemplo desta seção [#included-in-this-book]

No exemplo do [Dado interativo](/wasm/examples/prop/dice-roller/), quem colocou o prop na cena faz o lançamento, todos veem o mesmo resultado e quem carrega o prop mais tarde solicita a face atual.

## Tópicos relacionados [#related]

O modelo de acesso está em [Permissões](/wasm/permissions/) e as assinaturas dos eventos de prop estão em [Eventos](/wasm/events/#prop-events). Para padrões que atribuem autoridade ao proprietário, consulte [Rede](/wasm/networking/). Os nomes exatos dos bindings constam em [Funções do host do CVR](/wasm/api/cvr-bindings/#prop).
