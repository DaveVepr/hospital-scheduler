# HospitalScheduler – Paralelní generátor rozpisů služeb lékařů

Konzolová aplikace v jazyce C# (.NET) pro paralelní hledání platných týdenních a měsíčních rozpisů denních a nočních směn lékařů na základě konfigurovatelných pravidel.

## Autor
* **Jméno:** David Vepřek
* **Datum:** prosinec 2026

## Struktura repozitáře
* `/src` – zdrojové kódy hlavní aplikace (`HospitalScheduler`)
* `/test` – automatické testy (`HospitalScheduler.Tests`)
* `/configs` – konfigurační soubory nemocnic ve formátu JSON (`vo1.json`, `vu3.json`, `o4v.json`, `r5x.json`)
* `/bin` – zkompilovaná samostatná spustitelná aplikace (`HospitalScheduler.exe`)
* `/doc` – technická a uživatelská dokumentace včetně UML diagramů

## Spuštění aplikace (bez IDE)
Spusťte soubor `/bin/HospitalScheduler.exe` (případně v příkazovém řádku ze složky `/bin`). Aplikace je zkompilována jako *self-contained single-file* a nevyžaduje nainstalované vývojové prostředí.

## Základní příkazy v konzoli
* `load <soubor>` – načte konfiguraci z `/configs` (např. `load vu3.json`)
* `new` / `edit` – vytvoří novou konfiguraci nebo upraví aktuálně načtenou v interaktivním editoru
* `mode all` | `mode limit <N>` | `mode timeout <sek>` – nastaví režim výpočtu
* `threads <N>` – nastaví počet pracovních vláken
* `start` | `pause` | `resume` | `stop` | `restart` – řízení paralelního výpočtu za běhu
* `status` – zobrazí průběžný stav výpočtu a statistiky jednotlivých vláken
* `html` – vygeneruje přehledné tabulky nalezených rozpisů do HTML a otevře je v prohlížeči
* `help` | `exit` – nápověda / bezpečné ukončení programu

## Sestavení ze zdrojových kódů a spuštění testů
```bash
dotnet build src/HospitalScheduler/HospitalScheduler.csproj
dotnet run --project test/HospitalScheduler.Tests/HospitalScheduler.Tests.csproj# hospital-scheduler