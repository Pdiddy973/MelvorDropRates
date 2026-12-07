// Signatures of the Melvor Mod Loader API (by falorfrozen) that the mod uses, so it can be built without the loader installed.
using System;
using Godot;

namespace MelvorModLoader
{
    public interface IMod
    {
        void OnLoad(ModContext ctx);
    }

    public sealed class ModContext
    {
        ModContext() { }
        public string Directory => throw null!;
        public void Log(string message) => throw null!;
        public ModWindow AddWindow(string title, Action toggle, Key defaultKey = Key.None) => throw null!;
        public event Action Frame { add => throw null!; remove => throw null!; }
    }

    public sealed class ModWindow
    {
        ModWindow() { }
    }
}
