namespace NordicPlatformer.World
{
    /// <summary>Explicit stage requirements; the goal never guesses nearby puzzle state.</summary>
    public interface ILevelCompletionCondition
    {
        bool IsSatisfied { get; }
        string Hint { get; }
    }
}
