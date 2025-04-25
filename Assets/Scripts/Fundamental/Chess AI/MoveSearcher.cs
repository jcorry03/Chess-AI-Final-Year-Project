namespace Chess {
	using System.Collections.Generic;
	using UnityEngine;
	using System;

	/*
	 A class to handle searching for the next best move
	 */
	public class MoveSearcher {

        // Diagnostic / Debugging variables
        public SearchDiagnostics Diagnostics;
        int numNodes;
        int numQNodes; // Quiescence nodes
        int numTableEvalsUsed;
        int numPruningCutoffs;
        System.Diagnostics.Stopwatch timer;

		// Constants
        const int positiveInfinity = 999999;
		const int negativeInfinity = -positiveInfinity;
        const int transpositionTableSize = 64000;
        const int mateInOneScore = 100000;

		TranspositionTable transpositionTable;
		MoveGenerator moveGenerator;
		Move currentBestMove; // The best move on current search iteration
		Move bestMove;
		int currentBestEval;  // The best evaluation score on current iteration
        int bestEval;
        int currentDepth;
        bool stopSearch; // Boolean that will abort mid-search
		Move invalidMove;
        Chessboard board;
        BotSettings settings;
        BoardEvaluator evaluator;
		MovePriorityHandler movePriorityOrderer;
        public event Action<Move> onSearchFinished;

		public MoveSearcher(Chessboard board, BotSettings settings) {
			this.board = board;
			this.settings = settings;
			transpositionTable = new TranspositionTable(board, transpositionTableSize);
            moveGenerator = new MoveGenerator ();
            movePriorityOrderer = new MovePriorityHandler(moveGenerator, transpositionTable);
			evaluator = new BoardEvaluator();
            invalidMove = Move.InvalidMove;
		}

		public void BeginSearch() {
			InitialiseDiagnostics();

			// Configure initial settings:
			currentDepth = 0;
			currentBestEval = bestEval = 0;
            currentBestMove = bestMove = Move.InvalidMove;
			transpositionTable.Enabled = settings.UseTranspositionTable;
			if (settings.ClearTableEveryMove) transpositionTable.ClearTable();
			moveGenerator.pawnUpgrades = settings.PawnUpgradePieces;
			Diagnostics = new SearchDiagnostics ();
            stopSearch = false;

            /* Searching with iterative deepening. Begins with depth 1, then 2, etc...
			 * This means the search can be exited at any time but will still return a useful result from most recent completed search.
			*/
            if (settings.UseIterativeDeepening) {
				int maxDepth = settings.UseFixedDepthSearch ? settings.Depth : int.MaxValue;

				for (int depth = 1; depth <= maxDepth; depth++) {
					FindBestMove(depth, 0, negativeInfinity, positiveInfinity);
					if (stopSearch) {
						break;
					} else {
						bestMove = currentBestMove;
						bestEval = currentBestEval;
                        currentDepth = depth;

                        Diagnostics.DepthReached = depth;
						Diagnostics.MoveName = bestMove.Name;
						Diagnostics.EvaluationScore = bestEval;
						Diagnostics.MoveValue = PGNConverter.NotationFromMove(ChessNotationHandler.GetFENFromBoard(board), bestMove);

						// Exit search if found a mate
						if (IsMateFromScore(bestEval) && !settings.EndlessSearching) {
							break;
						}
					}
				}
			// Without iterative deepening:
			} else {
                FindBestMove(settings.Depth, 0, negativeInfinity, positiveInfinity);
				bestMove = currentBestMove;
				bestEval = currentBestEval;

                Diagnostics.DepthReached = settings.Depth;
                Diagnostics.MoveName = bestMove.Name;
                Diagnostics.EvaluationScore = bestEval;
                Diagnostics.MoveValue = PGNConverter.NotationFromMove(ChessNotationHandler.GetFENFromBoard(board), bestMove);
            }

			onSearchFinished?.Invoke(bestMove);

			if (!settings.UseThreads) {
				LogDiagnostics();
			}
		}
		
		int FindBestMove(int depth, int plyFromStart, int alpha, int beta) {
			if (stopSearch) return 0;

			// If a move has been made
			if (plyFromStart > 0) {
				// Draw via repetition of moves
                if (board.HashPositionsLog.Contains(board.ZobristKey)) {
                    return 0;
				}

				/* If alpha can not be worse, and beta and can not be better, than a mate in current position then
				 * skip the position since a mate sequence was already found
				*/
				alpha = Math.Max(alpha, -mateInOneScore + plyFromStart);
				beta = Math.Min(beta, mateInOneScore - plyFromStart);
				if (alpha >= beta) return alpha;
			}

			/* Attempting to look up current position in the transposition table
			 * Can use the stored evaluation if the table contains the position searched to an equal or greater depth
			*/
			int tableValue = transpositionTable.LookupEvaluation(depth, plyFromStart, alpha, beta);
			if (tableValue != TranspositionTable.LookupFailed) {
				numTableEvalsUsed++;
				if (plyFromStart == 0) {
					// Get move from table
					currentBestMove = transpositionTable.GetStoredMove();
					// Get evaluation score from table
					currentBestEval = transpositionTable.Entries[transpositionTable.Index].value;
				}
				return tableValue;
			}

			if (depth == 0) {
				int evaluation = QuiescenceSearch(alpha, beta);
				return evaluation;
			}

			// Generate list of all moves and then re-order them by priority / how good the moves are
			List<Move> moves = moveGenerator.GenerateMoves (board);
			movePriorityOrderer.EvaluateAndSortMoves (board, moves, settings.UseTranspositionTable);

			// If there are no possible moves then return checkmate or stalemate
			if (moves.Count == 0) {
				if (moveGenerator.InCheck())
					return -(mateInOneScore - plyFromStart); // Checkmate
				else
					return 0; // Stalemate
			}

			int evalType = TranspositionTable.UpperBound;
			Move currentPositionBestMove = invalidMove;

			// Loop through all possible moves
			for (int i = 0; i < moves.Count; i++) {
				board.DoMove(moves[i], isTempMove : true);
				int eval = -FindBestMove(depth - 1, plyFromStart + 1, -beta, -alpha); // Evaluate the move
				board.UndoMove(moves[i], inTempMove : true);
				numNodes++;

				// Opponent won't let this board position happen. So skip/prune the remaining moves:
				if (eval >= beta) {
					numPruningCutoffs++;
                    // Store the evaluation in the table so that the work is not wasted
                    transpositionTable.StoreEvaluation(depth, plyFromStart, beta, TranspositionTable.LowerBound, moves[i]);
                    return beta;
				}

				// A better move is found:
				if (eval > alpha) {
                    alpha = eval;
                    evalType = TranspositionTable.Exact;
                    currentPositionBestMove = moves[i];
                    if (plyFromStart == 0) {
						currentBestEval = eval;
						currentBestMove = moves[i];
                    }
				}
			}
			// Store evaluated search to save workload on future searches
			transpositionTable.StoreEvaluation(depth, plyFromStart, alpha, evalType, currentPositionBestMove);

			return alpha;

		}

		// Search capture moves until a quiet position is found (no immediate threats)
		int QuiescenceSearch (int alpha, int beta) {
			/* 
			 * First evaluate without capturing anything to prevent moves that result in bad captures
			 * when a better alternative non-capturing move can be played, that would lead into better captures
			*/
			int evaluation = evaluator.EvaluatePosition(board);
			Diagnostics.PositionsEvaluated++;
			
			if (beta <= evaluation) return beta;
			if (alpha < evaluation) alpha = evaluation;

			List<Move> moves = moveGenerator.GenerateMoves(board, false);
			movePriorityOrderer.EvaluateAndSortMoves(board, moves, false);
			for (int i = 0; i < moves.Count; i++) {
				board.DoMove(moves[i], true);
				evaluation = -QuiescenceSearch(-beta, -alpha);
				board.UndoMove(moves[i], true);
				numQNodes++;

				if (beta <= evaluation) {
					numPruningCutoffs++;
					return beta;
				}
				if (alpha < evaluation) alpha = evaluation;
			}

			return alpha;
		}

		/*
		 Number of individual moves needed for a mate
		 */
        public static int PlyToMateFromScore(int score) {
            return mateInOneScore - Math.Abs(score);
        }

		/*
		 Determines if the score given means the board position is a mate
		 */
        public static bool IsMateFromScore(int score) {
			return Math.Abs(score) > mateInOneScore - 1000; // 1000 = Maximum mate depth
		}

		/*
		 Stops the current search
		 */
        public void AbortSearch() {
            stopSearch = true;
        }

		/*
		 Writes search information to debug console
		 */
        void LogDiagnostics() {
            if (IsMateFromScore(currentBestEval)) {
                int numMovesToMate = (int) Math.Ceiling(PlyToMateFromScore(currentBestEval) / 2.0);
                string playerWithMateMove = (currentBestEval * ((board.IsWhiteTurn) ? 1 : -1) < 0) ? "Black" : "White";
				// Log player that can mate
                Debug.Log($"{playerWithMateMove} no. of moves to mate: {numMovesToMate}");
            }

			// Log current best move with its evaluation score and time taken to calculate:
            Debug.Log($"Best move:{currentBestMove.Name} Evaluation:{currentBestEval} Time taken:{timer.ElapsedMilliseconds} ms");
			// Log Nodes & Q-Nodes searched with amount of alpha-beta pruning cutoffs and num of stored scores used:
			Debug.Log($"Nodes:{numNodes} Q-Nodes:{numQNodes} Cutoffs:{numPruningCutoffs} Transposition table evals used:{numTableEvalsUsed}");
		}

		void InitialiseDiagnostics() {
			numTableEvalsUsed = 0;
			numPruningCutoffs = 0;
			numNodes = 0;
            numQNodes = 0;
			timer = System.Diagnostics.Stopwatch.StartNew();
        }

	}

}