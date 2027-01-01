public interface IEscapePriorityHandler
{
    bool HandleEscape();
}

public interface IEscapeInputBlocker
{
    bool BlocksEscapeInput { get; }
}

public interface ISceneExitCleanup
{
    void CleanupForSceneExit();
}
