using UnityEngine.SocialPlatforms.Impl;

namespace Chess
{
    /*
	 * Class that represents a transposition table
	 * Stores hashes (zobrist keys) of chess positions/evaluations, to be looked up later
	 */
    public class TranspositionTable
    {

        public const int LookupFailed = int.MinValue;
        public const int Exact = 0; // The value for this position is the exact evaluation
        public const int LowerBound = 1; // A better move could exist as the search cuts off when a move is 'too' good, so the stored value is the lower bound of actual value
        public const int UpperBound = 2; // No move found was better than what the player can get from doing a different move earlier on, this results in upper bound of the evaluation
        public Entry[] Entries; // All table entries
        public bool Enabled = true; // Boolean to disable use of table
        readonly ulong size;
        Chessboard board;

        public TranspositionTable(Chessboard board, int size) {
            this.board = board;
            this.size = (ulong)size;
            Entries = new Entry[size];
        }

        public ulong Index {
            get { return board.ZobristKey % size; }
        }

        // Clears all entries in the table
        public void ClearTable() {
            for (int i = 0; i < Entries.Length; i++)
                Entries[i] = new Entry();
        }

        public Move GetStoredMove() {
            return Entries[Index].move;
        }

        // Attempts to lookup an evaluation in the table
        public int LookupEvaluation(int depth, int plyFromRoot, int alpha, int beta) {
            if (!Enabled) return LookupFailed;
            Entry entry = Entries[Index];

            if (entry.key == board.ZobristKey) {
                // Only use stored evaluation if it has been searched to at least the same depth as would be searched now
                if (entry.depth >= depth) {
                    int correctedScore = RetrievedMateScore(entry.value, plyFromRoot);
                    // We have stored the exact evaluation for this position, so return it
                    if (entry.nodeType == Exact) {
                        return correctedScore;
                    }
                    // We have stored the upper bound of the eval for this position. If it's less than alpha then we don't need to
                    // search the moves in this position as they are not of interest, otherwise we will have to search to find the exact value
                    if (entry.nodeType == UpperBound && correctedScore <= alpha) {
                        return correctedScore;
                    }
                    // We have stored the lower bound of the eval for this position. Only return if it causes a beta cut-off.
                    if (entry.nodeType == LowerBound && correctedScore >= beta) {
                        return correctedScore;
                    }
                }
            }
            // No entry found
            return LookupFailed;
        }

        // Stores an evaluation in the table
        public void StoreEvaluation(int depth, int numPlySearched, int eval, int evalType, Move move) {
            if (!Enabled) return;

            // Mate score:
            if (MoveSearcher.IsMateFromScore(eval)) {
                int sign = System.Math.Sign(eval);
                eval = eval * sign + numPlySearched * sign;
            }

            Entry entry = new Entry(board.ZobristKey, eval, (byte)depth, (byte)evalType, move);
            Entries[Index] = entry;
        }

        // Score for being in mate
        int RetrievedMateScore(int score, int numPlySearched) {
            if (MoveSearcher.IsMateFromScore(score)) {
                int sign = System.Math.Sign(score);
                return (score * sign - numPlySearched) * sign;
            }
            return score;
        }

        // Struct for storing a transposition table entry
        public struct Entry
        {

            public readonly ulong key;
            public readonly int value;
            public readonly Move move;
            public readonly byte depth;
            public readonly byte nodeType;

            public Entry(ulong key, int value, byte depth, byte nodeType, Move move) {
                this.key = key; // Hash
                this.value = value; // Eval
                this.depth = depth; // No. ply searched ahead from position
                this.nodeType = nodeType;
                this.move = move;
            }
        }
    }
}