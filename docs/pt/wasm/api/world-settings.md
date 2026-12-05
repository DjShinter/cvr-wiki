---
title: Configurações do mundo
description: "CVR.WorldSettings permite que um script de mundo oculte props ou jogadores remotos para o usuário local."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "afa8fe9db9c4"
---

Com `CVR.WorldSettings`, você pode ocultar props ou outros jogadores para o usuário local, por exemplo, durante uma sequência controlada por script. A API tem dois métodos que funcionam, `SetPropVisibility(bool)` e `SetPlayerVisibility(bool)`. Ambos mudam o que o usuário local vê e pode fazer. Os bindings são exclusivos de scripts de mundo. Em scripts de prop ou avatar, as importações têm implementações vazias e as chamadas não têm efeito.

## Assinaturas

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

A implementação vazia também contém `SetPropUsability`, `SetPenVisibility` e `SetPenUsability`, mas esses métodos estão comentados e não têm binding no host. Por isso, você não pode chamá-los.

## Bindings do host

| Importação (módulo `CVR`) | Proprietário | Escopo | Chamada no jogo |
| --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | Any | Any | `SpawnableManager.SetSpawnableVisibility(visible)` |
| `WorldSettings_fn_SetPlayerVisibility_1` | Any | Any | `CVRPlayerManager.Instance.SetRemotePlayerVisibility(visible)` |

Só `BindingManager.BindWorld` registra `WorldSettingsBindings`. Como `BindProp` não faz esse registro, os bindings ficam disponíveis apenas para scripts de mundo. Veja a [Referência da API](index.md#world-linker-versus-prop-linker).

## Visibilidade de props

```csharp
WorldSettings.SetPropVisibility(false);   // hide props, block spawning
WorldSettings.SetPropVisibility(true);    // restore
```

Segundo a documentação da implementação vazia, quando a visibilidade de props está desativada, o usuário local não pode colocar props na cena nem ver os que outras pessoas colocaram. Os props que já estão na cena são desativados e continuam carregados. O download e o instanciamento de props ficam suspensos.

A configuração vale para cada cliente. Como o script de mundo roda em todos eles, uma chamada sem condição aplica a configuração a todas as pessoas na instância, cada uma na própria máquina.

## Visibilidade de jogadores

```csharp
WorldSettings.SetPlayerVisibility(false); // hide remote players and their voice
```

Segundo a documentação da implementação vazia, quando a visibilidade de jogadores está desativada, o usuário local não vê os outros usuários nem consegue se comunicar por voz. Os outros usuários continuam vendo o usuário local. Props e canetas continuam funcionando normalmente.

## Observações

Essas configurações não têm método de consulta nem evento de alteração. Guarde os valores que você definiu em campos do seu script.

Ao descarregar o mundo, `WorldLoader` restaura a visibilidade de ambos, de modo que a configuração não passe para o próximo mundo. Dentro do seu mundo, o valor fica ativo até você alterá-lo. Volte a definir a visibilidade como `true` quando a sequência controlada por script terminar.

## Código de referência

| Tipo | Função |
| --- | --- |
| `CVR.WorldSettings` | API em C# e métodos comentados. |
| `WasmScripting.WorldSettingsBindings` | Binding do host no CCK. |
| `WorldSettingsBindings` | Binding do host no jogo. |

## Veja também

Veja [Funções do host do CVR](cvr-bindings.md) e [Permissões](../permissions.md).
