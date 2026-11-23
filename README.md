# Boomerang Australia – C#/.NET 10

A refactored implementation of the Boomerang Australia card game, developed for the Software Engineering course (Z7005E) at Luleå University of Technology (LTU).

The project uses C#/.NET 10, xUnit, and a modular architecture based on SOLID principles. The game supports 2–4 players, including human players and computer-controlled bots.

## Requirements

- .NET 10 SDK
- Windows, Visual Studio, or VS Code

## Build and Run

Open a terminal in the project root directory containing `BoomerangAustralia.sln`.

Build the solution:

```cmd
dotnet build BoomerangAustralia.sln
```

Start the server:

```cmd
dotnet run --project BoomerangGame -- <humans> <bots>
```

Examples:

| Command | Players |
|---|---|
| `dotnet run --project BoomerangGame -- 1 1` | 1 human + 1 bot |
| `dotnet run --project BoomerangGame -- 1 3` | 1 human + 3 bots |
| `dotnet run --project BoomerangGame -- 2 0` | 2 humans |
| `dotnet run --project BoomerangGame -- 2 2` | 2 humans + 2 bots |

The first human plays in the server console. Additional human players connect through TCP on port 2048.

Start a client in a separate terminal:

```cmd
dotnet run --project BoomerangGame -- 127.0.0.1
```

Replace `127.0.0.1` with the server's IP address when connecting from another computer.

Start the server before connecting clients.

## Testing

Run all unit and integration tests:

```cmd
dotnet test BoomerangAustralia.sln
```

Run tests with code coverage:

```cmd
dotnet test BoomerangAustralia.sln --collect:"XPlat Code Coverage"
```

Tests use xUnit and cover game rules, scoring, networking, game state, and complete game rounds.

## Architecture

The application separates responsibilities into the following components:

- **GameEngine:** Controls game flow and rounds.
- **DraftService:** Handles card selection and passing.
- **Deck:** Manages shuffling and dealing.
- **ScoringEngine:** Calculates scores using `IScoringRule`.
- **NetworkService:** Handles TCP communication.
- **IGameEditionProvider:** Defines edition-specific game setup.

Card data is stored in `BoomerangGame/Data/Cards/australia.csv`.

UML diagrams are available in `BoomerangGame/documentation/`.

## Adding New Editions – Example: Boomerang USA

The architecture supports future extensions for Boomerang USA and Europe. Currently, only Australia is implemented.

To add Boomerang USA:

1. Create `Data/Cards/usa.csv` containing USA-specific cards, sites, regions, and features.
2. Create `USAEditionProvider` implementing `IGameEditionProvider`.
3. Implement USA-specific scoring rules using `IScoringRule`, reusing shared rules where applicable.
4. Configure `GameRules` with the appropriate deck size, number of rounds, passing direction, and tie-break rules.
5. Update `Program.cs` to select the appropriate edition provider instead of always using `AustraliaEditionProvider`.

`GameEdition.USA` and `GameEdition.Europe` are already defined.

This design allows additional editions without rewriting the core game engine.

## Legacy Code

The original C# implementation is preserved in `BoomerangGame/legacy/BoomerangAustralia.cs` for comparison with the refactored version.