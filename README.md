# HospitalScheduler – Paralelní generátor rozpisů služeb lékařů

Konzolová aplikace v jazyce C# (.NET 8) pro paralelní hledání platných týdenních a měsíčních rozpisů denních a nočních směn lékařů na základě konfigurovatelných pravidel.

## Autor
* **Jméno:** David Vepřek
* **Datum:** prosinec 2026

## Struktura repozitáře
* `/src` – zdrojové kódy hlavní aplikace (`HospitalScheduler`)
* `/test` – automatické testy (`HospitalScheduler.Tests`)
* `/configs` – konfigurační soubory nemocnic ve formátu JSON (`vo1.json`, `vt2.json`, `vu3.json`, `o4v.json`, `r5x.json`)
* `/bin` – zkompilovaná samostatná spustitelná aplikace (`HospitalScheduler.exe`)
* `/doc` – technická a uživatelská dokumentace včetně UML diagramů (`dokumentace.md`)

## Spuštění aplikace (bez IDE)
Spusťte soubor `/bin/HospitalScheduler.exe` (případně s parametrem: `HospitalScheduler.exe vu3.json`). Aplikace je zkompilována jako *self-contained single-file* a nevyžaduje nainstalované vývojové prostředí.

## Základní příkazy v konzoli
* `load <soubor>` – načte konfiguraci z `/configs` (např. `load vu3.json`)
* `new` / `edit` – vytvoří novou konfiguraci nebo upraví aktuálně načtenou v interaktivním editoru
* `mode all` | `mode limit <N>` | `mode timeout <sek>` – nastaví režim výpočtu
* `threads <N>` – nastaví počet pracovních vláken
* `start` | `pause` | `resume` | `stop` | `restart` – řízení paralelního výpočtu za běhu
* `status` – zobrazí průběžný stav výpočtu a statistiky jednotlivých vláken
* `show` – vypíše uložené ukázky rozpisů přímo v konzoli
* `html` – vygeneruje přehledné tabulky nalezených rozpisů do HTML a otevře je v prohlížeči
* `help` | `exit` – nápověda / bezpečné ukončení programu

## Sestavení, testy a vytvoření samostatného `.exe`
```bash
dotnet build src/HospitalScheduler/HospitalScheduler.csproj
dotnet run --project test/HospitalScheduler.Tests/HospitalScheduler.Tests.csproj
dotnet publish src/HospitalScheduler/HospitalScheduler.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -o bin
```