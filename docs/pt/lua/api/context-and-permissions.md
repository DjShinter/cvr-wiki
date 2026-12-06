---
title: "Contexto e permissões"
description: "Modelo de permissões em quatro eixos (ambiente × objeto × proprietário × escopo) que BaseScriptedWrapper aplica a cada leitura ou escrita de propriedade e a cada chamada de método."
tags: [lua, permissions, security]
source: "ABI.Scripting.CVRSTL.Common.BaseScriptedWrapper (Assembly-CSharp.dll)"
sourceHash: "b6ec2b0481d4"
---

Antes de acessar o objeto que expõe, cada método gerado para um wrapper Lua chama `CheckIfCanAccess{Property,Method,Constructor}`. Em cada um dos quatro eixos, a verificação aplica um AND bit a bit entre a máscara exigida pela chamada e o valor correspondente no `CVRLuaContext` atual. O eixo de ambiente identifica se a máquina virtual é executada no cliente ou no servidor, enquanto o de objeto indica se o script está associado a um avatar, a um prop, a um mundo ou à lista de permissões de eventos. O eixo de proprietário verifica se o jogador local usa o avatar ou colocou o prop na cena, e o de escopo indica se o objeto exposto pertence ao conteúdo do próprio script, a conteúdo externo ou a um elemento interno do jogo. Se a operação resultar em zero em qualquer eixo, o wrapper lança `ScriptRuntimeException`, cuja mensagem identifica o eixo que bloqueou o acesso.

## Eixos da verificação de acesso [#the-four-axes]

Cada um dos quatro eixos é representado por um enum com `[Flags]`, o que permite aceitar vários valores na mesma verificação.

### Ambiente de execução da máquina virtual [#environment-where-is-the-vm-running]

```csharp
[Flags]
public enum CVRLuaEnvironmentContext {
    NONE   = 0,
    CLIENT = 1,
    SERVER = 2,
    ANY    = 3,
}
```

Um enum separado reúne os sinalizadores que determinam em quais ambientes o script *pode* se inscrever para receber eventos, independentemente do ambiente em que está sendo executado naquele momento.

```csharp
[Flags]
public enum CVRLuaEnvironmentFlags {
    NONE      = 0,
    ON_CLIENT = 1,
    ON_SERVER = 2,
}
```

Na build atual do jogo, toda `CVRLuaContextPolicy` usa `allowOnClient: true, allowOnServer: false`, por isso os scripts são executados apenas no cliente. O valor de servidor nesse eixo permite acrescentar, no futuro, lógica Lua exclusiva do servidor sem redistribuir os wrappers.

### Tipo de conteúdo do script [#object-what-kind-of-content-hosts-the-script]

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

`LuaScriptFactory.ForLuaBehaviour` define o contexto de objeto uma única vez, ao examinar a raiz do conteúdo durante a criação de `CVRLuaContext`.

| Conteúdo raiz | `objContext` |
| --- | --- |
| `CVRAvatar` | `AVATAR` |
| `CVRSpawnable` | `PROP` |
| Cena do mundo | `WORLD` |

O jogo só ativa `EVENT_WHITELIST` durante chamadas que passam pelo fluxo reservado aos eventos. Os métodos comuns dos wrappers usam a máscara `ALL_BUT_EVENTS`, que deixa esse valor de fora.

### Controle do conteúdo pelo jogador local [#owner-does-the-local-user-control-the-content]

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

### Escopo do objeto acessado [#scope-what-object-is-the-call-touching]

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

Quando o host passa um objeto para Lua, associa o escopo ao wrapper. Os wrappers Lua implementam a interface `IScriptedWrapper`, que inclui `ScopeContext`.

| Escopo | Significado |
| --- | --- |
| `SELF` | O `GameObject` ou `Component` exposto pelo wrapper é descendente do transform raiz do script. É o caso mais comum. `gameObject`, `transform`, tudo que você acessa por `BoundObjects` e tudo que o wrapper cria para o script começam com o escopo `SELF`. |
| `EXTERNAL_CONTENT` | A referência exposta vem de fora da hierarquia do script. Pode ser o `Avatar` de um jogador remoto, outro prop que você encontrou por `SpawnableAPI.AllSpawnables` ou um transform externo retornado por uma API auxiliar de mundo. |
| `INTERNAL` | Reservado a wrappers internos do jogo que o script deve deixar intactos. |
| `NONE` | O objeto faz parte de um recurso de prefab e fica fora da cena. Só scripts de mundo podem vincular prefabs. |
| `NOT_AVAILABLE` | Valor especial para wrappers de APIs do tipo singleton (`PlayerAPI`, `InstancesAPI` e outras) em que escopo não se aplica. Quando o wrapper tem o valor `NOT_AVAILABLE`, a verificação de escopo é *ignorada*, como mostra o código abaixo. |

## Verificação de acesso com `CheckIfCanAccess` [#the-checkifcanaccess-gate]

Cada wrapper gerado chama um dos três métodos auxiliares da classe base para verificar o acesso.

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

Os outros dois métodos, `CheckIfCanAccessProperty` e `CheckIfCanAccessConstructor`, fazem a mesma verificação. A única diferença é o sinalizador `isSet`, que o método para propriedades recebe para indicar na mensagem de erro se a operação foi `get` ou `set`.

Quando `ScopeContext` vale `NOT_AVAILABLE`, o wrapper ignora a verificação de escopo, o que permite chamar APIs do tipo singleton, como `PlayerAPI` e `InstancesAPI`, em qualquer escopo.

## Contexto e política [#context--policy]

`CVRLuaContext` armazena o estado de cada máquina virtual.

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

Para obter `Policy`, o jogo seleciona `CVRLuaContextPolicy.AVATAR`, `...PROP` ou `...WORLD`, conforme o tipo de conteúdo.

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

Na build atual, as três políticas são idênticas e permitem a execução apenas no cliente. `CVRLuaContextTypeExtensions` associa o valor do enum à política correspondente.

```csharp
public static CVRLuaContextPolicy toPolicy(this CVRLuaObjectContext ctxType) => ctxType switch {
    CVRLuaObjectContext.AVATAR => CVRLuaContextPolicy.AVATAR,
    CVRLuaObjectContext.PROP   => CVRLuaContextPolicy.PROP,
    CVRLuaObjectContext.WORLD  => CVRLuaContextPolicy.WORLD,
    _ => throw new ArgumentException("Invalid CVRLuaObjectContext in toPolicy()."),
};
```

A seleção da política falharia em um contexto `EVENT_WHITELIST`, pois a política só está definida para os três tipos de conteúdo.

## Exemplos de acesso [#worked-examples]

Os exemplos a seguir mostram como o wrapper de `Camera` do jogo (`_LUAINSTANCE_ScriptedCamera`) verifica o acesso.

### Leitura da propriedade `Camera.allowHDR` (get) [#read-a-property-cameraallowhdr-get]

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

A leitura é permitida em qualquer máquina virtual, para qualquer tipo de conteúdo e qualquer proprietário, exceto durante um callback da lista de permissões de eventos. Como o escopo padrão é `ANY`, o script pode ler `allowHDR` até de uma câmera de conteúdo externo encontrada na hierarquia da cena.

### Escrita na propriedade `Camera.allowHDR` (set) [#write-a-property-cameraallowhdr-set]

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

A verificação mantém os valores dos três primeiros eixos e passa a exigir `SELF` para o escopo. Assim, o script pode ler o sinalizador de HDR de qualquer câmera e só pode *alterá-lo* em uma câmera que esteja na raiz do próprio conteúdo ou abaixo dela.

O padrão de permitir a leitura em qualquer escopo e limitar a escrita a `SELF` se repete em todo o módulo `UnityEngine`.

### Leitura da referência a RenderTexture em `Camera.activeTexture` [#read-a-rendertexture-handle-cameraactivetexture]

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

O escopo também restringe a leitura de algumas propriedades. Como `activeTexture` devolve uma referência à textura em uso, o wrapper só permite a leitura no escopo `SELF`. O novo `_LUAINSTANCE_ScriptedRenderTexture` herda o escopo de `Context`.

## Restrições do script em cada contexto [#how-a-script-is-narrowed-in-each-context]

| Onde está o script | `objContext` | `ownerContext` típico | Observações |
| --- | --- | --- | --- |
| Seu avatar em uso | `AVATAR` | `LOCAL` | `IsWornByMe == true`. `PlayerAPI.LocalPlayer` representa você. Os wrappers de visemas e de AAS restringem a escrita a `SELF`. |
| Avatar de um jogador remoto | `AVATAR` | `OTHER` | `IsWornByMe == false`. Chamadas que alteram o estado do seu próprio jogador pela API (`SetFlight` e semelhantes) falham na verificação de proprietário. |
| Um prop que você colocou na cena | `PROP` | `LOCAL` | `IsSpawnedByMe == true`. Você pode alterar os transforms e os materiais do próprio prop (escopo `SELF`). O prop de outro jogador fica fora desse escopo. |
| Um prop que outra pessoa colocou na cena | `PROP` | `OTHER` | Você pode ler o estado do prop. Se tentar alterá-lo por script, a verificação de proprietário bloqueia a escrita. |
| A raiz de um mundo | `WORLD` | `LOCAL` | É sempre `LOCAL` para o jogador local e oferece o acesso mais amplo dos cinco casos. |

O host preenche `CVRLuaContext` com esses valores ao criar a máquina virtual e os mantém durante toda a execução. Quando o jogador troca de avatar, a máquina virtual é reiniciada por completo.

## Erros de acesso [#failure-mode]

Quando o wrapper C# lança a exceção `ScriptRuntimeException` do MoonSharp, o script Lua a recebe como erro em tempo de execução. Como o CVR não disponibiliza as funções de tratamento de erros (`pcall`, `xpcall`, `error`), os scripts não conseguem capturar essa exceção. Verifique o contexto antes da chamada com `IsWornByMe`, `IsSpawnedByMe` ou `RunningIn*`. O jogo registra o erro no log junto com a pilha de chamadas do script.

As mensagens a seguir mostram como o erro identifica o eixo em que a verificação falhou.

```text
Access to property allowHDR (set) denied in a AVATAR object context.
Access to method SetPosition denied in a OTHER owner context.
Access to property activeTexture (get) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) UnityEngine.Texture2D denied in a SERVER environment context.
```

Como o wrapper chama `Debug.Log(Context)` imediatamente antes de lançar a exceção, o log do jogo também registra os valores de todos os eixos do contexto.

## Padrões de acesso [#rules-of-thumb]

Os padrões a seguir abrangem cerca de 95% da API exposta pelos bindings, e cada wrapper pode aplicar restrições adicionais.

| Tipo de chamada | Ambiente × objeto × proprietário × escopo típicos |
| --- | --- |
| Leitura de uma propriedade de um valor do Unity (por exemplo, `transform.position`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)` permite ler qualquer objeto da cena. |
| Escrita em uma propriedade de um valor do Unity (por exemplo, `transform.position =`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)` permite alterar apenas o seu próprio conteúdo. |
| Método de instância que altera estado (`AudioSource:Play`, `Rigidbody:AddForce`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. |
| Funções auxiliares estáticas (`UnityEngine.Mathf.Sin`, `UnityEngine.Physics.Raycast`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`. A chamada não tem um `this` cujo escopo precise ser verificado. |
| Construtores exclusivos de mundos (por exemplo, `UnityEngine.NewMesh()`) | `(ANY, WORLD, ANY, SELF)` permite a chamada apenas em scripts de mundo. |
| APIs do tipo singleton (`PlayerAPI`, `InstancesAPI`, `AvatarAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) | O escopo é `NOT_AVAILABLE`, então a verificação de escopo é ignorada por completo. A maioria dos membros exige `CLIENT`. |

A sandbox do WASM segue o mesmo princípio de leitura ampla e escrita restrita. O script pode consultar toda a cena, seja para lançar um raio no mundo a partir de um avatar, consultar a posição de um jogador remoto ou enumerar os objetos que podem ser colocados na cena. A escrita em conteúdo externo é bloqueada.

Quando uma chamada ao wrapper resultar em `ScriptRuntimeException`, identifique o eixo na mensagem e consulte a entrada correspondente na tabela.

| Eixo na mensagem | Significado e correção |
| --- | --- |
| `environment context` | A política atual bloqueia a chamada em `CLIENT` ou `SERVER`. Esse erro só será relevante se o jogo passar a oferecer execução no servidor. |
| `object context` | A API é exclusiva de mundos, avatares ou props. Mova a lógica para um script no tipo de conteúdo exigido. |
| `owner context` | Você não é o proprietário do conteúdo. Verifique quem controla o conteúdo antes de fazer a chamada, com `if IsWornByMe then ...` ou `if IsSpawnedByMe then ...`. |
| `scope context` | Você tentou acessar algo fora da hierarquia do seu conteúdo. Use uma referência dentro dessa hierarquia, por meio de `BoundObjects`, de um transform filho ou do editor do CCK, ou use uma API de somente leitura. |

## Código-fonte [#source]

No código do jogo, `CVRLuaContext`, `CVRLuaContextPolicy` e `CVRLuaContextTypeExtensions` definem o modelo com os enums `CVRLuaEnvironmentContext`, `CVRLuaEnvironmentFlags`, `CVRLuaObjectContext`, `CVRLuaOwnerContext` e `CVRLuaScopeContext`. A classe `BaseScriptedWrapper` executa as verificações nos métodos `CheckIfCanAccessConstructor`, `CheckIfCanAccessMethod` e `CheckIfCanAccessProperty`.

## Tópicos relacionados [#related]

O [Catálogo de bindings](./bindings) organiza por módulo todos os tipos que os wrappers expõem, e a página [Segurança](../security) reúne orientações gerais para criadores. A página [Permissões](/wasm/permissions) descreve a versão do modelo que o ambiente de execução do WASM aplica, com três eixos e sem o eixo de ambiente.
