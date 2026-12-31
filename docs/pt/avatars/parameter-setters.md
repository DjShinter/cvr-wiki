---
title: "Escrita de parâmetros"
description: "Parâmetros do Animator em tempo de execução: alterações via menu Advanced Settings, OSC, gatilhos, fluxos, Lua e WASM e quais são sincronizadas."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "d9a181474632"
---

Os parâmetros do Animator de um avatar podem mudar por meio do menu Advanced Settings, de aplicativos OSC, de componentes do CCK presentes no avatar e de scripts. A visibilidade da alteração para os outros jogadores depende do mecanismo de escrita e do próprio parâmetro. Consulte esta página quando um valor mudar apenas na tela de quem usa o avatar ou quando uma escrita parecer não surtir efeito.

## Mecanismos de escrita de parâmetros [#who-can-change-a-parameter]

| Mecanismo | Configuração necessária | Visível para outros jogadores |
| --- | --- | --- |
| Menu Advanced Settings, no Quick Menu ou no Main Menu | Uma entrada na lista Advanced Settings do [CVR Avatar](/cck/components/cvr-avatar) | Sim |
| Perfis e valores padrão do menu | Nenhuma. O jogador salva os perfis e os valores padrão vêm das entradas configuradas no menu. | Sim |
| OSC `/avatar/parameters/<name>` | Um aplicativo OSC no PC de quem usa o avatar. Consulte [OSC](/avatars/osc/). | Sim |
| [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger) | Uma área de gatilho no avatar onde entram os ponteiros | Sim |
| [CVR Parameter Stream](/cck/components/cvr-parameter-stream), com Output definido como Avatar Animator | Uma entrada de fluxo no avatar. Consulte [Fluxos de parâmetros](/avatars/parameter-streams/). | Sim |
| CVR Parameter Stream, com Output definido como Sub Animator | Uma entrada de fluxo direcionada a outro `Animator` dentro do avatar | Não |
| [CVR Animator Driver](/cck/components/cvr-animator-driver) direcionado ao próprio `Animator` do avatar | Um driver cujos valores dos slots variam com as animações | Sim |
| Comportamento de estado [Animator Driver](/cck/state-behaviours/animator-driver) no controlador do Animator do avatar | Tarefas de entrada e saída de um estado | Sim, quando executado no cliente de quem usa o avatar |
| Lua `SetParameter` | Um script Lua. Consulte a [AvatarAPI](/lua/api/avatar-api#animator-parameters). | Sim no próprio avatar do jogador local, não nos avatares de outros jogadores |
| WASM | Indisponível na build atual com suporte a scripts. Consulte [Scripts WASM](#wasm-scripts). | |

Na tabela, "Sim" significa que o valor é escrito no cliente de quem usa o avatar e chega aos demais jogadores pela sincronização das Advanced Avatar Settings. Isso só ocorre se o parâmetro tiver um slot de sincronização. Para tanto, a caixa de seleção Advanced Settings do CVR Avatar precisa estar marcada, o nome do parâmetro não pode começar com `#`, o parâmetro não pode ser do tipo Trigger e precisa caber no limite de 3200 bits ([Sincronização e perfis do AAS](/avatars/aas-bookkeeping/)). Independentemente do mecanismo de escrita, um parâmetro sem slot só muda na tela de quem usa o avatar.

O Parameter Stream e o Advanced Avatar Settings Trigger são executados apenas na cópia local do avatar de quem o usa. O jogo remove os dois componentes das cópias carregadas pelos outros jogadores. Por isso, uma entrada de fluxo Sub Animator só altera o `Animator` na tela de quem usa o avatar.

O comportamento de estado Animator Driver também é executado nas cópias dos outros jogadores, onde altera apenas a cópia de cada cliente, a menos que a opção Local Only esteja marcada. A tabela de [regras de sincronização](/cck/state-behaviours/animator-driver#sync-rules) abrange todos os tipos de Animator. Da mesma forma, um CVR Animator Driver direcionado ao próprio `Animator` do avatar escreve o parâmetro na cópia de cada jogador que o vê, sempre que a animação nessa cópia altera o valor do slot.

## Regras comuns aos mecanismos de escrita [#rules-every-path-shares]

O menu, os perfis, o OSC, o gatilho, a saída Avatar Animator do fluxo, o comportamento de estado Animator Driver e o Lua passam pelo mesmo mecanismo de escrita de parâmetros do jogo. O CVR Animator Driver direcionado ao próprio `Animator` do avatar também passa por esse mecanismo, mas apenas no cliente de quem usa o avatar. A escrita segue estas regras.

1. O nome precisa corresponder exatamente ao de um parâmetro do `Animator` do avatar, inclusive quanto a maiúsculas e minúsculas. O jogo descarta sem emitir mensagem a escrita de um parâmetro que não esteja declarado no controlador do Animator.
2. Os 25 [parâmetros principais](/avatars/animator-parameters/), como `GestureLeft` e `Grounded`, e os parâmetros controlados por curvas de animação são de somente leitura. O jogo ignora tentativas de escrita nesses parâmetros.
3. O valor é convertido para o tipo declarado do parâmetro. Float recebe o valor sem alteração, Int arredonda para o inteiro mais próximo, Bool assume `true` a partir de `0.5` e Trigger é acionado a partir de `0.5` e redefinido abaixo desse valor.
4. O jogo ignora a escrita de um valor Float, Int ou Bool que repita o último valor que ele próprio escreveu. Consulte [Escritas com valores repetidos](#repeated-values-are-skipped).
5. Apenas uma escrita no cliente de quem usa o avatar pode chegar aos outros jogadores, e somente se o parâmetro tiver um slot de sincronização. Parâmetros Trigger nunca são sincronizados.

Dois componentes deixam de aplicar parte dessas regras. O CVR Animator Driver só faz um slot Bool assumir `true` acima de `0.5`, e um slot Trigger dispara diretamente no `Animator` sempre que o valor do slot muda para um valor acima de `0.5`, sem as verificações descritas acima. A saída Sub Animator do Parameter Stream escreve diretamente no `Animator`. Os valores Int têm a parte fracionária descartada em vez de serem arredondados, Bool assume `true` a partir de `0.5`, e a saída ignora parâmetros Trigger e parâmetros controlados por curvas. Nas cópias dos outros jogadores, o CVR Animator Driver escreve diretamente no `Animator` de cada uma. Os slots Float e Int ignoram apenas os parâmetros controlados por curvas, e os slots Bool e Trigger não têm nenhuma dessas restrições. Nessas cópias, um slot do driver também pode alterar um parâmetro principal como `Grounded` ou um Bool controlado por uma curva.

## Escritas com valores repetidos [#repeated-values-are-skipped]

O jogo guarda o último valor de ponto flutuante, inteiro ou booleano que escreveu em cada parâmetro e ignora uma escrita que repita esse valor, sem consultar o valor atual no `Animator`. Uma escrita ignorada não é enviada aos outros jogadores nem informada por OSC. Os parâmetros Trigger são uma exceção e disparam a cada escrita.

Isso só causa problemas quando outro mecanismo altera o `Animator` sem passar pela escrita de parâmetros do jogo, por exemplo, quando um script Lua chama diretamente os métodos de escrita do `Animator` do Unity. Depois disso, escrever novamente o valor anterior por qualquer mecanismo desta página não produz efeito até que seja escrito um valor diferente. Evite combinar os dois tipos de escrita no mesmo parâmetro. O jogo descarta os valores registrados sempre que recompõe o controlador do Animator, seja ao trocar a animação de assento ou morte em um [slot de substituição](/avatars/override-slots-and-layers/), ao voltar a exibir um avatar remoto oculto ou quando o cliente de quem vê o avatar remoto remove ou restaura seu rig humanoide (Dehumanize Remote Avatars). Antes da versão 2026.4.0, todas as escritas chegavam ao `Animator`.

## Valores exibidos nos menus [#what-the-menus-show]

Os controles de Advanced Settings no Quick Menu e no Main Menu acompanham as alterações feitas pelos próprios menus, pelo OSC, pelo gatilho, pela saída Avatar Animator do fluxo, pelo comportamento de estado Animator Driver e pelo Lua. O CVR Animator Driver altera o parâmetro sem notificar os menus. Por isso, uma entrada de menu cujo parâmetro também recebe valores de um driver pode exibir um valor desatualizado.

Na página de configurações do avatar no Main Menu, a opção Auto Apply Changes fica ao lado do botão Apply Changes (configuração `AvatarSettingsAutoApply`, ativada por padrão). Com a opção desativada, uma alteração feita nessa página só aparece no avatar da prévia até que o jogador pressione Apply Changes. Só então a alteração chega ao avatar em uso e aos outros jogadores.

## Scripts WASM [#wasm-scripts]

Na build atual com suporte a scripts (public-scripting, build 27800895), um script WASM não pode escrever parâmetros de avatares. Em um script de avatar, todos os métodos de escrita do `Animator` (`SetFloat`, `SetInteger`, `SetBool`, `SetTrigger`, `ResetTrigger`) lançam uma exceção, pois o jogo não atribui aos scripts de avatar um contexto de proprietário nem conteúdo próprio. O log do jogo identifica o erro como `WasmAccessDeniedException`, mas o script recebe uma `WasmScripting.WasmRemoteException` com a mensagem do jogo, como `Animator_fn_SetFloat_1 requires Self scope, the target object is ExternalContent.`. Capture a exceção como `Exception` (consulte [Exceções no script](/wasm/errors-and-debugging#exceptions-in-your-script)). Um script de mundo ou prop só pode chamar esses métodos de escrita nos componentes Animator do próprio mundo ou prop, de modo que também não pode acessar nenhum avatar. Use uma entrada de Advanced Settings ou Lua, que também só está disponível na build com suporte a scripts. A leitura funciona em scripts de mundos e props. Consulte [Parâmetros do Animator](/avatars/animator-parameters/#scripting-view).

## Testes [#testing]

Para acompanhar quais escritas chegam ao destino, ative Settings > Implementation > OSC > Enable Verbose Logging. O jogo passa a registrar todos os parâmetros do avatar que envia por OSC. Como só os envia quando uma escrita realmente altera o valor, uma escrita descartada ou ignorada não gera nenhuma linha no log (consulte [OSC](/avatars/osc/)). Para conferir o que os outros jogadores veem, entre na mesma instância com um segundo cliente ou peça ajuda a um amigo (use o avatar enviado ao jogo, pois um avatar de Build & Test não envia valores de parâmetros e aparece como Incompatible para os demais jogadores). A cópia do avatar vista pelo outro cliente reflete exatamente os valores sincronizados, sem as alterações que ficaram restritas ao cliente local.
