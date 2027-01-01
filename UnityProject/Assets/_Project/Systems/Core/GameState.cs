namespace RedQueen.Systems.Core
{
    public enum GameState
    {
        Initializing = 0,
        MainMenu = 1,
        Loading = 2,
        Playing = 3,
        Paused = 4,
        Inspecting = 5,
        GameOver = 6,
        Transitioning = 7
    }

    public enum SceneRoute
    {
        Boot = 0,
        MainMenu = 1,
        Prologue = 2,
        Laboratory = 3,
        Basement = 4,
        Ending = 5
    }

    public enum SurfaceType
    {
        Concrete = 0,
        Tile = 1,
        Metal = 2,
        Carpet = 3,
        Wood = 4,
        Glass = 5
    }

    public enum SintyaBehavioralState
    {
        Dormant = 0,
        Resting = 1,
        Awakening = 2,
        Wandering = 3,
        Investigating = 4,
        Following = 5,
        Aggressive = 6,
        Pursuing = 7,
        Attacking = 8,
        Stabilized = 9
    }

    public enum AudioBus
    {
        Master = 0,
        Ambience = 1,
        Music = 2,
        SFX_World = 3,
        SFX_Player = 4,
        SFX_Sintya = 5,
        Voice = 6,
        UI = 7
    }

    public enum PlayerStance
    {
        Standing = 0,
        Crouching = 1,
        Sprinting = 2
    }
}
