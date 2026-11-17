
namespace BoomerangGame.Presentation;

public interface IGameOutput
{
    void Write(string message);
    void WriteLine(string message);
    void WriteError(string message);
}
