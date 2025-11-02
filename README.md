# Axit StateMachine Documentation

## Overview

Axit StateMachine is a state management system designed to help organize and control states in Unity applications. This system provides a structured approach to managing state transitions and associated data.

## Installation

### Install via Unity Package Manager

1. Open Unity Editor
2. Go to **Window** > **Package Manager**
3. Click the **+** button in the top left corner
4. Select **Add package from git URL...**
5. Enter the following URL:
```
https://github.com/ngocphat03/Axit.StateMachine.git?path=/Assets/Plugins/Axit/PackageAdapters/Axit.StateMachine&ref=release
```
6. Click **Add**

The package will be downloaded and automatically installed into your project.

## Architecture

The system consists of the following main components:

### 1. Core Interfaces (Base Framework)

#### `IState`
```csharp
public interface IState
{
    virtual void Enter() { }
    virtual void Exit() { }
}
```

Base interface for all states:
- **Enter()**: Called when entering the state
- **Exit()**: Called when exiting the state

#### `IState<TModel>`
```csharp
public interface IState<TModel> : IState
{
    public TModel Model { get; set; }
}
```

Extended interface for states with data:
- **Model**: Data associated with the state

#### `IStateMachine`
```csharp
public interface IStateMachine
{
    IState CurrentState { get; }
    void TransitionTo(Type stateType);
    void TransitionTo<T>() where T : class, IState;
    void TransitionTo<TState, TModel>(TModel model) where TState : class, IState<TModel>;
}
```

Interface for State Machine with state transition methods.

### 2. Model Management

StateMachine automatically manages models for states:

- **Model null, data null**: Creates a new instance of TModel
- **Model null, data provided**: Uses the provided data
- **Model exists, data provided**: Replaces current model with new data
- **Model exists, data null**: Keeps the current model

### 3. Base StateMachine Class

```csharp
public abstract class StateMachineBase : IStateMachine
```

Abstract class providing basic implementation for state machine. This is a **base class** for inheritance, not for direct use.

### 4. Custom Implementations (Application Layer)

#### Domain-Specific Interfaces
```csharp
// Game-level states
public interface IGameState : IState { }
public interface IGameState<TModel> : IGameState, IState<TModel> 
    where TModel : class, IGameStateModel { }

// Turn-level states  
public interface ITurnState : IState { }
public interface ITurnState<TModel> : ITurnState, IState<TModel>
    where TModel : class, ITurnStateModel { }
```

#### Concrete StateMachine Implementations
```csharp
public class GameStateMachine : StateMachineBase
{
    public GameStateMachine(List<IGameState> gameStates) 
        : base(gameStates.Select(state => state as IState).ToList()) { }
}

public class TurnStateMachine : StateMachineBase
{
    public TurnStateMachine(List<ITurnState> turnStates)
        : base(turnStates.Select(state => state as IState).ToList()) { }
}
```

### 5. Design Patterns

#### Inheritance Hierarchy
```
IState (base interface)
├── IGameState (domain-specific)
│   └── IGameState<TModel> (with data)
└── ITurnState (domain-specific)  
    └── ITurnState<TModel> (with data)

StateMachineBase (abstract base)
├── GameStateMachine (concrete implementation)
└── TurnStateMachine (concrete implementation)
```

#### Model Type Safety
- `IGameStateModel`: Marker interface for game state models
- `ITurnStateModel`: Marker interface for turn state models
- Generic constraints ensure type safety

#### Optional Self-Reference Pattern
```csharp
public interface IHaveGameStateMachine
{
    GameStateMachine GameStateMachine { get; set; }
}
```
Allows states to transition themselves when needed.

## Usage Guide

### 1. Create Custom State Interfaces

First, create separate interfaces for each StateMachine type:

```csharp
// For Game-level states
public interface IGameState : IState { }

public interface IGameState<TModel> : IGameState, IState<TModel>
    where TModel : class, IGameStateModel { }

// For Turn-level states  
public interface ITurnState : IState { }

public interface ITurnState<TModel> : ITurnState, IState<TModel>
    where TModel : class, ITurnStateModel { }
```

### 2. Create State Models

```csharp
// Base model interfaces
public interface IGameStateModel { }
public interface ITurnStateModel { }

// Concrete models
public class GamePlayStateModel : IGameStateModel
{
    public List<PlayerBase> PlayersInRoom { get; set; }
    
    public GamePlayStateModel(List<PlayerBase> players)
    {
        PlayersInRoom = players;
    }
}

public class MyTurnStateModel : ITurnStateModel
{
    public float TimeAnimationDealCards { get; }
    
    public MyTurnStateModel(float timeAnimationDealCards = 3)
    {
        TimeAnimationDealCards = timeAnimationDealCards;
    }
}
```

### 3. Create States

#### Simple State (without model)
```csharp
public class OpponentTurnState : ITurnState
{
    public void Enter()
    {
        // Logic when opponent's turn starts
        Debug.Log("Opponent's turn started");
    }

    public void Exit()
    {
        // Cleanup when opponent's turn ends
        Debug.Log("Opponent's turn ended");
    }
}
```

#### State with Model and Dependencies
```csharp
public class MyTurnState : ITurnState<MyTurnStateModel>
{
    public MyTurnStateModel Model { get; set; }

    // Dependencies via constructor
    private readonly ApiHandler apiHandler;
    private readonly SignalService signalService;

    public MyTurnState(ApiHandler apiHandler, SignalService signalService)
    {
        this.apiHandler = apiHandler;
        this.signalService = signalService;
    }

    public void Enter()
    {
        // Subscribe events
        signalService.Subscribe<PlayCardSignal>(OnPlayCard);
        
        // Use model data
        Debug.Log($"My turn starts, animation time: {Model.TimeAnimationDealCards}");
    }

    public void Exit()
    {
        // Unsubscribe events
        signalService.Unsubscribe<PlayCardSignal>(OnPlayCard);
    }

    private void OnPlayCard(PlayCardSignal signal)
    {
        // Handle play card logic
        var request = new PlayCardRequest(userId, signal.CardsToPlay);
        apiHandler.SendRequestAsync(ApiKind.PlayCard, request);
    }
}
```

### 4. Create Custom StateMachine

Inherit from the base `StateMachineBase` class:

```csharp
public class GameStateMachine : StateMachineBase
{
    public GameStateMachine(List<IGameState> gameStates) 
        : base(gameStates.Select(state => state as IState).ToList())
    {
        // Custom logic if needed
    }
}

public class TurnStateMachine : StateMachineBase  
{
    public TurnStateMachine(List<ITurnState> turnStates)
        : base(turnStates.Select(state => state as IState).ToList())
    {
        // Custom logic if needed
    }
}
```

### 5. Using StateMachine

#### Initialization
```csharp
// Create states (manually or via DI)
var gameStates = new List<IGameState>
{
    new GameMenuState(screenManager),
    new GamePlayState(socketHandler, signalService)
};

var turnStates = new List<ITurnState>
{
    new MyTurnState(apiHandler, signalService),
    new OpponentTurnState()
};

// Create StateMachines
var gameStateMachine = new GameStateMachine(gameStates);
var turnStateMachine = new TurnStateMachine(turnStates);
```

#### State Transitions
```csharp
// Simple state transition
gameStateMachine.TransitionTo<GameMenuState>();
turnStateMachine.TransitionTo<OpponentTurnState>();

// State transition with model
var playersData = new GamePlayStateModel(playersList);
gameStateMachine.TransitionTo<GamePlayState, GamePlayStateModel>(playersData);

var turnData = new MyTurnStateModel(timeDelay: 4f);
turnStateMachine.TransitionTo<MyTurnState, MyTurnStateModel>(turnData);
```

#### Check Current State
```csharp
// Check state type
if (gameStateMachine.CurrentState is GamePlayState gamePlay)
{
    var playerCount = gamePlay.Model.PlayersInRoom.Count;
    Debug.Log($"Currently in game with {playerCount} players");
}

// Check state name
Debug.Log($"Current game state: {gameStateMachine.CurrentState.GetType().Name}");
```

### 6. Common Patterns

#### Self-Transitioning State (if StateMachine reference is needed)
```csharp
public interface IHaveGameStateMachine
{
    GameStateMachine GameStateMachine { get; set; }
}

public class GamePlayState : IGameState<GamePlayStateModel>, IHaveGameStateMachine
{
    public GameStateMachine GameStateMachine { get; set; }
    // ... other properties

    private void OnGameEnd()
    {
        // Self-transition back to menu
        GameStateMachine.TransitionTo<GameMenuState>();
    }
}
```

#### Nested StateMachines
```csharp
public class GamePlayState : IGameState<GamePlayStateModel>
{
    private readonly TurnStateMachine turnStateMachine;
    
    public void Enter()
    {
        // Initialize turn system
        if (isMyTurn)
            turnStateMachine.TransitionTo<MyTurnState, MyTurnStateModel>(turnData);
        else  
            turnStateMachine.TransitionTo<OpponentTurnState>();
    }
}
```

## Advanced Features

### 1. Model Management

StateMachine automatically manages models for states:

- **Model null, data null**: Creates a new instance of TModel
- **Model null, data provided**: Uses the provided data
- **Model exists, data provided**: Replaces current model with new data
- **Model exists, data null**: Keeps the current model

### 2. State Lifecycle

When transitioning states:
1. Call `Exit()` on the current state
2. Update `CurrentState`
3. Call `Enter()` on the new state

### 3. Error Handling

```csharp
// If state doesn't exist, logs error and doesn't perform transition
stateMachine.TransitionTo<NonExistentState>(); // Logs error
```