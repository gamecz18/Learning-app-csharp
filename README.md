# Learning App (C# / Avalonia)

Desktopová aplikace pro učení pomocí otázek – přepis původní Python/tkinter verze do C# a Avalonia UI,
rozšířený o opakování s rozestupy (spaced repetition), kartičky, zkoušku nanečisto a statistiky.

Součástí jsou dvě hotové sady otázek ke zkoušce **Provoz počítačových sítí** (UTB FAI):

- `questions/provoz-pocitacovych-siti/` – 269 otázek vytvořených podle kapitol přednáškových skript,
- `questions/leak/` – 338 otázek přepsaných z testu (PPS-Test-1_7.pdf) včetně 30 obrázků; poznámka u každé
  otázky uvádí její číslo a stranu v původním testu.

## Spuštění

Potřebuješ [.NET SDK 9](https://dotnet.microsoft.com/download) nebo novější.

```bash
dotnet run --project LearningApp
```

Sestavení samostatného `.exe` (Windows):

```bash
dotnet publish LearningApp -c Release -r win-x64 --self-contained false -o publish
```

Aplikace hledá složku `questions` vedle spustitelného souboru nebo v nadřazených složkách (takže funguje i při spuštění
z repozitáře). Složku lze změnit v menu tlačítkem **Změnit složku…**.

## Režimy učení

| Režim | K čemu slouží |
|---|---|
| **Opakovat, co je dnes na řadě** | Spaced repetition (Leitner, 5 boxů). Správně zodpovězená otázka se vrátí za 1 → 3 → 7 → 14 → 30 dní, špatně zodpovězená hned další den. Nejrychlejší cesta, jak se naučit celou sadu. |
| **Procvičit slabé otázky** | Jen otázky, které jsi naposledy měl/a špatně nebo je máš častěji špatně než dobře. |
| **Kartičky** | Otázka → odhalit odpověď → „věděl/a jsem“ / „nevěděl/a jsem“ (klávesy 2 / 1). Vhodné na rychlé opakování definic a čísel. |
| **Procvičování** | Klasický kvíz s okamžitou zpětnou vazbou a poznámkou ke každé otázce. Všechny / jen ABCD / jen otevřené. |
| **Zkouška nanečisto** | Náhodný výběr N otázek, časový limit, žádná nápověda – vyhodnocení až na konci, pak přehled chyb a možnost chyby zopakovat. |
| **Prohlížet otázky** | Fulltextové hledání ve všech otázkách, odpovědích a poznámkách; filtr „jen slabé“. |
| **Statistiky** | Úspěšnost podle témat, kolik otázek je „naučeno“, nejtěžší otázky. |

Další vlastnosti:

- míchání pořadí otázek i odpovědí A–D (pozice správné odpovědi se pokaždé mění),
- otevřené odpovědi se porovnávají bez ohledu na velikost písmen, diakritiku a interpunkci; toleruje se překlep
  u delších slov, ale ne u čísel (993 ≠ 995), a lze zadat více přijatelných odpovědí,
- ovládání klávesnicí: `A–D` / `1–4` odpověď, `Enter` zkontrolovat / další, `←` `→` navigace, `Esc` ukončit,
- navigace zpět v kvízu, opravení odpovědi u otevřené otázky („Přijmout jako správné“),
- výběr témat (souborů) se pamatuje; statistiky se ukládají do `%LOCALAPPDATA%\LearningApp\`.

## Formát otázek

Soubory `*.single.txt` (jedna otázka) nebo `*.multi.txt` (více otázek oddělených řádkem `---`), kódování UTF-8.
Mohou být v podsložkách – název podsložky se zobrazí jako skupina, název souboru jako téma.

ABCD otázka (možností může být 2–8, správná je jen jedna):

```
Otázka: Na jakém portu běží šifrovaný IMAP4?
A) 110
B) 143
C) 993
D) 995
Odpověď: C
Poznámka: IMAP4 nešifrovaný 143, šifrovaný 993. (slide 91)
```

Otázka s více správnými odpověďmi – správná písmena se oddělí čárkou. V aplikaci se u ní zobrazí
zaškrtávací políčka a uznají se jen tehdy, když sedí celá sada:

```
Otázka: Statický NAT 1:1 můžeme popsat takto:
A) privátní adresy nemohou být přístupné z vnější sítě
B) nešetří veřejné adresy
C) čísla portů se nemění
D) privátní adresy mohou být přístupné z vnější sítě
Odpověď: B, C, D
```

K otázce lze přidat obrázek řádkem `Obrázek:` s cestou relativní k souboru s otázkami:

```
Otázka: Jaké směrování je uvedeno na obrázku (slovo):
Obrázek: obrazky/q086.png
Odpověď: přímé
```

Otevřená otázka (více přijatelných odpovědí oddělených `|`):

```
Otázka: Jak se jmenuje démon serverové části BINDu?
Odpověď: named
---
Otázka: Kdo spravuje doménu cz?
Odpověď: CZ.NIC | CZNIC | CZ NIC
Poznámka: Zájmové sdružení právnických osob – poskytovatelů Internetu.
```

Delší text otázky nebo poznámky může pokračovat na dalších řádcích.

## Struktura projektu

```
LearningApp/
  Models/        Question, QuestionFile, QuizResult, QuestionProgress
  Services/      QuestionParser, QuestionRepository, AnswerChecker, ProgressStore, AppSettings
  ViewModels/    MainWindowViewModel (navigace) + jeden ViewModel na obrazovku
  Views/         AXAML obrazovky (Menu, Quiz, Results, Review, Browse, Flashcards, Stats, …)
questions/
  provoz-pocitacovych-siti/   otázky ke zkoušce podle kapitol skript
  leak/                       otázky přepsané z testu + složka obrazky/
  ukazky/                     ukázkové soubory z původní aplikace
tools/                        skripty, kterými byly otázky z testu vytěženy z PDF
```

Architektura je MVVM (CommunityToolkit.Mvvm), UI téma Fluent.

## Vzhled

Barevný design v červeno-vínovém ladění. Barvy jsou definované jako sada tokenů v [App.axaml](LearningApp/App.axaml):

- **Hlavičky obrazovek** mají barevný gradient, který odpovídá režimu: červeno-vínový pro učení, fialový pro kartičky, oranžový pro zkoušku nanečisto.
- **Tlačítka** mají barvu podle významu akce (opakování červená, kartičky fialová, procvičování modrá, zkouška vínová).
- **Odpovědi A–D** mají barevné kolečko s písmenem, po vyhodnocení se správná zbarví zeleně a chybná červeně.
- **Témata** dostávají stabilní barvu podle názvu, takže se v seznamech a statistikách dobře rozlišují.
- Světlý i tmavý režim se přepíná automaticky podle nastavení systému.
