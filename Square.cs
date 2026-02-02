using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Square : MonoBehaviour
{
    Chess chessboard;
    public int x;
    public int y;

    private void Start()
    {
        chessboard = GameObject.FindGameObjectWithTag("Chessboard").GetComponent<Chess>();
    }

    void OnMouseDown()
    {
        chessboard.HandleSquareClick(x, y);
    }
}
