namespace AxitUnityTemplate.StateMachine
{
    public interface IState
    {
        virtual void Enter(){}

        virtual void Exit(){}
    }

    public interface IState<TModel> : IState
    {
        public TModel Model { get; set; }
    }
}