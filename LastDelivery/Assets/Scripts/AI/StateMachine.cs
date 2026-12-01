using System;
using System.Collections.Generic;

// A small, reusable finite state machine used by every enemy.
//
//   State  = a named piece of behavior with Enter / Tick / Exit.
//   Transition = "go from state A to state B when this condition is true".
//
// Each enemy builds its states and transitions in one place (BuildStates), so the
// whole behavior can be read top to bottom, and docs/NPC_State_Machines.md draws
// the same graph.
public class State
{
    public readonly string Name;

    readonly Action onEnter;
    readonly Action<float> onTick;
    readonly Action onExit;

    // seconds since this state was entered (used for telegraphs, durations and cooldowns)
    public float TimeInState { get; private set; }

    public State(string name, Action enter = null, Action<float> tick = null, Action exit = null)
    {
        Name = name;
        onEnter = enter;
        onTick = tick;
        onExit = exit;
    }

    public void Enter()
    {
        TimeInState = 0f;
        onEnter?.Invoke();
    }

    public void Tick(float dt)
    {
        TimeInState += dt;
        onTick?.Invoke(dt);
    }

    public void Exit()
    {
        onExit?.Invoke();
    }
}

public class StateMachine
{
    class Transition
    {
        public State to;
        public Func<bool> condition;
    }

    readonly Dictionary<State, List<Transition>> transitions = new Dictionary<State, List<Transition>>();
    readonly List<Transition> anyStateTransitions = new List<Transition>();

    public State Current { get; private set; }

    // fired after every change (the enemy uses it for its debug label and sounds)
    public event Action<State, State> Changed;   // (from, to)

    // A -> B when condition is true
    public void AddTransition(State from, State to, Func<bool> condition)
    {
        if (!transitions.TryGetValue(from, out List<Transition> list))
        {
            list = new List<Transition>();
            transitions[from] = list;
        }
        list.Add(new Transition { to = to, condition = condition });
    }

    // (any state) -> B when condition is true. Checked before normal transitions,
    // so things like "health reached 0 -> Dissolve" always win.
    public void AddAnyTransition(State to, Func<bool> condition)
    {
        anyStateTransitions.Add(new Transition { to = to, condition = condition });
    }

    public void Start(State initial)
    {
        Current = null;
        ChangeTo(initial);
    }

    // check transitions first, then run the current state
    public void Tick(float dt)
    {
        State next = FindNextState();
        if (next != null) ChangeTo(next);
        Current?.Tick(dt);
    }

    public void ChangeTo(State next)
    {
        State previous = Current;
        previous?.Exit();
        Current = next;
        Current.Enter();
        Changed?.Invoke(previous, next);
    }

    State FindNextState()
    {
        foreach (Transition t in anyStateTransitions)
            if (t.to != Current && t.condition()) return t.to;

        if (Current != null && transitions.TryGetValue(Current, out List<Transition> list))
            foreach (Transition t in list)
                if (t.condition()) return t.to;

        return null;
    }
}
