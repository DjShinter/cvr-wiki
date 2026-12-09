---
title: "Filtragem de conteúdo"
description: "Filtragem de avatares, props e mundos no carregamento, incluindo filtros do jogador, conteúdo bloqueado, avatar substituto, shaders, compatibilidade sem SPI, correções legadas e instâncias de materiais."
tags: [cck, avatars, props, worlds, content-filter, shaders]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "2d93472bc03e"
---

Todo avatar, prop ou mundo passa pelo filtro de conteúdo do jogo antes de entrar na cena. O filtro remove componentes proibidos e os que o jogador local desativou, substitui shaders quando necessário e pode criar instâncias de materiais para as cópias carregadas. Essas regras explicam por que algo que funciona no editor pode desaparecer no jogo e orientam os ajustes para preservar a aparência do conteúdo para outros jogadores.

## Etapas de carregamento [#the-load-pipeline]

1. Antes de baixar um avatar, o jogo verifica os motivos de bloqueio de quem usa o avatar (moderação pessoal, tags de conteúdo e visibilidade) e o tamanho máximo de download do jogador. Se ninguém na instância puder exibir o avatar, o jogo pula o download e usa o avatar substituto para o jogador.
2. O bundle é montado. O jogo lê a versão de compatibilidade do conteúdo pela API e verifica no cabeçalho do bundle se a build foi feita com Unity 2019. As duas informações determinam quais correções legadas se aplicam.
3. A **etapa de origem** executa uma vez por bundle no prefab. Remove tipos de componente sem regra para aquele conteúdo (consulte [Componentes permitidos](/cck/allowed-components)), desativa chamadas UnityEvent proibidas, redefine as tags de todos os GameObjects para `Untagged`, corrige as camadas e prepara malhas legíveis para os colliders.
4. Cada cópia é instanciada inativa e passa pela **etapa de instância**. Nessa etapa, o jogo aplica os filtros de quem vê a cena, verifica os limites por cópia, move os avatares para as camadas de jogador e copia os materiais. Todos os carregamentos compartilham um orçamento de 3 ms por quadro.
5. Se a etapa de instância lançar uma exceção, o jogo usa o avatar substituto com a indicação `Error`. Se a exceção ocorrer durante a filtragem de um único componente, o jogo remove esse componente e continua.

Em mundos, as duas etapas são executadas juntas na cena e repetidas em cada prefab que o mundo instancia depois. As opções de filtragem do jogador descritas abaixo não removem nada dos mundos.

## Configurações de filtragem [#filter-settings]

Cada jogador configura separadamente os filtros de avatares e props. Cada filtro tem três valores, armazenados como inteiro.

| Valor | Significado |
|-------|---------|
| `0` | Remove para todos. |
| `1` | Remove, exceto quando um amigo usa o avatar ou colocou o prop na cena. O avatar e os props do jogador local também entram nessa exceção. |
| `2` | Nunca remove. |

A tabela indica o que cada filtro remove, o sinalizador de `Removable` que ele define na regra do componente e os valores padrão. Salvo indicação em contrário, as chaves são `ContentFilter<Name>` para avatares e `ContentFilterProps<Name>` para props.

| Filtro (`Name`) | Sinalizador de `Removable` | Efeito | Padrão para avatares | Padrão para props |
|-----------------|------------------|-----------|----------------|--------------|
| `LoudAudio` | `Audio` (1), também `AudioFilters` | `AudioSource`, [CVR Particle Sound](/cck/components/cvr-particle-sound) e todos os filtros de áudio | 2 | 2 |
| `AudioFilters` | `AudioFilters` (2) | Filtros de áudio do Unity (chorus, distorção, eco, passa-altas, passa-baixas e reverberação) e `SteamAudioSource` | 1 | 1 |
| `LongRangeAudio` | `LongRangeAudio` (4) | Todo `AudioSource` com Spatial Blend inferior a `1` | 2 | 2 |
| `ParticleSystems` | `Particles` (8) | `ParticleSystem`, seu renderizador e seus campos de força | 2 | 2 |
| `Cameras` | `Cameras` (16) | `Camera`, `Projector`, [CVR Blitter](/cck/components/cvr-blitter), [CVR Blitter Controller](/cck/components/cvr-blitter-controller), [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater), [CVR Material Data Provider](/cck/components/cvr-material-data-provider), [CVR Render Controller](/cck/components/cvr-render-controller), [CVR Texture Property Parser](/cck/components/cvr-texture-property-parser) | 2 | 2 |
| `Lights` | `Lights` (32) | `Light`. O módulo Lights dos sistemas de partículas também é desativado | 2 | 2 |
| `Collider` | `Colliders` (64) | Colliders de caixa, cápsula, esfera e malha, além dos colliders de roda em avatares | 2 | 2 |
| `InteractionPhysicsCollidersEnabled`, `InteractionPropsPhysicsCollidersEnabled` | `PhysicsColliders` (128) | Em avatares, todos os colliders, exceto os gatilhos do avatar local. Em props, os colliders sólidos. Gatilhos e colliders de roda permanecem, mas deixam de colidir com o jogador local | 2 | 2 |
| `InteractionPhysicsCollidersSelfEnabled` | `SelfCollision` (256) | Colliders sólidos do avatar local | apenas avatar local | |
| `InteractionPhysicsCollisionEnabled`, `InteractionPropsPhysicsCollisionEnabled` | `PhysicsCollision` (512) | Colisão de partículas com a camada do jogador local | 2 | 2 |
| `DynamicBone` | `DynamicBones` (1024) | Dynamic Bone e tecido e molas de ossos do Magica Cloth | 2 | 2 |
| `DynamicMesh` | `DynamicMesh` (2048) | Tecido de malha do Magica Cloth | 2 | 2 |
| `DynamicBoneCollision` | `DynamicsColliders` (4096) | Colliders de Dynamic Bone e Magica Cloth | 2 | 2 |
| `InteractionMovementParentEnabled` (compartilhado) | `MovementParent` (8192) | [CVR Movement Parent](/cck/components/cvr-movement-parent) | 2 | 2 |
| `VideoPlayers` | `VideoPlayer` (16384) | [CVR Video Player](/cck/components/cvr-video-player) | apenas props | 1 |
| `WindZones` | `WindZone` (32768) | Zonas de vento do Unity e do Magica | apenas props | 2 |
| `FluidVolumes` | `FluidVolume` (65536) | [Fluid Volume](/cck/components/fluid-volume) | apenas props | 2 |
| `GravityZones` | `GravityZone` (131072) | [Gravity Zone](/cck/components/gravity-zone) | apenas props | 1 |
| `CustomShaders` | `CustomShaders` (262144) | Os componentes são preservados e os shaders são substituídos, conforme descrito abaixo | 2 | 2 |
| `Scripts` | `Scripts` (524288) | Os scripts Lua ficam sem iniciar | 1 | 1 |

Ao selecionar **Show** para um avatar na moderação pessoal, o jogador preserva as câmeras, luzes, ossos dinâmicos, malha dinâmica, colliders de dinâmica e scripts dele, mesmo quando os filtros dessas categorias os removeriam. Os filtros de áudio, partículas, colliders e shaders continuam ativos.

As regras de filtragem de scripts se aplicam apenas às branches com suporte a scripts. Na branch padrão `public`, os componentes Lua e WASM não têm regra na lista de permissões e são removidos de todos os avatares, props e mundos.

Em avatares, os colliders que passam pelo filtro recebem um `Rigidbody` cinemático sem gravidade, caso ainda não tenham um. No avatar local, o jogo sempre remove os colliders sólidos abaixo do osso do quadril para evitar que empurrem o jogador. Partículas de avatares e props nunca colidem com a camada 2 (`Ignore Raycast`), e a força do collider é limitada a `1000000`.

## Limites aplicados durante a filtragem [#limits-applied-while-filtering]

O jogo conta alguns componentes a cada cópia carregada e remove os excedentes. Avatares e props podem ter até 100 fontes de áudio e 100 filtros de áudio, e cada prop pode ter um reprodutor de vídeo. Os demais valores e os limites experimentais que o jogador pode ativar em Advanced Safety constam em [Limites de conteúdo](/cck/content-limits).

## Conteúdo bloqueado e avatar substituto [#blocked-content-and-the-fallback-avatar]

Quando um avatar não pode ser carregado, o jogo exibe no lugar dele o avatar substituto, que traz o motivo em texto no próprio modelo. Os motivos são sinalizadores do enum `ABI_RC.Systems.ContentLoading.BlockReasons`.

| Motivo | Valor | Texto no avatar substituto | Causa |
|--------|-------|-----------------------------|-------|
| `NotLoggedIn` | 1 | Not Logged In | Avatar do jogador na sala de login. |
| `AvatarRemoved` | 2 | Avatar Removed | O avatar deixou de estar disponível. |
| `LoadFailed` | 4 | Failed to load Avatar | Falha ao instanciar o avatar a partir do bundle. |
| `BundleLoadFailed` | 8 | Bundle Load Failure | O asset bundle não pôde ser carregado. |
| `AsyncError` | 16 | Async Error | Uma tarefa de configuração falhou após a filtragem. |
| `FilterError` | 32 | Error | O filtro de conteúdo lançou uma exceção. |
| `Incompatible` | 64 | Content Incompatible | A API marca o avatar como incompatível por plataforma incorreta, versão sem suporte ou falta de uma chave válida. |
| `MaxSize` | 128 | Blocked by Max Size | O arquivo excede `ContentFilterMaxDLSize` do jogador, em MB. `0` indica ausência de limite. |
| `SelfModeration` | 512 | Avatar Blocked by Self Moderation | O jogador bloqueou quem usa o avatar ou o próprio avatar. |
| `Hidden` | 1024 | Avatar Blocked by Visibility | O jogador forçou a ocultação do avatar. |
| `MatureContent` | 2048 | Avatar Blocked for Mature Content | O avatar tem a tag `Explicit` ou `Gore` e o jogador não ativou conteúdo adulto. |
| `Visibility` | 4096 | Avatar Blocked by Visibility | A configuração `ContentFilterVisibility` do jogador oculta avatares de quem não é amigo ou de todos. |
| `Explicit` a `Jumpscare` | 8192 a 1048576 | Avatar Blocked by (nomes das tags) | O avatar tem uma tag que o jogador filtra, conforme descrito abaixo. |

O avatar substituto usa as mesmas camadas de jogador e passa pela mesma etapa de instância que os demais avatares. Quando um prop é bloqueado, o jogo deixa de instanciá-lo e informa o motivo no HUD, por exemplo Prop Blocked by Self Moderation, Blocked by Max Size ou o nome da tag. O limite de tamanho dos props usa `ContentFilterPropsMaxDLSize`. Props do jogador local ignoram o filtro de visibilidade, e props colocados pelo sistema nunca são bloqueados.

## Conteúdo adulto e tags de conteúdo [#mature-content-and-content-tags]

As tags vêm dos metadados definidos no envio do conteúdo. São elas `Gore`, `Horror`, `Jumpscare`, `Explicit` (nudez), `Suggestive`, `Violence`, `FlashingEffects`, `LoudAudio`, `ScreenEffects` e `LongRangeAudio`. O jogo faz as verificações na seguinte ordem.

1. Um avatar ou prop com ocultação forçada é bloqueado como `Hidden`.
2. Conteúdo com tag `Explicit` ou `Gore` é tratado como adulto. Se o jogador não tiver acesso a conteúdo adulto e a opção ativada, o jogo bloqueia o conteúdo como `MatureContent`. A exibição forçada pela moderação pessoal não contorna esse bloqueio.
3. A partir desse ponto, a exibição forçada prevalece.
4. Cada tag entre `Explicit`, `Suggestive`, `FlashingEffects`, `ScreenEffects`, `Violence`, `Gore`, `Horror` e `Jumpscare` bloqueia o conteúdo se o filtro correspondente o remover para quem usa o avatar ou colocou o prop na cena. As tags `Explicit` e `Gore` têm padrão `0`. Para as demais, o padrão é `2`.
5. Por último, o jogo aplica o filtro de visibilidade.

As tags `LoudAudio` e `LongRangeAudio` nunca bloqueiam um avatar ou prop inteiro. Os filtros de áudio da tabela atuam nos componentes, independentemente das tags.

Em avatares, [Advanced Tagging](/cck/components/cvr-avatar) permite marcar GameObjects individuais. Na etapa de instância, o jogo destrói cada entrada com tags que o jogador filtra e ativa o respectivo `fallbackGameObject`. Entradas com `Explicit` ou `Gore` também são removidas se o jogador desativar conteúdo adulto. Quando a conta não tem acesso ao recurso, a remoção já ocorre na etapa de origem.

## Filtragem de shaders personalizados [#custom-shader-filtering]

Ao filtrar `CustomShaders` em um avatar ou prop, o jogo cria uma instância de cada material para aquela cópia e procura novamente o shader pelo nome com `Shader.Find`. Se encontrar um shader com o mesmo nome, o material passa a usá-lo. Caso contrário, usa o shader `Standard` do Unity. Isso inclui materiais usados apenas em trocas por animação, de modo que a troca não restaure o shader original. A prévia de avatar nos menus aplica apenas os filtros de partículas e de shaders personalizados.

Como `Standard` preserva propriedades com nomes correspondentes, um material que guarda a textura principal em `_MainTex` e a cor em `_Color` mantém uma aparência semelhante quando passa a usar esse shader.

## Shaders sem suporte a single pass instanced [#shaders-without-single-pass-instanced-support]

Em VR, o ChilloutVR usa renderização estéreo single pass instanced (SPI). Shaders feitos para a renderização estéreo antiga em largura dupla podem aparecer em apenas um olho. A API atribui uma versão de compatibilidade a cada avatar, prop e mundo, e conteúdo marcado como `NotSpi` recebe a correção `ShaderReplacement`. A estratégia de `ABI_RC.Core.LegacyMitigation.NonSpiHelper` depende do mundo atual.

| Mundo atual | Modo | Estratégia | Efeito |
|---------------|-----------|----------|--------|
| Sem SPI | VR ou desktop | Multi-pass manual | Em VR, uma câmera renderiza cada olho e a palavra-chave global de shader `CVR_NON_SPI_HACK` fica ativa. Avatares e props sem SPI mantêm seus shaders. Os shaders do mundo também são preservados. |
| SPI | VR | Substituição de shaders | Avatares e props sem SPI passam pela mesma busca por nome usada no filtro de shaders personalizados. |
| SPI | Desktop | Nenhuma | A renderização segue sem alterações. |

Ao alternar entre desktop e VR, o jogo escolhe novamente a estratégia e substitui os shaders que aguardam esse processamento. A API também pode marcar um bundle sem SPI para dispensar correções legadas, por exemplo após o processamento no servidor. Nesse caso, o jogo trata o bundle como conteúdo moderno. Como o modo desktop dispensa essas medidas, teste conteúdo sem SPI em VR e em um mundo moderno.

## Correções para conteúdo legado [#legacy-content-fixes]

Ao montar cada bundle, o jogo atribui um conjunto de `ContentFixes`.

| Correção | Valor | Aplicação | Efeito |
|-----|-------|------------|--------------|
| `ReadableColliderMeshes` | 1 | Todos os bundles | Um `MeshCollider` com malha ilegível recebe uma cópia legível, exceto se usar as opções padrão de preparação da malha em escala uniforme. |
| `ShaderReplacement` | 2 | Versão de compatibilidade `NotSpi` | Permite a substituição de shaders descrita acima. |
| `TerrainFoliage` | 4 | Bundles gerados com Unity 2019 | Em mundos com terreno, a grama carregada com `Legacy Shaders/Diffuse` volta a usar o shader `Hidden/TerrainEngine/Details/WavingDoublePass` do bundle. |

Em mundos criados antes do Unity 6, o jogo também procura novamente os shaders dos materiais de TextMeshPro pelo nome.

## Criação de instâncias de materiais [#material-instancing]

Com a opção experimental `ExperimentalContentFilterMinimalInstancing` ativada, como ocorre por padrão, uma cópia carregada de avatar ou prop recebe instância própria apenas dos materiais que usam textura de renderização. O jogo copia todos os materiais se o conteúdo tiver script Lua ou WASM, se houver substituição de shaders pelo filtro de shaders personalizados ou pela compatibilidade sem SPI, ou se o jogador desativar a opção experimental. Os demais materiais continuam sendo os assets compartilhados do bundle e são usados por todas as cópias carregadas do mesmo avatar ou prop.

As texturas de renderização usadas por materiais copiados, como destino de câmeras ou como saída de reprodutores de vídeo, também recebem cópias próprias. O jogo assume do Unity a atualização das Custom Render Textures em tempo real. Quando algum material é copiado, o jogo também copia o Animator Controller para que as animações de troca de material apontem para as cópias. Mundos não recebem materiais por instância.

Uma escrita em um material compartilhado altera todas as cópias na instância. Como o [CVR Material Driver](/cck/components/cvr-material-driver) grava nesse material, anime as propriedades do material no renderizador para obter uma aparência específica por avatar. O Unity aplica essas alterações por renderizador, sem modificar o asset.

## Outras alterações do filtro [#other-things-the-filter-always-does]

| Conteúdo | Alteração |
|----|--------|
| Todo conteúdo | As tags de todos os GameObjects passam a `Untagged`. Chamadas UnityEvent sem destino, com tipo ou método proibido para aquele conteúdo ou com destino fora do conteúdo são desativadas. |
| Avatares e props | Renderizadores recebem camada de ordenação `0` e ordem de no máximo `1`. O jogo remove `Camera` sem textura de destino e limita a profundidade da câmera ao intervalo de `1` a `99`. Fontes de áudio com Spatial Blend em `1` recebem espacialização. |
| Mundos | O jogo desativa `Camera` sem textura de destino. Objetos em camadas reservadas passam para `Default`. Consulte [Camadas](/cck/layers). Em cenas sem `CVRWorld`, todas as chamadas UnityEvent são desativadas. |
| Props | Objetos em camadas proibidas para props passam para `Default`. Consulte [Camadas](/cck/layers). |
| Avatares | Todos os objetos passam para a camada do jogador local ou do jogador remoto. |

## Preparação de conteúdo para a filtragem [#making-your-content-survive-the-filter]

| Recurso | Ajuste |
|------------|---------|
| Áudio | Defina Spatial Blend como `1`, exceto quando o som precisar ser ouvido em toda a cena, e use menos de 100 fontes. Evite depender de filtros de áudio, pois a maioria dos jogadores só os permite para amigos. |
| Câmeras e projetores | Atribua uma textura de renderização de destino a cada câmera e confira se o conteúdo mantém a aparência quando as câmeras são filtradas. |
| Shaders personalizados | Preencha `_MainTex` e `_Color` para preservar a aparência ao usar `Standard` e use shaders compatíveis com SPI. |
| Envios antigos | Envie novamente com um CCK atual. Conteúdo marcado como incompatível com SPI ou gerado com Unity 2019 passa pelas etapas de compatibilidade descritas acima. |
| Partes com tags | Aplique ao avatar as tags que correspondem ao conteúdo e adicione entradas de Advanced Tagging com um `fallbackGameObject` para substituir as partes filtradas. |
| Colliders, tecidos e luzes | Trate esses recursos como opcionais. Quem vê a cena pode desativar cada um deles. |
| Scripts | Prepare o conteúdo para funcionar sem executar scripts. Por padrão, apenas amigos podem executá-los, e a branch estável os remove. |
| Tamanho de arquivo | Mantenha o bundle pequeno, pois cada jogador pode configurar um tamanho máximo de download. |
| Tags de GameObject | Evite depender dessas tags. Todas voltam a `Untagged`. |
| UnityEvents | Use apenas destinos permitidos no mesmo conteúdo. |
| Materiais compartilhados | Considere que as alterações aparecem em todas as cópias, exceto com materiais instanciados, conforme descrito acima. |

## Câmeras que renderizam para uma textura [#cameras-that-render-to-a-texture]

Na primeira renderização de uma câmera para `targetTexture`, o jogo adiciona `ABI_RC.Core.LegacyMitigation.CameraDeactivationGuard` (em `Assembly-CSharp.dll`) ao GameObject da câmera. Ao desativar o GameObject, o componente desabilita a câmera caso ela esteja habilitada. Quando o GameObject é reativado, o componente habilita a câmera novamente, mesmo que um script ou uma animação a tenha desabilitado nesse intervalo. Assim, o jogo volta a habilitar a câmera ao reativar o GameObject mesmo que o componente tenha sido desabilitado enquanto o objeto estava inativo.

## Tópicos relacionados [#related]

[Componentes permitidos](/cck/allowed-components) lista os componentes que cada tipo de conteúdo pode usar, [Limites de conteúdo](/cck/content-limits) traz os limites por tipo de conteúdo e [Camadas](/cck/layers) descreve as regras de camadas. As páginas de [Componentes do CCK](/cck/components/) indicam a categoria de filtro de cada componente.

## Código-fonte [#source]

`ABI_RC.Core.Util.ContentFiltering.ContentFilter`, `ContentPermissions`, `ContentProfiles`, `Removable`, `ContentFixes`, `ABI_RC.Systems.ContentLoading.BlockReasons`, `ABI_RC.Systems.ContentLoading.AvatarLoader` e `ABI_RC.Core.LegacyMitigation.NonSpiHelper` em `Assembly-CSharp.dll`.
