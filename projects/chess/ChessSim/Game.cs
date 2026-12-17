using System.Text.RegularExpressions;
using Chess;

namespace ChessSim;

public enum Termination
{
    Checkmate,
    Stalemate,
    InsufficientMaterial,
    FiftyMoveRule,
    Repetition,
    /// <summary>Hit --max-plies before the game ended. Scored as a draw.</summary>
    PlyLimit,
}

public enum Outcome { WhiteWins, BlackWins, Draw }

public sealed record GameResult(
    int Index,
    int Seed,
    string WhiteName,
    string BlackName,
    Outcome Outcome,
    Termination Termination,
    int Plies,
    string FinalFen,
    string? Pgn);

public static partial class Game
{
    [GeneratedRegex(@"\$(?!\d)")]
    private static partial Regex BareDollar();

    public static GameResult Play(
        int index, int seed, string startFen, IPlayer white, IPlayer black, int maxPlies, bool keepPgn)
    {
        var rng = new Random(seed);
        var board = ChessBoard.LoadFromFen(startFen, AutoEndgameRules.All);
        var plies = 0;

        while (!board.IsEndGame && plies < maxPlies)
        {
            var moves = LegalMoves(board);
            var mover = board.Turn == PieceColor.White ? white : black;
            board.Move(mover.ChooseMove(board, moves, rng));
            plies++;
        }

        var (outcome, termination) = Classify(board);

        string? pgn = null;
        if (keepPgn)
        {
            board.AddHeader("Event", $"ChessSim game {index}");
            board.AddHeader("Round", index.ToString());
            board.AddHeader("White", white.Name);
            board.AddHeader("Black", black.Name);
            board.AddHeader("Result", ResultTag(outcome));
            board.AddHeader("Termination", termination.ToString());
            board.AddHeader("Seed", seed.ToString());
            // The library marks stalemate with a bare '$' after the move, which isn't valid PGN
            // ('$' must be followed by a number) and trips some viewers.
            pgn = BareDollar().Replace(board.ToPgn(), "");
        }

        return new GameResult(index, seed, white.Name, black.Name, outcome, termination, plies, board.ToFen(), pgn);
    }

    /// <summary>
    /// Legal moves in a fixed order. The library's own order can change from one process to the
    /// next, which would make a seeded run unrepeatable.
    /// </summary>
    public static Move[] LegalMoves(ChessBoard board)
    {
        var moves = board.Moves();
        Array.Sort(moves, (x, y) => string.CompareOrdinal(SortKey(x), SortKey(y)));
        return moves;
    }

    private static string SortKey(Move m) =>
        $"{m.OriginalPosition}{m.NewPosition}{m.Promotion?.Type.AsChar}";

    private static (Outcome, Termination) Classify(ChessBoard board)
    {
        var end = board.EndGame;
        if (end is null)
            return (Outcome.Draw, Termination.PlyLimit);

        var termination = end.EndgameType switch
        {
            EndgameType.Checkmate => Termination.Checkmate,
            EndgameType.Stalemate => Termination.Stalemate,
            EndgameType.InsufficientMaterial => Termination.InsufficientMaterial,
            EndgameType.FiftyMoveRule => Termination.FiftyMoveRule,
            EndgameType.Repetition => Termination.Repetition,
            var other => throw new InvalidOperationException($"Unexpected end of game: {other}"),
        };

        var outcome = end.WonSide is null ? Outcome.Draw
            : end.WonSide == PieceColor.White ? Outcome.WhiteWins
            : Outcome.BlackWins;

        return (outcome, termination);
    }

    public static string ResultTag(Outcome outcome) => outcome switch
    {
        Outcome.WhiteWins => "1-0",
        Outcome.BlackWins => "0-1",
        _ => "1/2-1/2",
    };
}
