namespace Chess.Game
{
    using System.Threading;
    using System.Threading.Tasks;

    public class BotPlayer : Player
    {
        const int MoveDelayMs = 200; // Minimum time for AI to move (makes the game feel smoother rather than instantaneous jumps)
        CancellationTokenSource cancelSearchTimer;
        MoveSearcher searcher;
        BotSettings settings;
        Chessboard board;
        bool moveFound;
        Move move;
        Book book;

        public BotPlayer(Chessboard board, BotSettings settings) {
            this.settings = settings;
            this.board = board;
            settings.requestAbortSearch += TimeOutThreadedSearch;
            searcher = new MoveSearcher(board, settings);
            searcher.onSearchFinished += OnSearchComplete;
            searcher.Diagnostics = new SearchDiagnostics();
            book = BookLoader.LoadBookFromFile(settings.Book);
        }

        public override void Update() {
            if (moveFound) {
                moveFound = false;
                PickMove(move);
            }
            settings.Diagnostics = searcher.Diagnostics;
        }

        // Determines if move should be made from hash table, book, or searches for a move
        public override void ManageTurn() {
            searcher.Diagnostics.IsBookMove = false;
            Move bookMove = Move.InvalidMove;
            moveFound = false;

            // Get a random book move if book moves are allowed and a book move exists
            if (settings.UseBookMoves && board.NumPly <= settings.MaxBookPly) {
                if (book.ContainsKey(board.ZobristKey)) bookMove = book.GetRndBookMove(board.ZobristKey);
            }

            // If no book move found:
            if (bookMove.IsInvalid) {
                // Start a single or multi-threaded search depending on settings
                if (!settings.UseThreads)
                    StartMoveSearch();
                else
                    StartThreadedMoveSearch();
            }
            else {
                // Complete the book move and update diagnostics
                searcher.Diagnostics.IsBookMove = true;
                searcher.Diagnostics.MoveValue = PGNConverter.NotationFromMove(ChessNotationHandler.GetFENFromBoard(board), bookMove);
                settings.Diagnostics = searcher.Diagnostics;
                Task.Delay(MoveDelayMs).ContinueWith((t) => BookMove(bookMove)); // Delays the move to stop instantaneous movements
            }
        }

        // Does a move from the book
        void BookMove(Move bookMove) {
            moveFound = true;
            move = bookMove;
        }

        // Starts a single threaded move search
        void StartMoveSearch() {
            searcher.BeginSearch();
            moveFound = true;
        }

        // Starts a multithreaded move search
        void StartThreadedMoveSearch() {
            Task.Factory.StartNew(searcher.BeginSearch, TaskCreationOptions.LongRunning); // LongRunning specifies that a task is attached to a parent in the task hierarchy


            if (!settings.EndlessSearching) {
                cancelSearchTimer = new CancellationTokenSource();
                // Delays the function and tracks a timer while searching which will stop the search if time limit reached
                Task.Delay(settings.SearchTimeMaxMillis, cancelSearchTimer.Token).ContinueWith((t) => TimeOutThreadedSearch());
            }

        }

        // Aborts the search if timer has ran out
        void TimeOutThreadedSearch() {
            if (cancelSearchTimer == null || !cancelSearchTimer.IsCancellationRequested)
                searcher.AbortSearch();
        }

        // Sets the next move and cancels the search timer when the search is complete
        void OnSearchComplete(Move move) {
            cancelSearchTimer?.Cancel();
            this.move = move;
            moveFound = true;
        }
    }
}