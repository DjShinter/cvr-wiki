---
title: "Desativação de um GameObject no mundo inicial"
description: "Ocultação de um GameObject do conteúdo enquanto o jogador local está em uma instância offline do mundo inicial, com InstancesAPI.IsHomeInstance e um objeto vinculado."
tags: [lua, example]
sourceHash: "67106baf3dd7"
---

Este script oculta um GameObject durante a permanência em uma instância offline do mundo inicial, por exemplo, uma placa que convida os visitantes a conhecer o mundo e que não faria sentido ali. O exemplo mostra como acessar outro objeto por meio de um objeto vinculado (Bound Object), verificar se o vínculo funcionou e consultar o estado da instância em `InstancesAPI`.

O script funciona em avatares, props e mundos, desde que o objeto a ocultar esteja no mesmo conteúdo, pois `SetActive` só funciona em objetos do conteúdo ao qual o script pertence.

## Configuração [#setup]

1. Adicione um `CVR Lua ClientBehaviour` a qualquer GameObject do conteúdo.
2. Em Bound Objects, clique em Add Bound Object, digite `TargetGameObject` como nome e arraste o objeto a ocultar para o campo de valor.
3. Crie um CVR Lua Script com o código a seguir e arraste-o para Script Asset.

## Código [#code]

```lua
-- Start is called before the first frame update
function Start()
    -- Get the bound GameObject
    local targetGameObject = BoundObjects.TargetGameObject
    if not targetGameObject then
        print("Error! Target GameObject not bound.")
        return
    end

    -- Check if the current instance is the home instance
    local isHomeInstance = InstancesAPI.IsHomeInstance

    if isHomeInstance then
        targetGameObject.SetActive(false)
        print("The current instance is the home instance. Disabling the target GameObject.")
    else
        print("The current instance is not the home instance. The target GameObject remains active.")
    end
end
```

## Funcionamento [#how-it-works]

`BoundObjects.TargetGameObject` vale `nil` quando a entrada está vazia ou aponta para algo fora do conteúdo do script. Por isso, o script verifica o valor antes de prosseguir e exibe uma mensagem caso o vínculo não tenha funcionado. Sem a verificação, chamar `SetActive` em `nil` geraria um erro e interromperia o script.

`InstancesAPI.IsHomeInstance` só vale `true` em uma instância offline do mundo inicial, ou seja, na cópia do mundo inicial que o jogo carrega sem conexão com um servidor. Isso ocorre, por exemplo, quando Home Instance Privacy (Settings, General) está em Offline ou quando o jogo não consegue criar uma instância online para o jogador. Com qualquer outra configuração de privacidade, ao iniciar o jogo ou voltar ao mundo inicial, o jogo cria uma instância online desse mundo. Nela, o valor é `false`, assim como nas demais instâncias. O script consulta o valor uma única vez, em `Start`, portanto o resultado corresponde à instância em que o conteúdo foi carregado.

A alteração ocorre somente nos clientes que executam o script. Em um mundo, todos os jogadores executam o script e verificam individualmente se estão na instância do mundo inicial. Em um avatar ou prop com a opção de execução ativada, somente o proprietário executa o script, portanto o objeto fica oculto apenas na tela dele.

## Teste [#test-it]

Defina um mundo que contenha o objeto como mundo inicial ou leve o avatar ou prop até lá, selecione Offline em Home Instance Privacy e volte ao mundo inicial. O objeto fica oculto e o console Lua exibe a mensagem "Disabling". Em qualquer instância online, inclusive a criada ao voltar ao mundo inicial com outra configuração de privacidade, o objeto permanece visível e o console exibe a outra mensagem. Se aparecer "Target GameObject not bound", confira a entrada em Bound Objects e o log do script para identificar a causa.
