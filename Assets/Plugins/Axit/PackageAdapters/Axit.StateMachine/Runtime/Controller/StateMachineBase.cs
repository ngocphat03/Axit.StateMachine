namespace AxitUnityTemplate.StateMachine
{
    using System;
    using System.Linq;
    using System.Collections.Generic;

    public abstract class StateMachineBase : IStateMachine
    {
        protected Dictionary<Type, IState> TypeToState;

        public IState CurrentState { get; private set; }
        protected StateMachineBase(
            List<IState>   listState
        )
        {
            this.TypeToState = listState.ToDictionary(state => state.GetType(), state => state);
        }
        public virtual void TransitionTo<T>() where T : class, IState { this.TransitionTo(typeof(T)); }

        public virtual void TransitionTo<TState, TModel>(TModel model = default) where TState : class, IState<TModel>
        {
            var stateType = typeof(TState);

            if (!this.TypeToState.TryGetValue(stateType, out var nextState))
            {
                UnityEngine.Debug.LogError("[StateMachine] State not found: " + stateType.Name);
                return;
            }

            if (nextState is not TState nextStateT) return;

            if (nextStateT.Model == null && model == null)
            {
                nextStateT.Model = Activator.CreateInstance<TModel>();
            }
            else if (nextStateT.Model == null && model != null)
            {
                nextStateT.Model = model;
            }
            else if (nextStateT.Model != null && model != null)
            {
                nextStateT.Model = model;
            }
            else if (nextStateT.Model != null && model == null)
            {
                // Keep the existing model
            }

            this.InternalStateTransition(nextState);
        }

        public virtual void TransitionTo(Type stateType)
        {
            if (!this.TypeToState.TryGetValue(stateType, out var nextState)) return;

            this.InternalStateTransition(nextState);
        }

        private void InternalStateTransition(IState nextState)
        {
            if (this.CurrentState != null)
            {
                this.CurrentState.Exit();
            }

            this.CurrentState = nextState;
            nextState.Enter();
        }
    }
}