using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Chess.Game
{
    /*
     * A class for handling the UI board components
     */
    public class BoardUIManager : MonoBehaviour
    {
        public BoardTheme boardTheme;
        public PieceTheme pieceTheme;
        SpriteRenderer[,] spriteRenderers;
        MeshRenderer[,] squareRenderers;
        MoveGenerator moveGenerator;
        Move lastMove;    // Stores the last move made
        bool whiteIsBottom = true; // White pieces are at bottom of chessboard

        // Depth of pieces on Z-Axis
        const float PieceDepth = -0.1f;
        const float DraggedPieceDepth = -0.3f; // Dragged pieces appear closer

        void Awake() {
            moveGenerator = new MoveGenerator();
            CreateBoardUI();
        }

        // Highlights squares that the selected piece can move to
        public void HighlightMoves(Chessboard board, ChessCoordinate start) {
            List<Move> moves = moveGenerator.GenerateMoves(board);

            for (int i = 0; i < moves.Count; i++) {
                Move move = moves[i];

                // Filter only moves from selected square
                if (move.Start == BoardCoordinateUtility.IndexFromCoord(start)) {
                    // Get target square
                    ChessCoordinate coord = BoardCoordinateUtility.CoordFromIndex(move.Target);
                    // Highlight square
                    SetSquareColour(coord, boardTheme.LightSquares.ValidSquares, boardTheme.DarkSquares.ValidSquares);
                }
            }
        }

        // Moves a dragged piece sprite with the mouse
        public void MovePieceToMouse(ChessCoordinate pieceCoord, Vector2 mouseVec) {
            spriteRenderers[pieceCoord.fileIndex, pieceCoord.rankIndex].transform.position = new Vector3(mouseVec.x, mouseVec.y, DraggedPieceDepth);
        }

        // Move a piece back to its original position
        public void ResetPiecePos(ChessCoordinate pieceCoord) {
            Vector3 pos = PositionFromCoord(pieceCoord.fileIndex, pieceCoord.rankIndex, PieceDepth);
            spriteRenderers[pieceCoord.fileIndex, pieceCoord.rankIndex].transform.position = pos;
        }

        // Selects the square at a coordinate
        public void SelectSquare(ChessCoordinate coord) {
            // Highlight square
            SetSquareColour(coord, boardTheme.LightSquares.Selected, boardTheme.DarkSquares.Selected);
        }

        // Deselects the selected square
        public void DeselectSquare(ChessCoordinate coord) {
            ResetSquares();
        }

        // Attempts to select the square on the mouse
        public bool TryGetSquare(Vector2 mouseVec, out ChessCoordinate selectedCoord) {
            // File / Rank of mouse pos
            int rank = (int)(mouseVec.y + 4);
            int file = (int)(mouseVec.x + 4);

            // Recalculate file/rank if white not at bottom:
            if (!whiteIsBottom) {
                file = 7 - file;
                rank = 7 - rank;
            }

            // Select square
            selectedCoord = new ChessCoordinate(file, rank);
            return file >= 0 && file < 8 && rank >= 0 && rank < 8; // Return success/fail
        }

        // Updates the position of all pieces on board
        public void UpdateAllPositions(Chessboard board) {
            for (int rank = 0; rank < 8; rank++) {
                for (int file = 0; file < 8; file++) {
                    // Coord of piece
                    ChessCoordinate coord = new ChessCoordinate(file, rank);
                    // Piece
                    int piece = board.Square[BoardCoordinateUtility.IndexFromCoord(coord.fileIndex, coord.rankIndex)];

                    // Get sprite and transform
                    spriteRenderers[file, rank].sprite = pieceTheme.GetPieceSprite(piece);
                    spriteRenderers[file, rank].transform.position = PositionFromCoord(file, rank, PieceDepth);
                }
            }

        }

        // Begin animation if necessary and refresh board
        public void OnMoveMade(Chessboard board, Move move, bool animate = false) {
            lastMove = move;
            if (animate) {
                // Start animation
                StartCoroutine(AnimateMove(move, board));
            }
            else {
                // Refresh
                UpdateAllPositions(board);
                ResetSquares();
            }
        }

        // Animates a chess move
        IEnumerator AnimateMove(Move move, Chessboard board) {
            const float animationDuration = 0.15f; // Duration of animation (seconds)
            float t = 0; // time in seconds

            ChessCoordinate start = BoardCoordinateUtility.CoordFromIndex(move.Start);
            ChessCoordinate target = BoardCoordinateUtility.CoordFromIndex(move.Target);
            Transform pieceTransform = spriteRenderers[start.fileIndex, start.rankIndex].transform;
            // Start/end locations in screen coords
            Vector3 startLoc = PositionFromCoord(start);
            Vector3 targetLoc = PositionFromCoord(target);

            // Highlight start square
            SetSquareColour(BoardCoordinateUtility.CoordFromIndex(move.Start), boardTheme.LightSquares.StartSquareHighlight, boardTheme.DarkSquares.StartSquareHighlight);

            // Move piece sprite over time:
            while (t <= 1) {
                yield return null;
                t += Time.deltaTime * 1 / animationDuration; // Increment time
                pieceTransform.position = Vector3.Lerp(startLoc, targetLoc, t); // Move piece across straight line to target
            }

            // Refresh board
            UpdateAllPositions(board);
            ResetSquares();
            pieceTransform.position = startLoc;
        }

        // Highlights the start and end squares of a move
        void HighlightMoveSquares(Move move) {
            SetSquareColour(BoardCoordinateUtility.CoordFromIndex(move.Start), boardTheme.LightSquares.StartSquareHighlight, boardTheme.DarkSquares.StartSquareHighlight);
            SetSquareColour(BoardCoordinateUtility.CoordFromIndex(move.Target), boardTheme.LightSquares.TargetSquareHighlight, boardTheme.DarkSquares.TargetSquareHighlight);
        }

        // Initialises the board's UI
        void CreateBoardUI() {
            squareRenderers = new MeshRenderer[8, 8];
            spriteRenderers = new SpriteRenderer[8, 8];
            Shader squareShader = Shader.Find("Unlit/Color");

            // Loop through squares
            for (int rank = 0; rank < 8; rank++) {
                for (int file = 0; file < 8; file++) {
                    // Square UI:
                    Transform square = GameObject.CreatePrimitive(PrimitiveType.Quad).transform;
                    square.parent = transform;
                    square.position = PositionFromCoord(file, rank, 0);
                    square.name = BoardCoordinateUtility.SquareNameFromCoord(file, rank);
                    Material sqMaterial = new Material(squareShader);
                    // Draw squares
                    squareRenderers[file, rank] = square.gameObject.GetComponent<MeshRenderer>();
                    squareRenderers[file, rank].material = sqMaterial;

                    // Add piece sprite onto square:
                    SpriteRenderer spriteRenderer = new GameObject("Piece").AddComponent<SpriteRenderer>();
                    spriteRenderer.transform.parent = square;
                    spriteRenderer.transform.position = PositionFromCoord(file, rank, PieceDepth);
                    spriteRenderer.transform.localScale = Vector3.one * 100 / (2000 / 6f);
                    spriteRenderers[file, rank] = spriteRenderer;
                }
            }

            // Update
            ResetSquares();
        }

        // Resets positions of all squares and pieces
        void ResetSquarePositions() {
            for (int rank = 0; rank < 8; rank++) {
                for (int file = 0; file < 8; file++) {
                    squareRenderers[file, rank].transform.position = PositionFromCoord(file, rank, 0);
                    spriteRenderers[file, rank].transform.position = PositionFromCoord(file, rank, PieceDepth);
                }
            }

            // Highlight last move
            if (!lastMove.IsInvalid) HighlightMoveSquares(lastMove);
        }

        // Changes player perspective of board (black pieces will go to bottom if they play as black)
        public void SetPerspective(bool playingAsWhite) {
            whiteIsBottom = playingAsWhite;
            ResetSquarePositions();
        }

        // Resets square colours to normal and highlights last move if true
        public void ResetSquares(bool highlight = true) {
            for (int rank = 0; rank < 8; rank++) {
                for (int file = 0; file < 8; file++) {
                    SetSquareColour(new ChessCoordinate(file, rank), boardTheme.LightSquares.Squares, boardTheme.DarkSquares.Squares);
                }
            }
            // Highlight last move
            if (highlight) {
                if (!lastMove.IsInvalid) {
                    HighlightMoveSquares(lastMove);
                }
            }
        }

        // Sets the square to specified colour
        void SetSquareColour(ChessCoordinate square, Color lightColour, Color darkColour) {
            squareRenderers[square.fileIndex, square.rankIndex].material.color = (square.IsLightSquare()) ? lightColour : darkColour;
        }

        // Gets screen position from rank and file
        public Vector3 PositionFromCoord(int file, int rank, float depth = 0) {
            return whiteIsBottom ? new Vector3(-3.5f + file, -3.5f + rank, depth) : new Vector3(-3.5f + 7 - file, 7 - rank - 3.5f, depth);
        }

        // Gets screen position from a coordinate
        public Vector3 PositionFromCoord(ChessCoordinate coord, float depth = 0) {
            return PositionFromCoord(coord.fileIndex, coord.rankIndex, depth);
        }

    }
}