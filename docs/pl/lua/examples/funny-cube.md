---
title: "Wirujący sześcian"
description: "Skrypt propa obracający sześcian wokół losowej osi i co 10 sekund przenoszący go w losowo wybrane miejsce w pobliżu."
tags: [lua, example]
sourceHash: "c2ffbb3623db"
---

Prop obraca się wokół losowo wybranej osi. Co 10 sekund przeskakuje w losowe miejsce w pobliżu punktu początkowego i zaczyna obracać się wokół nowej osi. Był to pierwszy przypadek testowy zespołu pracującego nad skryptami. Pokazuje schemat działania większości skryptów, w których `Start` służy do przygotowania stanu początkowego, a `Update` do niewielkich zmian transformacji własnego obiektu w każdej klatce.

## Konfiguracja [#setup]

1. Utwórz sześcian i dodaj do niego komponent `CVR Spawnable`, aby sześcian był obiektem głównym propa.
2. Dodaj komponent `CVR Lua ClientBehaviour` do tego samego sześcianu. Pozostaw włączoną opcję „Run only for Prop's Spawner”.
3. Utwórz CVR Lua Script o nazwie `funnycube.lua` z poniższym kodem i przeciągnij go do pola Script Asset.
4. Prześlij sześcian jako propa.

## Kod [#code]

```lua
-- First use case from the scripting team's notes: a cube that spins on a random
-- axis and jumps to a random spot near its start every 10 seconds.
UnityEngine = require("UnityEngine")

local Time = UnityEngine.Time
local UnityRandom = UnityEngine.Random

local SPIN_DEGREES_PER_SECOND = 90
local AXES = {
    UnityEngine.Vector3(1, 0, 0), UnityEngine.Vector3(0, 1, 0), UnityEngine.Vector3(0, 0, 1),
    UnityEngine.Vector3(-1, 0, 0), UnityEngine.Vector3(0, -1, 0), UnityEngine.Vector3(0, 0, -1),
}

local originalPosition = nil
local rotationAxis = nil
local nextChange = 0.0

function Start()
    math.randomseed(math.floor(Time.realtimeSinceStartup))
    -- Reading a position gives a copy, so this keeps the starting point.
    originalPosition = transform.position
    print("Funny Cube started")
end

function Update()
    if Time.realtimeSinceStartup > nextChange then
        rotationAxis = AXES[math.random(1, #AXES)]
        transform.position = originalPosition + UnityRandom.insideUnitSphere
        nextChange = Time.realtimeSinceStartup + 10.0
    end
    -- Scale by deltaTime so the cube spins at the same speed at any frame rate.
    transform.Rotate(rotationAxis * (SPIN_DEGREES_PER_SECOND * Time.deltaTime))
end
```

## Działanie skryptu [#how-it-works]

Komponent znajduje się na obiekcie głównym propa, więc `transform` odnosi się do całego propa. Skrypt ma prawo go przemieszczać, ponieważ należy on do tej samej zawartości. Gdyby komponent znajdował się na obiekcie podrzędnym, przesuwałby się tylko ten obiekt.

`transform.position` jest wartością, której odczyt tworzy kopię, dlatego `originalPosition` zachowuje pozycję początkową mimo przemieszczania się sześcianu. Wektory obsługują operatory `+` i `*`, więc nowa pozycja jest sumą pozycji początkowej i losowego przesunięcia wewnątrz kuli o promieniu 1 m, a obrót na klatkę to iloczyn osi i liczby stopni przypadających na tę klatkę.

Wszystko ma zakres `local` poza funkcjami obsługi zdarzeń, które gra musi móc odnaleźć, i `UnityEngine`. Dzięki temu inne skrypty nie mogą odczytać ani zmienić stanu sześcianu.

Starsze wersje przykładu wywoływały w każdej klatce `ForceUpdate()` na komponencie `CVRSpawnable` propa, aby wymusić synchronizację. W bieżącym buildzie gry wywołanie nie ma żadnego skutku i pozostało jedynie po to, by starsze skrypty nadal się wczytywały. Dlatego zostało pominięte.

## Testowanie [#test-it]

Przywołaj propa. Zaczyna się obracać i przeskakuje co 10 sekund, a konsola Lua w menu głównym pokazuje komunikat `print: Funny Cube started` dla skryptu `funnycube`.

Skrypt działa tylko na kliencie gracza, który przywołał propa, ponieważ opcja „Run only for Prop's Spawner” jest włączona. Mimo to wszyscy widzą ruch sześcianu, gdyż klient tego gracza przemieszcza obiekt główny propa, a synchronizacja pozycji propa przekazuje każdy obrót i przeskok pozostałym graczom. Poproś znajomego o obserwację propa, aby to sprawdzić. W przypadku takiego skryptu pozostaw przełącznik włączony. Po jego wyłączeniu kopia u każdego gracza przemieszcza tego samego synchronizowanego propa na podstawie własnych losowań, a kopie stale nadpisują nawzajem swoje zmiany.
