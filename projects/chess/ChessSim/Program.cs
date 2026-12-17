using System.Diagnostics;
using System.Globalization;
using System.Text;
using Chess;
using ChessSim;

const string StartFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

Options opts;
try
{
    opts = Options.Parse(args);
}
catch (ArgumentException ex)
{
    Console.Error.WriteLine($"error: {ex.Message}");
    Console.Error.WriteLine();
    Options.PrintUsage();
    return 2;
}
if (opts.Help)
{
    Options.PrintUsage();
    return 0;
}

var fen = opts.Fen ?? StartFen;
if (!ChessBoard.TryLoadFromFen(fen, out var startBoard))
{
    Console.Error.WriteLine($"error: invalid FEN: {fen}");
    return 2;
}
if (startBoard!.Moves().Length == 0)
{
    Console.Error.WriteLine("error: side to move has no legal moves in that position (already mate or stalemate).");
    return 2;
}

string nameA, nameB;
try
{
    nameA = PlayerRegistry.Create(opts.PlayerA).Name;
    nameB = PlayerRegistry.Create(opts.PlayerB).Name;
}
catch (ArgumentException ex)
{
    Console.Error.WriteLine($"error: {ex.Message}");
    return 2;
}

var baseSeed = opts.Seed ?? Random.Shared.Next();
var results = new (GameResult Game, bool AIsWhite)[opts.Games];
var done = 0;

Console.WriteLine($"Start position: {fen}");
Console.WriteLine($"A = {nameA}, B = {nameB}; {opts.Games} games, {(opts.Swap ? "alternating colours" : "A plays white")}, seed {baseSeed}, max {opts.MaxPlies} plies");
Console.WriteLine();

var sw = Stopwatch.StartNew();
Parallel.For(0, opts.Games, new ParallelOptions { MaxDegreeOfParallelism = opts.Threads }, i =>
{
    var aIsWhite = !opts.Swap || i % 2 == 0;
    // Fresh players per game so future stateful bots can't leak between games or threads.
    var a = PlayerRegistry.Create(opts.PlayerA);
    var b = PlayerRegistry.Create(opts.PlayerB);
    var (white, black) = aIsWhite ? (a, b) : (b, a);

    var game = Game.Play(i + 1, unchecked(baseSeed + i), fen, white, black, opts.MaxPlies, keepPgn: opts.PgnPath is not null);
    results[i] = (game, aIsWhite);

    var n = Interlocked.Increment(ref done);
    if (!Console.IsErrorRedirected && (n % Math.Max(1, opts.Games / 20) == 0 || n == opts.Games))
        Console.Error.Write($"\r{n}/{opts.Games} games");
});
sw.Stop();
if (!Console.IsErrorRedirected)
    Console.Error.WriteLine();

Report.Print(results, nameA, nameB, sw.Elapsed);

if (opts.PgnPath is not null)
{
    File.WriteAllText(opts.PgnPath, string.Join("\n\n", results.Select(r => r.Game.Pgn)) + "\n");
    Console.WriteLine($"\nWrote {opts.Games} games to {opts.PgnPath}");
}
if (opts.CsvPath is not null)
{
    Report.WriteCsv(opts.CsvPath, results);
    Console.WriteLine($"Wrote per-game results to {opts.CsvPath}");
}

return 0;

sealed class Options
{
    public string PlayerA { get; private set; } = "random";
    public string PlayerB { get; private set; } = "greedy";
    public int Games { get; private set; } = 100;
    public string? Fen { get; private set; }
    public bool Swap { get; private set; }
    public int? Seed { get; private set; }
    public int MaxPlies { get; private set; } = 500;
    public int Threads { get; private set; } = Environment.ProcessorCount;
    public string? PgnPath { get; private set; }
    public string? CsvPath { get; private set; }
    public bool Help { get; private set; }

    public static Options Parse(string[] args)
    {
        var o = new Options();
        for (var i = 0; i < args.Length; i++)
        {
            string Next() => i + 1 < args.Length ? args[++i] : throw new ArgumentException($"{args[i]} needs a value");
            int NextInt(int min) =>
                int.TryParse(Next(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) && v >= min
                    ? v
                    : throw new ArgumentException($"{args[i - 1]} needs an integer >= {min}");

            switch (args[i])
            {
                case "-a" or "--player-a": o.PlayerA = Next(); break;
                case "-b" or "--player-b": o.PlayerB = Next(); break;
                case "-n" or "--games": o.Games = NextInt(1); break;
                case "--fen": o.Fen = Next(); break;
                case "--swap": o.Swap = true; break;
                case "--seed": o.Seed = NextInt(int.MinValue); break;
                case "--max-plies": o.MaxPlies = NextInt(1); break;
                case "-j" or "--threads": o.Threads = NextInt(1); break;
                case "--pgn": o.PgnPath = Next(); break;
                case "--csv": o.CsvPath = Next(); break;
                case "-h" or "--help": o.Help = true; break;
                default: throw new ArgumentException($"unknown option {args[i]}");
            }
        }
        return o;
    }

    public static void PrintUsage() => Console.WriteLine($"""
        usage: ChessSim [options]

          -a, --player-a NAME   first bot (default random); plays white unless --swap
          -b, --player-b NAME   second bot (default greedy)
          -n, --games N         number of games (default 100)
              --fen FEN         starting position (default: standard start)
              --swap            alternate colours each game
              --seed N          base seed; game i uses seed+i (default: random, printed)
              --max-plies N     stop and score a draw after N half-moves (default 500)
          -j, --threads N       games run in parallel (default: CPU count)
              --pgn FILE        write every game as PGN
              --csv FILE        write one row per game
          -h, --help

        bots: {string.Join(", ", PlayerRegistry.Names)}
        """);
}

static class Report
{
    public static void Print((GameResult Game, bool AIsWhite)[] results, string nameA, string nameB, TimeSpan elapsed)
    {
        var n = results.Length;

        // Per-player W/D/L, from A's point of view.
        int aWins = 0, bWins = 0, draws = 0;
        int aWinsAsWhite = 0, aGamesAsWhite = 0, bWinsAsWhite = 0, bGamesAsWhite = 0;
        foreach (var (g, aIsWhite) in results)
        {
            var aWon = (g.Outcome == Outcome.WhiteWins && aIsWhite) || (g.Outcome == Outcome.BlackWins && !aIsWhite);
            var bWon = (g.Outcome == Outcome.WhiteWins && !aIsWhite) || (g.Outcome == Outcome.BlackWins && aIsWhite);
            if (aWon) aWins++;
            else if (bWon) bWins++;
            else draws++;

            if (aIsWhite) { aGamesAsWhite++; if (aWon) aWinsAsWhite++; }
            else { bGamesAsWhite++; if (bWon) bWinsAsWhite++; }
        }

        Console.WriteLine($"{n} games in {elapsed.TotalSeconds:F1}s ({n / elapsed.TotalSeconds:F1} games/s)");
        Console.WriteLine();
        Console.WriteLine($"{"Player",-14} {"Win",6} {"Draw",6} {"Loss",6}   {"Score",6}   Win% as white / black");
        PlayerRow($"A ({nameA})", aWins, draws, bWins, aWinsAsWhite, aGamesAsWhite, aWins - aWinsAsWhite, n - aGamesAsWhite, n);
        PlayerRow($"B ({nameB})", bWins, draws, aWins, bWinsAsWhite, bGamesAsWhite, bWins - bWinsAsWhite, n - bGamesAsWhite, n);

        var white = results.Count(r => r.Game.Outcome == Outcome.WhiteWins);
        var black = results.Count(r => r.Game.Outcome == Outcome.BlackWins);
        Console.WriteLine();
        Console.WriteLine($"By colour: white {Pct(white, n)}, black {Pct(black, n)}, draw {Pct(n - white - black, n)}");

        Console.WriteLine();
        Console.WriteLine("Termination");
        foreach (var group in results.GroupBy(r => r.Game.Termination).OrderByDescending(g => g.Count()))
            Console.WriteLine($"  {group.Key,-22}{group.Count(),7}  {Pct(group.Count(), n),6}");

        var plies = results.Select(r => r.Game.Plies).Order().ToArray();
        Console.WriteLine();
        Console.WriteLine($"Game length (plies): mean {plies.Average():F1}, median {Percentile(plies, 50)}, " +
                          $"p10 {Percentile(plies, 10)}, p90 {Percentile(plies, 90)}, min {plies[0]}, max {plies[^1]}");
    }

    private static void PlayerRow(string label, int w, int d, int l, int whiteWins, int whiteGames, int blackWins, int blackGames, int n)
    {
        var score = (w + 0.5 * d) / n;
        Console.WriteLine($"{label,-14} {w,6} {d,6} {l,6}   {score,6:P1}   {Pct(whiteWins, whiteGames)} / {Pct(blackWins, blackGames)}");
    }

    private static string Pct(int part, int total) => total == 0 ? "  n/a" : $"{100.0 * part / total,5:F1}%";

    private static int Percentile(int[] sorted, int p) => sorted[Math.Clamp((int)Math.Ceiling(p / 100.0 * sorted.Length) - 1, 0, sorted.Length - 1)];

    public static void WriteCsv(string path, (GameResult Game, bool AIsWhite)[] results)
    {
        var sb = new StringBuilder("game,seed,white,black,a_is_white,result,termination,plies,final_fen\n");
        foreach (var (g, aIsWhite) in results)
            sb.Append(CultureInfo.InvariantCulture,
                $"{g.Index},{g.Seed},{g.WhiteName},{g.BlackName},{aIsWhite},{Game.ResultTag(g.Outcome)},{g.Termination},{g.Plies},\"{g.FinalFen}\"\n");
        File.WriteAllText(path, sb.ToString());
    }
}
