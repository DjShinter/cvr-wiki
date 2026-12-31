---
title: "Lookalikes"
description: "O que os outros jogadores veem quando um avatar não é exibido: Lookalike gerado para cada avatar enviado, figura substituta, configurações e testes."
tags: [avatars, runtime, content-filter]
source: "ABI_RC.Systems.Lookalikes.LookalikeSystem (Assembly-CSharp.dll)"
sourceHash: "43b9e84eaffb"
---

O Lookalike é uma cópia leve de um avatar enviado, gerada pelos servidores do ChilloutVR. Os clientes dos outros jogadores exibem essa cópia no lugar do avatar sempre que ele não é mostrado, seja durante o download, quando está oculto pela distância, quando os filtros o bloqueiam ou quando não há uma versão compatível com a plataforma desses jogadores. O recurso dispensa configurações no Unity, mas cabe ao proprietário do avatar decidir se os outros jogadores recebem o Lookalike. É importante conhecer os limites do que ele consegue representar.

## Características do Lookalike [#what-a-lookalike-is]

O CCK 4.0.3-Preview.2 não tem componente nem configuração para Lookalikes, pois os servidores geram a cópia a partir do avatar enviado. Quando um jogador usa um avatar, cada cliente que pode exibir o Lookalike baixa a cópia como qualquer outro conteúdo, de modo que ela fique disponível sempre que o avatar não for exibido. O download do Lookalike ocorre mesmo quando o avatar excede os limites de tamanho de quem visualiza a cena, pois esses limites se aplicam apenas ao avatar.

O Lookalike tem até três níveis de detalhe. Cada nível contém uma malha com uma textura comprimida de até 8192 por 8192 pixels. No caso de um avatar humanoide, a malha é deformada por uma cópia do esqueleto do avatar. No caso de um avatar genérico, o Lookalike é um modelo estático. O arquivo também armazena um ponto de vista e um ponto de voz.

O jogo renderiza o Lookalike com um shader próprio, sem usar os materiais do avatar. A iluminação vem das luzes e das sondas de luz do mundo, sem usar sondas de reflexão. No PC, o nível de maior detalhe usa sombreamento completo e projeta e recebe sombras em tempo real. Os dois níveis mais simples e todos os níveis no Android usam iluminação por vértice e não têm sombras. Os Lookalikes dos outros jogadores são renderizados na camada `PlayerNetwork` (10), assim como os avatares, de modo que espelhos e câmeras que mostram outros jogadores também mostram os Lookalikes.

## Exibição para outros jogadores [#when-other-players-see-it]

Para cada jogador remoto cujo avatar não é exibido, o cliente de quem visualiza a cena escolhe uma de três representações: o Lookalike do jogador, a figura substituta ou o modelo genérico de substituição. A figura substituta é um modelo integrado ao jogo. Ela recebe as cores primária e secundária do jogador e se movimenta da mesma forma que um Lookalike.

| Situação no cliente de quem visualiza a cena | O que esse jogador vê |
| --- | --- |
| O avatar está na fila, em download, em preparação ou a cópia no cliente remoto aguarda o cliente de quem usa o avatar | Lookalike do avatar |
| Avatar Distance Disabling oculta o avatar (Disable Avatars at Distance ou Max Shown Avatar Limit), inclusive depois de Unload Hidden Avatars After descarregá-lo | Lookalike do avatar, enquanto o jogador estiver no campo de visão ou Cull Avatars by View estiver desativada |
| Cull Avatars by View oculta o jogador por ele estar fora do campo de visão | Nada |
| A configuração Show Avatars for, o limite de tamanho de download ou descomprimido, ou o filtro das tags Flashing Effects, Screen Effects ou Jumpscare bloqueia o avatar | Lookalike do avatar |
| Não há versão compatível com o cliente (por exemplo, um avatar exclusivo de PC visualizado no Android), o conteúdo enviado é incompatível com o jogo ou os servidores ainda o processam | Lookalike do avatar |
| Quem visualiza a cena selecionou Force Lookalike para o jogador ou para o avatar | Lookalike do avatar |
| Não há Lookalike disponível, pois nenhuma cópia foi enviada para o avatar (por exemplo, porque o proprietário desativou o recurso) ou houve falha ao baixar ou ler o arquivo | Figura substituta |
| A configuração Show Lookalikes for exclui o jogador | Figura substituta |
| Quem visualiza a cena forçou a ocultação do avatar | Figura substituta |
| O avatar está bloqueado por conteúdo adulto ou pela tag Explicit, Suggestive, Violence, Gore ou Horror, e o proprietário não declarou que a versão gerada está livre das tags do avatar | Figura substituta |
| O avatar foi removido ou seu processamento no servidor está pausado | Figura substituta |
| O jogador usa um avatar de Build & Test ou pré-visualiza o próprio Lookalike | Figura substituta (Lookalike somente se o servidor enviar um) |
| Houve falha ao carregar a cópia do avatar, o processamento no servidor falhou ou o cliente de quem usa o avatar informou que não conseguiu carregá-lo | Figura substituta na forma de um holograma vermelho |

Enquanto o avatar ainda está em carregamento e nenhum Lookalike é exibido em seu lugar (o jogador está excluído pela configuração de quem visualiza a cena, o avatar não tem Lookalike ou o próprio Lookalike ainda está em carregamento), o jogo renderiza a figura substituta como um holograma.

Se o jogador usa um avatar genérico ou um avatar para o qual o próprio cliente não conseguiu configurar a IK, os clientes remotos trocam o Lookalike humanoide ou a figura substituta pelo modelo genérico de substituição do jogo, ajustado à altura do jogador (consulte [Escala e culling](/avatars/scaling-and-culling)). O Lookalike gerado a partir de um avatar genérico é usado normalmente, e o holograma vermelho de falha nunca é substituído.

Se o Lookalike só ficar disponível enquanto o jogador já estiver usando o avatar, os clientes remotos passam a exibi-lo assim que o servidor o envia. Enquanto as configurações de culling desses clientes ocultam o jogador, eles também adiam o download do avatar, de modo que o jogador continue aparecendo como Lookalike até voltar ao alcance de exibição.

## Movimento [#how-it-moves]

A cada quadro, o jogo posiciona o Lookalike com base nos dados de IK recebidos pela rede. Os ossos humanoides, inclusive os dos dedos, acompanham a pose que o cliente remoto recebe do jogador. O quadril também acompanha essa pose, exceto por um breve momento logo após o cliente do jogador trocar o modelo em uso, quando o quadril permanece na posição de repouso. Os ossos fora do rig humanoide (cabelo, cauda, orelhas, saia e acessórios) permanecem na pose de repouso.

O Lookalike não tem blendshapes, por isso não apresenta expressões faciais, visemas, piscadas nem movimento dos olhos. Alternâncias, animações de materiais, partículas, luzes, áudio, Dynamic Bones, Magica Cloth, restrições e scripts do avatar também não funcionam no Lookalike.

Os dedos do Lookalike reproduzem a pose dos dedos do avatar a partir dos dados de IK recebidos pela rede. Assim, os efeitos das animações de gestos ou do rastreamento dos dedos sobre os dedos do avatar aparecem no Lookalike, desde que o cliente remoto receba os dados dos dedos. Para isso, o jogador precisa estar no campo de visão e suficientemente próximo. Quando um jogador aparece como Lookalike por estar oculto pela distância ou pela classificação por distância, o cliente de quem o visualiza solicita somente os dados do corpo, e os dedos deixam de acompanhar a pose. Consulte [Gestos das mãos](/avatars/hand-gestures) para entender como os gestos são produzidos.

O tamanho do Lookalike acompanha a altura atual dos olhos do jogador, de modo que a escala universal também se aplica a ele. O Lookalike de um avatar genérico é um modelo estático ajustado à altura do jogador. Enquanto o Lookalike é exibido, a placa de identificação do jogador fica acima da cabeça do modelo, e a voz e o ponto de vista acompanham a cabeça.

## Níveis de detalhe [#detail-levels]

O nível de detalhe exibido depende da proporção entre a altura total do Lookalike na tela e a altura da tela, considerando a câmera mais próxima entre as que participam do cálculo de culling (consulte [Câmeras consideradas no culling](/avatars/scaling-and-culling#cameras-that-count)).

| | PC | Android |
| --- | --- | --- |
| Nível de maior detalhe | A partir de cerca de 6% da altura da tela | A partir de cerca de 18% |
| Nível intermediário | A partir de cerca de 2% | A partir de cerca de 6% |
| Nível mais simples | Abaixo desse valor | Abaixo desse valor |
| Lookalikes no nível de maior detalhe simultaneamente | Sem limite | 20 |
| Sombreamento completo e sombras em tempo real | Nível de maior detalhe | Nenhum |
| Limite de tempo para montar Lookalikes por quadro | 2 ms | 1 ms |

O jogo carrega primeiro os dois níveis mais simples e carrega o nível de maior detalhe somente enquanto o Lookalike ocupa espaço suficiente na tela para precisar dele. O jogo descarrega esse nível cerca de 10 segundos após a última vez que ele foi necessário. Assim, o Lookalike pode demorar um pouco para ganhar nitidez quando alguém se aproxima, e em uma instância cheia os novos Lookalikes podem levar alguns quadros para aparecer.

## Tags e filtros de conteúdo [#content-tags-and-filters]

O cliente de quem visualiza a cena só usa o Lookalike quando todos os motivos para não exibir o avatar estão entre os seguintes: o avatar ainda está em carregamento ou está oculto por Avatar Distance Disabling, pela configuração Show Avatars for, pelo limite de tamanho de download ou descomprimido, pelo filtro das tags Flashing Effects, Screen Effects ou Jumpscare, por um envio incompatível ou ainda em processamento, pelo uso de um avatar de Build & Test ou pela pré-visualização do Lookalike, ou por Force Lookalike. Além disso, a configuração Show Lookalikes for de quem visualiza a cena precisa incluir o jogador, a menos que a exibição do Lookalike tenha sido forçada.

O filtro de conteúdo adulto (avatar com a tag `Explicit` ou `Gore` quando quem visualiza a cena desativou o conteúdo adulto) e os filtros das tags `Explicit`, `Suggestive`, `Violence`, `Gore` e `Horror` também ocultam o Lookalike, a menos que o proprietário tenha declarado que a versão gerada atual está livre das tags do avatar. Quando essa opção está ativa, esses motivos também permitem a exibição do Lookalike. Quem forçou a ocultação do jogador ou teve uma falha ao carregar a cópia do avatar sempre vê a figura substituta.

A página oficial sobre Lookalikes informa que qualquer tag de conteúdo bloqueada oculta o Lookalike. Na build atual do jogo, isso vale para Explicit, Suggestive, Violence, Gore e Horror, mas quem bloqueia Flashing Effects, Screen Effects ou Jumpscare ainda vê o Lookalike. A ordem completa das verificações dos filtros está em [Filtragem de conteúdo](/cck/content-filtering#mature-content-and-content-tags).

## Opções dos jogadores [#what-players-choose]

| Opção | Local | Funcionamento |
| --- | --- | --- |
| Show Lookalikes for | Settings, Content Filters (salva como `ContentFilterLookalikes`) | Nobody, Friends ou Everyone (padrão). Friends significa que quem usa o avatar pertence à lista de amigos do jogador que visualiza a cena. Quem fica de fora aparece como figura substituta sempre que apareceria como Lookalike. Tanto uma alteração nessa opção quanto uma mudança na lista de amigos têm efeito imediato sobre todos na instância. |
| Avatar Visibility | Quick Menu, na página de um jogador | Force Hide, Force Lookalike, Use Content Filter (padrão) ou Force Show. |
| Opção de moderação pessoal de um avatar | Configuração de moderação pessoal do avatar | Inclui a mesma opção de Lookalike, que se aplica a todos os jogadores que usam aquele avatar. A escolha feita para o jogador prevalece sobre a escolha feita para o avatar. |
| Avatar Distance Disabling | Settings, Content Filters | Os avatares ocultos por essa opção aparecem como Lookalikes. Em configurações novas, a opção vem ativada a 25 m, inclusive para amigos (consulte [Escala e culling](/avatars/scaling-and-culling#why-an-avatar-gets-culled)). |
| Highlight Players As Capsule | Configuração do jogador (`GeneralPlayerHighlightCapsule`, desativada por padrão e sempre ativada no Android) | Ao apontar para qualquer jogador, o jogo destaca uma cápsula em vez do avatar. Para um jogador exibido como Lookalike ou figura substituta, o destaque sempre usa a cápsula. |

Force Lookalike sempre exibe o Lookalike daquele jogador, com o status Lookalike, mesmo que Show Lookalikes for o exclua. O cliente que selecionou essa opção nunca baixa o avatar do jogador. A única exceção é o conteúdo adulto. Se o avatar tiver a tag `Explicit` ou `Gore` e o conteúdo adulto estiver desativado, o status será Mature, e o Lookalike só será exibido se o proprietário tiver declarado que a versão gerada está livre das tags do avatar e se Show Lookalikes for incluir o jogador. Caso contrário, aparece a figura substituta. Force Hide exibe a figura substituta com o status Self Moderation, e Force Show acrescenta o status Shown assim que o avatar termina de carregar.

## Status na placa de identificação [#the-nameplate-status]

O motivo pelo qual o avatar de um jogador não aparece e o progresso do carregamento ficam em uma linha curta de status na placa de identificação. Essa linha só aparece enquanto a própria placa estiver visível, o que exige que o jogador esteja no campo de visão e a até 25 m de distância. Um jogador cujo avatar carregado está oculto pela distância não apresenta status, a menos que a exibição do avatar tenha sido forçada (Shown) ou que o Lookalike exibido em seu lugar ainda esteja em carregamento (Loading). Estes são os textos exatamente como o jogo os exibe:

| Status | Quando aparece |
| --- | --- |
| Queued | O download do avatar aguarda na fila ou espera o jogador voltar ao alcance de exibição. |
| Downloading N% | O avatar está em download. |
| Loading | O download do avatar terminou e o jogo está preparando o avatar, ou o Lookalike exibido em seu lugar ainda está em carregamento. |
| Waiting for wearer | A cópia está pronta e aguarda o cliente de quem usa o avatar terminar de carregá-lo e enviar a pose e as configurações do avatar (consulte [Sincronização e perfis do AAS](/avatars/aas-bookkeeping#how-values-reach-other-players)). |
| Processing | Os servidores do ChilloutVR ainda processam o avatar. |
| Processing paused | O processamento no servidor está pausado para manutenção. |
| Failed to load | Não foi possível carregar o bundle, houve falha na preparação (por exemplo, um script Lua ou WASM não terminou a inicialização em 30 segundos), houve falha no processamento no servidor ou o cliente de quem usa o avatar informou que não conseguiu carregá-lo. |
| Removed | O avatar não está mais disponível. |
| Incompatible | Não há versão compatível com o cliente que visualiza a cena (plataforma incorreta, versão incompatível ou ausência de chave válida), ou o jogador usa um avatar de Build & Test ou pré-visualiza o Lookalike. |
| Download size, Decompressed size | O avatar excede o limite de tamanho de download ou descomprimido de quem visualiza a cena. |
| Mature | O avatar tem a tag `Explicit` ou `Gore` e quem visualiza a cena desativou o conteúdo adulto. |
| Lookalike | Quem visualiza a cena selecionou Force Lookalike. |
| Self Moderation | Quem visualiza a cena forçou a ocultação do jogador ou do avatar. |
| Visibility | A configuração Show Avatars for de quem visualiza a cena oculta o avatar. |
| Explicit, Suggestive, Flashing Effects, Screen Effects, Violence, Gore, Horror, Jumpscare | Uma tag filtrada por quem visualiza a cena. |
| Shown | Quem visualiza a cena selecionou Force Show e o avatar terminou de carregar. |
| Not logged in | Na própria placa de identificação do jogador, na sala de login. |

Quando há vários motivos, o status indica o primeiro deles na ordem Self Moderation, Visibility e, depois, as tags na ordem da tabela. O jogo acrescenta ` +`, como em `Visibility +`.

## Configurações do próprio Lookalike [#your-lookalike-settings]

A página de detalhes de um avatar enviado pelo próprio jogador tem um painel de Lookalike, que não aparece nos avatares de outros jogadores. O painel exibe o Lookalike na pose de repouso, no nível de maior detalhe que o jogo conseguiu carregar em cerca de 5 segundos. Arraste o modelo para girá-lo. O painel tem duas opções que ficam armazenadas nos servidores do ChilloutVR para aquele avatar. Os rótulos abaixo são os usados na documentação oficial:

| Opção | Funcionamento |
| --- | --- |
| Show my Lookalike to others | Define se os outros jogadores recebem o Lookalike. Com a opção desativada, eles não recebem a cópia e veem a figura substituta sempre que veriam o Lookalike. |
| My Lookalike has none of my avatar's tags | Permite exibir o Lookalike para jogadores que veriam a figura substituta por causa do conteúdo adulto do avatar ou de uma tag Explicit, Suggestive, Violence, Gore ou Horror. A opção se aplica a uma versão gerada específica. |

Ao salvar, o jogo exibe uma destas mensagens:

| Mensagem | Significado |
| --- | --- |
| Lookalike settings saved. Switch avatars or rejoin to update other players. | Configurações salvas. Os jogadores que já estão na instância só recebem a alteração depois que o proprietário troca de avatar ou entra novamente na instância. |
| This lookalike was replaced. Check the new preview before confirming. | Uma versão gerada mais recente substituiu a que estava em exibição. O painel agora mostra a nova versão. |
| Could not save lookalike settings. | Não foi possível salvar as configurações. |
| Unable to load your lookalike settings. Try again. | O painel não conseguiu obter as configurações. |

O jogo não permite solicitar uma nova geração. A página oficial [Lookalikes](https://docs.chilloutvr.net/cck/avatar/lookalikes/) explica como os servidores geram os Lookalikes, como solicitar uma nova geração no Community Hub e quais materiais apresentam resultados insatisfatórios na geração.

## Uso do próprio Lookalike [#wearing-your-lookalike]

A opção Wear Lookalike no painel coloca o Lookalike daquele avatar em uso, apenas no cliente local, para permitir a observação em um espelho e o teste dos movimentos. É necessário estar usando um avatar enviado cujo carregamento tenha terminado. O jogo consulta novamente as configurações, espera até 5 segundos pelo nível de maior detalhe e troca o avatar pelo Lookalike em um rig humanoide controlado pela IK do jogador (o Lookalike de um avatar genérico é usado como modelo estático). Em seguida, aparece a mensagem "Wearing lookalike locally".

| Mensagem | Significado |
| --- | --- |
| Load your regular avatar before previewing a lookalike. | O jogador não usa um avatar enviado, o avatar ainda está em carregamento, o jogador usa um avatar de Build & Test ou já está em uma pré-visualização. |
| No owner preview is available for this avatar on this platform. | O jogo não conseguiu obter as configurações do Lookalike ou não há Lookalike desse avatar para a plataforma do jogador. |
| The lookalike changed. Review the new bake first. | A versão gerada mudou desde a abertura do painel. O painel agora exibe a nova versão. |
| Could not load the owner preview. | O jogo encontrou um erro ao iniciar a pré-visualização. |
| Failed to wear the lookalike. | Não foi possível carregar o arquivo ou montar o rig. No segundo caso, o jogo carrega novamente o avatar. |

Durante a pré-visualização, os outros jogadores veem o jogador como em um teste local, com a figura substituta nas cores do jogador e o status Incompatible, e não recebem nenhuma das configurações do avatar. A opção Reload Avatar encerra a pré-visualização ao carregar o avatar que estava em uso anteriormente. Trocar de avatar também encerra a pré-visualização.

## Carregamento do próprio avatar [#your-own-avatar-while-it-loads]

Enquanto o próprio avatar do jogador está em download e carregamento, o jogador usa a figura substituta nas cores definidas em suas configurações, renderizada como holograma em um rig humanoide controlado por IK. A altura escolhida é preservada durante a troca. A placa de identificação do jogador apresenta os status Queued, Downloading N% e Loading. Se o avatar não puder ser carregado ou estiver bloqueado no cliente local, por qualquer motivo exceto a sala de login, o jogador usa a figura substituta como holograma vermelho. Na sala de login, aparece a figura substituta normal com o status Not logged in. O próprio avatar do jogador nunca está sujeito aos limites de tamanho configurados por ele.

No modo desktop, a visão mantém o deslocamento em relação ao ponto de vista anterior enquanto o jogador usa a figura de carregamento, e faz uma transição suave para o ponto de vista do novo avatar assim que o carregamento termina.

## Aparência da versão gerada [#what-a-bake-can-show]

A aparência do Lookalike vem exclusivamente do resultado da geração, com uma textura por nível renderizada pelo shader do jogo. Elementos que dependem dos shaders do avatar em tempo de execução, de blendshapes ou de animações não podem aparecer no Lookalike, assim como partículas ou qualquer elemento renderizado por scripts. Avatares genéricos também recebem Lookalikes, que são estáticos.

A opção referente às tags é armazenada por versão gerada e, portanto, vale para a versão exibida no painel. Quando o Lookalike está ausente, indisponível ou danificado, o jogo exibe a figura substituta. Mesmo quando o avatar não tem versão para a plataforma de quem visualiza a cena, o Lookalike aparece se estiver disponível.

## Ponteiros, destaque e scripts [#pointers-highlighting-and-scripts]

Um jogador exibido como Lookalike ou figura substituta em um cliente não tem nenhum dos colliders, ponteiros ou contatos do avatar nesse cliente. O jogo não adiciona esses elementos ao modelo de substituição. Resta apenas a cápsula do jogador, de modo que as mãos e a cabeça não podem acionar gatilhos ou contatos no cliente até o avatar ser exibido. A figura substituta que o jogador usa no próprio cliente durante o carregamento do avatar tem um rig humanoide e recebe os contatos gerados pelo jogo.

Os scripts não encontram um avatar para um jogador cujo avatar não está carregado naquele cliente. Em WASM, `Player.GetWornAvatar()` retorna `null` enquanto o avatar está em carregamento, aguarda o cliente de quem o usa, está bloqueado ou filtrado, tem a exibição como Lookalike forçada ou foi descarregado depois de permanecer oculto por tempo demais. Se o jogador aparece como Lookalike apenas por estar oculto pela distância ou pela classificação por distância, a chamada ainda retorna o avatar com a raiz inativa, até que ele seja descarregado (consulte [Parâmetros do Animator](/avatars/animator-parameters#scripting-view)). Os eventos de Lua de carregamento e remoção de avatares só são disparados para avatares reais, nunca para um Lookalike ou uma figura substituta. O ponto de vista e o ponto de voz de um jogador remoto (em WASM, `Player.GetViewPoint()` e `GetVoicePoint()`) acompanham a cabeça do Lookalike enquanto ele está em exibição.

## Linhas de log [#log-lines]

Estas linhas em `Player.log` (consulte [Logs do jogo](/logs/)) explicam por que um Lookalike não apareceu ou não pôde ser usado:

| Linha de log | Significado |
| --- | --- |
| `Lookalike for avatar <id> could not be read: <reason>` | Não foi possível descriptografar ou ler o arquivo baixado (se o download do Lookalike falhar, o log registra `Unable to finish download job for lookalike/<id>`). Entre os motivos estão `Not a lookalike file`, `Lookalike file is cut short`, `Lookalike file is damaged`, `Lookalike file has a broken header`, `Lookalike file has a broken level <n>` e `Lookalike file ended early`. Se a falha ocorrer no carregamento inicial do Lookalike, o cliente que a registrou exibe a figura substituta. Se ocorrer depois, no nível de maior detalhe, o Lookalike continua nos níveis mais simples. |
| `Lookalike for avatar <id> could not be created: <reason>` | O arquivo foi lido, mas não foi possível montar um nível. Aplica-se a mesma regra da linha anterior. |
| `Lookalike <key> cannot be worn: its file could not be loaded` (ou `its rig could not be built`) | A opção Wear Lookalike falhou. |
| `Lookalike of avatar <id> cannot be worn: <reason>` | Não foi possível montar o rig para Wear Lookalike, por exemplo, `its file has no usable humanoid`. |
| `Could not display lookalike: <reason>` | A pré-visualização no painel de Lookalike falhou. |
| `Avatar announced for <name>: reason ..., avatar <id>, number <n>, failed job <id>` | O servidor anunciou um avatar cujo processamento falhou. Informe o ID da tarefa de processamento ao relatar a falha. |

## Testes [#testing]

1. Abra a página de detalhes de um avatar enviado, abra o painel de Lookalike e gire a pré-visualização para verificar a versão gerada.
2. Pressione Wear Lookalike, movimente-se diante de um espelho e observe como a malha do Lookalike se deforma.
3. Recarregue o avatar e entre em uma instância com um segundo cliente ou um amigo. No Quick Menu do outro cliente, defina Avatar Visibility do avatar em teste como Force Lookalike e confira se o Lookalike aparece com o status Lookalike. Faça gestos perto desse jogador. Os dedos do Lookalike acompanham os do avatar, enquanto o rosto permanece imóvel.
4. Se o avatar tiver tags de conteúdo, faça o teste com uma conta que as bloqueie, antes e depois de alterar a opção referente às tags. A alteração salva só chega aos outros jogadores depois de trocar de avatar ou entrar novamente na instância.
5. Retorne Avatar Visibility para Use Content Filter.

## Tópicos relacionados [#related]

[Escala e culling](/avatars/scaling-and-culling) aborda a ocultação por distância e os avatares genéricos, [Filtragem de conteúdo](/cck/content-filtering) explica os filtros e a ordem das verificações, e [Ferramentas de teste e desempenho](/cck/testing-and-performance#local-test-avatars-and-other-players) mostra o que os outros jogadores veem durante os testes.
