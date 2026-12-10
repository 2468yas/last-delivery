using System;

// The link between Shubh's delivery code and Yasin's balancing code.
//
// Shubh's ShiftManager calls PickUp() at Corner Slice (and AddOne() for every extra order
// she stacks on top) and Deliver() at each door. Yasin's balance code reads HasPizza / Count
// (to show the boxes) and calls Crush() when the stack tips over. A crushed stack still gets
// delivered, just badly: every box on it is crushed.
public static class PizzaStack
{
    public const int MaxBoxes = 3;

    public static int Count { get; private set; }            // boxes in her arms right now
    public static bool HasPizza => Count > 0;
    public static bool Crushed { get; private set; }
    public static bool Unbreakable;           // final demo: Friday's last order, her resolve holds the stack together

    public static event Action PickedUp;      // first box: reset the sway, show the stack
    public static event Action Added;         // another box on top: taller stack, small jolt
    public static event Action WasCrushed;    // play the fall animation
    public static event Action Delivered;     // one box handed over (stack hides when Count hits 0)

    // first order of a trip
    public static void PickUp()
    {
        Count = 1;
        Crushed = false;
        PickedUp?.Invoke();
    }

    // stack one more order on top (only on an intact stack, up to MaxBoxes)
    public static bool AddOne()
    {
        if (!HasPizza) { PickUp(); return true; }
        if (Crushed || Count >= MaxBoxes) return false;
        Count++;
        Added?.Invoke();
        return true;
    }

    // Yasin: call this when the sway goes past the limit.
    public static void Crush()
    {
        if (!HasPizza || Crushed || Unbreakable) return;
        Crushed = true;
        AudioManager.Play("crash");
        WasCrushed?.Invoke();
    }

    public static void Deliver()
    {
        if (Count <= 0) return;
        Count--;
        if (Count == 0) Crushed = false;   // hands are empty again: the next trip starts fresh
        Delivered?.Invoke();
    }

    // called at the start of every shift so nothing carries over between scenes
    public static void Clear()
    {
        Count = 0;
        Unbreakable = false;
        Crushed = false;
    }
}
