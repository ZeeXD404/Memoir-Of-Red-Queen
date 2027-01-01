using System;
using System.Collections.Generic;
using RedQueen.Systems.Core;

namespace RedQueen.Systems.GameManager
{
    public sealed class GameStateMachine
    {
        private static readonly Dictionary<GameState, HashSet<GameState>> AllowedTransitions =
            new Dictionary<GameState, HashSet<GameState>>
            {
                { GameState.Initializing, new HashSet<GameState> { GameState.MainMenu, GameState.Loading, GameState.Playing } },
                { GameState.MainMenu, new HashSet<GameState> { GameState.Loading, GameState.Playing } },
                { GameState.Loading, new HashSet<GameState> { GameState.Playing, GameState.MainMenu } },
                { GameState.Playing, new HashSet<GameState> { GameState.Paused, GameState.Inspecting, GameState.GameOver, GameState.Transitioning, GameState.Loading, GameState.MainMenu } },
                { GameState.Paused, new HashSet<GameState> { GameState.Playing, GameState.Loading, GameState.MainMenu } },
                { GameState.Inspecting, new HashSet<GameState> { GameState.Playing, GameState.Paused, GameState.GameOver } },
                { GameState.GameOver, new HashSet<GameState> { GameState.Loading, GameState.MainMenu, GameState.Playing } },
                { GameState.Transitioning, new HashSet<GameState> { GameState.Playing, GameState.Loading, GameState.MainMenu } }
            };

        public GameState CurrentState { get; private set; } = GameState.Initializing;

        public event Action<GameState, GameState> OnStateChanged;

        public bool CanTransition(GameState target)
        {
            if (target == CurrentState)
            {
                return false;
            }

            return AllowedTransitions.TryGetValue(CurrentState, out HashSet<GameState> allowed) && allowed.Contains(target);
        }

        public bool TryTransitionTo(GameState target)
        {
            if (!CanTransition(target))
            {
                return false;
            }

            GameState prev = CurrentState;
            CurrentState = target;
            OnStateChanged?.Invoke(prev, target);
            return true;
        }
    }
}
