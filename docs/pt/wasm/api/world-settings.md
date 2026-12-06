---
title: Configurações do mundo
description: "Com CVR.WorldSettings, scripts de mundo podem ocultar props ou jogadores remotos para o usuário local."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "afa8fe9db9c4"
---

`CVR.WorldSettings` permite que um script de mundo oculte props ou outros jogadores para o usuário local, por exemplo, durante uma sequência controlada por script. Os dois métodos disponíveis, `SetPropVisibility(bool)` e `SetPlayerVisibility(bool)`, alteram tanto o que o usuário local vê quanto o que pode fazer. Como os bindings são exclusivos de mundos, as importações correspondem a implementações vazias em scripts de prop ou avatar e as chamadas não têm efeito.

## Assinaturas [#shape]

```csharp
namespace CVR
{
    public static class WorldSettings
    {
        public static void SetPropVisibility(bool visible);
        public static void SetPlayerVisibility(bool visible);
    }
}
```

A implementação vazia contém ainda `SetPropUsability`, `SetPenVisibility` e `SetPenUsability`. Como os métodos estão comentados e não têm bindings no host, nenhum deles pode ser chamado.

## Bindings do host [#host-bindings]

| Importação (módulo `CVR`) | Proprietário | Escopo | Chamada no jogo |
| --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | Any | Any | `SpawnableManager.SetSpawnableVisibility(visible)` |
| `WorldSettings_fn_SetPlayerVisibility_1` | Any | Any | `CVRPlayerManager.Instance.SetRemotePlayerVisibility(visible)` |

Como `BindingManager.BindWorld` registra `WorldSettingsBindings` e `BindProp` deixa esses bindings de fora, apenas scripts de mundo têm acesso a eles. A [Referência da API](index.md#world-linker-versus-prop-linker) detalha a diferença entre os dois linkers.

## Visibilidade de props [#prop-visibility]

```csharp
WorldSettings.SetPropVisibility(false);   // hide props, block spawning
WorldSettings.SetPropVisibility(true);    // restore
```

Segundo a documentação da implementação vazia, enquanto a visibilidade de props estiver desativada, o usuário local não pode colocar props na cena nem ver os que outros jogadores colocaram. Os props que já estão na cena continuam carregados, mas ficam desativados, e tanto o download quanto a instanciação de props ficam suspensos.

A configuração só afeta o cliente que a aplica. Como o script de mundo é executado em todos os clientes, uma chamada incondicional aplica a configuração a todos os jogadores da instância, cada um na própria máquina.

## Visibilidade de jogadores [#player-visibility]

```csharp
WorldSettings.SetPlayerVisibility(false); // hide remote players and their voice
```

Segundo a documentação da implementação vazia, enquanto a visibilidade de jogadores estiver desativada, o usuário local deixa de ver os demais jogadores e não pode se comunicar por voz. Os demais ainda conseguem vê-lo, e a configuração não afeta props nem canetas.

## Observações [#notes]

Como nenhuma das configurações oferece método de consulta ou evento de alteração, registre em campos do script os valores definidos.

Quando o mundo é descarregado, `WorldLoader` restaura a visibilidade de props e jogadores, o que impede que as configurações passem para o próximo mundo. Dentro do mundo atual, cada configuração persiste até que o script a altere. Ao terminar a sequência controlada por script, restaure a visibilidade com `true`.

## Código de referência [#source]

| Tipo | Função |
| --- | --- |
| `CVR.WorldSettings` | API em C# e métodos comentados. |
| `WasmScripting.WorldSettingsBindings` | Binding do host no CCK. |
| `WorldSettingsBindings` | Binding do host no jogo. |

## Tópicos relacionados [#related]

O registro das funções é descrito em [Funções do host do CVR](cvr-bindings.md), e as regras de acesso, em [Permissões](../permissions.md).
