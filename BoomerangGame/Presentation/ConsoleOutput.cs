
namespace BoomerangGame.Presentation;

public sealed class ConsoleOutput : IGameOutput
{
    public void Write(string message)
    {
        Console.Write(message);
    }

    public void WriteLine(string message)
    {
        Console.WriteLine(message);
    }

    public void WriteError(string message)
    {
        Console.Error.WriteLine(message);
    }
}
