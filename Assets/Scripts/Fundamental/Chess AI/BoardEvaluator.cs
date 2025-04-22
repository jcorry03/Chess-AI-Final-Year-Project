using System;

namespace Chess {
	/*
	 * This class handles evaluating the board's position
	 * These functions help the AI with determining if a move will result in a winning/losing position
	 */
	public class BoardEvaluator {

		// Piece/Material Weights:
		public const int pawnValue = 100;
		public const int knightValue = 300;
		public const int bishopValue = 320;
		public const int rookValue = 500;
		public const int queenValue = 900;

		const float endgameMaterialStart = rookValue * 2 + bishopValue + knightValue;
		Chessboard board;

		/* Evaluation of the current board position
		 * Position assumed to be quiet (no captures available that can significantly affect the evaluation)
		 * Result is perspective of current player's turn (+ current player has advantage, - disadvantage)
		*/
		public int EvaluatePosition(Chessboard board) {
			this.board = board;
			int whiteScore = 0;
			int whiteMaterial = TotalMaterialValue(Chessboard.White);
            int whiteMaterialNoPawns = whiteMaterial - board.Pawns[Chessboard.White].Count * pawnValue;
            float whiteEndgamePhaseWeight = EndgamePhaseWeight(whiteMaterialNoPawns);

            int blackScore = 0;
            int blackMaterial = TotalMaterialValue(Chessboard.Black);
            int blackMaterialNoPawns = blackMaterial - board.Pawns[Chessboard.Black].Count * pawnValue;
            float blackEndgamePhaseWeight = EndgamePhaseWeight(blackMaterialNoPawns);

            whiteScore += whiteMaterial;
			whiteScore += MopupEvaluation(Chessboard.White, Chessboard.Black, whiteMaterial, blackMaterial, blackEndgamePhaseWeight);
			blackScore += blackMaterial;
			blackScore += MopupEvaluation(Chessboard.Black, Chessboard.White, blackMaterial, whiteMaterial, whiteEndgamePhaseWeight);
            whiteScore += EvaluateHeatmaps(Chessboard.White, blackEndgamePhaseWeight);
			blackScore += EvaluateHeatmaps(Chessboard.Black, whiteEndgamePhaseWeight);

			int evalScore = whiteScore - blackScore;
			int perspective = board.IsWhiteTurn ? 1 : -1; // Make final evaluation +/- depending on player turn
			return evalScore * perspective;
		}

		float EndgamePhaseWeight(int materialNoPawns) {
			const float multiplier = 1 / endgameMaterialStart;
			return 1 - Math.Min(1, materialNoPawns * multiplier);
		}

        /*
		 Mop-up Evaluation to be applied at late endgame positions without any pawns
		 */
        int MopupEvaluation(int playerIndex, int opponentIndex, int playerMaterial, int opponentMaterial, float endgameWeight) {
			int score = 0;
			if (playerMaterial > opponentMaterial + pawnValue * 2 && endgameWeight > 0) {
				int playerKingSquare = board.KingSquare[playerIndex];
				int opponentKingSquare = board.KingSquare[opponentIndex];
				score += MoveInfo.CentreManhattanDistance[opponentKingSquare] * 10;
				// use ortho distance to promote direct opposition
				score += (14 - MoveInfo.RookDistToSquare(playerKingSquare, opponentKingSquare)) * 4;

				return (int) (score * endgameWeight);
			}
			return 0;
		}

		/*
		 Sums the total material value for a player
		 */
		int TotalMaterialValue(int colourIndex) {
			int material = 0;
			material += board.Pawns[colourIndex].Count * pawnValue;
			material += board.Bishops[colourIndex].Count * bishopValue;
			material += board.Knights[colourIndex].Count * knightValue;
            material += board.Rooks[colourIndex].Count * rookValue;
			material += board.Queens[colourIndex].Count * queenValue;

			return material;
		}

		/*
		 Evaluates the location of all a player's pieces on the board and returns a score
		 */
		int EvaluateHeatmaps(int colourIndex, float endgamePhaseWeight) {
			int evalScore = 0;
			bool isWhite = colourIndex == Chessboard.White;

			// Evaluate all piece locations
			evalScore += EvaluatePieceHeatmap(PieceHeatmaps.pawns, board.Pawns[colourIndex], isWhite);
			evalScore += EvaluatePieceHeatmap(PieceHeatmaps.rooks, board.Rooks[colourIndex], isWhite);
			evalScore += EvaluatePieceHeatmap(PieceHeatmaps.knights, board.Knights[colourIndex], isWhite);
			evalScore += EvaluatePieceHeatmap(PieceHeatmaps.bishops, board.Bishops[colourIndex], isWhite);
			evalScore += EvaluatePieceHeatmap(PieceHeatmaps.queens, board.Queens[colourIndex], isWhite);
			int kingEarlyGame = PieceHeatmaps.GetTableValue(PieceHeatmaps.kingMiddle, board.KingSquare[colourIndex], isWhite);
			evalScore += (int) (kingEarlyGame * (1 - endgamePhaseWeight));

			return evalScore;
		}

        /*
         Retrieves a score for each piece's location on the board from a precomputed table/heatmap of values
		 Returns the total sum of these scores
         */
        static int EvaluatePieceHeatmap(int[] table, PieceList pieceList, bool isWhite) {
			int evalScore = 0;
			for (int i = 0; i < pieceList.Count; i++) {
				evalScore += PieceHeatmaps.GetTableValue(table, pieceList[i], isWhite); // Read the value from the heatmap and add to score
			}
			return evalScore;
		}
	}
}