---
title: "Fluxos de parâmetros"
description: "Tipos de CVR Parameter Stream, número salvo de cada tipo, valores lidos e intervalos, modos de aplicação e comportamento dos fluxos em avatares."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "add4fa130a4f"
---

O [CVR Parameter Stream](/cck/components/cvr-parameter-stream) fornece dados do jogo em tempo real aos parâmetros do Animator, como o horário, o estado do microfone, o ping ou a velocidade de um corpo rígido, sem precisar de scripts. Esta página reúne todos os tipos de fluxo, com o número que o CCK salva para cada um, os dados que leem e o intervalo de valores, seguidos dos modos de aplicação. A página do componente descreve os campos, as condições de atualização e os demais componentes necessários para cada categoria.

## Fluxos em avatares [#streams-on-an-avatar]

Em um avatar, o Parameter Stream só é executado na cópia de quem usa o avatar. O jogo remove o componente das cópias dos outros jogadores ao carregá-las. No caso de avatares, o Inspector oferece duas opções de saída.

| Output | Destino da escrita | Visível para outros jogadores |
| --- | --- | --- |
| Avatar Animator | Um parâmetro do próprio `Animator` do avatar, pelo mesmo mecanismo de escrita usado pelo menu Advanced Settings | Sim, se o parâmetro tiver um slot de sincronização |
| Sub Animator | Um parâmetro de outro `Animator` dentro do avatar, escrito diretamente | Não |

A saída Avatar Animator segue as [regras de escrita de parâmetros](/avatars/parameter-setters/). O jogo ignora os parâmetros principais, converte o valor para o tipo do parâmetro e só o envia aos demais jogadores se o parâmetro tiver um slot de sincronização ([Sincronização e perfis do AAS](/avatars/aas-bookkeeping/)). Comece o nome do parâmetro com `#` quando o valor precisar ficar restrito à tela de quem usa o avatar, como no caso de um ícone de microfone silenciado que só esse jogador precisa ver.

Como apenas o cliente de quem usa o avatar executa o fluxo, todos os tipos que consultam o "jogador local" leem os dados de quem usa o avatar. Em um prop ou mundo, cada cliente executa o fluxo com seus próprios valores, desde que as condições de atualização do componente permitam. Assim, Local Ping em um prop mostra a cada jogador o próprio ping.

A maioria dos tipos é atualizada a cada quadro. As entradas que escrevem em um CVR Variable Buffer só são atualizadas no ciclo lento, cerca de duas vezes por segundo.

## Horário [#time]

| ID | Nome no Inspector | Valor |
|----|----------------|-------|
| `0` | Time Seconds | Horário local em segundos desde a meia-noite, com os milissegundos na parte fracionária. |
| `10` | Time Seconds Utc | O mesmo valor em UTC. |

## Headset, foco e zoom [#headset-focus-and-zoom]

| ID | Nome no Inspector | Valor |
|----|----------------|-------|
| `20` | Device Mode | `1` em VR, `0` no modo desktop. |
| `30` | Headset On Head | `1` enquanto o sensor de proximidade do headset indicar que o jogador está usando o dispositivo. |
| `31` | Game Focused | `1` enquanto a janela do jogo estiver em foco. |
| `40` | Zoom Factor | Zoom atual no modo desktop, de `0` sem zoom até atingir suavemente `0.5` no zoom padrão. Ao usar a roda do mouse com o zoom ativo, o jogador pode variar o valor entre `0` e `0.9`. |
| `50` | Zoom Factor Curve | O mesmo valor de Zoom Factor. |
| `130` | Time Since Headset Removed | Segundos desde a retirada do headset, `0` enquanto estiver em uso. |
| `131` | Time Since Game Unfocused | Segundos desde que o jogo perdeu o foco, `0` enquanto estiver em foco. |
| `132` | Time Since AFK | Segundos desde que o jogador ficou ausente, `0` enquanto estiver presente. |

## Olhos e sincronização labial [#eyes-and-lip-sync]

| ID | Nome no Inspector | Valor |
|----|----------------|-------|
| `60`, `70` | Eye Movement Left X, Left Y | Direção do olhar do olho esquerdo do avatar, para dentro e para fora (X) e para baixo e para cima (Y), de `-1` a `1` em relação aos limites angulares do olho. |
| `80`, `90` | Eye Movement Right X, Right Y | Os mesmos valores para o olho direito. |
| `100`, `110` | Eye Blinking Left, Right | Grau de fechamento do olho correspondente, de `0` a `1`. |
| `120` | Viseme Level | Intensidade da sincronização labial do jogador, o mesmo valor do parâmetro principal `VisemeLoudness`. |

## Avatar e jogador local [#avatar-and-local-player]

| ID | Nome no Inspector | Valor |
|----|----------------|-------|
| `140` | Time Since Local Avatar Loaded | Segundos desde a última vez que o jogo atribuiu um corpo ao jogador. Isso inclui a conclusão do carregamento do avatar, a figura substituta atribuída no início de cada troca de avatar e o Lookalike quando usado na prévia. No próprio avatar, a contagem começa quando termina o carregamento desse avatar. Em um prop ou mundo, a contagem recomeça assim que o jogador inicia a troca, de modo que um valor baixo não comprova que o novo avatar está pronto. |
| `150` | Local World Download Percentage | De `0` a `1` durante o download do mundo em que o jogador está entrando. Nos demais casos, `0`. |
| `160` | Local FPS | Taxa de quadros do jogador, calculada a partir do tempo do último quadro. |
| `170` | Local Ping | Ping atual do jogador até o servidor de jogo da instância, `0` quando não há conexão. |
| `180` | Local Player Count | Número de jogadores na instância, incluindo o jogador local. |
| `190` | Local Time Since First World Join | Segundos desde a entrada do jogador no primeiro mundo da sessão. |
| `200` | Local Time Since World Join | Segundos desde a entrada do jogador no mundo atual. |
| `210` | Local Player Muted | `1` enquanto o microfone estiver silenciado ou enquanto a conversão de texto em fala estiver preparando ou reproduzindo uma mensagem do jogador. |
| `220` | Local Player Hud Enabled | `1` enquanto o HUD estiver visível. |
| `230` | Local Player Nameplates Enabled | `1` enquanto as placas de identificação dos outros jogadores estiverem visíveis. |
| `240` | Local Player Height | Valor em metros da configuração Player Height do jogador, dividido por `1.084`. |
| `250`, `251` | Local Player Left Controller Type, Right Controller Type | Número que identifica o controle da mão correspondente. A página do componente lista esses números. |
| `260` | Local Player Full Body Enabled | `1` enquanto o rastreamento de corpo inteiro estiver ativo. |
| `265` | Local Player Eye Tracking | `1` enquanto o jogo tiver dados de rastreamento ocular do jogador. |
| `266` | Local Player Mouth Tracking | `1` enquanto o jogo tiver dados de rastreamento da boca do jogador. |
| `400` | Avatar Height | Altura do ponto de vista (olhos) do avatar em metros, considerando a escala. |
| `401` | Avatar Upright | Altura atual do ponto de vista do jogador dividida pela altura em pé, de `0` a `1`. O valor diminui quando o jogador se agacha, se deita de bruços ou se inclina. |

## Mãos e comandos de entrada [#hands-and-input]

| ID | Nome no Inspector | Valor |
|----|----------------|-------|
| `270`, `280` | Trigger Left Value, Trigger Right Value | Grau de acionamento do gatilho, de `0` a `1`. O valor da esquerda é sempre `0` no modo desktop. |
| `290`, `300` | Grip Left Value, Grip Right Value | Grau de acionamento da empunhadura, de `0` a `1`. O valor da esquerda é sempre `0` no modo desktop. |
| `310`, `320` | Gripped Object Left, Gripped Object Right | `1` enquanto a mão correspondente estiver segurando um objeto. No modo desktop, o valor da direita indica se o jogador segura o único objeto possível nesse modo e o da esquerda permanece em `0`. |
| `1000` a `1004` | Input Car Steering, Accelerate, Brake, Handbrake, Boost | Comandos de controle do veículo. |
| `1100`, `1101` | Input Movement X, Y | Comandos de movimento do jogador, lateral (X) e para a frente (Y). |
| `1110`, `1111` | Input Look X, Y | Valores brutos do comando de direção do olhar. |
| `1120` | Input Jump | `1` enquanto o comando de pulo estiver pressionado. |
| `1150`, `1151` | Input Gesture Left, Right | Gesto da mão correspondente, o mesmo valor de `GestureLeft` e `GestureRight` (consulte [Gestos das mãos](/avatars/hand-gestures/)). |

## Transform [#transform]

Esses tipos leem o transform do GameObject em que está o componente Parameter Stream.

| ID | Nome no Inspector | Valor |
|----|----------------|-------|
| `500` a `502` | Transform Global Position X, Y, Z | Posição no espaço do mundo. |
| `510` a `512` | Transform Global Rotation X, Y, Z | Ângulos de Euler no espaço do mundo, de `0` a `360`. |
| `513` a `515` | Transform Global Scale X, Y, Z | Escala no espaço do mundo (aproximada). |
| `520` a `522` | Transform Local Position X, Y, Z | Posição local. |
| `530` a `532` | Transform Local Rotation X, Y, Z | Ângulos de Euler locais, de `0` a `360`. |
| `533` a `535` | Transform Local Scale X, Y, Z | Escala local. |

## Volumes de fluido [#fluid-volumes]

Em um avatar, esses tipos consultam o jogador que o usa. Em um prop, consultam o [Physics Influencer](/cck/components/physics-influencer) no GameObject do fluxo ou em um de seus pais.

| ID | Nome no Inspector | Valor |
|----|----------------|-------|
| `600` | Fluid Volume Submerged | `1` enquanto o jogador estiver dentro de um fluido até os ombros (avatar) ou enquanto o prop estiver dentro de um fluido. |
| `601` | Fluid Volume Depth | Profundidade de imersão do jogador ou do prop no fluido. |
| `602` | Fluid Volume Time Since Entered | Segundos desde a entrada em um fluido. |
| `603` | Fluid Volume Time Since Exit | Segundos desde a saída de um fluido. |

## Instância e menus [#instance-and-menus]

| ID | Nome no Inspector | Valor |
|----|----------------|-------|
| `1400` | Current Instance Type | Tipo de privacidade da instância, representado por um número. A página do componente lista esses números. |
| `1401` | Is Private Instance | `1` em uma instância privada. |
| `1402` | Is Public Instance | `1` quando a instância não é privada. |
| `1403` | Is Group Instance | `1` em uma instância de grupo. |
| `3000` | Is Any Menu Open | `1` enquanto qualquer menu do jogo estiver aberto. |
| `3001` | Is Main Menu Open | `1` enquanto o Main Menu estiver aberto. |
| `3002` | Is Quick Menu Open | `1` enquanto o Quick Menu estiver aberto. |
| `10000` | ChatBox Is Typing | `1` enquanto o indicador de digitação do jogador estiver visível. |

## Física, veículos, combate e navegação [#physics-vehicles-combat-and-navigation]

Cada um desses tipos lê os dados de um componente no GameObject do fluxo ou em um de seus pais e permanece em `0` na ausência desse componente.

| ID | Nome no Inspector | Componente consultado | Valor |
|----|----------------|-------|-------|
| `1600` | Rigidbody/Speed | `Rigidbody` | Velocidade em metros por segundo. |
| `1601` a `1603` | Rigidbody/Velocity X, Y, Z | `Rigidbody` | Velocidade no espaço do mundo. |
| `1604` a `1606` | Rigidbody/Local Velocity X, Y, Z | `Rigidbody` | Velocidade no espaço local do corpo rígido. |
| `1610` | Rigidbody/Acceleration | `Rigidbody` | Magnitude da variação de velocidade por segundo. |
| `1611` a `1613` | Rigidbody/Acceleration X, Y, Z | `Rigidbody` | Aceleração no espaço do mundo. |
| `1614` a `1616` | Rigidbody/Local Acceleration X, Y, Z | `Rigidbody` | Aceleração no espaço local. |
| `1700` | WheelHubController/Current Speed | [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) | Velocidade para a frente. |
| `1701` | WheelHubController/Speed Factor | CVR Wheel Hub Controller | Fator de velocidade. |
| `1710` | WheelHubController/Is Grounded | CVR Wheel Hub Controller | `1` enquanto alguma roda estiver em contato com o chão. |
| `1720` | WheelController/Is Grounded | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) | `1` enquanto essa roda estiver em contato com o chão. |
| `1721` | WheelController/RPM | CVR Wheel Controller | RPM dessa roda. |
| `1800` a `1802` | Current Health, Current Armor, Current Shield | O [Combat System](/cck/components/combat-system) do mundo, no caso de um avatar, ou um [Object Health](/cck/components/object-health) em um prop | Quantidade atual. |
| `1900` | NavMeshAgent/Speed | `NavMeshAgent` | Velocidade. |
| `1901` | NavMeshAgent/Remaining Distance | `NavMeshAgent` | Distância restante do trajeto. |
| `1902` | NavMeshAgent/Has Path | `NavMeshAgent` | `1` enquanto o agente tiver um trajeto. |
| `1903` | NavMeshAgent/On OffMeshLink | `NavMeshAgent` | `1` enquanto o agente estiver em uma ligação fora da malha. |
| `1904` | NavMeshAgent/OffMeshLink Type | `NavMeshAgent` | Tipo da ligação atual enquanto houver uma ligação ativa. |
| `2000` | Leg/Is on ground | [CVR Leg](/cck/components/cvr-leg) | `1` enquanto o pé correspondente estiver em contato com o chão. |

## Proprietário, sementes e cores do jogador [#owner-seeds-and-player-colours]

Esses tipos funcionam em avatares e props e permanecem em `0` em mundos. O proprietário é quem usa o avatar ou quem colocou o prop na cena.

| ID | Nome no Inspector | Valor |
|----|----------------|-------|
| `90000` | Seed Owner | CRC32 do ID de usuário do proprietário, com o mesmo número em todos os clientes. |
| `90001` | Seed Instance | CRC32 do ID de instância do prop. Exclusivo de props. |
| `90010` | Is Owner | `1` nos props que o jogador local colocou na cena, `0` nos props dos outros jogadores. Em avatares, o valor é sempre `1`, pois o fluxo só é executado na cópia de quem usa o avatar. |
| `90100` a `90102` | Owner Primary Color R, G, B | Cor primária do jogador proprietário, de `0` a `1` por canal. |
| `90103` a `90105` | Owner Secondary Color R, G, B | Cor secundária do proprietário. |
| `90106` a `90108` | Owner Emission Color R, G, B | Cor de emissão do proprietário, que corresponde à cor primária quando o jogador escolhe usá-la para emissão e à cor secundária nos demais casos. |

Um CRC32 é um número inteiro de até cerca de 4,3 bilhões. Um float só consegue representar números inteiros de forma exata até cerca de 16,7 milhões, e metade dos valores possíveis de CRC32 ultrapassa inclusive o limite de um parâmetro Int. Por isso, use as sementes com o modo `Mod` descrito abaixo, que opera sobre o número inteiro. Seed Owner com `Mod` e um valor estático de `4` atribui a cada jogador um valor estável de `0` a `3`. Se o proprietário não estiver na instância, a leitura retorna as cores padrão do ChilloutVR.

## Modos de aplicação [#application-modes]

Cada entrada combina o valor lido pelo fluxo com uma constante (Static Value) ou com o valor atual do destino antes da escrita.

| ID | Modo | Resultado |
|----|------|--------|
| `0` | Override | `value` |
| `10` | AddToCurrent | `current + value` |
| `21` | AddToStatic | `static + value` |
| `30` | SubtractFromCurrent | `current - value` |
| `41` | SubtractFromStatic | `static - value` |
| `50` | SubtractWithCurrent | `value - current` |
| `61` | SubtractWithStatic | `value - static` |
| `70` | MultiplyWithCurrent | `value * current` |
| `81` | MultiplyWithStatic | `value * static` |
| `91`, `101`, `111`, `121`, `131` | CompareLessThen, CompareLessThenEquals, CompareEquals, CompareMoreThenEquals, CompareMoreThen | `1` quando `value` é menor, menor ou igual, igual, maior ou igual ou maior que `static`, respectivamente. Caso contrário, `0`. |
| `141` | Mod | `value % static`, usando o valor absoluto de `static`, com um mínimo de `0.0001`. Para Seed Owner e Seed Instance, calcula o resto da divisão inteira pelo valor absoluto de `static`, descartando a parte fracionária do divisor e adotando um mínimo de `1`. |
| `151` | Pow | `value` elevado a `static` |

O CCK só mostra o campo Static Value nos modos cujo ID termina em `1`. Os quatro modos `Current` leem o valor atual do destino a cada atualização. Para Avatar Animator, leem o parâmetro do avatar (um bool como `1` ou `0`), para um `Animator`, o valor de ponto flutuante do parâmetro indicado pelo nome, para Variable Buffer, o valor do buffer e, para um valor de ponto flutuante personalizado, o valor sincronizado. Antes da build 27541677 (2026-12-20), os destinos do tipo `Animator` sempre retornavam `0` nessa leitura, e SubtractWithCurrent lia `0` em todos os tipos de destino.
