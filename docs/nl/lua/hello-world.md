---
title: "Eerste Lua-script"
description: "De basisbegrippen van Lua aan de hand van een prop die met een eerste ChilloutVR-script \"Hello, world!\" afdrukt, van het schrijven en uploaden tot het bekijken van de uitvoer in het spel."
tags: [lua, tutorial]
sourceHash: "2d783b45639c"
---

In dit eerste voorbeeld drukt een kubus bij het spawnen "Hello, world!" af. Voeg de component `CVR Lua ClientBehaviour` toe aan de kubus en koppel een nieuw CVR Lua Script dat `print("Hello, world!")` aanroept in `Start()`. Upload de kubus als prop en bekijk het bericht in het spel. Bij de stappen komen de benodigde Lua-begrippen aan bod.

## Configuratie van de kubus [#set-up-the-cube]

1. Maak in de Unity-editor een kubus via *GameObject* > *3D Object* > *Cube*.
2. Selecteer de kubus, klik op *Add Component* en voeg *CVR Spawnable* toe. Daarmee wordt de kubus een prop.
3. Klik opnieuw op *Add Component*, zoek op `Lua` en selecteer *CVR Lua ClientBehaviour* (onder *ChilloutVR*). Deze component bevat het script en voert het uit.

De component heeft twee rubrieken. Onder Lua Script staan de schakelaar "Run only for Prop's Spawner", die standaard aanstaat zodat alleen de speler die de prop heeft gespawnd het script uitvoert, het veld Script Asset en een voorbeeldweergave van de scripttekst. Onder Bound Objects kunnen andere objecten worden opgegeven die het script nodig heeft. Voor dit script zijn die overbodig.

## Aanmaak van het script [#create-the-script]

1. Maak eventueel een aparte map voor scripts, bijvoorbeeld `Lua/Hello World`, om het project overzichtelijk te houden.
2. Klik met de rechtermuisknop op de map en kies *Create* > *CVR Lua Script*.
3. Geef het bestand de naam `helloworld.lua` en sleep het naar het veld Script Asset van de component.
4. Open de projectmap (de map boven `Assets`) in VSCode en open vervolgens `helloworld.lua`. Raadpleeg [Projectconfiguratie voor Lua](/lua/getting-started/) als VSCode nog moet worden ingesteld.

## Inhoud van het sjabloon [#what-the-template-contains]

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

Het sjabloon bevat al twee elementen van Lua, namelijk functies en commentaar.

Een *functie* begint met het sleutelwoord `function` en een naam (zonder spaties en zonder cijfer aan het begin). Na de naam volgen tussen haakjes nul of meer *argumenten*, daarna de uit te voeren *instructies* en tot slot `end`. Functies kunnen verschillende typen argumenten aannemen, zoals *getallen*, *tekenreeksen* (tekst) en *tabellen* (lijsten of structuren met sleutel-waardeparen), en kunnen een waarde *teruggeven*.

Twee koppeltekens (`--`) markeren het begin van *commentaar*. De interpreter negeert commentaar. Het is alleen bedoeld voor wie de code leest.

`Start` en `Update` zijn *gebeurtenissen*, functies met speciale namen die het spel automatisch aanroept. Net als bij een `MonoBehaviour` in Unity begint het script te draaien zodra het spel het bijbehorende avatar-, prop- of wereldobject laadt, en blijft het bestaan totdat dat object wordt vernietigd. Het spel roept bij het starten van het script één keer `Start()` aan en vervolgens elk frame `Update()`, zolang de component ingeschakeld is. [Gebeurtenissen](/lua/api/events/) bevat alle functies die het spel kan aanroepen.

## Tekstuitvoer [#print-the-message]

Voeg een aanroep van `print` toe binnen `Start()` en verwijder de lege functie `Update()`, want die is voor dit script overbodig.

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end
```

`print` is een ingebouwde functie. In ChilloutVR schrijft die het bericht naar het logbestand van het script, dat in het spel te bekijken is.

Als het enige argument een tekenreeks is die letterlijk in de code staat, mogen de haakjes in Lua weg. `print "Hello, world!"` is dus dezelfde aanroep. Zulke verkorte schrijfwijzen heten *syntax sugar*.

Argumenten zijn *positioneel*. Lua koppelt de eerste doorgegeven waarde aan de eerste parameter van de functie, de tweede aan de tweede, enzovoort.

Sla het bestand op en ga terug naar Unity. De nieuwe regel verschijnt in de voorbeeldweergave van het script bij de component. Daaraan is te zien dat Unity de wijziging heeft verwerkt.

## Upload en test [#upload-and-test]

1. Controleer of het spel op de Steam-branch public-scripting of public-nightly draait. De standaardbranch voert geen scripts uit.
2. Upload de kubus met de CCK als prop.
3. Spawn de prop in het spel.
4. Open het hoofdmenu en bekijk de Lua-console. Die toont actieve scripts op naam van hun scriptasset. Selecteer `helloworld`. Het logbestand bevat `print: Hello, world!`.

Dezelfde regel staat in het bestand `Player.log` van het spel, na een voorvoegsel `[Lua]` met het pad en de naam van de kubus.

```text
[Lua] /<path of the object>:Client Lua[<object name>]: print: Hello, world!
```

[Logbestanden van het spel](/logs/) beschrijft waar `Player.log` staat.

Omdat "Run only for Prop's Spawner" aanstaat, voert alleen de client van de speler die de kubus heeft gespawnd het script uit. Een vriend die de kubus ziet, voert het script niet uit en krijgt geen bericht in het eigen logbestand. Zet de schakelaar uit om elke speler van wie het contentfilter scripts op deze prop toestaat een eigen kopie te laten uitvoeren en een eigen bericht te laten afdrukken. Standaard geldt dat alleen voor vrienden van de speler die de prop heeft gespawnd, omdat het filter Scripts voor props scripts op props van spelers die geen vrienden zijn blokkeert.

## Waarom verschijnt er geen bericht? [#if-nothing-shows-up]

Controleer of het veld Script Asset van de component is ingevuld, de voorbeeldweergave de code bevat en het spel op een scriptingbranch draait. Zoek daarna in de Lua-console naar een melding die begint met `Syntax Error:` (in `Player.log` volgt dezelfde tekst op het voorvoegsel `[Lua] ...:`). Deze melding betekent dat het script niet kon worden geïnterpreteerd en geen enkele instructie is uitgevoerd. Een melding die begint met `Script Runtime Exception (Deferred):` betekent dat het script wel kon worden geïnterpreteerd, maar dat bij een gebeurtenis zoals `Start` een fout optrad, bijvoorbeeld door een verkeerd gespelde functie aan te roepen, zoals `prnt`. De melding vermeldt het pad van het script en de regel waarop de fout optrad. Het script blijft gestopt totdat de prop opnieuw wordt gespawnd. Scripts op eigen props komen door het contentfilter, tenzij het filter Scripts voor props is ingesteld om scripts van iedereen te blokkeren.
