# Scene 1.2: Normal Street

Scene: `Assets/Straat_Normal.unity`. Gebouwd door `Assets/Editor/StraatBuilder.cs` (menu **LifeLine > Bouw Straat**).

## Het idee

Een klein doodlopend straatje waar alles net iets te netjes is. De speler begint voor zijn eigen deur en ziet
een straat zonder einde. Dichterbij blijkt dat einde een muur: de rest van de straat is erop geschilderd.
Er blijft maar één plek over om heen te gaan, en dat is LifeMart, rechts vlak voor de muur.

Het publiek kijkt van achter de muur mee en ziet de houten schoren. Zij weten het dus eerder dan de speler.
Dit bereidt scene 6B voor, waar de hele straat een toneeldecor blijkt te zijn.

## Plattegrond

```
  z = 44  ════════════ MUUR ═════════════   decor, 6 m hoog (botsing 12 m)
          huis 9 │ zebra │┌────────────┐
                 │       ││  LIFEMART  │    16,6 x 27 m: de zaal van 16 x 26 past erin
          huis 9 │ straat│└────────────┘
                 │       │ gras
          huis 9 │       │ huis 9
                ╭┴───────┴╮
        huis 9  │ eiland  │  huis 9         keerlus, straal 8 m
                ╰────┬────╯
  z = -15,5       huis 9                    start van de speler
```

Alle gaten tussen de huizen zitten dicht met schuttingen. Je kunt op straat en in de voortuinen komen, verder nergens.

## Bewoners

| Wie | Wat |
|---|---|
| 6 wandelaars | Lopen eindeloos hetzelfde rondje, precies in de pas. Sta je bij één in de weg, dan staat de hele straat stil. |
| Buur | Staat in een voortuin en draait langzaam met je mee. |
| Kind | Staat met het gezicht naar de muur. |

## Zelf aanpassen

| Ik wil | Doe dit |
|---|---|
| alle huizen veranderen | Open `Assets/LifeLine/Straat/Prefabs/Huis9.prefab` en pas hem aan. De huizen op de muur zijn een foto: die veranderen alleen mee als je opnieuw bouwt. |
| looproute of tempo | Selecteer `Bewoners/Wandelronde`; de route staat als gele lijn in beeld. Boven 1,3 m/s gaan de voeten glijden. |
| een andere winkelscene | `Supermarkt_Plek` > Winkel Ingang > Scene Pad. Leeg = alleen schuifdeuren. |
| kleuren | `Assets/LifeLine/Straat/Materials`, kleuren van het Miro-board. |

**Opnieuw bouwen overschrijft de scene, de materialen en `Huis9.prefab`.** Na handwerk dus niet meer op het menu klikken,
of de aanpassing in `StraatBuilder.cs` zetten.

## Nog te doen

- Voor een build moeten `Straat_Normal` en `Supermarkt_LifeMart` in de Build Settings. In de Editor werkt de winkeldeur zonder.
- De speler is dezelfde desktopspeler als in LifeMart. De VR-rig zit er nog niet in.
- De bal in de rug en het kind dat dichterbij komt (STORY.md, scene 4) zitten nog alleen in de greybox.
- Er is nog geen geluid.
