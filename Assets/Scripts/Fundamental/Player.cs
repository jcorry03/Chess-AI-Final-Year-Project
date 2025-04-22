namespace Chess.Game
{
    /*
	 * Abstract class serving as a template for a chess player
	 */
    public abstract class Player
    {
        public event System.Action<Move> onMoveChosen;

        public abstract void Update();

        public abstract void ManageTurn();

        protected virtual void PickMove(Move move) {
            onMoveChosen?.Invoke(move);
        }
    }
}