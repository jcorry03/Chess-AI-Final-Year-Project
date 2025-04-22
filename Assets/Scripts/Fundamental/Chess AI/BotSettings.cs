namespace Chess {
	using UnityEngine;

	// Add to Unity asset menu for ease of creating multiple bots
	[CreateAssetMenu (menuName = "Bot Settings")]
	public class BotSettings : ScriptableObject {
		public event System.Action requestAbortSearch;

		public int SearchTimeMaxMillis = 1000;	// Maximum time allocated for finding the best move
		public int Depth;						// Depth to search to
        public bool UseFixedDepthSearch;		// Boolean indicating if search should go to a fixed depth
		public bool UseThreads;					// If search should be multithreaded
        public bool UseIterativeDeepening;		// If search should go to the highest depth in the allocated time
        public bool UseTranspositionTable;		// If the table of hashed evaluated positions should be used
		public bool ClearTableEveryMove;		// Clear transposition table after every move
		public bool EndlessSearching;			// Infinite time given to search for best move
		public bool UseBookMoves;				// Use moves stored in the book txt
        public int MaxBookPly = 10;				// Max num of moves for the book to be used
		public TextAsset Book; // Book txt file
        public PawnUpgrades PawnUpgradePieces; // The pieces a pawn can upgrade to, to include in the search
		public SearchDiagnostics Diagnostics;

		public void RequestAbortSearch() {
			requestAbortSearch?.Invoke();
		}
	}
}