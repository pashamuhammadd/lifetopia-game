using System.Runtime.CompilerServices;

// Lets EditMode tests build in-memory item definitions without exposing setters to gameplay code.
[assembly: InternalsVisibleTo("Lifetopia.Tests.EditMode")]

// M3.8-C: Play Mode audio tests drive event handlers directly (no gameplay setters exposed).
[assembly: InternalsVisibleTo("Lifetopia.Tests.PlayMode")]
