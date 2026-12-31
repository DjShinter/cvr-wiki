---
title: "Filtragem de conteúdo"
description: "Carregamento de avatares, props e mundos no ChilloutVR: filtros, limites de tamanho, bloqueios, Lookalikes, processamento no servidor e filtros de shaders."
tags: [cck, avatars, props, worlds, content-filter, shaders]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "6862615d6623"
---

Todo avatar, prop e mundo passa pelo filtro de conteúdo do jogo antes de aparecer na cena. O jogo remove componentes proibidos e aqueles que o jogador que visualiza a cena desativou, substitui shaders quando necessário e copia materiais para cada instância carregada. Conhecer esse processo ajuda a entender por que um recurso funciona no editor e desaparece no jogo, e quais ajustes permitem que outros jogadores vejam o conteúdo como foi criado.

## Carregamento de conteúdo [#what-happens-when-content-loads]

1. Se os servidores do ChilloutVR ainda estiverem processando o envio, o jogo aguarda o término dessa etapa (consulte [Processamento no servidor](#server-processing)).
2. Antes de baixar um avatar, o jogo verifica se quem visualiza a cena pode exibi-lo, considerando a moderação pessoal, as tags de conteúdo, a configuração Show Avatars for e os limites de tamanho de download e descomprimido. Se o avatar estiver bloqueado, o jogo não o baixa e exibe o Lookalike de quem usa o avatar ou a figura substituta, com o motivo indicado pelo status na placa de identificação do jogador (consulte [Conteúdo bloqueado, Lookalikes e status na placa de identificação](#blocked-content-lookalikes-and-the-nameplate-status)). O jogo sempre baixa o avatar local e dispensa a verificação dos limites de tamanho do próprio jogador. Durante o carregamento, porém, a configuração de conteúdo adulto continua valendo para esse avatar, assim como os filtros de tags enquanto Filter Own Avatar estiver ativada (consulte [Conteúdo adulto e tags de conteúdo](#mature-content-and-content-tags)). Se esses filtros bloquearem o avatar, o jogador passa a usar a figura substituta como um holograma vermelho.
3. Ao carregar o bundle, o jogo verifica se o conteúdo enviado está marcado como incompatível com SPI. Essa indicação deixou de afetar avatares e props. Em mundos, ela serve apenas para determinar o uso da renderização alternativa manual em múltiplas passagens no modo VR (consulte [Shaders sem suporte a single pass instanced](#shaders-without-single-pass-instanced-support)). O jogo deixou de aplicar as [correções de conteúdo legado](#legacy-content-fixes) a bundles antigos.
4. Uma vez por bundle, o jogo remove todos os componentes de tipos não permitidos para aquele conteúdo (consulte as listas em [Componentes permitidos](/cck/allowed-components)), desativa chamadas Unity Event proibidas, redefine todas as tags dos GameObjects para `Untagged` e corrige as camadas.
5. Em seguida, o jogo prepara cada cópia colocada na cena conforme as configurações de quem a visualiza. Aplica os filtros do jogador, verifica os limites por cópia, move os avatares para as camadas de jogador e copia os materiais quando necessário. Quando muitos conteúdos são carregados ao mesmo tempo, o jogo distribui esse trabalho por vários quadros, por isso o conteúdo pode demorar um pouco para aparecer.
6. Se a preparação de uma cópia falhar, o jogo remove o avatar e os outros jogadores veem a figura substituta como um holograma vermelho, com o status Failed to load na placa de identificação de quem usa o avatar. Se apenas um componente apresentar falha, o jogo remove esse componente e continua a preparação.

Em mundos, as etapas 4 e 5 ocorrem juntas no carregamento da cena e se repetem para cada prefab que o mundo instancia depois. As configurações de filtragem de quem visualiza a cena não se aplicam a mundos. Nenhuma das opções abaixo remove recursos de um mundo.

## Configurações de filtragem [#filter-settings]

Cada jogador configura os filtros em Settings, na aba Content Filters, com uma lista para avatares e outra para props. Algumas configurações de colisão de avatares ficam na aba Interactions. Cada filtro tem três opções.

| Opção | Significado |
|--------|---------|
| Hide (Disable nas configurações de colisão) | Remove para todos. |
| Friends | Remove, exceto quando o conteúdo pertence a um amigo (avatares usados por amigos e props colocados na cena por amigos). O avatar e os props do jogador local também entram nessa exceção. |
| Show (Everyone nas configurações de colisão) | Nunca remove. |

A tabela indica o que cada configuração remove e o valor padrão. Um campo vazio na coluna de props indica que a configuração não tem uma versão para props.

| Configuração no menu | O que é removido | Padrão para avatares | Padrão para props |
|--------------|-----------|----------------|--------------|
| Loud Audio | Todos os componentes `AudioSource`, todos os componentes [CVR Particle Sound](/cck/components/cvr-particle-sound) e todos os filtros de áudio, independentemente do volume | Show | Show |
| Audio Filters | Filtros de áudio do Unity (chorus, distorção, eco, passa-altas, passa-baixas e reverberação) e `SteamAudioSource` | Friends | Friends |
| Long Range Audio | Os componentes permanecem. O jogo marca os componentes `AudioSource` e [CVR Particle Sound](/cck/components/cvr-particle-sound) do avatar ou prop como fontes de curto alcance (consulte [Áudio](#audio)) | Show | Show |
| Particle Systems | `ParticleSystem`, seu renderizador e campos de força | Show | Show |
| Cameras | `Camera`, `Projector`, [CVR Blitter](/cck/components/cvr-blitter), [CVR Blitter Controller](/cck/components/cvr-blitter-controller), [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater), [CVR Material Data Provider](/cck/components/cvr-material-data-provider), [CVR Render Controller](/cck/components/cvr-render-controller), [CVR Texture Property Parser](/cck/components/cvr-texture-property-parser) | Show | Show |
| Lights | `Light`. O módulo Lights dos sistemas de partículas também é desativado | Show | Show |
| Collider/Trigger (para props, na seção Prop Animator Triggers Interaction) | Colliders de caixa, cápsula, esfera e malha (e colliders de roda em avatares) | Show | Show |
| Enable Colliders (aba Interactions para avatares, Prop Physics Intercollision para props) | Em avatares, todos os colliders, exceto os gatilhos do avatar local. Em props, os colliders sólidos. Gatilhos e colliders de roda permanecem, mas deixam de colidir com o jogador local | Everyone | Everyone |
| Enable Selfcollision (opção de ativação na aba Interactions) | Colliders sólidos do avatar local quando a opção está desativada | On | |
| Enable Particle Collision (aba Interactions para avatares, Prop Physics Intercollision para props) | Colisão de partículas com a camada do jogador local | Everyone | Everyone |
| Bone Dynamics | Dynamic Bone e tecido e molas de ossos do Magica Cloth | Show | Show |
| Cloth Dynamics | Tecido de malha do Magica Cloth | Show | Show |
| Dynamics Colliders | Colliders de Dynamic Bone e Magica Cloth | Show | Show |
| Enable Movement Parent (aba Interactions, uma configuração para avatares e props) | [CVR Movement Parent](/cck/components/cvr-movement-parent) | Everyone | Everyone |
| Video Players | [CVR Video Player](/cck/components/cvr-video-player) | | Friends |
| Wind Zones | Zonas de vento do Unity e do Magica | | Show |
| Fluid Volumes | [Fluid Volume](/cck/components/fluid-volume) | | Show |
| Gravity Zones | [Gravity Zone](/cck/components/gravity-zone) | | Friends |
| Custom Shaders | Os componentes permanecem e os shaders são substituídos (veja abaixo) | Show | Show |
| Scripts | Os scripts Lua ficam sem iniciar. Na branch com suporte a scripts, os scripts WASM também são removidos | Friends | Friends |

Algumas descrições exibidas no menu são imprecisas. Loud Audio remove todas as fontes de áudio, inclusive as de baixo volume, e Long Range Audio reduz o alcance do áudio sem remover as fontes.

Na branch com suporte a scripts (public-scripting), o filtro Scripts remove scripts WASM de avatares e props. Assim, o cliente de quem os bloqueia pela configuração fica sem nenhuma cópia do script. Por padrão, os scripts continuam em execução para quem usa o avatar ou colocou o prop na cena e para os respectivos amigos. Como os filtros não se aplicam a mundos, os scripts de mundos são executados para todos.

Na lista de jogadores do Quick Menu, Avatar Visibility oferece Force Hide, Force Lookalike, Use Content Filter (padrão) e Force Show, enquanto Prop Visibility oferece Force Hide, Use Content Filter e Force Show. Quando um jogador força a exibição de um avatar pela moderação pessoal (Force Show, para quem usa o avatar ou para o avatar em questão), as câmeras, luzes, ossos dinâmicos, malha dinâmica, colliders de dinâmica e scripts permanecem, mesmo que os filtros os removam em condições normais. Os filtros de áudio, partículas, colliders e shaders continuam valendo. Force Show em um prop não preserva nenhuma dessas categorias.

A opção Filter Own Avatar (ativada por padrão) aplica os filtros ao avatar local como se fosse o de um amigo. Com a opção desativada, o jogo trata o avatar local como se Force Show estivesse selecionado para ele. Considere isso durante os testes, pois a aparência do avatar no cliente local depende das próprias configurações de Friends.

Na branch padrão `public`, scripts Lua e WASM estão fora da lista de permissões, por isso o jogo os remove de todos os avatares, props e mundos. Eles só são executados na branch com suporte a scripts (public-scripting).

Em avatares, os colliders que passam pelo filtro recebem um `Rigidbody` cinemático sem gravidade, caso ainda não tenham um. No avatar local, o jogo sempre remove os colliders sólidos abaixo do osso do quadril para impedir que empurrem o jogador. Partículas de avatares e props nunca colidem com a camada 2 (`Ignore Raycast`) e a força do collider é limitada a `1000000`.

Show Lookalikes for (Nobody, Friends ou Everyone, sendo Everyone o padrão, salva como `ContentFilterLookalikes`) não remove componentes. A opção determina de quais jogadores o Lookalike aparece no lugar de um avatar que não é exibido. Para os demais, aparece a figura substituta (consulte [Lookalikes](/avatars/lookalikes)).

### Limites de tamanho [#size-limits]

Cada jogador também define dois limites de tamanho para avatares e dois para props. O limite de tamanho de download é de `200` MB por padrão (`ContentFilterMaxDownloadSize` e, para props, `ContentFilterPropsMaxDownloadSize`), e o limite de tamanho descomprimido é de `500` MB por padrão (`ContentFilterMaxDecompressedSize` e `ContentFilterPropsMaxDecompressedSize`). Nesse contexto, 1 MB equivale a 1.048.576 bytes. O tamanho de download corresponde ao tamanho do arquivo. O tamanho descomprimido é o valor que os servidores do ChilloutVR informam para o conteúdo enviado, descrito nas notas da versão 2026.6.0 como uma estimativa do uso de memória. O jogo verifica primeiro o tamanho de download. Um limite de `0` significa que não há limite, e um envio sem informação de tamanho descomprimido sempre passa por essa verificação. Se o jogador havia definido um limite na antiga configuração única de tamanho, esse valor passa a ser o limite de tamanho de download.

O jogo não verifica o tamanho do avatar local, dos avatares de Build & Test, de avatares ou props cuja exibição o jogador tenha forçado na moderação pessoal, nem de mundos. Os props do jogador local estão sujeitos aos limites desse jogador enquanto a filtragem dos próprios props estiver ativada (`PlayerLocalPropFiltering`, ativada por padrão). Ao tentar colocar na cena um prop acima de um dos limites, o jogo recusa a ação com Prop spawn refused, "Over your max download size" ou "Over your max decompressed size". Se um prop acima do limite ainda chegar ao cliente, o jogo o remove com a mensagem Your prop was removed.

## Limites aplicados durante a filtragem [#limits-applied-while-filtering]

O jogo conta alguns componentes por cópia carregada e remove o que exceder os limites de 100 fontes de áudio e 100 filtros de áudio em avatares e props, e de um reprodutor de vídeo por prop. Os demais valores e os limites experimentais de Advanced Safety que o jogador pode ativar constam em [Limites de conteúdo](/cck/content-limits).

## Áudio [#audio]

Durante a preparação de cada cópia, o jogo encaminha todos os componentes `AudioSource` ao grupo do mixer correspondente a avatares, props ou mundos e atribui uma prioridade inicial de 64 para mundos, 128 para avatares e 192 para props. O jogo define a prioridade uma única vez no carregamento e não a redefine depois.

As fontes de áudio de avatares e props sempre ficam com a espacialização ativada, independentemente do valor de Spatial Blend, e passam pelo espacializador do jogo. O jogo define um limite de alcance no espacializador de 40 m para fontes de avatares, 80 m para fontes de props e 15 m para fontes de curto alcance. Uma fonte passa a ter curto alcance quando a configuração Long Range Audio de quem visualiza a cena bloqueia o áudio de longo alcance daquele avatar ou prop. A fonte permanece no conteúdo. As fontes de mundos mantêm a configuração de espacialização definida pelo criador. Os sons do [CVR Particle Sound](/cck/components/cvr-particle-sound) seguem as mesmas regras de avatares, props ou mundos, conforme o conteúdo ao qual pertencem.

## Conteúdo bloqueado, Lookalikes e status na placa de identificação [#blocked-content-lookalikes-and-the-nameplate-status]

Quando um avatar não pode ou não deve ser carregado para determinado jogador, o jogo deixou de usar um avatar substituto com o motivo escrito no modelo. Quem visualiza a cena vê o [Lookalike](/avatars/lookalikes) de quem usa o avatar ou a figura substituta, um modelo integrado ao jogo que recebe as cores do jogador representado. O motivo aparece em uma linha de status na placa de identificação de quem usa o avatar. Se esse jogador usa um avatar genérico, o jogo troca o Lookalike humanoide ou a figura substituta pelo modelo genérico de substituição.

O Lookalike só é usado quando todos os motivos para ocultar o avatar estão entre os seguintes: conteúdo incompatível, uso de um avatar de Build & Test ou pré-visualização do Lookalike, qualquer um dos limites de tamanho, configuração Show Avatars for, tags Flashing Effects, Screen Effects ou Jumpscare, processamento no servidor ou Force Lookalike. Se o criador declarou que o Lookalike está livre das tags do avatar, o bloqueio de conteúdo adulto e as tags Explicit, Suggestive, Violence, Gore e Horror também permitem exibi-lo. Exceto no caso de Force Lookalike, a configuração Show Lookalikes for de quem visualiza a cena precisa incluir quem usa o avatar. Quem forçou a ocultação do avatar sempre vê a figura substituta. Quem teve uma falha no carregamento da cópia do avatar também vê a figura substituta, nesse caso como um holograma vermelho.

Os textos antigos do avatar substituto correspondem aos seguintes status na placa de identificação.

| Texto antigo no avatar substituto | Status na placa de identificação |
|---------------------------------|------------------|
| Not Logged In | Not logged in, na própria placa de identificação do jogador na sala de login |
| Avatar Removed | Removed |
| Failed to load Avatar, Bundle Load Failure, Async Error, Error | Failed to load, que também indica falha no processamento no servidor ou no carregamento do avatar pelo próprio cliente de quem o usa |
| Content Incompatible | Incompatible, que também indica o uso de avatares de Build & Test e agora a pré-visualização de Lookalikes |
| Blocked by Max Size | Download size ou Decompressed size |
| Avatar Blocked by Self Moderation | Self Moderation, também exibido quando a ocultação é forçada |
| Avatar Blocked by Visibility | Visibility, devido à configuração Show Avatars for |
| Avatar Blocked for Mature Content | Mature |
| Avatar Blocked by (nomes das tags) | O nome da tag, seguido de ` +` quando há outros motivos |

Novos status indicam o progresso do carregamento e a moderação pessoal: Queued, Downloading N%, Loading, Waiting for wearer, Processing, Processing paused, Lookalike e Shown. A página [Lookalikes](/avatars/lookalikes#the-nameplate-status) lista todos os status e seus significados.

Quando o avatar local não pode ser carregado, o jogador passa a usar a figura substituta como um holograma vermelho. Lookalikes e figuras substitutas não passam pela filtragem nem pela preparação de avatares. Eles são renderizados nas mesmas camadas dos jogadores, `PlayerLocal` (8) para o jogador local e `PlayerNetwork` (10) para os demais.

Props não têm modelo de substituição. Quando um prop é bloqueado, o jogo deixa de colocá-lo na cena. Se for um prop do jogador local, o HUD exibe Your prop was removed com o motivo ("Prop Blocked by Self Moderation", "Blocked by Download Size", "Blocked by Decompressed Size" ou os nomes das tags). Os props do jogador local ignoram o filtro de visibilidade, e props colocados na cena pelo sistema nunca são bloqueados.

## Conteúdo adulto e tags de conteúdo [#mature-content-and-content-tags]

As tags vêm dos metadados definidos no envio do conteúdo: `Gore`, `Horror`, `Jumpscare`, `Explicit` (nudez), `Suggestive`, `Violence`, `FlashingEffects`, `LoudAudio`, `ScreenEffects` e `LongRangeAudio`. O jogo faz as verificações na seguinte ordem.

1. Um avatar com Force Lookalike selecionado na moderação pessoal, para quem o usa ou para o próprio avatar, aparece como Lookalike (ou figura substituta, se não tiver Lookalike) antes de qualquer outra verificação, com o status Lookalike. Se o avatar tiver a tag `Explicit` ou `Gore` e o jogador que visualiza a cena não tiver ativado o conteúdo adulto, o jogo o bloqueia por conteúdo adulto (status Mature). A exibição como Lookalike nunca é forçada no avatar local.
2. O jogo bloqueia avatares ou props com ocultação forçada. Para avatares, aparece o status Self Moderation, e para props, Prop Blocked by Self Moderation.
3. Conteúdo com a tag `Explicit` ou `Gore` é considerado adulto. Se o jogador não tiver ativado o conteúdo adulto (a conta precisa ter o recurso desbloqueado e ativado), o jogo bloqueia o conteúdo com o status Mature (Prop Blocked for Mature Content no caso de props). Forçar a exibição pela moderação pessoal não contorna esse bloqueio.
4. A partir desse ponto, o jogo exibe o conteúdo cuja exibição foi forçada.
5. Cada uma das tags `Explicit`, `Suggestive`, `FlashingEffects`, `ScreenEffects`, `Violence`, `Gore`, `Horror` e `Jumpscare` bloqueia o conteúdo se a configuração correspondente em Avatar Tag Blocking ou Prop Tag Blocking o ocultar para quem usa o avatar ou colocou o prop na cena. As opções Explicit e Gore, Death, Cruelty têm Hide como padrão. As demais têm Show.
6. O jogo aplica a configuração Show Avatars for ou Show Props for (status Visibility). O avatar e os props do jogador local ignoram essa verificação.
7. O jogo verifica os avatares e props que passaram pelas etapas anteriores primeiro em relação ao limite de tamanho de download e depois ao limite de tamanho descomprimido, exceto no caso do avatar local e daqueles cuja exibição foi forçada.

As etapas 5 e 6 podem bloquear o mesmo conteúdo. Nesse caso, o status indica Visibility primeiro e acrescenta ` +`. Para avatares, os seguintes resultados ainda permitem exibir o Lookalike de quem usa o avatar: Force Lookalike, Visibility, os limites de tamanho e as tags Flashing Effects, Screen Effects e Jumpscare. Exceto no caso de Force Lookalike, a configuração Show Lookalikes for de quem visualiza a cena também precisa incluir o jogador. Conteúdo adulto e as demais tags só permitem a exibição do Lookalike quando o criador declarou que ele está livre das tags do avatar. Um avatar com ocultação forçada sempre aparece como figura substituta. Consulte [Lookalikes](/avatars/lookalikes#content-tags-and-filters) para mais detalhes.

As tags `LoudAudio` e `LongRangeAudio` nunca bloqueiam um avatar ou prop inteiro. Os filtros de áudio da tabela acima atuam nos componentes, independentemente das tags.

Em avatares, [Advanced Tagging](/cck/components/cvr-avatar) permite marcar GameObjects individuais. As entradas só são consideradas enquanto Enable Advanced Tagging (`enableAdvancedTagging`) estiver ativada. Com a opção desativada, mesmo uma lista preenchida é ignorada por todas as verificações a seguir. Durante a preparação de uma cópia, o jogo destrói cada entrada com tags filtradas por quem visualiza a cena e ativa o respectivo `fallbackGameObject`. Entradas com a tag `Explicit` ou `Gore` também são removidas quando quem visualiza a cena está com o conteúdo adulto desativado. Se a conta não tiver desbloqueado esse recurso, a remoção já ocorre no carregamento do bundle.

## Processamento no servidor [#server-processing]

Os servidores do ChilloutVR processam avatares, props e mundos enviados. Se a API informar que um envio ainda está em processamento, o jogo aguarda a conclusão da tarefa antes de baixar o arquivo, sem limite de tempo. Segundo as notas da versão 2026.6.0, o processamento corrige o conteúdo para a versão atual do Unity e adapta shaders incompatíveis com SPI para que sejam renderizados em VR. O jogo carrega bundles de Build & Test do disco local, sem passar pelo processamento no servidor.

| Conteúdo | Durante o processamento | Falha no processamento | Processamento pausado |
|---------|-----------------------|-------------------|-------------------|
| Mundo | O indicador de carregamento exibe Server Processing World. | Alerta no HUD World unavailable, "Processing it failed, job <id>". O indicador exibe Processing Failed. | Alerta no HUD World unavailable, "Processing is paused for maintenance". O indicador exibe Processing Paused. |
| Avatar local | O jogador usa a figura substituta e o status na placa de identificação indica Processing. | HUD Avatar unavailable, "Processing it failed, job <id>", e o jogador usa a figura substituta como um holograma vermelho. | HUD Avatar unavailable, "Processing is paused for maintenance", e o jogador usa a figura substituta como um holograma vermelho. |
| Avatar de outro jogador | O status indica Processing, e quem visualiza a cena vê o Lookalike do jogador ou a figura substituta. | Failed to load, figura substituta como um holograma vermelho | Processing paused, figura substituta |
| Prop em uma instância | O prop permanece em carregamento para todos e só termina de carregar após o processamento. | Quem colocou o prop na cena vê Your prop was removed, "Processing it failed, job <id>", e o jogo exclui o prop. | O prop não carrega. |
| Prop colocado na cena offline | HUD Prop is being processed, "It spawns once it's ready". O prop só aparece se o jogador ainda estiver no mesmo mundo. | HUD Cannot spawn prop, "Processing it failed, job <id>". | HUD Cannot spawn prop, "Processing is paused for maintenance". |

Ao recusar a colocação de um prop na cena, o jogo também pode exibir Prop spawn refused com "Prop is being processed", "Processing it failed" ou "Processing is paused for maintenance". O log registra uma falha no processamento de um mundo como `Server side processing failed for world <name> (<id>). This content will be unavailable. You can report this with job ID <id>`, uma pausa como `Server side processing is paused for maintenance. World <name> (<id>) will be unavailable until it resumes` e uma falha no processamento de um prop como `Prop <prop id> (<instance id>) failed processing, job <id>`. Informe o ID da tarefa ao relatar um envio cujo processamento falhou.

## Filtragem de shaders personalizados [#custom-shader-filtering]

Quando a configuração Custom Shaders oculta os shaders de um avatar ou prop, cada material daquela cópia recebe uma instância própria, e o jogo procura novamente o shader da instância pelo nome com `Shader.Find`. Se encontrar um shader com o mesmo nome, o material passa a usá-lo. Caso contrário, usa o shader `Standard` do Unity. Isso inclui materiais usados apenas em trocas de material por animação, de modo que essas trocas não restaurem o shader original. A pré-visualização do avatar nos menus aplica apenas os filtros de partículas e shaders personalizados.

Como `Standard` preserva propriedades com nomes correspondentes, um material que também armazena a textura principal em `_MainTex` e a cor em `_Color` mantém uma aparência semelhante após a substituição.

## Shaders sem suporte a single pass instanced [#shaders-without-single-pass-instanced-support]

O ChilloutVR usa renderização estéreo single pass instanced (SPI) em VR. Shaders feitos para a antiga renderização estéreo em largura dupla podem aparecer em apenas um olho. A API ainda pode marcar um envio como incompatível com SPI, mas as páginas de detalhes deixaram de exibir um aviso sobre isso, e o jogo deixou de substituir shaders de avatares e props sem SPI em qualquer mundo. Segundo as notas da versão 2026.6.0, os servidores do ChilloutVR agora adaptam conteúdo sem SPI para que seja renderizado com SPI.

Um mundo que o jogo ainda considera incompatível com SPI usa a renderização alternativa manual em múltiplas passagens no modo VR. Uma câmera renderiza cada olho e a palavra-chave global de shader `CVR_NON_SPI_HACK` fica ativa. O log registra `World loaded, non-SPI world detected. Manual multi-pass mitigation strategy selected.` Ao alternar para VR nesse tipo de mundo, o jogo deixou de solicitar confirmação. Como o modo desktop não é afetado, teste conteúdo antigo em VR.

## Correções para conteúdo legado [#legacy-content-fixes]

A build atual do jogo deixou de corrigir bundles antigos durante o carregamento. Um `MeshCollider` com malha ilegível permanece como está. Conteúdo marcado como incompatível com SPI mantém os shaders originais. A grama de terrenos em mundos do Unity 2019 deixou de voltar a usar o shader de grama animada do bundle. Textos do TextMeshPro em conteúdo cuja build foi gerada antes do Unity 6 deixaram de receber `keepGammaVertexColors`. Segundo as notas da versão 2026.6.0, os servidores do ChilloutVR passaram a corrigir os envios para a versão atual do Unity (consulte [Processamento no servidor](#server-processing)). Em mundos cuja build foi gerada antes do Unity 6, o jogo ainda procura novamente os shaders dos materiais do TextMeshPro pelo nome.

O Unity precisa ler uma malha para gerar um Mesh Collider a partir dela quando o collider usa valores diferentes dos padrões em Cooking Options ou uma escala não uniforme. Por isso, ative Read/Write nessas malhas. O jogo deixou de gerar uma cópia legível automaticamente.

## Instanciamento de materiais [#material-instancing]

Avatares e props nem sempre recebem uma cópia própria de cada material. Com Minimal Instancing ativada (Settings, Experimental, Content Filter, ativada por padrão), uma cópia carregada só recebe uma instância própria de um material se ele contiver uma textura de renderização. O jogo copia todos os materiais quando o conteúdo tem um script Lua ou WASM, quando o filtro de shaders personalizados substitui os shaders ou quando o jogador desativa a configuração. Os demais materiais continuam sendo os materiais compartilhados do bundle, usados por todas as cópias carregadas daquele avatar ou prop.

As texturas de renderização usadas pelos materiais copiados, pelos destinos de câmeras e pelas saídas de reprodutores de vídeo também recebem cópias próprias. O jogo assume do Unity a atualização das Custom Render Textures em tempo real. Quando algum material é copiado, o jogo também copia o controlador do Animator para que as animações de troca de material apontem para as cópias. Mundos nunca recebem materiais por cópia.

Na prática, qualquer alteração por escrita em um material compartilhado afeta todas as cópias na instância. O [CVR Material Driver](/cck/components/cvr-material-driver) escreve nesse material. Para definir a aparência de cada avatar individualmente, anime as propriedades do material no renderizador. O Unity aplica essas alterações por renderizador, sem modificar o asset.

## Outras alterações do filtro [#other-things-the-filter-always-does]

| Conteúdo | Alteração |
|----|--------|
| Todo conteúdo | Todas as tags dos GameObjects passam a `Untagged`. O jogo desativa chamadas UnityEvent sem destino, chamadas a tipos ou métodos proibidos para aquele conteúdo e chamadas a objetos fora do conteúdo. |
| Avatares e props | Os renderizadores recebem a camada de ordenação `0` e uma ordem de no máximo `1`. O jogo remove componentes `Camera` sem textura de destino e restringe a profundidade das câmeras ao intervalo de `1` a `99`. A espacialização é ativada para todas as fontes de áudio (consulte [Áudio](#audio)). |
| Mundos | O jogo desativa componentes `Camera` sem textura de destino. Objetos em camadas reservadas passam para `Default` (consulte [Camadas](/cck/layers)). |
| Props | Objetos em camadas proibidas para props passam para `Default` (consulte [Camadas](/cck/layers)). |
| Avatares | Todos os objetos passam para a camada do jogador local ou do jogador remoto. |

## Preparação de conteúdo para a filtragem [#making-your-content-survive-the-filter]

| Recurso | Ajuste |
|------------|---------|
| Áudio | Use menos de 100 fontes e planeje os sons para funcionar dentro dos limites de alcance do espacializador (consulte [Áudio](#audio)), sem depender de Spatial Blend para que sejam ouvidos em toda a cena. Evite depender de filtros de áudio, pois a maioria dos jogadores só os permite para amigos. |
| Câmeras e projetores | Atribua uma textura de renderização de destino a cada câmera e verifique se o conteúdo mantém a aparência esperada quando as câmeras são filtradas. |
| Shaders personalizados | Preencha `_MainTex` e `_Color` para preservar uma aparência adequada quando o material passar a usar `Standard` e use shaders com suporte a SPI. |
| Envios antigos | Envie novamente com um CCK atual. O próprio jogo deixou de corrigir conteúdo antigo durante o carregamento. |
| Colliders de malha | Ative Read/Write nas malhas usadas por um Mesh Collider com valores diferentes dos padrões em Cooking Options ou escala não uniforme. |
| Partes com tags | Aplique ao avatar as tags que correspondem ao conteúdo e adicione entradas de Advanced Tagging com um `fallbackGameObject` para substituir as partes filtradas. |
| Colliders, tecidos, luzes | Trate esses recursos como opcionais. Quem visualiza a cena pode desativar cada um deles. |
| Scripts | Prepare o conteúdo para funcionar sem executar scripts. Por padrão, os scripts Lua só iniciam e os scripts WASM na branch com suporte a scripts só existem para quem usa o avatar ou colocou o prop na cena e para os respectivos amigos. A branch public remove todos os scripts Lua e WASM. |
| Tamanho do arquivo | Mantenha avatares e props abaixo de 200 MB para download e de 500 MB descomprimidos, os limites iniciais de cada jogador, e reduza ainda mais o tamanho para quem configura limites menores. |
| Aparência quando o avatar não é exibido | Confira o [Lookalike](/avatars/lookalikes) do avatar, que os jogadores veem quando filtram ou ocultam o avatar ou ainda não o carregaram. |
| Tags de GameObject | Evite depender dessas tags. Todas voltam a `Untagged`. |
| UnityEvents | Faça chamadas apenas a destinos permitidos dentro do mesmo conteúdo. |
| Materiais compartilhados | Considere que as alterações aparecem em todas as cópias, exceto quando o material tem uma instância própria (veja acima). |

## Câmeras que renderizam para uma textura [#cameras-that-render-to-a-texture]

Depois que uma câmera renderiza em uma `targetTexture`, o jogo vincula a câmera ao seu GameObject. Ao desativar esse GameObject, o jogo desabilita a câmera se ela estiver habilitada. Quando o GameObject é reativado, a câmera é habilitada, mesmo que um script ou uma animação a tenha desabilitado nesse intervalo. Ao desligar uma câmera desse tipo desabilitando o componente enquanto o GameObject está inativo, considere que ela voltará a funcionar quando o GameObject for ativado.

## Tópicos relacionados [#related]

[Componentes permitidos](/cck/allowed-components) lista os componentes que podem permanecer em cada tipo de conteúdo e explica como consultar o que foi removido, [Limites de conteúdo](/cck/content-limits) apresenta os limites por tipo de conteúdo, [Camadas](/cck/layers) descreve as regras de camadas e [Lookalikes](/avatars/lookalikes) explica o que os jogadores veem no lugar de um avatar que não exibem. As páginas de [Componentes do CCK](/cck/components/) indicam a categoria de filtro de cada componente.
