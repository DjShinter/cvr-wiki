---
title: "Contexto e permissões"
description: "BaseScriptedWrapper verifica quatro eixos de acesso (ambiente × objeto × proprietário × escopo) a cada leitura ou escrita de propriedade e a cada chamada de método."
tags: [lua, permissions, security]
source: "ABI.Scripting.CVRSTL.Common.BaseScriptedWrapper (Assembly-CSharp.dll)"
sourceHash: "b6ec2b0481d4"
---

Antes de acessar o objeto que expõe, cada método gerado para um wrapper Lua chama `CheckIfCanAccess{Property,Method,Constructor}`. A verificação aplica um AND bit a bit entre a máscara de bits exigida pela chamada e o valor atual de `CVRLuaContext` em quatro eixos. O ambiente indica se a máquina virtual roda no cliente ou no servidor. O objeto indica se o script está em um avatar, em um prop, em um mundo ou na lista de permissões de eventos. O proprietário indica se o usuário local usa o avatar ou colocou o prop na cena. O escopo indica se o objeto exposto pertence ao próprio conteúdo do script, a conteúdo externo ou a algo interno ao jogo. Se a operação em qualquer eixo resultar em zero, o wrapper lança `ScriptRuntimeException` e indica na mensagem qual eixo bloqueou o acesso.

## Os quatro eixos

Os quatro eixos são enums com `[Flags]`, então uma única verificação pode aceitar vários valores ao mesmo tempo.

### Ambiente da máquina virtual

```csharp
[Flags]
public enum CVRLuaEnvironmentContext {
    NONE   = 0,
    CLIENT = 1,
    SERVER = 2,
    ANY    = 3,
}
```

Há também um enum de sinalizadores de ambiente. Ele determina em quais ambientes o script *pode* se inscrever para receber eventos, independentemente de onde esteja rodando naquele momento.

```csharp
[Flags]
public enum CVRLuaEnvironmentFlags {
    NONE      = 0,
    ON_CLIENT = 1,
    ON_SERVER = 2,
}
```

Na build atual do jogo, toda `CVRLuaContextPolicy` usa `allowOnClient: true, allowOnServer: false`, então os scripts só rodam no cliente. O valor de servidor permite acrescentar lógica Lua exclusiva do servidor no futuro sem precisar distribuir os wrappers de novo.

### Tipo de conteúdo que contém o script

```csharp
[Flags]
public enum CVRLuaObjectContext {
    NONE             = 0,
    AVATAR           = 1,
    PROP             = 2,
    WORLD            = 4,
    EVENT_WHITELIST  = 8,
    ALL_BUT_EVENTS   = 7,
    ANY              = 0xF,
}
```

O contexto de objeto é definido uma única vez, quando `LuaScriptFactory.ForLuaBehaviour` examina o conteúdo raiz ao criar o `CVRLuaContext`.

| Conteúdo raiz | `objContext` |
| --- | --- |
| `CVRAvatar` | `AVATAR` |
| `CVRSpawnable` | `PROP` |
| Cena do mundo | `WORLD` |

O jogo só ativa `EVENT_WHITELIST` durante uma chamada reservada a eventos. Os métodos comuns dos wrappers usam a máscara `ALL_BUT_EVENTS`, que exclui esse valor.

### Controle do conteúdo pelo usuário local

```csharp
[Flags]
public enum CVRLuaOwnerContext {
    NONE  = 0,
    LOCAL = 1,
    OTHER = 2,
    ANY   = 3,
}
```

| Conteúdo | Valor do proprietário |
| --- | --- |
| Avatar | `LOCAL` apenas se o jogador local usa o avatar. Corresponde à variável global `IsWornByMe`. |
| Prop | `LOCAL` apenas se o jogador local colocou o prop na cena. Corresponde a `IsSpawnedByMe`. |
| Mundo | Na prática, é sempre `LOCAL`, pois só o jogador local controla os scripts de mundo. |

### Escopo do objeto acessado pela chamada

```csharp
[Flags]
public enum CVRLuaScopeContext {
    NONE                  = 0,
    SELF                  = 1,
    EXTERNAL_CONTENT      = 2,
    INTERNAL              = 4,
    NOT_AVAILABLE         = 8,
    ANY_EXCEPT_INTERNAL   = 0xB,
    ANY                   = 0xF,
}
```

O ambiente de execução atribui um escopo ao wrapper quando passa um objeto para Lua. Os wrappers Lua implementam `IScriptedWrapper`, que contém um `ScopeContext`.

| Escopo | Significado |
| --- | --- |
| `SELF` | O `GameObject` ou `Component` exposto pelo wrapper é descendente do transform raiz do script. É o caso mais comum. `gameObject`, `transform`, tudo que você acessa por `BoundObjects` e tudo que o wrapper cria para o script começam com o escopo `SELF`. |
| `EXTERNAL_CONTENT` | A referência exposta vem de fora da hierarquia do script. Pode ser o `Avatar` de um jogador remoto, outro prop que você encontrou por `SpawnableAPI.AllSpawnables` ou um transform externo retornado por uma API auxiliar de mundo. |
| `INTERNAL` | Reservado a wrappers internos do jogo que o script deve deixar intactos. |
| `NONE` | O objeto faz parte de um recurso de prefab e fica fora da cena. Só scripts de mundo podem vincular prefabs. |
| `NOT_AVAILABLE` | Valor especial para wrappers de APIs do tipo singleton (`PlayerAPI`, `InstancesAPI` e outras) em que escopo não se aplica. Quando o wrapper tem o valor `NOT_AVAILABLE`, a verificação de escopo é *ignorada*, como mostra o código abaixo. |

## Verificação de acesso com `CheckIfCanAccess`

Cada wrapper gerado chama uma das três funções auxiliares da classe base.

```csharp
protected void CheckIfCanAccessMethod(
    string methodName,
    bool isStatic,
    CVRLuaEnvironmentContext envContextMask,
    CVRLuaObjectContext      objectContextMask,
    CVRLuaOwnerContext       ownerContextMask,
    CVRLuaScopeContext       scopeContextMask = CVRLuaScopeContext.ANY)
{
    if ((envContextMask    & Context.envContext)   == 0) throw new ScriptRuntimeException(...);
    if ((objectContextMask & Context.objContext)   == 0) throw new ScriptRuntimeException(...);
    if ((ownerContextMask  & Context.ownerContext) == 0) throw new ScriptRuntimeException(...);
    if (this is IScriptedWrapper { ScopeContext: not CVRLuaScopeContext.NOT_AVAILABLE } w
        && (scopeContextMask & w.ScopeContext) == 0)
    {
        throw new ScriptRuntimeException(...);
    }
}
```

Os outros dois métodos, `CheckIfCanAccessProperty` e `CheckIfCanAccessConstructor`, funcionam da mesma forma. A versão para propriedades também recebe o sinalizador `isSet` para que a mensagem de erro indique se a operação foi `get` ou `set`.

A verificação de escopo é ignorada quando `ScopeContext` vale `NOT_AVAILABLE`. Por isso, você pode chamar APIs do tipo singleton, como `PlayerAPI` e `InstancesAPI`, independentemente do escopo.

## Contexto e política

O estado de cada máquina virtual fica em `CVRLuaContext`.

```csharp
public class CVRLuaContext {
    public CVRBaseLuaBehaviour behaviour;
    public CVRLuaEnvironmentContext envContext;     // CLIENT | SERVER
    public CVRLuaObjectContext      objContext;     // AVATAR | PROP | WORLD | EVENT_WHITELIST
    public CVRLuaOwnerContext       ownerContext;   // LOCAL | OTHER
    public CVRLuaEnvironmentFlags   environmentFlags;

    public CVRLuaContextPolicy Policy => objContext.toPolicy();
    public bool AllowedOnServer, AllowedOnClient;
    public bool RunningOnServer, RunningOnClient;
    public bool RunningInAvatar, RunningInProp, RunningInWorld;
    public bool IsWornByMe;     public string WearerUserId;
    public bool IsSpawnedByMe;  public string SpawnerUserId;
}
```

O valor de `Policy` vem de `CVRLuaContextPolicy.AVATAR`, `...PROP` ou `...WORLD`.

```csharp
public class CVRLuaContextPolicy {
    public static readonly CVRLuaContextPolicy AVATAR =
        new(allowOnClient: true, allowOnServer: false, CVRLuaEnvironmentFlags.ON_CLIENT);
    public static readonly CVRLuaContextPolicy PROP   =
        new(allowOnClient: true, allowOnServer: false, CVRLuaEnvironmentFlags.ON_CLIENT);
    public static readonly CVRLuaContextPolicy WORLD  =
        new(allowOnClient: true, allowOnServer: false, CVRLuaEnvironmentFlags.ON_CLIENT);

    public readonly bool allowOnClient, allowOnServer;
    public readonly CVRLuaEnvironmentFlags defaultEnvFlags;
}
```

Na build atual, as três políticas são iguais e só permitem execução no cliente. A associação entre o enum e a política fica em `CVRLuaContextTypeExtensions`.

```csharp
public static CVRLuaContextPolicy toPolicy(this CVRLuaObjectContext ctxType) => ctxType switch {
    CVRLuaObjectContext.AVATAR => CVRLuaContextPolicy.AVATAR,
    CVRLuaObjectContext.PROP   => CVRLuaContextPolicy.PROP,
    CVRLuaObjectContext.WORLD  => CVRLuaContextPolicy.WORLD,
    _ => throw new ArgumentException("Invalid CVRLuaObjectContext in toPolicy()."),
};
```

Um contexto `EVENT_WHITELIST` cairia no caso de erro do switch, pois a política só se aplica aos três tipos de conteúdo.

## Exemplos de acesso

Todos os exemplos a seguir vêm do wrapper de `Camera` do jogo (`_LUAINSTANCE_ScriptedCamera`).

### Leitura da propriedade `Camera.allowHDR` (get)

```csharp
public bool allowHDR {
    get {
        CheckIfCanAccessProperty("allowHDR",
            isStatic: false, isSet: false,
            CVRLuaEnvironmentContext.ANY,
            CVRLuaObjectContext.ALL_BUT_EVENTS,
            CVRLuaOwnerContext.ANY);
        return _wrapped.allowHDR;
    }
}
```

Essa verificação aceita qualquer máquina virtual, qualquer tipo de conteúdo (exceto durante um callback da lista de permissões de eventos) e qualquer proprietário. O escopo padrão é `ANY`, então você pode ler `allowHDR` até de uma câmera de conteúdo externo que encontrou na hierarquia da cena.

### Escrita na propriedade `Camera.allowHDR` (set)

```csharp
set {
    CheckIfCanAccessProperty("allowHDR",
        isStatic: false, isSet: true,
        CVRLuaEnvironmentContext.ANY,
        CVRLuaObjectContext.ALL_BUT_EVENTS,
        CVRLuaOwnerContext.ANY,
        CVRLuaScopeContext.SELF);   // tightened
    _wrapped.allowHDR = value;
}
```

Os três primeiros eixos têm os mesmos valores, e o escopo passa a exigir `SELF`. Você pode ler o sinalizador de HDR de qualquer câmera. Para *alterá-lo*, a câmera precisa estar na hierarquia do seu próprio conteúdo.

Esse padrão de leitura em qualquer escopo e escrita apenas em `SELF` aparece em todo o módulo `UnityEngine`.

### Leitura de uma referência RenderTexture em `Camera.activeTexture`

```csharp
public _LUAINSTANCE_ScriptedRenderTexture activeTexture {
    get {
        CheckIfCanAccessProperty("activeTexture",
            isStatic: false, isSet: false,
            CVRLuaEnvironmentContext.ANY,
            CVRLuaObjectContext.ALL_BUT_EVENTS,
            CVRLuaOwnerContext.ANY,
            CVRLuaScopeContext.SELF);
    return new _LUAINSTANCE_ScriptedRenderTexture(base.Context, _wrapped.activeTexture);
    }
}
```

Algumas leituras de propriedades também exigem uma verificação de escopo. A leitura de `activeTexture` devolve uma referência à textura em uso, então o wrapper só permite o acesso com escopo `SELF`. O novo `_LUAINSTANCE_ScriptedRenderTexture` herda o escopo de `Context`.

## Restrições do script em cada contexto

| Onde está o script | `objContext` | `ownerContext` típico | Observações |
| --- | --- | --- | --- |
| Seu avatar em uso | `AVATAR` | `LOCAL` | `IsWornByMe == true`. `PlayerAPI.LocalPlayer` representa você. Os wrappers de visemas e de AAS restringem a escrita a `SELF`. |
| Avatar de um jogador remoto | `AVATAR` | `OTHER` | `IsWornByMe == false`. Chamadas que alteram o estado do seu próprio jogador pela API (`SetFlight` e semelhantes) falham na verificação de proprietário. |
| Um prop que você colocou na cena | `PROP` | `LOCAL` | `IsSpawnedByMe == true`. Você pode alterar os transforms e os materiais do próprio prop (escopo `SELF`). O prop de outro jogador fica fora desse escopo. |
| Um prop que outra pessoa colocou na cena | `PROP` | `OTHER` | Você pode ler o estado do prop. Se tentar alterá-lo por script, a verificação de proprietário bloqueia a escrita. |
| A raiz de um mundo | `WORLD` | `LOCAL` | É sempre `LOCAL` para o jogador local e oferece o acesso mais amplo dos cinco casos. |

O ambiente de execução preenche `CVRLuaContext` com esses valores ao criar a máquina virtual e os mantém até o fim da execução. Trocar de avatar reinicia a máquina virtual por completo.

## Erros de acesso

`ScriptRuntimeException` é uma exceção do MoonSharp que o wrapper C# lança e que chega ao Lua como erro em tempo de execução. Os scripts do CVR não recebem as funções de tratamento de erros (`pcall`, `xpcall`, `error`), então você não pode capturar a exceção. Antes da chamada, verifique o contexto com `IsWornByMe`, `IsSpawnedByMe` ou `RunningIn*`. O log registra o erro junto com a pilha de chamadas do script.

Veja alguns exemplos de mensagens que indicam o eixo em que a verificação falhou.

```text
Access to property allowHDR (set) denied in a AVATAR object context.
Access to method SetPosition denied in a OTHER owner context.
Access to property activeTexture (get) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) UnityEngine.Texture2D denied in a SERVER environment context.
```

Imediatamente antes de lançar a exceção, o wrapper chama `Debug.Log(Context)`. Assim, os valores de todos os eixos também aparecem no log do jogador.

## Regras gerais

Esses padrões cobrem cerca de 95% da interface exposta pelos bindings. Alguns wrappers podem aplicar restrições adicionais.

| Tipo de chamada | Ambiente × objeto × proprietário × escopo típicos |
| --- | --- |
| Leitura de uma propriedade de um valor do Unity (por exemplo, `transform.position`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)` permite ler qualquer objeto da cena. |
| Escrita em uma propriedade de um valor do Unity (por exemplo, `transform.position =`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)` permite alterar apenas o seu próprio conteúdo. |
| Método de instância que altera estado (`AudioSource:Play`, `Rigidbody:AddForce`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. |
| Funções auxiliares estáticas (`UnityEngine.Mathf.Sin`, `UnityEngine.Physics.Raycast`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`. A chamada não tem um `this` cujo escopo precise ser verificado. |
| Construtores exclusivos de mundos (por exemplo, `UnityEngine.NewMesh()`) | `(ANY, WORLD, ANY, SELF)` permite a chamada apenas em scripts de mundo. |
| APIs do tipo singleton (`PlayerAPI`, `InstancesAPI`, `AvatarAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) | O escopo é `NOT_AVAILABLE`, então a verificação de escopo é ignorada por completo. A maioria dos membros exige `CLIENT`. |

O princípio é o mesmo do ambiente isolado do WASM. Você pode consultar a cena livremente, por exemplo, lançar um raio no mundo a partir de um avatar, consultar a posição de um jogador remoto ou listar os objetos que podem ser colocados na cena. Você só pode alterar o seu próprio conteúdo.

Quando uma chamada ao wrapper falhar com `ScriptRuntimeException`, veja qual eixo aparece na mensagem e consulte a tabela.

| Eixo na mensagem | Significado e correção |
| --- | --- |
| `environment context` | A política atual bloqueia a chamada em `CLIENT` ou `SERVER`. Esse erro só será relevante se o jogo passar a oferecer execução no servidor. |
| `object context` | A API é exclusiva de mundos, avatares ou props. Mova a lógica para um script no tipo de conteúdo exigido. |
| `owner context` | Você não é o proprietário do conteúdo. Verifique quem controla o conteúdo antes de fazer a chamada, com `if IsWornByMe then ...` ou `if IsSpawnedByMe then ...`. |
| `scope context` | Você tentou acessar algo fora da hierarquia do seu conteúdo. Use uma referência dentro dessa hierarquia, por meio de `BoundObjects`, de um transform filho ou do editor do CCK, ou use uma API de somente leitura. |

## Código-fonte

O modelo é definido por `CVRLuaContext`, `CVRLuaContextPolicy` e `CVRLuaContextTypeExtensions` e pelos enums `CVRLuaEnvironmentContext`, `CVRLuaEnvironmentFlags`, `CVRLuaObjectContext`, `CVRLuaOwnerContext` e `CVRLuaScopeContext` do jogo. As verificações ficam em `BaseScriptedWrapper` (`CheckIfCanAccessConstructor`, `CheckIfCanAccessMethod`, `CheckIfCanAccessProperty`).

## Páginas relacionadas

O [Catálogo de bindings](./bindings) lista por módulo todos os tipos expostos pelos wrappers. A página [Segurança](../security) traz orientações gerais para criadores. O ambiente de execução do WASM usa uma versão desse modelo com três eixos, sem a distinção de ambientes, descrita na página [Permissões](/wasm/permissions) do WASM.
