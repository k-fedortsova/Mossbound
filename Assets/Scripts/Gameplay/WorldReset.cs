using System.Collections.Generic;

namespace Mossbound.Gameplay
{
    public interface IResettable
    {
        void SaveState();
        void RestoreState();
    }

    public static class WorldReset
    {
        private static readonly List<IResettable> items = new List<IResettable>();

        public static void Register(IResettable item)
        {
            if (!items.Contains(item)) items.Add(item);
        }

        public static void Unregister(IResettable item) => items.Remove(item);

        public static void SaveAll()
        {
            foreach (IResettable item in items.ToArray()) item.SaveState();
        }

        public static void RestoreAll()
        {
            foreach (IResettable item in items.ToArray()) item.RestoreState();
        }
    }
}