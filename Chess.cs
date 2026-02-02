using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class Chess : MonoBehaviour
{
    public List<Sprite> sprites = new List<Sprite>();
    public List<GameObject> squares = new List<GameObject>();
    public MINIMAX minimax;
    public bool AI = false;

    [HideInInspector]
    public Piece[,] board = new Piece[8, 8];
    [HideInInspector]
    public List<Piece> whitePieces = new List<Piece>() { Piece.WPawn, Piece.WKnight, Piece.WBishop, Piece.WRook, Piece.WQueen, Piece.WKing };
    [HideInInspector]
    public List<Piece> blackPieces = new List<Piece>() { Piece.BPawn, Piece.BKnight, Piece.BBishop, Piece.BRook, Piece.BQueen, Piece.BKing };
    [HideInInspector]
    public SpriteRenderer[,] physicalBoard = new SpriteRenderer[8, 8];
    [HideInInspector]
    public Vector2Int selectedPiece;
    [HideInInspector]
    public bool minimaxPlaying = false;
    [HideInInspector]
    public int promotionPiece = 0;
    [HideInInspector]
    public List<bool> WshortWlongBshortBlongCastle = new List<bool> { true, true, true, true };

    List<Vector2Int> minimaxMoves = new List<Vector2Int>();
    List<Vector2Int> possibleMoves = new List<Vector2Int>();
    Vector2Int enPassantTarget = new Vector2Int(-1, -1);

    void Start()
    {
        // Force re-initialization to ensure lists aren't empty/corrupt from Inspector
        whitePieces = new List<Piece>() { Piece.WPawn, Piece.WKnight, Piece.WBishop, Piece.WRook, Piece.WQueen, Piece.WKing };
        blackPieces = new List<Piece>() { Piece.BPawn, Piece.BKnight, Piece.BBishop, Piece.BRook, Piece.BQueen, Piece.BKing };
        
        promotionPiece = 0;
        // ... rest of your Start code ...
        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 8; x++)
            {
                physicalBoard[x, y] = squares[x + y * 8].GetComponent<SpriteRenderer>();
            }
        }
        SetupBoard();
        UpdateBoard();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F))
        {
            flipBoard();
        }
    }

    void UpdateBoard()
    {
        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 8; x++)
            {
                if (physicalBoard[x, y].sprite == sprites[13])
                {
                    physicalBoard[x, y].sprite = null;
                }
                physicalBoard[x, y].sprite = sprites[(int)board[x, y]];
                physicalBoard[x, y].color = Color.white;
            }
        }
    }

    public void FindPieceMoves(int x, int y, bool simulated)
    {
        bool isWhite = whitePieces.Contains(board[x, y]);

        if (board[x, y] == Piece.WPawn || board[x, y] == Piece.BPawn)
        {
            int dir = board[x, y] == Piece.WPawn ? -1 : 1;
            // Pawn 1 square forward
            if (CheckCaptureSquare(x, y, x, y + dir, isWhite, false, false, simulated))
            {
                // Pawn 2 squares forward
                if ((y + 2 * dir >= 0 && y + 2 * dir <= 7) && ((isWhite && y == 6) || (!isWhite && y == 1)))
                {
                    CheckCaptureSquare(x, y, x, y + 2 * dir, isWhite, false, false, simulated);
                }
            }

            // Captures
            CheckCaptureSquare(x, y, x - 1, y + dir, isWhite, true, true, simulated);
            CheckCaptureSquare(x, y, x + 1, y + dir, isWhite, true, true, simulated);
        }
        else if (board[x, y] == Piece.WKnight || board[x, y] == Piece.BKnight)
        {
            // Knight moves
            List<Vector2Int> directions = new List<Vector2Int>
            {
                new Vector2Int(1, 2),
                new Vector2Int(2, 1),
                new Vector2Int(-1, 2),
                new Vector2Int(-2, 1),
                new Vector2Int(1, -2),
                new Vector2Int(2, -1),
                new Vector2Int(-1, -2),
                new Vector2Int(-2, -1),
            };
            for (int i = 0; i < directions.Count; i++)
            {
                CheckCaptureSquare(x, y, x + directions[i].x, y + directions[i].y, isWhite, true, false, simulated);
            }
        }
        else if (board[x, y] == Piece.WKing || board[x, y] == Piece.BKing)
        {
            // King moves
            List<Vector2Int> directions = new List<Vector2Int>
            {
                new Vector2Int(0, 1),
                new Vector2Int(1, 1),
                new Vector2Int(1, 0),
                new Vector2Int(1, -1),
                new Vector2Int(0, -1),
                new Vector2Int(-1, -1),
                new Vector2Int(-1, 0),
                new Vector2Int(-1, 1),
            };
            for (int i = 0; i < 8; i++)
            {
                CheckCaptureSquare(x, y, x + directions[i].x, y + directions[i].y, isWhite, true, false, simulated);
            }
            // White short castling
            if (isWhite && WshortWlongBshortBlongCastle[0] && board[5, 7] == Piece.Empty && board[6, 7] == Piece.Empty && !(inCheck(isWhite, x, y, 5, 7, true)))
            {
                CheckCaptureSquare(x, y, 6, 7, isWhite, true, false, simulated);
            }
            // White long castling
            if (isWhite && WshortWlongBshortBlongCastle[1] && board[1, 7] == Piece.Empty && board[2, 7] == Piece.Empty && board[3, 7] == Piece.Empty && !(inCheck(isWhite, x, y, 3, 7, true)))
            {
                CheckCaptureSquare(x, y, 2, 7, isWhite, true, false, simulated);
            }
            // Black short castling
            if (!isWhite && WshortWlongBshortBlongCastle[2] && board[5, 0] == Piece.Empty && board[6, 0] == Piece.Empty && !(inCheck(isWhite, x, y, 5, 0, true)))
            {
                CheckCaptureSquare(x, y, 6, 0, isWhite, true, false, simulated);
            }
            // Black long castling
            if (!isWhite && WshortWlongBshortBlongCastle[3] && board[1, 0] == Piece.Empty && board[2, 0] == Piece.Empty && board[3, 0] == Piece.Empty && !(inCheck(isWhite, x, y, 3, 0, true)))
            {
                CheckCaptureSquare(x, y, 2, 0, isWhite, true, false, simulated);
            }
        }
        else if (board[x, y] == Piece.WBishop || board[x, y] == Piece.BBishop || board[x, y] == Piece.WQueen || board[x, y] == Piece.BQueen)
        {
            // Bishop / queen moves
            List<Vector2Int> directions = new List<Vector2Int>
            {
                new Vector2Int(-1, 1),
                new Vector2Int(1, 1),
                new Vector2Int(1, -1),
                new Vector2Int(-1, -1),
            };
            for (int i = 0; i < 4; i++)
            {
                bool canContinue = true;
                for (int j = 1; j <= 8; j++)
                {
                    if (canContinue)
                    {
                        canContinue = CheckCaptureSquare(x, y, x + directions[i].x * j, y + directions[i].y * j, isWhite, true, false, simulated);
                    }
                    else break;
                }
            }

        }
        if (board[x, y] == Piece.WRook || board[x, y] == Piece.BRook || board[x, y] == Piece.WQueen || board[x, y] == Piece.BQueen)
        {
            // Rook / queen moves
            List<Vector2Int> directions = new List<Vector2Int>
            {
                new Vector2Int(0, 1),
                new Vector2Int(1, 0),
                new Vector2Int(0, -1),
                new Vector2Int(-1, 0),
            };
            for (int i = 0; i < 4; i++)
            {
                bool canContinue = true;
                for (int j = 1; j <= 8; j++)
                {
                    if (canContinue)
                    {
                        canContinue = CheckCaptureSquare(x, y, x + directions[i].x * j, y + directions[i].y * j, isWhite, true, false, simulated);
                    }
                    else break;
                }
            }
        }
    }

    bool CheckCaptureSquare(int fromX, int fromY, int toX, int toY, bool isWhite, bool canCapture, bool mustCapture, bool simulated)
    {
        // Check board boundaries
        if (toX < 0 || toX > 7 || toY < 0 || toY > 7)
            return false;

        // Prevent infinite inCheck checking loop
        if (!simulated)
        {
            if (inCheck(isWhite, fromX, fromY, toX, toY, false))
                return false;
        }

        Piece target = board[toX, toY];

        if (target == Piece.Empty)
        {
            // En passant
            if (mustCapture && toX == enPassantTarget.x && toY == enPassantTarget.y)
            {
                saveMove(toX, toY, simulated ? 3 : 4);
                return false;
            }

            // --- FIX STARTS HERE ---
            // If we are simulating (generating threats) and this is a "mustCapture" move (Pawn diagonal),
            // we must record this square as dangerous even if it is empty.
            if (simulated && mustCapture)
            {
                saveMove(toX, toY, 3); // 3 = Add to possibleMoves
                return false;
            }
            // --- FIX ENDS HERE ---

            // Regular move
            if (!mustCapture)
            {
                saveMove(toX, toY, simulated ? 3 : 1);
                return true;
            }
            return false;
        }

        bool isEnemy = isWhite ? !whitePieces.Contains(target) : whitePieces.Contains(target);

        // Capture
        if (isEnemy && canCapture)
        {
            saveMove(toX, toY, simulated ? 3 : 2);
            return false;
        }
        else
        {
            return false;
        }
    }

    void saveMove(int x, int y, int moveCaptureSave)
    {
        if (minimaxPlaying)
        {
            minimaxMoves.Add(new Vector2Int(x, y));
        }
        else
        {
            if (moveCaptureSave == 1)
            {
                // Move
                physicalBoard[x, y].sprite = sprites[13];
            }
            else if (moveCaptureSave == 2)
            {
                // Capture
                physicalBoard[x, y].color = Color.red;
            }
            else if (moveCaptureSave == 3)
            {
                // Simulation
                possibleMoves.Add(new Vector2Int(x, y));
            }
            else if (moveCaptureSave == 4)
            {
                // En passant
                physicalBoard[x, y].sprite = sprites[14];
            }
        }
    }

    bool inCheck(bool isWhite, int fromX, int fromY, int toX, int toY, bool castling)
    {
        if (!castling || castling)
        {
            return false;
        }

        // Save current state
        possibleMoves.Clear();
        Vector2Int kingPos = new Vector2Int();
        Piece[,] boardCopy = (Piece[,])board.Clone();

        // Simulate the move
        board[toX, toY] = board[fromX, fromY];
        board[fromX, fromY] = Piece.Empty;

        // Prevent saveMove from adding to minimaxMoves while we're just checking for checks.
        bool prevMinimaxPlaying = minimaxPlaying;
        minimaxPlaying = false;

        for (int x = 0; x < 8; x++)
        {
            for (int y = 0; y < 8; y++)
            {
                if (board[x, y] == (isWhite ? Piece.WKing : Piece.BKing))
                {
                    // Find king
                    kingPos = new Vector2Int(x, y);
                }
                if ((!isWhite && whitePieces.Contains(board[x, y])) || (isWhite && blackPieces.Contains(board[x, y])))
                {
                    // Generate other colors' moves
                    FindPieceMoves(x, y, true);
                }
            }
        }

        // Restore previous state
        minimaxPlaying = prevMinimaxPlaying;
        board = (Piece[,])boardCopy.Clone();

        // If possible moves contains the king's position, return illegal move
        return possibleMoves.Contains(kingPos);
    }


    void checkCastlingRights()
    {
        if (board[7, 7] != Piece.WRook || board[4, 7] != Piece.WKing)
        {
            WshortWlongBshortBlongCastle[0] = false;
        }
        if (board[0, 7] != Piece.WRook || board[4, 7] != Piece.WKing)
        {
            WshortWlongBshortBlongCastle[1] = false;
        }
        if (board[7, 0] != Piece.BRook || board[4, 0] != Piece.BKing)
        {
            WshortWlongBshortBlongCastle[2] = false;
        }
        if (board[0, 0] != Piece.BRook || board[4, 0] != Piece.BKing)
        {
            WshortWlongBshortBlongCastle[3] = false;
        }
    }

    public void HandleSquareClick(int x, int y)
    {
        if (physicalBoard[x, y].sprite == sprites[13] || physicalBoard[x, y].sprite == sprites[14] || physicalBoard[x, y].color == Color.red)
        {
            int fromX = selectedPiece[0];
            int fromY = selectedPiece[1];
            int toX = x;
            int toY = y;

            bool isWhite = whitePieces.Contains(board[fromX, fromY]);
            bool didEnPassant = false;
            int capturedPawnX = -1;
            int capturedPawnY = -1;

            // En passant
            if (board[fromX, fromY] == Piece.WPawn || board[fromX, fromY] == Piece.BPawn)
            {
                int dir = board[fromX, fromY] == Piece.WPawn ? -1 : 1;
                if (toX == enPassantTarget.x && toY == enPassantTarget.y)
                {
                    didEnPassant = true;
                    capturedPawnX = toX;
                    capturedPawnY = toY - dir;
                }
            }

            board[toX, toY] = board[fromX, fromY];
            board[fromX, fromY] = Piece.Empty;

            if (didEnPassant && capturedPawnX >= 0)
            {
                board[capturedPawnX, capturedPawnY] = Piece.Empty;
            }

            if (board[toX, toY] == Piece.WKing)
            {
                // White short castling
                if (fromX == 4 && fromY == 7 && toX == 6 && toY == 7)
                {
                    board[5, 7] = Piece.WRook;
                    board[7, 7] = Piece.Empty;
                }
                // White long castling
                else if (fromX == 4 && fromY == 7 && toX == 2 && toY == 7)
                {
                    board[3, 7] = Piece.WRook;
                    board[0, 7] = Piece.Empty;
                }
            }
            if (board[toX, toY] == Piece.BKing)
            {
                // Black short castling
                if (fromX == 4 && fromY == 0 && toX == 6 && toY == 0)
                {
                    board[5, 0] = Piece.BRook;
                    board[7, 0] = Piece.Empty;
                }
                // Black long castling
                else if (fromX == 4 && fromY == 0 && toX == 2 && toY == 0)
                {
                    board[3, 0] = Piece.BRook;
                    board[0, 0] = Piece.Empty;
                }
            }

            enPassantTarget = new Vector2Int(-1, -1);
            if (board[toX, toY] == Piece.WPawn)
            {
                if (Math.Abs(toY - fromY) == 2)
                {
                    enPassantTarget = new Vector2Int(toX, (toY + fromY) / 2);
                }
            }
            else if (board[toX, toY] == Piece.BPawn)
            {
                if (Math.Abs(toY - fromY) == 2)
                {
                    enPassantTarget = new Vector2Int(toX, (toY + fromY) / 2);
                }
            }

            // Promotion
            if (isWhite ? board[toX, toY] == Piece.WPawn && toY == 0 : board[toX, toY] == Piece.BPawn && toY == 7)
            {
                if (promotionPiece == 0) board[toX, toY] = isWhite ? Piece.WQueen : Piece.BQueen;
                else if (promotionPiece == 1) board[toX, toY] = isWhite ? Piece.WRook : Piece.BRook;
                else if (promotionPiece == 2) board[toX, toY] = isWhite ? Piece.WBishop : Piece.BBishop;
                else if (promotionPiece == 3) board[toX, toY] = isWhite ? Piece.WKnight : Piece.BKnight;
            }

            checkCastlingRights();
            UpdateBoard();
            if (!minimaxPlaying && AI)
            {
                minimax.StartMinimax(!isWhite);
            }
        }
        else
        {
            UpdateBoard();
            physicalBoard[x, y].color = Color.yellow;
            selectedPiece = new Vector2Int(x, y);
            FindPieceMoves(x, y, false);
        }
    }

    public List<Vector2Int> GetLegalMoves(int x, int y)
    {
        minimaxMoves.Clear();
        FindPieceMoves(x, y, false);
        return new List<Vector2Int>(minimaxMoves);
    }

    void flipBoard()
    {
        Camera.main.transform.eulerAngles += new Vector3(0, 0, 180);
        foreach (SpriteRenderer sr in physicalBoard)
        {
            sr.flipY = !sr.flipY;
            sr.flipX = !sr.flipX;
        }
    }

    public void SetPromotionPiece(int value)
    {
        promotionPiece = value;
        Debug.Log("Promotion piece set to: " + promotionPiece);
    }

    public enum Piece
    {
        Empty = 0,
        WPawn, WKnight, WBishop, WRook, WQueen, WKing,
        BPawn, BKnight, BBishop, BRook, BQueen, BKing,
        Move, Capture
    }

    Piece[] whiteBackRank =
    {
        Piece.WRook, Piece.WKnight, Piece.WBishop, Piece.WQueen,
        Piece.WKing, Piece.WBishop, Piece.WKnight, Piece.WRook
    };

    Piece[] blackBackRank =
    {
        Piece.BRook, Piece.BKnight, Piece.BBishop, Piece.BQueen,
        Piece.BKing, Piece.BBishop, Piece.BKnight, Piece.BRook
    };

    void SetupBoard()
    {
        for (int x = 0; x < 8; x++)
        {
            board[x, 0] = blackBackRank[x];
            board[x, 1] = Piece.BPawn;

            board[x, 6] = Piece.WPawn;
            board[x, 7] = whiteBackRank[x];
        }
        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 8; x++)
            {
                physicalBoard[x, y].GetComponent<Square>().x = x;
                physicalBoard[x, y].GetComponent<Square>().y = y;
            }
        }
    }
}