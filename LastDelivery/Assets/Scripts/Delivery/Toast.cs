using System;

// Tiny message bus: anything in the world can say "you got X" and ShiftManager shows it
// in the prompt area, so rewards don't just float by in small world text.
public static class Toast
{
    public static event Action<string> Shown;
    public static void Show(string text) { Shown?.Invoke(text); }
}
