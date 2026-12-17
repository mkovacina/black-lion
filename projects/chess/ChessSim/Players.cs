using Chess;

namespace ChessSim;

/// <summary>A bot that picks one move from the current position.</summary>
public interface IPlayer
{
    string Name { get; }

    /// <param name="board">The live board. Treat it as read-only: to look ahead, copy it with
    /// <c>ChessBoard.LoadFromFen(board.ToFen())</c>.</param>
    /// <param name="legalMoves">All legal moves for the side to move (never empty). Each carries
    /// CapturedPiece, IsCheck, IsMate and Promotion already filled in.</param>
    /// <param name="rng">Per-game random source, so runs are reproducible for a given seed.</param>
    Move ChooseMove(ChessBoard board, Move[] legalMoves, Random rng);
}

/// <summary>Uniformly random legal move.</summary>
public sealed class RandomPlayer : IPlayer
{
    public string Name => "random";

    public Move ChooseMove(ChessBoard board, Move[] legalMoves, Random rng) =>
        legalMoves[rng.Next(legalMoves.Length)];
}

/// <summary>
/// One-ply greedy: mates in one if it can, otherwise grabs the most material
/// (captures plus promotions). Ties are broken randomly.
/// </summary>
public sealed class GreedyPlayer : IPlayer
{
    public string Name => "greedy";

    public Move ChooseMove(ChessBoard board, Move[] legalMoves, Random rng)
    {
        var best = new List<Move>();
        var bestScore = int.MinValue;

        foreach (var move in legalMoves)
        {
            var score = Score(board, move);
            if (score > bestScore)
            {
                bestScore = score;
                best.Clear();
            }
            if (score == bestScore)
                best.Add(move);
        }

        return best[rng.Next(best.Count)];
    }

    private static int Score(ChessBoard board, Move move)
    {
        var score = 0;
        if (move.CapturedPiece is not null)
            score += Material.Value(move.CapturedPiece.Type);
        if (move.IsPromotion && move.Promotion is not null)
            score += Material.Value(move.Promotion.Type) - Material.Value(PieceType.Pawn);

        if (move.IsMate)
            score += 100_000;

        return score;
    }
}

public static class Material
{
    public static int Value(PieceType type) =>
        type == PieceType.Pawn ? 100 :
        type == PieceType.Knight ? 300 :
        type == PieceType.Bishop ? 300 :
        type == PieceType.Rook ? 500 :
        type == PieceType.Queen ? 900 :
        0; // king
}

public static class PlayerRegistry
{
    private static readonly Dictionary<string, Func<IPlayer>> Factories = new(StringComparer.OrdinalIgnoreCase)
    {
        ["random"] = () => new RandomPlayer(),
        ["greedy"] = () => new GreedyPlayer(),
    };

    public static IEnumerable<string> Names => Factories.Keys;

    public static IPlayer Create(string name) =>
        Factories.TryGetValue(name, out var factory)
            ? factory()
            : throw new ArgumentException($"Unknown player '{name}'. Known: {string.Join(", ", Names)}");
}
