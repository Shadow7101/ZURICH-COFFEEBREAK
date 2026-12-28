namespace CoffeeBreak.Domain.Model.More;

/// <summary>Prazos da sessão. A anônima (antes do login) vale somente pelo tempo de inatividade.</summary>
public class SessionSettings
{
    public const string SectionName = "Session";

    public int IdleMinutes { get; set; } = 30;
    public int AbsoluteMinutes { get; set; } = 480;

    public TimeSpan Idle => TimeSpan.FromMinutes(IdleMinutes);
    public TimeSpan Absolute => TimeSpan.FromMinutes(AbsoluteMinutes);
}
