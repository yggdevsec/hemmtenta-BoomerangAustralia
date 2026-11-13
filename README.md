# Boomerang Australia – startprojekt för enhetstester

Den uppladdade filen `BoomerangAustralia.cs` är kopierad **oförändrad** till `BoomerangGame/`.
Det här projektet är avsett för ett test-först-arbetssätt inför refaktorering.

## Krav

- Windows med .NET 10 SDK (https://dotnet.microsoft.com/download/dotnet/10.0)
- Visual Studio med stöd för .NET 10 eller VS Code med C#-tillägg
- Internetanslutning första gången för återställning av testpaket (NuGet)

## Kör testerna

Öppna en terminal i mappen som innehåller `BoomerangAustralia.sln`.

1. `dotnet restore BoomerangAustralia.sln`
2. `dotnet build BoomerangAustralia.sln`
3. `dotnet test BoomerangAustralia.sln`

Alternativt: Öppna `.sln` i Visual Studio och välj **Test > Test Explorer > Run All Tests**.

## Avsiktligt misslyckade tester

Tester för Collections (krav 10c), Animals (krav 10d) och slutpoäng (krav 12)
är skrivna enligt reglerna och förväntas **misslyckas** med befintlig kod.
Ändra **inte** testerna till felaktiga förväntade värden för att få grönt resultat.
Rätta i stället implementationen i nästa steg.

Övriga tester visar exempel på befintliga funktioner som bör fungera.
Testerna täcker ännu inte hela krav 1–12.

## Nästa steg

- Utöka testplanen till alla krav 1–12.
- Gör testbarheten bättre genom att isolera poängberäkning och spelregler från nätverk och konsol.
- Först därefter refaktorera mot den föreslagna arkitekturen.

## Viktigt

C#-versionen har redan vissa rättelser jämfört med ursprunglig Java-kod.
Part A kräver därför även en separat analys av **Java-originalet**.
