namespace ProjectAma.core.Entities;

// The five boxes I tick on a question. [Flags] keeps all five in one int column.
[Flags]
public enum Stages
{
    None = 0,
    Saw = 1,        // Saw first time
    Once = 2,       // Did once
    Solo = 4,       // Did by myself
    Glance = 8,     // Remembered the whole approach at one glance
    Life = 16,      // Will remember whole life

    // A question counts as solved when any of the last three is ticked.
    Solved = Solo | Glance | Life
}
