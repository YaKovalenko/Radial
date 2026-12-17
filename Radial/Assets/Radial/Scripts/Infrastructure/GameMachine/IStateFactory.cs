namespace Radial.Radial.Scripts.Infrastructure.GameMachine
{
    public interface IStateFactory
    {
        T GetState<T>() where T : class, IExitableState;
    }
}
