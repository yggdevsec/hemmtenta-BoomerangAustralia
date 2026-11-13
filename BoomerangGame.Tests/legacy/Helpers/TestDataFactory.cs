namespace BoomerangGame.Tests.legacy.Helpers;

internal static class TestDataFactory
{
    public static BoomerangAustralia.Player CreateBot(int playerId = 1) =>
        new(
            playerID: playerId,
            isBot: true,
            connection: null,
            inFromClient: null,
            outToClient: null);

    public static BoomerangAustralia.Card CreateCard(
        int index,
        string collection = "",
        string animal = "",
        int number = 1) =>
        new(
            name: $"Test site {index}",
            letter: ((char)('A' + index)).ToString(),
            region: "Western Australia",
            number: number,
            collections: collection,
            animals: animal,
            activities: "");
}
