---
title: "Dinâmica de avatares e props com Dynamic Bones, Magica Cloth e vento"
description: "Movimento secundário em avatares e props na build atual do jogo, com Dynamic Bones, Magica Cloth 1 e 2, colisões entre conteúdos, vento com CVRWindZone, gravidade sincronizada, reinicialização após teletransporte e filtros de conteúdo."
tags: [avatars, props, dynamics, magica-cloth, dynamic-bones, wind, runtime]
source: "ABI_RC.Core.Player.CVRDynamicsManager (Assembly-CSharp.dll)"
sourceHash: "40a9c2c6f8bf"
---

Movimento secundário é o movimento independente de elementos como cabelos, caudas, orelhas, saias e tecidos. O ChilloutVR usa Dynamic Bones, Magica Cloth 1 e Magica Cloth 2 para simulá-lo. Depois de carregar um avatar ou prop, o jogo pode ajustar o culling, permitir que mãos de outros jogadores interajam com elementos simulados, aplicar vento e gravidade ou remover componentes conforme o filtro de conteúdo de quem vê a cena.

## Sistemas compatíveis [#supported-systems]

Os três sistemas são distribuídos separadamente do CCK, que não tem módulos adicionais para eles. Importe o pacote da Unity Asset Store para o projeto e use os componentes normalmente. O jogo inclui a própria cópia de cada sistema para executar os componentes serializados no conteúdo.

| Sistema | Conteúdo permitido | Observações |
|--------|------------|-------|
| Dynamic Bones (`DynamicBone`, `DynamicBoneCollider`, `DynamicBonePlaneCollider`) | avatares, props e mundos | O jogo usa uma implementação própria baseada em jobs (`Zettai.DbJobsAvatarManager`). Componentes com várias raízes aplicam as curvas de distribuição a cada raiz. |
| Magica Cloth 2 (`MagicaCloth`, `MagicaCapsuleCollider`, `MagicaSphereCollider`, `MagicaPlaneCollider`) | avatares, props e mundos | Funciona sem módulo do CCK, com suporte a tecido de malha, tecido de ossos e molas de ossos. |
| Magica Cloth 1 (`MagicaBoneCloth`, `MagicaBoneSpring`, `MagicaMeshCloth`, `MagicaMeshSpring`, `MagicaRenderDeformer`, `MagicaVirtualDeformer` e os respectivos colliders) | avatares, props e mundos | `MagicaAvatar`, `MagicaAvatarParts`, `MagicaPhysicsManager` e os componentes de vento do Magica Cloth 1 só são permitidos em mundos. |
| `Cloth` do Unity | apenas mundos | Removido de avatares e props. |

O Magica Cloth 2 é um asset pago, adquirido separadamente. Como o jogo o referencia pelo nome de assembly padrão `MagicaClothV2`, importe o pacote como foi distribuído e mantenha o nome da definição de assembly. A build atual do jogo não registra qual versão do Magica Cloth 2 inclui. Consulte as notas de versão antes de atualizar o pacote do projeto.

## Configurações de culling impostas pelo jogo [#culling-settings-the-game-enforces]

Ao carregar um avatar ou prop, o jogo reescreve as configurações de culling por câmera dos componentes Magica, o que pode alterar os valores definidos no Inspector.

| Componente | Avatar local | Demais cópias (avatares de outros jogadores e todos os props) |
|-----------|-----------------|---------------------------------------------------------|
| Magica Cloth 2, tecido de malha | Culling por câmera em `Off` | Culling por câmera em `Keep` (pausa quando oculto), com método `ManualRenderer` e os renderizadores de origem do tecido usados para culling |
| Magica Cloth 2, tecido e molas de ossos | Culling por câmera em `Off` | Mantém a configuração do Inspector |
| Magica Cloth 1, todos os tecidos | Modo de culling substituído | O modo de culling é substituído para tecidos de malha. Os demais mantêm a configuração do Inspector |

O tecido do avatar local continua em simulação mesmo quando o jogador olha para outro lado ou usa um espelho. No modo de culling padrão `AnimatorLinkage`, o tecido de ossos do Magica Cloth 2 segue o `Animator` do avatar. Como o jogo configura o Animator dos avatares remotos como Cull Update Transforms, o que corresponde a `Reset`, o tecido de ossos desses avatares é reinicializado quando nenhum de seus renderizadores está visível.

Nos avatares, o jogo também desativa o tratamento de teletransporte do Magica, selecionando o modo nenhum em `teleportMode` no Magica Cloth 2 e desmarcando `ResetAfterTeleport` no Magica Cloth 1. O próprio jogo reinicializa o tecido, conforme descrito em [Teletransportes](#teleports).

## Colisões entre conteúdos [#intercollision]

As colisões entre conteúdos permitem que os colliders de um jogador empurrem elementos simulados pelo Dynamic Bones e pelo Magica Cloth 2 de outro jogador. O `CVRDynamicsManager` usa apenas as configurações de quem vê a cena, por isso o avatar não pode forçar a ativação nem a desativação do recurso. O Magica Cloth 1 fica fora dessas colisões.

| Chave da configuração | Valores | Valor após a migração | Efeito |
|-------------|--------|-------------------------------------|------------------|
| `InteractionDynamicBoneInterCollisionEnabled` | ativado, desativado | ativado | Controla todo o recurso. |
| `InteractionDynamicBoneInterCollisionRelationFromMe` | `None`, `Friends`, `Everyone` | `Friends` | Define de quem são os elementos simulados que os colliders locais podem tocar. |
| `InteractionDynamicBoneInterCollisionRelationForMe` | `None`, `Friends`, `Everyone` | `Friends` | Define de quem são os colliders que podem tocar os elementos simulados locais. |
| `InteractionDynamicBoneInterCollisionRelationGlobal` | `None`, `Friends`, `Everyone` | `None` | Controla as colisões entre terceiros. Com `Friends`, ambos precisam ser amigos do jogador local. |
| `InteractionDynamicBoneInterCollisionPlacement` | `Hands`, `HandAndFingers`, `Everything` | `Hands` | Define quais colliders são compartilhados conforme o osso humanoide ao qual estão subordinados. |

A posição de um collider é determinada pelo osso humanoide mais próximo, encontrado ao subir até 20 níveis na hierarquia. `Hands` compartilha colliders abaixo dos ossos das mãos esquerda e direita, `HandAndFingers` inclui também os ossos dos dedos e `Everything` compartilha todos os colliders, inclusive os que não estão sob um osso humanoide.

Só avatares recebem a classificação de jogador local ou amigo. Para props, vale a relação de amizade com quem os colocou na cena. Props colocados pelo próprio jogador local não entram em nenhuma das duas categorias. Por isso, com as relações padrão em `Friends`, as mãos do jogador local só podem tocar os tecidos dos próprios props se a relação pertinente for alterada para `Everyone`.

### Colliders padrão das mãos [#default-hand-colliders]

Para que as mãos funcionem em todos os avatares humanoides, o jogo adiciona a cada osso da mão um collider de Dynamic Bones e um collider em cápsula de Magica Cloth 2 quando não encontra um collider do tipo correspondente na hierarquia daquela mão. O tamanho é calculado a partir do comprimento medido dos ossos. Se já houver um collider do tipo em qualquer ponto abaixo da mão, o jogo usa esse collider e o marca como collider de mão. Adicione colliders próprios para controlar o tamanho com que as mãos interagem com os elementos simulados de outros jogadores.

### Colliders compartilhados [#which-colliders-are-shared]

Em Dynamic Bones, o jogo exclui colliders com `Bound` em `Inside`, colliders planos e colliders cujo tamanho excede `0.5`. Para calcular o tamanho, multiplica o maior eixo da escala no espaço do mundo pelo maior valor entre raio, segundo raio e altura. Em Magica Cloth 2, colliders planos nunca são compartilhados.

Para restringir um collider de Dynamic Bones ao próprio conteúdo, inclua `NIC` entre colchetes no nome do GameObject, como em `HandCollider [NIC]`. Ao iniciar o collider, o jogo verifica o padrão `\[.*NIC.*\]`, com distinção entre maiúsculas e minúsculas, e desativa as colisões entre conteúdos para esse collider. Ele continua afetando os ossos do próprio conteúdo. O Magica Cloth 2 não tem uma marcação equivalente no nome.

### Colisões globais no Magica Cloth 2 [#global-collisions-for-magica-cloth-2]

Desde a versão 2026.4.0, o Magica Cloth 2 usa um pool compartilhado de colliders para colisões entre conteúdos. Cada tecido só recebe colliders de avatares e props cujo ponto de referência esteja a até 3 m do seu, e o jogo atualiza o pool cerca de uma vez por segundo. Isso evita travamentos breves em instâncias lotadas com a relação global ativada. As colisões entre conteúdos do Dynamic Bones não têm esse limite de distância.

## Vento [#wind]

Todo vento no jogo passa pelo componente `ABI.CCK.Components.CVRWindZone` em `Assembly-CSharp.dll`, que não faz parte do CCK. Ao carregar um mundo ou prop, o jogo adiciona um `CVRWindZone` ao lado de cada `WindZone` do Unity, `MagicaWindZone` do Magica Cloth 2 ou componente de vento do Magica Cloth 1 que encontra. Em seguida, copia as configurações de origem e cria os componentes equivalentes que faltam no mesmo objeto. Uma única zona controla assim o vento do Unity, que afeta árvores do terreno e outros objetos que leem Unity Wind Zones, além do vento do Magica Cloth 1, do Magica Cloth 2 e do Dynamic Bones.

Fontes de vento só são permitidas em props e mundos. Avatares não aceitam mais zonas de vento do Unity, `MagicaWindZone` nem `CVRWindZone`, por isso o avatar não pode soprar o próprio cabelo. A opção de vento do Dynamic Bones foi removida e o vento sempre afeta a simulação. Para evitar esse efeito, use o filtro de conteúdo de zonas de vento para remover as zonas dos props.

| Campo de `CVRWindZone` | Padrão | Faixa | Observações |
|---------------------|---------|-------|-------|
| `mode` | `GlobalDirectional` | | Valores na tabela a seguir. |
| `windMain` | `5` | `0` a `30` | Intensidade. |
| `windTurbulence` | `1` | `0` a `1` | |
| `radius` | `10` | | Modos esféricos. |
| `boxSize` | `(10, 10, 10)` | | Modo em caixa. |
| `directionAngleX`, `directionAngleY` | `0` | `-180` a `180` | Direção em relação ao objeto nos modos direcionais. |
| `windPulseMagnitude` | `0.5` | `0` a `1` | Repassado ao vento do Unity. |
| `windPulseFrequency` | `0.5` | `0` a `10` | Repassado ao vento do Unity e ao Magica Cloth 1. |
| `attenuation` | interpolação suave de `1` a `0` | | Atenuação ao longo da área, do centro à borda. |
| `isAddition` | `false` | | Zona aditiva, descrita abaixo. |

| Modo | Unity Wind Zone | Magica Cloth 2 | Magica Cloth 1 |
|------|-----------------|----------------|----------------|
| `GlobalDirectional` | Directional | Global | `MagicaDirectionalWind` |
| `SphereDirectional` | Directional | Sphere | `MagicaAreaWind` com `radius` |
| `BoxDirectional` | Directional | Box | `MagicaAreaWind` com `boxSize` |
| `SphereRadial` | Spherical | Sphere radial | `MagicaAreaWind` com `radius` |

Na conversão dos componentes existentes, uma zona de vento do Unity em Directional passa a `GlobalDirectional`, e uma em Spherical passa a `SphereRadial`. As duas mantêm a intensidade, a turbulência e os dois valores do pulso. Uma `MagicaWindZone` preserva o modo, a intensidade, a turbulência, a direção, a atenuação, o tamanho e a opção de adição. No Magica Cloth 1, o vento direcional passa a `GlobalDirectional` e o vento de área passa a `BoxDirectional` ou `SphereDirectional`. Campos ausentes no componente de origem mantêm os valores padrão da tabela.

### Combinação de zonas no Dynamic Bones [#how-dynamic-bones-combine-zones]

O Dynamic Bones combina as forças do vento da mesma forma que o Magica Cloth 2. A cada quadro, o jogo amostra o vento em um único ponto por conjunto de Dynamic Bones, no centro dos ossos do avatar ou prop.

1. O jogo considera todas as zonas com força perceptível no ponto de amostragem. Uma zona global conta como uma zona de volume infinito.
2. Entre as zonas não aditivas, a de menor volume fornece a força de base. Assim, uma zona de rajada dentro de uma brisa que cobre o mundo inteiro substitui a brisa naquele ponto.
3. Até três zonas aditivas somam sua força à base, na ordem em que foram ativadas. O jogo ignora as demais.

## Gravidade [#gravity]

Zonas de gravidade e alterações na gravidade do mundo também afetam a dinâmica. O cliente local envia no pacote de movimento a direção da gravidade que aplica ao jogador. Os clientes remotos usam essa direção no Dynamic Bones, no Magica Cloth 1 e no Magica Cloth 2 das respectivas cópias do avatar. Assim, cada cliente dispensa a amostragem de gravidade para todos os avatares da instância e todos veem o cabelo cair na mesma direção. A página [Gravity Zone](/cck/components/gravity-zone) descreve as zonas.

## Teletransportes [#teleports]

Em um teletransporte sem interpolação, como um reaparecimento, o cliente local incrementa o contador de continuidade enviado no pacote de movimento. O cliente local e os remotos reinicializam o Dynamic Bones, o Magica Cloth 1 e o Magica Cloth 2 do avatar, preservando a pose atual. Assim, os cabelos e tecidos passam imediatamente à nova posição, sem se esticar pelo mapa nem tremer. Como o jogo já trata esse caso, ele desativa a detecção de teletransporte do Magica nos avatares.

## Filtros de conteúdo [#content-filters]

O filtro de conteúdo de quem vê a cena pode remover componentes de dinâmica de avatares e props antes de exibi-los. Os filtros e seus valores padrão constam em [Filtragem de conteúdo](/cck/content-filtering). A tabela indica o que cada filtro remove dos sistemas de dinâmica.

| Sinalizador de `Removable` | Componentes removidos |
|------------------|---------|
| `DynamicBones` | `DynamicBone`, tecidos e molas de ossos do Magica Cloth 2, `MagicaBoneCloth` e `MagicaBoneSpring` do Magica Cloth 1 |
| `DynamicMesh` | Tecido de malha do Magica Cloth 2 e `MagicaMeshCloth` do Magica Cloth 1 |
| `DynamicBones` e `DynamicMesh` em conjunto | `MagicaMeshSpring`, `MagicaRenderDeformer` e `MagicaVirtualDeformer` do Magica Cloth 1 |
| `DynamicsColliders` | `DynamicBoneCollider`, `DynamicBonePlaneCollider` e todos os colliders de Magica Cloth 1 e 2 |
| `WindZone` | `WindZone` do Unity, `MagicaWindZone` e `CVRWindZone` em props |

Antes da versão 2026.4.0, o filtro Dynamic Mesh só removia o tecido de malha do Magica Cloth 2 quando o filtro Dynamic Bones também estava ativo. Cada filtro agora remove seu tipo de tecido de forma independente.

Prepare o avatar para manter a aparência sem a simulação. Uma saia cuja forma só funciona com a simulação de tecido pode parecer deformada para quem usa o filtro.

## Tópicos relacionados [#related]

A página [Escala e culling](/avatars/scaling-and-culling) descreve o efeito do culling sobre a dinâmica de avatares remotos. [CVR Avatar](/cck/components/cvr-avatar) descreve o componente raiz, e [CVR Pointer](/cck/components/cvr-pointer) explica por que evitar ponteiros na hierarquia de Magica Cloth.
