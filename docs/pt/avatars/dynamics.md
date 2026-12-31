---
title: "Dinâmica de avatares e props com Dynamic Bones, Magica Cloth e vento"
description: "Movimento secundário em avatares e props na build atual do jogo, com Dynamic Bones, Magica Cloth 1 e 2, colisões entre conteúdos, zonas de vento, gravidade sincronizada, reinicialização após teletransporte e filtros de conteúdo."
tags: [avatars, props, dynamics, magica-cloth, dynamic-bones, wind, runtime]
source: "ABI_RC.Core.Player.CVRDynamicsManager (Assembly-CSharp.dll)"
sourceHash: "f9a1d757d40c"
---

O movimento secundário abrange tudo que balança, quica ou ondula de forma independente, como cabelos, caudas, orelhas, saias e tecidos. O ChilloutVR usa três sistemas para simulá-lo: Dynamic Bones, Magica Cloth 1 e Magica Cloth 2. Esta página explica o comportamento desses sistemas após o carregamento do avatar ou prop, incluindo as configurações de culling que o jogo substitui, a interação com as mãos de outros jogadores, a ação do vento e da gravidade e o que os filtros de conteúdo de quem vê a cena removem.

## Sistemas compatíveis [#supported-systems]

Nenhum dos três sistemas acompanha o CCK. Importe o pacote da Unity Asset Store para o projeto e use os componentes normalmente. O CCK não tem módulos adicionais para esses sistemas. O jogo inclui a própria versão de cada sistema e a utiliza para executar os componentes salvos no conteúdo.

| Sistema | Conteúdo permitido | Observações |
|--------|------------|-------|
| Dynamic Bones (`DynamicBone`, `DynamicBoneCollider`, `DynamicBonePlaneCollider`) | avatares, props e mundos | O jogo usa uma implementação própria que difere em alguns detalhes da versão da Asset Store. Componentes com várias raízes aplicam as curvas de distribuição a todas elas. |
| Magica Cloth 2 (`MagicaCloth`, `MagicaCapsuleCollider`, `MagicaSphereCollider`, `MagicaPlaneCollider`) | avatares, props e mundos | Tecidos de malha, tecidos de ossos e molas de ossos funcionam normalmente. |
| Magica Cloth 1 (`MagicaBoneCloth`, `MagicaBoneSpring`, `MagicaMeshCloth`, `MagicaMeshSpring`, `MagicaRenderDeformer`, `MagicaVirtualDeformer` e os respectivos colliders) | avatares, props e mundos | `MagicaAvatar`, `MagicaAvatarParts`, `MagicaPhysicsManager` e os componentes de vento do Magica Cloth 1 só são permitidos em mundos. |
| `Cloth` do Unity | apenas mundos | Removido de avatares e props. |

O Magica Cloth 2 é um asset pago, adquirido separadamente. O jogo o referencia pelo nome de assembly padrão `MagicaClothV2`, portanto importe o pacote como foi distribuído e mantenha o nome da definição de assembly. Antes de atualizar o pacote no projeto, consulte as notas de versão para identificar qual versão do Magica Cloth 2 acompanha o jogo.

## Configurações de culling impostas pelo jogo [#culling-settings-the-game-enforces]

Ao carregar um avatar ou prop, o jogo altera as configurações de culling por câmera dos componentes Magica. Por isso, os valores configurados no Inspector nem sempre correspondem aos usados durante a simulação.

| Componente | Avatar local | Demais cópias (avatares de outros jogadores e todos os props) |
|-----------|-----------------|---------------------------------------------------------|
| Magica Cloth 2, tecido de malha | Culling por câmera em `Off` | Culling por câmera em `Keep` (pausa quando oculto), método `ManualRenderer`, com os próprios renderizadores de origem do tecido usados para culling |
| Magica Cloth 2, tecido e molas de ossos | Culling por câmera em `Off` | Mantém a configuração definida no projeto |
| Magica Cloth 1, todos os tecidos | Modo de culling substituído | O modo de culling é substituído para tecidos de malha. Os demais mantêm a configuração definida no projeto |

O tecido do avatar local nunca pausa, por isso continua em simulação quando o jogador olha para outro lado ou usa um espelho. No modo de culling padrão `AnimatorLinkage`, o tecido de ossos do Magica Cloth 2 segue o `Animator` do avatar. O jogo configura todos os componentes `Animator` dos avatares, inclusive os das cópias dos outros jogadores, como Always Animate. O Magica interpreta essa opção como culling em `Off`, de modo que o tecido de ossos dos avatares remotos continua em simulação mesmo quando nenhum de seus renderizadores está visível. O culling por distância, campo de visão ou classificação ainda desativa o avatar inteiro, incluindo o tecido (consulte [Escala e culling](/avatars/scaling-and-culling#what-happens-when-an-avatar-is-culled)).

Nos avatares, o jogo também desativa o tratamento de teletransporte do Magica (define `teleportMode` do Magica Cloth 2 como nenhum e desmarca `ResetAfterTeleport` do Magica Cloth 1), pois já reinicializa o tecido por conta própria, conforme descrito em [Teletransportes](#teleports).

## Colisões entre conteúdos [#intercollision]

As colisões entre conteúdos permitem que os colliders de um jogador empurrem elementos simulados pelo Dynamic Bones e pelo Magica Cloth 2 de outro jogador. O recurso é controlado exclusivamente pelas configurações de quem vê a cena, em Settings > Interactions > Dynamic Bone Interaction. O avatar não pode forçar a ativação nem a desativação. O Magica Cloth 1 não participa dessas colisões.

| Configuração (chave) | Valores | Padrão | Efeito |
|---------------|--------|---------|------------------|
| Enable Interaction (`InteractionDynamicBoneInterCollisionEnabled`) | ativado, desativado | ativado | Controla todo o recurso. |
| I can interact with (`InteractionDynamicBoneInterCollisionRelationFromMe`) | None, Friends, Everyone | Friends | Define de quem são os elementos simulados que os colliders locais podem tocar. |
| Can interact with me (`InteractionDynamicBoneInterCollisionRelationForMe`) | None, Friends, Everyone | Friends | Define de quem são os colliders que podem tocar os elementos simulados locais. |
| Global Interaction (`InteractionDynamicBoneInterCollisionRelationGlobal`) | None, Friends, Everyone | None | Colisões entre terceiros. Com Friends, ambos precisam ser amigos do jogador local. |
| Collision Placement (`InteractionDynamicBoneInterCollisionPlacement`) | Hands, HandAndFingers, Everything | Hands | Define quais colliders são compartilhados de acordo com o osso humanoide sob o qual estão. |

A posição de um collider corresponde ao osso humanoide mais próximo, localizado ao percorrer os objetos pais na hierarquia até 20 níveis acima. Hands compartilha os colliders sob os ossos das mãos esquerda e direita, HandAndFingers inclui os ossos dos dedos e Everything compartilha todos os colliders, inclusive os que não estão sob nenhum osso humanoide.

O jogo só classifica o avatar de um jogador como pertencente ao jogador local ou a um amigo. Para props, vale a relação de amizade com quem os colocou na cena. Um prop colocado pelo próprio jogador local não se enquadra em nenhuma dessas duas categorias. Assim, com as relações padrão em Friends, as mãos do jogador local não tocam o tecido dos props que ele colocou na cena. Para isso, é necessário selecionar Everyone.

### Colliders padrão das mãos [#default-hand-colliders]

Para que as mãos funcionem em todos os avatares, o jogo adiciona um collider de Dynamic Bones e um collider em cápsula de Magica Cloth 2 a cada osso da mão de um avatar humanoide quando não encontra um collider do tipo correspondente sob aquele osso. O tamanho depende do comprimento medido dos ossos das mãos. Se já houver um collider daquele tipo em qualquer ponto da hierarquia abaixo da mão, o jogo usa o collider existente e o identifica como collider da mão, sem adicionar outro. Adicione colliders próprios às mãos para controlar o tamanho da área de contato com os elementos simulados dos outros jogadores.

### Colliders compartilhados [#which-colliders-are-shared]

Nem todos os colliders participam. Em Dynamic Bones, o jogo ignora colliders com `Bound` em `Inside`, colliders planos e colliders com tamanho superior a `0.5` (o maior eixo da escala no espaço do mundo multiplicado pelo maior valor entre o raio, o segundo raio e a altura). No Magica Cloth 2, colliders planos nunca são compartilhados.

Para restringir um collider de Dynamic Bones ao próprio conteúdo, inclua `NIC` entre colchetes no nome do GameObject, como em `HandCollider [NIC]`. Ao inicializar o collider, o jogo verifica se o nome corresponde ao padrão `\[.*NIC.*\]` (com distinção entre maiúsculas e minúsculas) e desativa as colisões entre conteúdos para aquele collider. Ele continua afetando os ossos do próprio conteúdo, sem afetar os de terceiros. Não existe marcação equivalente no nome para colliders do Magica Cloth 2.

### Colisões globais no Magica Cloth 2 [#global-collisions-for-magica-cloth-2]

Desde a versão 2026.4.0, as colisões entre conteúdos do Magica Cloth 2 usam um pool compartilhado de colliders, evitando que cada tecido receba todos os colliders permitidos. Cada tecido recebe apenas colliders de avatares e props cujo ponto de referência esteja a até 3 m do ponto de referência do próprio tecido. O jogo atualiza o pool cerca de uma vez por segundo. Isso evita travamentos breves em instâncias lotadas com Global Interaction ativado. As colisões entre conteúdos do Dynamic Bones não têm esse limite de distância.

## Vento [#wind]

Adicione uma única fonte de vento a um prop ou mundo, um `WindZone` do Unity ou um `MagicaWindZone` do Magica Cloth 2 (os componentes de vento do Magica Cloth 1 funcionam apenas em mundos). A fonte afeta o vento do próprio Unity (árvores do terreno e tudo que responde a Unity Wind Zones), o Magica Cloth 1, o Magica Cloth 2 e o Dynamic Bones. Quando o conteúdo carrega, o jogo adiciona ao objeto as fontes equivalentes dos outros sistemas com as configurações da tabela abaixo, dispensando uma fonte para cada sistema. O vento de uma fonte Magica também faz o vento do Unity girar junto com o objeto.

Fontes de vento só são permitidas em props e mundos. Unity Wind Zones e `MagicaWindZone` não são permitidos em avatares, por isso um avatar não pode aplicar vento ao próprio cabelo. A antiga configuração de vento do Dynamic Bones foi removida. O vento sempre afeta o Dynamic Bones, e quem quiser evitar esse efeito pode remover as zonas de vento dos props com o filtro de conteúdo Wind Zones.

| Componente adicionado | Modo resultante | Configurações copiadas do componente | Configurações que não são copiadas |
|-----------|---------|----------------------------|------------|
| `WindZone` do Unity, Directional | Direcional global | Main, Turbulence, Pulse Magnitude, Pulse Frequency. A direção é a direção frontal do objeto. | |
| `WindZone` do Unity, Spherical | Radial esférico | Main, Turbulence, Pulse Magnitude, Pulse Frequency | Radius. A zona sempre recebe um raio de `10`, e o jogo também define o Radius da própria zona do Unity como `10`. |
| `MagicaWindZone` | Mesmo modo: global, esférico, em caixa ou radial esférico | Main, turbulência, ângulos de direção, atenuação, sinalizador de adição e o raio ou tamanho da caixa | Magnitude e frequência do pulso |
| Vento direcional do Magica Cloth 1 | Direcional global | Main, turbulência, frequência, direção | Magnitude do pulso |
| Vento de área do Magica Cloth 1 | Direcional em caixa ou direcional esférico | Main, turbulência, frequência, direção, raio e tamanho da área | Atenuação |

Os valores que não são copiados mantêm os padrões do jogo: intensidade `5` (faixa de `0` a `30`), turbulência `1`, raio `10`, tamanho da caixa de `10` em cada eixo, ângulos de direção `0`, magnitude do pulso `0.5`, frequência do pulso `0.5`, curva de atenuação com transição suave de `1` no centro a `0` na borda e sem adição. O Dynamic Bones mede uma zona esférica pelo raio multiplicado pela escala X do objeto e uma zona em caixa no espaço local do objeto, de modo que a escala do objeto também altera a área.

| Modo | Unity Wind Zone | Magica Cloth 2 | Magica Cloth 1 |
|------|-----------------|----------------|----------------|
| Direcional global | Directional | Global | Vento direcional |
| Direcional esférico | Directional | Sphere | Vento de área com o raio |
| Direcional em caixa | Directional | Box | Vento de área com o tamanho da caixa |
| Radial esférico | Spherical | Sphere radial | Vento de área com o raio |

### Combinação de zonas no Dynamic Bones [#how-dynamic-bones-combine-zones]

O Dynamic Bones combina as forças do vento da mesma forma que o Magica Cloth 2. A cada quadro, o jogo amostra o vento em um único ponto por conjunto de Dynamic Bones (o centro dos ossos do avatar ou prop), em vez de amostrá-lo em cada osso.

1. O jogo considera todas as zonas que produzem uma força perceptível nesse ponto. Uma zona global conta como uma zona de volume infinito.
2. Entre as zonas não aditivas, a de menor volume fornece a força de base. Dessa forma, uma pequena zona de rajada dentro de uma brisa que cobre o mundo inteiro substitui a brisa.
3. Até três zonas aditivas somam sua força à base, na ordem em que foram ativadas. O jogo ignora as demais.

## Gravidade [#gravity]

As zonas de gravidade e as alterações na gravidade do mundo também afetam a dinâmica. A direção da gravidade é sincronizada pela rede. O cliente de quem usa o avatar inclui nos dados de movimento a direção da gravidade que aplica ao jogador, e todos os outros clientes aplicam essa direção ao Dynamic Bones, ao Magica Cloth 1 e ao Magica Cloth 2 das respectivas cópias do avatar. Assim, todos veem o cabelo cair na mesma direção. A página [Gravity Zone](/cck/components/gravity-zone) descreve as zonas de gravidade.

## Teletransportes [#teleports]

Durante um teletransporte sem interpolação, como um reaparecimento, o cliente local e todos os clientes remotos reinicializam o Dynamic Bones, o Magica Cloth 1 e o Magica Cloth 2 do avatar, preservando a pose atual. Assim, cabelos e tecidos passam imediatamente à nova posição sem se esticar pelo mapa nem tremer. Por isso, o jogo desativa a detecção de teletransporte do próprio Magica nos avatares.

## Desativação de Dynamic Bones [#disabling-dynamic-bones]

Quando um `DynamicBone` que o jogo já está simulando é desativado, por exemplo por uma animação que alterna a ativação do componente ou de seu GameObject, o jogo restaura a posição e a rotação locais dos ossos registradas na configuração inicial do componente. O osso raiz mantém a posição e só recupera a rotação original se não tiver ramificações em vários ossos filhos. Antes da build 27541677 (2026-12-20), os ossos permaneciam na última pose simulada.

## Filtros de conteúdo [#content-filters]

O filtro de conteúdo de quem vê a cena pode remover componentes de dinâmica de um avatar ou prop antes de exibi-lo. Cada item em Removables, em Settings > Content Filters, pode ser configurado como Hide, Friends ou Show. A página [Filtragem de conteúdo](/cck/content-filtering) reúne os valores padrão. A tabela indica o que cada filtro remove dos sistemas de dinâmica.

| Filtro | Componentes removidos |
|--------|---------|
| Bone Dynamics | `DynamicBone`, tecidos e molas de ossos do Magica Cloth 2, `MagicaBoneCloth` e `MagicaBoneSpring` do Magica Cloth 1 |
| Cloth Dynamics | Tecido de malha do Magica Cloth 2, `MagicaMeshCloth` do Magica Cloth 1 |
| Bone Dynamics e Cloth Dynamics em conjunto | `MagicaMeshSpring`, `MagicaRenderDeformer` e `MagicaVirtualDeformer` do Magica Cloth 1 |
| Dynamics Colliders | `DynamicBoneCollider`, `DynamicBonePlaneCollider` e todos os colliders do Magica Cloth 1 e 2 |
| Wind Zones (apenas props) | `WindZone` do Unity e `MagicaWindZone`, além das fontes de vento que o jogo adicionou para eles |

Antes da versão 2026.4.0, o filtro Cloth Dynamics só removia tecidos de malha do Magica Cloth 2 quando o filtro Bone Dynamics também estava ativo. Agora cada filtro remove seu tipo de tecido de forma independente.

Prepare o avatar para manter a aparência quando a dinâmica for removida. Uma saia que só tem forma de saia durante a simulação de tecido parecerá deformada para quem aplicar o filtro. Para verificar, selecione Hide em Bone Dynamics e Cloth Dynamics, mantenha Filter Own Avatar ativado (essa opção aplica os filtros ao avatar local e vem ativada por padrão), recarregue o avatar e observe-o em um espelho.

## Tópicos relacionados [#related]

A página [Escala e culling](/avatars/scaling-and-culling) descreve o que ocorre com a dinâmica dos avatares remotos quando são ocultados pelo culling. [CVR Avatar](/cck/components/cvr-avatar) é o componente raiz, e [CVR Pointer](/cck/components/cvr-pointer) explica por que os ponteiros não devem ficar na hierarquia do Magica Cloth.
