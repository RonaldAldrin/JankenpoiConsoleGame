using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Jankenpoi_Server;

public class GameManager
{
    public GameGrid Grid { get; private set; } = new GameGrid();

    public int Player1Score { get; private set; }
    public int Player2Score { get; private set; }

    private (int row, int col, Token token)? moveP1 = null;
    private (int row, int col, Token token)? moveP2 = null;

    // max score to win
    public int MaxScore { get; set; } = 5;


    public bool PlaceMove(int row, int col, Token token, char player)
    {
        if (player == '1' && moveP1 != null) return false;
        if (player == '2' && moveP2 != null) return false;

        // adjust if occupied
        if (!Grid.IsCellEmpty(row, col))
        {
            var newPos = Grid.FindNearestEmpty(row, col);

            // no space available
            if (newPos == null) return false; 

            row = newPos.Value.row;
            col = newPos.Value.col;
        }

        if (player == '1')
        {
            moveP1 = (row, col, token);
        } 
        else
        {
            moveP2 = (row, col, token);
        }
          

        return true;
    }

    public bool BothPlayersMoved()
    {
        return moveP1 != null && moveP2 != null;
    }

    public void ApplyMovesToGrid()
    {
        var p1 = moveP1.Value;
        var p2 = moveP2.Value;

        int r1 = p1.row;
        int c1 = p1.col;

        int r2 = p2.row;
        int c2 = p2.col;

        //  SAME CELL FIX
        if (r1 == r2 && c1 == c2)
        {
            // move Player 2 to nearest empty
            var newPos = Grid.FindNearestEmpty(r2, c2);

            if (newPos != null)
            {
                r2 = newPos.Value.row;
                c2 = newPos.Value.col;
            }
            else
            {
                // fallback: move Player 1 instead
                newPos = Grid.FindNearestEmpty(r1, c1);
                if (newPos != null)
                {
                    r1 = newPos.Value.row;
                    c1 = newPos.Value.col;
                }
            }
        }

        //  place BOTH tokens safely
        Grid.ForcePlace(r1, c1, p1.token);
        Grid.ForcePlace(r2, c2, p2.token);

        // update stored moves (important for scoring)
        moveP1 = (r1, c1, p1.token);
        moveP2 = (r2, c2, p2.token);
    }

    public void ResolveRound()
    {
        var p1 = moveP1.Value;
        var p2 = moveP2.Value;

        var cell1 = Grid.Grid[p1.row, p1.col];
        var cell2 = Grid.Grid[p2.row, p2.col];

        if (Beats(p1.token, p2.token))
        {
            Player1Score++;
            cell1.Status = TokenStatus.Winner;
            cell2.Status = TokenStatus.Loser;
        }
        else if (Beats(p2.token, p1.token))
        {
            Player2Score++;
            cell2.Status = TokenStatus.Winner;
            cell1.Status = TokenStatus.Loser;
        }

        Grid.LastPlaced = (p1.row, p1.col);
        Grid.LastDefeated = new[] { (p2.row, p2.col) };

        moveP1 = null;
        moveP2 = null;
    }

    private bool Beats(Token a, Token b)
    {
        return (a == Token.Rock && b == Token.Scissors) ||
               (a == Token.Paper && b == Token.Rock) ||
               (a == Token.Scissors && b == Token.Paper);
    }

    public char? GetWinner()
    {
        if (Player1Score >= MaxScore) return '1';
        if (Player2Score >= MaxScore) return '2';
        return null;
    }

    public void ResetGame()
    {
        Grid = new GameGrid();
        Player1Score = 0;
        Player2Score = 0;
    }
}