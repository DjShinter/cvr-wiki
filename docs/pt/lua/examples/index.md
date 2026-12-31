---
title: "Exemplos de scripts Lua"
description: "Scripts Lua completos para o ChilloutVR, com o tipo de conteúdo indicado, a configuração necessária e orientações de teste."
tags: [lua, example]
sourceHash: "6b0aeca5daaf"
---

Cada exemplo contém um script completo para um `CVR Lua ClientBehaviour`, a configuração necessária e os resultados esperados durante o teste. Os exemplos são escritos para tipos específicos de conteúdo, pois as permissões do script dependem de ele estar em um avatar, prop ou mundo (consulte [Contexto e permissões](/lua/api/context-and-permissions/)). Confira as orientações antes de reutilizar um script em outro tipo de conteúdo.

| Exemplo | Conteúdo | Funcionamento |
|---------|---------|--------------|
| [Cubo giratório](/lua/examples/funny-cube/) | Prop | Gira um prop em torno de um eixo aleatório e muda sua posição. |
| [Desativação de um GameObject no mundo inicial](/lua/examples/instances-disable-go-in-home/) | Qualquer tipo | Oculta um objeto enquanto o jogador está na instância do mundo inicial. |
| [Teletransporte para fora da água](/lua/examples/player-teleport-away-from-water/) | Mundo | Teletransporta o jogador quando fica totalmente submerso. |
| [Impulso com o gesto de polegar para cima](/lua/examples/player-thumbs-up-launch/) | Mundo | Lança o jogador para cima quando ele faz o gesto de polegar para cima com as duas mãos. |
| [Raycast a partir do ponto de vista](/lua/examples/viewpoint-raycast/) | Avatar | Lança um raio a partir do ponto de vista de quem usa o avatar. |
| [Imagens do perfil e do avatar](/lua/examples/player-profile-picture/) | Qualquer tipo | Exibe a imagem do perfil do jogador e a do avatar em dois planos. |
| [Persistência de dados](/lua/examples/persistence/) | Mundo | Salva e carrega configurações e progresso no computador do jogador. |
| [Geração de malha em tempo de execução (cubo que balança)](/lua/examples/runtime-mesh-gen/) | Mundo | Cria e anima uma malha por código. |
| [Envio de eventos personalizados a um script](/lua/examples/sending-events-to-a-script/) | Qualquer tipo | Chama uma função de outro script. |

Para testar qualquer exemplo, envie o conteúdo pelo CCK e carregue-o no jogo na branch public-scripting ou public-nightly. As mensagens de `print` e os erros do script aparecem no console Lua do menu principal e em `Player.log`. Quando um erro interrompe um script, ele permanece parado até que o prop seja colocado novamente na cena, o avatar seja recarregado ou o jogador entre novamente no mundo.
