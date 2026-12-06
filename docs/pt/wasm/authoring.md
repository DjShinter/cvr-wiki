---
title: Criação de um script WASM
description: "Criação de um script WASM do CVR do zero, do arquivo C# e da subclasse de WasmBehaviour à configuração dos eventos e ao registro no descritor do projeto."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "8276eecc362d"
---

Um script WASM é uma classe C# que herda de `WasmBehaviour`. Em um projeto do Unity com o pacote CCK Wasm, crie o script em `Assets > Create > CVR Wasm Behavior (C#)` e adicione um `CCKWasmProjectDescriptor` à raiz do avatar, do prop ou do mundo. Em seguida, adicione o componente a qualquer GameObject filho ou inclua o script na lista `includedScripts` do descritor. O CCK identifica automaticamente os métodos com nomes que correspondem a valores dos enums `UnityEvents` ou `GameEvents`, e o ambiente de execução chama esses métodos quando os eventos são disparados.

## Pré-requisitos [#prerequisites]

Use a versão do Unity compatível com o CCK do CVR e importe o pacote `CVR.CCK.Wasm` para o projeto. A primeira build exige conexão com a internet, pois o pipeline baixa o SDK da prévia do .NET 10, o WASI SDK 25 e o módulo WASM do CCK 0.0.86 para `ChilloutVR/CVRBuildTools/`, uma subpasta do diretório local de dados de aplicativos (`%LOCALAPPDATA%` no Windows).

## Criação do comportamento WASM [#create-a-behaviour]

No Unity, selecione Assets > Create > CVR Wasm Behavior (C#). O editor cria o arquivo a partir deste modelo.

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

A classe precisa herdar de `WasmBehaviour`, seja diretamente, seja por meio de outra classe. Para que possa ser instanciada em GameObjects, a classe precisa ser concreta, pois `WasmBuildProcessor` ignora os tipos abstratos na lista do descritor.

Mantenha a palavra-chave `partial` na subclasse de `WasmBehaviour` e em toda classe personalizada marcada com `[WasmSerialized]`, pois o pipeline de build gera a outra parte de cada classe para integrá-la ao serializador. Sem `partial`, uma classe `WasmBehaviour` ainda compila, mas os dados deixam de ser serializados corretamente, o que dificulta perceber o erro.

O pipeline do CCK aceita namespaces com escopo de arquivo e arquivos com um único tipo de nível superior. Ele compila apenas os arquivos que coleta, sem incluir todo o `asmdef` do Unity.

## Associação de métodos a eventos [#hook-events]

O processador de build identifica os manipuladores de eventos pelo nome do método. Para que um método público ou privado seja chamado automaticamente, atribua a ele o nome de um valor de um dos dois enums.

### Eventos mais comuns do Unity [#unity-events-subset]

A seleção a seguir reúne os eventos do Unity mais usados. A lista completa está na página [Eventos](./events.md).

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

### Eventos do jogo [#game-events]

```csharp
void OnPlayerJoined(Player p) { }
void OnPlayerLeft(Player p)   { }
void OnPropSpawned(Prop p)    { }
void OnInstanceOwnerChange(Player newOwner) { }
void OnWorldPermissionsChanged() { }
```

Como `OnInstanceOwnerChange` só dispara quando o proprietário muda e `Networking.GetInstanceOwner()` não retorna um jogador real na build atual, o script não consegue identificar o proprietário por nenhum dos dois. Para atribuir a um jogador autoridade sobre o estado compartilhado, use o padrão do menor ID de rede descrito em [Rede](networking.md#authority-patterns).

### Eventos do Unity indisponíveis [#disallowed-unity-events]

`WasmBehaviour` fornece implementações vazias para `OnServerInitialized`, `OnConnectedToServer`, `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus(bool)` e `OnApplicationPause(bool)`, por isso esses métodos nunca são executados, mesmo que o script os defina. As implementações vazias ficam no bloco `#if !CVR_SCRIPTING_ENVIRONMENT` de `WasmScripting.WasmBehaviour`.

## Serialização do estado [#serialize-state]

Por padrão, os campos públicos são serializados, mas os atributos de `WasmScripting` permitem alterar esse comportamento em cada campo.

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

Na ausência de um atributo, os tipos primitivos do C# (`int`, `bool`, `string`, `float`, entre outros), as referências a `UnityEngine.Object`, os arrays, `IList<T>` e `IDictionary<K,V>` são serializados por padrão, conforme `WasmScripting.allow`. As regras completas estão em [Serialização](serialization.md).

## Descritor na raiz do conteúdo [#attach-to-a-content-root]

O GameObject raiz do avatar, do prop ou do mundo precisa ter um `CCKWasmProjectDescriptor`. Para adicionar o componente, selecione no Inspector `Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor`. Os campos a seguir são de `WasmScripting.CCKWasmProjectDescriptor`.

| Campo | Para que serve |
| --- | --- |
| `enableDebugging` | Compila com a configuração `Debug`, que é mais lenta e inclui símbolos. O valor também é alternado automaticamente em Play Mode. |
| `enableReflection` | Omite `<IlcDisableReflection>true</IlcDisableReflection>` do csproj gerado. Habilita a reflexão em tempo de execução e aumenta bastante o tamanho do `.wasm`. |
| `includedScripts[]` | Scripts C# compilados no módulo mesmo que nenhum componente da hierarquia os use. Cada entrada tem `isActive` e uma referência a `MonoScript`. |
| `projectDefines[]` | Símbolos personalizados do pré-processador (`isActive` e `define`). Os nomes são ajustados automaticamente para formar identificadores válidos. |
| `externalProjectPath` | Caminho para o seu próprio `.csproj`. Se você preencher o campo, o processo executa `dotnet publish` diretamente nesse arquivo, pula a geração do csproj e usa a saída como módulo. |

O pipeline de build encontra scripts de duas formas. Em geral, basta adicionar a subclasse de `WasmBehaviour` a qualquer GameObject na hierarquia da raiz, pois o processador de build percorre essa hierarquia. Para tipos auxiliares ou callbacks que o script chama dinamicamente e que nunca são usados como componentes, adicione o `MonoScript` a `includedScripts`.

## Símbolos de compilação [#compile-defines]

Conforme o tipo de conteúdo da build, o csproj gerado define exatamente um dos símbolos `CVR_SCRIPTING_CONTEXT_AVATAR`, `CVR_SCRIPTING_CONTEXT_PROP` ou `CVR_SCRIPTING_CONTEXT_WORLD`, além dos símbolos personalizados de `projectDefines`.

O símbolo de contexto ganhou importância no CCK 4.0.2 Preview.3, a partir do qual os módulos de mundos usam o linker de mundos e os de props e avatares, o linker de props. Esse segundo linker não oferece criação de objetos, configurações globais de renderização e física, `Input`, computação na GPU, `World`, `WorldSettings`, `WorldPermissions` nem `FileStorage`. As chamadas a essas APIs compilam em scripts de props ou avatares, mas não têm efeito em tempo de execução, por isso coloque o código exclusivo de mundos dentro de `#if CVR_SCRIPTING_CONTEXT_WORLD`. A seção sobre [o linker](permissions.md#layer-1-the-linker) da página Permissões explica essa divisão.

O ambiente de scripts também define `CVR_SCRIPTING_ENVIRONMENT`, que `WasmScripting.WasmBehaviour` usa no início do arquivo. O símbolo permite separar as ferramentas do editor do Unity do código compilado para WASM. Para excluir da compilação WASM os tipos exclusivos do editor, por exemplo, coloque-os dentro de `#if !CVR_SCRIPTING_ENVIRONMENT`.

## Chamadas de métodos e eventos [#invoke-and-call]

Dentro do script, as chamadas de métodos seguem as regras do C#. Para as chamadas do sistema `UnityEvent` do Unity ao comportamento, como `Button.onClick`, o processador de build reescreve as chamadas persistentes para que passem por `TriggerScriptEvent(...)`. Os detalhes estão em [Redirecionamento de eventos do Unity](unity-events-rewiring.md).

## Limitações atuais [#current-limitations]

O gerador de código de serialização exige que toda subclasse de `WasmBehaviour` e toda classe personalizada marcada com `[WasmSerialized]` sejam declaradas como `partial`.

Por uma limitação do CCK, o módulo WASM não inclui os scripts de prefabs que estão fora da cena principal. Coloque os objetos necessários na cena principal, mantenha-os inativos até o momento de usá-los e instancie as cópias a partir deles. Percorrer a hierarquia de um prefab fora da cena também causa erros de permissão, pois o resolvedor de escopo classifica o conteúdo do prefab como `CVRScriptScopeContext.None`, um escopo que todas as verificações de acesso rejeitam.

No cliente atual, os scripts de avatar falham nas verificações de acesso porque a raiz do avatar recebe o contexto de proprietário `None`. Com esse contexto, todo binding que chama `CheckAccess` lança uma exceção. A seção sobre [o contexto do script](permissions.md#layer-2-the-script-context) da página Permissões explica o motivo.

O WASM não oferece suporte a campos do tipo `ScriptableObject`. Para armazenar dados compartilhados, use campos serializados de um componente `WasmBehaviour`.

`[DefaultExecutionOrder]` não altera a ordem de execução dos scripts em relação aos sistemas internos do Unity ou do CVR. Também não dependa da ordem entre comportamentos na mesma máquina virtual. Para executar uma ação depois das demais, use `PostUpdate`, `PostLateUpdate` ou `PostFixedUpdate` (veja [Ordem de execução em Eventos](events.md#execution-order)).

Como o `Animator` não pode animar campos de um `WasmBehaviour`, controle esse estado com chamadas de métodos no script.

`StartCoroutine` e os padrões assíncronos usam a única thread do WASM, sem devolver o controle ao Unity entre as esperas. Para tarefas periódicas, use `Update` ou `FixedUpdate`.

## Verificações antes da build [#before-you-build]

Verifique se a raiz tem um `CCKWasmProjectDescriptor` e se todos os tipos referenciados por `MonoScript` herdam de `WasmBehaviour` e são declarados como `partial`. O script deve evitar APIs indisponíveis, como `Application`, `System.IO` e `System.Net`, e, no caso de props ou avatares, as APIs exclusivas de mundos (consulte [APIs não expostas](api/not-exposed.md)). Verifique também se o script não depende dos eventos do Unity indicados acima como indisponíveis.

Para que o estado seja preservado até a execução, use campos que sigam as regras padrão de serialização ou que tenham `[WasmSerialized]`. Todo GameObject a instanciar em tempo de execução já precisa estar na cena principal, onde pode ficar desativado. O `WasmBehaviour` não pode ter campos do tipo `ScriptableObject`.

## Código de referência [#source]

| Fonte | Conteúdo |
| --- | --- |
| `WasmScripting.WasmBehaviour` | Classe base `MonoBehaviour` da qual os scripts WASM herdam. Também contém as implementações vazias de `OnGUI` / `OnApplicationQuit` / `OnApplicationFocus` / `OnApplicationPause` / `OnServerInitialized` / `OnConnectedToServer`. |
| Namespace `WasmScripting` (Assembly-CSharp.dll) | `ExternallyVisibleAttribute`, `SerializationAttributes` (`WasmSerialized`, `NonWasmSerialized`), `WasmRuntimeInitializeOnLoadMethod`. |
| `WasmScripting.CCKWasmProjectDescriptor` | Campos do descritor (`enableDebugging`, `enableReflection`, `includedScripts`, `projectDefines`, `externalProjectPath`). |
| `Assets/CVR.CCK.Wasm/CCK/Editor/Templates/WasmBehaviorTemplate.cs.template` | Modelo usado por `Assets > Create > CVR Wasm Behavior (C#)`. |

## Tópicos relacionados [#related]

A página [Eventos](events.md) reúne o catálogo completo de eventos com as respectivas assinaturas. A página [Permissões](permissions.md) explica por que uma chamada pode lançar `WasmAccessDeniedException`, e [Pipeline de build](build-pipeline.md) descreve o que acontece ao acionar a build pelo botão do CCK.
