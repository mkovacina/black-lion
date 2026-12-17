# ChessSim

Bot-vs-bot chess in C#: start from any position, play out N games headless, print stats.
Rules, move generation and end-of-game detection come from [Gera.Chess](https://www.nuget.org/packages/Gera.Chess/).

## Run

Needs the .NET 10 SDK.

```sh
cd projects/chess/ChessSim
dotnet run -c Release -- -n 1000 --swap
dotnet run -c Release -- -a greedy -b random -n 500 --fen "4k3/8/8/8/8/8/8/3QK3 w - - 0 1"
dotnet run -c Release -- -n 200 --seed 42 --pgn games.pgn --csv games.csv
dotnet run -c Release -- --help
```

| Option | Default | |
|---|---|---|
| `-a`, `--player-a` | `random` | first bot; plays white unless `--swap` |
| `-b`, `--player-b` | `greedy` | second bot |
| `-n`, `--games` | 100 | |
| `--fen` | standard start | starting position |
| `--swap` | off | alternate colours each game (use it from the standard start, or white's edge skews the numbers) |
| `--seed` | random, printed | game *i* uses seed+*i*; same seed gives the same games at any thread count |
| `--max-plies` | 500 | game is stopped and scored a draw (`PlyLimit`) |
| `-j`, `--threads` | CPU count | |
| `--pgn FILE` | | every game, viewable in any PGN viewer |
| `--csv FILE` | | one row per game: result, termination, length, final FEN |

Sample output (`-n 200 --swap --seed 1`):

```
200 games in 3.2s (63.1 games/s)

Player            Win   Draw   Loss    Score   Win% as white / black
A (random)          0    124     76   31.0 %     0.0% /   0.0%
B (greedy)         76    124      0   69.0 %    42.0% /  34.0%

By colour: white  21.0%, black  17.0%, draw  62.0%

Termination
  Stalemate                 124   62.0%
  Checkmate                  76   38.0%

Game length (plies): mean 76.5, median 67, p10 34, p90 143, min 7, max 220
```

Draws are scored ½ in `Score`. All FIDE-style automatic draws are on (stalemate, insufficient
material, fifty-move rule, threefold repetition).

## Bots

| Name | Plays |
|---|---|
| `random` | any legal move |
| `greedy` | mate in one if available, else the biggest capture or promotion; never looks at the reply, so it hangs pieces and stalemates a lot |

Add one by implementing `IPlayer` in `Players.cs` and registering it in `PlayerRegistry`:

```csharp
public interface IPlayer
{
    string Name { get; }
    Move ChooseMove(ChessBoard board, Move[] legalMoves, Random rng);
}
```

`legalMoves` arrive in a fixed order with `CapturedPiece`, `IsCheck`, `IsMate` and `Promotion`
filled in. Use the `rng` you're given (not `Random.Shared`) so seeded runs repeat. A new player
instance is created per game.

## Limits

- **Speed.** Gera.Chess takes about 0.3 ms per move generation, so random games run at roughly
  70/s on 4 cores. Fine for one-ply bots. A real search bot (minimax a few plies deep) will be slow on it;
  that's the point to swap in a faster move generator behind `IPlayer`.
- `Moves()` from the library returns moves in an order that changes between processes; `Game.LegalMoves`
  sorts them so that seeds are reproducible. Call it rather than `board.Moves()` in new code.
