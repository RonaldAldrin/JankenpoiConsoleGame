using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Jankenpoi_Server;

// ---- ENUMS ----

public enum Token
{
    Empty,
    Rock,
    Paper,
    Scissors
}

public enum TokenStatus
{
    Normal,
    Winner, 
    Loser   
}

public class Cell
{
    public Token Token { get; set; } = Token.Empty;
    public TokenStatus Status { get; set; } = TokenStatus.Normal;
    public char Owner { get; set; } = ' ';
}

public class GameGrid
{
    public Cell[,] Grid { get; private set; }

    private int rows;
    private int cols;

    public (int row, int col) LastPlaced { get; set; } = (-1, -1);
    public (int row, int col)[] LastDefeated { get; set; } = Array.Empty<(int, int)>();

    public GameGrid(int rows = 10, int cols = 10)
    {
        this.rows = rows;
        this.cols = cols;

        Grid = new Cell[rows, cols];

        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                Grid[r, c] = new Cell();
            }
              
        }
           
    }

    public bool PlaceToken(int row, int col, Token token)
    {
        if (Grid[row, col].Token != Token.Empty)  return false;

        Grid[row, col].Token = token;
        Grid[row, col].Status = TokenStatus.Normal;

        return true;
    }

    public string GetGridString()
    {
        var sb = new StringBuilder();

        int rows = Grid.GetLength(0);
        int cols = Grid.GetLength(1);

        //  Column headers (aligned)
        sb.Append("    "); 

        for (int c = 0; c < cols; c++)
        {
            sb.Append($"{c + 1,3}");
        }
          
        sb.AppendLine();

        for (int r = 0; r < rows; r++)
        {
            //  Row number aligned
            sb.Append($"{r + 1,3} ");

            for (int c = 0; c < cols; c++)
            {
                var cell = Grid[r, c];

                string color = "\x1b[37m";

                if ((r, c) == LastPlaced)
                {
                    color = "\x1b[32m";
                }
                   
                else if (Array.Exists(LastDefeated, pos => pos == (r, c)))
                {
                    color = "\x1b[31m";
                }
                   

                string symbol = cell.Token switch
                {
                    Token.Empty => ".",
                    Token.Rock => "R",
                    Token.Paper => "P",
                    Token.Scissors => "S",
                    _ => "?"
                };

                sb.Append(color + $"{symbol,3}\x1b[0m");
            }

            sb.AppendLine();
        }

        return sb.ToString();
    }

    public bool IsCellEmpty(int row, int col)
    {
        return Grid[row, col].Token == Token.Empty;
    }

    public void ForcePlace(int row, int col, Token token)
    {
        Grid[row, col].Token = token;
        Grid[row, col].Status = TokenStatus.Normal;
    }

    public (int row, int col)? FindNearestEmpty(int row, int col)
    {
        int[] dr = { -1, 1, 0, 0 };
        int[] dc = { 0, 0, -1, 1 };

        // check 4 directions (up, down, left, right)
        for (int i = 0; i < 4; i++)
        {
            int nr = row + dr[i];
            int nc = col + dc[i];

            if (nr >= 0 && nr < 10 && nc >= 0 && nc < 10)
            {
                if (Grid[nr, nc].Token == Token.Empty)
                {
                    return (nr, nc);
                }
                 
            }
        }

        return null;
    }
}