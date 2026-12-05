---
title: "Sincronização e perfis do AAS"
description: "Quais parâmetros do Animator do avatar são sincronizados por Advanced Avatar Settings, como ocupam o limite de 3200 bits, como funciona o layout de sincronização, como o menu AAS usa os nomes e o que é salvo nos perfis."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "01935c2abc87"
---

Advanced Avatar Settings (AAS) faz seus parâmetros personalizados do Animator chegarem a outros jogadores. Esses parâmetros só são sincronizados se você ativar Advanced Avatar Settings no avatar, e todos compartilham um limite de 3200 bits. Cada float ou int sincronizado ocupa 32 bits, e cada grupo de até oito bools ocupa 8 bits. O que excede o limite fica local. Os itens de cor e joystick no menu exigem sufixos nos parâmetros (`-r`/`-g`/`-b`, `-x`/`-y`/`-z`). Só os parâmetros associados a um item do menu são salvos nos perfis.

## Quais parâmetros são sincronizados

Quando o avatar carrega, `AvatarAnimatorManager.CreateParameterDefinition` é executado uma vez por parâmetro do Animator. Para entrar no layout de sincronização, o parâmetro precisa pertencer a um avatar com Advanced Avatar Settings habilitado no `CVRAvatar` (`avatarUsesAdvancedSettings`), ter um nome válido que não comece com `#` e caber no limite. O tipo `Trigger`, os [parâmetros principais](/avatars/animator-parameters/) e os parâmetros controlados por curvas de animação ficam de fora.

Todo parâmetro do controlador que se encaixa nessas regras conta, mesmo que não apareça no menu AAS. Assim, parâmetros que você já deixou de usar ainda podem ocupar espaço. Se Advanced Avatar Settings estiver desativado no avatar, nenhum parâmetro personalizado será sincronizado.

## Limite de bits

Os limites ficam em `AvatarDefinitions`.

```csharp
public const int AAS_MAX_SYNCED_BITS = 3200;
public const int AAS_FLOAT_BIT_USAGE = 32;
public const int AAS_INT_BIT_USAGE = 32;
public const int AAS_BOOL_BYTE_BIT_USAGE = 8;
```

| Tipo de parâmetro | Custo |
| --- | --- |
| `Float` | 32 bits |
| `Int` | 32 bits |
| `Bool` | 8 bits para o primeiro bool de cada grupo de oito, `0` para os sete seguintes |
| `Trigger` | 0 (sempre local) |

O jogo verifica um parâmetro por vez, na ordem em que aparece no controlador. Se um parâmetro fizer o total passar de 3200, ele fica local. Parâmetros mais baratos que vêm depois ainda podem caber, como um bool que aproveita um byte já reservado. O jogo não avisa quando pula um parâmetro, então deixe uma folga.

## Layout de sincronização

Depois de configurar o avatar, o jogo agrupa os parâmetros sincronizados por tipo, primeiro floats, depois ints e por último bools. Ele atribui um índice de sincronização a cada parâmetro, reúne os valores padrão em um pacote de dados e calcula um hash do layout com os nomes e tipos. Com o hash, os clientes receptores podem conferir se montaram o mesmo layout a partir do mesmo avatar.

No cliente de quem usa o avatar, cada escrita em um parâmetro sincronizado atualiza o pacote de dados e marca a entrada como alterada. O cliente envia o pacote completo com o hash do layout ou uma atualização incremental com apenas os índices e valores das entradas alteradas. O receptor só aceita o pacote completo se o hash e o tamanho coincidirem com os dele e aplica as atualizações incrementais entrada por entrada. As cópias remotas nunca enviam alterações de volta.

:::note[Coming in public-nightly]
A partir da build 27128313 (2026-12-03), se um avatar remoto precisar esperar pela primeira pose e pelas configurações de quem o usa, o cliente receptor o mantém inativo e adia sua configuração. Antes ele ativava o avatar e voltava a ocultá-lo. Se receber um pacote de dados completo nesse intervalo, o cliente guarda o pacote e o verifica durante a configuração, antes de o jogo anunciar que o avatar remoto carregou. O pacote só é aplicado se o hash do layout e o tamanho do pacote corresponderem aos esperados. Como o avatar é ativado antes da configuração, `Awake` e `OnEnable` ainda são executados nos componentes e scripts antes que os valores sejam aplicados. O jogo também anuncia que o avatar carregou quando rejeita o pacote.
:::

## Itens do menu AAS e nomes dos parâmetros

Durante a configuração, o jogo lê cada `CVRAdvancedSettingsEntry` e usa o `machineName` para identificar quais parâmetros do Animator o item controla.

| Tipo de item | Parâmetros do Animator |
| --- | --- |
| `MaterialColor` | `<machineName>-r`, `<machineName>-g`, `<machineName>-b` |
| `Joystick3D`, `InputVector3` | `<machineName>-x`, `<machineName>-y`, `<machineName>-z` |
| `Joystick2D`, `InputVector2` | `<machineName>-x`, `<machineName>-y` |
| Todos os outros (`Slider`, `Dropdown`, `Toggle`, ...) | `<machineName>` |

Um seletor de cor chamado `HairColor`, por exemplo, precisa dos parâmetros float `HairColor-r`, `HairColor-g` e `HairColor-b` no controlador. Um único parâmetro chamado `HairColor` não recebe valores desse seletor.

Quando um item do menu referencia um parâmetro pelo nome, o jogo o marca como `IsAAS`. Essa marca permite que ele seja salvo em perfis.

## Perfis

`GetAdditionalSettingsCurrent()` coleta todos os parâmetros com `CanSaveToProfile` verdadeiro.

```csharp
public bool CanSaveToProfile => isValid && !isCore && !IsReadOnly && IsAAS;
```

Só são salvos os parâmetros válidos associados a um item do menu AAS que não sejam principais nem controlados por curvas de animação. Um parâmetro controlado apenas por scripts, drivers ou OSC ainda é sincronizado se couber no limite, mas nunca é salvo no perfil.

Para carregar um perfil, `ApplyAdvancedSettingsFileProfile(values)` chama `SetParameter` para cada valor salvo e avisa o menu com `SendAdvancedAvatarUpdate(name, value, markChange: false)`. `ApplyDefaultAASProfile()` aplica os valores padrão do avatar da mesma forma.

## Como inspecionar um avatar

Se você estiver criando uma ferramenta ou um mod, pode consultar dois valores de somente leitura em `AvatarAnimatorManager`.

| Propriedade | Significado |
| --- | --- |
| `SyncedParameterCount` | Número de parâmetros no layout de sincronização. |
| `AasLayoutHash` | Hash do layout de sincronização. Dois clientes com o mesmo avatar devem informar o mesmo valor. |

Builds anteriores do jogo expunham contadores por tipo (`AASBitUsage`, `AASSyncedFloatCount` e outros) e um único sinalizador de alterações pendentes. Esses valores foram removidos.
