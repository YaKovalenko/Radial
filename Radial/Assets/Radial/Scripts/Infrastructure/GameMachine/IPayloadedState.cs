namespace Radial.Radial.Scripts.Infrastructure.GameMachine
{
    public interface IPayloadedState<in TPayload> : IExitableState
    {
        void Enter(TPayload payload);
    }
}
