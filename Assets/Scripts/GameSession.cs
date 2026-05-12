/// <summary>
/// Глобальные флаги сессии (модальные окна, конец матча).
/// </summary>
public static class GameSession
{
    public static bool GameplayInputLocked;
    public static bool MatchEnded;

    /// <summary>开局银行余额（家务从该账户扣款，办公区收入入账到同一账户）。</summary>
    public const float InitialBankBalance = 1000f;

    public static float BankBalance = InitialBankBalance;
}
