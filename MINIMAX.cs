using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using UnityEngine;
using static Chess;

public class MINIMAX : MonoBehaviour
{
    public Chess chess;
    public int depth;

    int movesChecked = 0;

    public void StartMinimax(bool isWhite)
    {
        chess.minimaxPlaying = true;
        movesChecked = 0;

        GetPossibleMoves((Chess.Piece[,])chess.board.Clone(), isWhite);
    }

    List<Vector2Int> GetMovesForPosition(Chess.Piece[,] boardState, int x, int y)
    {
        var boardBackup = (Chess.Piece[,])chess.board.Clone();
        bool prevMinimax = chess.minimaxPlaying;

        chess.board = (Chess.Piece[,])boardState.Clone();
        // allow GetLegalMoves to populate minimaxMoves
        chess.minimaxPlaying = true;

        List<Vector2Int> moves = chess.GetLegalMoves(x, y);

        // restore
        chess.board = boardBackup;
        chess.minimaxPlaying = prevMinimax;
        return moves;
    }

    void GetPossibleMoves(Chess.Piece[,] boardState, bool isWhite)
    {
        float bestScore = isWhite ? int.MinValue : int.MaxValue;
        List<Move> bestMoves = new List<Move>();

        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 8; x++)
            {
                if (isWhite ? chess.whitePieces.Contains(boardState[x, y]) : chess.blackPieces.Contains(boardState[x, y]))
                {
                    var moves = GetMovesForPosition(boardState, x, y);
                    foreach (var move in moves)
                    {
                        movesChecked++;

                        var boardCopy = (Chess.Piece[,])boardState.Clone();
                        Chess.Piece captured = boardCopy[move.x, move.y];

                        // apply move on local copy
                        boardCopy[move.x, move.y] = boardCopy[x, y];
                        boardCopy[x, y] = Chess.Piece.Empty;

                        float score = GetContinuation(boardCopy, !isWhite, depth - 1);

                        if (isWhite ? score > bestScore : score < bestScore)
                        {
                            bestScore = score;
                            bestMoves.Clear();
                            bestMoves.Add(new Move(x, y, move.x, move.y, captured));
                        }
                        else if (score == bestScore)
                        {
                            bestMoves.Add(new Move(x, y, move.x, move.y, captured));
                        }
                    }
                }
            }
        }

        if (bestMoves.Count == 0)
        {
            chess.minimaxPlaying = false;
            Debug.Log("No moves left");
            return;
        }

        Debug.Log(bestMoves.Count);
        Move chosenMove = bestMoves[Random.Range(0, bestMoves.Count)];
        Debug.Log("Best score: " + bestScore);
        PlayBestMove(chosenMove);
        chess.minimaxPlaying = false;
    }

    float GetContinuation(Chess.Piece[,] boardState, bool isWhite, int depthLeft)
    {
        // base case: evaluate current board
        if (depthLeft <= 0)
            return EvaluateBoard(boardState, isWhite);

        float bestScore = isWhite ? int.MinValue : int.MaxValue;
        bool foundAnyMove = false;

        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 8; x++)
            {
                if (isWhite ? chess.whitePieces.Contains(boardState[x, y]) : chess.blackPieces.Contains(boardState[x, y]))
                {
                    var moves = GetMovesForPosition(boardState, x, y);
                    foreach (var move in moves)
                    {
                        foundAnyMove = true;
                        movesChecked++;

                        var boardCopy = (Chess.Piece[,])boardState.Clone();
                        boardCopy[move.x, move.y] = boardCopy[x, y];
                        boardCopy[x, y] = Chess.Piece.Empty;

                        float score = GetContinuation(boardCopy, !isWhite, depthLeft - 1);

                        if (isWhite)
                        {
                            if (score > bestScore) bestScore = score;
                        }
                        else
                        {
                            if (score < bestScore) bestScore = score;
                        }
                    }
                }
            }
        }

        // no legal moves -> evaluate position (could be mate/stalemate handling later)
        if (!foundAnyMove)
            return EvaluateBoard(boardState, isWhite);

        return bestScore;
    }

    void PlayBestMove(Move move)
    {
        chess.selectedPiece = new Vector2Int(move.fromX, move.fromY);
        chess.physicalBoard[move.toX, move.toY].color = Color.red;
        chess.HandleSquareClick(move.toX, move.toY);
        Debug.Log("Moves checked: " + movesChecked);
    }

    float EvaluateBoard(Chess.Piece[,] board, bool isWhite)
    {
        float score = 0;
        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 8; x++)
            {
                switch (board[x, y])
                {
                    case Chess.Piece.WPawn: score += 1; break;
                    case Chess.Piece.WKnight: score += 3; break;
                    case Chess.Piece.WBishop: score += 3; break;
                    case Chess.Piece.WRook: score += 5; break;
                    case Chess.Piece.WQueen: score += 10; break;
                    case Chess.Piece.WKing: score += isWhite ? 10000 : 1000; break;

                    case Chess.Piece.BPawn: score -= 1; break;
                    case Chess.Piece.BKnight: score -= 3; break;
                    case Chess.Piece.BBishop: score -= 3; break;
                    case Chess.Piece.BRook: score -= 5; break;
                    case Chess.Piece.BQueen: score -= 10; break;
                    case Chess.Piece.BKing: score -= isWhite ? 10000 : 1000; break;
                }
            }
        }

        for (int cx = 3; cx <= 4; cx++)
        {
            for (int cy = 3; cy <= 4; cy++)
            {
                if (board[cx, cy] == Chess.Piece.WPawn) score += 0.2f;
                if (board[cx, cy] == Chess.Piece.BPawn) score -= 0.2f;
            }
        }

        for (int cx = 2; cx <= 5; cx++)
        {
            for (int cy = 2; cy <= 5; cy++)
            {
                if (board[cx, cy] == Chess.Piece.WKnight) score += 0.1f;
                if (board[cx, cy] == Chess.Piece.BKnight) score -= 0.1f;
            }
        }

        if (board[2, 7] != Piece.WKing && board[6, 7] != Piece.WKing)
        {
            if (chess.WshortWlongBshortBlongCastle[0]) score += 0.05f;
            if (chess.WshortWlongBshortBlongCastle[1]) score += 0.05f;
        }
        else score += 0.2f;
        if (board[2, 0] != Piece.BKing && board[6, 0] != Piece.BKing)
        {
            if (chess.WshortWlongBshortBlongCastle[2]) score -= 0.05f;
            if (chess.WshortWlongBshortBlongCastle[3]) score -= 0.05f;
        }
        else score -= 0.2f;

        int whiteMoves = CountMoves(board, true);
        int blackMoves = CountMoves(board, false);
        score += 0.001f * whiteMoves;
        score -= 0.001f * blackMoves;

        return score;
    }

    // Add this method to MINIMAX
    int CountMoves(Chess.Piece[,] boardState, bool isWhite)
    {
        // Backup current state once
        var boardBackup = (Chess.Piece[,])chess.board.Clone();
        bool prevMinimax = chess.minimaxPlaying;

        // Use a single clone of boardState to avoid repeated cloning per piece
        chess.board = (Chess.Piece[,])boardState.Clone();
        chess.minimaxPlaying = true;

        int total = 0;
        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 8; x++)
            {
                if (isWhite ? chess.whitePieces.Contains(chess.board[x, y]) : chess.blackPieces.Contains(chess.board[x, y]))
                {
                    // GetLegalMoves returns a list; we only need its length
                    var moves = chess.GetLegalMoves(x, y);
                    if (moves != null) total += moves.Count;
                }
            }
        }

        // Restore state
        chess.board = boardBackup;
        chess.minimaxPlaying = prevMinimax;

        return total;
    }

    public class Move
    {
        public int fromX, fromY;
        public int toX, toY;
        public Piece capturedPiece = Piece.Empty;
        public Move firstMove;

        public Move(int fx, int fy, int tx, int ty, Piece captured = Piece.Empty, Move m1 = null)
        {
            fromX = fx; fromY = fy;
            toX = tx; toY = ty;
            capturedPiece = captured;
            firstMove = m1;
        }

        public override string ToString()
        {
            return $"Move: ({fromX},{fromY}) -> ({toX},{toY}) Captured: {capturedPiece}";
        }
    }
}