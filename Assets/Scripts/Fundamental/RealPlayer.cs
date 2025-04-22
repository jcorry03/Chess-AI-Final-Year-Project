using System.Collections.Generic;
using UnityEngine;

namespace Chess.Game
{
    public class RealPlayer : Player
    {

        // Enum for the state of a move
        public enum MoveState
        {
            None,
            PieceSelected,
            DraggingPiece
        }

        // UI:
        BoardUIManager boardUI;
        Camera cam;

        // Board & Move info:
        MoveState moveState;
        ChessCoordinate selectedCoord;
        Chessboard board;

        public RealPlayer(Chessboard board) {
            cam = Camera.main;
            boardUI = GameObject.FindObjectOfType<BoardUIManager>();
            this.board = board;
        }

        public override void ManageTurn() { }

        public override void Update() {
            ManageMouseInput();
        }

        // Manages the type of user mouse input
        void ManageMouseInput() {
            // Get mouse position
            Vector2 mousePos = cam.ScreenToWorldPoint(Input.mousePosition);

            // Identify type of input:
            switch (moveState) {
                case MoveState.None:
                    ManageSelection(mousePos);
                    break;
                case MoveState.PieceSelected:
                    ManageSquareClicked(mousePos);
                    break;
                case MoveState.DraggingPiece:
                    ManageDraggingPiece(mousePos);
                    break;
            }
        }

        // Handles a square being clicked on the board
        void ManageSquareClicked(Vector2 mousePos) {
            // Try place piece if the board is clicked:
            if (Input.GetMouseButton(0))
                ManagePlacement(mousePos);
        }

        // Handles a piece being dragged
        void ManageDraggingPiece(Vector2 mousePos) {
            // Move piece on UI
            boardUI.MovePieceToMouse(selectedCoord, mousePos);

            // Try place piece when mouse button released:
            if (Input.GetMouseButtonUp(0))
                ManagePlacement(mousePos);
        }

        // Determines if a placement is valid and makes the move if so
        void ManagePlacement(Vector2 mousePos) {
            ChessCoordinate target;

            if (boardUI.TryGetSquare(mousePos, out target)) {
                // Check if target is invalid (selected same square twice)
                if (target.Equals(selectedCoord)) {
                    // Reset position and state:
                    boardUI.ResetPiecePos(selectedCoord);
                    if (moveState == MoveState.DraggingPiece) {
                        moveState = MoveState.PieceSelected;
                    }
                    else {
                        moveState = MoveState.None;
                        boardUI.DeselectSquare(selectedCoord);
                    }

                }
                else {
                    // Check if target square is invalid (occupied by own pieces)
                    int targetIndex = BoardCoordinateUtility.IndexFromCoord(target.fileIndex, target.rankIndex);
                    if (Piece.IsColour(board.Square[targetIndex], board.ColourWithTurn) && board.Square[targetIndex] != 0) {
                        ResetSelection();
                        ManageSelection(mousePos);
                    }
                    else {
                        // Attempt to move the piece
                        CheckValidMove(selectedCoord, target);
                    }
                }

            }
            else {
                ResetSelection();
            }

        }

        // Resets the dragged/selected pieces
        void ResetSelection() {
            if (moveState != MoveState.None) {
                moveState = MoveState.None;
                boardUI.DeselectSquare(selectedCoord);
                boardUI.ResetPiecePos(selectedCoord);
            }
        }

        // Checks if move is valid and makes the move
        void CheckValidMove(ChessCoordinate startSquare, ChessCoordinate targetSquare) {
            int startIdx = BoardCoordinateUtility.IndexFromCoord(startSquare);
            int endIdx = BoardCoordinateUtility.IndexFromCoord(targetSquare);
            Move move = new Move();
            bool isValid = false;
            bool knightUpgrade = Input.GetKey(KeyCode.LeftAlt);
            MoveGenerator moveGenerator = new MoveGenerator();
            List<Move> validMoves = moveGenerator.GenerateMoves(board); // Get all valid moves

            // Check that the move is valid:
            for (int i = 0; i < validMoves.Count; i++) {
                Move validMove = validMoves[i];

                if (validMove.Start == startIdx && validMove.Target == endIdx) {
                    if (validMove.IsUpgrade) {
                        if ((validMove.MoveFlag == Move.Flag.QueenUpgrade && knightUpgrade) || (validMove.MoveFlag != Move.Flag.QueenUpgrade && !knightUpgrade)) {
                            continue;
                        }
                    }
                    isValid = true;
                    move = validMove;
                    break;
                }
            }

            // Make move if was valid
            if (isValid) {
                PickMove(move);
                moveState = MoveState.None;
            }
            else {
                ResetSelection();
            }
        }

        // Handles selecting clicked pieces
        void ManageSelection(Vector2 mousePos) {
            if (Input.GetMouseButtonDown(0)) {
                if (boardUI.TryGetSquare(mousePos, out selectedCoord)) {
                    int i = BoardCoordinateUtility.IndexFromCoord(selectedCoord); // Square index

                    if (Piece.IsColour(board.Square[i], board.ColourWithTurn)) {
                        // Select piece:
                        boardUI.HighlightMoves(board, selectedCoord);
                        boardUI.SelectSquare(selectedCoord);
                        moveState = MoveState.DraggingPiece;
                    }
                }
            }
        }
    }
}