---
title: "Sincronização e perfis do AAS"
description: "Parâmetros do Animator sincronizados pelas Advanced Avatar Settings, consumo do limite de 3200 bits, frequência de envio, nomes usados pelo menu, dados salvos em perfis e mensagens de falha de sincronização no log."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "a160c41863ae"
---

As Advanced Avatar Settings (AAS) permitem que os parâmetros personalizados do Animator cheguem aos outros jogadores. Esses parâmetros só são sincronizados quando a caixa de seleção Advanced Settings no [CVR Avatar](/cck/components/cvr-avatar) está marcada (a caixa no cabeçalho da seção expansível Advanced Settings). Todos compartilham um limite de 3200 bits, com 32 bits por valor de ponto flutuante ou inteiro sincronizado e 8 bits por grupo de até oito booleanos. Os parâmetros que excedem o limite ficam restritos ao cliente local. Os itens de cor e joystick do menu exigem sufixos nos nomes dos parâmetros (`-r`, `-g`, `-b` e `-x`, `-y`, `-z`), e somente parâmetros associados a um item do menu são salvos em perfis.

## Critérios de sincronização [#which-parameters-sync]

Ao carregar o avatar, o jogo percorre uma vez os parâmetros do `Animator` na ordem do controlador. Para que um parâmetro seja sincronizado, todas estas condições precisam ser atendidas: a caixa Advanced Settings no CVR Avatar está marcada, o nome não começa com `#`, o parâmetro não é do tipo Trigger, não é um [parâmetro principal](/avatars/animator-parameters/) nem é controlado por uma curva de animação, e ainda cabe no limite.

O menu Advanced Settings não determina quais parâmetros são sincronizados. Todo parâmetro do controlador que atende aos critérios consome parte do limite, inclusive parâmetros que já não estão em uso. Se a caixa Advanced Settings estiver desmarcada no avatar, nenhum parâmetro personalizado será sincronizado.

## Limite de bits para sincronização [#bit-budget]

| Tipo de parâmetro | Consumo |
| --- | --- |
| Float | 32 bits |
| Int | 32 bits (toda a faixa de valores inteiros é sincronizada) |
| Bool | 8 bits para o primeiro booleano de cada grupo de oito e `0` para os sete seguintes |
| Trigger | 0 (sempre local) |

O jogo verifica um parâmetro de cada vez, na ordem do controlador. Se a inclusão de um parâmetro ultrapassar os 3200 bits, o jogo o ignora para fins de sincronização e ele permanece local. Parâmetros posteriores de menor custo ainda podem caber, como um booleano que aproveita um grupo já iniciado. Deixe alguns bits livres, pois o jogo não emite nenhum aviso quando exclui um parâmetro.

O CCK exibe a contagem na seção expansível Advanced Settings do CVR Avatar com o texto `(current, generated) of 3200 Synced Bits used`. O primeiro número corresponde ao controlador de Animation Overrides em uso, e o segundo ao controlador que o CCK geraria a partir dos itens do menu. O CCK inclui na contagem os parâmetros controlados por curvas de animação, que o jogo exclui. Por isso, o valor exibido pode ser um pouco maior que o consumo real no jogo.

## Transmissão dos valores aos outros jogadores [#how-values-reach-other-players]

Os clientes dos outros jogadores só aplicam os valores quando as respectivas cópias do avatar contêm os mesmos parâmetros sincronizados, com nomes e tipos iguais na mesma ordem. Isso ocorre quando todos carregam o mesmo conteúdo enviado. Uma cópia diferente, geralmente porque um cliente ainda tem uma versão anterior, ignora os valores recebidos, mantém os valores padrão e registra a segunda mensagem da seção [Falhas de sincronização](#when-sync-fails).

O cliente de quem usa o avatar envia os valores sincronizados que mudaram aproximadamente a cada quatro ciclos do servidor (dez vezes por segundo à frequência padrão de 40, que o servidor pode alterar). Assim, um valor que muda e volta ao anterior entre dois envios pode nunca chegar aos outros jogadores. Um cliente que acaba de começar a receber os valores ou que perdeu uma atualização recebe primeiro o conjunto completo e ignora as alterações até recebê-lo.

Se o cliente de outro jogador terminar de carregar o avatar antes do cliente de quem o usa, mantém a própria cópia oculta até que o cliente de origem tenha carregado o avatar ou até receber a primeira pose e os valores. Os componentes e scripts do avatar ainda executam `Awake` e `OnEnable` antes da aplicação dos valores, portanto nesses momentos encontram os valores padrão do controlador. Antes da versão 2026.4.0, o receptor ativava o avatar e voltava a ocultá-lo durante a espera.

Enquanto aguarda, esse jogador vê o [Lookalike](/avatars/lookalikes) ou a figura substituta, com a mensagem Waiting for wearer abaixo da placa de identificação de quem usa o avatar. Uma cópia em espera já não atrasa o carregamento de outros avatares no cliente receptor. Se o cliente de quem usa o avatar informar uma falha de carregamento (por exemplo, porque um script do avatar não conclui a inicialização ou porque os filtros do próprio cliente o bloqueiam), os outros jogadores interrompem o carregamento de suas cópias e exibem o estado de falha: a figura substituta como um holograma vermelho, com Failed to load abaixo da placa de identificação. Quando o cliente de origem informar que carregou o avatar, os demais voltam a carregá-lo. Durante o download do avatar, o cliente de origem informa o progresso pelo menos a cada 20 segundos, enquanto houver avanço. Assim, um download lento deixa de parecer uma falha para os outros jogadores.

## Itens de Advanced Settings e nomes dos parâmetros [#advanced-settings-entries-and-parameter-names]

O jogo lê cada item de Advanced Settings e registra os nomes dos parâmetros do Animator que ele controla, com base no nome do parâmetro do item.

| Tipo de item | Parâmetros do Animator |
| --- | --- |
| Color | `<name>-r`, `<name>-g`, `<name>-b` |
| Joystick 3D, Input Vector 3 | `<name>-x`, `<name>-y`, `<name>-z` |
| Joystick 2D, Input Vector 2 | `<name>-x`, `<name>-y` |
| Demais tipos (Toggle, Dropdown, Slider, Input Single) | `<name>` |

Um seletor de cor chamado `HairColor`, por exemplo, precisa dos parâmetros de ponto flutuante `HairColor-r`, `HairColor-g` e `HairColor-b` no controlador. Um único parâmetro chamado `HairColor` não recebe valores do seletor. A associação pelo nome a um item do menu é o que permite incluir um parâmetro em perfis.

## Perfis [#profiles]

Um perfil guarda o valor de cada parâmetro associado a um item do menu no momento em que o jogador salva o perfil, exceto os parâmetros principais e os controlados por curvas de animação. Um parâmetro controlado apenas por gatilhos, drivers, fluxos de parâmetros ou OSC ainda é sincronizado se couber no limite, mas nunca é salvo.

Ao carregar o avatar, o jogo aplica primeiro os valores padrão dos itens do menu e depois carrega o último perfil selecionado pelo jogador para aquele avatar, se houver algum. Ao carregar um perfil pelo menu ou por OSC com `/avatar/profile/change`, o jogo escreve cada valor salvo pelo mesmo mecanismo de escrita usado pelo menu, de modo que o valor é sincronizado como uma alteração no menu. Apenas o avatar local recebe os valores padrão e os perfis dessa forma. As cópias nos demais clientes recebem os valores pela sincronização.

O jogo guarda os perfis de cada avatar em um único arquivo, `<avatar id>.advavtr`, na pasta `AvatarsAdvancedSettingsProfiles` dentro da pasta de dados do jogo (a pasta que contém `Player.log`, conforme descrito em [Logs do jogo](/logs/)). Exclua o arquivo para restaurar os valores padrão do avatar e remover todos os perfis salvos. O perfil identifica os parâmetros apenas pelo nome, por isso os perfis antigos deixam de definir o valor de um parâmetro após sua renomeação.

## Falhas de sincronização [#when-sync-fails]

As mensagens abaixo no log do jogo indicam uma falha.

| Mensagem do log | Significado |
| --- | --- |
| `Could not lay out the synced parameters of <avatar>, none of them will sync: <reason>` | O cliente de quem usa o avatar não conseguiu montar o layout de sincronização. Nenhum parâmetro personalizado do avatar é sincronizado. |
| `Ignoring <player>'s avatar settings, their copy of the avatar has different parameters from ours` | A cópia do avatar no cliente receptor tem um conjunto de parâmetros sincronizados diferente, geralmente porque os dois clientes carregaram versões diferentes do avatar. Essa cópia mantém os valores padrão. |

Para testar a sincronização, altere um item do menu em um cliente e observe o avatar em outro cliente na mesma instância. Os parâmetros que mudam apenas na tela do cliente de origem são locais. Verifique o prefixo `#`, o tipo, o limite de bits e a caixa Advanced Settings no CVR Avatar. Faça o teste com o avatar enviado. Enquanto o jogador usa um avatar de Build & Test, ele aparece como Incompatible para os outros jogadores (que veem a figura substituta) e o jogo não envia nenhum dos valores de seus parâmetros (consulte [Teste de builds locais](/cck/testing-and-performance#testing-local-builds)).
