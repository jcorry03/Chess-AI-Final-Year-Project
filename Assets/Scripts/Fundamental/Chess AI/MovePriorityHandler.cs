using System.Collections.Generic;

namespace Chess {
	/*
	 * A class for handling the ordering of potential moves, so that better moves are at the front of the list
	 */
	public class MovePriorityHandler {

		int[] moveScores;
		const int maxMoveCount = 218;
		const int squareDefendedByPawnPenalty = 350;
		const int capturedPieceMultiplier = 10; // Used to make low quality captures (a queen taking a pawn) rank above non-captures
        MoveGenerator moveGenerator;
		TranspositionTable transpositionTable;
		Move invalidMove;

		public MovePriorityHandler(MoveGenerator moveGenerator, TranspositionTable transpositionTable) {
			moveScores = new int[maxMoveCount];
			this.moveGenerator = moveGenerator;
			this.transpositionTable = transpositionTable;
			invalidMove = Move.InvalidMove;
		}

		/*
		 * Calculates scores for each move depending on outcomes such as captures
		 * Returns the sorted list of moves based on their scores
		 */
		public void EvaluateAndSortMoves(Chessboard board, List<Move> moves, bool useTranspositionTable) {
			Move hashMove = invalidMove;
			if (useTranspositionTable) {
				hashMove = transpositionTable.GetStoredMove();
			}

			for (int i = 0; i < moves.Count; i++) {
				int score = 0;
				int movingPieceType = Piece.GetType(board.Square[moves[i].Start]);
				int capturePieceType = Piece.GetType(board.Square[moves[i].Target]);
				int flag = moves[i].MoveFlag;

				if (capturePieceType != Piece.None) {
					// Attempt taking the most valuable opponent piece with least valuable player pieces first
					score = capturedPieceMultiplier * GetPieceValue(capturePieceType) - GetPieceValue(movingPieceType);
				}

				if (movingPieceType == Piece.Pawn) {
					// Check for pawn promotions
					if (flag == Move.Flag.QueenUpgrade) {
						score += BoardEvaluator.queenValue;
					} else if (flag == Move.Flag.KnightUpgrade) {
						score += BoardEvaluator.knightValue;
					} else if (flag == Move.Flag.RookUpgrade) {
						score += BoardEvaluator.rookValue;
					} else if (flag == Move.Flag.BishopUpgrade) {
						score += BoardEvaluator.bishopValue;
					}
				} else {
					// Penalise moving a piece to a square defended by opponent pawn
					if (BoardCoordinateUtility.BitboardHasSquare(moveGenerator.OpponentPawnAttackMap, moves[i].Target)) {
						score -= squareDefendedByPawnPenalty;
					}
				}

				// Check if move is in the transposition table
				if (Move.IsEqual(moves[i], hashMove)) {
					score += 10000;
				}

				moveScores[i] = score;
			}

			SortMovesList(moves);
		}

		/*
		 Returns the material value of a piece
		 */
		static int GetPieceValue (int pieceType) {
			switch (pieceType) {
				case Piece.Queen:
					return BoardEvaluator.queenValue;
				case Piece.Rook:
					return BoardEvaluator.rookValue;
				case Piece.Knight:
					return BoardEvaluator.knightValue;
				case Piece.Bishop:
					return BoardEvaluator.bishopValue;
				case Piece.Pawn:
					return BoardEvaluator.pawnValue;
				default:
					return 0;
			}
		}

       /*
        * Sorts the list of moves based on their scores
        */

        void SortMovesList(List<Move> moves) {
			for (int i = 0; i < moves.Count - 1; i++) {
				for (int j = i + 1; j > 0; j--) {
					int swapIndex = j - 1;
					if (moveScores[swapIndex] < moveScores[j]) {
						(moves[j], moves[swapIndex]) = (moves[swapIndex], moves[j]);
						(moveScores[j], moveScores[swapIndex]) = (moveScores[swapIndex], moveScores[j]);
					}
				}
			}
		}
	}
}