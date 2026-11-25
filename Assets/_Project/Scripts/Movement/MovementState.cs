namespace Rush.Movement
{
    public abstract class MovementState
    {
        protected readonly PlayerController player;
        protected MovementState(PlayerController player) => this.player = player;

        public abstract string Name { get; }

        public virtual void Enter() { }

        public abstract void Tick(float dt);
        public virtual void Exit() { }

        public virtual void AfterMove() { }
    }
}
