using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Chess.Game
{
    /*
	 A class for managing the chess game mechanics
	 */
    public class GameManager : MonoBehaviour
    {
        // Enum storing the player types
        public enum PlayerType { Human, AI }
        // Enum to store the possible outcomes of the game
        public enum PlayState { WhiteMated, BlackMated, InsufficientMaterialDraw, RepetitionDraw, FiftyMoveDraw, StalemateDraw, OnGoing }

        // Events and UI:
        public event Action onBoardLoaded;
        public event Action<Move> onMoveMade;
        public TMPro.TMP_Text DiagnosticsUI;
        public TMPro.TMP_Text ResultUI;
        BoardUIManager boardUI;

        // Custom positions:
        public bool loadCustomPosition;
        public string customPosition = "1rbq1r1k/2pp2pp/p1n3p1/2b1p3/R3P3/1BP2N2/1P3PPP/1NBQ1RK1 w - - 0 1";

        // Player info:
        public PlayerType whitePlayerType;
        public PlayerType blackPlayerType;
        Player whitePlayer;
        Player blackPlayer;
        Player playerToMove;
        public BotSettings AISettings;

        // Board info & logs:
        PlayState result;
        List<Move> chessMovesLog;
        public Chessboard Board { get; private set; }
        Chessboard tempBoard; // Copy of board for AI search

        void Start() {
            // Initialise variables:
            boardUI = FindObjectOfType<BoardUIManager>();
            chessMovesLog = new List<Move>();
            Board = new Chessboard();
            tempBoard = new Chessboard();
            AISettings.Diagnostics = new SearchDiagnostics();

            // Start game
            NewGame(whitePlayerType, blackPlayerType);
        }

        // Updates diagnostics and player turn
        void Update() {
            if (result == PlayState.OnGoing) {
                LogAIDiagnostics();
                playerToMove.Update();
            }

        }

        // Performs move on chessboard
        void OnMoveChosen(Move move) {
            bool animateMove = playerToMove is BotPlayer; // Animates AI moves

            // Complete move:
            Board.DoMove(move);
            tempBoard.DoMove(move);
            chessMovesLog.Add(move);
            onMoveMade?.Invoke(move);
            boardUI.OnMoveMade(Board, move, animateMove);

            // Next player turn
            ManagePlayerTurn();
        }

        // Starts new game with human playing as white
        public void NewGame(bool humanPlaysWhite) {
            boardUI.SetPerspective(humanPlaysWhite);
            NewGame(humanPlaysWhite ? PlayerType.Human : PlayerType.AI, (humanPlaysWhite) ? PlayerType.AI : PlayerType.Human);
        }

        // Starts new game with AI playing against itself
        public void NewAIGame() {
            boardUI.SetPerspective(true);
            NewGame(PlayerType.AI, PlayerType.AI);
        }

        // Starts new game
        void NewGame(PlayerType whitePlayerType, PlayerType blackPlayerType) {
            chessMovesLog.Clear(); // Clear game history
            if (loadCustomPosition) {
                // Load custom FEN
                Board.LoadBoardPosition(customPosition);
                tempBoard.LoadBoardPosition(customPosition);
            }
            else {
                // Load default starting board
                Board.LoadStartBoardPosition();
                tempBoard.LoadStartBoardPosition();
            }
            // Update UI:
            onBoardLoaded?.Invoke();
            boardUI.UpdateAllPositions(Board);
            boardUI.ResetSquares();

            // Initialise players:
            InitPlayer(ref whitePlayer, whitePlayerType);
            InitPlayer(ref blackPlayer, blackPlayerType);

            result = PlayState.OnGoing;
            PrintResult(result);
            ManagePlayerTurn();
        }

        // Writes AI diagnostics onto UI
        void LogAIDiagnostics() {
            string diagnosticText = "";
            string evaluationText = "";
            SearchDiagnostics diagnostics = AISettings.Diagnostics;

            // Update evaluation text:
            if (diagnostics.IsBookMove) {
                evaluationText = "Book";
            }
            else {
                float displayEval = diagnostics.EvaluationScore / 100f; // Convert evaluation to more understandable units

                // Flip sign of score if it is opponent's move
                if (playerToMove is BotPlayer && !Board.IsWhiteTurn)
                    displayEval = -displayEval;

                evaluationText = ($"{displayEval:00.00}").Replace(",", "."); // Format text

                // If there is a mate move possible, display on UI:
                if (MoveSearcher.IsMateFromScore(diagnostics.EvaluationScore))
                    evaluationText = $"mate in {MoveSearcher.PlyToMateFromScore(diagnostics.EvaluationScore)} ply";
            }

            // Add search diagnostics and update UI:
            diagnosticText += $"<color=#{ColorUtility.ToHtmlStringRGB(UnityEngine.Color.green)}>Depth: {diagnostics.DepthReached}";
            diagnosticText += $"\n<color=#{ColorUtility.ToHtmlStringRGB(UnityEngine.Color.red)}>Move: {diagnostics.MoveValue}";
            diagnosticText += $"\n<color=#{ColorUtility.ToHtmlStringRGB(UnityEngine.Color.cyan)}>Eval: {evaluationText}";
            DiagnosticsUI.text = diagnosticText;
        }

        // Exits the application (in editor or external app)
        public void QuitGame() {
#if UNITY_STANDALONE
            Application.Quit();
#endif
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        // Begins the turn of the next player to move
        void ManagePlayerTurn() {
            result = GetPlayState();
            PrintResult(result);

            if (result == PlayState.OnGoing) {
                playerToMove = Board.IsWhiteTurn ? whitePlayer : blackPlayer;
                playerToMove.ManageTurn();

            }
        }

        // Writes the final result to the UI
        void PrintResult(PlayState result) {
            float resultInfoTextSize = ResultUI.fontSize * 0.75f;
            string resultInfoFormat = $"<color=#{ColorUtility.ToHtmlStringRGB(UnityEngine.Color.magenta)}> <size={resultInfoTextSize}>";

            if (result == PlayState.OnGoing)
                ResultUI.text = ""; // Game still in play
            else if (result == PlayState.WhiteMated || result == PlayState.BlackMated)
                // Game won
                ResultUI.text = "Checkmate!";
            else if (result == PlayState.StalemateDraw) {
                // Draw via stalemate:
                ResultUI.text = "Draw";
                ResultUI.text += resultInfoFormat + "\n(Stalemate)";
            }
            else if (result == PlayState.RepetitionDraw) {
                // Draw via repeated moves:
                ResultUI.text = "Draw";
                ResultUI.text += resultInfoFormat + "\n(3-Fold Repetition)";
            }
            else if (result == PlayState.FiftyMoveDraw) {
                // Draw via the 50 move rule:
                ResultUI.text = "Draw";
                ResultUI.text += resultInfoFormat + "\n(Fifty Move Rule)";
            }
            else if (result == PlayState.InsufficientMaterialDraw) {
                // Draw via insufficient material:
                ResultUI.text = "Draw";
                ResultUI.text += resultInfoFormat + "\n(Insufficient Material)";
            }
        }

        // Returns the current game state
        PlayState GetPlayState() {
            MoveGenerator moveGenerator = new MoveGenerator();
            List<Move> moves = moveGenerator.GenerateMoves(Board);

            // Identify mate & stalemate:
            if (moves.Count == 0) {
                // Mate:
                if (moveGenerator.InCheck())
                    return Board.IsWhiteTurn ? PlayState.WhiteMated : PlayState.BlackMated;
                // Stalemate:
                return PlayState.StalemateDraw;
            }

            // 50 move rule:
            if (Board.FiftyMoveCount >= 100)
                return PlayState.FiftyMoveDraw;

            // 3-Fold Repetition:
            int repetitions = Board.HashPositionsLog.Count(x => x == Board.ZobristKey);
            if (repetitions == 3)
                return PlayState.RepetitionDraw;

            // Identify insufficient material:
            int totalPawns = Board.Pawns[Chessboard.White].Count + Board.Pawns[Chessboard.Black].Count;
            int totalKnights = Board.Knights[Chessboard.White].Count + Board.Knights[Chessboard.Black].Count;
            int totalBishops = Board.Bishops[Chessboard.White].Count + Board.Bishops[Chessboard.Black].Count;
            int totalRooks = Board.Rooks[Chessboard.White].Count + Board.Rooks[Chessboard.Black].Count;
            int totalQueens = Board.Queens[Chessboard.White].Count + Board.Queens[Chessboard.Black].Count;
            if (totalPawns + totalRooks + totalQueens == 0) {
                if (totalKnights == 1 || totalBishops == 1)
                    return PlayState.InsufficientMaterialDraw;
            }

            return PlayState.OnGoing; // Game still in play
        }

        // Initialises a player
        void InitPlayer(ref Player player, PlayerType playerType) {
            if (player != null)
                player.onMoveChosen -= OnMoveChosen;
            if (playerType == PlayerType.Human) player = new RealPlayer(Board);
            else player = new BotPlayer(tempBoard, AISettings);
            player.onMoveChosen += OnMoveChosen;
        }
    }
}