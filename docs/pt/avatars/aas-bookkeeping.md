---
title: "Sincronização e perfis do AAS"
description: "Sincronização dos parâmetros do Animator pelas Advanced Avatar Settings, com o limite de 3200 bits, o layout de sincronização, os nomes usados pelo menu AAS e as regras de salvamento em perfis."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "5ce2fa1c31f5"
---

Quando as Advanced Avatar Settings (AAS) estão ativas no avatar, o jogo sincroniza os parâmetros personalizados do Animator com os outros jogadores. O limite é de 3200 bits para todos os parâmetros, com 32 bits por valor de ponto flutuante ou inteiro e 8 bits por grupo de até oito booleanos. Os parâmetros que não couberem nesse limite ficam restritos ao cliente local. No menu AAS, os itens de cor e joystick exigem sufixos nos nomes dos parâmetros (`-r`/`-g`/`-b`, `-x`/`-y`/`-z`). O jogo só salva em perfis os parâmetros associados a algum item do menu.

## Critérios de sincronização [#which-parameters-sync]

Ao carregar o avatar, o jogo executa `AvatarAnimatorManager.CreateParameterDefinition` uma vez para cada parâmetro do Animator. Para entrar no layout de sincronização, o parâmetro precisa pertencer a um avatar com a opção Avatar Uses Advanced Settings ativada no `CVRAvatar` (`avatarUsesAdvancedSettings`), ter um nome válido que não comece com `#` e caber no limite de bits. Parâmetros do tipo `Trigger`, [parâmetros principais](/avatars/animator-parameters/) e parâmetros controlados por curvas de animação ficam fora do layout.

O menu AAS não determina quais parâmetros são sincronizados. Todo parâmetro do controlador que atende aos critérios ocupa parte do limite, inclusive os que já não estão em uso. Com as Advanced Avatar Settings desativadas no avatar, nenhum parâmetro personalizado é sincronizado.

## Limite de bits para sincronização [#bit-budget]

`AvatarDefinitions` define os limites.

```csharp
public const int AAS_MAX_SYNCED_BITS = 3200;
public const int AAS_FLOAT_BIT_USAGE = 32;
public const int AAS_INT_BIT_USAGE = 32;
public const int AAS_BOOL_BYTE_BIT_USAGE = 8;
```

| Tipo de parâmetro | Consumo |
| --- | --- |
| `Float` | 32 bits |
| `Int` | 32 bits |
| `Bool` | 8 bits para o primeiro booleano de cada grupo de até oito e `0` para os sete seguintes |
| `Trigger` | 0 bits (sempre local) |

O jogo verifica os parâmetros um por um, na ordem do controlador. Se a inclusão de um parâmetro ultrapassar os 3200 bits, ele fica no cliente local, mas um parâmetro posterior que ocupe menos espaço ainda pode caber, como um booleano que aproveite um byte já reservado. Deixe alguns bits livres, pois o jogo não avisa quando deixa um parâmetro fora da sincronização.

## Layout de sincronização [#sync-layout]

Ao concluir a configuração do avatar, o jogo ordena os parâmetros sincronizados por tipo, começando pelos de ponto flutuante, seguidos dos inteiros e dos booleanos. Em seguida, atribui a cada um um índice de sincronização e reúne os valores padrão nos dados de sincronização do AAS. O jogo também calcula o hash do layout a partir dos nomes e tipos para que cada cliente receptor possa conferir se montou o mesmo layout para aquele avatar.

Sempre que um parâmetro sincronizado recebe um valor no cliente de quem usa o avatar, o cliente atualiza os dados de sincronização e marca a entrada correspondente como alterada. O envio pode conter os dados completos, acompanhados do hash do layout, ou uma atualização incremental que identifica pelo índice apenas as entradas alteradas. O cliente receptor só aceita os dados completos se o hash do layout e o tamanho dos dados corresponderem aos que espera. As atualizações incrementais são aplicadas entrada por entrada, e as cópias remotas nunca enviam alterações de volta.

Enquanto aguarda a primeira pose e as configurações de quem usa um avatar remoto, o cliente receptor mantém o avatar inativo e adia a configuração. Se os dados completos de sincronização chegarem nesse intervalo, o cliente os guarda e os valida durante a configuração, antes de o jogo notificar que o avatar remoto foi carregado. Os valores só são aplicados se o hash do layout e o tamanho dos dados corresponderem aos esperados. Como a ativação precede a configuração, os componentes e scripts do avatar ainda executam `Awake` e `OnEnable` antes da aplicação dos valores. O jogo envia a notificação de carregamento mesmo quando rejeita os dados. Antes da versão 2026.4.0, o cliente ativava o avatar e voltava a ocultá-lo durante essa espera.

## Itens do menu AAS e nomes dos parâmetros [#aas-menu-entries-and-parameter-names]

Ao configurar o avatar, o jogo lê cada `CVRAdvancedSettingsEntry` e registra, com base no campo `machineName`, os nomes dos parâmetros do Animator que aquele item controla.

| Tipo de item | Parâmetros do Animator |
| --- | --- |
| `MaterialColor` | `<machineName>-r`, `<machineName>-g`, `<machineName>-b` |
| `Joystick3D`, `InputVector3` | `<machineName>-x`, `<machineName>-y`, `<machineName>-z` |
| `Joystick2D`, `InputVector2` | `<machineName>-x`, `<machineName>-y` |
| Demais tipos (`Slider`, `Dropdown`, `Toggle`, ...) | `<machineName>` |

Para um seletor de cor chamado `HairColor`, por exemplo, o controlador precisa declarar os parâmetros de ponto flutuante `HairColor-r`, `HairColor-g` e `HairColor-b`, pois o seletor não envia valores a um parâmetro com o nome `HairColor` sem sufixo.

Ao identificar o parâmetro pelo nome em um item do menu, o jogo o marca como `IsAAS`, o que permite salvá-lo em perfis.

## Perfis [#profiles]

`GetAdditionalSettingsCurrent()` reúne todos os parâmetros para os quais `CanSaveToProfile` é verdadeiro.

```csharp
public bool CanSaveToProfile => isValid && !isCore && !IsReadOnly && IsAAS;
```

O jogo só salva em perfis os parâmetros válidos que pertencem a um item do menu AAS, com exceção dos parâmetros principais e dos que uma curva de animação controla. Um parâmetro controlado apenas por scripts, drivers de animação ou OSC ainda é sincronizado se couber no limite, mas nunca é salvo em um perfil.

Ao carregar um perfil, `ApplyAdvancedSettingsFileProfile(values)` aplica cada valor salvo com `SetParameter` e notifica o menu com `SendAdvancedAvatarUpdate(name, value, markChange: false)`. `ApplyDefaultAASProfile()` segue o mesmo procedimento para aplicar os valores padrão do avatar, e o jogo só chama esse método ao configurar o avatar local.

## Inspeção do avatar [#inspecting-an-avatar]

Para ferramentas e mods, `AvatarAnimatorManager` expõe duas propriedades de somente leitura.

| Propriedade | Significado |
| --- | --- |
| `SyncedParameterCount` | Total de parâmetros incluídos no layout de sincronização. |
| `AasLayoutHash` | Hash do layout de sincronização, que deve ser igual em dois clientes com o mesmo avatar. |

O jogo deixou de expor os contadores por tipo (`AASBitUsage`, `AASSyncedFloatCount` e outros) e o sinalizador único de alterações pendentes que existiam em builds anteriores.
