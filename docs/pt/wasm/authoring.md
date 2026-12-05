---
title: Criação de um script WASM
description: "Crie um script WASM do CVR do zero: escreva o arquivo C#, herde de WasmBehaviour, conecte os eventos e registre o script no descritor do projeto."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "8276eecc362d"
---

Um script WASM é uma classe C# que herda de `WasmBehaviour`. Crie o script em um projeto do Unity com o pacote CCK Wasm (`Assets > Create > CVR Wasm Behavior (C#)`), adicione um `CCKWasmProjectDescriptor` à raiz do avatar, prop ou mundo e depois coloque o componente em qualquer objeto filho ou adicione o script à lista `includedScripts` do descritor. O CCK detecta automaticamente os métodos que têm o mesmo nome que um valor dos enums `UnityEvents` ou `GameEvents` e eles são chamados em tempo de execução.

## Pré-requisitos

Use a versão do Unity compatível com o CCK do CVR e importe o pacote `CVR.CCK.Wasm` para o projeto. Você também precisa de conexão com a internet na primeira build, pois o processo baixa o SDK de prévia do .NET 10, o WASI SDK 25 e o módulo CCK WASM 0.0.86 para `ChilloutVR/CVRBuildTools/`, dentro da sua pasta local de dados de aplicativos (`%LOCALAPPDATA%` no Windows).

## Crie um comportamento

No Unity, use Assets > Create > CVR Wasm Behavior (C#). O arquivo novo vem com este modelo.

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

A classe precisa herdar de `WasmBehaviour`, diretamente ou por meio de outra classe. Para usar instâncias dela em GameObjects, declare uma classe concreta. `WasmBuildProcessor` ignora os tipos abstratos na lista do descritor.

Mantenha a palavra-chave `partial`. Tanto a subclasse de `WasmBehaviour` quanto qualquer classe personalizada que você marcar com `[WasmSerialized]` precisam ser parciais. O processo de build gera a outra parte da classe para integrá-la ao serializador. Uma classe `WasmBehaviour` sem `partial` ainda compila, mas os dados não são serializados corretamente, então é fácil deixar esse erro passar.

Você pode usar um namespace com escopo de arquivo e um único tipo de nível superior por arquivo. O processo do CCK compila apenas os caminhos que coleta, sem incluir todo o `asmdef` do Unity.

## Conecte os eventos

O processador de build identifica os eventos pelo nome do método. Dê a um método público ou privado o nome de um valor de um dos dois enums para que ele seja chamado automaticamente.

### Alguns eventos do Unity

Estes são os mais comuns. A página [Eventos](./events.md) tem a lista completa.

```csharp
void Awake()            { }
void Start()            { }
void Update()           { }
void LateUpdate()       { }
void FixedUpdate()      { }
void OnEnable()         { }
void OnDisable()        { }
void OnDestroy()        { }
void OnTriggerEnter(Collider other) { }
void OnCollisionEnter(Collision hit) { }
```

### Eventos do jogo

```csharp
void OnPlayerJoined(Player p) { }
void OnPlayerLeft(Player p)   { }
void OnPropSpawned(Prop p)    { }
void OnInstanceOwnerChange(Player newOwner) { }
void OnWorldPermissionsChanged() { }
```

`OnInstanceOwnerChange` só dispara quando o proprietário muda, e `Networking.GetInstanceOwner()` não retorna um jogador real na build atual do jogo. Assim, o script não consegue consultar quem é o proprietário usando essas chamadas. Para dar a um jogador autoridade sobre o estado compartilhado, use o padrão do menor ID de rede descrito em [Rede](networking.md#authority-patterns).

### Eventos do Unity indisponíveis

`WasmBehaviour` tem implementações vazias para `OnServerInitialized`, `OnConnectedToServer`, `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus(bool)` e `OnApplicationPause(bool)`. Esses eventos nunca são executados, mesmo que você os defina. As implementações vazias ficam no bloco `#if !CVR_SCRIPTING_ENVIRONMENT` de `WasmScripting.WasmBehaviour`.

## Serialize o estado

Os campos públicos são serializados por padrão. Os atributos de `WasmScripting` permitem mudar esse comportamento campo por campo.

```csharp
using WasmScripting;

public partial class Score : WasmBehaviour
{
    public int points;                 // serialized

    [NonWasmSerialized]
    public float uiJiggleTimer;        // NOT serialized (transient UI state)

    [WasmSerialized]
    private int hiddenCombo;           // private, BUT serialized

    [WasmSerialized]
    private CustomBag savedBag;        // custom class must also carry [WasmSerialized]
}
```

Sem um atributo, os tipos primitivos do C# (`int`, `bool`, `string`, `float`, ...), as referências a `UnityEngine.Object`, os arrays, `IList<T>` e `IDictionary<K,V>` são serializados por padrão, conforme `WasmScripting.allow`. Veja todas as regras em [Serialização](serialization.md).

## Adicione o descritor à raiz do conteúdo

O GameObject raiz do avatar, prop ou mundo precisa ter um `CCKWasmProjectDescriptor`. No Inspector, use `Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor`. A tabela mostra os campos de `WasmScripting.CCKWasmProjectDescriptor`.

| Campo | Para que serve |
| --- | --- |
| `enableDebugging` | Compila com a configuração `Debug`, que é mais lenta e inclui símbolos. O valor também é alternado automaticamente em Play Mode. |
| `enableReflection` | Omite `<IlcDisableReflection>true</IlcDisableReflection>` do csproj gerado. Habilita a reflexão em tempo de execução e aumenta bastante o tamanho do `.wasm`. |
| `includedScripts[]` | Scripts C# compilados no módulo mesmo que nenhum componente da hierarquia os use. Cada entrada tem `isActive` e uma referência a `MonoScript`. |
| `projectDefines[]` | Símbolos personalizados do pré-processador (`isActive` e `define`). Os nomes são ajustados automaticamente para formar identificadores válidos. |
| `externalProjectPath` | Caminho para o seu próprio `.csproj`. Se você preencher o campo, o processo executa `dotnet publish` diretamente nesse arquivo, pula a geração do csproj e usa a saída como módulo. |

O processo de build encontra o script de duas formas. Normalmente, você adiciona sua subclasse de `WasmBehaviour` a qualquer GameObject na hierarquia da raiz, e o processador de build percorre essa hierarquia. Você também pode adicionar o `MonoScript` a `includedScripts`. Use essa opção para tipos auxiliares ou callbacks que você chama dinamicamente e que nunca adiciona como componentes.

## Símbolos de compilação

O csproj gerado define exatamente um entre `CVR_SCRIPTING_CONTEXT_AVATAR`, `CVR_SCRIPTING_CONTEXT_PROP` e `CVR_SCRIPTING_CONTEXT_WORLD`, conforme o tipo de conteúdo da build. Também inclui os símbolos personalizados de `projectDefines`.

O símbolo de contexto ganhou importância a partir do CCK 4.0.2 Preview.3. Desde essa versão, módulos de mundo usam o linker de mundos. Módulos de prop e avatar usam o linker de props, que não oferece criação de objetos, configurações globais de renderização e física, `Input`, computação na GPU, `World`, `WorldSettings`, `WorldPermissions` ou `FileStorage`. As chamadas a essas APIs em um prop ou avatar compilam, mas não têm efeito em tempo de execução. Proteja o código exclusivo de mundos com `#if CVR_SCRIPTING_CONTEXT_WORLD`. A [seção sobre o linker em Permissões](permissions.md#layer-1-the-linker) explica essa divisão.

O ambiente de scripts também define `CVR_SCRIPTING_ENVIRONMENT` (`WasmScripting.WasmBehaviour` usa o símbolo no início do arquivo). Com ele, você pode separar as ferramentas do editor do Unity do código compilado para WASM, por exemplo, colocando os tipos exclusivos do editor dentro de `#if !CVR_SCRIPTING_ENVIRONMENT`.

## Chamadas de métodos e eventos

Dentro do seu script, faça chamadas de método comuns do C#. O processador de build cuida das chamadas do sistema `UnityEvent` do Unity para o seu comportamento, como `Button.onClick`. Ele reescreve as chamadas persistentes para que passem por `TriggerScriptEvent(...)`. Veja como isso funciona em [Redirecionamento de eventos do Unity](unity-events-rewiring.md).

## Limitações atuais

Toda subclasse de `WasmBehaviour` e toda classe personalizada com `[WasmSerialized]` precisam ser `partial`, pois o gerador de serialização depende disso.

O CCK não compila no módulo WASM os scripts de prefabs que estão fora da cena principal. Coloque os objetos de que você precisa na cena principal, deixe-os inativos até precisar deles e instancie-os a partir daí. Percorrer prefabs fora de uma cena também gera erros de permissão. O resolvedor de escopo classifica o conteúdo do prefab como `CVRScriptScopeContext.None`, e toda verificação de acesso rejeita esse escopo.

Os scripts de avatar falham nas verificações de acesso no cliente atual. A raiz de um avatar recebe o contexto de proprietário `None`. Assim, qualquer binding que chame `CheckAccess` lança uma exceção para avatares. A [seção sobre o contexto do script em Permissões](permissions.md#layer-2-the-script-context) explica esse comportamento.

Campos `ScriptableObject` não são compatíveis. Guarde os dados compartilhados em campos serializados de um componente `WasmBehaviour`.

`[DefaultExecutionOrder]` não altera a ordem dos seus scripts em relação aos sistemas internos do Unity ou do CVR. Também não conte com uma ordem entre comportamentos dentro da mesma máquina virtual. Se você precisar rodar algo depois de todo o resto, use `PostUpdate`, `PostLateUpdate` ou `PostFixedUpdate` (veja [Ordem de execução em Eventos](events.md#execution-order)).

Um `Animator` não consegue animar campos de um `WasmBehaviour`. Para controlar esse estado, chame métodos por script.

`StartCoroutine` e os padrões assíncronos rodam na única thread do WASM e não devolvem o controle ao Unity entre operações aguardadas. Faça tarefas periódicas em `Update` ou `FixedUpdate`.

## Antes de gerar a build

Confira se a raiz tem um `CCKWasmProjectDescriptor` e se todo tipo referenciado por um `MonoScript` herda de `WasmBehaviour` e é `partial`. Evite APIs indisponíveis como `Application`, `System.IO` e `System.Net`, bem como APIs exclusivas de mundos em props ou avatares (consulte [APIs não expostas](api/not-exposed.md)). Confira também se o script não depende dos eventos indisponíveis do Unity listados acima.

Guarde o estado que precisa chegar ao jogo em campos que sigam as regras padrão de serialização ou tenham `[WasmSerialized]`. Todo GameObject que você for instanciar em tempo de execução já precisa estar na cena principal, mesmo que esteja desativado. Mantenha o `WasmBehaviour` livre de campos `ScriptableObject`.

## Código de referência

| Fonte | Conteúdo |
| --- | --- |
| `WasmScripting.WasmBehaviour` | Classe base `MonoBehaviour` da qual os scripts WASM herdam. Também contém as implementações vazias de `OnGUI` / `OnApplicationQuit` / `OnApplicationFocus` / `OnApplicationPause` / `OnServerInitialized` / `OnConnectedToServer`. |
| Namespace `WasmScripting` (Assembly-CSharp.dll) | `ExternallyVisibleAttribute`, `SerializationAttributes` (`WasmSerialized`, `NonWasmSerialized`), `WasmRuntimeInitializeOnLoadMethod`. |
| `WasmScripting.CCKWasmProjectDescriptor` | Campos do descritor (`enableDebugging`, `enableReflection`, `includedScripts`, `projectDefines`, `externalProjectPath`). |
| `Assets/CVR.CCK.Wasm/CCK/Editor/Templates/WasmBehaviorTemplate.cs.template` | Modelo usado por `Assets > Create > CVR Wasm Behavior (C#)`. |

## Veja também

[Eventos](events.md) reúne todos os eventos e suas assinaturas, [Permissões](permissions.md) explica por que uma chamada pode lançar `WasmAccessDeniedException` e [Processo de build](build-pipeline.md) descreve o que acontece quando você clica no botão de build do CCK.
