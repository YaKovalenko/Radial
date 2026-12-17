namespace Radial.Radial.Scripts.Infrastructure.Services.Updater
{
    public interface IJuggler
    {
        void AddUpdateHandler(IUpdatable updatable);
        void AddFixedUpdateHandler(IFixedUpdatable fixedUpdatable);
        void AddLateUpdateHandler(ILateUpdatable lateUpdatable);
        void RemoveUpdateHandler(IUpdatable updatable);
        void RemoveFixedUpdateHandler(IFixedUpdatable fixedUpdatable);
        void RemoveLateUpdateHandler(ILateUpdatable lateUpdatable);
    }
}
