# Boomerang Australia – File and Architecture Guide

This guide describes the **purpose** and **design benefit** of each file in the repository. It complements the shorter `README.md` and provides a reference for the software architecture discussion in the oral examination.

**Scope:** Repository file tree checked on GitHub (`main`). Local, uncommitted changes may differ. Folders are grouped by responsibility. The USA and Europe editions are extension points, not completed game modes.

**Design overview:** `Program.cs` composes the application; `GameEngine` coordinates the game; `DraftService` handles card drafting; domain models store state; `ScoringEngine` delegates to `IScoringRule`; gateways isolate human/bot/network I/O. This separation supports cohesion, lower coupling, modifiability, extensibility, and testability.

## Repository and build files

| File | Responsibility | Design role / benefit |
|---|---|---|
| `.editorconfig` | Standardizes formatting and naming conventions. | Keeps contributions consistent and easier to review. |
| `.github/workflows/ci.yml` | Defines the GitHub Actions build and test workflow. | Detects integration and regression problems on supported pull requests. |
| `README.md` | Explains setup, commands, architecture, and extension points. | Makes the project usable without inspecting the code first. |
| `BoomerangGame/BoomerangGame.csproj` | Configures the .NET 10 executable and its project resources. | Centralizes build settings and content handling. |
| `BoomerangGame.Tests/BoomerangGame.Tests.csproj` | Configures the xUnit test project and dependencies. | Keeps verification separate from game implementation. |

## Application entry point and game flow

| File | Responsibility | Design role / benefit |
|---|---|---|
| `BoomerangGame/Program.cs` | Parses server/client arguments, constructs the game, and coordinates local and remote players. | Acts as the composition and application-entry layer. |
| `BoomerangGame/Engine/GameEngine.cs` | Coordinates rounds, drafting, scoring, and game completion. | Keeps overall game flow separate from scoring and transport details (SRP). |
| `BoomerangGame/Engine/DraftService.cs` | Validates selections and manages card drafting/passing. | Isolates drafting rules for changes and unit testing (SRP). |

## Models and state

| File | Responsibility | Design role / benefit |
|---|---|---|
| `BoomerangGame/Models/Card.cs` | Represents a tourist-site card and its values. | Provides a consistent domain object across the game. |
| `BoomerangGame/Models/CardFeature.cs` | Represents a category/value feature on a card. | Allows different editions to introduce new feature categories. |
| `BoomerangGame/Models/Deck.cs` | Stores, shuffles, deals, and restores cards. | Centralizes deck integrity and supports deterministic tests. |
| `BoomerangGame/Models/GamePhase.cs` | Enumerates the phases of a game. | Makes state transitions explicit and helps prevent invalid operations. |
| `BoomerangGame/Models/GameState.cs` | Tracks players, round number, phase, region claims, and score history. | Separates mutable game state from game orchestration. |
| `BoomerangGame/Models/Player.cs` | Maintains one player’s hand, drafted cards, and accumulated progress. | Encapsulates player data without embedding network or scoring services. |

## Configuration and editions

| File | Responsibility | Design role / benefit |
|---|---|---|
| `BoomerangGame/Configuration/GameEdition.cs` | Identifies Australia, USA, and Europe edition values. | Provides a type-safe edition identifier; only Australia is currently playable. |
| `BoomerangGame/Configuration/GameRules.cs` | Stores player limits, rounds, card counts, passing, scoring rules, and tie-breaks. | Makes rules configurable instead of hard-coded. |
| `BoomerangGame/Configuration/GameSetup.cs` | Groups the rules and deck required to initialize a game. | Provides a small, explicit setup contract. |
| `BoomerangGame/Configuration/IGameEditionProvider.cs` | Defines the contract for creating an edition-specific GameSetup. | Separates edition creation from the core engine. |
| `BoomerangGame/Configuration/PassDirection.cs` | Defines the direction used when passing cards. | Supports configurable or alternating passing behavior. |
| `BoomerangGame/Editions/AustraliaEditionProvider.cs` | Loads and validates Australian cards and configures its scoring rules. | Keeps Australia-specific setup outside GameEngine. |
| `BoomerangGame/Data/CardLoader.cs` | Parses and validates UTF-8 CSV card records. | Separates data loading from gameplay and makes input errors diagnosable. |
| `BoomerangGame/Data/Cards/australia.csv` | Contains the Australian deck’s tourist sites, regions, and features. | Stores card data outside compiled C# code. |

## Scoring

| File | Responsibility | Design role / benefit |
|---|---|---|
| `BoomerangGame/Scoring/IScoringRule.cs` | Defines the scoring-rule interface. | Supports Strategy-style composition and extension without rewriting ScoringEngine (OCP). |
| `BoomerangGame/Scoring/ScoringEngine.cs` | Invokes configured rules and aggregates category points and results. | Avoids a monolithic hard-coded score function. |
| `BoomerangGame/Scoring/ScoringContext.cs` | Provides a read-only snapshot of data used for scoring. | Makes calculations deterministic and avoids mutation of live state. |
| `BoomerangGame/Scoring/ScoreResult.cs` | Stores category scores, bonus points, and rankings. | Keeps calculation output structured and separate from scoring logic. |
| `BoomerangGame/Scoring/ScoringPhase.cs` | Distinguishes round scoring from final scoring. | Lets rules operate in the appropriate phase. |
| `BoomerangGame/Scoring/Rules/Australia/CollectionRule.cs` | Calculates Australia collection values and their doubling threshold. | Keeps an edition-specific rule isolated for replacement. |
| `BoomerangGame/Scoring/Rules/Shared/ActivityRule.cs` | Scores the selected activity using configured thresholds. | Can be reused where editions share activity mechanics. |
| `BoomerangGame/Scoring/Rules/Shared/MatchingPairsRule.cs` | Awards points for matching feature pairs using a supplied value table. | Reuses the same algorithm for different feature types or editions. |
| `BoomerangGame/Scoring/Rules/Shared/RegionBonusRule.cs` | Calculates bonuses for completing previously unclaimed regions. | Keeps regional scoring independent of the game engine. |
| `BoomerangGame/Scoring/Rules/Shared/ThrowCatchDifferenceRule.cs` | Scores the difference between Throw and Catch card numbers. | Separates a core card rule from overall score aggregation. |
| `BoomerangGame/Scoring/Rules/Shared/TouristSiteRule.cs` | Scores newly visited tourist sites. | Isolates visit scoring and supports testing against previous visits. |

## Communication, clients, bots, and presentation

| File | Responsibility | Design role / benefit |
|---|---|---|
| `BoomerangGame/Communication/IPlayerGateway.cs` | Defines how a player or bot receives updates and makes selections. | Decouples game logic from the choice of local, remote, or automated player (DIP). |
| `BoomerangGame/Communication/CardSelectionRequest.cs` | Packages a validated card-selection request. | Gives every gateway a consistent, read-only input contract. |
| `BoomerangGame/Communication/ActivitySelectionRequest.cs` | Packages the available activities for scoring. | Makes selection requirements explicit and independently testable. |
| `BoomerangGame/Communication/PlayerUpdate.cs` | Carries a player-specific snapshot of visible game information. | Avoids coupling player interfaces to mutable internal state. |
| `BoomerangGame/Communication/SelectionType.cs` | Identifies Throw versus face-up card selections. | Prevents ambiguous selection handling. |
| `BoomerangGame/Bots/BotPlayerGateway.cs` | Makes automated card and activity selections. | Provides bot behavior through the same gateway interface as humans. |
| `BoomerangGame/Client/GameClient.cs` | Runs the network client and processes game messages. | Separates client-side behavior from the server game engine. |
| `BoomerangGame/Client/LocalConsolePlayerGateway.cs` | Collects selections from the server-side console player. | Implements human input without embedding console code in the game engine. |
| `BoomerangGame/Networking/ClientSession.cs` | Encapsulates a TCP client session and message transfer. | Localizes connection lifetime and protocol I/O. |
| `BoomerangGame/Networking/NetworkService.cs` | Adapts remote players to the gateway contract over TCP. | Keeps network concerns separate from drafting and scoring. |
| `BoomerangGame/Presentation/IGameOutput.cs` | Defines output methods for information and errors. | Lets output be replaced or captured in tests. |
| `BoomerangGame/Presentation/ConsoleOutput.cs` | Writes game information and errors to the console. | Provides the concrete console presentation behind IGameOutput. |


## Architecture documentation

| File | Responsibility | Design role / benefit |
|---|---|---|
| `BoomerangGame/documentation/ARCHITECTURE_FILE_GUIDE.md` | Describes repository files, responsibilities, and architectural design decisions. | Provides a reference for the written report and oral examination. |
| `BoomerangGame/documentation/Boomerang_UML_Klassdiagram.mmd` | Contains the complete Mermaid class diagram. | Documents classes, interfaces, dependencies, and relationships. |
| `BoomerangGame/documentation/Boomerang_UML_GameEngine_and_Scoring.mmd` | Contains the class diagram for the game engine and scoring architecture. | Illustrates separation of responsibilities and Strategy-based scoring. |
| `BoomerangGame/documentation/Boomerang_UML_GameEngine_and_Scoring.png` | Rendered game engine and scoring class diagram. | Provides Figure 1 for the written report. |
| `BoomerangGame/documentation/Boomerang_UML_PlayerCommunication_and_Interfaces.mmd` | Contains the class diagram for player communication and interfaces. | Illustrates interface-based communication, dependency inversion, and separation of network concerns. |
| `BoomerangGame/documentation/Boomerang_UML_Sekvensdiagram.mmd` | Contains the overall Mermaid sequence diagram. | Documents game flow and interactions between components. |
| `BoomerangGame/documentation/Boomerang_UML_Sekvensdiagram.png` | Rendered overall sequence diagram. | Provides a visual overview of game execution. |
| `BoomerangGame/documentation/Boomerang_UML_Sequence_CardSelection_and_Passing.mmd` | Contains the sequence diagram for card selection and passing. | Illustrates interactions between Program.cs, IPlayerGateway, GameEngine, and DraftService. |
| `BoomerangGame/documentation/Boomerang_UML_Sequence_CardSelection_and_Passing.png` | Rendered card selection and passing sequence diagram. | Provides Figure 3 for the written report. |
| `BoomerangGame/documentation/Boomerang_UML_Sequence_Scoring_and_NextRound.mmd` | Contains the sequence diagram for scoring and round transitions. | Illustrates scoring-rule execution, state updates, game completion, and preparation of the next round. |
| `BoomerangGame/documentation/Boomerang_UML_Sequence_Scoring_and_NextRound.png` | Rendered scoring and round transition sequence diagram. | Provides Figure 4 for the written report. |
| `BoomerangGame/documentation/Boomerang_UML_Utbyggbarhet.mmd` | Contains the extensibility class diagram showing how USA and Europe editions can be added. | Demonstrates extensibility, OCP, and reuse of the existing game engine. |
| `BoomerangGame/legacy/BoomerangAustralia.cs` | Preserves the original monolithic implementation. | Supports comparison with the refactored architecture and legacy testing. |


## Tests: bots, client, communication, and configuration

| File | Responsibility | Design role / benefit |
|---|---|---|
| `BoomerangGame.Tests/Bots/BotPlayerGatewayCoverageTests.cs` | Exercises additional bot selection paths and edge cases. | Improves confidence that automated decisions handle unusual inputs. |
| `BoomerangGame.Tests/Bots/BotPlayerGatewayTests.cs` | Tests bot card/activity selection behavior. | Checks bot responses without running an entire game. |
| `BoomerangGame.Tests/Client/GameClientTests.cs` | Tests client message processing and error paths. | Checks client behavior separately from real user interaction. |
| `BoomerangGame.Tests/Client/LocalConsolePlayerGatewayTests.cs` | Tests local console selection behavior. | Keeps UI input validation under automated verification. |
| `BoomerangGame.Tests/Communication/ActivitySelectionRequestTests.cs` | Tests activity request validation and immutability. | Protects the gateway input contract. |
| `BoomerangGame.Tests/Communication/CardSelectionRequestTests.cs` | Tests card request validation and immutability. | Prevents invalid selections from entering gateway logic. |
| `BoomerangGame.Tests/Communication/PlayerUpdateTests.cs` | Tests visible-player updates and defensive copying. | Helps protect internal state and information boundaries. |
| `BoomerangGame.Tests/Configuration/GameRulesTests.cs` | Tests rules configuration and constraint validation. | Makes edition settings safer to change. |
| `BoomerangGame.Tests/Configuration/GameSetupTests.cs` | Tests creation and contents of game setup. | Checks the contract passed to GameEngine. |
| `BoomerangGame.Tests/Data/CardLoaderTests.cs` | Tests CSV parsing, encoding, and invalid input. | Detects malformed edition data early. |
| `BoomerangGame.Tests/Editions/AustraliaEditionProviderTests.cs` | Tests creation and validation of Australian game setup. | Checks compatibility between cards and rules. |

## Tests: engine, integration, models, and networking

| File | Responsibility | Design role / benefit |
|---|---|---|
| `BoomerangGame.Tests/Engine/DraftServiceEdgeCaseTests.cs` | Tests unusual and invalid drafting scenarios. | Catches boundary conditions in card passing and selection. |
| `BoomerangGame.Tests/Engine/DraftServiceTests.cs` | Tests normal drafting and passing behavior. | Verifies drafting rules independently from networking. |
| `BoomerangGame.Tests/Engine/GameEngineTests.cs` | Tests round transitions, scoring coordination, and game completion. | Verifies the central gameplay lifecycle. |
| `BoomerangGame.Tests/Integration/GameIntegrationTests.cs` | Tests multiple game components together. | Checks that independently tested pieces work in combination. |
| `BoomerangGame.Tests/Integration/ProgramIntegrationTests.cs` | Tests application startup and integrated execution paths. | Checks command-line and game-level behavior together. |
| `BoomerangGame.Tests/Models/CardFeatureTests.cs` | Tests feature data constraints. | Protects the domain representation of card features. |
| `BoomerangGame.Tests/Models/CardTests.cs` | Tests card construction and values. | Checks the basic card model used throughout the game. |
| `BoomerangGame.Tests/Models/DeckTests.cs` | Tests shuffle, deal, reset, and card uniqueness. | Protects deck integrity across rounds. |
| `BoomerangGame.Tests/Models/GameStateTests.cs` | Tests phases, rounds, claims, and score history. | Ensures legal transitions and consistent state. |
| `BoomerangGame.Tests/Models/PlayerTests.cs` | Tests hand/draft and player progression. | Protects player data handling and state changes. |
| `BoomerangGame.Tests/Networking/ClientSessionTests.cs` | Tests session transport and connection handling. | Checks network protocol behavior independently of game rules. |
| `BoomerangGame.Tests/Networking/NetworkServiceTests.cs` | Tests remote gateway communication and failures. | Verifies remote-player behavior and fault handling. |
| `BoomerangGame.Tests/Presentation/ConsoleOutputTests.cs` | Tests console output and errors. | Keeps presentation behavior verifiable. |

## Tests: scoring rules and results

| File | Responsibility | Design role / benefit |
|---|---|---|
| `BoomerangGame.Tests/Scoring/ActivityRuleTests.cs` | Tests activity scores and usage constraints. | Checks activity-specific scoring separately. |
| `BoomerangGame.Tests/Scoring/CollectionRuleTests.cs` | Tests collection values and doubling rules. | Prevents regression of the original collection-scoring bug. |
| `BoomerangGame.Tests/Scoring/MatchingPairsRuleTests.cs` | Tests points for multiple matching feature pairs. | Prevents regression of the original animal-pair bug. |
| `BoomerangGame.Tests/Scoring/RegionBonusRuleTests.cs` | Tests completion bonuses and shared first-completion cases. | Verifies region-scoring rules. |
| `BoomerangGame.Tests/Scoring/ScoreResultTests.cs` | Tests totals, bonuses, and ranking storage. | Checks the integrity of scoring output. |
| `BoomerangGame.Tests/Scoring/ScoringContextTests.cs` | Tests input snapshots and defensive copies. | Ensures scoring cannot mutate live state through input collections. |
| `BoomerangGame.Tests/Scoring/ScoringEngineTests.cs` | Tests scoring-rule coordination and aggregation. | Verifies the Strategy-based scoring composition. |
| `BoomerangGame.Tests/Scoring/ThrowCatchDifferenceRuleTests.cs` | Tests Throw/Catch differences. | Verifies the corresponding core game rule. |
| `BoomerangGame.Tests/Scoring/TouristSiteRuleTests.cs` | Tests site scoring across rounds. | Verifies that previously visited sites are not scored again. |

## Tests: legacy requirements (Part A)

| File | Responsibility | Design role / benefit |
|---|---|---|
| `BoomerangGame.Tests/legacy/Helpers/Rule10aTests.cs` | Tests legacy Throw/Catch score calculations. | Provides a rule-focused reference for original behavior. |
| `BoomerangGame.Tests/legacy/Helpers/Rule10bTests.cs` | Tests legacy tourist-site scoring calculations. | Supports comparison with the specified rule. |
| `BoomerangGame.Tests/legacy/Helpers/Rule10cTests.cs` | Tests legacy Collections scoring calculations. | Documents the original collection-scoring defect. |
| `BoomerangGame.Tests/legacy/Helpers/Rule10dTests.cs` | Tests legacy Animals pair scoring calculations. | Documents the original animal-pair defect. |
| `BoomerangGame.Tests/legacy/Helpers/TestDataFactory.cs` | Creates shared input fixtures for legacy helper tests. | Avoids repetitive test data setup. |
| `BoomerangGame.Tests/legacy/Rule01Tests.cs` | Tests legacy player-count requirement. | Identifies input-validation problems in original code. |
| `BoomerangGame.Tests/legacy/Rule02Tests.cs` | Tests legacy deck composition. | Checks the original 28-card requirement. |
| `BoomerangGame.Tests/legacy/Rule03Tests.cs` | Tests legacy shuffle requirement. | Provides a baseline for card randomization. |
| `BoomerangGame.Tests/legacy/Rule04Tests.cs` | Tests legacy card dealing. | Checks the original seven-card deal rule. |
| `BoomerangGame.Tests/legacy/Rule05Tests.cs` | Tests legacy Throw-card selection behavior. | Documents the original first-selection mechanic. |
| `BoomerangGame.Tests/legacy/Rule06Tests.cs` | Tests legacy passing behavior. | Checks hand movement between players. |
| `BoomerangGame.Tests/legacy/Rule07Tests.cs` | Tests legacy face-up selection behavior. | Checks the original draft step. |
| `BoomerangGame.Tests/legacy/Rule08Tests.cs` | Tests legacy draft repetition. | Checks the repeated select-and-pass sequence. |
| `BoomerangGame.Tests/legacy/Rule09Tests.cs` | Tests legacy Catch-card behavior. | Checks final-card assignment. |
| `BoomerangGame.Tests/legacy/Rule10eTests.cs` | Tests legacy activity scoring. | Checks optional per-round activity choices. |
| `BoomerangGame.Tests/legacy/Rule11Tests.cs` | Tests legacy next-round behavior. | Checks the original round-reset requirement. |
| `BoomerangGame.Tests/legacy/Rule12Tests.cs` | Tests legacy game-ending totals. | Documents the original final-scoring defect. |

## Practical extension path: Boomerang USA

1. Add `BoomerangGame/Data/Cards/usa.csv` with the card schema expected by `CardLoader`.
2. Implement `USAEditionProvider : IGameEditionProvider` and define its `GameRules`, deck, and validation.
3. Add edition-specific `IScoringRule` implementations; reuse shared rules where appropriate.
4. Update application setup in `Program.cs` so the user can select the provider.
5. Run the existing suite and verify that the new edition respects its own rules.

**Important:** The architecture supports extension, but adding USA is not limited to the new CSV: the provider, scoring rules, validation, and startup selection also need implementation.
