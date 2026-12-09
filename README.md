# TamaBot

Jednoduchý bot jako sparingpartner pro ostatní boty. Kostra vznikla 2026-12-09 jako kopie interní verze **v3** HinataBota (`hinatabot`, větev `claude/pravidla-013`). Novější vývoj HinataBota (hledání v4/v5, sítě, mozky z návrhových větví, p1, p2) sem převzatý není.

## Co v3 umí

Rozhodování jen podle pravidel, bez hledání a bez sítí:

- role podle času k míči: hráč u míče, brankář, podpora;
- u míče vybírá z vějíře kopů (střela, přihrávka, odkop) podle toho, kde a u koho míč skončí, nebo míč vede;
- výbušnost při závodu o míč;
- pojistka `KickoffGuard` (vlastní výkop nejvýš 1 s, fair play).

## Mozky (`--brain`)

| Jméno | Popis |
|---|---|
| `v3` | výchozí, totožný s HinataBot `--brain v3` |
| `v3b` | v3 s opravami z rozboru chyb a opatrnou obranou vzadu; zdatnější sparingpartner |
| `v2`, `v1` | starší, slabší verze |

Parametry jde přepsat: `--brain v3:DribbleBonus=10,Receive=true` (jména polí `TeamParams`).

## Spuštění

```
dotnet build TamaBot/TamaBot.csproj -c Release
dotnet TamaBot/bin/Release/net8.0/TamaBot.dll --opponent kiwi --matches 4
# zápas místních procesů přes rozhodčího z arnoider
referee match --seed 7 --l-cmd "dotnet TamaBot.dll --stdio" --p-cmd "dotnet agents.dll chaser"
```

Přepínače: `--url`, `--name` (výchozí `tamabot`), `--opponent`, `--matches`, `--stdio`, `--log složka` / `--no-log` (výchozí `logs/`), `--seed`, `--brain`, `--no-warmup`.

## Soubory (`TamaBot/`)

- `TeamBrain.cs`: mozek v3 a jeho parametry (`TeamParams`).
- `BrainFactory.cs`: mozky podle jména.
- `KickoffGuard.cs`: pojistka vlastního výkopu.
- `Program.cs`: připojení (WebSocket nebo stdio), záznam zápasů, zahřátí před zápasem.
- `Model.cs`, `Wire.cs`: zprávy protokolu.
- `SimBridge.cs`, `SimWorld.cs`, `Warmup.cs`: napojení na referenční fyziku `arnoider/src/RoboFotbal.Core`.
- `MatchLog.cs`: zápis záznamu zápasu.

## Ověření kopie

Zápasy přes `referee match` se stejným seedem dávají stejný hash záznamu jako HinataBot (2026-12-09):

- `v3` proti `chaser`: seed 7, výsledek 13:0;
- `v3` proti HinataBot p2: seed 11, výsledek 6:4;
- `v3b` proti HinataBot p2: seed 11, výsledek 4:2.

## Omezení

- Hřiště 40 × 20 je v `TeamBrain` napevno, stejně jako ve v3 HinataBota. Hello neposílá `teamSizes`, takže server nabídne jen 3 na 3.
- Bot nemá vlastní testy ani arénu. Měří se přes `referee match` / `duel` z arnoider.
